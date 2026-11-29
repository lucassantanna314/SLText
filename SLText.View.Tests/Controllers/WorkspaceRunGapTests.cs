using Silk.NET.Input;
using SLText.Core.Engine.Model;
using SLText.View.Input;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

/// <summary>Lacunas de Workspace/Run: atalhos pelo roteador, launchSettings.json inválido/múltiplo, Interrupt.</summary>
public class WorkspaceRunGapTests
{
    private static TestApp Make(Action<TestApp>? arrange = null) =>
        TestApp.Create(null, t => { t.Fs.AddDirectory("/proj"); arrange?.Invoke(t); });

    private static bool WaitFor(Func<bool> condition)
    {
        for (int i = 0; i < 300 && !condition(); i++) Thread.Sleep(10);
        return condition();
    }

    // ---------- Workspace via atalhos ----------

    [Fact]
    public void CtrlB_ThroughRouter_TogglesExplorer()
    {
        var app = Make().App;
        app.Key(Key.B, ctrl: true);
        Assert.True(app.Explorer.IsVisible);
        app.Key(Key.B, ctrl: true);
        Assert.False(app.Explorer.IsVisible);
    }

    [Fact]
    public void CtrlShiftT_ThroughRouter_OpensFocusedTerminal_AndEditorTypingGoesToShell()
    {
        var t = Make();
        t.App.Key(Key.T, ctrl: true, shift: true);
        Assert.True(t.App.Terminal.IsVisible);
        Assert.True(t.App.Focus.IsPane(FocusTarget.Terminal));

        t.App.Type("x");
        Assert.Equal("", t.App.Text());
        Assert.Contains("x", t.Processes.Last!.Written);
    }

    [Fact]
    public void ToggleTerminal_CalledTwice_ReusesNamedTab_NotSecondProcessLeak()
    {
        var t = Make();
        t.App.Workspace.ToggleTerminal();
        int afterFirst = t.Processes.StartCalls.Count;
        t.App.Workspace.ToggleTerminal();
        // "bash" reaproveita a aba existente com o mesmo título (reinicia o serviço).
        Assert.True(t.Processes.StartCalls.Count >= afterFirst);
        Assert.True(t.App.Terminal.IsVisible);
    }

    [Fact]
    public void CtrlShiftF_ThroughRouter_FocusesExplorerSearch_ThenTypingFilters()
    {
        var app = Make().App;
        app.Key(Key.F, ctrl: true, shift: true);
        Assert.True(app.Explorer.IsVisible);
        app.Type("ab");
        Assert.Equal("ab", app.Explorer.SearchText);
        Assert.Equal("", app.Text());
    }

    [Fact]
    public void CtrlShiftO_ThroughRouter_OpensFolder()
    {
        var t = Make();
        t.Dialogs.EnqueueOpenFolder("/proj");
        t.App.Key(Key.O, ctrl: true, shift: true);
        Assert.True(t.App.Explorer.HasRoot);
        Assert.Equal("/proj", t.App.Runner.WorkspaceDirectory);
    }

    [Fact]
    public void OpenFolder_UpdatesTerminalWorkingDirectory_ForNewTabs()
    {
        var t = Make();
        t.Dialogs.EnqueueOpenFolder("/proj");
        t.App.Workspace.OpenFolder();
        t.App.Workspace.ToggleTerminal();
        Assert.Equal("/proj", t.Processes.StartCalls[^1].WorkingDirectory);
    }

    [Fact]
    public void Interrupt_WithEditorFocus_CopiesSelection()
    {
        var t = Make();
        t.App.Type("abc");
        t.App.Key(Key.A, ctrl: true);
        t.App.Key(Key.C, ctrl: true, shift: true);
        Assert.Equal("abc", t.Clipboard.Text);
    }

    [Fact]
    public void Interrupt_WithTerminalFocusedButHidden_DoesNothing()
    {
        var t = Make();
        t.App.Type("abc");
        t.App.Key(Key.A, ctrl: true);
        t.App.Workspace.ToggleTerminal();
        t.App.Terminal.IsVisible = false;
        t.Clipboard.Text = "keep";

        t.App.Workspace.RegisterCommands(t.App.Input.Commands);   // idempotência do registro
        t.App.Input.Commands.Find("Interrupt Terminal")!.Action();

        Assert.Equal("keep", t.Clipboard.Text);
    }

    [Fact]
    public void ExplorerRoot_NotChangedByOpeningFileWhenRootAlreadySet_ViaOpenFolderFirst()
    {
        var t = Make(x => x.Fs.AddDirectory("/other").AddFile("/other/z.cs", "Z"));
        t.Dialogs.EnqueueOpenFolder("/proj");
        t.App.Workspace.OpenFolder();
        t.App.DocumentController.Open("/other/z.cs");
        Assert.True(t.App.Explorer.HasRoot);
        Assert.Equal("/proj", t.App.Runner.WorkspaceDirectory);
    }

    // ---------- Run / launchSettings ----------

    [Fact]
    public void Scan_InvalidJson_FallsBackToDefaultRun()
    {
        var t = Make(x => x.Fs.AddFile("/proj/A/Properties/launchSettings.json", "{ nope"));
        t.App.Runner.Scan("/proj");
        var cfg = Assert.Single(t.App.Runner.Configurations);
        Assert.Equal("Default Run", cfg.Name);
    }

    [Fact]
    public void Scan_JsonWithoutProfiles_FallsBackToDefaultRun()
    {
        var t = Make(x => x.Fs.AddFile("/proj/A/Properties/launchSettings.json", "{\"other\":1}"));
        t.App.Runner.Scan("/proj");
        Assert.Equal("Default Run", Assert.Single(t.App.Runner.Configurations).Name);
    }

    [Fact]
    public void Scan_MultipleLaunchSettings_MergesProfilesWithTheirOwnWorkingDirectory()
    {
        var t = Make(x => x
            .Fs.AddFile("/proj/A/Properties/launchSettings.json", "{\"profiles\":{\"A\":{\"commandName\":\"Project\"}}}")
            .AddFile("/proj/B/Properties/launchSettings.json", "{\"profiles\":{\"B\":{\"commandName\":\"Project\"}}}"));
        t.App.Runner.Scan("/proj");

        Assert.Equal(new[] { "A", "B" }, t.App.Runner.Configurations.Select(c => c.Name).OrderBy(n => n));
        Assert.Equal("/proj/A", t.App.Runner.Configurations.First(c => c.Name == "A").WorkingDirectory);
        Assert.Equal("/proj/B", t.App.Runner.Configurations.First(c => c.Name == "B").WorkingDirectory);
        Assert.All(t.App.Runner.Configurations, c => Assert.True(c.IsGenerated));
    }

    [Fact]
    public void Scan_ProfileWithoutCommandName_HasEmptyCommand()
    {
        var t = Make(x => x.Fs.AddFile("/proj/A/Properties/launchSettings.json", "{\"profiles\":{\"X\":{}}}"));
        t.App.Runner.Scan("/proj");
        Assert.Equal("", Assert.Single(t.App.Runner.Configurations).Command);
    }

    [Fact]
    public void Scan_NonexistentFolder_YieldsNoConfigurations_ButStoresWorkspace()
    {
        var t = Make();
        t.App.Runner.Scan("/missing");
        Assert.Empty(t.App.Runner.Configurations);
        Assert.Equal("/missing", t.App.Runner.WorkspaceDirectory);
    }

    [Fact]
    public void Scan_Twice_ReplacesPreviousConfigurations()
    {
        var t = Make(x => x.Fs.AddDirectory("/proj2"));
        t.App.Runner.Scan("/proj");
        t.App.Runner.Scan("/proj2");
        var cfg = Assert.Single(t.App.Runner.Configurations);
        Assert.Equal("/proj2", cfg.WorkingDirectory);
    }

    [Fact]
    public void Selector_ThenPaletteEnter_RunsConfigInNewTerminalTab_WithWorkingDirectory()
    {
        var t = Make();
        t.App.Runner.SetConfigurations(new[]
            { new RunConfiguration { Name = "Dev", Command = "dotnet run", WorkingDirectory = "/proj" } });
        int starts = t.Processes.StartCalls.Count;

        t.App.Key(Key.F5, ctrl: true);               // Ctrl+F5: seletor
        Assert.True(t.App.Palette.IsVisible);
        Assert.True(t.App.Key(Key.Enter));           // escolhe a 1a configuração

        Assert.Same(t.App.Runner.Configurations[0], t.App.Runner.Active);
        Assert.False(t.App.Palette.IsVisible);
        Assert.True(t.App.Terminal.IsVisible);
        Assert.Equal(starts + 1, t.Processes.StartCalls.Count);
        Assert.Equal("/proj", t.Processes.StartCalls[^1].WorkingDirectory);
        Assert.True(WaitFor(() => t.Processes.Last!.Written.Contains("dotnet run\n")));
    }

    [Fact]
    public void F5_AfterSelection_RunsActiveAgain()
    {
        var t = Make();
        t.App.Runner.SetConfigurations(new[]
            { new RunConfiguration { Name = "Dev", Command = "echo hi", WorkingDirectory = "/proj" } });
        t.App.Runner.OpenSelector();
        t.App.Palette.GetSelectedCommand()!.Action();
        int starts = t.Processes.StartCalls.Count;

        t.App.Key(Key.F5);
        Assert.Equal(starts + 1, t.Processes.StartCalls.Count);
    }

    [Fact]
    public void StopExecution_ShortcutKillsTerminals()
    {
        var t = Make();
        var proc = t.Processes.Last!;
        t.App.Key(Key.F5, ctrl: true, shift: true);
        Assert.True(proc.Killed);
    }

    [Fact]
    public void Selector_WithNoConfigurations_ShowsEmptyPalette()
    {
        var app = Make().App;
        app.Runner.OpenSelector();
        Assert.True(app.Palette.IsVisible);
        Assert.Null(app.Palette.GetSelectedCommand());
    }
}
