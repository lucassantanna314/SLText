using SkiaSharp;

namespace SLText.View.Rendering;

/// <summary>
/// Procura uma Nerd Font instalada nas pastas de fontes do sistema. O gerenciador de fontes do Skia usado aqui
/// (SkiaSharp.NativeAssets.Linux.NoDependencies) não enxerga as fontes do usuário nem acha glifos por caractere,
/// então o arquivo é localizado e carregado diretamente.
/// </summary>
public static class NerdFontLocator
{
    public static IReadOnlyList<string> DefaultRoots()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var roots = new List<string>();
        if (OperatingSystem.IsWindows())
        {
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts"));
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts"));
        }
        else if (OperatingSystem.IsMacOS())
        {
            roots.Add(Path.Combine(home, "Library", "Fonts"));
            roots.Add("/Library/Fonts");
        }
        else
        {
            roots.Add(Path.Combine(home, ".local", "share", "fonts"));
            roots.Add(Path.Combine(home, ".fonts"));
            roots.Add("/usr/local/share/fonts");
            roots.Add("/usr/share/fonts");
        }
        return roots;
    }

    /// <summary>Melhor candidato nas pastas dadas, ou null. Prefere "Symbols", depois "...Mono-Regular" e "...-Regular".</summary>
    public static string? Find(IEnumerable<string> roots)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 5 };
        string? best = null;
        int bestRank = int.MaxValue;

        foreach (var root in roots)
        {
            if (!Directory.Exists(root)) continue;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(root, "*Nerd*", options).ToList(); }
            catch { continue; }

            foreach (var file in files)
            {
                int rank = Rank(Path.GetFileName(file));
                if (rank < bestRank) { best = file; bestRank = rank; }
            }
        }

        return best;
    }

    /// <summary>Menor é melhor; int.MaxValue = descartado (não é .ttf/.otf Regular de uma Nerd Font).</summary>
    private static int Rank(string name)
    {
        string n = name.ToLowerInvariant();
        if (!(n.EndsWith(".ttf") || n.EndsWith(".otf")) || !n.Contains("regular") || !n.Contains("nerd")) return int.MaxValue;
        if (n.Contains("symbols")) return 0;                    // só símbolos, cobertura completa
        if (n.Contains("fontmono-")) return 1;                  // glifos de uma célula
        if (n.Contains("nerdfont-")) return 2;
        return 3;                                               // Propo e demais variantes
    }

    public static SKTypeface? LoadDefault()
    {
        try
        {
            var path = Find(DefaultRoots());
            return path == null ? null : SKTypeface.FromFile(path);
        }
        catch { return null; }
    }
}
