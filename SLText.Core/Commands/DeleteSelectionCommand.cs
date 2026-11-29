using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

public class DeleteSelectionCommand : ICommand
{
    private readonly TextBuffer _buffer;
    private readonly CursorManager _cursor;
    private TextMemento? _snapshot;
    private (int line, int col)? _anchor;
    
    public DeleteSelectionCommand(TextBuffer buffer, CursorManager cursor)
    {
        _buffer = buffer;
        _cursor = cursor;
    }
    
    public void Execute()
    {
        _snapshot = _buffer.TakeSnapshot(_cursor.Line, _cursor.Column);
        _anchor = _cursor.HasSelection ? (_cursor.SelectionAnchorLine!.Value, _cursor.SelectionAnchorColumn!.Value) : null;
        var range = _cursor.GetSelectionRange();
    
        if (range != null)
        {
            var r = range.Value;
            _buffer.RemoveRange(r.startLine, r.startCol, r.endLine, r.endCol);
        
            _cursor.SetPosition(r.startLine, r.startCol);
        
            _cursor.ClearSelection();
        }
    }

    public void Undo()
    {
        if (_snapshot == null) return; // Undo sem Execute prévio
        _buffer.RestoreSnapshot(_snapshot);
        _cursor.ClearSelection();
        _cursor.SetPosition(_snapshot.CursorLine, _snapshot.CursorColumn);
        if (_anchor is { } a) _cursor.SetSelection(a.line, a.col, _snapshot.CursorLine, _snapshot.CursorColumn);
    }
}