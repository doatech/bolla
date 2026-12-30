using System;
using System.Collections.Generic;
using System.Text;

namespace Bolla.Core;

// ImGui knows only characters of 16 bits. Emoji and many decorated letters have more: it can't draw them, and drops them from what it edits.
// So each one is shown as a character of its own from the range Unicode leaves free, which Fonts/Extra.ttf has the right picture for, and
// changed back when the text is read again. Only for ImGui: everything that is kept or sent has the real characters.
public static partial class WideText
{
    private const char First = '\uE100', Last = '\uF8FF';
    // Whatever has no picture. Only for drawing.
    private const char Unknown = '\uFFFD';
    // Behind a sign such as a heart it asks for the emoji instead. Such a pair is one character here too, with this in its code.
    private const char AsEmoji = '\uFE0F';
    private const int Pair = 0x200000;

    // Which character is shown at each place from First on, in ascending order.
    private static readonly int[] Codes = AllCodes();
    // The other way round, for U+10000 to U+1FFFF, where nearly all of them are: every bubble with such a name asks in every frame.
    private static readonly char[] Direct = AllPlaces();

    // The rest of the range is for characters without a picture, so that editing a text doesn't lose them.
    private static readonly List<int> others = [];

    private static int[] AllCodes()
    {
        var all = new List<int>();
        for (var i = 0; i < Ranges.Length; i += 2)
        {
            for (var n = 0; n < Ranges[i + 1]; n++) all.Add(Ranges[i] + n);
        }
        foreach (var sign in Marked) all.Add(Pair | sign);
        return [.. all];
    }

    private static char[] AllPlaces()
    {
        var places = new char[0x10000];
        for (var i = 0; i < Codes.Length; i++)
        {
            if (Codes[i] < 0x20000) places[Codes[i] - 0x10000] = (char)(First + i);
        }
        return places;
    }

    // Also when someone's text has characters of that range itself.
    public static bool Needs(ReadOnlySpan<char> text) => text.ContainsAnyInRange('\uD800', AsEmoji);

    // Whether a text cut at this place would lose half a character.
    public static bool Splits(ReadOnlySpan<char> text, int at) =>
        at > 0 && at < text.Length && (char.IsSurrogatePair(text[at - 1], text[at]) || (text[at] == AsEmoji && !char.IsLowSurrogate(text[at - 1])));

    // For what stands for a whole text. Empty when that is.
    public static ReadOnlySpan<char> Initial(ReadOnlySpan<char> text) => text[..(Splits(text, 1) ? 2 : Math.Min(1, text.Length))];

    // For drawing: into, which has to be as long as text. Returns how much of it was written.
    public static int Show(ReadOnlySpan<char> text, Span<char> into)
    {
        var length = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (Wide(text, i) is { } code)
            {
                into[length++] = Place(code) ?? Unknown;
                i++;
            }
            else into[length++] = char.IsSurrogate(text[i]) || text[i] is >= First and <= Last ? Unknown : text[i];
        }
        return length;
    }

    // How many signs with U+FE0F there are in what a field has right now. Typed or pasted by itself, each is still two characters there.
    public static int Pairs(ReadOnlySpan<char> field)
    {
        var count = 0;
        for (var i = 1; i < field.Length; i++)
        {
            if (field[i] == AsEmoji && Place(Pair | field[i - 1]) is not null) count++;
        }
        return count;
    }

    // For a field: also characters without a picture come back from it.
    public static string ToField(string text)
    {
        if (!Needs(text)) return text;
        var field = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (Wide(text, i) is { } code)
            {
                field.Append(Place(code) ?? Remember(code));
                i++;
            }
            else field.Append(text[i] is >= First and <= Last ? Remember(text[i]) : text[i]);
        }
        return field.ToString();
    }

    public static string FromField(string field)
    {
        if (!field.AsSpan().ContainsAnyInRange(First, Last)) return field;
        var text = new StringBuilder(field.Length + 8);
        foreach (var c in field)
        {
            if (c is < First or > Last) text.Append(c);
            else if (Code(c - First) is { } code) text.Append(code >= Pair ? $"{(char)code}{AsEmoji}" : code > 0xFFFF ? char.ConvertFromUtf32(code) : (char)code);
            else text.Append(c);
        }
        return text.ToString();
    }

    // The code of a character that takes up two, and has to become one.
    private static int? Wide(ReadOnlySpan<char> text, int at)
    {
        if (at + 1 >= text.Length) return null;
        if (char.IsSurrogatePair(text[at], text[at + 1])) return char.ConvertToUtf32(text[at], text[at + 1]);
        return text[at + 1] == AsEmoji && Place(Pair | text[at]) is not null ? Pair | text[at] : null;
    }

    private static char? Place(int code)
    {
        if (code < 0x20000) return Direct[code - 0x10000] is var place and not '\0' ? place : null;
        var at = Array.BinarySearch(Codes, code);
        return at < 0 ? null : (char)(First + at);
    }

    private static char Remember(int code)
    {
        var index = others.IndexOf(code);
        if (index < 0)
        {
            if (First + Codes.Length + others.Count > Last) return Unknown;
            index = others.Count;
            others.Add(code);
        }
        return (char)(First + Codes.Length + index);
    }

    private static int? Code(int place) =>
        place < Codes.Length ? Codes[place] : place - Codes.Length < others.Count ? others[place - Codes.Length] : null;
}
