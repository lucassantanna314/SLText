using Silk.NET.Input;
using SLText.Core.Documents;
using SLText.View.Components;
using SLText.View.UI.Input;

namespace SLText.View.Input.Targets;

/// <summary>Modal: consome teclas/caracteres enquanto visível (ou recém-fechado, para engolir o caractere do Enter).</summary>
public sealed class ModalInputTarget : InputTargetBase
{
    private readonly ModalComponent _modal;
    public ModalInputTarget(ModalComponent modal) => _modal = modal;

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        if (!_modal.IsVisible) return false;
        string? mapped = KeyboardMapper.Normalize(key);
        if (mapped == null) return true;
        return _modal.HandleKeyDown(mapped);
    }

    public override bool HandleChar(char c, bool ctrl) => _modal.IsVisible || _modal.IsRecentlyClosed;
}

/// <summary>Paleta de comandos: navegação/execução quando visível e o atalho global Ctrl+Shift+P.</summary>
public sealed class PaletteInputTarget : InputTargetBase
{
    private readonly CommandPaletteComponent _palette;
    private readonly Action _open;

    public PaletteInputTarget(CommandPaletteComponent palette, Action open)
    {
        _palette = palette;
        _open = open;
    }

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        if (_palette.IsVisible)
        {
            if (key == Key.Escape) { _palette.IsVisible = false; return true; }
            if (key == Key.Up) { _palette.MoveSelection(-1); return true; }
            if (key == Key.Down) { _palette.MoveSelection(1); return true; }
            if (key == Key.Backspace) { _palette.HandleInput("", true); return true; }
            if (key == Key.Enter)
            {
                var cmd = _palette.GetSelectedCommand();
                if (cmd != null)
                {
                    _palette.IsVisible = false;
                    cmd.Action.Invoke();
                }
                return true;
            }
        }

        if (ctrl && shift && key == Key.P)
        {
            _open();
            return true;
        }

        return false;
    }

    public override bool HandleChar(char c, bool ctrl)
    {
        if (!_palette.IsVisible) return false;
        _palette.HandleInput(c.ToString(), false);
        return true;
    }
}

/// <summary>Busca no arquivo (overlay): consome tudo enquanto visível.</summary>
public sealed class SearchInputTarget : InputTargetBase
{
    private readonly SearchComponent _search;
    private readonly EditorComponent _editor;
    private readonly DocumentManager _documents;

    public SearchInputTarget(SearchComponent search, EditorComponent editor, DocumentManager documents)
    {
        _search = search;
        _editor = editor;
        _documents = documents;
    }

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        if (!_search.IsVisible) return false;

        var buffer = _documents.Active.Buffer;
        var cursor = _documents.Active.Cursor;

        if (key == Key.Escape)
        {
            _search.IsVisible = false;
            _editor.PerformSearch("");
            cursor.ClearSelection();
            return true;
        }

        if (key == Key.Backspace)
        {
            _search.HandleInput("", true);
            _editor.PerformSearch(_search.SearchText);

            var searchResult = buffer.FindNext(_search.SearchText, cursor.Line, 0);
            if (searchResult.HasValue)
            {
                cursor.SetSelection(searchResult.Value.line, searchResult.Value.col,
                    searchResult.Value.line, searchResult.Value.col + _search.SearchText.Length);
            }
            return true;
        }

        if (key == Key.Enter)
        {
            // Procura a partir da posição atual do cursor + 1; senão, volta ao início.
            var next = buffer.FindNext(_search.SearchText, cursor.Line, cursor.Column + 1)
                       ?? buffer.FindNext(_search.SearchText, 0, 0);
            if (next.HasValue)
            {
                cursor.SetSelection(next.Value.line, next.Value.col,
                    next.Value.line, next.Value.col + _search.SearchText.Length);
                _editor.RequestScrollToCursor();
            }
        }

        return true;
    }

    public override bool HandleChar(char c, bool ctrl)
    {
        if (!_search.IsVisible) return false;

        var active = _documents.Active;
        _search.HandleInput(c.ToString(), false);
        _editor.PerformSearch(_search.SearchText);

        var firstMatch = active.Buffer.FindNext(_search.SearchText, active.Cursor.Line, active.Cursor.Column);
        if (firstMatch.HasValue)
        {
            active.Cursor.SetSelection(firstMatch.Value.line, firstMatch.Value.col,
                firstMatch.Value.line, firstMatch.Value.col + _search.SearchText.Length);
        }
        return true;
    }
}
