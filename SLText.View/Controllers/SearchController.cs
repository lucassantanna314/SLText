using SLText.Core.Documents;
using SLText.Core.Editing;
using SLText.Core.Engine.Model;
using SLText.View.Components;

namespace SLText.View.Controllers;

/// <summary>
/// Busca no arquivo (Ctrl+F). Única implementação da lógica: usa <see cref="SearchSession"/> para
/// os resultados (destacados no editor) e para o "próximo" com wrap.
/// </summary>
public sealed class SearchController
{
    private readonly DocumentManager _documents;
    private readonly SearchComponent _search;
    private readonly EditorComponent _editor;

    public SearchController(DocumentManager documents, SearchComponent search, EditorComponent editor, EditorRequests requests)
    {
        _documents = documents;
        _search = search;
        _editor = editor;

        requests.SearchRequested += Open;
        // Resultados pertencem ao buffer da aba em que a busca foi feita.
        documents.ActiveChanged += _ => _editor.SetSearchResults(Array.Empty<SearchResult>());
    }

    public bool IsOpen => _search.IsVisible;
    public string Term => _search.SearchText;

    public void Open()
    {
        _search.IsVisible = true;
        _search.Clear();
    }

    /// <summary>Fecha a busca, limpa o destaque e a seleção.</summary>
    public void Close()
    {
        _search.IsVisible = false;
        _editor.SetSearchResults(Array.Empty<SearchResult>());
        _documents.Active.Cursor.ClearSelection();
    }

    public void TypeChar(char c)
    {
        _search.HandleInput(c.ToString(), false);
        Refresh();
    }

    public void Backspace()
    {
        _search.HandleInput("", true);
        Refresh();
    }

    /// <summary>Enter: seleciona a próxima ocorrência depois do cursor, ou volta ao início.</summary>
    public void Next()
    {
        var doc = _documents.Active;
        string term = _search.SearchText;

        var next = SearchSession.FindNext(doc.Buffer, term, doc.Cursor.Line, doc.Cursor.Column + 1)
                   ?? SearchSession.FindNext(doc.Buffer, term, 0, 0);
        if (!next.HasValue) return;

        doc.Cursor.SetSelection(next.Value.line, next.Value.col, next.Value.line, next.Value.col + term.Length);
        _editor.RequestScrollToCursor();
    }

    /// <summary>Recalcula os resultados do termo atual e seleciona a primeira ocorrência.</summary>
    private void Refresh()
    {
        var doc = _documents.Active;
        string term = _search.SearchText;

        var session = new SearchSession(doc.Buffer);
        session.SetTerm(term);
        _editor.SetSearchResults(session.Results);

        if (session.Results.Count == 0) return;

        var first = session.Results[0];
        doc.Cursor.SetPosition(first.Line, first.Column);
        _editor.RequestScrollToCursor();
        doc.Cursor.SetSelection(first.Line, first.Column, first.Line, first.Column + term.Length);
    }
}
