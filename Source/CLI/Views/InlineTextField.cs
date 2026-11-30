using Terminal.Gui.Input;
using Terminal.Gui.Views;

namespace ROOT.Etcd.CLI.Views;

internal sealed class InlineTextField : TextField
{
    public event EventHandler? SaveRequested;

    public event EventHandler? CancelRequested;

    public event EventHandler<FieldMoveEventArgs>? FieldMoveRequested;

    protected override bool OnKeyDown(Key key)
    {
        if (key == Key.Enter)
        {
            SaveRequested?.Invoke(this, EventArgs.Empty);
            return true;
        }

        if (key == Key.Esc)
        {
            CancelRequested?.Invoke(this, EventArgs.Empty);
            return true;
        }

        if (key == Key.Tab || key == Key.Tab.WithShift)
        {
            FieldMoveRequested?.Invoke(this, new FieldMoveEventArgs(!key.IsShift));
            return true;
        }

        return base.OnKeyDown(key);
    }
}

internal sealed class FieldMoveEventArgs : EventArgs
{
    public FieldMoveEventArgs(bool moveNext)
    {
        MoveNext = moveNext;
    }

    public bool MoveNext { get; }
}
