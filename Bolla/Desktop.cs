using System;
using System.Runtime.InteropServices;
using Dalamud.Utility;

namespace Bolla;

// What is on the screen outside the game's window. Dalamud has no way to it, so this asks Windows.
internal static unsafe partial class Desktop
{
    // Under Wine, on Linux and Mac, other windows would only be black.
    public static readonly bool Readable = !Util.IsWine();

    // The left mouse button right now, whichever program is in front. What ImGui knows ends when the game is no longer in front: the button is
    // then let go in another program.
    public static bool ButtonDown => GetAsyncKeyState(GetSystemMetrics(SwapButton) == 0 ? LeftButton : RightButton) < 0;

    // The colours in a square around the mouse, row by row, as 0xRRGGBB. Null when Windows doesn't give them, as on its own password prompts.
    // Windows can take as long as a frame for it, so not on the game's thread.
    public static uint[]? Around(int size)
    {
        // Otherwise the place of the mouse and that of the pixels can differ on a second screen with another scale.
        var awareness = SetThreadDpiAwarenessContext(PerMonitorV2);
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        // Negative: the first row is the top one.
        var info = new BitmapInfo { Size = sizeof(BitmapInfo), Width = size, Height = -size, Planes = 1, BitCount = 32 };
        var bitmap = CreateDIBSection(screen, &info, 0, out var pixels, 0, 0);
        var before = SelectObject(memory, bitmap);
        try
        {
            if (bitmap == 0 || !GetCursorPos(out var mouse)) return null;
            if (!BitBlt(memory, 0, 0, size, size, screen, mouse.X - size / 2, mouse.Y - size / 2, SourceCopy)) return null;
            GdiFlush();
            var colours = new uint[size * size];
            for (var i = 0; i < colours.Length; i++) colours[i] = pixels[i] & 0xFFFFFF;
            return colours;
        }
        finally
        {
            SelectObject(memory, before);
            DeleteObject(bitmap);
            DeleteDC(memory);
            _ = ReleaseDC(0, screen);
            SetThreadDpiAwarenessContext(awareness);
        }
    }

    private const nint PerMonitorV2 = -4;
    private const uint SourceCopy = 0x00CC0020;
    private const int SwapButton = 23, LeftButton = 1, RightButton = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    // BITMAPINFOHEADER
    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, SizeImage, XPerMeter, YPerMeter, ColoursUsed, ColoursImportant;
    }

    [LibraryImport("user32")]
    private static partial nint SetThreadDpiAwarenessContext(nint context);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out Point point);

    [LibraryImport("user32")]
    private static partial short GetAsyncKeyState(int key);

    [LibraryImport("user32")]
    private static partial int GetSystemMetrics(int index);

    [LibraryImport("user32")]
    private static partial nint GetDC(nint window);

    [LibraryImport("user32")]
    private static partial int ReleaseDC(nint window, nint dc);

    [LibraryImport("gdi32")]
    private static partial nint CreateCompatibleDC(nint dc);

    [LibraryImport("gdi32")]
    private static partial int DeleteDC(nint dc);

    [LibraryImport("gdi32")]
    private static partial nint CreateDIBSection(nint dc, BitmapInfo* info, uint usage, out uint* bits, nint section, uint offset);

    [LibraryImport("gdi32")]
    private static partial nint SelectObject(nint dc, nint item);

    [LibraryImport("gdi32")]
    private static partial int DeleteObject(nint item);

    [LibraryImport("gdi32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(nint to, int x, int y, int width, int height, nint from, int fromX, int fromY, uint how);

    [LibraryImport("gdi32")]
    private static partial int GdiFlush();
}
