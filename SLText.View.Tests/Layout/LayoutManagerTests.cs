using SkiaSharp;
using SLText.View.Layout;
using Xunit;

namespace SLText.View.Tests.Layout;

public class LayoutManagerTests
{
    private static LayoutInput Input(float w = 800, float h = 600, bool explorer = false, float ew = 250,
        bool terminal = false, float th = 200, float tabs = 30) => new(w, h, explorer, ew, terminal, th, tabs);

    [Fact]
    public void Hidden_Explorer_And_Terminal_EditorFillsContent()
    {
        var l = LayoutManager.Compute(Input());
        Assert.Equal(new SKRect(0, 30, 800, 575), l.Editor);
        Assert.Equal(new SKRect(0, 0, 800, 30), l.Tabs);
        Assert.Equal(new SKRect(0, 0, 0, 575), l.Explorer);
        Assert.Equal(new SKRect(0, 575, 800, 600), l.StatusBar);
        Assert.Equal(new SKRect(0, 0, 800, 600), l.Overlay);
        Assert.Equal(SKRect.Empty, l.Terminal);
    }

    [Fact]
    public void Visible_Explorer_ShiftsTabsEditorAndTerminal()
    {
        var l = LayoutManager.Compute(Input(explorer: true, terminal: true));
        Assert.Equal(new SKRect(0, 0, 250, 575), l.Explorer);
        Assert.Equal(new SKRect(250, 0, 800, 30), l.Tabs);
        Assert.Equal(new SKRect(250, 30, 800, 375), l.Editor);
        Assert.Equal(new SKRect(250, 375, 800, 575), l.Terminal);
        Assert.Equal(0, l.StatusBar.Left);
    }

    [Fact]
    public void Terminal_Visible_NoExplorer_StartsAtZero()
    {
        var l = LayoutManager.Compute(Input(terminal: true, th: 150));
        Assert.Equal(new SKRect(0, 425, 800, 575), l.Terminal);
        Assert.Equal(l.Terminal.Top, l.Editor.Bottom);
    }

    [Fact]
    public void Hidden_Components_IgnoreTheirSizes()
    {
        var l = LayoutManager.Compute(Input(ew: 999, th: 999));
        Assert.Equal(0, l.Explorer.Width);
        Assert.Equal(575, l.Editor.Bottom);
    }

    [Fact]
    public void Resize_RecomputesFromWindowSize()
    {
        var small = LayoutManager.Compute(Input(w: 400, h: 300, explorer: true, terminal: true, th: 100));
        var big = LayoutManager.Compute(Input(w: 1200, h: 900, explorer: true, terminal: true, th: 100));
        Assert.Equal(new SKRect(250, 30, 400, 175), small.Editor);
        Assert.Equal(new SKRect(250, 30, 1200, 775), big.Editor);
        Assert.Equal(875, big.StatusBar.Top);
    }

    [Fact]
    public void TabHeight_PushesEditorDown()
    {
        var l = LayoutManager.Compute(Input(tabs: 60));
        Assert.Equal(60, l.Editor.Top);
    }

    [Fact]
    public void TinyWindow_ProducesInvertedEditor_MatchingLegacyNoClamp()
    {
        // Comportamento legado: sem clamp. Fixado para que mudanças sejam conscientes.
        var l = LayoutManager.Compute(Input(w: 100, h: 40, terminal: true, th: 200));
        Assert.True(l.Editor.Bottom < l.Editor.Top);
        Assert.Equal(15, l.StatusBar.Top);
    }
}
