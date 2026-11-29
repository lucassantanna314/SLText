namespace SLText.Core.Abstractions;

public interface IClipboard
{
    string? GetText();
    void SetText(string text);
}
