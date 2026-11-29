using SkiaSharp;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class SearchComponentTests
{
    private static readonly SKRect Window = new(0, 0, 800, 600);

    [Fact]
    public void HandleInput_SingleChars_AppendAndBackspaceRemoves()
    {
        var s = new SearchComponent();
        s.HandleInput("a", false);
        s.HandleInput("b", false);
        Assert.Equal("ab", s.SearchText);
        s.HandleInput("", true);
        Assert.Equal("a", s.SearchText);
    }

    [Fact]
    public void HandleInput_MultiCharKey_IsIgnored()
    {
        var s = new SearchComponent();
        s.HandleInput("Enter", false);
        s.HandleInput("", false);
        Assert.Equal("", s.SearchText);
    }

    [Fact]
    public void Clear_EmptiesText()
    {
        var s = new SearchComponent();
        s.HandleInput("x", false);
        s.Clear();
        Assert.Equal("", s.SearchText);
    }

    [Fact]
    public void Render_Hidden_DrawsNothing()
    {
        var s = new SearchComponent();
        using var bmp = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Dark));
        Assert.False(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_Visible_DrawsBoxAtTopRight()
    {
        var s = new SearchComponent { IsVisible = true };
        using var bmp = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Dark));
        Assert.True(RenderHarness.HasDrawnPixels(bmp));
        Assert.Equal(0, bmp.GetPixel(10, 300).Alpha);          // fora da caixa
        Assert.NotEqual(0, bmp.GetPixel(800 - 20 - 175, 40).Alpha); // dentro da caixa (x 430..780, y 20..65)
    }

    [Fact]
    public void Render_FilesModeAndText_ChangePixels()
    {
        var s = new SearchComponent { IsVisible = true };
        using var a = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Dark));
        s.IsFilesMode = true;
        using var b = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Dark));
        s.HandleInput("q", false);
        using var d = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Dark));
        Assert.False(RenderHarness.SamePixels(a, b));
        Assert.False(RenderHarness.SamePixels(b, d));
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        var s = new SearchComponent { IsVisible = true };
        using var dark = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Dark));
        using var light = RenderHarness.Draw(800, 600, c => s.Render(c, Window, EditorTheme.Light));
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}

public class ModalComponentTests
{
    private static readonly SKRect Window = new(0, 0, 800, 600);

    // Geometria: diálogo 450x200 centrado => (175,200)-(625,400); botões em y=350..380 (Esc, Não, Sim da direita p/ esquerda).
    private const float BtnY = 365;
    private const float CancelX = 560, NoX = 460, YesX = 360;

    private static (ModalComponent m, List<string> log) Make()
    {
        var log = new List<string>();
        var m = new ModalComponent();
        m.Show("Título", "Mensagem longa o bastante para quebrar em varias linhas de texto no dialogo",
            () => log.Add("yes"), () => log.Add("no"), () => log.Add("cancel"));
        using var _ = RenderHarness.Draw(800, 600, c => m.Render(c, Window, EditorTheme.Dark)); // calcula os botões
        return (m, log);
    }

    [Fact]
    public void Show_SetsStateAndMakesVisible()
    {
        var m = new ModalComponent();
        Assert.False(m.IsVisible);
        m.Show("T", "M");
        Assert.True(m.IsVisible);
        Assert.Equal("T", m.Title);
        Assert.Equal("M", m.Message);
    }

    [Theory]
    [InlineData("S", "yes")]
    [InlineData("Enter", "yes")]
    [InlineData("N", "no")]
    [InlineData("Escape", "cancel")]
    public void HandleKeyDown_InvokesMatchingActionAndCloses(string key, string expected)
    {
        var (m, log) = Make();
        Assert.True(m.HandleKeyDown(key));
        Assert.Equal(new[] { expected }, log);
        Assert.False(m.IsVisible);
    }

    [Fact]
    public void HandleKeyDown_OtherKey_ConsumedButStaysOpen()
    {
        var (m, log) = Make();
        Assert.True(m.HandleKeyDown("X"));
        Assert.True(m.IsVisible);
        Assert.Empty(log);
    }

    [Fact]
    public void HandleKeyDown_WhenHidden_ReturnsFalse()
    {
        var m = new ModalComponent();
        Assert.False(m.HandleKeyDown("S"));
        Assert.False(m.HandleClick(1, 1));
    }

    [Theory]
    [InlineData(YesX, "yes")]
    [InlineData(NoX, "no")]
    [InlineData(CancelX, "cancel")]
    public void HandleClick_OnButton_InvokesAction(float x, string expected)
    {
        var (m, log) = Make();
        Assert.True(m.HandleClick(x, BtnY));
        Assert.Equal(new[] { expected }, log);
        Assert.False(m.IsVisible);
    }

    [Fact]
    public void HandleClick_OutsideButtons_ConsumedAndStaysOpen()
    {
        var (m, log) = Make();
        Assert.True(m.HandleClick(10, 10));
        Assert.True(m.IsVisible);
        Assert.Empty(log);
    }

    [Fact]
    public void Close_MarksRecentlyClosedBriefly()
    {
        var (m, _) = Make();
        Assert.False(m.IsRecentlyClosed);
        m.HandleKeyDown("N");
        Assert.True(m.IsRecentlyClosed);
        Thread.Sleep(150);
        Assert.False(m.IsRecentlyClosed);
    }

    [Fact]
    public void TriggerRecentlyClosed_SetsFlag()
    {
        var m = new ModalComponent();
        m.TriggerRecentlyClosed();
        Assert.True(m.IsRecentlyClosed);
    }

    [Fact]
    public void Show_WithoutCallbacks_DoesNotThrowOnClose()
    {
        var m = new ModalComponent();
        m.Show("T", "M");
        m.HandleKeyDown("Escape");
        Assert.False(m.IsVisible);
    }

    [Fact]
    public void Render_HiddenDrawsNothing_VisibleDraws()
    {
        var m = new ModalComponent();
        using var hidden = RenderHarness.Draw(800, 600, c => m.Render(c, Window, EditorTheme.Dark));
        Assert.False(RenderHarness.HasDrawnPixels(hidden));
        m.Show("T", "M");
        using var shown = RenderHarness.Draw(800, 600, c => m.Render(c, Window, EditorTheme.Dark));
        Assert.True(RenderHarness.HasDrawnPixels(shown));
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        var m = new ModalComponent();
        m.Show("T", "Mensagem");
        using var dark = RenderHarness.Draw(800, 600, c => m.Render(c, Window, EditorTheme.Dark));
        using var light = RenderHarness.Draw(800, 600, c => m.Render(c, Window, EditorTheme.Light));
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}
