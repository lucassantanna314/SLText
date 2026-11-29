using SkiaSharp;
using SLText.View.Controllers;
using SLText.View.Styles;

namespace SLText.View.Tests.Styles;

public class ThemeLoaderTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sltext-themes-" + Guid.NewGuid().ToString("N"));

    public ThemeLoaderTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private void Write(string file, string json) => File.WriteAllText(Path.Combine(_dir, file), json);

    [Fact]
    public void EmbeddedThemes_MatchCSharpFallbacks()
    {
        var r = new ThemeLoader(Path.Combine(_dir, "nope")).Load();
        foreach (var expected in new[] { EditorTheme.Dark, EditorTheme.Light })
        {
            var loaded = r.Find(expected.Name)!;
            foreach (var p in typeof(EditorTheme).GetProperties().Where(p => p.PropertyType == typeof(SKColor)))
                Assert.True(p.GetValue(expected)!.Equals(p.GetValue(loaded)), p.Name);
        }
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void MissingDirectory_ReturnsOnlyBuiltIns_NoWarnings()
    {
        var r = new ThemeLoader(Path.Combine(_dir, "missing")).Load();
        Assert.Equal(new[] { "Dark", "Graphite", "Light", "Midnight", "Nordic", "Paper", "Rose", "Sepia" }, r.Themes.Select(t => t.Name).OrderBy(x => x));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void UserTheme_InheritsFromBase_AndOverridesOnlyPresentColors()
    {
        Write("mine.json", """{ "name": "Mine", "base": "dark", "Keyword": "#FF0000", "Cursor": "#80112233" }""");
        var r = new ThemeLoader(_dir).Load();
        var t = r.Find("MINE")!;
        Assert.Equal(new SKColor(255, 0, 0), t.Keyword);
        Assert.Equal(new SKColor(0x11, 0x22, 0x33, 0x80), t.Cursor);
        Assert.Equal(EditorTheme.Dark.Background, t.Background);
        Assert.Equal(EditorTheme.Dark.Comment, t.Comment);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void InvalidColor_IsIgnoredWithWarning_RestOfThemeLoads()
    {
        Write("bad.json", """{ "name": "Bad", "base": "Light", "Keyword": "red", "String": "#ZZZZZZ", "Number": "#00FF00" }""");
        var r = new ThemeLoader(_dir).Load();
        var t = r.Find("Bad")!;
        Assert.Equal(EditorTheme.Light.Keyword, t.Keyword);
        Assert.Equal(EditorTheme.Light.String, t.String);
        Assert.Equal(new SKColor(0, 255, 0), t.Number);
        Assert.Equal(2, r.Warnings.Count);
    }

    [Fact]
    public void CorruptedFile_IsSkippedWithWarning_OthersStillLoad()
    {
        Write("broken.json", "{ not json");
        Write("array.json", "[1,2]");
        Write("ok.json", """{ "name": "Ok", "base": "Dark" }""");
        var r = new ThemeLoader(_dir).Load();
        Assert.NotNull(r.Find("Ok"));
        Assert.Equal(2, r.Warnings.Count);
        Assert.Equal(9, r.Themes.Count);
    }

    [Fact]
    public void UnknownBase_IsSkippedWithWarning()
    {
        Write("x.json", """{ "name": "X", "base": "Nope" }""");
        var r = new ThemeLoader(_dir).Load();
        Assert.Null(r.Find("X"));
        Assert.Single(r.Warnings);
    }

    [Fact]
    public void Controller_AppliesByName_CaseInsensitive_AndRejectsUnknown()
    {
        Write("mine.json", """{ "name": "Mine", "base": "Dark", "Keyword": "#FF0000" }""");
        var c = new ThemeController(null, new ThemeLoader(_dir).Load().Themes);
        Assert.Contains("Mine", c.AvailableThemes);
        Assert.True(c.Apply("mINE"));
        Assert.Equal(new SKColor(255, 0, 0), c.Current.Keyword);
        Assert.False(c.Apply("nope"));
        Assert.Equal("Mine", c.Current.Name);
    }
}
