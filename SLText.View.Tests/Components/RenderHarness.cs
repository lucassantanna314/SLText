using SkiaSharp;

namespace SLText.View.Tests.Components;

/// <summary>Renderização raster (sem janela/GL) para os testes de componentes.</summary>
internal static class RenderHarness
{
    public static SKBitmap Draw(int width, int height, Action<SKCanvas> draw)
    {
        var bmp = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Transparent);
        draw(canvas);
        return bmp;
    }

    public static bool HasDrawnPixels(SKBitmap bmp)
    {
        foreach (var p in bmp.Pixels) if (p.Alpha != 0) return true;
        return false;
    }

    public static bool SamePixels(SKBitmap a, SKBitmap b)
    {
        if (a.Width != b.Width || a.Height != b.Height) return false;
        return a.Pixels.AsSpan().SequenceEqual(b.Pixels);
    }

    /// <summary>Espera até a condição ficar verdadeira (saída de terminal chega em outra thread).</summary>
    public static bool WaitFor(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            if (condition()) return true;
            Thread.Sleep(10);
        }
        return condition();
    }
}
