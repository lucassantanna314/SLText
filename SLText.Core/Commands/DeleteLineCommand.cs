using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

public class DeleteLineCommand : ICommand
{
    private readonly TextBuffer _buffer;
    private readonly CursorManager _cursor;
    private string _deletedText = "";
    private int _deletedLineIndex;
    private bool _wasOnlyLine;

    public DeleteLineCommand(TextBuffer buffer, CursorManager cursor)
    {
        _buffer = buffer;
        _cursor = cursor;
    }

    public void Execute()
    {
        _deletedLineIndex = _cursor.Line;
        _wasOnlyLine = _buffer.LineCount == 1;
        _deletedText = _buffer.GetLines().ElementAt(_deletedLineIndex);

        _buffer.RemoveLine(_deletedLineIndex);

        if (_cursor.Line >= _buffer.LineCount)
        {
            _cursor.SetPosition(Math.Max(0, _buffer.LineCount - 1), 0);
        }
        else
        {
            _cursor.SetPosition(_cursor.Line, 0);
        }
    }

    public void Undo()
    {
        // Buffer de 1 linha: Execute só limpou a linha, então Undo a repõe em vez de inserir outra.
        if (_wasOnlyLine) _buffer.RestoreSnapshot(new TextMemento(new List<List<char>> { _deletedText.ToList() }, 0, 0));
        else _buffer.InsertLine(_deletedLineIndex, _deletedText);
        _cursor.SetPosition(_deletedLineIndex, 0);
    }
}