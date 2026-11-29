namespace SLText.View.Components;

/// <summary>Converte a saída bruta do shell (com escapes ANSI/OSC e backspaces) nas linhas exibidas pelo terminal.</summary>
public static class TerminalOutputParser
{
    /// <param name="afterAppend">Chamado, ainda sob o lock das linhas, depois de processar o bloco.</param>
    public static void Append(TerminalInstance term, string data, Action? afterAppend = null)
    {
        term.LastDataReceived = DateTime.Now;

        lock (term.OutputLines)
        {
            // O filtro de ruído de inicialização só vale para shells estilo bash (prompt com '$'/'#').
            if (OperatingSystem.IsWindows() || term.Service.Shell is { NeedsStartupFilter: false })
                term.InitialCleanupDone = true;

            for (int i = 0; i < data.Length; i++)
            {
                char c = data[i];

                if (c == '\x1B')
                {
                    term.IsInEscape = true;
                    if (i + 1 < data.Length && data[i + 1] == ']') term.IsInOsc = true;
                    continue;
                }

                if (term.IsInOsc)
                {
                    if (c == '\x07')
                    {
                        term.IsInOsc = false;
                        term.IsInEscape = false;
                    }

                    continue;
                }

                if (term.IsInEscape)
                {
                    if (char.IsLetter(c)) term.IsInEscape = false;
                    continue;
                }

                if (!term.InitialCleanupDone)
                {
                    if (c == '$' || c == '#')
                    {
                        // Descarta o ruído de inicialização, mas mantém o prompt (user@host:~) que precede o '$'.
                        term.OutputLines.Clear();
                        term.OutputLines.Add(term.PendingPromptLine);
                        term.PendingPromptLine = "";
                        term.InitialCleanupDone = true;
                    }
                    else
                    {
                        if (c == '\n') term.PendingPromptLine = "";
                        else if (c >= 32 || c == '\t') term.PendingPromptLine += c;
                        continue;
                    }
                }

                if (c == '\b' || c == '\x7f' || c == '\x08')
                {
                    if (term.OutputLines.Count > 0 && term.OutputLines[^1].Length > 0)
                    {
                        term.OutputLines[^1] = term.OutputLines[^1][..^1];
                    }

                    continue;
                }

                if (c == '\r') continue;

                if (c == '\n')
                {
                    term.OutputLines.Add("");
                    continue;
                }

                if (c < 32 && c != '\t') continue;

                if (term.OutputLines.Count == 0) term.OutputLines.Add("");
                term.OutputLines[^1] += c;
            }

            afterAppend?.Invoke();
        }
    }
}
