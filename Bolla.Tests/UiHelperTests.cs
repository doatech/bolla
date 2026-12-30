using System.Numerics;
using Bolla.Core;

namespace Bolla.Tests;

public class RgbTests
{
    [Fact]
    public void SwapsRedAndBlueAndAddsAlpha()
    {
        Assert.Equal(0xFFF26558u, Rgb.ToAbgr(0x5865F2));
        Assert.Equal(0x80030201u, Rgb.ToAbgr(0x010203, 0.5f));
        Assert.Equal(0x00030201u, Rgb.ToAbgr(0xFF010203, -1f));
    }
}

public class SteadyHeightTests
{
    // Whatever it is in the middle of when it is first seen. How far, and how many times a second (in radians).
    [Theory]
    [InlineData(0.1f, 18f)] // running
    [InlineData(0.12f, 12f)]
    [InlineData(0.03f, 1.6f)] // breathing
    public void MovingUpAndDownIsIgnored(float by, float speed)
    {
        for (var phase = 0; phase < 16; phase++)
        {
            var h = new SteadyHeight();
            var (lowest, highest) = (float.MaxValue, float.MinValue);
            for (var i = 0; i < 1200; i++)
            {
                var value = h.Update(2.5f + by * MathF.Sin(i * speed / 60f + phase * MathF.PI / 8f), 1f / 60f);
                if (i >= 600) (lowest, highest) = (MathF.Min(lowest, value), MathF.Max(highest, value));
            }
            Assert.InRange(lowest, 2.45f, 2.55f);
            Assert.Equal(0f, highest - lowest, 0.001f);
        }
    }

    [Theory]
    [InlineData(0.05f)]
    [InlineData(-0.1f)]
    [InlineData(0.2f)]
    public void ACharacterThatBecameALittleTallerOrShorterIsFollowed(float change)
    {
        var h = new SteadyHeight();
        h.Update(2.5f, 1f / 60f);
        for (var i = 0; i < 300; i++) h.Update(2.5f + change, 1f / 60f);
        Assert.Equal(2.5f + change, h.Value, 0.005f);
    }

    [Fact]
    public void LargeChangeIsFollowedAndConverges()
    {
        var h = new SteadyHeight();
        h.Update(2.5f, 0.016f);
        var first = h.Update(1.5f, 0.016f);
        Assert.InRange(first, 1.5f, 2.49f);

        for (var i = 0; i < 60; i++) h.Update(null, 0.016f);
        Assert.Equal(1.5f, h.Value, 0.001f);
    }
}

public class PreviousFrameTests
{
    [Fact]
    public void Is_one_frame_behind()
    {
        var p = new PreviousFrame();
        Assert.Equal(new Vector3(1f, 2f, 3f), p.Update(new Vector3(1f, 2f, 3f), 10));
        Assert.Equal(new Vector3(1f, 2f, 3f), p.Update(new Vector3(4f, 5f, 6f), 11));
        Assert.Equal(new Vector3(4f, 5f, 6f), p.Update(new Vector3(4f, 5f, 6f), 12));
    }

    [Fact]
    public void Does_not_use_an_old_position_after_a_gap()
    {
        var p = new PreviousFrame();
        p.Update(new Vector3(1f, 0f, 0f), 10);
        Assert.Equal(new Vector3(50f, 0f, 0f), p.Update(new Vector3(50f, 0f, 0f), 12));
    }

    // As in a recording of the player's own character: camera and name plate follow one frame late.
    [Fact]
    public void Stays_with_the_name_while_the_player_runs_and_turns()
    {
        const float step = 0.1f, pixels = 260f; // one frame of running, and how large a yalm is on screen
        var (before, screen) = (new PreviousFrame(), new SteadyPoint());
        var (position, camera) = (Vector3.Zero, Vector3.Zero);
        for (var frame = 0; frame < 400; frame++)
        {
            camera = position;
            if (frame > 0) position += new Vector3(frame / 20 % 2 == 0 ? step : -step, frame % 40 == 30 ? 0.3f : 0f, 0f);
            var anchor = before.Update(position, frame) - camera;
            var shown = screen.Update(new Vector2(720f + anchor.X * pixels, 576f - anchor.Y * pixels));
            Assert.InRange(Vector2.Distance(shown, new Vector2(720f, 576f)), 0f, 0.5f);
        }
    }
}

public class SteadyPointTests
{
    [Theory]
    [InlineData(156.5f)]
    [InlineData(156.0f)]
    [InlineData(156.3f)]
    public void SubPixelJitterGivesOneRoundedPosition(float centre)
    {
        var p = new SteadyPoint();
        var jitter = new[] { 0.6f, -0.6f, 0.1f, -0.4f, 0.55f, -0.6f, 0.3f, 0f };
        var rounded = new HashSet<(float, float)>();
        for (var i = 0; i < 100; i++)
        {
            var j = jitter[i % jitter.Length];
            var v = p.Update(new Vector2(centre + j, centre - j));
            if (i >= 2) rounded.Add((MathF.Round(v.X), MathF.Round(v.Y)));
        }
        Assert.Single(rounded);
    }

    [Fact]
    public void RampIsFollowedWithLagOfRadius()
    {
        var p = new SteadyPoint();
        for (var i = 0; i <= 20; i++) p.Update(new Vector2(100f + i * 0.5f, 50f - i * 0.5f));
        Assert.Equal(110f - SteadyPoint.Radius, p.Value.X);
        Assert.Equal(40f + SteadyPoint.Radius, p.Value.Y);
    }

    [Fact]
    public void LargeJumpIsFollowedImmediately()
    {
        var p = new SteadyPoint();
        Assert.Equal(new Vector2(10f, 10f), p.Update(new Vector2(10f, 10f)));
        var v = p.Update(new Vector2(300f, -200f));
        Assert.InRange(300f - v.X, 0f, SteadyPoint.Radius);
        Assert.InRange(v.Y - -200f, 0f, SteadyPoint.Radius);
    }
}

public class OccludersTests
{
    private static readonly Vector2 Screen = new(1920, 1080);

    [Fact]
    public void CoversOverlapsButNotTouchingEdges()
    {
        var o = new Occluders();
        o.Add(new(100, 100), new(200, 100), Screen);

        Assert.True(o.Covers(new(290, 190), new(50, 20)));
        Assert.True(o.Covers(new(150, 120), new(10, 10)));
        Assert.True(o.Covers(new(50, 50), new(400, 300)));
        Assert.False(o.Covers(new(300, 120), new(50, 20)));
        Assert.False(o.Covers(new(150, 80), new(50, 20)));

        o.Clear();
        Assert.False(o.Covers(new(150, 120), new(10, 10)));
    }

    [Fact]
    public void IgnoresScreenSizedEmptyAndInvalidRects()
    {
        var o = new Occluders();
        o.Add(new(0, 0), new(1920, 1080), Screen);
        o.Add(new(100, 100), new(0, 100), Screen);
        o.Add(new(100, 100), new(float.NaN, 100), Screen);
        o.Add(new(float.PositiveInfinity, 100), new(100, 100), Screen);

        Assert.False(o.Covers(new(450, 450), new(10, 10)));

        // Screen-sized in one direction only is still a window (e.g. the map in a small game window).
        o.Add(new(400, 0), new(100, 1000), Screen);
        Assert.True(o.Covers(new(450, 450), new(10, 10)));
    }

    // Parts of the game's HUD stay "shown" with their full box while they draw little or nothing.
    [Fact]
    public void APartCountsOnlyWithWhatItDraws()
    {
        var looked = new List<nint>();
        var o = new Occluders(part =>
        {
            looked.Add(part);
            return part == 1 ? (new(float.PositiveInfinity), new(float.NegativeInfinity)) : (new(300, 100), new(350, 1000));
        });
        o.Add(new(100, 100), new(400, 50), Screen, 1);
        o.Add(new(100, 200), new(400, 50), Screen, 2);
        o.Add(new(1000, 100), new(400, 50), Screen, 3);

        Assert.False(o.Covers(new(120, 110), new(300, 20)));
        Assert.False(o.Covers(new(120, 210), new(100, 20)));
        Assert.True(o.Covers(new(320, 210), new(100, 20)));
        // Not beyond its own box either.
        Assert.False(o.Covers(new(320, 400), new(100, 20)));
        // Once each, and only what a bubble touches.
        Assert.Equal(new nint[] { 1, 2 }, looked);
    }
}
