using SLText.View.Input;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

public class WorkspaceControllerTests
{
    private static TestApp WithProject() => TestApp.Create(null, t =>
    {
        t.Fs.AddDirectory("/proj");
        t.Fs.AddFile("/proj/a.cs", "A");
        t.Fs.AddFile("/proj/App/Properties/launchSettings.json",
            "{\"profiles\":{\"Dev\":{\"commandName\":\"Project\"}}}");
    });

    [Fact]
    public void OpenFolder_SetsExplorerTerminalAndRunScan()
    {
        var t = WithProject();
        t.Dialogs.EnqueueOpenFolder("/proj");
        int startsBefore = t.Processes.StartCalls.Count;

        t.App.Workspace.OpenFolder();

        Assert.True(t.App.Explorer.HasRoot);
        Assert.True(t.App.Explorer.IsVisible);
        Assert.Equal("/proj", t.App.Runner.WorkspaceDirectory);
        Assert.Equal(new[] { "Dev" }, t.App.Runner.Configurations.Select(c => c.Name));
        Assert.Equal(startsBefore, t.Processes.StartCalls.Count);   // só define o diretório do terminal
    }

    [Fact]
    public void OpenFolder_Cancelled_ChangesNothing()
    {
        var t = WithProject();
        string initial = t.App.Runner.WorkspaceDirectory;

        t.App.Workspace.OpenFolder();   // diálogo devolve null

        Assert.False(t.App.Explorer.HasRoot);
        Assert.False(t.App.Explorer.IsVisible);
        Assert.Equal(initial, t.App.Runner.WorkspaceDirectory);
        Assert.Empty(t.App.Runner.Configurations);
    }

    [Fact]
    public void OpenFolder_ViaShortcut_UsesLastDirectoryInDialog()
    {
        var t = WithProject();
        t.Dialogs.EnqueueOpenFolder("/proj");
        t.App.Input.Commands.TryGetByChord(SLText.Core.Input.KeyChord.Parse("Ctrl+Shift+O"), out var cmd);
        cmd.Action();
        Assert.Single(t.Dialogs.OpenFolderCalls);
        Assert.Equal(t.App.Input.GetLastDirectory(), t.Dialogs.OpenFolderCalls[0]);
    }

    [Fact]
    public void ToggleExplorer_FlipsVisibility()
    {
        var app = WithProject().App;
        app.Workspace.ToggleExplorer();
        Assert.True(app.Explorer.IsVisible);
        app.Workspace.ToggleExplorer();
        Assert.False(app.Explorer.IsVisible);
    }

    [Fact]
    public void ToggleTerminal_ShowsFocusesAndOpensNewTab()
    {
        var t = WithProject();
        int starts = t.Processes.StartCalls.Count;

        t.App.Workspace.ToggleTerminal();

        Assert.True(t.App.Terminal.IsVisible);
        Assert.True(t.App.Focus.IsPane(FocusTarget.Terminal));
        Assert.Equal(starts + 1, t.Processes.StartCalls.Count);
    }

    [Fact]
    public void FocusExplorerSearch_ShowsExplorerAndFocusesIt()
    {
        var app = WithProject().App;
        app.Workspace.FocusExplorerSearch();
        Assert.True(app.Explorer.IsVisible);
        Assert.True(app.Focus.IsPane(FocusTarget.Explorer));
        Assert.True(app.Explorer.IsFocused);
    }

    [Fact]
    public void OpeningFileWithoutFolder_MakesItsDirectoryTheExplorerRoot()
    {
        var app = WithProject().App;
        Assert.False(app.Explorer.HasRoot);
        app.DocumentController.Open("/proj/a.cs");
        Assert.True(app.Explorer.HasRoot);
    }

    [Fact]
    public void OpeningFile_KeepsExistingExplorerRoot()
    {
        var t = WithProject();
        t.Fs.AddDirectory("/other");
        t.Fs.AddFile("/other/x.cs");
        t.Dialogs.EnqueueOpenFolder("/other");
        t.App.Workspace.OpenFolder();

        t.App.DocumentController.Open("/proj/a.cs");

        // a raiz continua /other: nenhuma configuração nova de /proj foi escaneada
        Assert.Equal("/other", t.App.Runner.WorkspaceDirectory);
    }

    [Fact]
    public void InterruptCommand_OutsideTerminal_CopiesSelection()
    {
        var t = WithProject();
        var app = t.App;
        app.Documents.Active.Buffer.LoadText("copy me");
        app.Documents.Active.Cursor.SelectAll();

        app.Input.Commands.Find("Interrupt Terminal")!.Action();

        Assert.Equal("copy me", t.Clipboard.Text);
    }

    [Fact]
    public void InterruptCommand_InsideTerminal_SendsInterruptToShell()
    {
        var t = WithProject();
        var app = t.App;
        app.Workspace.ToggleTerminal();
        var shell = t.Processes.Last!;

        app.Input.Commands.Find("Interrupt Terminal")!.Action();

        Assert.NotEmpty(shell.Written);
        Assert.Null(t.Clipboard.Text);
    }
}
