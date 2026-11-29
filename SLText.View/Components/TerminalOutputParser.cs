namespace SLText.View.Components;

/// <summary>
/// Converte a saída bruta do shell nas linhas exibidas pelo terminal. É um emulador mínimo: mantém uma coluna de
/// cursor por linha (o readline, sem terminal, redesenha o prompt com <c>\r</c> e <c>ESC[nC</c> a cada tecla),
/// entende <c>ESC[nC/D/G/K</c>, descarta as demais sequências ANSI/OSC e trata backspace.
/// </summary>
public static class TerminalOutputParser
{
    /// <param name="afterAppend">Chamado, ainda sob o lock das linhas, depois de processar o bloco.</param>
    public static void Append(TerminalInstance term, string data, Action? afterAppend = null)
    {
        term.LastDataReceived = DateTime.Now;

        lock (term.OutputLines)
        {
            // O filtro de ruído de inicialização só vale para shells estilo bash.
            if (OperatingSystem.IsWindows() || term.Service.Shell is { NeedsStartupFilter: false })
                term.InitialCleanupDone = true;

            foreach (char c in data)
            {
                if (term.IsInOsc) { ConsumeOsc(term, c); continue; }
                if (c == '\x1B') { term.IsInEscape = true; term.EscapeBuffer = ""; continue; }
                if (term.IsInEscape) { ConsumeEscape(term, c); continue; }
                if (!term.InitialCleanupDone && !PassesStartupFilter(term, c)) continue;

                Print(term, c);
            }

            afterAppend?.Invoke();
        }
    }

    // ---------- sequências de escape ----------

    /// <summary>OSC termina com BEL ou ST (ESC \); o ESC pode chegar num bloco e o '\' no seguinte.</summary>
    private static void ConsumeOsc(TerminalInstance term, char c)
    {
        if (c == '\x07' || (c == '\\' && term.IsInEscape))
        {
            term.IsInOsc = false;
            term.IsInEscape = false;
        }
        else term.IsInEscape = c == '\x1B';
    }

    private static void ConsumeEscape(TerminalInstance term, char c)
    {
        string buffer = term.EscapeBuffer;

        if (buffer.Length == 0)
        {
            if (c == ']') { term.IsInEscape = false; term.IsInOsc = true; }          // ESC ] = início de OSC
            else if (c == '[') term.EscapeBuffer = "[";                                // CSI
            else if (c is '(' or ')' or '*' or '+') term.EscapeBuffer = c.ToString();  // charset: mais 1 caractere
            else term.IsInEscape = false;                                              // ESC = / > / 7 / 8 / c / M...
            return;
        }

        if (buffer[0] == '[')
        {
            if (c >= '@' && c <= '~')
            {
                ApplyCsi(term, buffer[1..], c);
                term.IsInEscape = false;
                term.EscapeBuffer = "";
            }
            else term.EscapeBuffer += c;
            return;
        }

        term.IsInEscape = false;   // ESC ( B e similares
        term.EscapeBuffer = "";
    }

    private static void ApplyCsi(TerminalInstance term, string args, char final)
    {
        if (args.Length > 0 && !char.IsDigit(args[0]) && args[0] != ';') return;   // modos privados (?2004h...)

        int n = args.Length == 0 || !int.TryParse(args.Split(';')[0], out int parsed) ? -1 : parsed;
        string line = CurrentLine(term);
        int col = Column(term, line);

        switch (final)
        {
            case 'C': SetColumn(term, line, col + Math.Max(1, n)); break;
            case 'D': SetColumn(term, line, col - Math.Max(1, n)); break;
            case 'G': SetColumn(term, line, Math.Max(1, n) - 1); break;
            case 'K':
                if (n <= 0) { term.OutputLines[^1] = line[..col]; SetColumn(term, term.OutputLines[^1], col); }
                else if (n == 1) term.OutputLines[^1] = new string(' ', col) + line[col..];
                else { term.OutputLines[^1] = ""; term.CursorColumn = -1; }
                break;
        }
    }

    // ---------- texto e cursor ----------

    private static string CurrentLine(TerminalInstance term)
    {
        if (term.OutputLines.Count == 0) term.OutputLines.Add("");
        return term.OutputLines[^1];
    }

    /// <summary>Coluna do cursor na linha: no fim (-1) ou explícita, nunca além do texto.</summary>
    private static int Column(TerminalInstance term, string line) =>
        term.CursorColumn < 0 ? line.Length : Math.Min(term.CursorColumn, line.Length);

    private static void SetColumn(TerminalInstance term, string line, int col)
    {
        col = Math.Clamp(col, 0, line.Length);
        term.CursorColumn = col >= line.Length ? -1 : col;
    }

    private static void Print(TerminalInstance term, char c)
    {
        string line = CurrentLine(term);

        if (c == '\r') { SetColumn(term, line, 0); return; }

        if (c == '\n')
        {
            term.OutputLines.Add("");
            term.CursorColumn = -1;
            return;
        }

        if (c == '\b' || c == '\x7f')
        {
            // No fim da linha apaga o último caractere (eco "\b \b"); no meio só anda para a esquerda.
            if (term.CursorColumn < 0) term.OutputLines[^1] = line.Length > 0 ? line[..^1] : line;
            else SetColumn(term, line, term.CursorColumn - 1);
            return;
        }

        if (c < 32 && c != '\t') return;

        int col = Column(term, line);
        term.OutputLines[^1] = col >= line.Length ? line + c : line[..col] + c + line[(col + 1)..];
        SetColumn(term, term.OutputLines[^1], col + 1);
    }

    // ---------- ruído de inicialização do bash ----------

    private static readonly string[] StartupNoise =
    {
        "bash: cannot set terminal process group",
        "bash: no job control in this shell",
    };

    /// <summary>
    /// Descarta só o ruído conhecido do bash sem terminal (job control) e linhas em branco; qualquer outra saída
    /// (inclusive o prompt, com ou sem '$'/'#') passa a ser exibida. Devolve true se o caractere deve ser impresso.
    /// </summary>
    private static bool PassesStartupFilter(TerminalInstance term, char c)
    {
        if (c == '\n')
        {
            if (IsStartupNoise(term.PendingPromptLine)) { term.PendingPromptLine = ""; return false; }
            FlushPending(term);
            return true;
        }

        if (c < 32 && c != '\t') return false;

        term.PendingPromptLine += c;
        if (!MayBeStartupNoise(term.PendingPromptLine)) FlushPending(term);
        return false;
    }

    private static bool IsStartupNoise(string line) =>
        line.Length == 0 || StartupNoise.Any(n => line.StartsWith(n, StringComparison.Ordinal));

    /// <summary>Ainda pode virar uma linha de ruído (prefixo de uma delas, ou já começa com uma delas).</summary>
    private static bool MayBeStartupNoise(string pending) =>
        StartupNoise.Any(n => n.StartsWith(pending, StringComparison.Ordinal) || pending.StartsWith(n, StringComparison.Ordinal));

    /// <summary>A linha pendente era saída de verdade: passa para as linhas exibidas e encerra o filtro.</summary>
    private static void FlushPending(TerminalInstance term)
    {
        string line = CurrentLine(term);
        term.OutputLines[^1] = line + term.PendingPromptLine;
        term.PendingPromptLine = "";
        term.InitialCleanupDone = true;
    }
}
