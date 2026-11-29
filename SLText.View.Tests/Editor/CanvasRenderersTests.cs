using SkiaSharp;
using SLText.Core.Engine;
using SLText.Testing.Builders;
using SLText.View.Components.Canvas;
using SLText.View.Styles;

namespace SLText.View.Tests.Editor;

public class GutterRendererTests
{
    [Fact]
    public void GetWidth_GrowsWithDigitCount()
    {
        using var font = Fonts.Make();
        var g = new GutterRenderer(font, EditorTheme.Dark);
        float w9 = g.GetWidth(9), w10 = g.GetWidth(10), w100 = g.GetWidth(100), w99 = g.GetWidth(99);
        Assert.True(w10 > w9);
        Assert.True(w100 > w10);
        Assert.Equal(w10, w99, 0.01f);
        Assert.Equal(font.MeasureText("100") + 35, w100, 0.01f);
    }

    [Fact]
    public void GetWidth_ScalesWithFontSize()
    {
        using var small = Fonts.Make(10);
        using var big = Fonts.Make(30);
        Assert.True(new GutterRenderer(big, EditorTheme.Dark).GetWidth(100) > new GutterRenderer(small, EditorTheme.Dark).GetWidth(100));
    }

    [Fact]
    public void Render_PaintsGutterBackground_OnlyInsideGutterWidth()
    {
        using var font = Fonts.Make();
        var theme = EditorTheme.Dark;
        var g = new GutterRenderer(font, theme);
        var buffer = TextBufferBuilder.With("a\nb\nc");
        using var r = new Raster(300, 100);
        g.Render(r.Canvas, new SKRect(0, 0, 300, 100), new List<int> { 1, 2, 3 }, 20, 0, buffer);
        float w = g.GetWidth(3);
        Assert.Equal(theme.GutterBackground, r.Bitmap.GetPixel(1, 90));
        Assert.Equal(SKColors.Black, r.Bitmap.GetPixel((int)w + 5, 50));
    }

    [Fact]
    public void Render_DrawsLineNumbers_ChangesPixels()
    {
        using var font = Fonts.Make();
        var g = new GutterRenderer(font, EditorTheme.Dark);
        var buffer = TextBufferBuilder.With("a");
        using var empty = new Raster(200, 60);
        using var withNumbers = new Raster(200, 60);
        g.Render(empty.Canvas, new SKRect(0, 0, 200, 60), new List<int>(), 20, 0, buffer);
        g.Render(withNumbers.Canvas, new SKRect(0, 0, 200, 60), new List<int> { 1 }, 20, 0, buffer);
        Assert.NotEqual(empty.Hash(), withNumbers.Hash());
    }

    [Fact]
    public void Render_TestAttributeLine_DrawsPlayIcon()
    {
        using var font = Fonts.Make();
        var g = new GutterRenderer(font, EditorTheme.Dark);
        var plain = TextBufferBuilder.With("public void A()");
        var test = TextBufferBuilder.With("[Fact]");
        using var a = new Raster(200, 40);
        using var b = new Raster(200, 40);
        g.Render(a.Canvas, new SKRect(0, 0, 200, 40), new List<int> { 1 }, 20, 0, plain);
        g.Render(b.Canvas, new SKRect(0, 0, 200, 40), new List<int> { 1 }, 20, 0, test);
        Assert.Equal(0, a.CountPixels(SKColors.LightGreen));
        Assert.True(b.CountPixels(SKColors.LightGreen) > 10);
    }

    [Theory]
    [InlineData("[Fact]")] [InlineData("[Test]")] [InlineData("[TestMethod]")]
    public void Render_RecognizedTestAttributes_DrawIcon(string line)
    {
        using var font = Fonts.Make();
        var g = new GutterRenderer(font, EditorTheme.Dark);
        using var r = new Raster(200, 40);
        g.Render(r.Canvas, new SKRect(0, 0, 200, 40), new List<int> { 1 }, 20, 0, TextBufferBuilder.With(line));
        Assert.True(r.CountPixels(SKColors.LightGreen) > 10);
    }

    [Fact]
    public void SetTheme_ChangesBackground()
    {
        using var font = Fonts.Make();
        var g = new GutterRenderer(font, EditorTheme.Dark);
        g.SetTheme(EditorTheme.Light);
        using var r = new Raster(200, 40);
        g.Render(r.Canvas, new SKRect(0, 0, 200, 40), new List<int> { 1 }, 20, 0, TextBufferBuilder.With("x"));
        Assert.Equal(EditorTheme.Light.GutterBackground, r.Bitmap.GetPixel(1, 35));
    }
}

public class SelectionRendererTests
{
    private static (SelectionRenderer, SKFont, SKFontMetrics) Make()
    {
        var font = Fonts.Make();
        font.GetFontMetrics(out var m);
        return (new SelectionRenderer(font, EditorTheme.Dark), font, m);
    }

    [Fact]
    public void NoRange_DrawsNothing()
    {
        var (s, font, m) = Make();
        using var r = new Raster(300, 60);
        var before = r.Hash();
        s.Render(r.Canvas, null, new[] { "hello" }, 0, 10, 30, m);
        Assert.Equal(before, r.Hash());
        font.Dispose();
    }

    [Fact]
    public void LineOutsideRange_DrawsNothing()
    {
        var (s, font, m) = Make();
        using var r = new Raster(300, 60);
        var before = r.Hash();
        s.Render(r.Canvas, (1, 0, 1, 3), new[] { "hello", "world" }, 0, 10, 30, m);
        Assert.Equal(before, r.Hash());
        font.Dispose();
    }

    [Fact]
    public void SingleLineRange_PaintsOnlyBetweenColumns()
    {
        var (s, font, m) = Make();
        using var r = new Raster(300, 60);
        s.Render(r.Canvas, (0, 1, 0, 3), new[] { "hello" }, 0, 10, 30, m);
        float x0 = 10 + font.MeasureText("h"), x1 = 10 + font.MeasureText("hel");
        int y = 30;
        Assert.NotEqual(SKColors.Black, r.Bitmap.GetPixel((int)(x0 + x1) / 2, y));
        Assert.Equal(SKColors.Black, r.Bitmap.GetPixel((int)x0 - 3, y));
        Assert.Equal(SKColors.Black, r.Bitmap.GetPixel((int)x1 + 3, y));
        font.Dispose();
    }

    [Fact]
    public void MiddleLineOfMultiLineRange_CoversWholeLinePlusMargin()
    {
        var (s, font, m) = Make();
        using var r = new Raster(300, 60);
        s.Render(r.Canvas, (0, 2, 2, 1), new[] { "hello", "world", "abc" }, 1, 10, 30, m);
        float end = 10 + font.MeasureText("world") + 8;
        Assert.NotEqual(SKColors.Black, r.Bitmap.GetPixel(12, 30));
        Assert.NotEqual(SKColors.Black, r.Bitmap.GetPixel((int)end, 30));
        font.Dispose();
    }

    [Fact]
    public void ColumnBeyondLineLength_IsClamped_DoesNotThrow()
    {
        var (s, font, m) = Make();
        using var r = new Raster(300, 60);
        s.Render(r.Canvas, (0, 0, 0, 99), new[] { "hi" }, 0, 10, 30, m);
        font.Dispose();
    }

    [Fact]
    public void SetTheme_ChangesSelectionColor()
    {
        var (s, font, m) = Make();
        using var dark = new Raster(300, 60, SKColors.White);
        using var light = new Raster(300, 60, SKColors.White);
        s.Render(dark.Canvas, (0, 0, 0, 3), new[] { "hello" }, 0, 10, 30, m);
        s.SetTheme(EditorTheme.Light);
        s.Render(light.Canvas, (0, 0, 0, 3), new[] { "hello" }, 0, 10, 30, m);
        Assert.NotEqual(dark.Hash(), light.Hash());
        font.Dispose();
    }
}

public class TextRendererTests
{
    private static readonly List<(string, SKColor)> Rules = new()
    {
        (@"\bint\b", SKColors.Red),
        ("\".*?\"", SKColors.Lime)
    };

    [Fact]
    public void EmptyText_DrawsNothing()
    {
        using var font = Fonts.Make();
        var t = new TextRenderer(font, EditorTheme.Dark);
        using var r = new Raster(200, 40);
        var h = r.Hash();
        t.RenderLine(r.Canvas, "", 5, 25, Rules);
        Assert.Equal(h, r.Hash());
    }

    [Fact]
    public void NoRules_UsesForegroundColorOnly()
    {
        using var font = Fonts.Make();
        var theme = EditorTheme.Dark;
        var t = new TextRenderer(font, theme);
        using var r = new Raster(200, 40);
        t.RenderLine(r.Canvas, "int x", 5, 25, new());
        Assert.True(r.CountPixels(theme.Foreground) > 0);
        Assert.Equal(0, r.CountPixels(SKColors.Red));
    }

    [Fact]
    public void WithRules_ColorsMatchedTokens_AndForegroundRest()
    {
        using var font = Fonts.Make();
        var theme = EditorTheme.Dark;
        var t = new TextRenderer(font, theme);
        using var r = new Raster(300, 40);
        t.RenderLine(r.Canvas, "int x \"s\"", 5, 25, Rules);
        Assert.True(r.CountPixels(SKColors.Red) > 0);
        Assert.True(r.CountPixels(SKColors.Lime) > 0);
        Assert.True(r.CountPixels(theme.Foreground) > 0);
    }

    [Fact]
    public void OverlappingMatches_EarlierWins_NoDoubleDraw()
    {
        using var font = Fonts.Make();
        var t = new TextRenderer(font, EditorTheme.Dark);
        using var r = new Raster(300, 40);
        var rules = new List<(string, SKColor)> { ("\".*?\"", SKColors.Lime), (@"int", SKColors.Red) };
        t.RenderLine(r.Canvas, "\"int\"", 5, 25, rules);
        Assert.Equal(0, r.CountPixels(SKColors.Red));
        Assert.True(r.CountPixels(SKColors.Lime) > 0);
    }

    [Fact]
    public void SetTheme_ChangesForeground()
    {
        using var font = Fonts.Make();
        var t = new TextRenderer(font, EditorTheme.Dark);
        t.SetTheme(EditorTheme.Light);
        using var r = new Raster(200, 40);
        t.RenderLine(r.Canvas, "abc", 5, 25, new());
        Assert.True(r.CountPixels(EditorTheme.Light.Foreground) > 0);
        Assert.Equal(0, r.CountPixels(EditorTheme.Dark.Foreground));
    }
}

public class BracketRendererTests
{
    private static int Draw(string text, int line, int col, SKRect? bounds = null, float scrollY = 0)
    {
        using var font = Fonts.Make();
        font.GetFontMetrics(out var m);
        var theme = EditorTheme.Dark;
        var renderer = new BracketRenderer(font, theme);
        var buffer = TextBufferBuilder.With(text);
        var cursor = new CursorManager(buffer);
        cursor.SetPosition(line, col);
        using var r = new Raster(400, 200, SKColors.Black);
        renderer.Render(r.Canvas, buffer, cursor, 10, bounds ?? new SKRect(0, 0, 400, 200), 20, scrollY, m);
        return r.CountNotEqual(SKColors.Black);
    }

    [Fact] public void CursorOnOpeningBracket_HighlightsPair() => Assert.True(Draw("(a)", 0, 0) > 0);
    [Fact] public void CursorAfterClosingBracket_HighlightsPair() => Assert.True(Draw("(a)", 0, 3) > 0);
    [Fact] public void CursorOnPlainChar_NoHighlight() => Assert.Equal(0, Draw("x(a)", 0, 0));
    [Fact] public void CursorRightAfterOpening_AlsoHighlights() => Assert.True(Draw("(a)", 0, 1) > 0);
    [Fact] public void UnmatchedBracket_NoHighlight() => Assert.Equal(0, Draw("(a", 0, 0));
    [Fact] public void MatchAcrossLines_Highlights() => Assert.True(Draw("{\n  x\n}", 0, 0) > 0);
    [Fact] public void NestedBrackets_MatchesInnermostCorrectly()
    {
        // "((a))" cursor no 2o '(' : pares (1,3); no 1o: (0,4) -> larguras de retangulo diferentes => pixels diferentes
        Assert.NotEqual(0, Draw("((a))", 0, 0));
        Assert.NotEqual(0, Draw("((a))", 0, 1));
    }
    // SetPosition do Core limita a linha ao fim do buffer, entao a linha 5 vira a 0.
    [Fact] public void CursorLinePastEnd_IsClampedByCore_ThenHighlights() => Assert.True(Draw("(a)", 5, 0) > 0);
    [Fact] public void AllDelimiterKinds_AreMatched()
    {
        foreach (var s in new[] { "{}", "[]", "<>", "()" })
            Assert.True(Draw(s, 0, 0) > 0, s);
    }
    [Fact] public void BracketScrolledFarOutOfView_NotDrawn()
        => Assert.Equal(0, Draw("(a)", 0, 0, scrollY: 5000));
}

public class IndentGuideRendererTests
{
    private static Raster Draw(string text, int cursorLine, string ext = ".cs", EditorTheme? theme = null, float scrollY = 0)
    {
        var buffer = TextBufferBuilder.With(text);
        var cursor = new CursorManager(buffer);
        cursor.SetPosition(cursorLine, 0);
        var r = new Raster(300, 200, SKColors.Black);
        new IndentGuideRenderer(theme ?? EditorTheme.Dark).Render(r.Canvas, buffer, cursor, 40, 8,
            new SKRect(0, 0, 300, 200), 20, scrollY, ext);
        return r;
    }

    private const string Code = "class A\n{\n    void M()\n    {\n        x();\n    }\n}";

    [Fact]
    public void CodeWithBlocks_DrawsGuides()
    {
        using var r = Draw(Code, 4);
        Assert.True(r.CountNotEqual(SKColors.Black) > 0);
    }

    [Fact]
    public void FlatCode_DrawsNothing()
    {
        using var r = Draw("a\nb\nc", 0);
        Assert.Equal(0, r.CountNotEqual(SKColors.Black));
    }

    [Fact]
    public void ActiveBlock_ChangesWithCursorLine()
    {
        using var inner = Draw(Code, 4);
        using var outer = Draw(Code, 0);
        Assert.NotEqual(inner.Hash(), outer.Hash());
    }

    [Fact]
    public void Theme_ChangesGuideColor()
    {
        using var dark = Draw(Code, 4);
        using var light = Draw(Code, 4, theme: EditorTheme.Light);
        Assert.NotEqual(dark.Hash(), light.Hash());
    }

    [Fact]
    public void HtmlExtension_UsesTagBlocks()
    {
        const string html = "<div>\n    <p>\n        x\n    </p>\n</div>";
        using var asHtml = Draw(html, 2, ".html");
        using var asCs = Draw(html, 2, ".cs");
        Assert.True(asHtml.CountNotEqual(SKColors.Black) > 0);
        Assert.Equal(0, asCs.CountNotEqual(SKColors.Black));
    }

    [Fact]
    public void ScrolledPastBlocks_DrawsNothing()
    {
        using var r = Draw(Code, 0, scrollY: 10000);
        Assert.Equal(0, r.CountNotEqual(SKColors.Black));
    }
}
