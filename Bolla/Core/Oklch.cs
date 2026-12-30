using System;

namespace Bolla.Core;

// Colours by how light, how strong and of which hue they look, so that one can change without the others.
internal static class Oklch
{
    // The nearest colour a screen can show: as light and of the same hue, but less strong when it has to be.
    // The numbers are from https://bottosson.github.io/posts/oklab/.
    public static uint Colour(double lightness, double chroma, double hue)
    {
        var (sin, cos) = Math.SinCos(hue * Math.PI / 180.0);
        for (; ; chroma = chroma < 0.002 ? 0.0 : chroma * 0.96)
        {
            var (a, b) = (chroma * cos, chroma * sin);
            var (l, m, s) = (Cube(lightness + 0.3963377774 * a + 0.2158037573 * b), Cube(lightness - 0.1055613458 * a - 0.0638541728 * b), Cube(lightness - 0.0894841775 * a - 1.2914855480 * b));
            var red = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
            var green = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
            var blue = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;
            if (chroma > 0.0 && (Math.Min(red, Math.Min(green, blue)) < 0.0 || Math.Max(red, Math.Max(green, blue)) > 1.0)) continue;
            return Channel(red) << 16 | Channel(green) << 8 | Channel(blue);
        }

        static double Cube(double v) => v * v * v;
        static uint Channel(double v) => (uint)Math.Round(255.0 * Math.Clamp(v <= 0.0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055, 0.0, 1.0));
    }

    public static (double Chroma, double Hue) Of(uint rgb)
    {
        var (red, green, blue) = (Palette.Linear(rgb >> 16 & 0xFF), Palette.Linear(rgb >> 8 & 0xFF), Palette.Linear(rgb & 0xFF));
        var l = Math.Cbrt(0.4122214708 * red + 0.5363325363 * green + 0.0514459929 * blue);
        var m = Math.Cbrt(0.2119034982 * red + 0.6806995451 * green + 0.1073969566 * blue);
        var s = Math.Cbrt(0.0883024619 * red + 0.2817188376 * green + 0.6299787005 * blue);
        var (a, b) = (1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s, 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
        return (Math.Sqrt(a * a + b * b), Math.Atan2(b, a) * 180.0 / Math.PI);
    }
}
