using SLText.Core.Interfaces;

namespace SLText.Testing.Fakes;

/// <summary>Fake de IDialogService: respostas enfileiradas e registro de chamadas.</summary>
public class FakeDialogService : IDialogService
{
    private readonly Queue<string?> _openFile = new();
    private readonly Queue<string?> _saveFile = new();
    private readonly Queue<string?> _openFolder = new();
    private readonly Queue<bool?> _askToSave = new();

    public List<(string Filter, string DefaultDirectory)> OpenFileCalls { get; } = new();
    public List<(string Filter, string DefaultDirectory)> SaveFileCalls { get; } = new();
    public List<string> OpenFolderCalls { get; } = new();
    public List<string> AskToSaveCalls { get; } = new();
    public Action? OnYes { get; private set; }
    public Action? OnNo { get; private set; }
    public Action? OnCancel { get; private set; }
    public int SetModalCallbacksCalls { get; private set; }

    public FakeDialogService EnqueueOpenFile(string? path) { _openFile.Enqueue(path); return this; }
    public FakeDialogService EnqueueSaveFile(string? path) { _saveFile.Enqueue(path); return this; }
    public FakeDialogService EnqueueOpenFolder(string? path) { _openFolder.Enqueue(path); return this; }
    public FakeDialogService EnqueueAskToSave(bool? answer) { _askToSave.Enqueue(answer); return this; }

    // Fila vazia => null (usuario cancelou).
    public string? OpenFile(string filter, string defaultDirectory)
    {
        OpenFileCalls.Add((filter, defaultDirectory));
        return _openFile.Count > 0 ? _openFile.Dequeue() : null;
    }

    public string? SaveFile(string filter, string defaultDirectory)
    {
        SaveFileCalls.Add((filter, defaultDirectory));
        return _saveFile.Count > 0 ? _saveFile.Dequeue() : null;
    }

    public string? OpenFolder(string defaultDirectory)
    {
        OpenFolderCalls.Add(defaultDirectory);
        return _openFolder.Count > 0 ? _openFolder.Dequeue() : null;
    }

    public bool? AskToSave(string fileName)
    {
        AskToSaveCalls.Add(fileName);
        return _askToSave.Count > 0 ? _askToSave.Dequeue() : null;
    }

    public void SetModalCallbacks(Action? onYes, Action? onNo, Action? onCancel)
    {
        SetModalCallbacksCalls++;
        OnYes = onYes;
        OnNo = onNo;
        OnCancel = onCancel;
    }
}
