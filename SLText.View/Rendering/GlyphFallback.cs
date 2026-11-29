using System.Text;
using SkiaSharp;

namespace SLText.View.Rendering;

/// <summary>
/// Desenha texto com fonte reserva para os glifos que a fonte principal não tem (ícones da Nerd Font usados por
/// prompts como o do starship). Ordem: fonte principal, Nerd Font localizada nas pastas do sistema, casamento por
/// caractere do sistema (útil no Windows/macOS) e, por fim, a principal (mostra o "quadradinho" como antes).
/// Use só na thread de renderização.
/// </summary>
public sealed class GlyphFallback
{
    public static GlyphFallback Shared { get; } = new(NerdFontLocator.LoadDefault, cp => SKFontManager.Default.MatchCharacter(cp));

    private readonly Lazy<SKTypeface?> _symbols;
    private readonly Func<int, SKTypeface?> _systemMatch;
    private readonly Func<SKTypeface, int, bool> _hasGlyph;
    private readonly Dictionary<int, SKTypeface?> _systemCache = new();
    private readonly Dictionary<(string, float), SKFont> _fonts = new();

    public GlyphFallback(Func<SKTypeface?> symbolFont, Func<int, SKTypeface?> systemMatch, Func<SKTypeface, int, bool>? hasGlyph = null)
    {
        _symbols = new Lazy<SKTypeface?>(symbolFont, LazyThreadSafetyMode.ExecutionAndPublication);
        _systemMatch = systemMatch;
        _hasGlyph = hasGlyph ?? ((t, cp) => t.ContainsGlyph(cp));
    }

    /// <summary>Carrega a fonte de símbolos agora (pode ser chamado fora da thread de renderização).</summary>
    public void Warmup() => _ = _symbols.Value;

    public IReadOnlyList<(string Text, SKFont Font)> Segment(string text, SKFont primary)
    {
        var result = new List<(string, SKFont)>();
        var current = new StringBuilder();
        SKFont? currentFont = null;

        foreach (var rune in text.EnumerateRunes())
        {
            var font = FontFor(rune.Value, primary);
            if (currentFont != null && !ReferenceEquals(font, currentFont))
            {
                result.Add((current.ToString(), currentFont));
                current.Clear();
            }
            currentFont = font;
            current.Append(rune.ToString());
        }

        if (currentFont != null) result.Add((current.ToString(), currentFont));
        return result;
    }

    public float Measure(string text, SKFont primary)
    {
        float width = 0;
        foreach (var (segment, font) in Segment(text, primary)) width += font.MeasureText(segment);
        return width;
    }

    /// <summary>Desenha e devolve a largura total.</summary>
    public float Draw(SKCanvas canvas, string text, float x, float y, SKFont primary, SKPaint paint)
    {
        float start = x;
        foreach (var (segment, font) in Segment(text, primary))
        {
            canvas.DrawText(segment, x, y, font, paint);
            x += font.MeasureText(segment);
        }
        return x - start;
    }

    private SKFont FontFor(int cp, SKFont primary)
    {
        if (cp < 0x80 || _hasGlyph(primary.Typeface, cp)) return primary;

        var symbols = _symbols.Value;
        if (symbols != null && _hasGlyph(symbols, cp)) return Sized(symbols, primary.Size);

        if (!_systemCache.TryGetValue(cp, out var match))
        {
            match = _systemMatch(cp);
            if (match != null && !_hasGlyph(match, cp)) match = null;
            _systemCache[cp] = match;
        }

        return match != null ? Sized(match, primary.Size) : primary;
    }

    private SKFont Sized(SKTypeface typeface, float size)
    {
        var key = (typeface.FamilyName + "|" + typeface.FontStyle.Weight, size);
        if (!_fonts.TryGetValue(key, out var font)) _fonts[key] = font = new SKFont(typeface, size);
        return font;
    }
}
