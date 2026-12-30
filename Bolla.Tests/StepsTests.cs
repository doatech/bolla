using Bolla.Core;

namespace Bolla.Tests;

public class StepsTests
{
    [Fact]
    public void EachClickIsAStepBackAndForth()
    {
        var steps = new Steps<string>("a");
        Assert.False(steps.CanUndo || steps.CanRedo);
        steps.Add("b", 0, held: false, 10);
        steps.Add("c", 0, held: false, 20);
        Assert.Equal(("b", "a"), (steps.Undo(), steps.Undo()));
        Assert.False(steps.CanUndo);
        Assert.Equal(("b", "c"), (steps.Redo(), steps.Redo()));
        Assert.False(steps.CanRedo);
        steps.Undo();
        steps.Add("d", 0, held: false, 30);
        Assert.False(steps.CanRedo);
        Assert.Equal("b", steps.Undo());
    }

    [Fact]
    public void TypingInOneFieldIsOneStepUntilAPause()
    {
        var steps = new Steps<string>("");
        steps.Add("h", 5, held: false, 0);
        steps.Add("hi", 5, held: false, 1000);
        steps.Add("hi you", 5, held: false, 9000);
        steps.Add("other", 6, held: false, 9100);
        Assert.Equal(("hi you", "hi", ""), (steps.Undo(), steps.Undo(), steps.Undo()));
    }

    [Fact]
    public void AsLongAsItIsDraggedItIsOneStep()
    {
        var steps = new Steps<int>(0);
        steps.Add(1, 5, held: true, 0);
        steps.Add(2, 5, held: true, 60_000);
        Assert.Equal(0, steps.Undo());
        // Gone back in between: what comes next is a step of its own.
        steps.Add(3, 5, held: true, 60_001);
        Assert.Equal(0, steps.Undo());
        Assert.False(steps.CanUndo);
    }
}
