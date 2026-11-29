using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

/// <summary>Move o cursor para a palavra anterior (direction &lt; 0) ou seguinte (direction &gt; 0).</summary>
public class MoveWordCommand : ICommand
{
    private readonly CursorManager _cursor;
    private readonly TextBuffer _buffer;
    private readonly int _direction;

    public MoveWordCommand(CursorManager cursor, TextBuffer buffer, int direction)
    {
        _cursor = cursor;
        _buffer = buffer;
        _direction = direction < 0 ? -1 : 1;
    }

    public void Execute()
    {
        if (_direction < 0) MoveLeft(); else MoveRight();
    }

    private void MoveLeft()
    {
        int line = _cursor.Line;
        int col = _cursor.Column;

        if (col <= 0)
        {
            if (line > 0)
            {
                int prevLine = line - 1;
                _cursor.SetPosition(prevLine, _buffer.GetLineLength(prevLine));
            }
            return;
        }

        string text = _buffer.GetLines().ElementAt(line);
        int i = col;

        while (i > 0 && char.IsWhiteSpace(text[i - 1])) i--;
        if (i <= 0) { _cursor.SetPosition(line, 0); return; }

        bool isLetterOrDigit = char.IsLetterOrDigit(text[i - 1]);
        while (i > 0 && !char.IsWhiteSpace(text[i - 1]) && char.IsLetterOrDigit(text[i - 1]) == isLetterOrDigit) i--;
        i = GraphemeBoundaries.Snap(_buffer.GetLineSpan(line), i);

        _cursor.SetPosition(line, i);
    }

    private void MoveRight()
    {
        int line = _cursor.Line;
        int col = _cursor.Column;
        int lineLength = _buffer.GetLineLength(line);

        if (col >= lineLength)
        {
            if (line < _buffer.LineCount - 1) _cursor.SetPosition(line + 1, 0);
            return;
        }

        string text = _buffer.GetLines().ElementAt(line);
        int i = col;

        while (i < lineLength && char.IsWhiteSpace(text[i])) i++;
        if (i >= lineLength) { _cursor.SetPosition(line, i); return; }

        bool isLetterOrDigit = char.IsLetterOrDigit(text[i]);
        while (i < lineLength && !char.IsWhiteSpace(text[i]) && char.IsLetterOrDigit(text[i]) == isLetterOrDigit) i++;
        i = GraphemeBoundaries.SnapForward(_buffer.GetLineSpan(line), i);

        _cursor.SetPosition(line, i);
    }

    public void Undo() { }
}
