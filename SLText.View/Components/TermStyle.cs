using SkiaSharp;

namespace SLText.View.Components;

/// <summary>Estilo de um caractere do terminal (SGR): cores só quando o programa pediu; null = padrão do tema.</summary>
public readonly record struct TermStyle(SKColor? Fg = null, SKColor? Bg = null, bool Bold = false, bool Reverse = false);

/// <summary>Paleta ANSI (16 cores básicas, cubo 6x6x6 e escala de cinza do modo 256 cores).</summary>
public static class AnsiPalette
{
    private static readonly SKColor[] Basic16 =
    {
        new(0x00, 0x00, 0x00), new(0xCD, 0x31, 0x31), new(0x0D, 0xBC, 0x79), new(0xE5, 0xE5, 0x10),
        new(0x24, 0x72, 0xC8), new(0xBC, 0x3F, 0xBC), new(0x11, 0xA8, 0xCD), new(0xE5, 0xE5, 0xE5),
        new(0x66, 0x66, 0x66), new(0xF1, 0x4C, 0x4C), new(0x23, 0xD1, 0x8B), new(0xF5, 0xF5, 0x43),
        new(0x3B, 0x8E, 0xEA), new(0xD6, 0x70, 0xD6), new(0x29, 0xB8, 0xDB), new(0xE5, 0xE5, 0xE5),
    };

    private static readonly byte[] CubeLevels = { 0, 95, 135, 175, 215, 255 };

    public static SKColor Basic(int index) => Basic16[index & 15];

    /// <summary>Cor do modo 256: 0–15 paleta básica, 16–231 cubo de cores, 232–255 cinzas.</summary>
    public static SKColor Color256(int n)
    {
        n = Math.Clamp(n, 0, 255);
        if (n < 16) return Basic16[n];
        if (n >= 232) { byte g = (byte)(8 + 10 * (n - 232)); return new SKColor(g, g, g); }
        n -= 16;
        return new SKColor(CubeLevels[n / 36], CubeLevels[n / 6 % 6], CubeLevels[n % 6]);
    }
}
