using SLText.View.Input;

namespace SLText.View.Tests.Input;

public class FocusManagerTests
{
    [Fact]
    public void Default_IsEditor()
    {
        var f = new FocusManager();
        Assert.Equal(FocusTarget.Editor, f.Pane);
        Assert.Equal(FocusTarget.Editor, f.Current);
    }

    [Fact]
    public void SetPane_IsExclusive_AndRaisesEventOnlyOnChange()
    {
        var f = new FocusManager();
        var events = new List<FocusTarget>();
        f.PaneChanged += events.Add;

        f.SetPane(FocusTarget.Terminal);
        f.SetPane(FocusTarget.Terminal);
        f.SetPane(FocusTarget.Explorer);

        Assert.False(f.IsPane(FocusTarget.Terminal));
        Assert.True(f.IsPane(FocusTarget.Explorer));
        Assert.Equal(new[] { FocusTarget.Terminal, FocusTarget.Explorer }, events);
    }

    [Fact]
    public void Release_OnlyAffectsCurrentPane()
    {
        var f = new FocusManager();
        f.SetPane(FocusTarget.Explorer);
        f.Release(FocusTarget.Terminal);
        Assert.Equal(FocusTarget.Explorer, f.Pane);
        f.Release(FocusTarget.Explorer);
        Assert.Equal(FocusTarget.Editor, f.Pane);
    }

    [Fact]
    public void Overlays_TakePrecedence_InRegistrationOrder()
    {
        var f = new FocusManager();
        bool modal = false, palette = false, search = false;
        f.RegisterOverlay(FocusTarget.Modal, () => modal);
        f.RegisterOverlay(FocusTarget.Palette, () => palette);
        f.RegisterOverlay(FocusTarget.Search, () => search);
        f.SetPane(FocusTarget.Terminal);

        Assert.Equal(FocusTarget.Terminal, f.Current);
        search = true;
        Assert.Equal(FocusTarget.Search, f.Current);
        palette = true;
        Assert.Equal(FocusTarget.Palette, f.Current);
        modal = true;
        Assert.Equal(FocusTarget.Modal, f.Current);
        Assert.Equal(FocusTarget.Terminal, f.Pane);
    }

    [Fact]
    public void InvalidTargets_Throw()
    {
        var f = new FocusManager();
        Assert.Throws<ArgumentException>(() => f.SetPane(FocusTarget.Modal));
        Assert.Throws<ArgumentException>(() => f.RegisterOverlay(FocusTarget.Editor, () => true));
    }
}
