using System.Text.RegularExpressions;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Engine.Model;
using SLText.Core.Input;
using SLText.Core.Workspace;
using SLText.View.Components;

namespace SLText.View.Controllers;

/// <summary>Configurações de execução (F5, seletor, parar) e "run test" pelo gutter.</summary>
public sealed class RunController : ICommandProvider
{
    private const int MaxTargetLookahead = 5;
    private static readonly Regex TestTargetRegex = new(@"(class|void|Task)\s+([\w\d_]+)");

    private readonly RunConfigurationScanner _scanner;
    private readonly TerminalComponent _terminal;
    private readonly StatusBarComponent _statusBar;
    private readonly CommandPaletteComponent _palette;
    private readonly DocumentManager _documents;
    private readonly TimeSpan _startDelay;

    private List<RunConfiguration> _configurations = new();
    private RunConfiguration? _active;

    public RunController(RunConfigurationScanner scanner, TerminalComponent terminal, StatusBarComponent statusBar,
        CommandPaletteComponent palette, DocumentManager documents, EditorComponent editor,
        string initialDirectory, TimeSpan? startDelay = null)
    {
        _scanner = scanner;
        _terminal = terminal;
        _statusBar = statusBar;
        _palette = palette;
        _documents = documents;
        _startDelay = startDelay ?? TimeSpan.FromMilliseconds(600);
        WorkspaceDirectory = initialDirectory;

        editor.OnRunTestRequested += RunTestAt;
    }

    public IReadOnlyList<RunConfiguration> Configurations => _configurations;
    public RunConfiguration? Active => _active;
    /// <summary>Pasta onde os testes rodam: a última pasta aberta (ou a inicial).</summary>
    public string WorkspaceDirectory { get; private set; }

    public void RegisterCommands(CommandRegistry registry)
    {
        registry.Register(new EditorCommand("Run", "Run Configuration", ExecuteActive, KeyChord.Parse("F5")));
        registry.Register(new EditorCommand("Run", "Select Run Template...", OpenSelector, KeyChord.Parse("Ctrl+F5")));
        registry.Register(new EditorCommand("Run", "Stop Execution", _terminal.ShutdownAllTerminals, KeyChord.Parse("Ctrl+Shift+F5")));
    }

    /// <summary>Nova pasta de trabalho: procura as configurações de execução dela.</summary>
    public void Scan(string folder)
    {
        WorkspaceDirectory = folder;
        SetConfigurations(_scanner.Scan(folder));
    }

    /// <summary>Define a lista de configurações (ex.: composições montadas fora do scanner).</summary>
    public void SetConfigurations(IEnumerable<RunConfiguration> configurations) =>
        _configurations = configurations.ToList();

    public void OpenSelector()
    {
        _palette.IsVisible = true;

        var runCommands = _configurations.Select(config => new EditorCommand(
            "Run Configuration",
            config.Name,
            () =>
            {
                _active = config;
                _statusBar.SetActiveConfiguration(config);
                _palette.IsVisible = false;
                ExecuteActive();
            }
        )).ToList();

        _palette.LoadCommands(runCommands);
    }

    public void ExecuteActive()
    {
        var config = _active;
        if (config == null) return;

        if (config.Type == RunType.Compound)
        {
            foreach (var childId in config.ChildrenIds)
            {
                var child = _configurations.FirstOrDefault(c => c.Id == childId);
                if (child != null) RunSingle(child);
            }
        }
        else
        {
            RunSingle(config);
        }
    }

    /// <summary>Clique no gutter de um teste: roda `dotnet test` filtrando pelo identificador da linha.</summary>
    private void RunTestAt(int lineNumber)
    {
        // O alvo (class/void/Task) pode estar na própria linha do atributo ou em uma das seguintes
        // (outros atributos podem vir entre eles).
        var buffer = _documents.Active.Buffer;
        Match match = Match.Empty;
        for (int i = lineNumber; i < buffer.LineCount && i <= lineNumber + MaxTargetLookahead && !match.Success; i++)
            match = TestTargetRegex.Match(buffer.GetLine(i));
        if (!match.Success) return;

        string identifier = match.Groups[2].Value;

        RunSingle(new RunConfiguration
        {
            Name = $"Test: {identifier}",
            Command = $"dotnet test --filter FullyQualifiedName~{identifier}",
            WorkingDirectory = WorkspaceDirectory
        });
    }

    /// <summary>Dispara a execução sem bloquear a UI; falhas são tratadas dentro da tarefa.</summary>
    public void RunSingle(RunConfiguration config) => _ = RunSingleAsync(config);

    public async Task RunSingleAsync(RunConfiguration config)
    {
        try
        {
            _terminal.IsVisible = true;
            var tab = _terminal.CreateNewTab(config.Name, config.WorkingDirectory);
            await Task.Delay(_startDelay);  // o shell precisa subir antes de receber o comando
            tab.Service.SendCommand(config.Command + "\n");
        }
        catch (Exception)
        {
            // Terminal encerrado no meio da execução: nada a enviar.
        }
    }
}
