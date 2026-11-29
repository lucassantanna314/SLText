using SkiaSharp;
using SLText.Core.Documents;
using SLText.Core.Engine.Model;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class StatusBarComponentTests
{
    private static (StatusBarComponent bar, DocumentManager docs, EditorComponent editor) Make()
    {
        var docs = new DocumentManager();
        docs.Add(new EditorDocument(filePath: "/p/Program.cs"));
        var editor = new EditorComponent(docs);
        var bar = new StatusBarComponent(docs, editor) { Bounds = new SKRect(0, 0, 800, 24) };
        return (bar, docs, editor);
    }

    private static SKBitmap Render(StatusBarComponent bar) => RenderHarness.Draw(800, 24, bar.Render);

    [Fact]
    public void FileInfo_IsActiveDocumentTitle()
    {
        var (bar, docs, _) = Make();
        Assert.Equal("Program.cs", bar.FileInfo);
        docs.Add(new EditorDocument());
        Assert.Equal("New File", bar.FileInfo);
    }

    [Fact]
    public void LanguageName_DefaultsToPlainText() => Assert.Equal("Plain Text", Make().bar.LanguageName);

    [Fact]
    public void Render_ComputesPlayAndSelectorBounds()
    {
        var (bar, _, _) = Make();
        using var _ = Render(bar);

        Assert.Equal(220, bar.PlayButtonBounds.Left);
        Assert.Equal(240, bar.PlayButtonBounds.Right);
        Assert.Equal(5, bar.PlayButtonBounds.Top);
        Assert.Equal(19, bar.PlayButtonBounds.Bottom);
        Assert.Equal(248, bar.SelectorBounds.Left);
        Assert.True(bar.SelectorBounds.Width > 12);
        Assert.Equal(0, bar.SelectorBounds.Top);
        Assert.Equal(24, bar.SelectorBounds.Bottom);
    }

    [Fact]
    public void Render_PlayBounds_FollowBarLeft()
    {
        var (bar, _, _) = Make();
        bar.Bounds = new SKRect(100, 0, 900, 24);
        using var _ = RenderHarness.Draw(900, 24, bar.Render);
        Assert.Equal(320, bar.PlayButtonBounds.Left);
    }

    [Fact]
    public void SelectorBounds_GrowWithConfigurationName()
    {
        var (bar, _, _) = Make();
        using var a = Render(bar);
        float shortWidth = bar.SelectorBounds.Width;

        bar.SetActiveConfiguration(new RunConfiguration { Name = "A very long configuration name" });
        using var b = Render(bar);
        Assert.True(bar.SelectorBounds.Width > shortWidth);

        bar.SetActiveConfiguration(null);
        using var c = Render(bar);
        Assert.Equal(shortWidth, bar.SelectorBounds.Width);
    }

    [Fact]
    public void Render_CursorPosition_ChangesPixels()
    {
        var (bar, docs, _) = Make();
        using var before = Render(bar);
        docs.Active.Buffer.LoadText("abc\ndef");
        docs.Active.Cursor.SetPosition(1, 2);
        using var after = Render(bar);
        Assert.False(RenderHarness.SamePixels(before, after));
    }

    [Fact]
    public void Render_Language_ChangesPixels()
    {
        var (bar, _, _) = Make();
        using var before = Render(bar);
        bar.LanguageName = "C#";
        using var after = Render(bar);
        Assert.False(RenderHarness.SamePixels(before, after));
    }

    [Fact]
    public void Render_Zoom_ChangesPixels()
    {
        var (bar, _, editor) = Make();
        using var before = Render(bar);
        editor.FontSize = 24;
        using var after = Render(bar);
        Assert.False(RenderHarness.SamePixels(before, after));
    }

    [Fact]
    public void Render_FileName_ChangesPixels()
    {
        var (bar, docs, _) = Make();
        using var before = Render(bar);
        docs.Active.FilePath = "/p/Other.cs";
        using var after = Render(bar);
        Assert.False(RenderHarness.SamePixels(before, after));
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        var (bar, _, _) = Make();
        bar.ApplyTheme(EditorTheme.Dark);
        using var dark = Render(bar);
        bar.ApplyTheme(EditorTheme.Light);
        using var light = Render(bar);
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}
