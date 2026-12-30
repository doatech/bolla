namespace Bolla.Core;

// All the colours of a profile, to change or compare them in one go. As in Profile. The bubble has colours of its own, which no theme changes.
public readonly record struct Theme(uint Color, uint? Background = null, uint? Panel = null, uint? BackgroundEnd = null, uint? Text = null, uint? NameColor = null)
{
    public static readonly Theme Default = new(Profile.DefaultColor);

    public static Theme Of(Profile p) => new(p.Color, p.Background, p.Panel, p.BackgroundEnd, p.Text, p.NameColor);

    public void ApplyTo(Profile p) =>
        (p.Color, p.Background, p.Panel, p.BackgroundEnd, p.Text, p.NameColor) = (Color, Background, Panel, BackgroundEnd, Text, NameColor);
}
