using System;
using System.Buffers.Binary;
using Bolla.Core;
using Xunit;

namespace Bolla.Tests;

public class BodyHeightTests
{
    private const int Miqote = 9, Lalafell = 7;

    private static DrawnBody Own(float natural, int kind = Miqote) => new(natural, natural, false, false, true, kind);
    private static DrawnBody Other(float drawn, int kind) => new(drawn, drawn, true, false, true, kind);

    // Of someone who was not seen before.
    private static float Above(BodyHeight bodies, float name, DrawnBody body)
    {
        var standing = 0f;
        return bodies.Above(name, body, ref standing);
    }

    [Theory]
    [InlineData(1.5f)]
    [InlineData(1.58f)] // stretched by an animation
    [InlineData(1.42f)]
    public void Leaves_someone_who_is_drawn_as_the_game_knows_them(float drawn) => Assert.Equal(2f, Above(new BodyHeight(), 2f, Own(1.5f) with { Drawn = drawn }));

    [Theory]
    [InlineData(1.8f, 2.3f, false)] // single bones
    [InlineData(1.2f, 1.7f, false)]
    [InlineData(1.55f, 2.05f, true)] // another height
    [InlineData(1.45f, 1.95f, true)]
    public void Goes_up_and_down_with_the_drawn_size(float drawn, float height, bool scaled) =>
        Assert.Equal(height, Above(new BodyHeight(), 2f, Own(1.5f) with { Drawn = drawn, Scaled = scaled }), 3);

    [Fact]
    public void Puts_another_race_as_high_as_others_of_that_race()
    {
        var bodies = new BodyHeight();
        Above(bodies, 2f, Own(1.5f));
        Above(bodies, 1.3f, Own(0.7f, Lalafell));
        Assert.Equal(1.4f, Above(bodies, 2f, Other(0.8f, Lalafell)), 3);
        // Nobody of that race was seen: as it is for the others.
        Assert.InRange(Above(bodies, 2f, Other(0.8f, 3)), 1.3f, 1.4f);
    }

    [Fact]
    public void Another_race_works_with_nobody_else_around() => Assert.InRange(Above(new BodyHeight(), 2f, Other(0.8f, Lalafell)), 1f, 1.5f);

    [Fact]
    public void Another_race_follows_seats_and_mounts()
    {
        var bodies = new BodyHeight();
        var standing = 0f;
        var stood = bodies.Above(2f, Other(0.8f, Lalafell), ref standing);
        Assert.Equal(stood - 0.9f, bodies.Above(1.1f, Other(0.8f, Lalafell) with { Standing = false }, ref standing), 3);
        Assert.Equal(stood + 1.5f, bodies.Above(3.5f, Other(0.8f, Lalafell) with { Standing = false }, ref standing), 3);
        // Not seen standing yet: as the game has it.
        Assert.Equal(3.5f, Above(bodies, 3.5f, Other(0.8f, Lalafell) with { Standing = false }));
    }

    [Fact]
    public void Learns_nothing_from_those_who_sit()
    {
        var bodies = new BodyHeight();
        Above(bodies, 2f, Own(1.5f));
        for (var i = 0; i < 5_000; i++) Above(bodies, 1.7f, Own(1.5f) with { Standing = false });
        Assert.Equal(1.3f, Above(bodies, 2f, Other(0.8f, Miqote)), 3);
    }

    [Theory]
    [InlineData(float.NaN, 1.5f)]
    [InlineData(1.5f, float.PositiveInfinity)]
    [InlineData(0f, 1.5f)]
    [InlineData(1.5f, float.NaN)]
    public void Uses_the_name_when_the_body_makes_no_sense(float drawn, float natural) =>
        Assert.Equal(2f, Above(new BodyHeight(), 2f, new DrawnBody(drawn, natural, false, true, true, Miqote)));

    [Fact]
    public void Finds_the_bones_between_head_and_foot()
    {
        // 0 root, 1 hips, 2 and 3 back, 4 head, 5 leg, 6 foot, 7 an arm.
        short[] parents = [-1, 0, 1, 2, 3, 1, 5, 3];
        Assert.Equal([4, 3, 2, 6, 5], BodyHeight.Bones(parents, 4, 6)!);
        Assert.Null(BodyHeight.Bones([-1, 0, -1, 2], 1, 3));
        Assert.Null(BodyHeight.Bones([1, 0, 3, 2], 0, 2)); // circles
    }

    [Fact]
    public void Reads_the_size_of_a_tribe()
    {
        var file = new byte[0x2C800 + 8 * 10 * 56];
        // The second tribe of the third race, women.
        var at = 0x2C800 + (2 * 10 + 1) * 56 + 16;
        BinaryPrimitives.WriteSingleLittleEndian(file.AsSpan(at), 0.9f);
        BinaryPrimitives.WriteSingleLittleEndian(file.AsSpan(at + 4), 1.1f);
        Assert.Equal(0.95f, RaceSizes.Of(file, 6, 1, 25)!.Value, 4);
        Assert.Null(RaceSizes.Of(file, 6, 0, 25));
        Assert.Null(RaceSizes.Of(file, 17, 1, 25));
        Assert.Null(RaceSizes.Of(file.AsSpan(1), 6, 1, 25));
    }
}
