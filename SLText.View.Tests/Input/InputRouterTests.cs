using Silk.NET.Input;
using SLText.View.Input;
using SLText.View.Input.Targets;

namespace SLText.View.Tests.Input;

public class InputRouterTests
{
    private class Rec : InputTargetBase
    {
        private readonly string _name;
        private readonly List<string> _log;
        public bool Consume { get; set; }
        public Rec(string name, List<string> log) { _name = name; _log = log; }

        public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt) { _log.Add(_name); return Consume; }
        public override bool HandleChar(char c, bool ctrl) { _log.Add(_name); return Consume; }
        public override bool HandleMouse(float x, float y, MouseButton b) { _log.Add(_name); return Consume; }
    }

    private static (InputRouter router, Dictionary<string, Rec> t, List<string> log) Build()
    {
        var log = new List<string>();
        var t = new[] { "Modal", "Palette", "Terminal", "Explorer", "Search", "Editor", "StatusBar", "Tabs",
                "PaneClickFocus", "NoDocumentGuard", "CtrlCharGuard" }
            .ToDictionary(n => n, n => new Rec(n, log));
        var set = new InputTargetSet
        {
            Modal = t["Modal"], Palette = t["Palette"], Terminal = t["Terminal"], Explorer = t["Explorer"],
            Search = t["Search"], Editor = t["Editor"], StatusBar = t["StatusBar"], Tabs = t["Tabs"],
            PaneClickFocus = t["PaneClickFocus"], NoDocumentGuard = t["NoDocumentGuard"],
            CtrlCharGuard = t["CtrlCharGuard"],
        };
        return (InputRouter.Standard(set), t, log);
    }

    [Fact]
    public void Key_Order_IsTerminalPaletteExplorerSearchModalEditor()
    {
        var (r, _, log) = Build();
        Assert.False(r.RouteKey(Key.A, false, false));
        Assert.Equal(new[] { "Terminal", "Palette", "Explorer", "Search", "Modal", "Editor" }, log);
    }

    [Fact]
    public void Char_Order_IsPaletteExplorerGuardSearchModalCtrlTerminalEditor()
    {
        var (r, _, log) = Build();
        Assert.False(r.RouteChar('a', false));
        Assert.Equal(new[] { "Palette", "Explorer", "NoDocumentGuard", "Search", "Modal", "CtrlCharGuard", "Terminal", "Editor" }, log);
    }

    [Fact]
    public void Mouse_Order_IsStatusBarTerminalFocusExplorerTabsEditor()
    {
        var (r, _, log) = Build();
        Assert.False(r.RouteMouseDown(1, 1, MouseButton.Left));
        Assert.Equal(new[] { "StatusBar", "Terminal", "PaneClickFocus", "Explorer", "Tabs", "Editor" }, log);
    }

    [Theory]
    [InlineData("Terminal", 1)]
    [InlineData("Palette", 2)]
    [InlineData("Explorer", 3)]
    [InlineData("Search", 4)]
    [InlineData("Modal", 5)]
    [InlineData("Editor", 6)]
    public void Key_StopsAtFirstConsumer(string consumer, int expectedCalls)
    {
        var (r, t, log) = Build();
        t[consumer].Consume = true;
        Assert.True(r.RouteKey(Key.A, false, false));
        Assert.Equal(expectedCalls, log.Count);
        Assert.Equal(consumer, log[^1]);
    }

    [Fact]
    public void Char_ConsumedByCtrlGuard_NeverReachesTerminalOrEditor()
    {
        var (r, t, log) = Build();
        t["CtrlCharGuard"].Consume = true;
        Assert.True(r.RouteChar('c', true));
        Assert.DoesNotContain("Terminal", log);
        Assert.DoesNotContain("Editor", log);
    }

    [Fact]
    public void Mouse_ConsumedByTerminal_SkipsFocusExplorerTabsEditor()
    {
        var (r, t, log) = Build();
        t["Terminal"].Consume = true;
        Assert.True(r.RouteMouseDown(1, 1, MouseButton.Left));
        Assert.Equal(new[] { "StatusBar", "Terminal" }, log);
    }

    [Fact]
    public void DelegateTarget_DefaultsToNotConsumed()
    {
        var t = new DelegateInputTarget();
        Assert.False(t.HandleKey(Key.A, false, false, false));
        Assert.False(t.HandleChar('a', false));
        Assert.False(t.HandleMouse(0, 0, MouseButton.Left));
    }
}
