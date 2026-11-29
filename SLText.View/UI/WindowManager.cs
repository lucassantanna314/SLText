using Silk.NET.Input;
using Silk.NET.Windowing;
using SLText.View.Hosting;
using SLText.View.Layout;
using SkiaSharp;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Input;
using SLText.View.Components;
using SLText.View.Controllers;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Silk.NET.Core;
using SLText.Core.Engine.Model;
using SLText.View.Services;
using SLText.View.Styles;
using SLText.View.Input;
using SLText.View.Input.Targets;
using SLText.View.UI.Input;
using TextCopy;

namespace SLText.View.UI;

public class WindowManager : IDisposable
{
    private readonly WindowHost _host;
    private IWindow _window => _host.Window;

    private EditorComponent _editor;
    private StatusBarComponent _statusBar;

    private InputHandler _inputHandler;

    private readonly DocumentManager _documents;
    private readonly DocumentFactory _documentFactory;
    private TextBuffer _buffer => _documents.Active.Buffer;
    private CursorManager _cursor => _documents.Active.Cursor;
    private string? _currentFilePath;
    public bool IsDirty => _documents.ActiveOrNull?.IsDirty ?? false;
    private bool _isMouseDown;
    private Action? _pendingAction;

    private readonly KeyRepeatController _repeat = new();
    private readonly FocusManager _focus = new();
    private readonly ExplorerInputTarget _explorerInput;
    private InputRouter? _router;
    private IKeyboard? _activeKeyboard;


    private readonly ThemeController _themes = new();
    private EditorTheme _currentTheme => _themes.Current;

    private MouseHandler _mouseHandler;
    private ModalComponent _modal = new();
    private SearchComponent _search = new();

    private TabComponent _tabComponent;
    private FileExplorerComponent _explorer = new();
    private CommandPaletteComponent _commandPalette = new();
    private TerminalComponent _terminal;
    private IMouse? _primaryMouse;

    private RunService _runService = new();
    private RunConfiguration? _activeConfiguration;
    private string _lastDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private void ApplyTheme(EditorTheme theme) => _themes.Apply(theme);

    public WindowManager(DocumentManager documents, DocumentFactory documentFactory, InputHandler input)
    {
        _host = new WindowHost("SLText", 800, 600);
        _host.Closing += OnWindowClosing;


        _documents = documents;
        _documentFactory = documentFactory;
        _inputHandler = input;

        // 2. componentes visuais
        var initial = _documents.Active;
        _editor = new EditorComponent(initial.Buffer, initial.Cursor);
        _inputHandler.AddEditorShortcuts(_editor);

        _statusBar = new StatusBarComponent(initial.Cursor, initial.Buffer, _editor);

        _tabComponent = new TabComponent(_documents);
        _terminal = new TerminalComponent();
        _themes.Register(_editor, _statusBar, _explorer, _commandPalette, _tabComponent, _search, _terminal, _modal);

        _focus.RegisterOverlay(FocusTarget.Modal, () => _modal.IsVisible);
        _focus.RegisterOverlay(FocusTarget.Palette, () => _commandPalette.IsVisible);
        _focus.RegisterOverlay(FocusTarget.Search, () => _search.IsVisible);
        _focus.PaneChanged += pane => _explorer.IsFocused = pane == FocusTarget.Explorer;
        _explorerInput = new ExplorerInputTarget(_explorer, _focus);

        _currentFilePath = initial.FilePath;
        _documents.DocumentDirtyChanged += _ => UpdateTitle();

        _host.Loaded += OnLoad;
        _host.FrameRendered += OnRender;
        _host.Updated += OnUpdate;

        if (input.GetDialogService() is NativeDialogService nativeDialog)
        {
            nativeDialog.Modal = _modal;
        }

        RegisterViewCommands();

        _editor.OnRunTestRequested += (line) =>
        {
            HandleRunTest(line);
        };
    }

    private void OnWindowClosing()
    {
        _terminal.ShutdownAllTerminals();
        Console.WriteLine("Aplicação e sub-processos encerrados com sucesso.");
    }

    private void HandleRunTest(int lineNumber)
    {
        string codeLine = _buffer.GetLine(lineNumber + 1);

        var match = Regex.Match(codeLine, @"(class|void|Task)\s+([\w\d_]+)");
        if (!match.Success) return;

        string identifier = match.Groups[2].Value;

        var testConfig = new RunConfiguration
        {
            Name = $"Test: {identifier}",
            Command = $"dotnet test --filter FullyQualifiedName~{identifier}",
            WorkingDirectory = _lastDirectory
        };

        RunSingleConfig(testConfig);
    }

    public void OpenSearch()
    {
        _search.IsVisible = true;
        _search.Clear();
    }

    private void OnLoad()
    {
        // Configura Input da Silk.NET
        var input = _window.CreateInput();
        _primaryMouse = input.Mice[0];

        foreach (var keyboard in input.Keyboards)
        {
            _activeKeyboard = keyboard;
            keyboard.KeyDown += OnKeyDown;
            
            keyboard.KeyUp += (k, key, scancode) => _repeat.KeyUp(key);

            keyboard.KeyChar += (k, c) =>
            {
                bool ctrl = k.IsKeyPressed(Key.ControlLeft) || k.IsKeyPressed(Key.ControlRight);
                _router?.RouteChar(c, ctrl);
            };
        }

        _mouseHandler = new MouseHandler(_editor, _cursor, _inputHandler, input, _modal);
        _router = BuildRouter();

        foreach (var mouse in input.Mice)
        {
            mouse.MouseDown += (m, button) => _router!.RouteMouseDown(m.Position.X, m.Position.Y, button);

            mouse.MouseMove += (m, pos) =>
            {

                if (_explorerInput.IsResizing)
                {
                    _explorer.Width = Math.Clamp(pos.X, 100, 500);
                    return;
                }

                if (_terminal.IsResizing)
                {
                    _terminal.OnMouseMove(pos.X, pos.Y, _window.Size.Y);
                    foreach (var mouse in input.Mice)
                    {
                        mouse.Cursor.StandardCursor = StandardCursor.VResize;
                    }
                    return;
                }
                else
                {
                    foreach (var mouse in input.Mice)
                    {
                        mouse.Cursor.StandardCursor = StandardCursor.Default;
                    }
                }

                if (_terminal.IsVisible)
                {
                    _terminal.OnMouseMove(pos.X, pos.Y, _window.Size.Y);
                }

                _editor.OnMouseMove(pos.X, pos.Y);

                if (_explorer.IsVisible)
                {
                    _explorer.OnMouseMove(pos.X, pos.Y);
                }
                _mouseHandler.OnMouseMove(m, pos);
            };

            mouse.MouseUp += (m, button) =>
            {
                var pos = m.Position;

                _explorerInput.IsResizing = false;

                if (_explorer.IsVisible && _explorer.Bounds.Contains(pos.X, pos.Y))
                {
                    if (!_explorer.WasDragging)
                    {
                        var node = _explorer.GetNodeAt(pos.X, pos.Y);
                        if (node != null)
                        {
                            if (node.IsDirectory)
                            {
                                node.IsExpanded = !node.IsExpanded;
                                if (!node.IsExpanded) _explorer.OnFolderCollapsed();
                                if (node.IsExpanded && node.Children.Count == 0) _explorer.LoadSubNodes(node);
                            }
                            else
                            {
                                SetCurrentFile(node.FullPath);
                            }
                        }
                    }
                    _explorer.OnMouseUp();
                    return;
                }

                _editor.OnMouseUp();
                _terminal.OnMouseUp();
                _explorer.OnMouseUp();
                _mouseHandler.OnMouseUp(m, button);
            };

            mouse.Scroll += (m, scroll) =>
            {
                var pos = m.Position;

                bool isShiftPressed = false;
                foreach (var kbd in input.Keyboards)
                {
                    if (kbd.IsKeyPressed(Key.ShiftLeft) || kbd.IsKeyPressed(Key.ShiftRight))
                    {
                        isShiftPressed = true;
                        break;
                    }
                }

                if (_terminal.IsVisible && _terminal.Bounds.Contains(pos.X, pos.Y))
                {
                    _terminal.ApplyScroll(-scroll.Y * 25f);
                    return;
                }

                if (_explorer.IsVisible && _explorer.Bounds.Contains(pos.X, pos.Y))
                {
                    float scrollSpeed = 25f;

                    if (isShiftPressed)
                    {
                        _explorer.ApplyScroll(-scroll.Y * scrollSpeed, 0);
                    }
                    else
                    {
                        _explorer.ApplyScroll(0, -scroll.Y * scrollSpeed);
                    }
                }

                else if (_tabComponent.Bounds.Contains(pos.X, pos.Y))
                {
                    _tabComponent.ApplyScroll(-scroll.Y * 25);
                }
                else
                {
                    _mouseHandler.OnMouseScroll(m, scroll);
                }
            };
        }

        _window.FocusChanged += (isFocused) =>
        {
            if (isFocused)
            {
                _inputHandler.ResetTypingState();
            }
        };

        _inputHandler.Zoom.ScrollRequested += (deltaX, deltaY) =>
        {
            _editor.ApplyScroll(deltaX, deltaY);
        };

        _inputHandler.Zoom.ZoomRequested += (delta) =>
        {
            _editor.FontSize += delta;
            _editor.RequestScrollToCursor();
        };

        // O conteúdo inicial já foi carregado pelo DocumentFactory.
        _cursor.SetPosition(0, 0);
        _inputHandler.ResetTypingState();
        _statusBar.LanguageName = _editor.UpdateSyntax(_currentFilePath);
        UpdateTitle();

        ApplyTheme(EditorTheme.Dark);
    }

    /// <summary>Monta os alvos de input; a prioridade em si é declarada em <see cref="InputRouter.Standard"/>.</summary>
    private InputRouter BuildRouter()
    {
        float ExplorerWidth() => _explorer.IsVisible ? _explorer.Width : 0;

        return InputRouter.Standard(new InputTargetSet
        {
            Modal = new ModalInputTarget(_modal),
            Palette = new PaletteInputTarget(_commandPalette, () =>
            {
                _commandPalette.IsVisible = true;
                _commandPalette.LoadCommands(_inputHandler.Commands.PaletteCommands.ToList());
            }),
            Terminal = new TerminalInputTarget(_terminal, _focus, ExplorerWidth),
            Explorer = _explorerInput,
            Search = new SearchInputTarget(_search, _editor, _documents),
            Editor = new EditorInputTarget(_editor, _inputHandler, _documents, _mouseHandler, UpdateTitle),
            StatusBar = new StatusBarInputTarget(_statusBar, OpenRunConfigurationSelector, ExecuteActiveConfiguration),
            Tabs = new TabsInputTarget(_tabComponent, _documents, _editor, CloseActiveTab, () => SyncActiveTab(false)),
            PaneClickFocus = new DelegateInputTarget(mouse: (x, y, _) =>
            {
                if (_editor.Bounds.Contains(x, y) || _explorer.Bounds.Contains(x, y))
                    _focus.Release(FocusTarget.Terminal);
                return false;
            }),
            NoDocumentGuard = new DelegateInputTarget(ch: (_, _) => _documents.ActiveOrNull == null),
            CtrlCharGuard = new DelegateInputTarget(ch: (_, ctrl) => ctrl),
        });
    }

    /// <summary>Comandos de UI (explorer, terminal, tema, run, abas) registrados no mesmo registro usado por atalhos e paleta.</summary>
    private void RegisterViewCommands()
    {
        var reg = _inputHandler.Commands;
        KeyChord K(string text) => KeyChord.Parse(text);

        reg.Register(new EditorCommand("File", "Open Folder", () =>
        {
            if (_inputHandler.GetDialogService() is NativeDialogService dialogs)
            {
                string? folder = dialogs.OpenFolder(_inputHandler.GetLastDirectory());

                if (!string.IsNullOrEmpty(folder))
                {
                    _lastDirectory = folder;
                    _explorer.SetRootDirectory(folder);
                    _explorer.IsVisible = true;
                    _terminal.SetWorkingDirectory(folder);
                    _runService.ScanProject(folder);
                }
            }
        }, K("Ctrl+Shift+O")));

        reg.Register(new EditorCommand("View", "Toggle Explorer", () => _explorer.IsVisible = !_explorer.IsVisible, K("Ctrl+B")));

        reg.Register(new EditorCommand("View", "Toggle Terminal", () =>
        {
            if (!_terminal.IsVisible) _terminal.IsVisible = true;

            _focus.SetPane(FocusTarget.Terminal);
            _terminal.CreateNewTab("bash");
        }, K("Ctrl+Shift+T")));

        reg.Register(new EditorCommand("View", "Toggle Light/Dark Theme", () =>
        {
            if (_currentTheme.Background.Red < 128)
                ApplyTheme(EditorTheme.Light);
            else
                ApplyTheme(EditorTheme.Dark);
        }, K("Ctrl+T")));

        reg.Register(new EditorCommand("Search", "Focus Explorer Search", () =>
        {
            _explorer.IsVisible = true;
            _focus.SetPane(FocusTarget.Explorer);
        }, K("Ctrl+Shift+F")));

        reg.Register(new EditorCommand("Tabs", "Close Tab", () => CloseActiveTab(), K("Ctrl+W")));
        reg.Register(new EditorCommand("Tabs", "Next Tab", () => { _documents.Next(); SyncActiveTab(false); }, K("Ctrl+Tab")));
        reg.Register(new EditorCommand("Tabs", "Previous Tab", () => { _documents.Previous(); SyncActiveTab(false); }, K("Ctrl+Shift+Tab")));

        // Ctrl+Shift+C: interrompe o terminal focado ou, fora dele, copia (não aparece na paleta).
        reg.Register(new EditorCommand("Terminal", "Interrupt Terminal", () =>
        {
            if (_focus.IsPane(FocusTarget.Terminal) && _terminal.IsVisible)
                _terminal.InterruptActiveTerminal();
            else if (!_focus.IsPane(FocusTarget.Terminal))
                _inputHandler.HandleCopy();
        }, K("Ctrl+Shift+C"), inPalette: false));

        reg.Register(new EditorCommand("Run", "Run Configuration", () => ExecuteActiveConfiguration(), K("F5")));
        reg.Register(new EditorCommand("Run", "Select Run Template...", () => OpenRunConfigurationSelector(), K("Ctrl+F5")));
        reg.Register(new EditorCommand("Run", "Stop Execution", () => _terminal.ShutdownAllTerminals(), K("Ctrl+Shift+F5")));
    }

    private void OpenRunConfigurationSelector()
    {
        _commandPalette.IsVisible = true;

        var runCommands = _runService.Configurations.Select(config => new EditorCommand(
            config.Name,
            "Run Configuration",
            () =>
            {
                _activeConfiguration = config;
                _statusBar.SetActiveConfiguration(config);
                _commandPalette.IsVisible = false;
                ExecuteActiveConfiguration();
            }
        )).ToList();

        _commandPalette.LoadCommands(runCommands);
    }

    private void ExecuteActiveConfiguration()
    {
        var config = _activeConfiguration;
        if (config == null) return;

        if (config.Type == RunType.Compound)
        {
            foreach (var childId in config.ChildrenIds)
            {
                var child = _runService.Configurations.FirstOrDefault(c => c.Id == childId);
                if (child != null) RunSingleConfig(child);
            }
        }
        else
        {
            RunSingleConfig(config);
        }
    }

    private async void RunSingleConfig(RunConfiguration config)
    {
        _terminal.IsVisible = true;
        var tab = _terminal.CreateNewTab(config.Name, config.WorkingDirectory);
        await Task.Delay(600);
        tab.Service.SendCommand(config.Command + "\n");
    }

    private void UpdateTitle()
    {
        var active = _documents.ActiveOrNull;
        if (active == null) return;

        string fileName = string.IsNullOrEmpty(active.FilePath)
            ? "New File"
            : Path.GetFileName(active.FilePath);

        string dirtyFlag = active.IsDirty ? "*" : "";

        _host.Title = $"SLText - {fileName}{dirtyFlag}";
    }

    private void OnKeyDown(IKeyboard k, Key key, int arg3)
    {
        _repeat.KeyDown(key);
        ProcessKeyPress(key);
    }

    private void ProcessKeyPress(Key key)
    {
        bool ctrl = _activeKeyboard!.IsKeyPressed(Key.ControlLeft) || _activeKeyboard.IsKeyPressed(Key.ControlRight);
        bool shift = _activeKeyboard.IsKeyPressed(Key.ShiftLeft) || _activeKeyboard.IsKeyPressed(Key.ShiftRight);
        _router?.RouteKey(key, ctrl, shift);
    }

    private void OnRender(double dt, SKCanvas canvas)
    {
        canvas.Clear(_currentTheme.Background);

        var layout = LayoutManager.Compute(new LayoutInput(
            _host.Width, _host.Height,
            _explorer.IsVisible, _explorer.Width,
            _terminal.IsVisible, _terminal.Height,
            _tabComponent.GetRequiredHeight()));

        _explorer.Bounds = layout.Explorer;
        _explorer.Render(canvas);

        _tabComponent.Bounds = layout.Tabs;
        _tabComponent.Render(canvas);

        if (_documents.ActiveOrNull != null)
        {
            var active = _documents.Active;

            if (_currentFilePath != active.FilePath)
            {
                _currentFilePath = active.FilePath;
                _editor.UpdateSyntax(_currentFilePath);
                UpdateTitle();
            }

            if (_terminal.IsVisible)
            {
                _terminal.Bounds = layout.Terminal;
                _terminal.Render(canvas);
            }

            _editor.Bounds = layout.Editor;
            _editor.SetCurrentData(active.Buffer, active.Cursor);
            _editor.Render(canvas);
        }

        _statusBar.Bounds = layout.StatusBar;
        _statusBar.FileInfo = string.IsNullOrEmpty(_currentFilePath) ? "New File" : Path.GetFileName(_currentFilePath);
        _statusBar.Render(canvas);

        if (_modal.IsVisible)
        {
            _modal.Render(canvas, layout.Overlay, _currentTheme);
        }

        if (_search.IsVisible)
        {
            _search.Render(canvas, layout.Overlay, _currentTheme);
        }

        if (_commandPalette.IsVisible)
        {
            _commandPalette.Bounds = layout.Overlay;
            _commandPalette.Render(canvas);
        }
    }

    public void OnSaveSuccess(string? path)
    {
        var active = _documents.ActiveOrNull;
        if (active == null || path == null) return;

        active.FilePath = path;
        active.IsDirty = false;
        _currentFilePath = path;

        _statusBar.LanguageName = _editor.UpdateSyntax(path);
        UpdateTitle();
    }

    public void SetCurrentFile(string path, bool resetCursor = false)
    {
        if (string.IsNullOrEmpty(path))
        {
            _documents.Add(_documentFactory.Create());
        }
        else
        {
            var existing = _documents.FindByPath(path);
            if (existing != null)
            {
                _documents.Select(_documents.IndexOf(existing));
            }
            else
            {
                var doc = _documentFactory.Create(path);
                if (_documents.Documents.Count == 1 && string.IsNullOrEmpty(_documents.Documents[0].FilePath))
                    _documents.Replace(0, doc);
                else
                    _documents.Add(doc);
            }

            if (!_explorer.HasRoot)
            {
                string? dir = Path.GetDirectoryName(path);
                if (dir != null) _explorer.SetRootDirectory(dir);
            }

            _inputHandler.UpdateLastDirectory(path);
        }

        SyncActiveTab(resetCursor);
    }

    private void SyncActiveTab(bool resetCursor)
    {
        var active = _documents.Active;
        _inputHandler.FinalizeTypingState();
        _currentFilePath = active.FilePath;
        _explorer.SetSelectedFile(active.FilePath);

        _editor.SetCurrentData(active.Buffer, active.Cursor);
        _mouseHandler.UpdateActiveCursor(active.Cursor);
        _statusBar.UpdateActiveBuffer(active.Buffer, active.Cursor);

        _statusBar.LanguageName = _editor.UpdateSyntax(_currentFilePath);
        _statusBar.FileInfo = active.Title;

        if (resetCursor) active.Cursor.SetPosition(0, 0);

        _tabComponent.EnsureActiveTabVisible();

        UpdateTitle();
    }

    private StandardCursor _lastAppliedCursor = StandardCursor.Default;

    private void OnUpdate(double dt)
    {
        _editor.Update(dt);
        if (_terminal.IsVisible) _terminal.Update(dt);
        
        if (_activeKeyboard != null && _repeat.Update(dt) is { } repeatKey)
            ProcessKeyPress(repeatKey);

        if (_primaryMouse == null) return;
        var pos = _primaryMouse.Position;
        float mx = pos.X;
        float my = pos.Y;

        StandardCursor targetCursor = StandardCursor.Default;

        float explorerWidth = _explorer.IsVisible ? _explorer.Width : 0;

        bool isOverTerminalSplitter = _terminal.IsVisible &&
                                      Math.Abs(my - _terminal.Bounds.Top) < 15 &&
                                      mx > explorerWidth;

        bool isOverExplorerSplitter = _explorer.IsVisible &&
                                      _explorer.IsOnResizeBorder(mx) &&
                                      (!_terminal.IsVisible || my < _terminal.Bounds.Top);

        if (_terminal.IsResizing || isOverTerminalSplitter)
        {
            targetCursor = StandardCursor.VResize;
        }
        else if (_explorerInput.IsResizing || isOverExplorerSplitter)
        {
            targetCursor = StandardCursor.HResize;
        }

        else if (_explorer.IsVisible && _explorer.Bounds.Contains(mx, my))
        {
            targetCursor = StandardCursor.Default;
        }

        if (targetCursor != _lastAppliedCursor)
        {
            _primaryMouse.Cursor.StandardCursor = targetCursor;
            _lastAppliedCursor = targetCursor;
        }

        _primaryMouse.Cursor.StandardCursor = targetCursor;
        _lastAppliedCursor = targetCursor;

        if (_pendingAction != null)
        {
            var action = _pendingAction;
            _pendingAction = null;
            action();
        }
    }
    public void Dispose() => _host.Dispose();

    public void CloseActiveTab()
    {
        var active = _documents.ActiveOrNull;
        if (active == null) return;

        if (active.IsDirty)
        {
            _modal.Show(
                title: "Salvar alterações?",
                message: $"O arquivo '{active.Title}' possui alterações não salvas. Deseja salvar antes de fechar?",
                onYes: () =>
                {
                    _inputHandler.HandleShortcut(true, false, "S");
                    FinishClosingTab();
                },
                onNo: () =>
                {
                    FinishClosingTab();
                },
                onCancel: () =>
                {
                }
            );
        }
        else
        {
            FinishClosingTab();
        }
    }

    private void FinishClosingTab()
    {
        int index = _documents.ActiveIndex;
        if (index == -1) return;

        _documents.Close(index);

        if (_documents.Documents.Count == 0)
        {
            SetCurrentFile(null);
        }
        else
        {
            SyncActiveTab(false);
        }
    }

    public void Run() => _host.Run();
}