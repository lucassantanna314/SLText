using SkiaSharp;
using SLText.View.Components;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class TerminalLineRendererTests
{
    private static readonly SKColor Back = new(10, 10, 10);
    private static EditorTheme Theme => new() { Background = Back, Foreground = SKColors.White, Keyword = SKColors.Orange, Method = SKColors.Pink };
    private static SKFont Font => PaintCache.Shared.Font(16);

    private static SKBitmap Draw(string line, IReadOnlyList<TermStyle>? styles, int w = 220)
    {
        var bmp = new SKBitmap(w, 30);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(Back);
        TerminalLineRenderer.Draw(canvas, line, styles, 5, 20, Font, Theme);
        return bmp;
    }

    private static int Count(SKBitmap bmp, Func<SKColor, bool> pred)
    {
        int n = 0;
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++)
                if (pred(bmp.GetPixel(x, y))) n++;
        return n;
    }

    private static TermStyle[] Same(int n, TermStyle s) => Enumerable.Repeat(s, n).ToArray();

    [Fact]
    public void HasStyle_IsFalseForNullAndDefaults_TrueWhenAnyCharIsStyled()
    {
        Assert.False(TerminalLineRenderer.HasStyle(null));
        Assert.False(TerminalLineRenderer.HasStyle(Same(3, default)));
        Assert.True(TerminalLineRenderer.HasStyle(new[] { default, new TermStyle(Fg: SKColors.Red) }));
    }

    [Fact]
    public void Styled_ForegroundColor_IsUsedForTheText()
    {
        using var bmp = Draw("HELLO", Same(5, new TermStyle(Fg: new SKColor(255, 0, 0))));
        Assert.True(Count(bmp, c => c.Red > 200 && c.Green < 60 && c.Blue < 60) > 20);
        Assert.Equal(0, Count(bmp, c => c.Green > 200 && c.Blue > 200));     // nada branco: o tema não vazou
    }

    [Fact]
    public void Styled_BackgroundColor_FillsBehindTheRun()
    {
        var bg = new SKColor(0, 120, 255);
        using var bmp = Draw("   ", Same(3, new TermStyle(Bg: bg)));
        int width = (int)TerminalLineRenderer.Measure("   ", Font);
        Assert.True(Count(bmp, c => c == bg) > width * 8);                    // retângulo preenchido atrás do trecho
    }

    [Fact]
    public void Styled_Reverse_SwapsForegroundAndBackground()
    {
        // padrão reverso: fundo = cor do texto do tema (branco), texto = fundo do tema
        using var bmp = Draw("   ", Same(3, new TermStyle(Reverse: true)));
        Assert.True(Count(bmp, c => c == SKColors.White) > 40);
    }

    [Fact]
    public void Styled_RunsWithDifferentStyles_UseTheirOwnColorsAndAdvanceTogether()
    {
        var styles = new[] { new TermStyle(Fg: SKColors.Red), new TermStyle(Fg: SKColors.Red), new TermStyle(Fg: SKColors.Lime), new TermStyle(Fg: SKColors.Lime) };
        using var bmp = Draw("RRGG", styles);
        Assert.True(Count(bmp, c => c.Red > 200 && c.Green < 60) > 10);
        Assert.True(Count(bmp, c => c.Green > 200 && c.Red < 60) > 10);
    }

    [Fact]
    public void Styled_TextWithMissingGlyphs_DoesNotThrow_AndStillDrawsTheRest()
    {
        string line = "ab\U000F08DBcd";
        using var bmp = Draw(line, Same(line.Length, new TermStyle(Fg: SKColors.Cyan)));
        Assert.True(Count(bmp, c => c.Blue > 200 && c.Green > 200 && c.Red < 60) > 20);
    }

    [Fact]
    public void Plain_UnstyledLine_UsesTheOldWordHighlighting()
    {
        using var err = Draw("fatal problem", null);
        Assert.True(Count(err, c => c.Red > 200 && c.Green < 160 && c.Blue < 140 && c.Red > c.Green + 40) > 10);   // salmon
        using var plain = Draw("hello", null);
        Assert.True(Count(plain, c => c.Red > 200 && c.Green > 200 && c.Blue > 200) > 10);                          // foreground
    }

    [Fact]
    public void Measure_MatchesTheFallbackAwareWidth()
    {
        Assert.Equal(GlyphFallback.Shared.Measure("abc", Font), TerminalLineRenderer.Measure("abc", Font), 3);
        Assert.True(TerminalLineRenderer.Measure("abcd", Font) > TerminalLineRenderer.Measure("ab", Font));
    }
}
