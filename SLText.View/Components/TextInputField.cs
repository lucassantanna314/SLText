using SLText.Core.Abstractions;

namespace SLText.View.Components;

/// <summary>
/// Estado de um campo de texto de uma linha (texto + cursor + backspace + colar).
/// Reutilizado por busca, paleta de comandos, filtro do explorer e entrada do terminal.
/// </summary>
public class TextInputField
{
    private string _text = "";
    private int _caret;

    public string Text => _text;
    public int Caret => _caret;
    public bool IsEmpty => _text.Length == 0;
    public int Length => _text.Length;

    /// <summary>Disparado depois de qualquer mudança no texto.</summary>
    public event Action? Changed;

    public void SetText(string text)
    {
        _text = text ?? "";
        _caret = _text.Length;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (_text.Length == 0 && _caret == 0) return;
        _text = "";
        _caret = 0;
        Changed?.Invoke();
    }

    public void Insert(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        _text = _text.Insert(_caret, s);
        _caret += s.Length;
        Changed?.Invoke();
    }

    /// <summary>Remove o caractere antes do cursor. Devolve false se não havia nada a apagar.</summary>
    public bool Backspace()
    {
        if (_caret == 0) return false;
        _text = _text.Remove(_caret - 1, 1);
        _caret--;
        Changed?.Invoke();
        return true;
    }

    public void MoveCaret(int delta) => _caret = Math.Clamp(_caret + delta, 0, _text.Length);

    /// <summary>Insere o texto do clipboard (quebras de linha viram espaço). Devolve false se vazio/indisponível.</summary>
    public bool Paste(IClipboard clipboard)
    {
        string? clip = clipboard.GetText();
        if (string.IsNullOrEmpty(clip)) return false;
        Insert(clip.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' '));
        return true;
    }

    /// <summary>Atalho comum: backspace apaga, senão insere o texto.</summary>
    public void Apply(string text, bool backspace)
    {
        if (backspace) Backspace();
        else Insert(text);
    }
}
