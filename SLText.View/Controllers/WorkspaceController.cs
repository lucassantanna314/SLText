using SLText.Core.Engine;
using SLText.Core.Input;
using SLText.Core.Interfaces;
using SLText.View.Components;
using SLText.View.Input;

namespace SLText.View.Controllers;

/// <summary>Pasta de trabalho: abrir pasta (explorer + terminal + scan de run), alternar explorer e terminal.</summary>
public sealed class WorkspaceController : ICommandProvider
{
    private readonly FileExplorerComponent _explorer;
    private readonly TerminalComponent _terminal;
    private readonly FocusManager _focus;
    private readonly IDialogService _dialogs;
    private readonly InputHandler _input;
    private readonly RunController _run;

    public WorkspaceController(FileExplorerComponent explorer, TerminalComponent terminal, FocusManager focus,
        IDialogService dialogs, InputHandler input, RunController run, DocumentController documents)
    {
        _explorer = explorer;
        _terminal = terminal;
        _focus = focus;
        _dialogs = dialogs;
        _input = input;
        _run = run;

        documents.FileOpened += OnFileOpened;
    }

    public void RegisterCommands(CommandRegistry registry)
    {
        registry.Register(new EditorCommand("File", "Open Folder", OpenFolder, KeyChord.Parse("Ctrl+Shift+O")));
        registry.Register(new EditorCommand("View", "Toggle Explorer", ToggleExplorer, KeyChord.Parse("Ctrl+B")));
        registry.Register(new EditorCommand("View", "Toggle Terminal", ToggleTerminal, KeyChord.Parse("Ctrl+Shift+T")));
        registry.Register(new EditorCommand("Search", "Focus Explorer Search", FocusExplorerSearch, KeyChord.Parse("Ctrl+Shift+F")));

        // Ctrl+Shift+C: interrompe o terminal focado ou, fora dele, copia (não aparece na paleta).
        registry.Register(new EditorCommand("Terminal", "Interrupt Terminal", InterruptOrCopy,
            KeyChord.Parse("Ctrl+Shift+C"), inPalette: false));
    }

    public void OpenFolder()
    {
        string? folder = _dialogs.OpenFolder(_input.GetLastDirectory());
        if (string.IsNullOrEmpty(folder)) return;

        _explorer.SetRootDirectory(folder);
        _explorer.IsVisible = true;
        _terminal.SetWorkingDirectory(folder);
        _run.Scan(folder);
    }

    /// <summary>Restaura a pasta da sessão anterior (sem diálogo).</summary>
    public void RestoreRoot(string folder)
    {
        _explorer.SetRootDirectory(folder);
        _terminal.SetWorkingDirectory(folder);
        _run.Scan(folder);
    }

    public void ToggleExplorer() => _explorer.IsVisible = !_explorer.IsVisible;

    public void ToggleTerminal()
    {
        if (!_terminal.IsVisible) _terminal.IsVisible = true;

        _focus.SetPane(FocusTarget.Terminal);
        _terminal.CreateNewTab("bash");
    }

    public void FocusExplorerSearch()
    {
        _explorer.IsVisible = true;
        _focus.SetPane(FocusTarget.Explorer);
    }

    private void InterruptOrCopy()
    {
        if (_focus.IsPane(FocusTarget.Terminal) && _terminal.IsVisible)
            _terminal.InterruptActiveTerminal();
        else if (!_focus.IsPane(FocusTarget.Terminal))
            _input.HandleCopy();
    }

    /// <summary>Primeiro arquivo aberto sem pasta definida: o explorer passa a mostrar a pasta dele.</summary>
    private void OnFileOpened(string path)
    {
        if (_explorer.HasRoot) return;

        string? dir = Path.GetDirectoryName(path);
        if (dir != null) _explorer.SetRootDirectory(dir);
    }
}
