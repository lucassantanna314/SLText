using SLText.Core.Abstractions;
using SLText.Core.Documents;
using SLText.Core.Input;
using SLText.Core.Interfaces;

namespace SLText.Core.Engine;

/// <summary>Fachada de entrada: orquestra atalhos, digitação, clipboard e zoom sobre o documento ativo.</summary>
public class InputHandler
{
    private readonly IActiveDocumentProvider _documents;
    private readonly IDialogService _dialogs;
    private readonly ShortcutMap _shortcuts;
    private readonly TypingSession _typing;
    private readonly ClipboardOperations _clipboard;

    public CommandRegistry Commands { get; }
    public ZoomController Zoom { get; } = new();
    public LastDirectory LastDirectory { get; } = new();

    public InputHandler(IActiveDocumentProvider documents, IDialogService dialogs, IFileSystem fileSystem,
        IClipboard clipboard, Action<string?, bool> onFileAction, Action onSearchRequested)
    {
        _documents = documents;
        _dialogs = dialogs;
        _typing = new TypingSession(documents);
        _clipboard = new ClipboardOperations(documents, clipboard, _typing);
        Commands = new CommandRegistry(cmd => { _typing.Finish(); documents.Active.Undo.ExecuteCommand(cmd); });
        _shortcuts = new ShortcutMap(Commands);
        CoreCommands.Register(Commands, documents, dialogs, fileSystem, LastDirectory, onFileAction,
            onSearchRequested, _clipboard, Zoom);
    }

    public void HandleTextInput(char c) => _typing.Type(c);

    public void HandleShortcut(bool ctrl, bool shift, string key, bool alt = false)
    {
        var command = _shortcuts.Resolve(new KeyChord(ctrl, shift, alt, key));
        bool isSpecialKey = command != null || ShortcutMap.IsDestructiveKey(key) || ShortcutMap.IsMovementKey(key);
        if (!ctrl && !isSpecialKey && key.Length == 1) return;

        _typing.Finish();
        var doc = _documents.Active;

        if (ShortcutMap.IsMovementKey(key))
        {
            if (shift) doc.Cursor.StartSelection();
            else if (!ctrl) doc.Cursor.ClearSelection();
        }

        if (doc.Cursor.HasSelection && ShortcutMap.IsDestructiveKey(key))
        {
            SelectionEditor.DeleteSelected(doc);
            if (key == "Backspace" || key == "Delete") return;
        }

        if (command != null) { command.Action(); return; }

        if (ctrl) return;
        switch (key)
        {
            case "UpArrow": doc.Cursor.MoveUp(); break;
            case "DownArrow": doc.Cursor.MoveDown(); break;
            case "LeftArrow": doc.Cursor.MoveLeft(); break;
            case "RightArrow": doc.Cursor.MoveRight(); break;
        }
    }

    public void HandlePaste(string text) => _clipboard.Paste(text);
    public void HandleCut() => _clipboard.Cut();
    public void HandleCopy() => _clipboard.Copy();
    public void HandleMouseScroll(float deltaY, bool ctrl, bool shift) => Zoom.HandleScroll(deltaY, ctrl, shift);
    public void AddEditorShortcuts(IZoomable zoomable) => Zoom.Zoomable = zoomable;
    public void ResetTypingState() => _typing.Finish();
    public void FinalizeTypingState() => _typing.Finish();
    public string GetLastDirectory() => LastDirectory.Path;
    public void UpdateLastDirectory(string path) => LastDirectory.Update(path);
    public IDialogService GetDialogService() => _dialogs;
}
