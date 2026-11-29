using SkiaSharp;
using SLText.Core.Engine.Model;
using SLText.Core.Workspace;
using SLText.View.Controllers;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

public class RunControllerTests
{
    private static (TestApp t, RunController run) Create(Action<TestApp>? arrange = null)
    {
        var t = TestApp.Create(null, x =>
        {
            x.Fs.AddDirectory("/proj");
            arrange?.Invoke(x);
        });
        var run = new RunController(new RunConfigurationScanner(t.Fs), t.App.Terminal, t.App.StatusBar,
            t.App.Palette, t.App.Documents, t.App.Editor, "/home", TimeSpan.Zero);
        return (t, run);
    }

    private static bool WaitFor(Func<bool> condition)
    {
        for (int i = 0; i < 200 && !condition(); i++) Thread.Sleep(10);
        return condition();
    }

    [Fact]
    public void Scan_DefaultConfig_WhenNoLaunchSettings()
    {
        var (_, run) = Create();
        run.Scan("/proj");
        var cfg = Assert.Single(run.Configurations);
        Assert.Equal("Default Run", cfg.Name);
        Assert.Equal("dotnet run", cfg.Command);
        Assert.Equal("/proj", run.WorkspaceDirectory);
    }

    [Fact]
    public void Scan_ReadsLaunchSettingsProfiles()
    {
        var (_, run) = Create(t => t.Fs.AddFile("/proj/App/Properties/launchSettings.json",
            "{\"profiles\":{\"Http\":{\"commandName\":\"Project\"},\"Tool\":{\"commandName\":\"Executable\"}}}"));
        run.Scan("/proj");
        Assert.Equal(new[] { "Http", "Tool" }, run.Configurations.Select(c => c.Name));
        Assert.Equal("dotnet run", run.Configurations[0].Command);
        Assert.Equal("Executable", run.Configurations[1].Command);
        Assert.Equal("/proj/App", run.Configurations[0].WorkingDirectory);
    }

    [Fact]
    public void Execute_WithoutActiveConfiguration_DoesNothing()
    {
        var (t, run) = Create();
        int starts = t.Processes.StartCalls.Count;
        run.ExecuteActive();
        Assert.Equal(starts, t.Processes.StartCalls.Count);
        Assert.False(t.App.Terminal.IsVisible);
    }

    [Fact]
    public void Selector_ListsConfigurations_AndChoosingOneRunsIt()
    {
        var (t, run) = Create();
        run.Scan("/proj");

        run.OpenSelector();
        Assert.True(t.App.Palette.IsVisible);
        var chosen = t.App.Palette.GetSelectedCommand()!;
        Assert.Equal("Run Configuration", chosen.Category);
        Assert.Equal("Default Run", chosen.Name);

        chosen.Action();

        Assert.False(t.App.Palette.IsVisible);
        Assert.Same(run.Configurations[0], run.Active);
        Assert.True(t.App.Terminal.IsVisible);
        Assert.True(WaitFor(() => t.Processes.Last!.Written.Contains("dotnet run\n")));
    }

    [Fact]
    public void Compound_RunsEveryChild()
    {
        var (t, run) = Create();
        run.Scan("/proj");
        var a = new RunConfiguration { Name = "A", Command = "echo a", WorkingDirectory = "/proj" };
        var b = new RunConfiguration { Name = "B", Command = "echo b", WorkingDirectory = "/proj" };
        var compound = new RunConfiguration { Name = "All", Type = RunType.Compound, ChildrenIds = { a.Id, b.Id } };
        run.SetConfigurations(new[] { a, b, compound });
        run.OpenSelector();
        t.App.Palette.HandleInput("All", false);
        t.App.Palette.GetSelectedCommand()!.Action();

        Assert.True(WaitFor(() => t.Processes.Processes.Any(p => p.Written.Contains("echo a\n"))
                                  && t.Processes.Processes.Any(p => p.Written.Contains("echo b\n"))));
    }

    [Fact]
    public void GutterClickOnTest_RunsDotnetTestFilteredByIdentifier()
    {
        var (t, run) = Create();
        run.Scan("/proj");
        t.App.Documents.Active.Buffer.LoadText("[Fact]\npublic void MyTest()\n{\n}");
        t.App.Editor.Bounds = new SKRect(0, 0, 800, 600);

        t.App.Editor.HandleGutterClick(5, 5);

        Assert.True(WaitFor(() => t.Processes.Processes.Any(p => p.Written.Any(w => w.Contains("dotnet test --filter FullyQualifiedName~MyTest")))));
    }

    [Theory]
    [InlineData("[Fact] public void SameLine() {}", "SameLine")]
    [InlineData("[Fact]\n[Trait(\"a\", \"b\")]\npublic async Task WithTrait()", "WithTrait")]
    [InlineData("[TestClass]\npublic class MyTests", "MyTests")]
    public void GutterClick_FindsTargetOnSameLineOrAfterOtherAttributes(string code, string identifier)
    {
        var (t, run) = Create();
        run.Scan("/proj");
        t.App.Documents.Active.Buffer.LoadText(code);
        t.App.Editor.Bounds = new SKRect(0, 0, 800, 600);

        t.App.Editor.HandleGutterClick(5, 5);

        Assert.True(WaitFor(() => t.Processes.Processes.Any(p =>
            p.Written.Any(w => w.Contains("FullyQualifiedName~" + identifier)))));
    }

    [Fact]
    public async Task RunSingleAsync_SendsCommand_AndCanBeAwaited()
    {
        var (t, run) = Create();
        await run.RunSingleAsync(new RunConfiguration { Name = "X", Command = "echo x", WorkingDirectory = "/proj" });
        Assert.Contains("echo x\n", t.Processes.Last!.Written);
    }

    [Fact]
    public void Commands_AreRegisteredWithShortcuts()
    {
        var (t, run) = Create();
        var reg = t.App.Input.Commands;
        Assert.True(reg.TryGetByChord(SLText.Core.Input.KeyChord.Parse("F5"), out var f5));
        Assert.Equal("Run Configuration", f5.Name);
        Assert.Equal("Select Run Template...", reg.Find("Select Run Template...")!.Name);
        Assert.NotNull(reg.Find("Stop Execution"));
        GC.KeepAlive(run);
    }

    [Fact]
    public void StopExecution_ShutsDownTerminals()
    {
        var (t, _) = Create();
        var shell = t.Processes.Last!;
        t.App.Input.Commands.Find("Stop Execution")!.Action();
        Assert.True(shell.Killed);
    }
}
