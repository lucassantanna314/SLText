using SLText.Core.Abstractions;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Interfaces;
using SLText.Core.Workspace;
using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.Hosting;
using SLText.View.Input;
using SLText.View.Input.Targets;
using SLText.View.Services;
using SLText.View.Styles;
using SLText.View.UI;
using SLText.View.UI.Input;

namespace SLText.View.Composition;

/// <summary>Serviços de plataforma injetados no grafo (os testes trocam por fakes).</summary>
public sealed record PlatformServices(
    IFileSystem FileSystem,
    IDialogService Dialogs,
    IClipboard Clipboard,
    IProcessRunner Processes,
    Func<WindowHost>? HostFactory = null,
    string? ConfigDirectory = null)
{
    public static PlatformServices Default() => new(
        new SystemFileSystem(), new NativeDialogService(), new SystemClipboard(), new SystemProcessRunner());
}

/// <summary>O grafo montado: nenhum membro é nulo depois de <see cref="CompositionRoot.Create"/>.</summary>
public sealed class EditorApp : IDisposable
{
    public required WindowManager Window { get; init; }
    public required DocumentManager Documents { get; init; }
    public required InputHandler Input { get; init; }
    public required InputRouter Router { get; init; }
    public required FocusManager Focus { get; init; }
    public required ThemeController Themes { get; init; }
    public required DocumentController DocumentController { get; init; }
    public required WorkspaceController Workspace { get; init; }
    public required RunController Runner { get; init; }
    public required SearchController Search { get; init; }
    public required EditorComponent Editor { get; init; }
    public required ModalComponent Modal { get; init; }
    public required FileExplorerComponent Explorer { get; init; }
    public required TerminalComponent Terminal { get; init; }
    public required CommandPaletteComponent Palette { get; init; }
    public required StatusBarComponent StatusBar { get; init; }
    public required TabComponent Tabs { get; init; }

    public void Start() => Window.Run();
    public void Dispose() => Window.Dispose();
}

/// <summary>Único lugar que conhece todas as classes concretas e as liga (DI manual, sem ciclos).</summary>
public static class CompositionRoot
{
    public static EditorApp Create(string? fileToOpen, PlatformServices? platform = null)
    {
        var services = platform ?? PlatformServices.Default();

        // --- Core ---
        var documentFactory = new DocumentFactory(services.FileSystem);
        var documents = new DocumentManager();
        // Configurações/sessão são lidas cedo para restaurar as abas quando nenhum arquivo foi pedido.
        var settingsService = new SettingsService(services.FileSystem, services.ConfigDirectory);
        settingsService.Load();
        var settings = settingsService.Settings;
        var session = settingsService.Session;
        if (fileToOpen == null) RestoreTabs(documents, documentFactory, services.FileSystem, session);
        if (documents.Documents.Count == 0)
            documents.Add(CreateInitialDocument(documentFactory, fileToOpen));

        var requests = new EditorRequests();
        var modal = new ModalComponent();
        var reportingFs = new ReportingFileSystem(services.FileSystem, (path, ex) =>
            modal.ShowMessage("Erro ao salvar", $"Não foi possível salvar '{path}': {ex.Message}"));
        var input = new InputHandler(documents, services.Dialogs, reportingFs, services.Clipboard,
            requests.RaiseFileAction, requests.RaiseSearchRequested);

        // --- Componentes ---
        var editor = new EditorComponent(documents);
        input.AddEditorShortcuts(editor);
        var statusBar = new StatusBarComponent(documents, editor);
        var tabs = new TabComponent(documents);
        var terminal = new TerminalComponent(services.Processes, services.FileSystem);
        var explorer = new FileExplorerComponent(services.FileSystem);
        var palette = new CommandPaletteComponent();
        var search = new SearchComponent();

        if (services.Dialogs is NativeDialogService native) native.Modal = modal;

        // Configurações: defaults embutidos + settings.json do usuário; temas embutidos + ~/.config/SLText/themes.
        var themeDir = services.ConfigDirectory != null ? Path.Combine(services.ConfigDirectory, "themes") : null;
        var themeResult = new ThemeLoader(themeDir).Load();
        foreach (var warning in themeResult.Warnings) Console.Error.WriteLine($"[tema] {warning}");
        var initialTheme = themeResult.Find(settings.Theme) ?? themeResult.Find("Dark") ?? EditorTheme.Dark;
        var themes = new ThemeController(initialTheme, themeResult.Themes);
        themes.Register(editor, statusBar, explorer, palette, tabs, search, terminal, modal);

        var focus = new FocusManager();
        focus.RegisterOverlay(FocusTarget.Modal, () => modal.IsVisible);
        focus.RegisterOverlay(FocusTarget.Palette, () => palette.IsVisible);
        focus.RegisterOverlay(FocusTarget.Search, () => search.IsVisible);
        focus.PaneChanged += pane => explorer.IsFocused = pane == FocusTarget.Explorer;

        editor.FontSize = settings.FontSize;
        input.Zoom.DefaultFontSize = settings.FontSize;
        input.Zoom.ScrollRequested += editor.ApplyScroll;
        input.Zoom.ZoomRequested += delta =>
        {
            editor.FontSize += delta;
            editor.RequestScrollToCursor();
        };

        // --- Controllers (cada um registra seus comandos) ---
        var documentController = new DocumentController(documents, documentFactory, input, modal, requests);
        var searchController = new SearchController(documents, search, editor, requests);
        var runController = new RunController(new RunConfigurationScanner(services.FileSystem), terminal, statusBar,
            palette, documents, editor, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        var workspace = new WorkspaceController(explorer, terminal, focus, services.Dialogs, input, runController,
            documentController);

        foreach (var provider in new ICommandProvider[] { workspace, themes, documentController, runController })
            provider.RegisterCommands(input.Commands);

        // --- Persistência automática (tema, fonte, pasta atual e abas) ---
        if (fileToOpen == null && session.LastRootDirectory is { } lastRoot && services.FileSystem.DirectoryExists(lastRoot))
            workspace.RestoreRoot(lastRoot);

        void SaveSession() => settingsService.SaveSessionDebounced(new SessionState
        {
            LastRootDirectory = explorer.RootDirectory,
            OpenTabs = documents.Documents.Where(d => d.FilePath != null).Select(d => d.FilePath!).ToList(),
            ActiveTab = documents.ActiveOrNull?.FilePath,
        });
        void SaveSettings() => settingsService.SaveSettingsDebounced(editor.FontSize, themes.Current.Name);
        themes.ThemeChanged += _ => SaveSettings();
        editor.FontSizeChanged += _ => SaveSettings();
        explorer.RootChanged += _ => SaveSession();
        documents.DocumentsChanged += SaveSession;

        // --- Input ---
        var modifiers = new SilkModifierKeys();
        var mouseHandler = new MouseHandler(editor, documents, input, modifiers, modal);
        var explorerInput = new ExplorerInputTarget(explorer, focus);
        float ExplorerWidth() => explorer.IsVisible ? explorer.Width : 0;

        var router = InputRouter.Standard(new InputTargetSet
        {
            Modal = new ModalInputTarget(modal),
            Palette = new PaletteInputTarget(palette, () =>
            {
                palette.IsVisible = true;
                palette.LoadCommands(input.Commands.PaletteCommands.ToList());
            }),
            Terminal = new TerminalInputTarget(terminal, focus, ExplorerWidth),
            Explorer = explorerInput,
            Search = new SearchInputTarget(searchController),
            Editor = new EditorInputTarget(editor, input, documents, mouseHandler, services.Clipboard),
            StatusBar = new StatusBarInputTarget(statusBar, runController.OpenSelector, runController.ExecuteActive),
            Tabs = new TabsInputTarget(tabs, documents, editor, documentController),
            PaneClickFocus = new DelegateInputTarget(mouse: (x, y, _) =>
            {
                if (editor.Bounds.Contains(x, y) || explorer.Bounds.Contains(x, y))
                    focus.Release(FocusTarget.Terminal);
                return false;
            }),
            NoDocumentGuard = new DelegateInputTarget(ch: (_, _) => documents.ActiveOrNull == null),
            CtrlCharGuard = new DelegateInputTarget(ch: (_, ctrl) => ctrl),
        });

        var pointer = new PointerInteraction(explorer, terminal, tabs, editor, mouseHandler, explorerInput,
            documentController, modifiers);
        var binder = new WindowInputBinder(router, new KeyRepeatController(), pointer, modifiers, input);

        // --- Janela ---
        var host = services.HostFactory?.Invoke() ?? new WindowHost("SLText", 800, 600);
        var sync = new DocumentViewSync(documents, documentController, editor, statusBar, explorer, tabs,
            title => host.Title = title);
        var frame = new FrameRenderer(themes, documents, editor, statusBar, explorer, tabs, terminal, modal, search, palette);
        var window = new WindowManager(host, frame, binder, sync, terminal);
        host.Closing += settingsService.Flush;

        return new EditorApp
        {
            Window = window, Documents = documents, Input = input, Router = router, Focus = focus, Themes = themes,
            DocumentController = documentController, Workspace = workspace, Runner = runController,
            Search = searchController, Editor = editor, Modal = modal, Explorer = explorer, Terminal = terminal,
            Palette = palette, StatusBar = statusBar, Tabs = tabs,
        };
    }

    /// <summary>Reabre as abas da sessão anterior (só arquivos que ainda existem e podem ser lidos).</summary>
    private static void RestoreTabs(DocumentManager documents, DocumentFactory factory, IFileSystem fs, SessionState session)
    {
        foreach (var path in session.OpenTabs)
        {
            try
            {
                if (fs.FileExists(path)) documents.Add(factory.Create(path));
            }
            catch (Exception) { /* arquivo ilegível: ignora */ }
        }
        if (session.ActiveTab != null)
        {
            var active = documents.FindByPath(session.ActiveTab);
            if (active != null) documents.Select(documents.IndexOf(active));
        }
    }

    /// <summary>Arquivo ilegível (exceção de leitura): abre um documento vazio.</summary>
    private static EditorDocument CreateInitialDocument(DocumentFactory factory, string? path)
    {
        try { return factory.Create(path); }
        catch (Exception) { return factory.Create(null); }
    }
}
