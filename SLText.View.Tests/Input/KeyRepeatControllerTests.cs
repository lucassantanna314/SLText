using Silk.NET.Input;
using SLText.View.Input;

namespace SLText.View.Tests.Input;

public class KeyRepeatControllerTests
{
    [Fact]
    public void NoKey_NeverRepeats()
    {
        var c = new KeyRepeatController();
        Assert.Null(c.Update(10));
    }

    [Fact]
    public void NonRepeatableKey_DoesNotRepeat()
    {
        var c = new KeyRepeatController();
        c.KeyDown(Key.A);
        Assert.Null(c.HeldKey);
        Assert.Null(c.Update(10));
    }

    [Fact]
    public void Repeatable_WaitsInitialDelay_ThenRepeatsAtInterval()
    {
        var c = new KeyRepeatController();
        c.KeyDown(Key.Left);

        Assert.Null(c.Update(0.4));
        Assert.Equal(Key.Left, c.Update(0.1));   // 0.5 acumulado
        Assert.Null(c.Update(0.02));
        Assert.Equal(Key.Left, c.Update(0.01));  // 0.03 de intervalo
        Assert.Equal(Key.Left, c.Update(0.05));  // acima do intervalo
    }

    [Theory]
    [InlineData(Key.Backspace)]
    [InlineData(Key.Delete)]
    [InlineData(Key.PageDown)]
    [InlineData(Key.Home)]
    public void RepeatableKeys(Key key)
    {
        var c = new KeyRepeatController();
        c.KeyDown(key);
        Assert.Equal(key, c.HeldKey);
    }

    [Fact]
    public void KeyUp_OfHeldKey_Stops_ButOtherKeyUpDoesNot()
    {
        var c = new KeyRepeatController();
        c.KeyDown(Key.Right);
        c.KeyUp(Key.A);
        Assert.Equal(Key.Right, c.HeldKey);
        c.KeyUp(Key.Right);
        Assert.Null(c.HeldKey);
        Assert.Null(c.Update(5));
    }

    [Fact]
    public void PressingNonRepeatable_CancelsHeldKey()
    {
        var c = new KeyRepeatController();
        c.KeyDown(Key.Up);
        c.KeyDown(Key.A);
        Assert.Null(c.Update(5));
    }

    [Fact]
    public void NewRepeatableKey_RestartsInitialDelay()
    {
        var c = new KeyRepeatController();
        c.KeyDown(Key.Up);
        Assert.Equal(Key.Up, c.Update(0.6));
        c.KeyDown(Key.Down);
        Assert.Null(c.Update(0.4));
        Assert.Equal(Key.Down, c.Update(0.2));
    }
}
