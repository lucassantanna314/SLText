using SLText.Testing.Fakes;
using SLText.View.Composition;
using SLText.View.Controllers;

namespace SLText.View.Tests.Composition;

/// <summary>Monta o grafo real com fakes de plataforma (sem janela de verdade abrindo).</summary>
public sealed class TestApp
{
    public FakeFileSystem Fs { get; } = new();
    public FakeDialogService Dialogs { get; } = new();
    public FakeClipboard Clipboard { get; } = new();
    public FakeProcessRunner Processes { get; } = new();
    public EditorApp App { get; private set; } = null!;

    /// <summary>Apps criados no teste corrente; <see cref="ShutdownTerminalsAfterTestAttribute"/> os encerra.</summary>
    internal static readonly List<TestApp> Created = new();

    public static TestApp Create(string? fileToOpen = null, Action<TestApp>? arrange = null)
    {
        var t = new TestApp();
        arrange?.Invoke(t);
        t.App = CompositionRoot.Create(fileToOpen,
            new PlatformServices(t.Fs, t.Dialogs, t.Clipboard, t.Processes));
        lock (Created) Created.Add(t);
        return t;
    }
}

public class CompositionRootTests
{
    [Fact]
    public void Create_BuildsFullGraph_WithNoNullMembers()
    {
        var t = TestApp.Create();
        var app = t.App;

        foreach (var prop in typeof(EditorApp).GetProperties())
            Assert.NotNull(prop.GetValue(app));
    }

    [Fact]
    public void Create_StartsWithOneEmptyDocument()
    {
        var app = TestApp.Create().App;
        Assert.Single(app.Documents.Documents);
        Assert.Null(app.Documents.Active.FilePath);
    }

    [Fact]
    public void Create_WithFile_LoadsItAsActiveDocument()
    {
        var app = TestApp.Create("/p/a.cs", t => t.Fs.AddFile("/p/a.cs", "hello\tworld")).App;
        Assert.Equal("/p/a.cs", app.Documents.Active.FilePath);
        Assert.Equal("hello    world", app.Documents.Active.Buffer.GetAllText());
    }

    [Fact]
    public void Create_RegistersViewCommandsInRegistry()
    {
        var reg = TestApp.Create().App.Input.Commands;
        foreach (var name in new[]
                 {
                     "Open Folder", "Toggle Explorer", "Toggle Terminal", "Toggle Light/Dark Theme",
                     "Focus Explorer Search", "Close Tab", "Next Tab", "Previous Tab", "Interrupt Terminal",
                     "Run Configuration", "Select Run Template...", "Stop Execution",
                 })
            Assert.NotNull(reg.Find(name));
    }

    [Fact]
    public void ViewShortcuts_AreResolvedByChord()
    {
        var reg = TestApp.Create().App.Input.Commands;
        Assert.True(reg.TryGetByChord(SLText.Core.Input.KeyChord.Parse("Ctrl+B"), out var cmd));
        Assert.Equal("Toggle Explorer", cmd.Name);
        Assert.False(reg.Find("Interrupt Terminal")!.InPalette);
    }

    [Fact]
    public void InputRouter_ModalWinsOverEditor_ForChars()
    {
        var app = TestApp.Create().App;
        app.Modal.Show("t", "m");
        Assert.True(app.Router.RouteChar('a', false));
        Assert.Equal("", app.Documents.Active.Buffer.GetAllText());
    }

    [Fact]
    public void InputRouter_TypesIntoEditor_AndMarksDirty()
    {
        var app = TestApp.Create().App;
        Assert.True(app.Router.RouteChar('a', false));
        Assert.Equal("a", app.Documents.Active.Buffer.GetAllText());
        Assert.True(app.Documents.Active.IsDirty);
    }

    [Fact]
    public void CtrlV_PastesFromInjectedClipboard()
    {
        var t = TestApp.Create();
        t.Clipboard.Text = "pasted";
        t.App.Router.RouteKey(Silk.NET.Input.Key.V, true, false);
        Assert.Equal("pasted", t.App.Documents.Active.Buffer.GetAllText());
        Assert.True(t.App.Documents.Active.IsDirty);
    }
}
