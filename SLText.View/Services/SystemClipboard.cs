using TextCopy;

namespace SLText.View.Services;

public class SystemClipboard : SLText.Core.Abstractions.IClipboard
{
    public string? GetText() => ClipboardService.GetText();
    public void SetText(string text) => ClipboardService.SetText(text);
}
