using SkiaSharp;
using SLText.View.Composition;
using SLText.View.Styles;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

/// <summary>Tema Dark/Light aplicado a TODOS os componentes do grafo real (render em SKBitmap).</summary>
public class ThemeAllComponentsTests
{
    private static EditorApp Build()
    {
        var t = TestApp.Create(null, x => x.Fs.AddDirectory("/proj").AddFile("/proj/a.cs", "A"));
        var app = t.App;
        app.Explorer.SetRootDirectory("/proj");
        app.Layout(explorer: true, terminal: true);
        app.Documents.Active.Buffer.LoadText("class A { }\nvar x = 1;");
        app.Palette.LoadCommands(app.Input.Commands.PaletteCommands.ToList());
        return app;
    }

    private static Dictionary<string, Action<EditorApp, SKCanvas>> Renderers => new()
    {
        ["Editor"] = (a, c) => a.Editor.Render(c),
        ["StatusBar"] = (a, c) => a.StatusBar.Render(c),
        ["Tabs"] = (a, c) => a.Tabs.Render(c),
        ["Explorer"] = (a, c) => a.Explorer.Render(c),
        ["Terminal"] = (a, c) => a.Terminal.Render(c),
        ["Palette"] = (a, c) => { a.Palette.IsVisible = true; a.Palette.Bounds = new SKRect(0, 0, 800, 600); a.Palette.Render(c); },
        ["Modal"] = (a, c) => { a.Modal.Show("T", "M"); a.Modal.Render(c, new SKRect(0, 0, 800, 600), a.Themes.Current); },
        ["Search"] = (a, c) =>
        {
            // O SearchComponent não é exposto pelo EditorApp; um novo, registrado, tem o mesmo contrato.
            var s = new SLText.View.Components.SearchComponent { IsVisible = true };
            a.Themes.Register(s);
            s.Render(c, new SKRect(0, 0, 800, 600), a.Themes.Current);
        },
    };

    public static IEnumerable<object[]> Names => new[] { "Editor", "StatusBar", "Tabs", "Explorer", "Terminal", "Palette", "Modal", "Search" }
        .Select(n => new object[] { n });

    private static SKBitmap Draw(EditorApp app, string name)
    {
        var bmp = new SKBitmap(800, 600);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Magenta);
        Renderers[name](app, canvas);
        return bmp;
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Component_RendersDifferently_InLightAndDark(string name)
    {
        var app = Build();
        using var dark = Draw(app, name);
        app.Themes.Apply(EditorTheme.Light);
        using var light = Draw(app, name);
        Assert.False(AppDriver.SameBits(dark, light), $"{name} não mudou ao trocar de tema");
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Component_RoundTrip_DarkLightDark_RestoresOriginalPixels(string name)
    {
        var app = Build();
        using var first = Draw(app, name);
        app.Themes.Apply(EditorTheme.Light);
        app.Themes.Apply(EditorTheme.Dark);
        using var again = Draw(app, name);
        Assert.True(AppDriver.SameBits(first, again), $"{name} não voltou ao visual original");
    }

    [Fact]
    public void CtrlT_Shortcut_TogglesThemeOfWholeGraph()
    {
        var app = Build();
        Assert.True(app.Themes.IsDark);
        using var dark = Draw(app, "StatusBar");

        var first = app.Themes.Current.Name;
        app.Key(Silk.NET.Input.Key.T, ctrl: true);
        Assert.NotEqual(first, app.Themes.Current.Name);
        using var next = Draw(app, "StatusBar");
        Assert.False(AppDriver.SameBits(dark, next));

        for (int i = 1; i < app.Themes.AvailableThemes.Count; i++)
            app.Key(Silk.NET.Input.Key.T, ctrl: true);
        Assert.Equal(first, app.Themes.Current.Name);
    }

    [Fact]
    public void BackgroundOfStatusBar_MatchesThemeColor_InBothThemes()
    {
        var app = Build();
        using var dark = Draw(app, "StatusBar");
        Assert.Equal(EditorTheme.Dark.StatusBarBackground, dark.GetPixel(790, 590));
        app.Themes.Apply(EditorTheme.Light);
        using var light = Draw(app, "StatusBar");
        Assert.Equal(EditorTheme.Light.StatusBarBackground, light.GetPixel(790, 590));
    }

    [Fact]
    public void Theme_IsAppliedToComponentsCreatedAfterwards_ThroughRegister()
    {
        var app = Build();
        app.Themes.Apply(EditorTheme.Light);
        var late = new SLText.View.Components.SearchComponent { IsVisible = true };
        app.Themes.Register(late);

        using var bmp = new SKBitmap(800, 600);
        using var canvas = new SKCanvas(bmp);
        late.Render(canvas, new SKRect(0, 0, 800, 600), app.Themes.Current);
        Assert.Equal(EditorTheme.Light.Background, bmp.GetPixel(800 - 20 - 10, 40));
    }
}
