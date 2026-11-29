using Silk.NET.Input;

namespace SLText.View.UI.Input;

public static class KeyboardMapper
{
    public static string? Normalize(Key key) => key switch
    {
        Key.Up        => "UpArrow",
        Key.Down      => "DownArrow",
        Key.Left      => "LeftArrow",
        Key.Right     => "RightArrow",
        Key.Enter     => "Enter",
        Key.Backspace => "Backspace",
        Key.Delete    => "Delete",
        
        Key.KeypadEnter => "Enter",
        _ when TryDigit(key, out char digit) => digit.ToString(),
        _         => key.ToString()
    };

    /// <summary>Dígitos 0-9 da linha de números e do teclado numérico viram "0".."9".</summary>
    private static bool TryDigit(Key key, out char digit)
    {
        if (key >= Key.Number0 && key <= Key.Number9) digit = (char)('0' + (key - Key.Number0));
        else if (key >= Key.Keypad0 && key <= Key.Keypad9) digit = (char)('0' + (key - Key.Keypad0));
        else digit = default;
        return digit != default;
    }
    
    public static string? MapNavigationKey(Key key) => Normalize(key);
    
    public static string MapShortcutKey(Key key) => Normalize(key)!;
}