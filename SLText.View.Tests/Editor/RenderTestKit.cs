using System.Security.Cryptography;
using SkiaSharp;
using SLText.View.Rendering;

namespace SLText.View.Tests.Editor;

/// <summary>Render raster (sem janela/GL) e utilitarios de pixel para os testes de View.</summary>
internal sealed class Raster : IDisposable
{
    public SKBitmap Bitmap { get; }
    public SKCanvas Canvas { get; }

    public Raster(int w = 400, int h = 200, SKColor? clear = null)
    {
        Bitmap = new SKBitmap(w, h);
        Canvas = new SKCanvas(Bitmap);
        Canvas.Clear(clear ?? SKColors.Black);
    }

    public string Hash() => Convert.ToHexString(SHA256.HashData(Bitmap.Bytes));

    public int CountPixels(SKColor c)
    {
        int n = 0;
        for (int y = 0; y < Bitmap.Height; y++)
            for (int x = 0; x < Bitmap.Width; x++)
                if (Bitmap.GetPixel(x, y) == c) n++;
        return n;
    }

    public int CountNotEqual(SKColor c) => Bitmap.Width * Bitmap.Height - CountPixels(c);

    public void Dispose() { Canvas.Dispose(); Bitmap.Dispose(); }
}

internal static class Fonts
{
    public static SKFont Make(float size = 16) => new(PaintCache.Shared.Typeface, size);
}
