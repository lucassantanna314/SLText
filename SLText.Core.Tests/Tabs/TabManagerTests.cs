using SLText.Core.Engine;
using SLText.Core.Engine.Model;

namespace SLText.Core.Tests.Tabs;

public class TabManagerTests
{
    private static void Add(TabManager m, string? path = null)
    {
        var b = new TextBuffer();
        m.AddTab(b, new CursorManager(b), path);
    }

    private static TabManager WithTabs(int n)
    {
        var m = new TabManager();
        for (int i = 0; i < n; i++) Add(m, $"/p/f{i}.txt");
        return m;
    }

    [Fact]
    public void New_IsEmpty_NoActiveTab()
    {
        var m = new TabManager();
        Assert.Empty(m.Tabs);
        Assert.Equal(-1, m.ActiveTabIndex);
        Assert.Null(m.ActiveTab);
    }

    [Fact]
    public void AddTab_ActivatesNewTab()
    {
        var m = WithTabs(3);
        Assert.Equal(3, m.Tabs.Count);
        Assert.Equal(2, m.ActiveTabIndex);
        Assert.Same(m.Tabs[2], m.ActiveTab);
        Assert.Equal("/p/f2.txt", m.ActiveTab!.FilePath);
    }

    [Fact]
    public void AddTab_WithoutPath_HasNullPath()
    {
        var m = new TabManager();
        Add(m);
        Assert.Null(m.ActiveTab!.FilePath);
    }

    [Fact]
    public void CloseTab_InvalidIndex_IsNoOp()
    {
        var m = WithTabs(2);
        m.CloseTab(-1); m.CloseTab(2);
        Assert.Equal(2, m.Tabs.Count);
        Assert.Equal(1, m.ActiveTabIndex);
    }

    [Fact]
    public void CloseTab_Last_ResetsActiveToMinusOne()
    {
        var m = WithTabs(1);
        m.CloseTab(0);
        Assert.Equal(-1, m.ActiveTabIndex);
        Assert.Null(m.ActiveTab);
    }

    [Fact]
    public void CloseTab_ActiveLast_MovesActiveToNewLast()
    {
        var m = WithTabs(3);
        m.CloseTab(2);
        Assert.Equal(1, m.ActiveTabIndex);
    }

    [Fact]
    public void CloseTab_ActiveInMiddle_KeepsIndex_SoNextTabBecomesActive()
    {
        var m = WithTabs(3);
        m.SelectTab(1);
        var next = m.Tabs[2];
        m.CloseTab(1);
        Assert.Equal(1, m.ActiveTabIndex);
        Assert.Same(next, m.ActiveTab);
    }

    [Fact]
    public void CloseTab_BeforeActive_AtEnd_ClampKeepsSameTab()
    {
        var m = WithTabs(3);
        var oldActive = m.ActiveTab;
        m.CloseTab(0);
        Assert.Equal(1, m.ActiveTabIndex);
        Assert.Same(oldActive, m.ActiveTab);
    }

    [Fact]
    public void CloseTab_BeforeActive_NotAtEnd_ActiveChangesIdentity()
    {
        // Comportamento atual: o índice ativo não é decrementado (ver ACHADOS F1a).
        var m = WithTabs(4);
        m.SelectTab(2);
        var oldActive = m.ActiveTab;
        m.CloseTab(0);
        Assert.Equal(2, m.ActiveTabIndex);
        Assert.NotSame(oldActive, m.ActiveTab);
    }

    [Fact]
    public void CloseTab_AfterActive_KeepsActive()
    {
        var m = WithTabs(3);
        m.SelectTab(0);
        var active = m.ActiveTab;
        m.CloseTab(2);
        Assert.Same(active, m.ActiveTab);
    }

    [Fact]
    public void NextTab_Cycles()
    {
        var m = WithTabs(3);
        m.SelectTab(0);
        m.NextTab(); Assert.Equal(1, m.ActiveTabIndex);
        m.NextTab(); Assert.Equal(2, m.ActiveTabIndex);
        m.NextTab(); Assert.Equal(0, m.ActiveTabIndex);
    }

    [Fact]
    public void PreviousTab_Cycles()
    {
        var m = WithTabs(3);
        m.SelectTab(0);
        m.PreviousTab(); Assert.Equal(2, m.ActiveTabIndex);
        m.PreviousTab(); Assert.Equal(1, m.ActiveTabIndex);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void NextPrev_WithZeroOrOneTab_NoOp(int n)
    {
        var m = WithTabs(n);
        var idx = m.ActiveTabIndex;
        m.NextTab(); m.PreviousTab();
        Assert.Equal(idx, m.ActiveTabIndex);
    }

    [Fact]
    public void SelectTab_ClampsIndex()
    {
        var m = WithTabs(3);
        m.SelectTab(99); Assert.Equal(2, m.ActiveTabIndex);
        m.SelectTab(-5); Assert.Equal(0, m.ActiveTabIndex);
    }

    [Fact]
    public void SelectTab_OnEmptyManager_Throws()
    {
        // Comportamento atual: Math.Clamp(i, 0, -1) lança (ver ACHADOS F1a).
        var m = new TabManager();
        Assert.ThrowsAny<ArgumentException>(() => m.SelectTab(0));
    }

    [Fact]
    public void AddAfterCloseAll_WorksAgain()
    {
        var m = WithTabs(2);
        m.CloseTab(0); m.CloseTab(0);
        Add(m, "/x.txt");
        Assert.Equal(0, m.ActiveTabIndex);
    }
}

public class TabInfoTests
{
    private static TabInfo Make(string? path)
    {
        var b = new TextBuffer();
        return new TabInfo(b, new CursorManager(b)) { FilePath = path };
    }

    [Fact]
    public void Title_NoPath_IsNewFile()
    {
        Assert.Equal("New File", Make(null).Title);
        Assert.Equal("New File", Make("").Title);
    }

    [Fact]
    public void Title_IsFileName()
    {
        Assert.Equal("a.cs", Make("/x/y/a.cs").Title);
    }

    [Fact]
    public void Defaults()
    {
        var t = Make(null);
        Assert.False(t.IsDirty);
        Assert.Equal(0f, t.SavedScrollX);
        Assert.Equal(0f, t.SavedScrollY);
        Assert.False(string.IsNullOrEmpty(t.Id));
    }

    [Fact]
    public void Id_IsUniquePerTab()
    {
        Assert.NotEqual(Make(null).Id, Make(null).Id);
    }

    [Fact]
    public void Title_FollowsFilePathChange()
    {
        var t = Make(null);
        t.FilePath = "/a/b.txt";
        Assert.Equal("b.txt", t.Title);
    }
}
