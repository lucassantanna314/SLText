using SkiaSharp;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

/// <summary>
/// Desenha uma linha do terminal. Com cores do programa (SGR) desenha por trechos de mesmo estilo; sem cores usa o
/// realce por palavra de sempre. Os glifos que a fonte não tem (ícones da Nerd Font) vêm da fonte reserva.
/// </summary>
public static class TerminalLineRenderer
{
    public static bool HasStyle(IReadOnlyList<TermStyle>? styles)
    {
        if (styles == null) return false;
        foreach (var s in styles) if (s != default) return true;
        return false;
    }

    public static float Measure(string line, SKFont font) => GlyphFallback.Shared.Measure(line, font);

    public static void Draw(SKCanvas canvas, string line, IReadOnlyList<TermStyle>? styles, float x, float y,
        SKFont font, EditorTheme theme)
    {
        if (HasStyle(styles)) DrawStyled(canvas, line, styles!, x, y, font, theme);
        else DrawPlain(canvas, line, x, y, font, theme);
    }

    private static void DrawStyled(SKCanvas canvas, string line, IReadOnlyList<TermStyle> styles, float x, float y,
        SKFont font, EditorTheme theme)
    {
        var cache = PaintCache.Shared;
        var metrics = font.Metrics;
        int start = 0;

        while (start < line.Length)
        {
            var style = styles[start];
            int end = start + 1;
            while (end < line.Length && styles[end] == style) end++;

            // não divide um par substituto entre dois trechos
            if (end < line.Length && char.IsLowSurrogate(line[end])) end++;
            string run = line[start..end];

            var fg = style.Fg ?? theme.Foreground;
            SKColor? bg = style.Bg;
            if (style.Reverse)
            {
                (fg, bg) = (bg ?? theme.Background, style.Fg ?? theme.Foreground);
            }

            var runFont = style.Bold ? cache.Font(font.Size, embolden: true) : font;
            float width = GlyphFallback.Shared.Measure(run, runFont);

            if (bg != null)
                canvas.DrawRect(x, y + metrics.Ascent, width, metrics.Descent - metrics.Ascent, cache.Fill(bg.Value, antiAlias: false));

            GlyphFallback.Shared.Draw(canvas, run, x, y, runFont, cache.Fill(fg));
            x += width;
            start = end;
        }
    }

    private static void DrawPlain(SKCanvas canvas, string line, float x, float y, SKFont font, EditorTheme theme)
    {
        var cache = PaintCache.Shared;

        if (line.Contains('@') && line.Contains(':'))
        {
            GlyphFallback.Shared.Draw(canvas, line, x, y, font, cache.Fill(theme.Keyword));
            return;
        }

        foreach (var word in line.Split(' '))
        {
            string upper = word.ToUpper();

            SKColor color;
            if (upper.Contains("ERROR") || upper.Contains("FAIL") || upper.Contains("FATAL")) color = SKColors.Salmon;
            else if (upper.Contains("WARN") || upper.Contains("WARNING")) color = SKColors.Khaki;
            else if (upper.Contains("INFO") || upper.Contains("SUCCESS")) color = SKColors.LightGreen;
            else if (word.StartsWith("http://") || word.StartsWith("https://") || word.Contains('/')) color = SKColors.SkyBlue;
            else if (upper.Contains("SHEDULER") || upper.Contains("TASK")) color = theme.Method;
            else color = theme.Foreground;

            x += GlyphFallback.Shared.Draw(canvas, word + " ", x, y, font, cache.Fill(color));
        }
    }
}
