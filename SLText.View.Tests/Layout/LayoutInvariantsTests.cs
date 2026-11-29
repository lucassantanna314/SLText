using SkiaSharp;
using SLText.View.Layout;

namespace SLText.View.Tests.Layout;

public class LayoutInvariantsTests
{
    private static LayoutInput In(float w, float h, bool ex, float ew, bool te, float th, float tab = 30) =>
        new(w, h, ex, ew, te, th, tab);

    public static IEnumerable<object[]> Combos()
    {
        foreach (var ex in new[] { false, true })
        foreach (var te in new[] { false, true })
        foreach (var (w, h) in new[] { (800f, 600f), (1920f, 1080f), (640f, 480f) })
            yield return new object[] { ex, te, w, h };
    }

    [Theory]
    [MemberData(nameof(Combos))]
    public void Panels_NeverOverlap_AndCoverTheContentArea(bool ex, bool te, float w, float h)
    {
        var l = LayoutManager.Compute(In(w, h, ex, 250, te, 200));

        Assert.Equal(l.Explorer.Right, l.Tabs.Left);
        Assert.Equal(l.Explorer.Right, l.Editor.Left);
        Assert.Equal(l.Tabs.Bottom, l.Editor.Top);
        Assert.Equal(w, l.Editor.Right);
        Assert.Equal(w, l.Tabs.Right);
        Assert.Equal(l.Explorer.Bottom, l.StatusBar.Top);
        Assert.Equal(h, l.StatusBar.Bottom);
        Assert.Equal(LayoutManager.FooterHeight, l.StatusBar.Height);
        Assert.Equal(new SKRect(0, 0, w, h), l.Overlay);

        if (te)
        {
            Assert.Equal(l.Editor.Bottom, l.Terminal.Top);
            Assert.Equal(l.Explorer.Bottom, l.Terminal.Bottom);
            Assert.Equal(l.Editor.Left, l.Terminal.Left);
        }
        else Assert.Equal(SKRect.Empty, l.Terminal);
    }

    [Fact]
    public void ExplorerWidth_ChangesOnlyWhenVisible_AndShrinksEditorByExactDelta()
    {
        var a = LayoutManager.Compute(In(800, 600, true, 200, false, 0));
        var b = LayoutManager.Compute(In(800, 600, true, 300, false, 0));
        Assert.Equal(a.Editor.Width - 100, b.Editor.Width);
        Assert.Equal(300, b.Explorer.Width);
        Assert.Equal(a.Editor.Height, b.Editor.Height);
    }

    [Fact]
    public void TerminalHeight_ShrinksEditorByExactDelta()
    {
        var a = LayoutManager.Compute(In(800, 600, false, 0, true, 100));
        var b = LayoutManager.Compute(In(800, 600, false, 0, true, 250));
        Assert.Equal(a.Editor.Height - 150, b.Editor.Height);
        Assert.Equal(250, b.Terminal.Height);
    }

    [Fact]
    public void ExplorerAndTerminal_Together_TerminalDoesNotCoverExplorerColumn()
    {
        var l = LayoutManager.Compute(In(800, 600, true, 250, true, 200));
        Assert.Equal(250, l.Terminal.Left);
        Assert.False(l.Terminal.IntersectsWith(l.Explorer) && l.Terminal.Left < l.Explorer.Right);
    }

    [Fact]
    public void TerminalTallerThanWindow_IsNotClamped_LegacyBehavior()
    {
        // Sem clamp: terminal gigante empurra o topo do terminal e o editor para valores negativos.
        var l = LayoutManager.Compute(In(800, 600, false, 0, true, 2000));
        Assert.True(l.Terminal.Top < 0);
        Assert.True(l.Editor.Bottom < l.Editor.Top);
    }

    [Fact]
    public void ZeroSizedWindow_DoesNotThrow()
    {
        var l = LayoutManager.Compute(In(0, 0, true, 250, true, 200));
        Assert.Equal(0, l.Overlay.Width);
        Assert.Equal(-LayoutManager.FooterHeight, l.StatusBar.Top);
    }

    [Fact]
    public void ExplorerWiderThanWindow_IsNotClamped_LegacyBehavior()
    {
        var l = LayoutManager.Compute(In(200, 600, true, 400, false, 0));
        Assert.Equal(400, l.Explorer.Right);
        Assert.True(l.Editor.Width < 0);
    }

    [Fact]
    public void Compute_IsPureAndDeterministic()
    {
        var i = In(800, 600, true, 250, true, 200);
        Assert.Equal(LayoutManager.Compute(i), LayoutManager.Compute(i));
    }
}
