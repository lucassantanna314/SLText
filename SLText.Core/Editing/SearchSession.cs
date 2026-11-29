using SLText.Core.Engine;
using SLText.Core.Engine.Model;

namespace SLText.Core.Editing;

/// <summary>
/// Sessão de busca sobre um <see cref="TextBuffer"/>: termo, resultados, índice atual,
/// Next/Previous com wrap-around. Busca case-insensitive (ordinal), sem alocar strings por linha.
/// </summary>
public class SearchSession
{
    private readonly TextBuffer _buffer;
    private List<SearchResult> _results = new();

    public SearchSession(TextBuffer buffer) => _buffer = buffer;

    public string Term { get; private set; } = string.Empty;
    public IReadOnlyList<SearchResult> Results => _results;
    public int CurrentIndex { get; private set; } = -1;
    public SearchResult? Current => CurrentIndex >= 0 && CurrentIndex < _results.Count ? _results[CurrentIndex] : null;

    public void SetTerm(string? term)
    {
        Term = term ?? string.Empty;
        CurrentIndex = -1;
        _results = FindAll(_buffer, Term);
    }

    /// <summary>Recalcula os resultados (ex.: após edição), mantendo o índice dentro do limite.</summary>
    public void Refresh()
    {
        _results = FindAll(_buffer, Term);
        if (CurrentIndex >= _results.Count) CurrentIndex = _results.Count - 1;
    }

    public SearchResult? Next()
    {
        if (_results.Count == 0) return null;
        CurrentIndex = (CurrentIndex + 1) % _results.Count;
        return _results[CurrentIndex];
    }

    public SearchResult? Previous()
    {
        if (_results.Count == 0) return null;
        CurrentIndex = CurrentIndex <= 0 ? _results.Count - 1 : CurrentIndex - 1;
        return _results[CurrentIndex];
    }

    /// <summary>Seleciona a primeira ocorrência em ou após (line, col), com wrap.</summary>
    public SearchResult? MoveToNearest(int line, int col)
    {
        if (_results.Count == 0) return null;
        int idx = _results.FindIndex(r => r.Line > line || (r.Line == line && r.Column >= col));
        CurrentIndex = idx < 0 ? 0 : idx;
        return _results[CurrentIndex];
    }

    public static List<SearchResult> FindAll(TextBuffer buffer, string? term)
    {
        var results = new List<SearchResult>();
        if (string.IsNullOrEmpty(term)) return results;

        for (int i = 0; i < buffer.LineCount; i++)
        {
            var line = buffer.GetLineSpan(i);
            int offset = 0;
            while (offset <= line.Length - term.Length)
            {
                int idx = line.Slice(offset).IndexOf(term, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) break;
                results.Add(new SearchResult(i, offset + idx, term.Length));
                offset += idx + term.Length;
            }
        }
        return results;
    }

    /// <summary>
    /// Primeira ocorrência em ou após (startLine, startCol); se não houver, dá a volta e devolve
    /// a primeira ocorrência do documento que começa antes do ponto de partida.
    /// startLine/startCol fora do buffer são ajustados (linha &gt;= LineCount recomeça do início).
    /// </summary>
    public static (int line, int col)? FindNext(TextBuffer buffer, string? query, int startLine, int startCol)
    {
        if (string.IsNullOrEmpty(query)) return null;

        int count = buffer.LineCount;
        if (startLine < 0) { startLine = 0; startCol = 0; }
        else if (startLine >= count) { startLine = count; startCol = 0; }
        startCol = Math.Max(startCol, 0);

        for (int l = startLine; l < count; l++)
        {
            var line = buffer.GetLineSpan(l);
            int from = l == startLine ? Math.Min(startCol, line.Length) : 0;
            int idx = line.Slice(from).IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) return (l, from + idx);
        }

        int lastWrapLine = Math.Min(startLine, count - 1);
        for (int l = 0; l <= lastWrapLine; l++)
        {
            var line = buffer.GetLineSpan(l);
            int idx = line.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) continue;
            if (l == startLine && idx >= startCol) break;
            return (l, idx);
        }
        return null;
    }
}
