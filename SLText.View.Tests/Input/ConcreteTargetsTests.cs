using Silk.NET.Input;
using SkiaSharp;
using SLText.Core.Engine.Model;
using SLText.View.Composition;
using SLText.View.Input;
using SLText.View.Input.Targets;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Input;

/// <summary>Alvos concretos de Input/Targets exercitados pelo grafo real.</summary>
public class ConcreteTargetsTests
{
    private static TestApp NewT(Action<TestApp>? arrange = null) => TestApp.Create(null, arrange);

    // ---------- Editor ----------

    [Fact]
    public void Editor_Typing_MarksDirty_AndBackspaceDeletes()
    {
        var app = NewT().App;
        app.Type("abc");
        app.Key(Key.Backspace);
        Assert.Equal("ab", app.Text());
        Assert.True(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Editor_NavigationKeys_DoNotMarkDirty()
    {
        var app = NewT().App;
        foreach (var k in new[] { Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.PageUp, Key.PageDown })
            app.Key(k);
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Editor_CtrlShortcuts_DoNotMarkDirty()
    {
        var app = NewT().App;
        app.Key(Key.A, ctrl: true);
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Theory]
    [InlineData(Key.ShiftLeft)]
    [InlineData(Key.AltLeft)]
    [InlineData(Key.Escape)]
    [InlineData(Key.F5)]
    public void Editor_NonEditingKeys_DoNotMarkDocumentDirty(Key key)
    {
        var app = NewT().App;
        app.Key(key);
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Editor_EditingKeys_MarkDirtyOnlyWhenTextChanges()
    {
        var app = NewT().App;
        app.Key(Key.Backspace);                       // nada para apagar
        Assert.False(app.Documents.Active.IsDirty);
        app.Key(Key.Enter);
        Assert.True(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Editor_Enter_InsertsNewline_AndTab_InsertsFourSpaces()
    {
        var app = NewT().App;
        app.Type("a");
        app.Key(Key.Enter);
        app.Key(Key.Tab);
        Assert.Equal("a\n    ", app.Text());
    }

    [Fact]
    public void Editor_Selection_ShiftArrows_ThenDeleteKey()
    {
        var app = NewT().App;
        app.Type("abcd");
        app.Key(Key.Left, shift: true);
        app.Key(Key.Left, shift: true);
        Assert.True(app.Documents.Active.Cursor.HasSelection);
        app.Key(Key.Delete);
        Assert.Equal("ab", app.Text());
    }

    [Fact]
    public void Editor_CtrlC_CopiesSelectionToClipboard_ViaFake()
    {
        var t = NewT();
        var app = t.App;
        app.Type("hello");
        app.Key(Key.A, ctrl: true);
        app.Key(Key.C, ctrl: true);
        Assert.Equal("hello", t.Clipboard.Text);
        Assert.Equal("hello", app.Text());
    }

    [Fact]
    public void Editor_CtrlX_CutsSelection()
    {
        var t = NewT();
        var app = t.App;
        app.Type("hello");
        app.Key(Key.A, ctrl: true);
        app.Key(Key.X, ctrl: true);
        Assert.Equal("hello", t.Clipboard.Text);
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void Editor_Mouse_ClickInsideBounds_MovesCursor_AndOutsideIsIgnored()
    {
        var app = NewT().App;
        app.Layout();
        app.Documents.Active.Buffer.LoadText("hello\nworld");
        float x = app.Editor.Bounds.Left + app.Editor.GetGutterWidth() + 600;
        float y = app.Editor.Bounds.Top + 5;

        Assert.True(app.Click(x, y));          // clique à direita do texto: fim da linha 0
        Assert.Equal(0, app.Documents.Active.Cursor.Line);
        Assert.Equal(5, app.Documents.Active.Cursor.Column);

        // Fora de qualquer componente (barra de status): ninguém consome.
        Assert.False(app.Click(5, 590));
    }

    [Fact]
    public void Editor_Mouse_ClickAboveEditor_InTabsRowWithoutTab_NotConsumed()
    {
        var app = NewT().App;
        app.Layout();
        Assert.False(app.Click(500, 10));  // área vazia da barra de abas (só 1 aba)
    }

    // ---------- Tabs ----------

    [Fact]
    public void Tabs_Click_SelectsTab_SavesScrollOfPreviousActive()
    {
        var t = NewT();
        var app = t.App;
        app.Layout();
        app.DocumentController.Open(null);       // 2 abas, ativa = 1
        app.Editor.SetScroll(12, 34);

        Assert.True(app.Click(10, 10));          // aba 0, corpo
        Assert.Equal(0, app.Documents.ActiveIndex);
        Assert.Equal(12, app.Documents.Documents[1].SavedScrollX);
        Assert.Equal(34, app.Documents.Documents[1].SavedScrollY);
    }

    [Fact]
    public void Tabs_ClickOnClose_ClosesThatTab()
    {
        var app = NewT().App;
        app.Layout();
        app.DocumentController.Open(null);
        app.Documents.Documents[0].Buffer.LoadText("zero");

        Assert.True(app.Click(110, 10));         // botão × da aba 0 (> 100px)
        Assert.Single(app.Documents.Documents);
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void Tabs_ClickOnClose_OfDirtyTab_AsksBeforeClosing()
    {
        var app = NewT().App;
        app.Layout();
        app.DocumentController.Open(null);
        app.Documents.Documents[0].IsDirty = true;

        Assert.True(app.Click(110, 10));
        Assert.True(app.Modal.IsVisible);
        Assert.Equal(2, app.Documents.Documents.Count);
        Assert.Equal(0, app.Documents.ActiveIndex);   // o clique já ativou a aba alvo
    }

    // ---------- StatusBar ----------

    private static void RenderStatusBar(EditorApp app) =>
        AppDriver.Render(c => app.StatusBar.Render(c)).Dispose();

    [Fact]
    public void StatusBar_SelectorClick_OpensRunSelector()
    {
        var app = NewT().App;
        app.Layout();
        RenderStatusBar(app);
        app.Runner.SetConfigurations(new[] { new RunConfiguration { Name = "Dev", Command = "dotnet run" } });
        var r = app.StatusBar.SelectorBounds;

        Assert.True(app.Click(r.MidX, r.MidY));
        Assert.True(app.Palette.IsVisible);
        Assert.Equal("Dev", app.Palette.GetSelectedCommand()!.Name);
    }

    [Fact]
    public void StatusBar_PlayClick_WithoutActiveConfig_IsConsumedAndRunsNothing()
    {
        var t = NewT();
        var app = t.App;
        app.Layout();
        RenderStatusBar(app);
        int starts = t.Processes.StartCalls.Count;
        var r = app.StatusBar.PlayButtonBounds;

        Assert.True(app.Click(r.MidX, r.MidY));
        Assert.Equal(starts, t.Processes.StartCalls.Count);
        Assert.False(app.Terminal.IsVisible);
    }

    // ---------- Explorer ----------

    [Fact]
    public void Explorer_Keys_WhenFocused_ConsumeEverything_EscapeReleasesAndClears()
    {
        var app = NewT().App;
        app.Focus.SetPane(FocusTarget.Explorer);
        app.Type("ab");
        app.Key(Key.Backspace);
        Assert.Equal("a", app.Explorer.SearchText);

        Assert.True(app.Key(Key.B, ctrl: true));    // atalhos globais também ficam presos (preservado)
        Assert.False(app.Explorer.IsVisible);

        Assert.True(app.Key(Key.Escape));
        Assert.Equal("", app.Explorer.SearchText);
        Assert.True(app.Focus.IsPane(FocusTarget.Editor));
    }

    [Fact]
    public void Explorer_Keys_WhenNotFocused_DoNotConsume()
    {
        var app = NewT().App;
        var target = new ExplorerInputTarget(app.Explorer, app.Focus);
        Assert.False(target.HandleKey(Key.A, false, false, false));
        Assert.False(target.HandleChar('a', false));
    }

    [Fact]
    public void Explorer_Mouse_HeaderFocusesSearch_BodyReleasesFocus()
    {
        var t = NewT(x => x.Fs.AddDirectory("/proj"));
        var app = t.App;
        app.Explorer.SetRootDirectory("/proj");
        app.Layout(explorer: true);

        Assert.True(app.Click(100, 10));            // y < Top + 40
        Assert.True(app.Focus.IsPane(FocusTarget.Explorer));

        Assert.True(app.Click(100, 200));           // corpo
        Assert.True(app.Focus.IsPane(FocusTarget.Editor));
    }

    [Fact]
    public void Explorer_Mouse_OnResizeBorder_StartsResizing()
    {
        var app = NewT().App;
        app.Layout(explorer: true);
        var target = new ExplorerInputTarget(app.Explorer, app.Focus);

        Assert.True(target.HandleMouse(app.Explorer.Bounds.Right + 2, 100, MouseButton.Left));
        Assert.True(target.IsResizing);
    }

    [Fact]
    public void Explorer_Mouse_Hidden_IgnoresClicks()
    {
        var app = NewT().App;
        app.Layout(explorer: false);
        var target = new ExplorerInputTarget(app.Explorer, app.Focus);
        Assert.False(target.HandleMouse(0, 100, MouseButton.Left));
        Assert.False(target.IsResizing);
    }

    [Fact]
    public void Explorer_Mouse_ClickOutsideWhileSearching_ClearsSearchAndFallsThrough()
    {
        var app = NewT().App;
        app.Layout(explorer: true);
        app.Focus.SetPane(FocusTarget.Explorer);
        app.Type("xx");

        app.Click(500, 200);                         // editor
        Assert.Equal("", app.Explorer.SearchText);
        Assert.True(app.Focus.IsPane(FocusTarget.Editor));
    }

    // ---------- Terminal ----------

    [Fact]
    public void Terminal_Keys_EscapeReleasesFocus_EnterAndBackspaceReachShell()
    {
        var t = NewT();
        var app = t.App;
        app.Workspace.ToggleTerminal();
        app.Type("ls");
        app.Key(Key.Backspace);
        app.Key(Key.Enter);

        var written = t.Processes.Last!.Written;
        Assert.Equal(new[] { "l", "s", "\x7f", "\n" }, written);

        Assert.True(app.Key(Key.Escape));
        Assert.True(app.Focus.IsPane(FocusTarget.Editor));
    }

    [Fact]
    public void Terminal_Keys_NavigationOnlyConsumed_CtrlFallsThrough_OtherKeysConsumed()
    {
        var app = NewT().App;
        app.Workspace.ToggleTerminal();
        Assert.True(app.Key(Key.Left));
        Assert.True(app.Key(Key.Home));
        Assert.True(app.Key(Key.F1));                 // sem Ctrl: consumida
        Assert.False(app.Documents.Active.IsDirty);   // não chegou ao editor

        app.Key(Key.A, ctrl: true);                   // Ctrl: segue; editor trata (Select All)
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Terminal_Keys_NotFocused_OrHidden_DoNotConsume()
    {
        var app = NewT().App;
        var target = new TerminalInputTarget(app.Terminal, app.Focus, () => 0);
        Assert.False(target.HandleKey(Key.A, false, false, false));

        app.Workspace.ToggleTerminal();
        app.Terminal.IsVisible = false;
        Assert.False(target.HandleKey(Key.A, false, false, false));
        Assert.False(target.HandleChar('a', false));
    }

    [Fact]
    public void Terminal_Mouse_ClickInsideFocusesIt()
    {
        var app = NewT().App;
        app.Layout(terminal: true);
        Assert.True(app.Click(400, app.Terminal.Bounds.Top + 100));
        Assert.True(app.Focus.IsPane(FocusTarget.Terminal));
    }

    [Fact]
    public void Terminal_Mouse_ClickInEditor_ReleasesTerminalFocus()
    {
        var app = NewT().App;
        app.Layout(terminal: true);
        app.Focus.SetPane(FocusTarget.Terminal);
        app.Documents.Active.Buffer.LoadText("x");

        app.Click(400, 100);                          // longe do divisor
        Assert.True(app.Focus.IsPane(FocusTarget.Editor));
    }

    [Fact]
    public void Terminal_Mouse_DividerZone_IsOnlyAFewPixels_EditorKeepsTheRest()
    {
        var app = NewT().App;
        app.Layout(terminal: true);
        var target = new TerminalInputTarget(app.Terminal, app.Focus, () => 0);
        Assert.True(target.HandleMouse(400, app.Terminal.Bounds.Top - 2, MouseButton.Left));   // divisor
        Assert.False(target.HandleMouse(400, app.Terminal.Bounds.Top - 10, MouseButton.Left)); // editor
    }

    [Fact]
    public void Terminal_Mouse_DividerZone_OverExplorerColumn_IsNotTerminalDivider()
    {
        var app = NewT().App;
        app.Layout(explorer: true, terminal: true);
        var target = new TerminalInputTarget(app.Terminal, app.Focus, () => app.Explorer.Width);
        Assert.False(target.HandleMouse(100, app.Terminal.Bounds.Top - 5, MouseButton.Left));
    }

    [Fact]
    public void Terminal_Mouse_Hidden_DoesNotConsume()
    {
        var app = NewT().App;
        app.Layout();
        var target = new TerminalInputTarget(app.Terminal, app.Focus, () => 0);
        Assert.False(target.HandleMouse(400, 500, MouseButton.Left));
    }

    // ---------- Overlays (Search) ----------

    [Fact]
    public void Search_Target_NotOpen_DoesNotConsume()
    {
        var app = NewT().App;
        var target = new SearchInputTarget(app.Search);
        Assert.False(target.HandleKey(Key.A, false, false, false));
        Assert.False(target.HandleChar('a', false));
    }

    [Fact]
    public void Modal_Target_NotVisible_DoesNotConsumeKeys()
    {
        var app = NewT().App;
        var target = new ModalInputTarget(app.Modal);
        Assert.False(target.HandleKey(Key.Enter, false, false, false));
    }

    [Fact]
    public void Palette_Target_Hidden_IgnoresPlainKeysAndChars()
    {
        var app = NewT().App;
        bool opened = false;
        var target = new PaletteInputTarget(app.Palette, () => opened = true);
        Assert.False(target.HandleKey(Key.Enter, false, false, false));
        Assert.False(target.HandleChar('a', false));
        Assert.False(opened);
        Assert.True(target.HandleKey(Key.P, true, true, false));
        Assert.True(opened);
    }

    [Fact]
    public void Palette_Target_CtrlP_WithoutShift_DoesNotOpen()
    {
        var app = NewT().App;
        app.Key(Key.P, ctrl: true);  // chega ao editor, não abre paleta
        Assert.False(app.Palette.IsVisible);
    }

    // ---------- Router completo, mouse com modal ----------

    [Fact]
    public void Mouse_ModalVisible_ClickOnEditor_IsHandledByModalViaMouseHandler()
    {
        var app = NewT().App;
        app.Layout();
        app.Documents.Active.Buffer.LoadText("abc");
        app.Modal.Show("t", "m");
        // O clique chega ao Editor (cadeia de mouse não tem alvo de modal) e o MouseHandler o entrega ao modal.
        Assert.True(app.Click(400, 100));
        Assert.Equal(0, app.Documents.Active.Cursor.Column);
    }
}
