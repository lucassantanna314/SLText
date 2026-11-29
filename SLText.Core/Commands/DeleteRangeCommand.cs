using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

/// <summary>Base dos comandos que apagam texto: tira o snapshot, aplica a remoção e restaura no Undo.</summary>
public abstract class DeleteRangeCommand : ICommand
{
    protected readonly TextBuffer Buffer;
    protected readonly CursorManager Cursor;
    private TextMemento? _snapshot;

    protected DeleteRangeCommand(TextBuffer buffer, CursorManager cursor)
    {
        Buffer = buffer;
        Cursor = cursor;
    }

    public void Execute()
    {
        _snapshot = Buffer.TakeSnapshot(Cursor.Line, Cursor.Column);
        Apply();
    }

    /// <summary>Remove o texto a partir da posição atual do cursor.</summary>
    protected abstract void Apply();

    public void Undo()
    {
        if (_snapshot == null) return;
        Buffer.RestoreSnapshot(_snapshot);
        Cursor.SetPosition(_snapshot.CursorLine, _snapshot.CursorColumn);
    }
}
