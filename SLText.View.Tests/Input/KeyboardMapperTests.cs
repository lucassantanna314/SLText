using Silk.NET.Input;
using SLText.View.Input;
using SLText.View.UI.Input;

namespace SLText.View.Tests.Input;

public class KeyboardMapperTests
{
    [Theory]
    [InlineData(Key.Up, "UpArrow")]
    [InlineData(Key.Down, "DownArrow")]
    [InlineData(Key.Left, "LeftArrow")]
    [InlineData(Key.Right, "RightArrow")]
    [InlineData(Key.Enter, "Enter")]
    [InlineData(Key.Backspace, "Backspace")]
    [InlineData(Key.Delete, "Delete")]
    [InlineData(Key.Number0, "0")]
    [InlineData(Key.Keypad0, "0")]
    [InlineData(Key.Number1, "1")]
    [InlineData(Key.Keypad1, "1")]
    [InlineData(Key.A, "A")]
    [InlineData(Key.F5, "F5")]
    [InlineData(Key.Tab, "Tab")]
    [InlineData(Key.Escape, "Escape")]
    public void Normalize_MapsKeysToChordNames(Key key, string expected)
    {
        Assert.Equal(expected, KeyboardMapper.Normalize(key));
        Assert.Equal(expected, KeyboardMapper.MapNavigationKey(key));
        Assert.Equal(expected, KeyboardMapper.MapShortcutKey(key));
    }

    [Fact]
    public void Normalize_AllDigitsAndKeypadEnter_AreNormalized()
    {
        Assert.Equal("2", KeyboardMapper.Normalize(Key.Number2));
        Assert.Equal("5", KeyboardMapper.Normalize(Key.Keypad5));
        Assert.Equal("9", KeyboardMapper.Normalize(Key.Number9));
        Assert.Equal("Enter", KeyboardMapper.Normalize(Key.KeypadEnter));
    }

    [Theory]
    [InlineData(Key.Up)] [InlineData(Key.Down)] [InlineData(Key.Left)] [InlineData(Key.Right)]
    [InlineData(Key.PageUp)] [InlineData(Key.PageDown)] [InlineData(Key.Home)] [InlineData(Key.End)]
    public void KeyClassifier_NavigationKeys(Key key)
    {
        Assert.True(KeyClassifier.IsNavigationOnly(key));
        Assert.True(KeyClassifier.IsRepeatable(key));
    }

    [Theory]
    [InlineData(Key.Backspace, true)]
    [InlineData(Key.Delete, true)]
    [InlineData(Key.A, false)]
    [InlineData(Key.Enter, false)]
    [InlineData(Key.Tab, false)]
    public void KeyClassifier_Repeatable_IncludesBackspaceAndDeleteOnly(Key key, bool repeatable)
    {
        Assert.False(KeyClassifier.IsNavigationOnly(key));
        Assert.Equal(repeatable, KeyClassifier.IsRepeatable(key));
    }
}
