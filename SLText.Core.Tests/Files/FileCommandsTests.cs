using SLText.Core.Commands;
using SLText.Core.Engine;
using SLText.Testing.Builders;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Files;

// Caracterizacao dos comandos de arquivo usando FakeFileSystem (sem disco).
public sealed class FileCommandsTests
{
    private const string _dir = "/proj";
    private readonly FakeFileSystem _fs = new FakeFileSystem().AddDirectory(_dir);

    private SaveFileCommand NewSave(FakeDialogService dialog, TextBuffer buffer, List<string> saved) =>
        new(dialog, _fs, buffer, saved.Add, () => _dir);

    [Fact]
    public void Save_WithoutPath_AsksDialogAndWritesFile()
    {
        var path = _dir + "/a.txt";
        var dialog = new FakeDialogService().EnqueueSaveFile(path);
        var saved = new List<string>();
        NewSave(dialog, TextBufferBuilder.With("ola\nmundo"), saved).Execute();

        Assert.Single(dialog.SaveFileCalls);
        Assert.Equal(_dir, dialog.SaveFileCalls[0].DefaultDirectory);
        Assert.Equal("txt,cs,html,htm,css,js,razor,rhex,json", dialog.SaveFileCalls[0].Filter);
        Assert.Equal("ola" + Environment.NewLine + "mundo", _fs.ReadAllText(path));
        Assert.Equal(new[] { path }, saved);
    }

    [Fact]
    public void SaveAs_WithExistingPath_AsksDialogAndWritesToNewPath()
    {
        var oldPath = _dir + "/a.txt";
        var newPath = _dir + "/b.txt";
        var dialog = new FakeDialogService().EnqueueSaveFile(newPath);
        var saved = new List<string>();
        var cmd = new SaveFileCommand(dialog, _fs, TextBufferBuilder.With("conteudo"), saved.Add, () => "/outra", saveAs: true);
        cmd.SetPath(oldPath);
        cmd.Execute();

        Assert.Single(dialog.SaveFileCalls);
        Assert.Equal(_dir, dialog.SaveFileCalls[0].DefaultDirectory);   // abre na pasta do arquivo atual
        Assert.Equal("conteudo", _fs.ReadAllText(newPath));
        Assert.False(_fs.FileExists(oldPath));                          // o arquivo original não é tocado
        Assert.Equal(new[] { newPath }, saved);
    }

    [Fact]
    public void SaveAs_WithoutPath_UsesLastDirectory()
    {
        var dialog = new FakeDialogService().EnqueueSaveFile(_dir + "/n.txt");
        new SaveFileCommand(dialog, _fs, TextBufferBuilder.With("x"), _ => { }, () => "/ultima", saveAs: true).Execute();
        Assert.Equal("/ultima", dialog.SaveFileCalls[0].DefaultDirectory);
    }

    [Fact]
    public void SaveAs_DialogCancelled_WritesNothingAndKeepsDocumentUntouched()
    {
        var dialog = new FakeDialogService().EnqueueSaveFile(null);
        var saved = new List<string>();
        var cmd = new SaveFileCommand(dialog, _fs, TextBufferBuilder.With("x"), saved.Add, () => _dir, saveAs: true);
        cmd.SetPath(_dir + "/a.txt");
        cmd.Execute();

        Assert.Empty(saved);
        Assert.Empty(_fs.Files);
    }

    [Fact]
    public void Save_DialogCancelled_WritesNothingAndNoCallback()
    {
        var dialog = new FakeDialogService().EnqueueSaveFile(null);
        var saved = new List<string>();
        NewSave(dialog, TextBufferBuilder.With("x"), saved).Execute();

        Assert.Empty(saved);
        Assert.Empty(_fs.Files);
    }

    [Fact]
    public void Save_WithSetPath_DoesNotAskDialog()
    {
        var path = _dir + "/b.txt";
        var dialog = new FakeDialogService();
        var saved = new List<string>();
        var cmd = NewSave(dialog, TextBufferBuilder.With("conteudo"), saved);
        cmd.SetPath(path);
        cmd.Execute();

        Assert.Empty(dialog.SaveFileCalls);
        Assert.Equal("conteudo", _fs.ReadAllText(path));
        Assert.Single(saved);
    }

    [Fact]
    public void Save_RemembersPathAfterFirstSave()
    {
        var path = _dir + "/c.txt";
        var dialog = new FakeDialogService().EnqueueSaveFile(path);
        var cmd = NewSave(dialog, TextBufferBuilder.With("1"), new());
        cmd.Execute();
        cmd.Execute();

        Assert.Single(dialog.SaveFileCalls);
    }

    [Fact]
    public void Save_WriteFailure_IsSwallowedWithoutCallback()
    {
        var bad = _dir + "/nao-existe/x.txt";
        var dialog = new FakeDialogService().EnqueueSaveFile(bad);
        var saved = new List<string>();
        var ex = Record.Exception(() => NewSave(dialog, TextBufferBuilder.With("x"), saved).Execute());

        Assert.Null(ex);
        Assert.Empty(saved);
    }

    [Fact]
    public void Save_WriteFailure_KeepsPathUnsetSoNextSaveAsksDialogAgain()
    {
        var path = _dir + "/f.txt";
        var dialog = new FakeDialogService().EnqueueSaveFile(path).EnqueueSaveFile(path);
        var saved = new List<string>();
        var cmd = NewSave(dialog, TextBufferBuilder.With("x"), saved);

        _fs.WriteFailure = new IOException("disco cheio");
        cmd.Execute();
        Assert.Empty(saved);
        Assert.Empty(_fs.Files);

        _fs.WriteFailure = null;
        cmd.Execute();
        Assert.Equal(2, dialog.SaveFileCalls.Count);
        Assert.Equal(new[] { path }, saved);
        Assert.Equal("x", _fs.ReadAllText(path));
    }

    [Fact]
    public void Save_Undo_IsNoOp()
    {
        var path = _dir + "/d.txt";
        var cmd = NewSave(new FakeDialogService(), TextBufferBuilder.With("z"), new());
        cmd.SetPath(path);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("z", _fs.ReadAllText(path));
    }

    private OpenFileCommand NewOpen(FakeDialogService dialog, List<(string?, bool)> calls)
    {
        return new OpenFileCommand(dialog, (p, o) => calls.Add((p, o)), () => "/last");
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
        // Achado: o fluxo "sujo -> perguntar" NAO esta no comando (R2 removeu os parametros mortos).
        var dialog = new FakeDialogService().EnqueueOpenFile("/tmp/y.txt");
        var calls = new List<(string?, bool)>();
        NewOpen(dialog, calls).Execute();

        Assert.Empty(dialog.AskToSaveCalls);
        Assert.Single(calls);
    }

    [Fact]
    public void New_InvokesCallbackWithNullPathAndTrue_AndNeverAsksDialog()
    {
        var dialog = new FakeDialogService();
        var calls = new List<(string?, bool)>();
        var buffer = TextBufferBuilder.With("sujo");
        var cmd = new NewFileCommand((p, o) => calls.Add((p, o)));
        cmd.Execute();
        cmd.Undo();

        Assert.Equal(new[] { ((string?)null, true) }, calls);
        Assert.Empty(dialog.AskToSaveCalls);
        Assert.Equal("sujo", buffer.GetAllText());
    }
}
