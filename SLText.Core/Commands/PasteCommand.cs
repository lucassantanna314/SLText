using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

public class PasteCommand : ICommand
{
    private readonly TextBuffer _buffer;
    private readonly CursorManager _cursor;
    private readonly string _textToPaste;
    private TextMemento _beforeState;
    private TextMemento? _afterState;
    private readonly (int line, int col)? _anchor;

    public PasteCommand(TextBuffer buffer, CursorManager cursor, string text)
    {
        _buffer = buffer;
        _cursor = cursor;
        _textToPaste = text;
        _beforeState = _buffer.TakeSnapshot(_cursor.Line, _cursor.Column);
        if (_cursor.HasSelection) _anchor = (_cursor.SelectionAnchorLine!.Value, _cursor.SelectionAnchorColumn!.Value);
    }

    public void Execute()
    {
        if (_afterState != null)
        {
            _buffer.RestoreSnapshot(_afterState);
            _cursor.SetPosition(_afterState.CursorLine, _afterState.CursorColumn);
            return;
        }

        var range = _cursor.GetSelectionRange();
        if (range != null)
        {
            var r = range.Value;
            _buffer.RemoveRange(r.startLine, r.startCol, r.endLine, r.endCol);
            _cursor.ClearSelection();
            _cursor.SetPosition(r.startLine, r.startCol);
        }

        string normalized = _textToPaste.Replace("\r\n", "\n").Replace("\r", "\n");
        string[] lines = normalized.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            _buffer.Insert(_cursor.Line, _cursor.Column, lines[i]);
            
            for (int j = 0; j < lines[i].Length; j++) _cursor.MoveRight();

            if (i < lines.Length - 1)
            {
                _buffer.BreakLine(_cursor.Line, _cursor.Column);
                _cursor.SetPosition(_cursor.Line + 1, 0); 
            }
        }
        
        _afterState = _buffer.TakeSnapshot(_cursor.Line, _cursor.Column);
    }

    public void Undo()
    {
        _buffer.RestoreSnapshot(_beforeState);
        _cursor.ClearSelection();
        _cursor.SetPosition(_beforeState.CursorLine, _beforeState.CursorColumn);
        if (_anchor is { } a)
            _cursor.SetSelection(a.line, a.col, _beforeState.CursorLine, _beforeState.CursorColumn);
    }
}