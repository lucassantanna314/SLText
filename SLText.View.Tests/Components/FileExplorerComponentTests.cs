using SkiaSharp;
using SLText.Core.Engine.Model;
using SLText.Testing.Fakes;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class FileExplorerComponentTests
{
    private const string Root = "/proj";
    private static string P(params string[] parts) => Root + "/" + string.Join("/", parts);

    private static FakeFileSystem Fs() => new FakeFileSystem()
        .AddDirectory(Root)
        .AddDirectory(P("src"))
        .AddFile(P("src", "a.cs"))
        .AddFile(P("src", "b.cs"))
        .AddFile(P("readme.md"))
        .AddFile(P("zeta.txt"));

    private static FileExplorerComponent Make(FakeFileSystem? fs = null, float height = 400)
    {
        var e = new FileExplorerComponent(fs ?? Fs())
        {
            Bounds = new SKRect(0, 0, 250, height),
            IsVisible = true,
        };
        e.SetRootDirectory(Root);
        return e;
    }

    // Linha i da lista fica em y = 60 + 25*i (centro ~ y-3): clicar em y = 55 + 25*i cai na linha i.
    private static float RowY(int i) => 55 + 25 * i;

    [Fact]
    public void SetRootDirectory_MissingPath_KeepsNoRoot()
    {
        var e = new FileExplorerComponent(Fs());
        e.SetRootDirectory("/nope");
        Assert.False(e.HasRoot);
    }

    [Fact]
    public void SetRootDirectory_ListsFoldersFirstThenByName()
    {
        var e = Make();
        Assert.True(e.HasRoot);
        Assert.Equal("src", e.GetNodeAt(10, RowY(0))!.Name);
        Assert.Equal("readme.md", e.GetNodeAt(10, RowY(1))!.Name);
        Assert.Equal("zeta.txt", e.GetNodeAt(10, RowY(2))!.Name);
        Assert.Null(e.GetNodeAt(10, RowY(3)));
    }

    [Fact]
    public void GetNodeAt_SearchBoxArea_ReturnsNull()
    {
        var e = Make();
        Assert.Null(e.GetNodeAt(10, 20));
    }

    [Fact]
    public void GetNodeAt_Hidden_OrOutsideBounds_ReturnsNull()
    {
        var e = Make();
        Assert.Null(e.GetNodeAt(500, RowY(0)));
        e.IsVisible = false;
        Assert.Null(e.GetNodeAt(10, RowY(0)));
    }

    [Fact]
    public void Node_Properties_ReflectFileSystem()
    {
        var e = Make();
        var dir = e.GetNodeAt(10, RowY(0))!;
        var file = e.GetNodeAt(10, RowY(1))!;
        Assert.True(dir.IsDirectory);
        Assert.False(file.IsDirectory);
        Assert.Equal(P("readme.md"), file.FullPath);
        Assert.Equal(0, file.Level);
    }

    [Fact]
    public void Expand_LoadSubNodes_ShowsChildrenAndShiftsFollowingRows()
    {
        var e = Make();
        var dir = e.GetNodeAt(10, RowY(0))!;
        e.LoadSubNodes(dir);
        dir.IsExpanded = true;

        Assert.Equal("a.cs", e.GetNodeAt(10, RowY(1))!.Name);
        Assert.Equal(1, e.GetNodeAt(10, RowY(1))!.Level);
        Assert.Equal("b.cs", e.GetNodeAt(10, RowY(2))!.Name);
        Assert.Equal("readme.md", e.GetNodeAt(10, RowY(3))!.Name);

        dir.IsExpanded = false;
        e.OnFolderCollapsed();
        Assert.Equal("readme.md", e.GetNodeAt(10, RowY(1))!.Name);
    }

    [Fact]
    public void LoadSubNodes_OnFile_DoesNothing()
    {
        var e = Make();
        var file = e.GetNodeAt(10, RowY(1))!;
        e.LoadSubNodes(file);
        Assert.Empty(file.Children);
    }

    [Fact]
    public void LoadSubNodes_Reload_DoesNotDuplicateChildren()
    {
        var e = Make();
        var dir = e.GetNodeAt(10, RowY(0))!;
        e.LoadSubNodes(dir);
        e.LoadSubNodes(dir);
        Assert.Equal(2, dir.Children.Count);
    }

    [Fact]
    public void Refresh_PicksUpNewFiles()
    {
        var fs = Fs();
        var e = Make(fs);
        fs.AddFile(P("new.txt"));
        e.Refresh();
        Assert.Equal("new.txt", e.GetNodeAt(10, RowY(1))!.Name);
    }

    [Fact]
    public void Search_FiltersCaseInsensitively_AndHighlightsMatchesOnly()
    {
        var e = Make();
        e.HandleSearchInput("ZET", false);
        Assert.Equal("ZET", e.SearchText);
        Assert.Equal("zeta.txt", e.GetNodeAt(10, RowY(0))!.Name);
        Assert.Null(e.GetNodeAt(10, RowY(1)));
    }

    [Fact]
    public void Search_Backspace_RestoresFullTree()
    {
        var e = Make();
        e.HandleSearchInput("zeta", false);
        for (int i = 0; i < 4; i++) e.HandleSearchInput("", true);
        Assert.Equal("", e.SearchText);
        Assert.Equal("src", e.GetNodeAt(10, RowY(0))!.Name);
    }

    [Fact]
    public void Search_LooksInsideUnloadedFolders_LoadingThemLazily()
    {
        var e = Make();
        e.HandleSearchInput("a.cs", false);
        var parent = e.GetNodeAt(10, RowY(0))!;
        Assert.Equal("src", parent.Name);
        Assert.Equal("a.cs", e.GetNodeAt(10, RowY(1))!.Name);
        Assert.Null(e.GetNodeAt(10, RowY(2)));
    }

    [Fact]
    public void Search_InsideLoadedFolder_KeepsParent_ShowsOnlyMatchingChildren()
    {
        var e = Make();
        e.LoadSubNodes(e.GetNodeAt(10, RowY(0))!);
        e.HandleSearchInput("b.cs", false);
        Assert.Equal("src", e.GetNodeAt(10, RowY(0))!.Name);
        Assert.Equal("b.cs", e.GetNodeAt(10, RowY(1))!.Name);
        Assert.Null(e.GetNodeAt(10, RowY(2)));
    }

    [Fact]
    public void Search_FolderMatchingByNameOnly_DoesNotShowAllItsChildren()
    {
        var e = Make();
        e.HandleSearchInput("src", false);
        Assert.Equal("src", e.GetNodeAt(10, RowY(0))!.Name);
        Assert.Null(e.GetNodeAt(10, RowY(1)));
    }

    [Fact]
    public void Search_DoesNotChangeIsExpanded_AndClearingRestoresUserState()
    {
        var e = Make();
        var src = e.GetNodeAt(10, RowY(0))!;
        Assert.False(src.IsExpanded);
        e.HandleSearchInput("b.cs", false);
        Assert.False(src.IsExpanded);
        e.ClearSearch();
        Assert.False(src.IsExpanded);
        Assert.Equal("readme.md", e.GetNodeAt(10, RowY(1))!.Name);   // pasta continua fechada
    }

    [Fact]
    public void Search_ScrolledDownInBigFolder_ResetsScrollSoResultsAreVisible()
    {
        var fs = Fs();
        for (int i = 0; i < 200; i++) fs.AddFile(P($"file{i:000}.txt"));
        var e = Make(fs, height: 300);
        e.ApplyScroll(0, 100000);                 // rola até o fim da lista grande
        Assert.True(e.ScrollY > 0);

        e.HandleSearchInput("zeta", false);       // poucos resultados: devem aparecer no topo

        Assert.Equal(0, e.ScrollY);
        Assert.Equal("zeta.txt", e.GetNodeAt(10, RowY(0))!.Name);
    }

    [Fact]
    public void ClearSearch_ResetsTextFocusAndScroll()
    {
        var e = Make();
        e.IsFocused = true;
        e.HandleSearchInput("zeta", false);
        e.ScrollY = 30;
        e.ClearSearch();
        Assert.Equal("", e.SearchText);
        Assert.False(e.IsFocused);
        Assert.Equal(0, e.ScrollY);
        Assert.Equal("src", e.GetNodeAt(10, RowY(0))!.Name);
    }

    [Fact]
    public void ApplyScroll_ClampsToContent()
    {
        var fs = Fs();
        for (int i = 0; i < 30; i++) fs.AddFile(P($"f{i:00}.txt"));
        var e = Make(fs, height: 200);
        e.ApplyScroll(0, -10);
        Assert.Equal(0, e.ScrollY);
        e.ApplyScroll(0, 100000);
        // 33 itens * 25 = 825; max = 825 - 200 + 60
        Assert.Equal(685, e.ScrollY);
    }

    [Fact]
    public void ApplyScroll_ShortContent_StaysZero()
    {
        var e = Make(height: 600);
        e.ApplyScroll(0, 500);
        Assert.Equal(0, e.ScrollY);
    }

    [Fact]
    public void GetNodeAt_AccountsForScroll()
    {
        var fs = Fs();
        for (int i = 0; i < 30; i++) fs.AddFile(P($"f{i:00}.txt"));
        var e = Make(fs, height: 200);
        e.ScrollY = 50; // duas linhas
        // y de tela + scroll => linha 2 da lista (src, f00, f01)
        Assert.Equal("f01.txt", e.GetNodeAt(10, RowY(0))!.Name);
    }

    [Fact]
    public void IsOnResizeBorder_IsPlusMinus5AroundRightEdge()
    {
        var e = Make();
        Assert.True(e.IsOnResizeBorder(250));
        Assert.True(e.IsOnResizeBorder(245));
        Assert.True(e.IsOnResizeBorder(255));
        Assert.False(e.IsOnResizeBorder(244.9f));
        Assert.False(e.IsOnResizeBorder(255.1f));
    }

    [Fact]
    public void Width_DefaultIs250()
        => Assert.Equal(250, new FileExplorerComponent(Fs()).Width);

    [Fact]
    public void VerticalScrollbarDrag_ScrollsContent()
    {
        var fs = Fs();
        for (int i = 0; i < 30; i++) fs.AddFile(P($"f{i:00}.txt"));
        var e = Make(fs, height: 200);

        e.OnMouseDown(245, 5); // dentro da barra vertical (largura 10 px junto à borda direita)
        Assert.True(e.WasDragging);
        e.OnMouseMove(245, 45);
        Assert.True(e.ScrollY > 0);
        e.OnMouseUp();
        Assert.False(e.WasDragging);
    }

    [Fact]
    public void MouseDown_OutsideScrollbars_DoesNotDrag()
    {
        var e = Make();
        e.OnMouseDown(100, 100);
        Assert.False(e.WasDragging);
        float before = e.ScrollY;
        e.OnMouseMove(100, 300);
        Assert.Equal(before, e.ScrollY);
    }

    [Fact]
    public void SetSelectedFile_ChangesRenderedPixels()
    {
        var e = Make();
        using var a = RenderHarness.Draw(260, 400, e.Render);
        e.SetSelectedFile(P("readme.md"));
        using var b = RenderHarness.Draw(260, 400, e.Render);
        Assert.False(RenderHarness.SamePixels(a, b));
    }

    [Fact]
    public void Render_Hidden_DrawsNothing()
    {
        var e = Make();
        e.IsVisible = false;
        using var bmp = RenderHarness.Draw(260, 400, e.Render);
        Assert.False(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_FocusedSearchAndHighlight_ChangePixels()
    {
        var e = Make();
        using var a = RenderHarness.Draw(260, 400, e.Render);
        e.IsFocused = true;
        using var b = RenderHarness.Draw(260, 400, e.Render);
        e.HandleSearchInput("e", false);
        using var c = RenderHarness.Draw(260, 400, e.Render);
        Assert.False(RenderHarness.SamePixels(a, b));
        Assert.False(RenderHarness.SamePixels(b, c));
    }

    [Fact]
    public void Render_LongNames_ProducesHorizontalScrollRange()
    {
        var fs = Fs();
        fs.AddFile(P(new string('x', 120) + ".txt"));
        var e = Make(fs);
        using var _ = RenderHarness.Draw(260, 400, e.Render); // calcula a largura do conteúdo
        e.ApplyScroll(100000, 0);
        Assert.True(e.ScrollX > 0);
        e.ApplyScroll(-100000, 0);
        Assert.Equal(0, e.ScrollX);
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        var e = Make();
        e.ApplyTheme(EditorTheme.Dark);
        using var dark = RenderHarness.Draw(260, 400, e.Render);
        e.ApplyTheme(EditorTheme.Light);
        using var light = RenderHarness.Draw(260, 400, e.Render);
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}

public class FileTreeFilterTests
{
    [Fact]
    public void Apply_KeepsMatchingNames_AndDropsOthers()
    {
        var fs = new FakeFileSystem().AddDirectory("/r").AddFile("/r/a.cs").AddFile("/r/b.txt");
        var nodes = new List<FileNode> { new("/r/a.cs", fs), new("/r/b.txt", fs) };
        var f = new FileTreeFilter();
        f.Apply(nodes, "cs");
        Assert.Equal("a.cs", Assert.Single(f.Roots(nodes)).Name);
    }

    [Fact]
    public void Apply_FolderWithMatchingChild_IsOpenByFilter_WithoutMutatingIsExpanded()
    {
        var fs = new FakeFileSystem().AddDirectory("/r").AddDirectory("/r/d").AddFile("/r/d/x.cs").AddFile("/r/d/y.txt");
        var dir = new FileNode("/r/d", fs);
        dir.Children.Add(new FileNode("/r/d/x.cs", fs, 1));
        dir.Children.Add(new FileNode("/r/d/y.txt", fs, 1));
        var nodes = new List<FileNode> { dir };
        var f = new FileTreeFilter();
        f.Apply(nodes, "x.cs");
        Assert.Single(f.Roots(nodes));
        Assert.True(f.IsOpen(dir));
        Assert.False(dir.IsExpanded);
        Assert.Equal("x.cs", Assert.Single(f.Children(dir)).Name);
        f.Clear();
        Assert.False(f.IsOpen(dir));
    }

    [Fact]
    public void Apply_FolderMatchingByNameOnly_IsNotOpen()
    {
        var fs = new FakeFileSystem().AddDirectory("/r").AddDirectory("/r/docs");
        var dir = new FileNode("/r/docs", fs);
        var nodes = new List<FileNode> { dir };
        var f = new FileTreeFilter();
        f.Apply(nodes, "doc");
        Assert.Single(f.Roots(nodes));
        Assert.False(f.IsOpen(dir));
    }
}
