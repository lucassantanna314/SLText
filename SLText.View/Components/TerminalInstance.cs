using SLText.Core.Abstractions;
using SLText.Core.Engine;

namespace SLText.View.Components;

public class TerminalInstance
{
    public string Title { get; set; }
    public TerminalService Service { get; }
    public List<string> OutputLines { get; } = new();
    /// <summary>Estilo (cores SGR) de cada caractere de <see cref="OutputLines"/>, linha a linha.</summary>
    public List<List<TermStyle>> LineStyles { get; } = new();
    /// <summary>Estilo aplicado ao próximo texto impresso (persiste entre blocos e linhas até um reset).</summary>
    public TermStyle CurrentStyle { get; set; }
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
    /// <summary>Parâmetros da sequência ESC iniciada (ex.: "[" + "3" de ESC[3D) até o caractere final.</summary>
    public string EscapeBuffer { get; set; } = "";
    /// <summary>Coluna do cursor na última linha; -1 = no fim do texto (o texto novo é anexado).</summary>
    public int CursorColumn { get; set; } = -1;

    /// <summary>Apaga a saída (linhas e estilos). Chamar com o lock de <see cref="OutputLines"/>.</summary>
    public void ClearOutput()
    {
        OutputLines.Clear();
        OutputLines.Add("");
        LineStyles.Clear();
        LineStyles.Add(new List<TermStyle>());
    }

    /// <summary>Estilos da linha, ou null se estiverem fora de sincronia com o texto (desenha sem estilo).</summary>
    public IReadOnlyList<TermStyle>? StylesFor(int line) =>
        line >= 0 && line < LineStyles.Count && line < OutputLines.Count && LineStyles[line].Count == OutputLines[line].Length
            ? LineStyles[line]
            : null;

    public TerminalInstance(string title, IProcessRunner runner, TerminalService? service = null, IFileSystem? fileSystem = null)
    {
        Title = title;
        Service = service ?? new TerminalService(runner, fileSystem);
    }
}
