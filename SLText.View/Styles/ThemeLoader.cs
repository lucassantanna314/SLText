using System.Reflection;
using System.Text.Json;
using SkiaSharp;

namespace SLText.View.Styles;

/// <summary>Resultado do carregamento: temas disponíveis (embutidos + usuário) e avisos de entradas ignoradas.</summary>
public sealed class ThemeLoadResult
{
    public IReadOnlyList<EditorTheme> Themes { get; }
    public IReadOnlyList<string> Warnings { get; }

    public ThemeLoadResult(IReadOnlyList<EditorTheme> themes, IReadOnlyList<string> warnings)
    {
        Themes = themes;
        Warnings = warnings;
    }

    /// <summary>Busca por nome, sem diferenciar maiúsculas/minúsculas.</summary>
    public EditorTheme? Find(string name) =>
        Themes.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Carrega temas JSON embutidos e de um diretório do usuário. Nunca lança por dados inválidos.</summary>
public sealed class ThemeLoader
{
    private static readonly PropertyInfo[] ColorProps = typeof(EditorTheme).GetProperties()
        .Where(p => p.PropertyType == typeof(SKColor) && p.CanWrite).ToArray();

    public static string DefaultUserDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SLText", "themes");

    public string? UserDirectory { get; }

    /// <param name="userDirectory">Diretório com *.json do usuário; null usa o padrão (~/.config/SLText/themes).</param>
    public ThemeLoader(string? userDirectory = null) => UserDirectory = userDirectory ?? DefaultUserDirectory;

    public ThemeLoadResult Load()
    {
        var warnings = new List<string>();
        var themes = new List<EditorTheme>();

        foreach (var (source, json) in ReadEmbedded())
            AddTheme(themes, warnings, source, json);

        if (UserDirectory is { } dir && Directory.Exists(dir))
        {
            string[] files;
            try { files = Directory.GetFiles(dir, "*.json"); }
            catch (Exception e) { warnings.Add($"{dir}: não foi possível listar ({e.Message})"); files = []; }
            Array.Sort(files, StringComparer.Ordinal);

            foreach (var file in files)
            {
                string json;
                try { json = File.ReadAllText(file); }
                catch (Exception e) { warnings.Add($"{file}: não foi possível ler ({e.Message})"); continue; }
                AddTheme(themes, warnings, file, json);
            }
        }

        return new ThemeLoadResult(themes, warnings);
    }

    private static IEnumerable<(string, string)> ReadEmbedded()
    {
        var asm = typeof(ThemeLoader).Assembly;
        foreach (var res in asm.GetManifestResourceNames()
                     .Where(n => n.Contains(".Themes.", StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                     .OrderBy(n => n, StringComparer.Ordinal))
        {
            using var stream = asm.GetManifestResourceStream(res)!;
            using var reader = new StreamReader(stream);
            yield return (res, reader.ReadToEnd());
        }
    }

    private static void AddTheme(List<EditorTheme> themes, List<string> warnings, string source, string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                warnings.Add($"{source}: o JSON deve ser um objeto");
                return;
            }

            var props = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in doc.RootElement.EnumerateObject()) props[p.Name] = p.Value;

            var name = props.TryGetValue("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString()?.Trim() : null;
            if (string.IsNullOrEmpty(name))
            {
                warnings.Add($"{source}: tema sem \"name\", ignorado");
                return;
            }

            var theme = new EditorTheme();
            if (props.TryGetValue("base", out var b))
            {
                var baseName = b.ValueKind == JsonValueKind.String ? b.GetString() : null;
                var baseTheme = themes.FirstOrDefault(t => string.Equals(t.Name, baseName, StringComparison.OrdinalIgnoreCase));
                if (baseTheme != null) theme = Clone(baseTheme);
                else
                {
                    warnings.Add($"{source}: base \"{baseName}\" não encontrada, tema ignorado");
                    return;
                }
            }
            else
            {
                // Sem base: cores ausentes caem no tema Dark embutido (fallback em C#) para nunca ficar transparente.
                theme = Clone(EditorTheme.Dark);
            }
            theme.Name = name;

            foreach (var prop in ColorProps)
            {
                if (!props.TryGetValue(prop.Name, out var val)) continue;
                if (val.ValueKind == JsonValueKind.String && TryParseColor(val.GetString(), out var color))
                    prop.SetValue(theme, color);
                else
                    warnings.Add($"{source}: cor inválida em \"{prop.Name}\", mantido o valor padrão");
            }

            var existing = themes.FindIndex(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing >= 0) themes[existing] = theme; // tema do usuário com mesmo nome substitui o anterior
            else themes.Add(theme);
        }
        catch (JsonException e)
        {
            warnings.Add($"{source}: JSON inválido ({e.Message})");
        }
        catch (Exception e)
        {
            warnings.Add($"{source}: erro ao carregar ({e.Message})");
        }
    }

    private static EditorTheme Clone(EditorTheme src)
    {
        var copy = new EditorTheme { Name = src.Name };
        foreach (var p in ColorProps) p.SetValue(copy, p.GetValue(src));
        return copy;
    }

    /// <summary>Aceita "#RRGGBB" ou "#AARRGGBB".</summary>
    public static bool TryParseColor(string? text, out SKColor color)
    {
        color = default;
        if (text is null || text.Length is not (7 or 9) || text[0] != '#') return false;
        if (!uint.TryParse(text.AsSpan(1), System.Globalization.NumberStyles.AllowHexSpecifier,
                System.Globalization.CultureInfo.InvariantCulture, out var v)) return false;
        color = text.Length == 7 ? new SKColor((byte)(v >> 16), (byte)(v >> 8), (byte)v)
                                 : new SKColor((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)(v >> 24));
        return true;
    }
}
