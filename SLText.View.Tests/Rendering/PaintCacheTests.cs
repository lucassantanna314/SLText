using SkiaSharp;
using SLText.View.Rendering;

namespace SLText.View.Tests.Rendering;

public class PaintCacheTests
{
    [Fact]
    public void Fill_SameArguments_ReturnsSameInstance()
    {
        using var cache = new PaintCache();
        Assert.Same(cache.Fill(SKColors.Red), cache.Fill(SKColors.Red));
        Assert.Equal(1, cache.PaintCount);
    }

    [Fact]
    public void Fill_DifferentColorOrAntialias_ReturnsDifferentInstances()
    {
        using var cache = new PaintCache();
        var a = cache.Fill(SKColors.Red);
        Assert.NotSame(a, cache.Fill(SKColors.Blue));
        Assert.NotSame(a, cache.Fill(SKColors.Red, antiAlias: false));
        Assert.Equal(3, cache.PaintCount);
    }

    [Fact]
    public void Fill_HasRequestedProperties()
    {
        using var cache = new PaintCache();
        var p = cache.Fill(SKColors.Green, antiAlias: false, textSize: 13);
        Assert.Equal(SKColors.Green, p.Color);
        Assert.False(p.IsAntialias);
        Assert.Equal(SKPaintStyle.Fill, p.Style);
        Assert.Equal(13, p.TextSize);
    }

    [Fact]
    public void Stroke_HasStyleAndWidth_AndIsCachedByWidth()
    {
        using var cache = new PaintCache();
        var p = cache.Stroke(SKColors.Black, 2);
        Assert.Equal(SKPaintStyle.Stroke, p.Style);
        Assert.Equal(2, p.StrokeWidth);
        Assert.Same(p, cache.Stroke(SKColors.Black, 2));
        Assert.NotSame(p, cache.Stroke(SKColors.Black, 1));
    }

    [Fact]
    public void Font_IsCachedBySizeAndFlags()
    {
        using var cache = new PaintCache();
        var f = cache.Font(14);
        Assert.Same(f, cache.Font(14));
        Assert.NotSame(f, cache.Font(16));
        Assert.NotSame(f, cache.Font(14, embolden: true));
        Assert.Equal(14, f.Size);
        Assert.True(cache.Font(14, embolden: true).Embolden);
        Assert.True(cache.Font(14, subpixel: true).Subpixel);
    }

    [Fact]
    public void Clear_RecreatesObjects()
    {
        using var cache = new PaintCache();
        var before = cache.Fill(SKColors.Red);
        cache.Font(12);
        cache.Clear();
        Assert.Equal(0, cache.PaintCount);
        Assert.Equal(0, cache.FontCount);
        Assert.NotSame(before, cache.Fill(SKColors.Red));
    }

    [Fact]
    public void Dispose_ThenUse_Throws()
    {
        var cache = new PaintCache();
        cache.Dispose();
        Assert.Throws<ObjectDisposedException>(() => cache.Fill(SKColors.Red));
        cache.Dispose(); // idempotente
    }

    [Fact]
    public void CachedPaintsAndFonts_CanDrawOnRasterBitmap()
    {
        using var cache = new PaintCache();
        using var bmp = new SKBitmap(40, 20);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Black);

        for (int i = 0; i < 3; i++) // reutilizado entre "frames"
        {
            canvas.DrawRect(new SKRect(0, 0, 20, 20), cache.Fill(SKColors.Red, antiAlias: false));
            canvas.DrawText("A", 22, 14, cache.Font(12), cache.Fill(SKColors.White));
        }

        Assert.Equal(SKColors.Red, bmp.GetPixel(5, 5));
        Assert.Equal(2, cache.PaintCount);
        Assert.Equal(1, cache.FontCount);
    }
}
