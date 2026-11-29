using Silk.NET.Input;

namespace SLText.View.Input;

public static class KeyClassifier
{
    public static bool IsNavigationOnly(Key key) =>
        key is Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown or Key.Home or Key.End;

    /// <summary>Teclas que repetem enquanto seguradas (navegação, Backspace, Delete).</summary>
    public static bool IsRepeatable(Key key) => IsNavigationOnly(key) || key is Key.Backspace or Key.Delete;
}
