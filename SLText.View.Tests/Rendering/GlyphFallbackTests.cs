using SkiaSharp;
using SLText.View.Rendering;

namespace SLText.View.Tests.Rendering;

public class GlyphFallbackTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sltext-fonts-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    // Dois typefaces reais e distintos; "quem tem o glifo" é decidido por um predicado de teste.
    private static readonly SKTypeface Symbols = SKTypeface.Default;
    private static SKFont Primary => PaintCache.Shared.Font(14);

    private static GlyphFallback Make(Func<SKTypeface?>? symbols = null, Func<int, SKTypeface?>? system = null)
    {
        // primário só tem o que é < U+E000 ; o typeface de símbolos só tem a área privada
        bool Has(SKTypeface t, int cp) => ReferenceEquals(t, Symbols) ? cp >= 0xE000 : cp < 0xE000;
        return new GlyphFallback(symbols ?? (() => Symbols), system ?? (_ => null), Has);
    }

    private const string Pua = "";            // seta powerline (BMP, área privada)
    private const string Astral = "\U000F08DB";     // logo do Fedora na Nerd Font (plano 15)

    [Fact]
    public void Segment_PlainText_IsASingleSegmentWithThePrimaryFont()
    {
        var segs = Make().Segment("hello ❯ world", Primary);
        var seg = Assert.Single(segs);
        Assert.Equal("hello ❯ world", seg.Text);
        Assert.Same(Primary, seg.Font);
    }

    [Fact]
    public void Segment_MissingGlyphs_AreDrawnWithTheSymbolFont_AndNeighboursKeepPrimary()
    {
        var segs = Make().Segment($"ab{Pua}{Astral}cd", Primary);
        Assert.Equal(new[] { "ab", Pua + Astral, "cd" }, segs.Select(s => s.Text));
        Assert.Same(Primary, segs[0].Font);
        Assert.NotSame(Primary, segs[1].Font);
        Assert.Same(Primary, segs[2].Font);
        Assert.Equal(Primary.Size, segs[1].Font.Size);          // mesmo tamanho: ícone ocupa a célula
    }

    [Fact]
    public void Segment_SurrogatePairs_AreNeverSplit()
    {
        var segs = Make().Segment("x" + Astral + "y", Primary);
        Assert.Equal(3, segs.Count);
        Assert.Equal(Astral, segs[1].Text);
    }

    [Fact]
    public void Segment_WhenNoFontHasTheGlyph_FallsBackToPrimary()
    {
        var segs = Make(symbols: () => null).Segment("a" + Pua + "b", Primary);
        Assert.Equal("a" + Pua + "b", Assert.Single(segs).Text);
        Assert.Same(Primary, segs[0].Font);
    }

    [Fact]
    public void Segment_UsesSystemMatcher_WhenSymbolFontMissing_AndCachesTheLookup()
    {
        int calls = 0;
        var system = SKTypeface.FromFamilyName("monospace");
        var fb = new GlyphFallback(() => null, cp => { calls++; return system; },
            (t, cp) => ReferenceEquals(t, system) ? cp >= 0xE000 : cp < 0xE000);
        var segs = fb.Segment("a" + Pua, Primary);
        Assert.NotSame(Primary, segs[1].Font);
        fb.Segment("b" + Pua + Pua, Primary);
        Assert.Equal(1, calls);                                   // um único lookup por codepoint
    }

    [Fact]
    public void Measure_IsTheSumOfTheSegments_AndDrawReturnsTheSameWidth()
    {
        var fb = Make();
        string text = $"ab{Pua}cd";
        float expected = fb.Segment(text, Primary).Sum(s => s.Font.MeasureText(s.Text));
        Assert.Equal(expected, fb.Measure(text, Primary), 3);

        using var bmp = new SKBitmap(300, 40);
        using var canvas = new SKCanvas(bmp);
        Assert.Equal(expected, fb.Draw(canvas, text, 2, 20, Primary, PaintCache.Shared.Fill(SKColors.White)), 3);
    }

    [Fact]
    public void Warmup_LoadsTheSymbolFontOnlyOnce()
    {
        int loads = 0;
        var fb = new GlyphFallback(() => { loads++; return Symbols; }, _ => null);
        fb.Warmup(); fb.Warmup(); fb.Segment(Pua, Primary);
        Assert.Equal(1, loads);
    }

    // ---------- localizador da Nerd Font ----------

    private string Touch(params string[] parts)
    {
        var path = Path.Combine(new[] { _dir }.Concat(parts).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }

    [Fact]
    public void Locator_PrefersSymbolsThenMonoRegular_AndSkipsStylesAndOtherFonts()
    {
        Touch("a", "JetBrainsMonoNerdFont-Bold.ttf");
        Touch("a", "Inter-Regular.ttf");
        var plain = Touch("a", "JetBrainsMonoNerdFont-Regular.ttf");
        Assert.Equal(plain, NerdFontLocator.Find(new[] { _dir }));

        var mono = Touch("b", "JetBrainsMonoNerdFontMono-Regular.ttf");
        Assert.Equal(mono, NerdFontLocator.Find(new[] { _dir }));

        var symbols = Touch("c", "SymbolsNerdFontMono-Regular.ttf");
        Assert.Equal(symbols, NerdFontLocator.Find(new[] { _dir }));
    }

    [Fact]
    public void Locator_IgnoresMissingRootsAndReturnsNullWhenNothingMatches()
    {
        Touch("x", "Inter-Regular.ttf");
        Assert.Null(NerdFontLocator.Find(new[] { Path.Combine(_dir, "nope"), _dir }));
    }
}
