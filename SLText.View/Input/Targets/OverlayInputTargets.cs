using Silk.NET.Input;
using SLText.View.Components;
using SLText.View.Controllers;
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

/// <summary>Busca no arquivo (overlay): consome tudo enquanto visível; a lógica é do <see cref="SearchController"/>.</summary>
public sealed class SearchInputTarget : InputTargetBase
{
    private readonly SearchController _search;

    public SearchInputTarget(SearchController search) => _search = search;

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        if (!_search.IsOpen) return false;

        if (key == Key.Escape) _search.Close();
        else if (key == Key.Backspace) _search.Backspace();
        else if (key == Key.Enter) _search.Next();
        return true;
    }

    public override bool HandleChar(char c, bool ctrl)
    {
        if (!_search.IsOpen) return false;
        _search.TypeChar(c);
        return true;
    }
}
