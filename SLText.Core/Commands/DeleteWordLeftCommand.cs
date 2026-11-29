using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class DeleteWordLeftCommand : DeleteRangeCommand
{
    public DeleteWordLeftCommand(CursorManager cursor, TextBuffer buffer) : base(buffer, cursor) { }

    protected override void Apply()
    {
        int line = Cursor.Line;
        int col = Cursor.Column;

        // Caso especial: início da linha (une com a linha de cima)
        if (col <= 0)
        {
            if (line > 0)
            {
                int joinColumn = Buffer.GetLineLength(line - 1);
                Buffer.Backspace(line, col);
                Cursor.SetPosition(line - 1, joinColumn);
            }
            return;
        }

        string text = Buffer.GetLines().ElementAt(line);
        int i = col;

        while (i > 0 && char.IsWhiteSpace(text[i - 1])) i--;

        if (i > 0)
        {
            bool isLetterOrDigit = char.IsLetterOrDigit(text[i - 1]);
            while (i > 0 && !char.IsWhiteSpace(text[i - 1]) && char.IsLetterOrDigit(text[i - 1]) == isLetterOrDigit)
            {
                i--;
            }
        }

        i = GraphemeBoundaries.Snap(Buffer.GetLineSpan(line), i);
        Buffer.RemoveRange(line, i, line, col);
        Cursor.SetPosition(line, i);
    }
}
