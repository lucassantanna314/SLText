using SLText.Core.Abstractions;
using SLText.Core.Commands;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Input;

/// <summary>Comandos de edição/arquivo que o Core conhece. Comandos de UI (terminal, explorer, tema...) são registrados pela View.</summary>
public static class CoreCommands
{
    public static void Register(
        CommandRegistry reg, IActiveDocumentProvider docs, IDialogService dialogs, IFileSystem fs,
        LastDirectory last, Action<string?, bool> onFileAction, Action onSearch,
        ClipboardOperations clipboard, ZoomController zoom, Action finishTyping)
    {
        var cursor = () => docs.Active.Cursor;
        var buffer = () => docs.Active.Buffer;
        KeyChord K(string text) => KeyChord.Parse(text);

        SaveFileCommand CreateSave(bool saveAs = false)
        {
            var doc = docs.Active;
            var save = new SaveFileCommand(dialogs, fs, doc.Buffer, path => onFileAction(path, false), () => last.Path, saveAs);
            if (doc.FilePath != null) save.SetPath(doc.FilePath);
            return save;
        }

        // arquivo
        reg.Register(new EditorCommand("File", "New File", () => new NewFileCommand(onFileAction).Execute(), K("Ctrl+N")));
        reg.Register(new EditorCommand("File", "Open File",
            () => new OpenFileCommand(dialogs, (p, opening) => onFileAction(p, opening), () => last.Path).Execute(), K("Ctrl+O")));
        reg.Register(new EditorCommand("File", "Save", () => CreateSave().Execute(), K("Ctrl+S")));
        reg.Register(new EditorCommand("File", "Save As", () => CreateSave(saveAs: true).Execute(), K("Ctrl+Shift+S")));

        // edição
        reg.Register(new EditorCommand("Edit", "Undo", () => { finishTyping(); docs.Active.Undo.Undo(); }, K("Ctrl+Z")));
        reg.Register(new EditorCommand("Edit", "Redo", () => { finishTyping(); docs.Active.Undo.Redo(); }, K("Ctrl+Y")));
        reg.Register(new EditorCommand("Edit", "Copy", clipboard.Copy, K("Ctrl+C")));
        reg.Register(new EditorCommand("Edit", "Cut", clipboard.Cut, K("Ctrl+X")));
        reg.Register(new EditorCommand("Edit", "Paste", clipboard.PasteFromClipboard, K("Ctrl+V")));
        reg.Register(EditorCommand.Undoable("Edit", "Duplicate Line", () => new DuplicateLineCommand(buffer(), cursor()), K("Ctrl+D")));
        reg.Register(EditorCommand.Undoable("Edit", "Delete Line", () => new DeleteLineCommand(buffer(), cursor()), K("Ctrl+Shift+K")));

        // visualização
        reg.Register(new EditorCommand("View", "Zoom In", () => zoom.RequestZoom(1f), "Ctrl++"));
        reg.Register(new EditorCommand("View", "Zoom Out", () => zoom.RequestZoom(-1f), "Ctrl+-"));
        reg.Register(new EditorCommand("View", "Reset Zoom", zoom.Reset, K("Ctrl+0")));

        // busca e seleção
        reg.Register(new EditorCommand("Search", "Find in File", () => new SearchTriggerCommand(onSearch).Execute(), K("Ctrl+F")));
        reg.Register(new EditorCommand("Selection", "Select All", () => cursor().SelectAll(), K("Ctrl+A")));
        reg.Register(new EditorCommand("Selection", "Select Line", () => new SelectLineCommand(cursor(), buffer()).Execute(), K("Ctrl+L")));

        // só atalho (fora da paleta)
        foreach (var (chord, dir) in new[] { ("Ctrl+RightArrow", 1), ("Ctrl+Shift+RightArrow", 1), ("Ctrl+LeftArrow", -1), ("Ctrl+Shift+LeftArrow", -1) })
            reg.Register(new EditorCommand("Navigation", dir > 0 ? "Word Right" : "Word Left",
                () => new MoveWordCommand(cursor(), buffer(), dir).Execute(), K(chord), inPalette: false));
        reg.Register(new EditorCommand("Navigation", "Four Lines Up", () => new MoveLinesCommand(cursor(), -4).Execute(), K("Ctrl+UpArrow"), false));
        reg.Register(new EditorCommand("Navigation", "Four Lines Down", () => new MoveLinesCommand(cursor(), 4).Execute(), K("Ctrl+DownArrow"), false));
        reg.Register(EditorCommand.Undoable("Edit", "Insert Tab", () => new InsertTabCommand(buffer(), cursor(), docs.Active.FilePath), K("Tab"), false));
        reg.Register(EditorCommand.Undoable("Edit", "New Line", () => new EnterCommand(buffer(), cursor(), docs.Active.FilePath), K("Enter"), false));
        reg.Register(EditorCommand.Undoable("Edit", "Backspace", () => new BackspaceCommand(buffer(), cursor()), K("Backspace"), false));
        reg.Register(EditorCommand.Undoable("Edit", "Delete", () => new DeleteCommand(buffer(), cursor()), K("Delete"), false));
        reg.Register(EditorCommand.Undoable("Edit", "Delete Word Left", () => new DeleteWordLeftCommand(cursor(), buffer()), K("Ctrl+Backspace"), false));
        reg.Register(EditorCommand.Undoable("Edit", "Move Line Up", () => new MoveLineCommand(buffer(), cursor(), -1), K("Ctrl+Shift+UpArrow"), false));
        reg.Register(EditorCommand.Undoable("Edit", "Move Line Down", () => new MoveLineCommand(buffer(), cursor(), 1), K("Ctrl+Shift+DownArrow"), false));
    }
}
