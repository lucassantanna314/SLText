using SLText.Core.Abstractions;
using SLText.Core.Engine;

namespace SLText.View.Components;

public class TerminalInstance
{
    public string Title { get; set; }
    public TerminalService Service { get; }
    public List<string> OutputLines { get; } = new();
    public List<string> CommandHistory { get; } = new();
    public TextInputField Input { get; } = new();
    public string CurrentInput { get => Input.Text; set => Input.SetText(value); }
    public int HistoryIndex { get; set; } = -1;
    public float ScrollY { get; set; } = 0;
    public DateTime LastDataReceived { get; set; } = DateTime.MinValue;
    public bool InitialCleanupDone { get; set; } = false;
    /// <summary>Texto da linha corrente antes do primeiro '$'/'#' (para preservar o prompt).</summary>
    public string PendingPromptLine { get; set; } = "";
    public bool IsInEscape { get; set; } = false;
    public bool IsInOsc { get; set; } = false;

    public TerminalInstance(string title, IProcessRunner runner, TerminalService? service = null, IFileSystem? fileSystem = null)
    {
        Title = title;
        Service = service ?? new TerminalService(runner, fileSystem);
    }
}
