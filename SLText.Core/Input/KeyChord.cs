namespace SLText.Core.Input;

/// <summary>Combinação de teclas (modificadores + tecla normalizada, ex.: "K", "Tab", "F5").</summary>
public readonly record struct KeyChord(bool Ctrl, bool Shift, bool Alt, string Key)
{
    public KeyChord(bool ctrl, bool shift, string key) : this(ctrl, shift, false, key) { }

    /// <summary>Lê "Ctrl+Shift+K", "F5", "Ctrl++" (a tecla é sempre o último item).</summary>
    public static KeyChord Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new FormatException("Atalho vazio.");

        string key;
        string modifiers;
        if (text.EndsWith("++") || text == "+") { key = "+"; modifiers = text[..^1]; }
        else
        {
            int cut = text.LastIndexOf('+');
            key = cut < 0 ? text : text[(cut + 1)..];
            modifiers = cut < 0 ? "" : text[..cut];
        }

        bool ctrl = false, shift = false, alt = false;
        foreach (var part in modifiers.Split('+', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part.Trim().ToLowerInvariant())
            {
                case "ctrl": ctrl = true; break;
                case "shift": shift = true; break;
                case "alt": alt = true; break;
                default: throw new FormatException($"Modificador desconhecido: {part}");
            }
        }
        if (key.Length == 0) throw new FormatException($"Atalho sem tecla: {text}");
        return new KeyChord(ctrl, shift, alt, key);
    }

    /// <summary>Formato exibido na paleta: "Ctrl+Shift+K".</summary>
    public override string ToString()
    {
        var parts = new List<string>(4);
        if (Ctrl) parts.Add("Ctrl");
        if (Shift) parts.Add("Shift");
        if (Alt) parts.Add("Alt");
        parts.Add(Key);
        return string.Join('+', parts);
    }
}
