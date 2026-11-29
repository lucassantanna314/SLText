using SkiaSharp;
using SLText.Core.Documents;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class TabComponentTests
{
    private static (TabComponent tabs, DocumentManager docs) Make(int count, float width = 400)
    {
        var docs = new DocumentManager();
        for (int i = 0; i < count; i++) docs.Add(new EditorDocument(filePath: $"/p/f{i}.cs"));
        var tabs = new TabComponent(docs) { Bounds = new SKRect(0, 0, width, 35) };
        return (tabs, docs);
    }

    [Fact]
    public void GetRequiredHeight_Is35() => Assert.Equal(35, Make(0).tabs.GetRequiredHeight());

    [Fact]
    public void HitTest_OnTabBody_ReturnsIndexWithoutClose()
    {
        var (tabs, _) = Make(3);
        Assert.Equal(new TabHit(0, false), tabs.HitTest(10, 10));
        Assert.Equal(new TabHit(1, false), tabs.HitTest(132 + 10, 10));
    }

    [Fact]
    public void HitTest_OnCloseZone_FlagsClose()
    {
        var (tabs, _) = Make(3, 800);
        Assert.Equal(new TabHit(0, true), tabs.HitTest(120, 10));
        Assert.Equal(new TabHit(2, true), tabs.HitTest(264 + 120, 10));
    }

    [Fact]
    public void HitTest_CloseThreshold_IsExclusiveAt100()
    {
        var (tabs, _) = Make(1);
        Assert.False(tabs.HitTest(100, 10)!.Value.IsCloseButton);
        Assert.True(tabs.HitTest(100.5f, 10)!.Value.IsCloseButton);
    }

    [Fact]
    public void HitTest_OutsideBoundsOrPastLastTab_ReturnsNull()
    {
        var (tabs, _) = Make(2);
        Assert.Null(tabs.HitTest(10, 100));          // abaixo da barra
        Assert.Null(tabs.HitTest(-5, 10));           // à esquerda
        Assert.Null(tabs.HitTest(3 * 132 + 5, 10));  // depois da última aba
        Assert.Equal(-1, tabs.GetTabIndexAt(3 * 132 + 5, 10));
    }

    [Fact]
    public void HitTest_WithScroll_ShiftsIndex()
    {
        var (tabs, _) = Make(10);
        tabs.ScrollX = 132;
        var hit = tabs.HitTest(10, 10)!.Value;
        Assert.Equal(1, hit.Index);
        Assert.False(hit.IsCloseButton);
    }

    [Fact]
    public void HitTest_CloseZone_AccountsForScroll()
    {
        var (tabs, _) = Make(10);
        tabs.ScrollX = 50;
        // x=70 -> conteúdo em 120 dentro da aba 0 (zona do "×"); sem somar o scroll cairia no corpo da aba.
        Assert.Equal(new TabHit(0, true), tabs.HitTest(70, 10));
        Assert.Equal(new TabHit(0, false), tabs.HitTest(20, 10));
    }

    [Fact]
    public void ApplyScroll_ClampsBetweenZeroAndMax()
    {
        var (tabs, _) = Make(10, 400);
        tabs.ApplyScroll(-50);
        Assert.Equal(0, tabs.ScrollX);
        tabs.ApplyScroll(100000);
        Assert.Equal(10 * 132 - 400 + 20, tabs.ScrollX);
    }

    [Fact]
    public void ApplyScroll_FewTabs_StaysZero()
    {
        var (tabs, _) = Make(2, 800);
        tabs.ApplyScroll(500);
        Assert.Equal(0, tabs.ScrollX);
    }

    [Fact]
    public void EnsureActiveTabVisible_ActiveBeyondRight_ScrollsRight()
    {
        var (tabs, _) = Make(10, 400);
        tabs.EnsureActiveTabVisible(); // ativa = última
        // tabEnd = 5 + 9*132 + 130 = 1323; scroll = 1323 - 400 + 10 = 933
        Assert.Equal(933, tabs.ScrollX);
    }

    [Fact]
    public void EnsureActiveTabVisible_ActiveBeforeLeft_ScrollsBackAndClamps()
    {
        var (tabs, docs) = Make(10, 400);
        tabs.ScrollX = 900;
        docs.Select(0);
        tabs.EnsureActiveTabVisible();
        Assert.Equal(0, tabs.ScrollX); // 5 - 10 = -5 -> clamp 0
    }

    [Fact]
    public void EnsureActiveTabVisible_AlreadyVisible_KeepsScroll()
    {
        var (tabs, docs) = Make(10, 400);
        tabs.ScrollX = 132;
        docs.Select(2); // start=269, end=399 < 132+400
        tabs.EnsureActiveTabVisible();
        Assert.Equal(132, tabs.ScrollX);
    }

    [Fact]
    public void EnsureActiveTabVisible_NoDocuments_DoesNothing()
    {
        var (tabs, _) = Make(0);
        tabs.EnsureActiveTabVisible();
        Assert.Equal(0, tabs.ScrollX);
    }

    [Fact]
    public void Render_NoDocuments_DrawsNothing()
    {
        var (tabs, _) = Make(0);
        using var bmp = RenderHarness.Draw(400, 35, tabs.Render);
        Assert.False(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_WithTabs_Draws()
    {
        var (tabs, _) = Make(3);
        using var bmp = RenderHarness.Draw(400, 40, tabs.Render);
        Assert.True(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_DirtyTab_DiffersFromClean()
    {
        var (tabs, docs) = Make(2);
        using var clean = RenderHarness.Draw(400, 40, tabs.Render);
        docs.Active.IsDirty = true;
        using var dirty = RenderHarness.Draw(400, 40, tabs.Render);
        Assert.False(RenderHarness.SamePixels(clean, dirty));
    }

    [Fact]
    public void Render_ActiveSelection_ChangesPixels()
    {
        var (tabs, docs) = Make(3);
        using var a = RenderHarness.Draw(400, 40, tabs.Render);
        docs.Select(0);
        using var b = RenderHarness.Draw(400, 40, tabs.Render);
        Assert.False(RenderHarness.SamePixels(a, b));
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        var (tabs, _) = Make(2);
        tabs.ApplyTheme(EditorTheme.Dark);
        using var dark = RenderHarness.Draw(400, 40, tabs.Render);
        tabs.ApplyTheme(EditorTheme.Light);
        using var light = RenderHarness.Draw(400, 40, tabs.Render);
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}
