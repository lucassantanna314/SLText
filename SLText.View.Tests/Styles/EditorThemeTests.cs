using SkiaSharp;
using SLText.View.Styles;

namespace SLText.View.Tests.Styles;

public class EditorThemeTests
{
    private static IEnumerable<(string Name, SKColor Color)> Colors(EditorTheme t) => typeof(EditorTheme)
        .GetProperties().Where(p => p.PropertyType == typeof(SKColor))
        .Select(p => (p.Name, (SKColor)p.GetValue(t)!));

    [Fact]
    public void Dark_IsDark_Light_IsLight()
    {
        Assert.True(EditorTheme.Dark.Background.Red < 100);
        Assert.True(EditorTheme.Light.Background.Red > 200);
        Assert.NotEqual(EditorTheme.Dark.Foreground, EditorTheme.Light.Foreground);
    }

    [Fact]
    public void Dark_And_Light_DefineEveryColor()
    {
        foreach (var t in new[] { EditorTheme.Dark, EditorTheme.Light })
            foreach (var (name, color) in Colors(t))
                Assert.True(color != SKColor.Empty, $"{name} nao definido");
    }

    [Fact]
    public void Themes_AreFreshInstances_SoMutationDoesNotLeak()
    {
        var a = EditorTheme.Dark;
        a.Background = SKColors.Red;
        Assert.NotEqual(SKColors.Red, EditorTheme.Dark.Background);
        Assert.NotSame(EditorTheme.Light, EditorTheme.Light);
    }

    [Fact]
    public void Foreground_ContrastsWithBackground()
    {
        foreach (var t in new[] { EditorTheme.Dark, EditorTheme.Light })
            Assert.True(Math.Abs(t.Foreground.Red - t.Background.Red) > 100);
    }

    [Fact]
    public void Dark_And_Light_DifferInEveryBackgroundSlot()
    {
        Assert.NotEqual(EditorTheme.Dark.GutterBackground, EditorTheme.Light.GutterBackground);
        Assert.NotEqual(EditorTheme.Dark.ExplorerBackground, EditorTheme.Light.ExplorerBackground);
        Assert.NotEqual(EditorTheme.Dark.StatusBarBackground, EditorTheme.Light.StatusBarBackground);
        Assert.NotEqual(EditorTheme.Dark.Keyword, EditorTheme.Light.Keyword);
    }
}
