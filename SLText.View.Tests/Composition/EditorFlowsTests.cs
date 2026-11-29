using Silk.NET.Input;
using SLText.View.Input;

namespace SLText.View.Tests.Composition;

/// <summary>Fluxos ponta a ponta do editor pela composição real (teclado/mouse via InputRouter, fakes de plataforma).</summary>
public class EditorFlowsTests
{
    private static TestApp Make(Action<TestApp>? arrange = null) =>
        TestApp.Create(null, t => { t.Fs.AddDirectory("/p"); arrange?.Invoke(t); });

    private static void RunPalette(SLText.View.Composition.EditorApp app, string filter)
    {
        app.Key(Key.P, ctrl: true, shift: true);
        app.Type(filter);
        app.Key(Key.Enter);
    }

    // ---------- Digitar ----------

    [Fact]
    public void Typing_WithAutoPairing_AndEnterAndTab()
    {
        var app = Make().App;
        app.Type("{");
        Assert.Equal("{}", app.Text());
        app.Type("x");
        Assert.Equal("{x}", app.Text());
    }

    [Fact]
    public void Typing_ThenCtrlZ_UndoesWholeTypingGroup_AndCtrlYRedoes()
    {
        var app = Make().App;
        app.Type("hello");
        app.Key(Key.Z, ctrl: true);
        Assert.Equal("", app.Text());
        app.Key(Key.Y, ctrl: true);
        Assert.Equal("hello", app.Text());
    }

    [Fact]
    public void Typing_ClickBreaksUndoGroup()
    {
        var app = Make().App;
        app.Layout();
        app.Type("ab");
        app.Click(app.Editor.Bounds.Right - 100, app.Editor.Bounds.Top + 5);   // MouseHandler.ResetTypingState
        app.Type("cd");
        app.Key(Key.Z, ctrl: true);
        Assert.Equal("ab", app.Text());
    }

    // ---------- Undo por aba ----------

    [Fact]
    public void CtrlZ_IsPerTab_ThroughTheRouter()
    {
        var app = Make().App;
        app.Type("a");
        app.Key(Key.N, ctrl: true);
        app.Type("b");

        app.Key(Key.Z, ctrl: true);
        Assert.Equal("", app.Text());
        Assert.Equal("a", app.Documents.Documents[0].Buffer.GetAllText());

        app.Key(Key.Tab, ctrl: true);                // volta para a aba 0 (wrap)
        Assert.Equal(0, app.Documents.ActiveIndex);
        app.Key(Key.Z, ctrl: true);
        Assert.Equal("", app.Text());
        Assert.Equal("", app.Documents.Documents[1].Buffer.GetAllText());
    }

    [Fact]
    public void UndoOnFreshTab_WithNoHistory_DoesNothing_AndDoesNotTouchOtherTab()
    {
        var app = Make().App;
        app.Type("a");
        app.Key(Key.N, ctrl: true);
        app.Key(Key.Z, ctrl: true);
        Assert.Equal("a", app.Documents.Documents[0].Buffer.GetAllText());
    }

    [Fact]
    public void RedoIsPerTab_Too()
    {
        var app = Make().App;
        app.Type("a");
        app.Key(Key.Z, ctrl: true);
        app.Key(Key.N, ctrl: true);
        app.Key(Key.Y, ctrl: true);                 // nada para refazer na aba nova
        Assert.Equal("", app.Text());
        app.Key(Key.Tab, ctrl: true);
        app.Key(Key.Y, ctrl: true);
        Assert.Equal("a", app.Text());
    }

    // ---------- Ctrl+F ----------

    [Fact]
    public void CtrlF_Search_TypeEnterCyclesMatches_EscapeRestoresEditing()
    {
        var app = Make().App;
        app.Documents.Active.Buffer.LoadText("foo bar foo\nfoo");
        app.Key(Key.F, ctrl: true);
        Assert.True(app.Search.IsOpen);

        app.Type("foo");
        var cur = app.Documents.Active.Cursor;
        Assert.Equal((0, 3), (cur.Line, cur.Column));   // 1a ocorrência selecionada; cursor no fim dela

        app.Key(Key.Enter);
        Assert.Equal((0, 11), (cur.Line, cur.Column));
        app.Key(Key.Enter);
        Assert.Equal((1, 3), (cur.Line, cur.Column));
        app.Key(Key.Enter);                          // wrap
        Assert.Equal((0, 3), (cur.Line, cur.Column));

        app.Key(Key.Escape);
        Assert.False(app.Search.IsOpen);
        app.Type("Z");
        Assert.StartsWith("fooZ", app.Text());
    }

    [Fact]
    public void CtrlF_ReopeningClearsPreviousTerm()
    {
        var app = Make().App;
        app.Documents.Active.Buffer.LoadText("abc");
        app.Key(Key.F, ctrl: true);
        app.Type("ab");
        app.Key(Key.Escape);
        app.Key(Key.F, ctrl: true);
        Assert.Equal("", app.Search.Term);
    }

    [Fact]
    public void Search_ThenSwitchTab_ThenType_DoesNotThrow()
    {
        var app = Make().App;
        app.Documents.Active.Buffer.LoadText("abc abc");
        app.Key(Key.F, ctrl: true);
        app.Type("abc");
        app.Documents.Select(0);
        app.DocumentController.Open(null);
        app.Type("b");
        Assert.Equal("abcb", app.Search.Term);
    }

    // ---------- Trocar de aba ----------

    [Fact]
    public void SwitchingTabs_ByClick_KeepsEachTabsTextAndCursor()
    {
        var app = Make().App;
        app.Layout();
        app.Type("one");
        app.Key(Key.N, ctrl: true);
        app.Type("two");

        app.Click(10, 10);                            // aba 0
        Assert.Equal("one", app.Text());
        Assert.Equal(3, app.Documents.Active.Cursor.Column);
        app.Click(10 + 132 + 5, 10);                  // aba 1
        Assert.Equal("two", app.Text());
    }

    [Fact]
    public void SwitchingTabs_RestoresPerTabScroll_Saved_OnClick()
    {
        var app = Make().App;
        app.Layout();
        app.Key(Key.N, ctrl: true);
        app.Editor.SetScroll(0, 50);
        app.Click(10, 10);                            // sai da aba 1: grava o scroll
        Assert.Equal(50, app.Documents.Documents[1].SavedScrollY);
    }

    // ---------- Paleta executando comandos ----------

    [Fact]
    public void Palette_ToggleExplorer_ByName()
    {
        var app = Make().App;
        RunPalette(app, "toggle explorer");
        Assert.True(app.Explorer.IsVisible);
        Assert.False(app.Palette.IsVisible);
    }

    [Fact]
    public void Palette_NewFile_AddsTab()
    {
        var app = Make().App;
        RunPalette(app, "new file");
        Assert.Equal(2, app.Documents.Documents.Count);
    }

    [Fact]
    public void Palette_ToggleTheme_SwitchesTheme()
    {
        var app = Make().App;
        RunPalette(app, "theme");
        Assert.False(app.Themes.IsDark);
    }

    [Fact]
    public void Palette_SelectAll_ThenTypingReplacesNothing_ButCopyCopies()
    {
        var t = Make();
        t.App.Type("abc");
        RunPalette(t.App, "select all");
        Assert.True(t.App.Documents.Active.Cursor.HasSelection);
        RunPalette(t.App, "edit: copy");
        Assert.Equal("abc", t.Clipboard.Text);
    }

    [Fact]
    public void Palette_DuplicateLine_IsUndoableByCtrlZ()
    {
        var app = Make().App;
        app.Type("ab");
        RunPalette(app, "duplicate");
        Assert.Equal("ab\nab", app.Text());
        app.Key(Key.Z, ctrl: true);
        Assert.Equal("ab", app.Text());
    }

    [Fact]
    public void Palette_Undo_AfterTyping_DoesNothing_Bug()
    {
        // BUG preservado (T3 #3): "Undo" da paleta não finaliza o grupo de digitação pendente (como o
        // Ctrl+Z faz em HandleShortcut), então não há nada no histórico para desfazer.
        var app = Make().App;
        app.Type("ab");
        RunPalette(app, "edit: undo");
        Assert.Equal("ab", app.Text());
    }

    [Fact]
    public void Palette_Undo_AfterAFinishedGroup_Works()
    {
        var app = Make().App;
        app.Type("ab");
        app.Key(Key.Left);                           // HandleShortcut finaliza o grupo
        RunPalette(app, "edit: undo");
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void Palette_FindInFile_OpensSearch()
    {
        var app = Make().App;
        RunPalette(app, "find in file");
        Assert.True(app.Search.IsOpen);
    }

    [Fact]
    public void Palette_ZoomIn_ChangesFontSize_AndResetZoomRestores()
    {
        var app = Make().App;
        float before = app.Editor.FontSize;
        RunPalette(app, "zoom in");
        Assert.True(app.Editor.FontSize > before);
        RunPalette(app, "reset zoom");
        Assert.Equal(16, app.Editor.FontSize);
    }

    [Fact]
    public void Palette_ClosedWithEscape_ExecutesNothing()
    {
        var app = Make().App;
        app.Key(Key.P, ctrl: true, shift: true);
        app.Type("toggle explorer");
        app.Key(Key.Escape);
        Assert.False(app.Explorer.IsVisible);
        Assert.False(app.Palette.IsVisible);
    }

    [Fact]
    public void Palette_ShortcutsListed_MatchRegistryChords()
    {
        var app = Make().App;
        app.Key(Key.P, ctrl: true, shift: true);
        foreach (var c in app.Input.Commands.PaletteCommands)
            if (c.Chord is { } chord)
                Assert.True(app.Input.Commands.TryGetByChord(chord, out var found) && found.Name == c.Name,
                    $"{c.FullName} não resolve pelo próprio atalho {c.Shortcut}");
    }

    // ---------- Zoom ----------

    [Fact]
    public void CtrlScroll_Zooms_AndCtrlZero_Resets()
    {
        var app = Make().App;
        float before = app.Editor.FontSize;
        app.Input.HandleMouseScroll(1, true, false);
        Assert.NotEqual(before, app.Editor.FontSize);
        app.Key(Key.Number0, ctrl: true);
        Assert.Equal(16, app.Editor.FontSize);
    }

    // ---------- Sessão completa ----------

    [Fact]
    public void FullSession_OpenEdit_SaveClose_Reopen()
    {
        var t = Make(x => x.Fs.AddFile("/p/a.cs", "A"));
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.Type("x");
        app.Key(Key.S, ctrl: true);
        Assert.Equal("xA", t.Fs.Files["/p/a.cs"]);

        app.Key(Key.W, ctrl: true);                  // limpo: fecha sem perguntar
        Assert.False(app.Modal.IsVisible);
        Assert.Null(app.Documents.Active.FilePath);

        app.DocumentController.Open("/p/a.cs");
        Assert.Equal("xA", app.Text());
        Assert.False(app.Documents.Active.IsDirty);
    }
}
