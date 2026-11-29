using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class BackspaceCommand : DeleteRangeCommand
{
    public BackspaceCommand(TextBuffer buffer, CursorManager cursor) : base(buffer, cursor) { }

    protected override void Apply()
    {
        int line = Cursor.Line;
        int col = Cursor.Column;

        if (col > 0)
        {
            int start = GraphemeBoundaries.Prev(Buffer.GetLineSpan(line), col);
            Buffer.Backspace(line, col);
            Cursor.SetPosition(line, start);
        }
        else if (line > 0)
        {
            int targetColumn = Buffer.GetLineLength(line - 1);
            Buffer.Backspace(line, col);
            Cursor.SetPosition(line - 1, targetColumn);
        }
    }
}
