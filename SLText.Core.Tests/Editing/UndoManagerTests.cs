using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Tests.Editing;

public class UndoManagerTests
{
    private sealed class FakeCommand : ICommand
    {
        public int Executes, Undos;
        public List<string>? Log;
        public string Name = "";
        public void Execute() { Executes++; Log?.Add("E" + Name); }
        public void Undo() { Undos++; Log?.Add("U" + Name); }
    }

    [Fact]
    public void ExecuteCommand_ExecutesAndRecords()
    {
        var m = new UndoManager();
        var c = new FakeCommand();
        m.ExecuteCommand(c);
        Assert.Equal(1, c.Executes);
        Assert.Equal(1, m.HistoryCount);
        Assert.Equal(0, m.RedoCount);
    }

    [Fact]
    public void Undo_RevertsLastAndFeedsRedo()
    {
        var m = new UndoManager();
        var log = new List<string>();
        m.ExecuteCommand(new FakeCommand { Log = log, Name = "a" });
        m.ExecuteCommand(new FakeCommand { Log = log, Name = "b" });
        m.Undo();
        Assert.Equal(new[] { "Ea", "Eb", "Ub" }, log);
        Assert.Equal(1, m.HistoryCount);
        Assert.Equal(1, m.RedoCount);
    }

    [Fact]
    public void Redo_ReExecutesAndReturnsToHistory()
    {
        var m = new UndoManager();
        var c = new FakeCommand();
        m.ExecuteCommand(c);
        m.Undo();
        m.Redo();
        Assert.Equal(2, c.Executes);
        Assert.Equal(1, c.Undos);
        Assert.Equal(1, m.HistoryCount);
        Assert.Equal(0, m.RedoCount);
    }

    [Fact]
    public void UndoRedo_OnEmpty_AreNoOps()
    {
        var m = new UndoManager();
        m.Undo(); m.Redo();
        Assert.Equal(0, m.HistoryCount);
        Assert.Equal(0, m.RedoCount);
    }

    [Fact]
    public void Redo_IsLifo()
    {
        var m = new UndoManager();
        var log = new List<string>();
        m.ExecuteCommand(new FakeCommand { Log = log, Name = "a" });
        m.ExecuteCommand(new FakeCommand { Log = log, Name = "b" });
        m.Undo(); m.Undo();
        log.Clear();
        m.Redo(); m.Redo();
        Assert.Equal(new[] { "Ea", "Eb" }, log);
    }

    [Fact]
    public void ExecuteCommand_ClearsRedoStack()
    {
        var m = new UndoManager();
        m.ExecuteCommand(new FakeCommand());
        m.Undo();
        Assert.Equal(1, m.RedoCount);
        m.ExecuteCommand(new FakeCommand());
        Assert.Equal(0, m.RedoCount);
    }

    [Fact]
    public void AddExternalCommand_DoesNotExecute_ButRecordsAndClearsRedo()
    {
        var m = new UndoManager();
        m.ExecuteCommand(new FakeCommand());
        m.Undo();
        var ext = new FakeCommand();
        m.AddExternalCommand(ext);
        Assert.Equal(0, ext.Executes);
        Assert.Equal(1, m.HistoryCount);
        Assert.Equal(0, m.RedoCount);
        m.Undo();
        Assert.Equal(1, ext.Undos);
    }

    [Fact]
    public void History_IsLimitedTo200_DroppingOldest()
    {
        var m = new UndoManager();
        var first = new FakeCommand();
        m.ExecuteCommand(first);
        for (int i = 0; i < 205; i++) m.ExecuteCommand(new FakeCommand());
        Assert.Equal(200, m.HistoryCount);
        for (int i = 0; i < 300; i++) m.Undo();
        Assert.Equal(0, first.Undos);
        Assert.Equal(0, m.HistoryCount);
        Assert.Equal(200, m.RedoCount);
    }

    [Fact]
    public void AddExternalCommand_AlsoRespectsLimit()
    {
        var m = new UndoManager();
        for (int i = 0; i < 250; i++) m.AddExternalCommand(new FakeCommand());
        Assert.Equal(200, m.HistoryCount);
    }

    [Fact]
    public void Redo_AtLimit_KeepsHistoryAt200()
    {
        var m = new UndoManager();
        for (int i = 0; i < 200; i++) m.ExecuteCommand(new FakeCommand());
        m.Undo();
        m.Redo();
        Assert.Equal(200, m.HistoryCount);
    }

    [Fact]
    public void Clear_EmptiesBothStacks()
    {
        var m = new UndoManager();
        m.ExecuteCommand(new FakeCommand());
        m.ExecuteCommand(new FakeCommand());
        m.Undo();
        m.Clear();
        Assert.Equal(0, m.HistoryCount);
        Assert.Equal(0, m.RedoCount);
    }
}
