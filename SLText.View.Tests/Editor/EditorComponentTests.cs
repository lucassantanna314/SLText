using SkiaSharp;
using SLText.Core.Documents;
using SLText.Core.Engine.Model;
using SLText.Testing.Builders;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Editor;

public class EditorComponentTests
{
    private static (EditorComponent Editor, EditorDocument Doc) Make(string text = "hello\nworld", int w = 500, int h = 300)
    {
        var docs = new DocumentManager();
        var doc = new EditorDocument(TextBufferBuilder.With(text));
        docs.Add(doc);
        var editor = new EditorComponent(docs) { Bounds = new SKRect(0, 0, w, h) };
        return (editor, doc);
    }

    private static string RenderHash(EditorComponent e, int w = 500, int h = 300)
    {
        using var r = new Raster(w, h);
        e.Render(r.Canvas);
        return r.Hash();
    }

    private static string Lines(int n) => string.Join("\n", Enumerable.Range(0, n).Select(i => "line " + i));

    [Fact]
    public void Render_PaintsThemeBackground()
    {
        var (e, _) = Make();
        using var r = new Raster(500, 300);
        e.Render(r.Canvas);
        Assert.Equal(EditorTheme.Dark.Background, r.Bitmap.GetPixel(480, 280));
    }

    [Fact]
    public void Render_EmptyBuffer_DoesNotThrow()
    {
        var (e, _) = Make("");
        RenderHash(e);
    }

    [Fact]
    public void Render_LongDocumentAndScrollBeyond_DoesNotThrow()
    {
        var (e, _) = Make(Lines(500));
        e.SetScroll(0, 100000);
        RenderHash(e);
    }

    [Fact]
    public void Render_SelectionChangesPixels()
    {
        var (e, d) = Make();
        var before = RenderHash(e);
        d.Cursor.SetSelection(0, 0, 0, 3);
        Assert.NotEqual(before, RenderHash(e));
    }

    [Fact]
    public void Render_ThemeChangeChangesPixels()
    {
        var (e, _) = Make();
        var dark = RenderHash(e);
        e.SetTheme(EditorTheme.Light);
        using var r = new Raster(500, 300);
        e.Render(r.Canvas);
        Assert.NotEqual(dark, r.Hash());
        Assert.Equal(EditorTheme.Light.Background, r.Bitmap.GetPixel(480, 280));
    }

    [Fact]
    public void ApplyTheme_SameAsSetTheme()
    {
        var (a, _) = Make();
        var (b, _) = Make();
        a.SetTheme(EditorTheme.Light);
        b.ApplyTheme(EditorTheme.Light);
        Assert.Equal(RenderHash(a), RenderHash(b));
    }

    [Fact]
    public void Render_SearchResults_HighlightAndClear()
    {
        var (e, _) = Make();
        var plain = RenderHash(e);
        e.SetSearchResults(new[] { new SearchResult(0, 1, 3) });
        var highlighted = RenderHash(e);
        Assert.NotEqual(plain, highlighted);
        e.SetSearchResults(Array.Empty<SearchResult>());
        Assert.Equal(plain, RenderHash(e));
    }

    [Fact]
    public void Render_SyntaxRules_ChangePixels()
    {
        var (e, _) = Make("public class A { }");
        var plain = RenderHash(e);
        Assert.Equal("C#", e.UpdateSyntax("x.cs"));
        Assert.NotEqual(plain, RenderHash(e));
    }

    [Theory]
    [InlineData("a.cs", "C#")] [InlineData("a.json", "JSON")] [InlineData(null, "Plain Text")] [InlineData("a.zzz", "Plain Text")]
    public void UpdateSyntax_ReturnsLanguageName(string? path, string expected)
    {
        var (e, _) = Make();
        Assert.Equal(expected, e.UpdateSyntax(path));
    }

    [Fact]
    public void GutterWidth_GrowsWithLineCount()
    {
        var (small, _) = Make(Lines(5));
        var (big, _) = Make(Lines(1000));
        Assert.True(big.GetGutterWidth() > small.GetGutterWidth());
    }

    [Fact]
    public void SetScroll_And_Properties_Roundtrip()
    {
        var (e, _) = Make();
        e.SetScroll(12, 34);
        Assert.Equal(12, e.ScrollX);
        Assert.Equal(34, e.ScrollY);
        e.ScrollX = 1; e.ScrollY = 2;
        Assert.Equal((1f, 2f), (e.ScrollX, e.ScrollY));
    }

    [Fact]
    public void ApplyScroll_ClampsVertical()
    {
        var (e, _) = Make(Lines(100));
        e.ApplyScroll(0, -100000);
        Assert.True(e.ScrollY > 0);
        float max = e.ScrollY;
        e.ApplyScroll(0, -100000);
        Assert.Equal(max, e.ScrollY);
        e.ApplyScroll(0, 100000);
        Assert.Equal(0, e.ScrollY);
    }

    [Fact]
    public void ApplyScroll_ShortLines_NoHorizontalScroll()
    {
        var (e, _) = Make("ab");
        e.ApplyScroll(-100, 0);
        Assert.Equal(0, e.ScrollX);
    }

    [Fact]
    public void ApplyScroll_LongLine_MaxScrollUsesMeasuredCharWidth()
    {
        var (e, _) = Make(new string('x', 200));
        using var font = new SKFont(SLText.View.Rendering.PaintCache.Shared.Typeface, 16);
        float expected = 200 * font.MeasureText(" ") + 100 - 500;
        e.ApplyScroll(-1_000_000, 0);
        Assert.Equal(expected, e.ScrollX, 0.5f);
    }

    [Fact]
    public void SetTheme_RecomputesSyntaxColors_ForTheCurrentFile()
    {
        const string code = "public class A { string s = \"x\"; }";
        var (changed, _) = Make(code);
        changed.UpdateSyntax("a.cs");
        changed.SetTheme(EditorTheme.Light);

        var (reference, _) = Make(code);
        reference.SetTheme(EditorTheme.Light);
        reference.UpdateSyntax("a.cs");

        Assert.Equal(RenderHash(reference), RenderHash(changed));
    }

    [Theory]
    [InlineData("[Fact]", true)] [InlineData("[Test]", true)] [InlineData("[TestMethod]", true)]
    [InlineData("[TestClass]", true)] [InlineData("var a = b[0];", false)] [InlineData("", false)]
    public void TestAttributes_IsTestLine_IsSharedByGutterAndClick(string line, bool expected) =>
        Assert.Equal(expected, SLText.View.Components.Canvas.TestAttributes.IsTestLine(line));

    [Fact]
    public void FontSize_ClampedBetween8And72()
    {
        var (e, _) = Make();
        e.FontSize = 1;
        Assert.Equal(8, e.FontSize);
        e.FontSize = 500;
        Assert.Equal(72, e.FontSize);
        e.FontSize = 20;
        Assert.Equal(20, e.FontSize);
    }

    [Fact]
    public void FontSize_ChangesRenderedOutput_AndGutterWidth()
    {
        var (e, _) = Make();
        var w = e.GetGutterWidth();
        var h = RenderHash(e);
        e.FontSize = 32;
        Assert.True(e.GetGutterWidth() > w);
        Assert.NotEqual(h, RenderHash(e));
    }

    [Fact]
    public void Update_ScrollsToCursor_WhenRequested()
    {
        var (e, d) = Make(Lines(200));
        RenderHash(e); // atualiza bounds do viewport
        d.Cursor.SetPosition(150, 0);
        e.RequestScrollToCursor();
        e.Update(0.01);
        Assert.True(e.ScrollY > 0);
    }

    [Fact]
    public void EnsureCursorVisible_ClampsCursorLine()
    {
        var (e, d) = Make("a\nb");
        d.Cursor.SetPosition(1, 0);
        e.EnsureCursorVisible();
        Assert.Equal(1, d.Cursor.Line);
    }

    [Fact]
    public void Cursor_Blinks_AfterInterval()
    {
        var (e, _) = Make();
        var on = RenderHash(e);
        e.Update(0.6);
        var off = RenderHash(e);
        Assert.NotEqual(on, off);
        e.Update(0.6);
        Assert.Equal(on, RenderHash(e));
    }

    [Fact]
    public void GetTextPositionFromMouse_MapsClickToLineAndColumn()
    {
        var (e, _) = Make();
        float gutter = e.GetGutterWidth();
        var (line, col) = e.GetTextPositionFromMouse(gutter + 10, 5);
        Assert.Equal((0, 0), (line, col));
        var (line2, _) = e.GetTextPositionFromMouse(gutter + 10, 5 + 2 * 25);
        Assert.True(line2 >= 1);
    }

    [Fact]
    public void ClickOnEmojiLine_NeverLeavesCursorInsideCluster()
    {
        var (e, doc) = Make("a😀😀b");
        float gutter = e.GetGutterWidth();
        for (float dx = 0; dx < 120; dx += 3)
        {
            var (line, col) = e.GetTextPositionFromMouse(gutter + dx, 5);
            doc.Cursor.SetPosition(line, col);
            Assert.Contains(doc.Cursor.Column, new[] { 0, 1, 3, 5, 6 });
        }
    }

    [Fact]
    public void GetTextPositionFromMouse_UsesBoundsOffset()
    {
        var (e, _) = Make();
        e.Bounds = new SKRect(100, 50, 600, 350);
        float gutter = e.GetGutterWidth();
        Assert.Equal((0, 0), e.GetTextPositionFromMouse(100 + gutter + 10, 55));
    }

    [Fact]
    public void HandleGutterClick_OnTestAttributeLine_RaisesRunTest()
    {
        var (e, _) = Make("[Fact]\nvoid T() {}");
        int? requested = null;
        e.OnRunTestRequested += l => requested = l;
        e.HandleGutterClick(5, 5);
        Assert.Equal(0, requested);
    }

    [Fact]
    public void HandleGutterClick_NonTestLine_OrOutsideIconArea_DoesNotRaise()
    {
        var (e, _) = Make("[Fact]\nvoid T() {}");
        int? requested = null;
        e.OnRunTestRequested += l => requested = l;
        e.HandleGutterClick(5, 30);   // linha 1 sem atributo
        e.HandleGutterClick(100, 5);  // fora da area do icone
        Assert.Null(requested);
    }

    [Fact]
    public void VerticalScrollbar_DragScrollsDocument()
    {
        var (e, _) = Make(Lines(200));
        RenderHash(e);
        Assert.False(e.IsDraggingScrollbar);
        // barra em Bounds.Right-15..Right, topo em ScrollY=0
        Assert.True(e.OnMouseDown(495, 5));
        Assert.True(e.IsDraggingScrollbar);
        e.OnMouseMove(495, 60);
        Assert.True(e.ScrollY > 0);
        e.OnMouseUp();
        Assert.False(e.IsDraggingScrollbar);
    }

    [Fact]
    public void HorizontalScrollbar_DragScrollsDocument()
    {
        var (e, _) = Make(new string('x', 400));
        Assert.True(e.OnMouseDown(5, 295));
        e.OnMouseMove(60, 295);
        Assert.True(e.ScrollX > 0);
        e.OnMouseUp();
    }

    [Fact]
    public void MouseDown_OutsideScrollbars_IsNotCaptured()
    {
        var (e, _) = Make(Lines(200));
        Assert.False(e.OnMouseDown(200, 100));
        Assert.False(e.IsDraggingScrollbar);
    }

    [Fact]
    public void Render_ScrollbarVisibleOnlyWhenContentOverflows()
    {
        var (shortDoc, _) = Make("a");
        var (longDoc, _) = Make(Lines(300));
        using var a = new Raster(500, 300);
        using var b = new Raster(500, 300);
        shortDoc.Render(a.Canvas);
        longDoc.Render(b.Canvas);
        // coluna da scrollbar vertical (x ~ 495), longe do texto
        int shortDiff = 0, longDiff = 0;
        for (int y = 0; y < 300; y++)
        {
            if (y >= 60 && a.Bitmap.GetPixel(495, y) != EditorTheme.Dark.Background) shortDiff++;
            if (b.Bitmap.GetPixel(495, y) != EditorTheme.Dark.Background) longDiff++;
        }
        Assert.Equal(0, shortDiff);
        Assert.True(longDiff > 0);
    }

    [Fact]
    public void ActiveDocumentSwitch_RendersNewBuffer()
    {
        var docs = new DocumentManager();
        docs.Add(new EditorDocument(TextBufferBuilder.With("one")));
        docs.Add(new EditorDocument(TextBufferBuilder.With("two\nthree\nfour")));
        var e = new EditorComponent(docs) { Bounds = new SKRect(0, 0, 500, 300) };
        docs.Select(0);
        var a = RenderHash(e);
        docs.Select(1);
        Assert.NotEqual(a, RenderHash(e));
    }
}
