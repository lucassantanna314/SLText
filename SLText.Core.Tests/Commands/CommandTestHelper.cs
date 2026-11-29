using SLText.Core.Engine;
using SLText.Testing.Builders;

namespace SLText.Core.Tests.Commands;

/// <summary>Monta buffer + cursor posicionado para os testes de caracterização.</summary>
internal static class CommandTestHelper
{
    public static (TextBuffer buffer, CursorManager cursor) Setup(string text, int line = 0, int col = 0)
    {
        var buffer = TextBufferBuilder.With(text);
        var cursor = new CursorManager(buffer);
        cursor.SetPosition(line, col);
        return (buffer, cursor);
    }

    public static string Text(TextBuffer buffer) => string.Join("\n", buffer.GetLines());

    public static void Select(CursorManager cursor, int fromLine, int fromCol, int toLine, int toCol)
        => cursor.SetSelection(fromLine, fromCol, toLine, toCol);
}
