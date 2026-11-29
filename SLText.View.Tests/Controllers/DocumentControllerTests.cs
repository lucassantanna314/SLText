using SLText.Core.Documents;
using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

public class DocumentControllerTests
{
    private static TestApp WithFiles() => TestApp.Create(null, t => t.Fs.AddFile("/p/a.cs", "A").AddFile("/p/b.cs", "B"));

    [Fact]
    public void NewFile_ViaShortcut_AddsEmptyTabAndActivatesIt()
    {
        var app = TestApp.Create().App;
        app.Input.HandleShortcut(true, false, "N");
        Assert.Equal(2, app.Documents.Documents.Count);
        Assert.Equal(1, app.Documents.ActiveIndex);
        Assert.Null(app.Documents.Active.FilePath);
    }

    [Fact]
    public void Open_OnSingleEmptyTab_ReplacesIt()
    {
        var app = WithFiles().App;
        app.DocumentController.Open("/p/a.cs");
        Assert.Single(app.Documents.Documents);
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
        Assert.Equal("A", app.Documents.Active.Buffer.GetAllText());
    }

    [Fact]
    public void Open_SecondFile_AddsTab_AndSamePathSelectsExisting()
    {
        var app = WithFiles().App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open("/p/b.cs");
        Assert.Equal(2, app.Documents.Documents.Count);
        Assert.Equal("/p/b.cs", app.Documents.Active.FilePath);

        app.DocumentController.Open("/p/a.cs");
        Assert.Equal(2, app.Documents.Documents.Count);
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
    }

    [Fact]
    public void Open_ViaDialog_UsesChosenPath_AndRaisesFileOpened()
    {
        var t = WithFiles();
        t.Dialogs.EnqueueOpenFile("/p/b.cs");
        string? opened = null;
        t.App.DocumentController.FileOpened += p => opened = p;

        t.App.Input.HandleShortcut(true, false, "O");

        Assert.Equal("/p/b.cs", opened);
        Assert.Equal("/p/b.cs", t.App.Documents.Active.FilePath);
        Assert.Equal("/p", t.App.Input.GetLastDirectory());
    }

    [Fact]
    public void CloseActive_Clean_ClosesWithoutAsking()
    {
        var app = WithFiles().App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open("/p/b.cs");

        app.DocumentController.CloseActive();

        Assert.False(app.Modal.IsVisible);
        Assert.Single(app.Documents.Documents);
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
    }

    [Fact]
    public void CloseActive_LastTab_LeavesOneEmptyDocument()
    {
        var app = TestApp.Create().App;
        app.DocumentController.CloseActive();
        Assert.Single(app.Documents.Documents);
        Assert.Null(app.Documents.Active.FilePath);
    }

    [Fact]
    public void CloseActive_Dirty_AsksAndCancelKeepsTab()
    {
        var app = TestApp.Create().App;
        app.Documents.Active.IsDirty = true;

        app.DocumentController.CloseActive();
        Assert.True(app.Modal.IsVisible);
        Assert.Contains("New File", app.Modal.Message);

        app.Modal.HandleKeyDown("Escape");
        Assert.False(app.Modal.IsVisible);
        Assert.True(app.Documents.Active.IsDirty);
        Assert.Single(app.Documents.Documents);
    }

    [Fact]
    public void CloseActive_Dirty_NoDiscardsChanges()
    {
        var t = WithFiles();
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open("/p/b.cs");
        app.Documents.Active.IsDirty = true;

        app.DocumentController.CloseActive();
        app.Modal.HandleKeyDown("N");

        Assert.Single(app.Documents.Documents);
        Assert.Empty(t.Fs.Writes);
    }

    [Fact]
    public void CloseActive_Dirty_YesSavesThenCloses()
    {
        var t = WithFiles();
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open("/p/b.cs");
        app.Router.RouteChar('x', false);   // suja a aba b
        Assert.True(app.Documents.Active.IsDirty);

        app.DocumentController.CloseActive();
        app.Modal.HandleKeyDown("S");

        Assert.Single(t.Fs.Writes);
        Assert.Equal("/p/b.cs", t.Fs.Writes[0].Path);
        Assert.Equal("xB", t.Fs.Writes[0].Contents);
        Assert.Single(app.Documents.Documents);
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
    }

    [Fact]
    public void CloseActive_Dirty_YesWithCancelledSaveDialog_KeepsTabAndDraft()
    {
        var t = TestApp.Create();
        var app = t.App;
        app.Router.RouteChar('x', false);

        app.DocumentController.CloseActive();
        app.Modal.HandleKeyDown("S");   // diálogo "salvar como" devolve null (cancelado)

        Assert.Single(t.Dialogs.SaveFileCalls);
        Assert.Empty(t.Fs.Writes);
        Assert.Single(app.Documents.Documents);
        Assert.True(app.Documents.Active.IsDirty);    // não perde o rascunho se o salvar foi cancelado
        Assert.Equal("x", app.Text());
    }

    [Fact]
    public void Save_UpdatesPath_ClearsDirty_AndRaisesSaved()
    {
        var t = TestApp.Create();
        t.Fs.AddDirectory("/p");
        t.Dialogs.EnqueueSaveFile("/p/new.cs");
        var app = t.App;
        app.Router.RouteChar('z', false);
        EditorDocument? saved = null;
        app.DocumentController.Saved += d => saved = d;

        app.Input.HandleShortcut(true, false, "S");

        Assert.Equal("/p/new.cs", app.Documents.Active.FilePath);
        Assert.False(app.Documents.Active.IsDirty);
        Assert.Same(app.Documents.Active, saved);
        Assert.Equal("z", t.Fs.Files["/p/new.cs"]);
    }

    [Fact]
    public void SelectTab_SwitchesActiveDocument()
    {
        var app = WithFiles().App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open("/p/b.cs");
        app.DocumentController.SelectTab(0);
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
    }

    [Fact]
    public void TabCommands_NextPreviousClose_AreRegistered()
    {
        var app = WithFiles().App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open("/p/b.cs");
        var reg = app.Input.Commands;

        reg.Find("Previous Tab")!.Action();
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
        reg.Find("Next Tab")!.Action();
        Assert.Equal("/p/b.cs", app.Documents.Active.FilePath);
        reg.Find("Close Tab")!.Action();
        Assert.Single(app.Documents.Documents);
    }

    [Fact]
    public void ViewSync_UpdatesTitle_OnDirtyAndOnActiveChange()
    {
        var t = WithFiles();
        var app = t.App;
        var titles = new List<string>();
        var sync = new DocumentViewSync(app.Documents, app.DocumentController, app.Editor, app.StatusBar,
            app.Explorer, app.Tabs, titles.Add);

        app.DocumentController.Open("/p/a.cs");
        Assert.Equal("SLText - a.cs", titles[^1]);
        Assert.NotEqual("Plain Text", app.StatusBar.LanguageName);

        app.Router.RouteChar('x', false);
        Assert.Equal("SLText - a.cs*", titles[^1]);

        app.DocumentController.Open(null);
        Assert.Equal("SLText - New File", titles[^1]);
        GC.KeepAlive(sync);
    }

    [Fact]
    public void ActiveChanged_FinalizesPendingTyping_IntoTheOriginalTabHistory()
    {
        var app = TestApp.Create().App;
        var first = app.Documents.Active;
        app.Router.RouteChar('a', false);          // digitação pendente na aba 0
        app.Input.HandleShortcut(true, false, "N");  // muda de aba -> o grupo é entregue ao histórico da aba 0

        first.Undo.Undo();
        Assert.Equal("", first.Buffer.GetAllText());
    }
}
