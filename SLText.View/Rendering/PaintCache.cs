using SkiaSharp;

namespace SLText.View.Rendering;

/// <summary>
/// Cria SKPaint/SKFont uma única vez e os reutiliza entre frames.
/// Os objetos devolvidos são compartilhados: NÃO modifique suas propriedades nem os descarte.
/// </summary>
public sealed class PaintCache : IDisposable
{
    public static PaintCache Shared { get; } = new();

    private readonly Dictionary<(SKColor, bool, SKPaintStyle, float, float), SKPaint> _paints = new();
    private readonly Dictionary<(float, bool, bool), SKFont> _fonts = new();
    private SKTypeface? _typeface;
    private bool _disposed;

    /// <summary>Fonte JetBrains Mono embarcada, ou monospace do sistema como fallback.</summary>
    public SKTypeface Typeface => _typeface ??= LoadTypeface();

    private static SKTypeface LoadTypeface()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "JetBrainsMono-Regular.ttf");
        return File.Exists(path)
            ? SKTypeface.FromFile(path)
            : SKTypeface.FromFamilyName("monospace", SKFontStyle.Normal);
    }

    public int PaintCount => _paints.Count;
    public int FontCount => _fonts.Count;

    public SKFont Font(float size, bool embolden = false, bool subpixel = false)
    {
        ThrowIfDisposed();
        var key = (size, embolden, subpixel);
        if (!_fonts.TryGetValue(key, out var font))
        {
            font = new SKFont(Typeface, size);
            if (embolden) font.Embolden = true;
            if (subpixel)
            {
                font.Edging = SKFontEdging.SubpixelAntialias;
                font.Subpixel = true;
            }
            _fonts[key] = font;
        }
        return font;
    }

    public SKPaint Fill(SKColor color, bool antiAlias = true, float textSize = 0)
        => Get(color, antiAlias, SKPaintStyle.Fill, 0, textSize);

    public SKPaint Stroke(SKColor color, float width = 0, bool antiAlias = true)
        => Get(color, antiAlias, SKPaintStyle.Stroke, width, 0);

    private SKPaint Get(SKColor color, bool aa, SKPaintStyle style, float width, float textSize)
    {
        ThrowIfDisposed();
        var key = (color, aa, style, width, textSize);
        if (!_paints.TryGetValue(key, out var paint))
        {
            paint = new SKPaint { Color = color, IsAntialias = aa, Style = style };
            if (style == SKPaintStyle.Stroke) paint.StrokeWidth = width;
            if (textSize > 0) paint.TextSize = textSize;
            _paints[key] = paint;
        }
        return paint;
    }

    /// <summary>Descarta paints e fontes (ex.: ao trocar tema para não acumular cores antigas).</summary>
    public void Clear()
    {
        foreach (var p in _paints.Values) p.Dispose();
        foreach (var f in _fonts.Values) f.Dispose();
        _paints.Clear();
        _fonts.Clear();
    }

    public void Dispose()
    {
        if (_disposed) return;
        Clear();
        _typeface?.Dispose();
        _typeface = null;
        _disposed = true;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
