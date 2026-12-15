using System.Windows;

namespace PenFlow.Ink;

public sealed class Document
{
    readonly List<Stroke> strokes = [];
    readonly record struct Entry(int Index, Stroke Stroke);
    record Edit(bool Added, List<Entry> Items);
    readonly Stack<Edit> undo = new(), redo = new();
    readonly List<Entry> removed = [];
    Sample? last;
    Style? style;
    public Stroke? Active { get; private set; }
    public IReadOnlyList<Stroke> Strokes => strokes;
    public event Action? Changed;
    public long Revision { get; private set; }
    void CommittedChange()
    {
        Revision++;
        Changed?.Invoke();
    }

    public bool Owns(Sample sample) => last is Sample s && s.Id == sample.Id && s.Device == sample.Device;
    public void Begin(Sample sample, Style tool)
    {
        Finish();
        if (tool.Tool == Tool.Mouse) return;
        style = tool;
        if (tool.Tool != Tool.Eraser) Active = new Stroke(tool);
        last = sample;
        Move(sample);
    }

    public void Move(Sample sample)
    {
        if (!Owns(sample)) return;
        if (Active != null)
        {
            if (Active.Append(sample)) Changed?.Invoke();
        }
        else
        {
            var before = removed.Count;
            for (int i = strokes.Count - 1; i >= 0; --i)
                if (strokes[i].Hit(last!.Value.Position, sample.Position, style!.Width / 2))
                {
                    removed.Add(new(i, strokes[i]));
                    strokes.RemoveAt(i);
                }
            if (removed.Count != before) CommittedChange();
        }
        last = sample;
    }

    public void Finish()
    {
        last = null;
        if (Active is Stroke stroke)
        {
            Record(new(true, [new(strokes.Count, stroke)]));
            strokes.Add(stroke);
            Active = null;
            CommittedChange();
        }
        if (removed.Count > 0)
        {
            Record(new(false, [.. removed]));
            removed.Clear();
        }
    }

    void Record(Edit edit)
    {
        undo.Push(edit);
        redo.Clear();
    }

    public void Clear()
    {
        Finish();
        if (strokes.Count == 0) return;
        Record(new(false, strokes.Select((s, i) => new Entry(i, s)).Reverse().ToList()));
        strokes.Clear();
        CommittedChange();
    }

    public void Undo() => Replay(undo, redo, true);
    public void Redo() => Replay(redo, undo, false);

    void Replay(Stack<Edit> from, Stack<Edit> to, bool reverse)
    {
        Finish();
        if (!from.TryPop(out var edit)) return;
        if (edit.Added != reverse)
            foreach (var e in edit.Items.AsEnumerable().Reverse()) strokes.Insert(e.Index, e.Stroke);
        else
            foreach (var e in edit.Items) strokes.RemoveAt(e.Index);
        to.Push(edit);
        CommittedChange();
    }
}
