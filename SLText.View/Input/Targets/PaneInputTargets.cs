using Silk.NET.Input;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.UI.Input;
using SLText.Core.Abstractions;

namespace SLText.View.Input.Targets;

/// <summary>Terminal: só trata teclas/caracteres quando focado e visível; hit-test do corpo e do divisor.</summary>
public sealed class TerminalInputTarget : InputTargetBase
{
    private readonly TerminalComponent _terminal;
    private readonly FocusManager _focus;
    private readonly Func<float> _explorerWidth;

    public TerminalInputTarget(TerminalComponent terminal, FocusManager focus, Func<float> explorerWidth)
    {
        _terminal = terminal;
        _focus = focus;
        _explorerWidth = explorerWidth;
    }

    private bool IsActive => _focus.IsPane(FocusTarget.Terminal) && _terminal.IsVisible;

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        if (!IsActive) return false;

        if (key == Key.Up || key == Key.Down) { _terminal.HandleSpecialKey(key); return true; }
        if (key == Key.Escape) { _focus.Release(FocusTarget.Terminal); return true; }
        if (key == Key.Enter) { _terminal.HandleKeyDown("\n"); return true; }
        if (key == Key.Backspace) { _terminal.HandleKeyDown("Backspace"); return true; }
        if (KeyClassifier.IsNavigationOnly(key)) return true;

        // Com Ctrl, o atalho segue para o restante da cadeia.
        return !ctrl;
    }

    public override bool HandleChar(char c, bool ctrl)
    {
        if (!IsActive) return false;
        _terminal.HandleKeyDown(c.ToString());
        return true;
    }

    public override bool HandleMouse(float x, float y, MouseButton button)
    {
        if (!_terminal.IsVisible) return false;

        if (_terminal.Bounds.Contains(x, y))
        {
            _focus.SetPane(FocusTarget.Terminal);
            _terminal.OnMouseDown(x, y);
            return true;
        }

        // Divisor (redimensionar altura do terminal).
        if (_terminal.Bounds.Top - y <= TerminalComponent.ResizeZoneHeight && x > _explorerWidth())
        {
            _terminal.OnMouseDown(x, y);
            return true;
        }

        return false;
    }
}

/// <summary>Explorer: busca por teclado quando focado; clique no painel, na borda de resize e fora dele.</summary>
public sealed class ExplorerInputTarget : InputTargetBase
{
    private readonly FileExplorerComponent _explorer;
    private readonly FocusManager _focus;

    public ExplorerInputTarget(FileExplorerComponent explorer, FocusManager focus)
    {
        _explorer = explorer;
        _focus = focus;
    }

    /// <summary>Arrasto da borda de redimensionamento em andamento (encerrado pelo MouseUp do host).</summary>
    public bool IsResizing { get; set; }

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        if (!_focus.IsPane(FocusTarget.Explorer)) return false;

        if (key == Key.Escape)
        {
            _focus.Release(FocusTarget.Explorer);
            _explorer.ClearSearch();
        }

        if (key == Key.Backspace) _explorer.HandleSearchInput("", true);
        return true;
    }

    public override bool HandleChar(char c, bool ctrl)
    {
        if (!_focus.IsPane(FocusTarget.Explorer)) return false;
        _explorer.HandleSearchInput(c.ToString(), false);
        return true;
    }

    public override bool HandleMouse(float x, float y, MouseButton button)
    {
        if (_explorer.IsVisible && _explorer.IsOnResizeBorder(x))
        {
            IsResizing = true;
            return true;
        }

        if (_explorer.IsVisible && _explorer.Bounds.Contains(x, y))
        {
            if (y < _explorer.Bounds.Top + 40)
            {
                _focus.SetPane(FocusTarget.Explorer);
            }
            else
            {
                _focus.Release(FocusTarget.Explorer);
                _explorer.OnMouseDown(x, y);
            }
            return true;
        }

        // Clique fora do explorer encerra a busca; segue para as abas/editor.
        if (_focus.IsPane(FocusTarget.Explorer))
        {
            _explorer.ClearSearch();
            _focus.Release(FocusTarget.Explorer);
        }
        return false;
    }
}

/// <summary>Barra de status: seletor e botão de execução.</summary>
public sealed class StatusBarInputTarget : InputTargetBase
{
    private readonly StatusBarComponent _bar;
    private readonly Action _openSelector;
    private readonly Action _execute;

    public StatusBarInputTarget(StatusBarComponent bar, Action openSelector, Action execute)
    {
        _bar = bar;
        _openSelector = openSelector;
        _execute = execute;
    }

    public override bool HandleMouse(float x, float y, MouseButton button)
    {
        if (_bar.SelectorBounds.Contains(x, y)) { _openSelector(); return true; }
        if (_bar.PlayButtonBounds.Contains(x, y)) { _execute(); return true; }
        return false;
    }
}

/// <summary>Abas: selecionar (guardando o scroll da aba atual) ou fechar pelo botão ×.</summary>
public sealed class TabsInputTarget : InputTargetBase
{
    private readonly TabComponent _tabs;
    private readonly DocumentManager _documents;
    private readonly EditorComponent _editor;
    private readonly DocumentController _controller;

    public TabsInputTarget(TabComponent tabs, DocumentManager documents, EditorComponent editor,
        DocumentController controller)
    {
        _tabs = tabs;
        _documents = documents;
        _editor = editor;
        _controller = controller;
    }

    public override bool HandleMouse(float x, float y, MouseButton button)
    {
        if (_tabs.HitTest(x, y) is not { } hit) return false;

        if (hit.IsCloseButton)
        {
            _documents.Select(hit.Index);
            _controller.CloseActive();
            return true;
        }

        if (_documents.ActiveOrNull != null)
        {
            _documents.Active.SavedScrollX = _editor.ScrollX;
            _documents.Active.SavedScrollY = _editor.ScrollY;
        }

        _controller.SelectTab(hit.Index);
        _tabs.EnsureActiveTabVisible();
        return true;
    }
}

/// <summary>Editor: último da cadeia. Atalhos, colar/copiar, texto e clique (inclui seleção via MouseHandler).</summary>
public sealed class EditorInputTarget : InputTargetBase
{
    private readonly EditorComponent _editor;
    private readonly InputHandler _input;
    private readonly DocumentManager _documents;
    private readonly MouseHandler _mouse;
    private readonly IClipboard _clipboard;

    public EditorInputTarget(EditorComponent editor, InputHandler input, DocumentManager documents, MouseHandler mouse,
        IClipboard clipboard)
    {
        _clipboard = clipboard;
        _editor = editor;
        _input = input;
        _documents = documents;
        _mouse = mouse;
    }

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt)
    {
        string? mappedKey = KeyboardMapper.Normalize(key);
        if (mappedKey == null) return true;

        if (ctrl && key == Key.C) { _input.HandleCopy(); return true; }
        if (ctrl && key == Key.V)
        {
            string? text = ReadClipboard();
            if (!string.IsNullOrEmpty(text))
            {
                _input.HandlePaste(text);
                _documents.Active.IsDirty = true;
            }
            return true;
        }

        // Só marca sujo quando o texto realmente mudou (Shift/Alt/Esc/F5... não editam).
        var doc = KeyClassifier.IsNavigationOnly(key) ? null : _documents.ActiveOrNull;
        string? before = doc?.Buffer.GetAllText();

        _input.HandleShortcut(ctrl, shift, mappedKey);
        _editor.RequestScrollToCursor();

        if (doc != null && !string.Equals(before, doc.Buffer.GetAllText(), StringComparison.Ordinal))
            doc.IsDirty = true;
        return true;
    }

    private string? ReadClipboard()
    {
        try { return _clipboard.GetText(); }
        catch (Exception) { return null; }   // clipboard indisponível (ex.: Linux sem xclip/wl-paste)
    }

    public override bool HandleChar(char c, bool ctrl)
    {
        var activeTab = _documents.ActiveOrNull;
        if (activeTab == null) return true;

        _input.HandleTextInput(c);
        activeTab.IsDirty = true;  // o título é atualizado por DocumentDirtyChanged
        return true;
    }

    public override bool HandleMouse(float x, float y, MouseButton button)
    {
        if (!_editor.Bounds.Contains(x, y)) return false;
        if (_editor.OnMouseDown(x, y)) return true;
        _mouse.OnMouseDown(x, y, button);
        return true;
    }
}
