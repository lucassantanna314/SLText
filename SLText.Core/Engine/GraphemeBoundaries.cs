using System.Globalization;

namespace SLText.Core.Engine;

/// <summary>
/// Fronteiras de grapheme cluster sobre colunas UTF-16 (o buffer continua guardando chars).
/// Convenção: uma coluna fora de fronteira é "encaixada" para TRÁS (<see cref="Snap"/>),
/// salvo nos movimentos para a direita, que usam <see cref="SnapForward"/>/<see cref="Next"/>.
/// Fast path: se tudo até a coluna (inclusive o char seguinte) é &lt; U+0300, a coluna já é fronteira.
/// </summary>
public static class GraphemeBoundaries
{
    private const char FirstCombining = '̀';

    private static bool IsSimplePrefix(ReadOnlySpan<char> line, int count)
    {
        if (count > line.Length) count = line.Length;
        for (int i = 0; i < count; i++)
            if (line[i] >= FirstCombining) return false;
        return true;
    }

    /// <summary>Maior fronteira &lt;= column.</summary>
    public static int Snap(ReadOnlySpan<char> line, int column)
    {
        column = Math.Clamp(column, 0, line.Length);
        if (column == 0 || column == line.Length) return column;
        if (IsSimplePrefix(line, column + 1)) return column;

        int pos = 0;
        while (pos < column)
        {
            int len = StringInfo.GetNextTextElementLength(line[pos..]);
            if (len <= 0) break;
            if (pos + len > column) return pos;
            pos += len;
        }
        return pos;
    }

    /// <summary>Menor fronteira &gt;= column.</summary>
    public static int SnapForward(ReadOnlySpan<char> line, int column)
    {
        column = Math.Clamp(column, 0, line.Length);
        int s = Snap(line, column);
        return s == column ? s : s + StringInfo.GetNextTextElementLength(line[s..]);
    }

    /// <summary>Fronteira anterior estritamente menor que column (ou 0).</summary>
    public static int Prev(ReadOnlySpan<char> line, int column)
    {
        column = Math.Clamp(column, 0, line.Length);
        return column == 0 ? 0 : Snap(line, column - 1);
    }

    /// <summary>Próxima fronteira estritamente maior que column (ou o fim da linha).</summary>
    public static int Next(ReadOnlySpan<char> line, int column)
    {
        column = Math.Clamp(column, 0, line.Length);
        if (column >= line.Length) return line.Length;
        if (IsSimplePrefix(line, column + 2)) return column + 1;
        int s = Snap(line, column);
        return s + StringInfo.GetNextTextElementLength(line[s..]);
    }
}
