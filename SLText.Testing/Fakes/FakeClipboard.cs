using SLText.Core.Abstractions;

namespace SLText.Testing.Fakes;

public class FakeClipboard : IClipboard
{
    public string? Text { get; set; }
    /// <summary>Se definido, SetText lança esta exceção.</summary>
    public Exception? SetFailure { get; set; }

    public string? GetText() => Text;

    public void SetText(string text)
    {
        if (SetFailure != null) throw SetFailure;
        Text = text;
    }
}
