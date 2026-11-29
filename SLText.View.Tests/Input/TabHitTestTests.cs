using SkiaSharp;
using SLText.Core.Documents;
using SLText.View.Components;

namespace SLText.View.Tests.Input;

public class TabHitTestTests
{
    private static TabComponent Make(int tabs, float left = 10)
    {
        var docs = new DocumentManager();
        for (int i = 0; i < tabs; i++) docs.Add(new EditorDocument());
        return new TabComponent(docs) { Bounds = new SKRect(left, 0, 800, 35) };
    }

    [Fact]
    public void Miss_OutsideBounds_OrBeyondLastTab_ReturnsNull()
    {
        var t = Make(2);
        Assert.Null(t.HitTest(5, 10));
        Assert.Null(t.HitTest(50, 100));
        Assert.Null(t.HitTest(10 + 3 * 132, 10));
    }

    [Fact]
    public void ClickOnTabBody_ReturnsIndex_NotClose()
    {
        var t = Make(3);
        Assert.Equal(new TabHit(0, false), t.HitTest(10 + 5, 10));
        Assert.Equal(new TabHit(1, false), t.HitTest(10 + 132 + 50, 10));
        Assert.Equal(new TabHit(2, false), t.HitTest(10 + 2 * 132 + 100, 10));
    }

    [Fact]
    public void CloseZone_StartsAfter100px_OfEachTabStep()
    {
        var t = Make(3);
        Assert.True(t.HitTest(10 + 101, 10)!.Value.IsCloseButton);
        Assert.False(t.HitTest(10 + 100, 10)!.Value.IsCloseButton);
        Assert.Equal(new TabHit(1, true), t.HitTest(10 + 132 + 120, 10));
        Assert.Equal(new TabHit(2, true), t.HitTest(10 + 2 * 132 + 131, 10));
    }
}
