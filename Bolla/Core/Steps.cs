using System.Collections.Generic;

namespace Bolla.Core;

// What can be undone while something is edited: how it was after each change. Typing in one field, or dragging one thing, is one step.
public sealed class Steps<T>
{
    // A pause this long starts a new step in the same field.
    private const long PauseMs = 1500;

    private readonly Stack<T> past = [], future = [];
    private uint by;
    private long at;

    public T Now { get; private set; }
    public bool CanUndo => past.Count > 0;
    public bool CanRedo => future.Count > 0;

    public Steps(T first) => Now = first;

    // by: what it was changed with, 0 when that was a click. held: the mouse still holds it.
    public void Add(T next, uint by, bool held, long time)
    {
        var goesOn = by != 0 && by == this.by && (held || time - at < PauseMs);
        if (!goesOn) past.Push(Now);
        future.Clear();
        (Now, this.by, at) = (next, by, time);
    }

    public T Undo() => Go(past, future);
    public T Redo() => Go(future, past);

    private T Go(Stack<T> from, Stack<T> to)
    {
        to.Push(Now);
        (Now, by) = (from.Pop(), 0);
        return Now;
    }
}
