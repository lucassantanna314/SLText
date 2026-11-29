using Silk.NET.Input;
using SLText.View.Abstractions;
using SLText.View.Input;
using SLText.View.Input.Targets;

namespace SLText.View.Tests.Input;

public class MouseRouterTests
{
    [Fact]
    public void EmptyChain_DoesNotConsume()
    {
        Assert.False(new MouseRouter(Array.Empty<IInputTarget>()).Down(0, 0, MouseButton.Left));
    }

    [Fact]
    public void StopsAtFirstConsumer_AndPassesCoordinatesAndButton()
    {
        var calls = new List<string>();
        (float, float, MouseButton)? seen = null;
        var a = new DelegateInputTarget(mouse: (_, _, _) => { calls.Add("a"); return false; });
        var b = new DelegateInputTarget(mouse: (x, y, btn) => { calls.Add("b"); seen = (x, y, btn); return true; });
        var c = new DelegateInputTarget(mouse: (_, _, _) => { calls.Add("c"); return true; });

        Assert.True(new MouseRouter(new[] { a, b, c }).Down(3, 4, MouseButton.Right));

        Assert.Equal(new[] { "a", "b" }, calls);
        Assert.Equal((3f, 4f, MouseButton.Right), seen);
    }

    [Fact]
    public void NoConsumer_ReturnsFalse_AfterVisitingAll()
    {
        int n = 0;
        var t = new DelegateInputTarget(mouse: (_, _, _) => { n++; return false; });
        Assert.False(new MouseRouter(new[] { t, t, t }).Down(0, 0, MouseButton.Middle));
        Assert.Equal(3, n);
    }
}
