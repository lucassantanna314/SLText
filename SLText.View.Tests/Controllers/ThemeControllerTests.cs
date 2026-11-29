using SkiaSharp;
using SLText.Core.Engine;
using SLText.View.Abstractions;
using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.Styles;

namespace SLText.View.Tests.Controllers;

public class ThemeControllerTests
{
    private class Spy : IThemeable
    {
        public List<EditorTheme> Received { get; } = new();
        public void ApplyTheme(EditorTheme theme) => Received.Add(theme);
    }

    [Fact]
    public void Register_AppliesCurrentThemeImmediately()
    {
        var c = new ThemeController();
        var s = new Spy();
        c.Register(s);
        Assert.Single(s.Received);
        Assert.Same(c.Current, s.Received[0]);
    }

    [Fact]
    public void Register_SameComponentTwice_IsAddedOnce()
    {
        var c = new ThemeController();
        var s = new Spy();
        c.Register(s, s);
        c.Register(s);
        c.Apply(EditorTheme.Light);
        Assert.Equal(2, s.Received.Count); // registro + 1 Apply
    }

    [Fact]
    public void Apply_NotifiesAllRegisteredAndEvent()
    {
        var c = new ThemeController();
        var a = new Spy(); var b = new Spy();
        c.Register(a, b);
        EditorTheme? fromEvent = null;
        c.ThemeChanged += t => fromEvent = t;

        var light = EditorTheme.Light;
        c.Apply(light);

        Assert.Same(light, a.Received[^1]);
        Assert.Same(light, b.Received[^1]);
        Assert.Same(light, fromEvent);
        Assert.Same(light, c.Current);
    }

    [Fact]
    public void Toggle_SwitchesBetweenDarkAndLight()
    {
        var c = new ThemeController();
        Assert.True(c.IsDark);
        c.Toggle();
        Assert.False(c.IsDark);
        c.Toggle();
        Assert.True(c.IsDark);
    }

    [Fact]
    public void RealComponents_AreThemeable_AndRenderWithRasterBitmap()
    {
        var palette = new CommandPaletteComponent();
        var search = new SearchComponent { IsVisible = true };
        var modal = new ModalComponent();
        var c = new ThemeController();
        c.Register(palette, search, modal);

        c.Apply(EditorTheme.Light);

        using var bmp = new SKBitmap(600, 200);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Magenta);
        search.Render(canvas, new SKRect(0, 0, 600, 200), c.Current);

        // O fundo da caixa de busca usa a cor do tema claro.
        Assert.Equal(EditorTheme.Light.Background, bmp.GetPixel(600 - 20 - 10, 40));
    }

    [Fact]
    public void SearchComponent_InputBehavior_IsPreserved()
    {
        var s = new SearchComponent();
        s.HandleInput("a", false);
        s.HandleInput("bc", false);   // ignorado: só 1 char
        s.HandleInput("b", false);
        Assert.Equal("ab", s.SearchText);
        s.HandleInput("", true);
        Assert.Equal("a", s.SearchText);
        s.Clear();
        Assert.Equal("", s.SearchText);
    }

    [Fact]
    public void CommandPalette_FilterUsesSharedInput()
    {
        var palette = new CommandPaletteComponent();
        palette.LoadCommands(new List<EditorCommand>
        {
            new("File", "Save", () => { }),
            new("View", "Toggle Theme", () => { })
        });
        palette.HandleInput("sa", false);
        Assert.Equal("Save", palette.GetSelectedCommand()?.Name);
        palette.HandleInput("", true);
        palette.HandleInput("", true);
        Assert.NotNull(palette.GetSelectedCommand());
    }

    [Fact]
    public void Next_percorre_todos_os_temas_em_sequencia_e_volta_ao_primeiro()
    {
        var themes = new[] { EditorTheme.Dark, EditorTheme.Light, new EditorTheme { Name = "Rose" } };
        var c = new ThemeController(themes[0], themes);
        var seen = new List<string>();
        for (int n = 0; n < 4; n++) { c.Next(); seen.Add(c.Current.Name); }
        Assert.Equal(new[] { "Light", "Rose", "Dark", "Light" }, seen);
    }
}
