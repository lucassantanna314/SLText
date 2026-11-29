using SLText.Core.Engine;

namespace SLText.Testing.Builders;

public static class TextBufferBuilder
{
    /// <summary>Cria um TextBuffer carregado com o texto (linhas separadas por \n).</summary>
    public static TextBuffer With(string text)
    {
        var buffer = new TextBuffer();
        buffer.LoadText(text);
        return buffer;
    }

    public static TextBuffer Empty() => new();
}
