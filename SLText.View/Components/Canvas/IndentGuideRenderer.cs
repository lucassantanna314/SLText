using SkiaSharp;
using SLText.Core.Engine;
using SLText.View.Styles;

namespace SLText.View.Components.Canvas;

public class IndentGuideRenderer
{
    private readonly BlockAnalyzer _analyzer = new();
    private EditorTheme _theme;

    // Paints reutilizados entre frames; só a cor muda.
    private readonly SKPaint _guidePaint = new()
    {
        StrokeWidth = 1f,
        PathEffect = SKPathEffect.CreateDash(new float[] { 2, 2 }, 0)
    };
    private readonly SKPaint _activePaint = new() { StrokeWidth = 1.5f, IsAntialias = true };

    public IndentGuideRenderer(EditorTheme theme)
    {
        _theme = theme;
    }

    public void SetTheme(EditorTheme theme) => _theme = theme;
    
    public void Render(SKCanvas canvas, TextBuffer buffer, CursorManager cursor, 
        float gutterWidth, float charWidth, SKRect bounds, 
        float lineHeight, float scrollY, string extension)
    {
        var blocks = _analyzer.AnalyzeBlocks(buffer, extension);
        float textPadding = 10;
        float startX = bounds.Left + gutterWidth + textPadding;

        _guidePaint.Color = _theme.SelectionBackground;

        foreach (var block in blocks)
        {
            float xPos = startX + (block.IndentLevel * charWidth);
            
            float yStart = bounds.Top + (block.StartLine * lineHeight) - scrollY + lineHeight;
            float yEnd = bounds.Top + (block.EndLine * lineHeight) - scrollY;

            if (yEnd < bounds.Top || yStart > bounds.Bottom) continue;

            canvas.DrawLine(xPos, Math.Max(yStart, bounds.Top), xPos, Math.Min(yEnd, bounds.Bottom), _guidePaint);
        }

        var activeBlock = blocks
            .Where(b => cursor.Line >= b.StartLine && cursor.Line <= b.EndLine)
            .OrderByDescending(b => b.IndentLevel)
            .FirstOrDefault();

        if (activeBlock != null)
        {
            _activePaint.Color = _theme.SelectionBackground.WithAlpha(100);

            float xPos = startX + (activeBlock.IndentLevel * charWidth);
            float yStart = bounds.Top + (activeBlock.StartLine * lineHeight) - scrollY + lineHeight;
            float yEnd = bounds.Top + (activeBlock.EndLine * lineHeight) - scrollY;

            canvas.DrawLine(xPos, Math.Max(yStart, bounds.Top), xPos, Math.Min(yEnd, bounds.Bottom), _activePaint);
        }
    }

}