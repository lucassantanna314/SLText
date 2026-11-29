using SkiaSharp;
using SLText.View.Components.Canvas;

namespace SLText.View.Tests.Editor;

public class ViewportManagerTests
{
    private static ViewportManager Make(float lineHeight = 20, float w = 400, float h = 200)
    {
        var v = new ViewportManager(lineHeight);
        v.UpdateBounds(new SKRect(0, 0, w, h));
        return v;
    }

    [Fact]
    public void ScrollToCursor_CursorBelowViewport_ScrollsDownToShowLine()
    {
        var v = Make();
        v.ScrollToCursor(line: 15, column: 0, cursorXPos: 0, gutterWidth: 40);
        Assert.Equal(16 * 20 - 200, v.ScrollY);
    }

    [Fact]
    public void ScrollToCursor_CursorAboveViewport_ScrollsUpToLine()
    {
        var v = Make();
        v.ScrollY = 300;
        v.ScrollToCursor(2, 0, 0, 40);
        Assert.Equal(40, v.ScrollY);
    }

    [Fact]
    public void ScrollToCursor_CursorInside_KeepsScroll()
    {
        var v = Make();
        v.ScrollY = 40;
        v.ScrollToCursor(5, 0, 0, 40);
        Assert.Equal(40, v.ScrollY);
    }

    [Fact]
    public void ScrollToCursor_Horizontal_RightOfViewport_ScrollsRight()
    {
        var v = Make();
        v.ScrollToCursor(0, 0, cursorXPos: 1000, gutterWidth: 40);
        Assert.Equal(1000 - (400 - 40 - 40), v.ScrollX);
    }

    [Fact]
    public void ScrollToCursor_Horizontal_LeftOfViewport_ScrollsLeftWithMargin_NeverNegative()
    {
        var v = Make();
        v.ScrollX = 500;
        v.ScrollToCursor(0, 0, 300, 40);
        Assert.Equal(280, v.ScrollX);

        v.ScrollX = 500;
        v.ScrollToCursor(0, 0, 5, 40);
        Assert.Equal(0, v.ScrollX);
    }

    [Fact]
    public void ApplyScroll_DeltaY_IsInverted_AndClamped()
    {
        var v = Make();
        v.ApplyScroll(0, -50, 0, 1000);
        Assert.Equal(50, v.ScrollY);
        v.ApplyScroll(0, 500, 0, 1000);
        Assert.Equal(0, v.ScrollY);
        v.ApplyScroll(0, -99999, 0, 1000);
        Assert.Equal(1000 - 100, v.ScrollY); // total - altura/2
    }

    [Fact]
    public void ApplyScroll_ShortDocument_MaxScrollIsZero()
    {
        var v = Make();
        v.ApplyScroll(0, -50, 0, 40);
        Assert.Equal(0, v.ScrollY);
    }

    [Fact]
    public void ApplyScroll_DeltaX_ClampedToMax()
    {
        var v = Make();
        v.ApplyScroll(-30, 0, 100, 0);
        Assert.Equal(30, v.ScrollX);
        v.ApplyScroll(-500, 0, 100, 0);
        Assert.Equal(100, v.ScrollX);
        v.ApplyScroll(500, 0, 100, 0);
        Assert.Equal(0, v.ScrollX);
    }

    [Fact]
    public void ApplyScroll_ZeroDelta_DoesNotClampExistingScroll()
    {
        var v = Make();
        v.ScrollX = 999;
        v.ApplyScroll(0, 0, 10, 0);
        Assert.Equal(999, v.ScrollX);
    }

    [Fact]
    public void GetTextPosition_MapsPixelsToLineAndColumn()
    {
        var v = Make();
        var (line, col) = v.GetTextPosition(x: 10 + 40 + 24, y: 45, gutterWidth: 40, charWidth: 8);
        Assert.Equal(2, line);
        Assert.Equal(3, col);
    }

    [Fact]
    public void GetTextPosition_RoundsToNearestColumn_AndClampsNegativeX()
    {
        var v = Make();
        Assert.Equal(1, v.GetTextPosition(10 + 11, 0, 0, 8).col);
        Assert.Equal(2, v.GetTextPosition(10 + 13, 0, 0, 8).col);
        Assert.Equal(0, v.GetTextPosition(-50, 0, 0, 8).col);
    }

    [Fact]
    public void GetTextPosition_ClickInGutter_GivesColumnZero()
    {
        var v = Make();
        Assert.Equal(0, v.GetTextPosition(5, 0, 40, 8).col);
    }

    [Fact]
    public void GetTextPosition_AddsScroll()
    {
        var v = Make();
        v.ScrollY = 100;
        v.ScrollX = 80;
        var (line, col) = v.GetTextPosition(10, 0, 0, 8);
        Assert.Equal(5, line);
        Assert.Equal(10, col);
    }

    [Fact]
    public void UpdateLineHeight_KeepsScrollInLines()
    {
        var v = Make(20);
        v.ScrollY = 100; // 5 linhas
        v.UpdateLineHeight(30);
        Assert.Equal(150, v.ScrollY);
    }
}
