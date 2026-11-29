using SLText.View.Input;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Input;

public class FocusTransitionTests
{
    [Fact]
    public void Release_OfEditor_IsNoop_AndRaisesNothing()
    {
        var f = new FocusManager();
        int events = 0;
        f.PaneChanged += _ => events++;
        f.Release(FocusTarget.Editor);
        Assert.Equal(0, events);
        Assert.Equal(FocusTarget.Editor, f.Pane);
    }

    [Fact]
    public void Release_OfFocusedPane_RaisesChangeToEditor()
    {
        var f = new FocusManager();
        var events = new List<FocusTarget>();
        f.SetPane(FocusTarget.Terminal);
        f.PaneChanged += events.Add;
        f.Release(FocusTarget.Terminal);
        Assert.Equal(new[] { FocusTarget.Editor }, events);
    }

    [Fact]
    public void Overlay_HidingAgain_RestoresPaneAsCurrent()
    {
        var f = new FocusManager();
        bool shown = false;
        f.RegisterOverlay(FocusTarget.Palette, () => shown);
        f.SetPane(FocusTarget.Explorer);
        shown = true;
        Assert.Equal(FocusTarget.Palette, f.Current);
        shown = false;
        Assert.Equal(FocusTarget.Explorer, f.Current);
    }

    [Fact]
    public void SetPane_Overlay_ThrowsForEveryOverlayTarget()
    {
        var f = new FocusManager();
        Assert.Throws<ArgumentException>(() => f.SetPane(FocusTarget.Palette));
        Assert.Throws<ArgumentException>(() => f.SetPane(FocusTarget.Search));
        Assert.Throws<ArgumentException>(() => f.RegisterOverlay(FocusTarget.Explorer, () => true));
        Assert.Throws<ArgumentException>(() => f.RegisterOverlay(FocusTarget.Terminal, () => true));
    }

    [Fact]
    public void RealGraph_CurrentFollowsVisibleOverlays_ByPrecedence()
    {
        var app = TestApp.Create().App;
        Assert.Equal(FocusTarget.Editor, app.Focus.Current);

        app.Search.Open();
        Assert.Equal(FocusTarget.Search, app.Focus.Current);
        app.Palette.IsVisible = true;
        Assert.Equal(FocusTarget.Palette, app.Focus.Current);
        app.Modal.Show("t", "m");
        Assert.Equal(FocusTarget.Modal, app.Focus.Current);

        app.Modal.IsVisible = false;
        app.Palette.IsVisible = false;
        app.Search.Close();
        Assert.Equal(FocusTarget.Editor, app.Focus.Current);
    }

    [Fact]
    public void RealGraph_PaneChange_UpdatesExplorerIsFocused()
    {
        var app = TestApp.Create().App;
        app.Focus.SetPane(FocusTarget.Explorer);
        Assert.True(app.Explorer.IsFocused);
        app.Focus.SetPane(FocusTarget.Terminal);
        Assert.False(app.Explorer.IsFocused);
    }
}
