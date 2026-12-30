using System;
using System.Linq;
using System.Text.Json;

namespace Bolla.Core;

// As in server/message.ts.
public enum MessageType { Info, Warning, Problem }

// What the server has to say to everyone, for the banner at the bottom of the window. The server is not trusted: this is only ever drawn as text.
public sealed record ServerMessage(MessageType Type, string Title, string Body)
{
    internal const int MaxTitle = 60, MaxBody = 240;

    // Null when there is nothing to show, or it is not what we know: that must not keep the rest of the reply from being used.
    internal static ServerMessage? From(JsonElement message) =>
        message.ValueKind == JsonValueKind.Object ? From(StringIn(message, "type"), StringIn(message, "title"), StringIn(message, "body")) : null;

    private static string? StringIn(JsonElement message, string name)
    {
        try
        {
            return message.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
        catch (InvalidOperationException) // half an emoji
        {
            return null;
        }
    }

    internal static ServerMessage? From(string? type, string? title, string? body)
    {
        var first = OneLine(title, MaxTitle);
        if (first.Length == 0) return null;
        return new(type switch { "warning" => MessageType.Warning, "problem" => MessageType.Problem, _ => MessageType.Info }, first, OneLine(body, MaxBody));
    }

    private static string OneLine(string? text, int most)
    {
        if (text is null) return "";
        if (text.Length > most) text = text[..(WideText.Splits(text, most) ? most - 1 : most)];
        return string.Concat(text.Select(c => char.IsControl(c) ? ' ' : c)).Trim();
    }
}
