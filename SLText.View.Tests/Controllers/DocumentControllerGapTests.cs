using Silk.NET.Input;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

/// <summary>Lacunas do fluxo de documentos: arquivo inexistente, salvar (com e sem caminho), fechar abas.</summary>
public class DocumentControllerGapTests
{
    private static TestApp Make(Action<TestApp>? arrange = null) => TestApp.Create(null, t =>
    {
        t.Fs.AddDirectory("/p");
        arrange?.Invoke(t);
    });

    [Fact]
    public void Open_NonexistentFile_CreatesEmptyDocumentWithThatPath_AndRaisesFileOpened()
    {
        var app = Make().App;
        string? opened = null;
        app.DocumentController.FileOpened += p => opened = p;

        app.DocumentController.Open("/p/ghost.cs");

        Assert.Equal("/p/ghost.cs", app.Documents.Active.FilePath);
        Assert.Equal("", app.Text());
        Assert.Equal("/p/ghost.cs", opened);
        Assert.Single(app.Documents.Documents);   // substituiu a aba vazia
    }

    [Fact]
    public void Open_File_NormalizesTabsToFourSpaces_AndDoesNotMarkDirty()
    {
        var app = Make(t => t.Fs.AddFile("/p/t.cs", "\tx")).App;
        app.DocumentController.Open("/p/t.cs");
        Assert.Equal("    x", app.Text());
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Open_ViaCtrlO_Cancelled_ChangesNothing()
    {
        var t = Make();
        t.App.Input.HandleShortcut(true, false, "O");   // diálogo devolve null
        Assert.Single(t.Dialogs.OpenFileCalls);
        Assert.Single(t.App.Documents.Documents);
        Assert.Null(t.App.Documents.Active.FilePath);
    }

    [Fact]
    public void Open_OverPathlessTabWithUnsavedText_OpensInNewTab_KeepingDraft()
    {
        var app = Make(t => t.Fs.AddFile("/p/a.cs", "A")).App;
        app.Type("draft");
        app.DocumentController.Open("/p/a.cs");
        Assert.Equal(2, app.Documents.Documents.Count);
        Assert.Equal("A", app.Text());
        Assert.Equal("draft", app.Documents.Documents[0].Buffer.GetAllText());
    }

    [Fact]
    public void Open_EmptyOrNullPath_AddsEmptyTab()
    {
        var app = Make().App;
        app.DocumentController.Open("");
        app.DocumentController.Open(null);
        Assert.Equal(3, app.Documents.Documents.Count);
        Assert.Equal(2, app.Documents.ActiveIndex);
    }

    [Fact]
    public void Open_Existing_UpdatesLastDirectory()
    {
        var app = Make(t => t.Fs.AddFile("/p/sub/a.cs", "A")).App;
        app.DocumentController.Open("/p/sub/a.cs");
        Assert.Equal("/p/sub", app.Input.GetLastDirectory());
    }

    [Fact]
    public void Save_DocumentWithPath_WritesDirectly_WithoutDialog()
    {
        var t = Make(x => x.Fs.AddFile("/p/a.cs", "A"));
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.Type("z");
        Assert.True(app.Documents.Active.IsDirty);

        app.Key(Key.S, ctrl: true);

        Assert.Empty(t.Dialogs.SaveFileCalls);
        Assert.Equal("zA", t.Fs.Files["/p/a.cs"]);
        Assert.False(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void SaveAs_DocumentWithPath_WritesCopyAndSwitchesDocumentToNewPath()
    {
        var t = Make(x => x.Fs.AddFile("/p/a.cs", "A"));
        t.Dialogs.EnqueueSaveFile("/p/b.cs");
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.Type("z");

        app.Key(Key.S, ctrl: true, shift: true);

        Assert.Single(t.Dialogs.SaveFileCalls);
        Assert.Equal("/p", t.Dialogs.SaveFileCalls[0].DefaultDirectory);
        Assert.Equal("zA", t.Fs.Files["/p/b.cs"]);
        Assert.Equal("A", t.Fs.Files["/p/a.cs"]);                    // original intacto
        Assert.Equal("/p/b.cs", app.Documents.Active.FilePath);
        Assert.False(app.Documents.Active.IsDirty);

        app.Type("y");
        app.Key(Key.S, ctrl: true);                                  // Ctrl+S agora grava no novo caminho
        Assert.Single(t.Dialogs.SaveFileCalls);
        Assert.Equal("zyA", t.Fs.Files["/p/b.cs"]);
        Assert.Equal("A", t.Fs.Files["/p/a.cs"]);
    }

    [Fact]
    public void SaveAs_Cancelled_KeepsPathAndDirty()
    {
        var t = Make(x => x.Fs.AddFile("/p/a.cs", "A"));
        t.Dialogs.EnqueueSaveFile(null);
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.Type("z");

        app.Key(Key.S, ctrl: true, shift: true);

        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
        Assert.True(app.Documents.Active.IsDirty);
        Assert.Equal("A", t.Fs.Files["/p/a.cs"]);
    }

    [Fact]
    public void Save_NewDocument_ThenSecondSave_DoesNotAskAgain()
    {
        var t = Make();
        t.Dialogs.EnqueueSaveFile("/p/n.cs");
        var app = t.App;
        app.Type("a");
        app.Key(Key.S, ctrl: true);
        app.Type("b");
        app.Key(Key.S, ctrl: true);

        Assert.Single(t.Dialogs.SaveFileCalls);
        Assert.Equal("ab", t.Fs.Files["/p/n.cs"]);
    }

    [Fact]
    public void Save_Cancelled_KeepsDocumentDirtyAndPathless()
    {
        var t = Make();
        var app = t.App;
        app.Type("a");
        app.Key(Key.S, ctrl: true);                // diálogo devolve null

        Assert.True(app.Documents.Active.IsDirty);
        Assert.Null(app.Documents.Active.FilePath);
        Assert.Empty(t.Fs.Writes);
    }

    [Fact]
    public void Save_WriteFailure_KeepsDirty_AndWarnsUser()
    {
        var t = Make(x => x.Fs.AddFile("/p/a.cs", "A"));
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.Type("z");
        t.Fs.WriteFailure = new IOException("disk full");

        app.Key(Key.S, ctrl: true);

        Assert.True(app.Documents.Active.IsDirty);
        Assert.Equal("A", t.Fs.Files["/p/a.cs"]);
        Assert.True(app.Modal.IsVisible);
        Assert.Equal("Erro ao salvar", app.Modal.Title);
        Assert.True(app.Modal.InfoOnly);
    }

    [Fact]
    public void Save_ToNewFolderThatDoesNotExist_FailsAndKeepsPathless()
    {
        var t = Make();
        t.Dialogs.EnqueueSaveFile("/nowhere/x.cs");
        var app = t.App;
        app.Type("a");
        app.Key(Key.S, ctrl: true);
        Assert.Null(app.Documents.Active.FilePath);
        Assert.True(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Save_ActiveTabOnly_OtherDirtyTabsStayDirty()
    {
        var t = Make();
        t.Dialogs.EnqueueSaveFile("/p/b.cs");
        var app = t.App;
        app.Type("a");                              // aba 0 suja
        app.DocumentController.Open(null);          // aba 1
        app.Type("b");
        app.Key(Key.S, ctrl: true);

        Assert.True(app.Documents.Documents[0].IsDirty);
        Assert.False(app.Documents.Documents[1].IsDirty);
        Assert.Equal("b", t.Fs.Files["/p/b.cs"]);
    }

    [Fact]
    public void Close_MiddleTab_KeepsActiveDocumentIdentity_WhenClosingBeforeActive()
    {
        var app = Make(t => t.Fs.AddFile("/p/a", "A").AddFile("/p/b", "B").AddFile("/p/c", "C")).App;
        app.DocumentController.Open("/p/a");
        app.DocumentController.Open("/p/b");
        app.DocumentController.Open("/p/c");     // ativa = c (índice 2)

        app.DocumentController.SelectTab(0);
        app.DocumentController.CloseActive();    // fecha a (ativa era 0): ativa passa a ser b

        Assert.Equal(2, app.Documents.Documents.Count);
        Assert.Equal("/p/b", app.Documents.Active.FilePath);
    }

    [Fact]
    public void Close_LastTab_Clean_LeavesOneFreshEmptyDocument_AndTypingStillWorks()
    {
        var app = Make(t => t.Fs.AddFile("/p/a", "A")).App;
        app.DocumentController.Open("/p/a");
        app.Key(Key.W, ctrl: true);

        Assert.Single(app.Documents.Documents);
        Assert.Null(app.Documents.Active.FilePath);
        Assert.Equal("", app.Text());
        app.Type("ok");
        Assert.Equal("ok", app.Text());
    }

    [Fact]
    public void Close_Dirty_ViaCtrlW_ShowsModal_AndEscapeCancels()
    {
        var app = Make().App;
        app.Type("a");
        app.Key(Key.W, ctrl: true);
        Assert.True(app.Modal.IsVisible);
        Assert.Contains("New File", app.Modal.Message);

        app.Key(Key.Escape);
        Assert.False(app.Modal.IsVisible);
        Assert.Equal("a", app.Text());
        Assert.True(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void Close_Dirty_YesWithExistingPath_SavesWithoutDialogThenCloses()
    {
        var t = Make(x => x.Fs.AddFile("/p/a.cs", "A"));
        var app = t.App;
        app.DocumentController.Open("/p/a.cs");
        app.DocumentController.Open(null);
        app.DocumentController.SelectTab(0);
        app.Type("z");

        app.Key(Key.W, ctrl: true);
        app.Key(Key.S);                              // "Sim" no modal

        Assert.Empty(t.Dialogs.SaveFileCalls);
        Assert.Equal("zA", t.Fs.Files["/p/a.cs"]);
        Assert.Single(app.Documents.Documents);
    }

    [Fact]
    public void NextPrevious_Tab_WrapAround_ViaShortcuts()
    {
        var app = Make().App;
        app.DocumentController.Open(null);
        app.DocumentController.Open(null);       // 3 abas, ativa = 2
        app.Key(Key.Tab, ctrl: true);
        Assert.Equal(0, app.Documents.ActiveIndex);
        app.Key(Key.Tab, ctrl: true, shift: true);
        Assert.Equal(2, app.Documents.ActiveIndex);
    }

    [Fact]
    public void NewFile_Twice_ViaCtrlN_AddsTabsWithIndependentBuffers()
    {
        var app = Make().App;
        app.Type("a");
        app.Key(Key.N, ctrl: true);
        app.Type("b");
        Assert.Equal("a", app.Documents.Documents[0].Buffer.GetAllText());
        Assert.Equal("b", app.Documents.Documents[1].Buffer.GetAllText());
    }
}
