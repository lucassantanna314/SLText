using SkiaSharp;
using SLText.Core.Documents;
using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.Layout;

namespace SLText.View.UI;

/// <summary>Um quadro: calcula o layout e desenha os componentes na ordem de empilhamento.</summary>
public sealed class FrameRenderer
{
    private readonly ThemeController _themes;
    private readonly DocumentManager _documents;
    private readonly EditorComponent _editor;
    private readonly StatusBarComponent _statusBar;
    private readonly FileExplorerComponent _explorer;
    private readonly TabComponent _tabs;
    private readonly TerminalComponent _terminal;
    private readonly ModalComponent _modal;
    private readonly SearchComponent _search;
    private readonly CommandPaletteComponent _palette;

    public FrameRenderer(ThemeController themes, DocumentManager documents, EditorComponent editor,
        StatusBarComponent statusBar, FileExplorerComponent explorer, TabComponent tabs, TerminalComponent terminal,
        ModalComponent modal, SearchComponent search, CommandPaletteComponent palette)
    {
        _themes = themes;
        _documents = documents;
        _editor = editor;
        _statusBar = statusBar;
        _explorer = explorer;
        _tabs = tabs;
        _terminal = terminal;
        _modal = modal;
        _search = search;
        _palette = palette;
    }

    public void Update(double dt)
    {
        _editor.Update(dt);
        if (_terminal.IsVisible) _terminal.Update(dt);
    }

    public void Render(SKCanvas canvas, float width, float height)
    {
        var theme = _themes.Current;
        canvas.Clear(theme.Background);

        var layout = LayoutManager.Compute(new LayoutInput(
            width, height,
            _explorer.IsVisible, _explorer.Width,
            _terminal.IsVisible, _terminal.Height,
            _tabs.GetRequiredHeight()));

        _explorer.Bounds = layout.Explorer;
        _explorer.Render(canvas);

        _tabs.Bounds = layout.Tabs;
        _tabs.Render(canvas);

        if (_documents.ActiveOrNull != null)
        {
            if (_terminal.IsVisible)
            {
                _terminal.Bounds = layout.Terminal;
                _terminal.Render(canvas);
            }

            _editor.Bounds = layout.Editor;
            _editor.Render(canvas);
        }

        _statusBar.Bounds = layout.StatusBar;
        _statusBar.Render(canvas);

        if (_modal.IsVisible) _modal.Render(canvas, layout.Overlay, theme);
        if (_search.IsVisible) _search.Render(canvas, layout.Overlay, theme);

        if (_palette.IsVisible)
        {
            _palette.Bounds = layout.Overlay;
            _palette.Render(canvas);
        }
    }
}
