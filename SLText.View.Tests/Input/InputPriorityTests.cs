using Silk.NET.Input;
using SLText.View.Composition;
using SLText.View.Input;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Input;

/// <summary>Prioridade real entre alvos, pelo grafo montado (CompositionRoot + fakes).</summary>
public class InputPriorityTests
{
    private static EditorApp New() => TestApp.Create().App;

    private static EditorApp WithTerminalFocused(out TestApp t)
    {
        t = TestApp.Create();
        t.App.Workspace.ToggleTerminal();
        return t.App;
    }

    // ---------- Modal ----------

    [Fact]
    public void Modal_Visible_EnterRunsYes_AndEnterCharIsSwallowedAfterwards()
    {
        var app = New();
        bool yes = false;
        app.Modal.Show("t", "m", onYes: () => yes = true);

        Assert.True(app.Key(Key.Enter));
        Assert.True(yes);
        Assert.False(app.Modal.IsVisible);

        // O char do Enter chega logo depois do KeyDown: o modal recém-fechado o engole.
        Assert.True(app.Router.RouteChar('\r', false));
        Assert.Equal("", app.Text());
    }

    [Theory]
    [InlineData(Key.S, "yes")]
    [InlineData(Key.Enter, "yes")]
    [InlineData(Key.N, "no")]
    [InlineData(Key.Escape, "cancel")]
    public void Modal_Keys_MapToButtons(Key key, string expected)
    {
        var app = New();
        string? got = null;
        app.Modal.Show("t", "m", () => got = "yes", () => got = "no", () => got = "cancel");
        Assert.True(app.Key(key));
        Assert.Equal(expected, got);
    }

    [Fact]
    public void Modal_Visible_ConsumesUnrelatedKeys_AndKeepsEditorUntouched()
    {
        var app = New();
        app.Modal.Show("t", "m");
        Assert.True(app.Key(Key.X));
        Assert.True(app.Modal.IsVisible);
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Modal_Visible_ConsumesChars_EvenWithCtrl()
    {
        var app = New();
        app.Modal.Show("t", "m");
        Assert.True(app.Router.RouteChar('x', true));
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void Modal_WithSearchOpen_NeverReceivesKeys_PreservedPriority()
    {
        // Comportamento preservado: Busca vem antes do Modal nas teclas e nos chars.
        var app = New();
        bool yes = false;
        app.Search.Open();
        app.Modal.Show("t", "m", onYes: () => yes = true);

        Assert.True(app.Key(Key.Enter));
        Assert.False(yes);
        Assert.True(app.Modal.IsVisible);

        app.Type("ab");
        Assert.Equal("ab", app.Search.Term);
    }

    [Fact]
    public void Modal_WithExplorerFocused_NeverReceivesKeys_PreservedPriority()
    {
        var app = New();
        bool yes = false;
        app.Focus.SetPane(FocusTarget.Explorer);
        app.Modal.Show("t", "m", onYes: () => yes = true);

        Assert.True(app.Key(Key.Enter));
        Assert.False(yes);
        Assert.True(app.Modal.IsVisible);
    }

    [Fact]
    public void Modal_WithTerminalFocused_KeyGoesToTerminalFirst_ButCtrlFallsThroughToModal()
    {
        var app = WithTerminalFocused(out _);
        bool no = false;
        app.Modal.Show("t", "m", onNo: () => no = true);

        // Sem Ctrl o terminal consome a tecla.
        Assert.True(app.Key(Key.N));
        Assert.False(no);
        // Com Ctrl o terminal deixa passar; Palette/Explorer/Search ignoram; Modal trata a tecla.
        Assert.True(app.Key(Key.N, ctrl: true));
        Assert.True(no);
    }

    // ---------- Paleta ----------

    [Fact]
    public void Palette_CtrlShiftP_OpensAndLoadsAllPaletteCommands()
    {
        var app = New();
        Assert.True(app.Key(Key.P, ctrl: true, shift: true));
        Assert.True(app.Palette.IsVisible);
        Assert.NotNull(app.Palette.GetSelectedCommand());
        Assert.Equal(app.Input.Commands.PaletteCommands.First().Name, app.Palette.GetSelectedCommand()!.Name);
    }

    [Fact]
    public void Palette_Visible_CharsGoToFilter_NotToEditor()
    {
        var app = New();
        app.Key(Key.P, ctrl: true, shift: true);
        app.Type("toggle ex");
        Assert.Equal("", app.Text());
        Assert.Equal("Toggle Explorer", app.Palette.GetSelectedCommand()!.Name);
    }

    [Fact]
    public void Palette_WithTerminalFocused_PreservedQuirk_ArrowsAndEnterGoToTerminal_CharsToPalette()
    {
        var app = WithTerminalFocused(out var t);
        // Ctrl+Shift+P atravessa o terminal (Ctrl) e abre a paleta.
        Assert.True(app.Key(Key.P, ctrl: true, shift: true));
        Assert.True(app.Palette.IsVisible);

        var first = app.Palette.GetSelectedCommand()!.Name;
        Assert.True(app.Key(Key.Down));             // terminal consome (histórico), paleta não move
        Assert.Equal(first, app.Palette.GetSelectedCommand()!.Name);

        app.Type("xyz");                            // chars: paleta vem antes do terminal
        Assert.DoesNotContain("x", t.Processes.Last!.Written);

        Assert.True(app.Key(Key.Enter));            // terminal consome o Enter; paleta continua aberta
        Assert.True(app.Palette.IsVisible);
        Assert.Contains("\n", t.Processes.Last!.Written);
    }

    [Fact]
    public void Palette_Visible_EscapeClosesIt_UpDownWrap_BackspaceClearsFilter()
    {
        var app = New();
        app.Key(Key.P, ctrl: true, shift: true);
        var first = app.Palette.GetSelectedCommand()!.Name;

        app.Key(Key.Up);                            // wrap para o último
        Assert.NotEqual(first, app.Palette.GetSelectedCommand()!.Name);
        app.Key(Key.Down);
        Assert.Equal(first, app.Palette.GetSelectedCommand()!.Name);

        app.Type("zzzz");
        Assert.Null(app.Palette.GetSelectedCommand());
        app.Key(Key.Backspace);                     // apaga o filtro inteiro (HandleInput("", true) -> Apply backspace)
        Assert.True(app.Key(Key.Escape));
        Assert.False(app.Palette.IsVisible);
    }

    [Fact]
    public void Palette_Visible_OtherKeysFallThroughToEditorChain()
    {
        // Preservado: teclas que a paleta não trata (ex.: Tab) seguem para o Editor.
        var app = New();
        app.Key(Key.P, ctrl: true, shift: true);
        Assert.True(app.Key(Key.A, ctrl: true));    // Ctrl+A chega ao editor (Select All)
        Assert.True(app.Palette.IsVisible);
    }

    [Fact]
    public void Palette_Enter_WithNoMatch_ConsumesAndStaysOpen()
    {
        var app = New();
        app.Key(Key.P, ctrl: true, shift: true);
        app.Type("zzzz");
        Assert.True(app.Key(Key.Enter));
        Assert.True(app.Palette.IsVisible);
    }

    // ---------- Teclas: Busca vs paleta ----------

    [Fact]
    public void Search_Open_SwallowsAllKeys_ExceptWhatTerminalAndPaletteTakeFirst()
    {
        var app = New();
        app.Search.Open();
        app.Documents.Active.Buffer.LoadText("abc");

        // Ctrl+Z, Ctrl+B etc. não chegam ao editor (preservado).
        Assert.True(app.Key(Key.B, ctrl: true));
        Assert.False(app.Explorer.IsVisible);

        // Paleta vem antes da Busca nas teclas.
        Assert.True(app.Key(Key.P, ctrl: true, shift: true));
        Assert.True(app.Palette.IsVisible);
    }

    [Fact]
    public void Search_Open_CtrlChars_StillGoToSearchTerm_PreservedQuirk()
    {
        // Na cadeia de chars, Search vem antes do CtrlCharGuard.
        var app = New();
        app.Search.Open();
        app.Router.RouteChar('a', true);
        Assert.Equal("a", app.Search.Term);
    }

    // ---------- Chars ----------

    [Fact]
    public void Char_WithCtrl_IsSwallowedByGuard_NeverTypedIntoEditor()
    {
        var app = New();
        Assert.True(app.Router.RouteChar('a', true));
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void Char_WithTerminalFocused_GoesToTerminal_NotEditor()
    {
        var app = WithTerminalFocused(out var t);
        app.Type("ls");
        Assert.Equal("", app.Text());
        Assert.Equal(new[] { "l", "s" }, t.Processes.Last!.Written);
    }

    [Fact]
    public void Char_WithTerminalFocusedButHidden_GoesToEditor()
    {
        var app = WithTerminalFocused(out _);
        app.Terminal.IsVisible = false;
        app.Type("a");
        Assert.Equal("a", app.Text());
    }

    [Fact]
    public void Char_WithExplorerFocused_FiltersExplorer_NotEditor()
    {
        var app = New();
        app.Focus.SetPane(FocusTarget.Explorer);
        app.Type("ab");
        Assert.Equal("ab", app.Explorer.SearchText);
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void Char_WithNoDocument_IsConsumedWithoutThrowing()
    {
        var app = New();
        app.Documents.Close(0);
        Assert.Null(app.Documents.ActiveOrNull);
        Assert.True(app.Router.RouteChar('a', false));
    }
}
