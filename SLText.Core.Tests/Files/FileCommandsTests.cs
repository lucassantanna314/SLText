using SLText.Core.Commands;
using SLText.Core.Engine;
using SLText.Testing.Builders;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Files;

// Caracterizacao: o Core ainda faz I/O direto (File.WriteAllText), entao usa diretorio temporario.
// Na R1 trocar por IFileSystem.
public sealed class FileCommandsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sltext-f1c-" + Guid.NewGuid().ToString("N"));

    public FileCommandsTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private SaveFileCommand NewSave(FakeDialogService dialog, TextBuffer buffer, List<string> saved) =>
        new(dialog, buffer, saved.Add, () => _dir);

    [Fact]
    public void Save_WithoutPath_AsksDialogAndWritesFile()
    {
        var path = Path.Combine(_dir, "a.txt");
        var dialog = new FakeDialogService().EnqueueSaveFile(path);
        var saved = new List<string>();
        NewSave(dialog, TextBufferBuilder.With("ola\nmundo"), saved).Execute();

        Assert.Single(dialog.SaveFileCalls);
        Assert.Equal(_dir, dialog.SaveFileCalls[0].DefaultDirectory);
        Assert.Equal("txt,cs,html,htm,css,js,razor,rhex,json", dialog.SaveFileCalls[0].Filter);
        Assert.Equal("ola" + Environment.NewLine + "mundo", File.ReadAllText(path));
        Assert.Equal(new[] { path }, saved);
    }

    [Fact]
    public void Save_DialogCancelled_WritesNothingAndNoCallback()
    {
        var dialog = new FakeDialogService().EnqueueSaveFile(null);
        var saved = new List<string>();
        NewSave(dialog, TextBufferBuilder.With("x"), saved).Execute();

        Assert.Empty(saved);
        Assert.Empty(Directory.GetFiles(_dir));
    }

    [Fact]
    public void Save_WithSetPath_DoesNotAskDialog()
    {
        var path = Path.Combine(_dir, "b.txt");
        var dialog = new FakeDialogService();
        var saved = new List<string>();
        var cmd = NewSave(dialog, TextBufferBuilder.With("conteudo"), saved);
        cmd.SetPath(path);
        cmd.Execute();

        Assert.Empty(dialog.SaveFileCalls);
        Assert.Equal("conteudo", File.ReadAllText(path));
        Assert.Single(saved);
    }

    [Fact]
    public void Save_RemembersPathAfterFirstSave()
    {
        var path = Path.Combine(_dir, "c.txt");
        var dialog = new FakeDialogService().EnqueueSaveFile(path);
        var cmd = NewSave(dialog, TextBufferBuilder.With("1"), new());
        cmd.Execute();
        cmd.Execute();

        Assert.Single(dialog.SaveFileCalls);
    }

    [Fact]
    public void Save_WriteFailure_IsSwallowedWithoutCallback()
    {
        var bad = Path.Combine(_dir, "nao-existe", "x.txt");
        var dialog = new FakeDialogService().EnqueueSaveFile(bad);
        var saved = new List<string>();
        var ex = Record.Exception(() => NewSave(dialog, TextBufferBuilder.With("x"), saved).Execute());

        Assert.Null(ex);
        Assert.Empty(saved);
    }

    [Fact]
    public void Save_Undo_IsNoOp()
    {
        var path = Path.Combine(_dir, "d.txt");
        var cmd = NewSave(new FakeDialogService(), TextBufferBuilder.With("z"), new());
        cmd.SetPath(path);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("z", File.ReadAllText(path));
    }

    private static OpenFileCommand NewOpen(FakeDialogService dialog, List<(string?, bool)> calls, Func<bool>? dirty = null)
    {
        var buffer = TextBufferBuilder.Empty();
        var save = new SaveFileCommand(dialog, buffer, _ => { }, () => "/");
        return new OpenFileCommand(dialog, buffer, (p, o) => calls.Add((p, o)), () => "/last", save, dirty ?? (() => false), new UndoManager());
    }

    [Fact]
    public void Open_PathChosen_InvokesCallbackWithIsOpeningTrue()
    {
        var dialog = new FakeDialogService().EnqueueOpenFile("/tmp/x.cs");
        var calls = new List<(string?, bool)>();
        NewOpen(dialog, calls).Execute();

        Assert.Equal(new[] { ((string?)"/tmp/x.cs", true) }, calls);
        Assert.Equal("/last", dialog.OpenFileCalls[0].DefaultDirectory);
        Assert.Equal("txt,cs,html,css,js,razor,xml,rhex,json", dialog.OpenFileCalls[0].Filter);
    }

    [Fact]
    public void Open_Cancelled_NoCallback()
    {
        var calls = new List<(string?, bool)>();
        NewOpen(new FakeDialogService().EnqueueOpenFile(null), calls).Execute();
        Assert.Empty(calls);
    }

    [Fact]
    public void Open_WhenDirty_DoesNotAskToSave_FlowIsOutsideCommand()
    {
        // Achado: o fluxo "sujo -> perguntar" NAO esta no comando; o isDirtyCheck e ignorado.
        var dialog = new FakeDialogService().EnqueueOpenFile("/tmp/y.txt");
        var calls = new List<(string?, bool)>();
        NewOpen(dialog, calls, () => true).Execute();

        Assert.Empty(dialog.AskToSaveCalls);
        Assert.Single(calls);
    }

    [Fact]
    public void New_InvokesCallbackWithNullPathAndTrue_AndNeverAsksDialog()
    {
        var dialog = new FakeDialogService();
        var calls = new List<(string?, bool)>();
        var buffer = TextBufferBuilder.With("sujo");
        var cmd = new NewFileCommand(buffer, new CursorManager(buffer), dialog,
            new SaveFileCommand(dialog, buffer, _ => { }, () => "/"), () => true,
            (p, o) => calls.Add((p, o)), new UndoManager());
        cmd.Execute();
        cmd.Undo();

        Assert.Equal(new[] { ((string?)null, true) }, calls);
        Assert.Empty(dialog.AskToSaveCalls);
        Assert.Equal("sujo", buffer.GetAllText());
    }
}
