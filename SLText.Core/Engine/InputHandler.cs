using SLText.Core.Abstractions;
using SLText.Core.Commands;
using SLText.Core.Documents;
using SLText.Core.Interfaces;

namespace SLText.Core.Engine;

public class InputHandler
{
    private readonly IActiveDocumentProvider _documents;
    private TextBuffer _buffer => _documents.Active.Buffer;
    private CursorManager _cursor => _documents.Active.Cursor;
    private UndoManager _undoManager => _documents.Active.Undo;
    
    private readonly Dictionary<(bool ctrl, bool shift, string key), Func<ICommand>> _undoableShortcuts = new();
    private readonly Dictionary<(bool ctrl, bool shift, string key), Func<ICommand>> _immediateShortcuts = new();
    
    private string _lastDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private readonly IDialogService _dialogs;
    private TypingCommand? _currentTypingCommand;
    private EditorDocument? _typingDocument;
    private readonly IFileSystem _fileSystem;
    private readonly IClipboard _clipboard;
    private readonly Action<string?, bool> _onFileAction;

    public event Action<float, float>? OnScrollRequested;
    public event Action<float>? OnZoomRequested;
    
    public event Action? OnTabCloseRequested;
    public event Action? OnNextTabRequested;
    public event Action? OnPreviousTabRequested;
    public event Action? OnToggleExplorerRequested;
    public event Action? OnOpenFolderRequested;
    public event Action? OnFocusExplorerSearchRequested;
    public event Action? OnThemeToggleRequested;
    public event Action? OnNewTerminalTabRequested;
    public event Action? OnTerminalInterruptRequested;
    public event Action? OnRunConfigurationSelectorRequested;
    public event Action? OnRunRequested;
    public event Action? OnStopRequested;
    
    private readonly Dictionary<char, char> _pairs = new()
    {
        { '(', ')' }, { '[', ']' }, { '{', '}' }, { '"', '"' }, { '\'', '\'' }
    };
    
    public InputHandler(
        IActiveDocumentProvider documents,
        IDialogService dialogs, 
        IFileSystem fileSystem,
        IClipboard clipboard,
        Action<string?, bool> onFileAction,
        Action onSearchRequested)
    {
        _documents = documents;
        _dialogs = dialogs;
        _fileSystem = fileSystem;
        _clipboard = clipboard;
        _onFileAction = onFileAction;
        
        // --- COMANDOS IMEDIATOS ---
        _immediateShortcuts.Add((true, false, "RightArrow"), () => new MoveWordRightCommand(_cursor, _buffer));
        _immediateShortcuts.Add((true, false, "LeftArrow"), () => new MoveWordLeftCommand(_cursor, _buffer));
        _immediateShortcuts.Add((true, true, "RightArrow"), () => new MoveWordRightCommand(_cursor, _buffer));
        _immediateShortcuts.Add((true, true, "LeftArrow"), () => new MoveWordLeftCommand(_cursor, _buffer));
        _immediateShortcuts.Add((true, false, "UpArrow"), () => new MoveFourLinesUpCommand(_cursor));
        _immediateShortcuts.Add((true, false, "DownArrow"), () => new MoveFourLinesDownCommand(_cursor));
        _immediateShortcuts.Add((true, false, "L"), () => new SelectLineCommand(_cursor, _buffer));
        
        _immediateShortcuts.Add((true, false, "S"), CreateSaveCommand);
        
        _immediateShortcuts.Add((true, false, "O"), () => new OpenFileCommand(
            _dialogs, 
            (path, isOpening) => _onFileAction(path, isOpening), 
            () => _lastDirectory));
        
        _immediateShortcuts.Add((true, true, "O"), () => new AnonymousCommand(() => OnOpenFolderRequested?.Invoke()));
        
        _immediateShortcuts.Add((true, false, "N"), () => new NewFileCommand(_onFileAction));
        _immediateShortcuts.Add((true, false, "F"), () => new SearchTriggerCommand(onSearchRequested));
        
        _immediateShortcuts.Add((true, true, "F"), () => new AnonymousCommand(() => OnFocusExplorerSearchRequested?.Invoke()));
        
        // Tabs
        _immediateShortcuts.Add((true, false, "W"), () => new AnonymousCommand(() => OnTabCloseRequested?.Invoke()));
        
        _immediateShortcuts.Add((true, false, "Tab"), () => new AnonymousCommand(() => OnNextTabRequested?.Invoke()));
        
        _immediateShortcuts.Add((true, true, "Tab"), () => new AnonymousCommand(() => OnPreviousTabRequested?.Invoke()));
        
        _immediateShortcuts.Add((true, false, "B"), () => new AnonymousCommand(() => OnToggleExplorerRequested?.Invoke()));
        
        _immediateShortcuts.Add((true, false, "T"), () => new AnonymousCommand(() => OnThemeToggleRequested?.Invoke()));
        
        _immediateShortcuts.Add((true, true, "T"), () => new AnonymousCommand(() => {
            OnNewTerminalTabRequested?.Invoke();
        }));
        
        _immediateShortcuts.Add((true, true, "C"), () => new AnonymousCommand(() => {
            OnTerminalInterruptRequested?.Invoke();
        }));
        
        //roda a play build
        _immediateShortcuts.Add((false, false, "F5"), () => new AnonymousCommand(() => OnRunRequested?.Invoke()));
        //seletor templete
        _immediateShortcuts.Add((true, false, "F5"), () => new AnonymousCommand(() => OnRunConfigurationSelectorRequested?.Invoke()));
        // stop build
        _immediateShortcuts.Add((true, true, "F5"), () => new AnonymousCommand(() => OnStopRequested?.Invoke()));
        
        // --- COMANDOS COM HISTÓRICO ---
        _undoableShortcuts.Add((false, false, "Tab"), () => new InsertTabCommand(_buffer, _cursor));
        _undoableShortcuts.Add((false, false, "Enter"), () => new EnterCommand(_buffer, _cursor, _documents.Active.FilePath));        
        _undoableShortcuts.Add((false, false, "Backspace"), () => new BackspaceCommand(_buffer, _cursor));
        _undoableShortcuts.Add((false, false, "Delete"), () => new DeleteCommand(_buffer, _cursor));
        _undoableShortcuts.Add((true, false, "Backspace"), () => new DeleteWordLeftCommand(_cursor, _buffer));
        _undoableShortcuts.Add((true, true, "K"), () => new DeleteLineCommand(_buffer, _cursor));
        _undoableShortcuts.Add((true, true, "UpArrow"), () => new MoveLineCommand(_buffer, _cursor, -1));
        _undoableShortcuts.Add((true, true, "DownArrow"), () => new MoveLineCommand(_buffer, _cursor, 1));
        _undoableShortcuts.Add((true, false, "D"), () => new DuplicateLineCommand(_buffer, _cursor));
    }

    public List<EditorCommand> GetRegisteredCommands()
    {
        var commands = new List<EditorCommand>();

        // file
        commands.Add(new EditorCommand("File", "New File", () => _immediateShortcuts[(true, false, "N")]().Execute(),
            "Ctrl+N"));
        commands.Add(new EditorCommand("File", "Open File", () => _immediateShortcuts[(true, false, "O")]().Execute(),
            "Ctrl+O"));
        commands.Add(new EditorCommand("File", "Open Folder", () => OnOpenFolderRequested?.Invoke(), "Ctrl+Shift+O"));
        commands.Add(new EditorCommand("File", "Save", () => CreateSaveCommand().Execute(), "Ctrl+S"));

        // edit
        commands.Add(new EditorCommand("Edit", "Undo", () => _undoManager.Undo(), "Ctrl+Z"));
        commands.Add(new EditorCommand("Edit", "Redo", () => _undoManager.Redo(), "Ctrl+Y"));
        commands.Add(new EditorCommand("Edit", "Copy", () => HandleCopy(), "Ctrl+C"));
        commands.Add(new EditorCommand("Edit", "Cut", () => HandleCut(), "Ctrl+X"));
        commands.Add(new EditorCommand("Edit", "Paste", () =>
        {
            string? text = _clipboard.GetText();
            if (!string.IsNullOrEmpty(text)) HandlePaste(text);
        }, "Ctrl+V"));
        commands.Add(new EditorCommand("Edit", "Duplicate Line",
            () => _undoableShortcuts[(true, false, "D")]().Execute(), "Ctrl+D"));
        commands.Add(new EditorCommand("Edit", "Delete Line", () => _undoableShortcuts[(true, true, "K")]().Execute(),
            "Ctrl+Shift+K"));

        // visualizacao
        commands.Add(new EditorCommand("View", "Toggle Explorer", () => OnToggleExplorerRequested?.Invoke(), "Ctrl+B"));
        commands.Add(new EditorCommand("View", "Zoom In", () => OnZoomRequested?.Invoke(1f), "Ctrl++"));
        commands.Add(new EditorCommand("View", "Zoom Out", () => OnZoomRequested?.Invoke(-1f), "Ctrl+-"));
        commands.Add(new EditorCommand("View", "Reset Zoom", () => OnZoomRequested?.Invoke(0), "Ctrl+0"));
        
        commands.Add(new EditorCommand("View", "Toggle Terminal", () => OnNewTerminalTabRequested?.Invoke(), "Ctrl+Shift+T"));

        // busca
        commands.Add(new EditorCommand("Search", "Find in File",
            () => _immediateShortcuts[(true, false, "F")]().Execute(), "Ctrl+F"));
        commands.Add(new EditorCommand("Search", "Focus Explorer Search",
            () => OnFocusExplorerSearchRequested?.Invoke(), "Ctrl+Shift+F"));

        // abas
        commands.Add(new EditorCommand("Tabs", "Close Tab", () => OnTabCloseRequested?.Invoke(), "Ctrl+W"));
        commands.Add(new EditorCommand("Tabs", "Next Tab", () => OnNextTabRequested?.Invoke(), "Ctrl+Tab"));
        commands.Add(
            new EditorCommand("Tabs", "Previous Tab", () => OnPreviousTabRequested?.Invoke(), "Ctrl+Shift+Tab"));

        // selecao
        commands.Add(new EditorCommand("Selection", "Select All", () => _cursor.SelectAll(), "Ctrl+A"));
        commands.Add(new EditorCommand("Selection", "Select Line",
            () => _immediateShortcuts[(true, false, "L")]().Execute(), "Ctrl+L"));
        
        commands.Add(new EditorCommand("View", "Toggle Light/Dark Theme", () => OnThemeToggleRequested?.Invoke(), "Ctrl+T"));
        
        //run
        commands.Add(new EditorCommand("Run", "Run Configuration", () => OnRunRequested?.Invoke(), "F5"));
        commands.Add(new EditorCommand("Run", "Select Run Template...", () => OnRunConfigurationSelectorRequested?.Invoke(), "Ctrl+F5"));
        commands.Add(new EditorCommand("Run", "Stop Execution", () => OnStopRequested?.Invoke(), "Ctrl+Shift+F5"));
        
        return commands;
    }

    public void HandleTextInput(char c)
    {
        // Digitação em andamento pertence a outra aba: fecha antes de continuar nesta.
        if (_currentTypingCommand != null && _typingDocument != _documents.Active) FinalizeTypingState();
        if (_cursor.HasSelection) DeleteSelectedText();
    
        if (_currentTypingCommand == null)
        {
            _currentTypingCommand = new TypingCommand(_buffer, _cursor);
            _typingDocument = _documents.Active;
        }
    
        _cursor.Insert(c);

        if (_pairs.TryGetValue(c, out char closingChar))
        {
            _cursor.Insert(closingChar);
            _cursor.MoveLeft();
        }
    }

    public void HandleShortcut(bool ctrl, bool shift, string key)
    {
        var lookup = (ctrl, shift, key);
        bool isSpecialKey = IsDestructiveKey(key) || IsMovementKey(key) || 
                            _undoableShortcuts.ContainsKey(lookup) ||
                            _immediateShortcuts.ContainsKey(lookup); 
        
        if (!ctrl && !isSpecialKey && key.Length == 1) return;

        FinalizeTypingState();

        if (IsMovementKey(key))
        {
            if (shift) _cursor.StartSelection();
            else if (!ctrl) _cursor.ClearSelection();
        }

        if (ctrl && !shift && key == "A") { _cursor.SelectAll(); return; }
        if (ctrl && !shift && key == "X") { HandleCut(); return; }
        if (ctrl && !shift && key == "Z") { _undoManager.Undo(); return; }
        if (ctrl && !shift && key == "Y") { _undoManager.Redo(); return; }
        
        if (_cursor.HasSelection && IsDestructiveKey(key))
        {
            DeleteSelectedText();
            if (key == "Backspace" || key == "Delete") return; 
        }

        if (_immediateShortcuts.TryGetValue(lookup, out var immediateFactory))
        {
            immediateFactory().Execute(); 
            return; 
        }

        if (_undoableShortcuts.TryGetValue(lookup, out var commandFactory))
        {
            _undoManager.ExecuteCommand(commandFactory());
            return; 
        }

        if (!ctrl) 
        {
            switch (key)
            {
                case "UpArrow":    _cursor.MoveUp(); break;
                case "DownArrow":  _cursor.MoveDown(); break;
                case "LeftArrow":  _cursor.MoveLeft(); break;
                case "RightArrow": _cursor.MoveRight(); break;
            }
        }
    }
    
    public void HandlePaste(string text)
    {
        FinalizeTypingState();
        if (_cursor.HasSelection) DeleteSelectedText(); 
        _undoManager.ExecuteCommand(new PasteCommand(_buffer, _cursor, text));
    }
    
    public void HandleCut()
    {
        if (!_cursor.HasSelection) 
        {
            _undoManager.ExecuteCommand(new DeleteLineCommand(_buffer, _cursor));
            return;
        }
        HandleCopy();
        DeleteSelectedText();
    }
    
    public void ResetTypingState() => FinalizeTypingState();
    
    private bool IsMovementKey(string key) => 
        key.Contains("Arrow") || key == "Up" || key == "Down" || key == "Left" || key == "Right" ||
        key == "Home" || key == "End" || key == "PageUp" || key == "PageDown";

    private bool IsDestructiveKey(string key) => 
        key == "Backspace" || key == "Delete" || key == "Enter" || key == "Tab";
    
    private void DeleteSelectedText()
    {
        _undoManager.ExecuteCommand(new DeleteSelectionCommand(_buffer, _cursor));
        _cursor.ClearSelection();
    }
    
    public void HandleCopy()
    {
        var range = _cursor.GetSelectionRange();
        if (range == null) return;
        var (sLine, sCol, eLine, eCol) = range.Value;
        var lines = _buffer.GetLines().ToList();

        string fullText;
        if (sLine == eLine) fullText = lines[sLine].Substring(sCol, eCol - sCol);
        else 
        {
            var selectedLines = new List<string> { lines[sLine].Substring(sCol) };
            for (int i = sLine + 1; i < eLine; i++) selectedLines.Add(lines[i]);
            selectedLines.Add(lines[eLine].Substring(0, eCol));
            fullText = string.Join(Environment.NewLine, selectedLines);
        }

        try { _clipboard.SetText(fullText); } catch { }
    }
    
    /// <summary>Salvar sempre age sobre o documento ativo (e seu caminho atual).</summary>
    private SaveFileCommand CreateSaveCommand()
    {
        var doc = _documents.Active;
        var save = new SaveFileCommand(_dialogs, _fileSystem, doc.Buffer, path => _onFileAction(path, false), () => _lastDirectory);
        if (doc.FilePath != null) save.SetPath(doc.FilePath);
        return save;
    }
    
    public string GetLastDirectory()
    {
        return _lastDirectory;
    }
    
    public void HandleMouseScroll(float deltaY, bool ctrl, bool shift)
    {
        if (ctrl) OnZoomRequested?.Invoke(deltaY > 0 ? 1f : -1f);
        else 
        {
            float speed = 60f;
            if (shift) OnScrollRequested?.Invoke(deltaY * speed, 0);
            else OnScrollRequested?.Invoke(0, deltaY * speed);
        }
    }
    
    public void UpdateLastDirectory(string path)
    {
        if (!string.IsNullOrEmpty(path))
        {
            try 
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    _lastDirectory = directory;
                }
            }
            catch { }
        }
    }
    
    public void AddEditorShortcuts(IZoomable zoomable)
    {
        _immediateShortcuts[(true, false, "0")] = () => new ResetZoomCommand(zoomable);
    }
    
    public void FinalizeTypingState()
    {
        if (_currentTypingCommand != null)
        {
            _currentTypingCommand.FinalizeCommand();
            _typingDocument!.Undo.AddExternalCommand(_currentTypingCommand); 
            _currentTypingCommand = null;
            _typingDocument = null;
        }
    }
    
    public IDialogService GetDialogService() => _dialogs;
}