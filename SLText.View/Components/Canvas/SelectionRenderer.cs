using SkiaSharp;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components.Canvas;

/// <summary>Desenha o fundo da seleção de uma linha.</summary>
public class SelectionRenderer
{
    private readonly SKFont _font;
    private EditorTheme _theme;

    public SelectionRenderer(SKFont font, EditorTheme theme)
    {
        _font = font;
        _theme = theme;
    }

    public void SetTheme(EditorTheme theme) => _theme = theme;

    public void Render(SKCanvas canvas, (int startLine, int startCol, int endLine, int endCol)? range,
        IReadOnlyList<string> lines, int lineIndex, float textX, float yPos, SKFontMetrics metrics)
    {
        if (range == null) return;

        var (sLine, sCol, eLine, eCol) = range.Value;
        if (lineIndex < sLine || lineIndex > eLine) return;

        string text = lines[lineIndex];
        float startX = 0;
        float endX = _font.MeasureText(text) + 10;

        if (lineIndex == sLine) startX = _font.MeasureText(text.Substring(0, Math.Min(sCol, text.Length)));
        if (lineIndex == eLine) endX = _font.MeasureText(text.Substring(0, Math.Min(eCol, text.Length)));

        var paint = PaintCache.Shared.Fill(_theme.SelectionBackground, antiAlias: false);
        canvas.DrawRect(new SKRect(textX + startX, yPos + metrics.Ascent, textX + endX, yPos + metrics.Descent), paint);
    }
}
