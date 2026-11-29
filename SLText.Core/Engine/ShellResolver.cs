namespace SLText.Core.Engine;

/// <param name="NeedsStartupFilter">
/// Shells estilo bash imprimem ruído de inicialização antes do prompt (`$`/`#`), que o terminal descarta.
/// Outros shells (zsh, fish…) têm prompts diferentes: nada pode ser filtrado.
/// </param>
public sealed record ShellInfo(string FileName, string Arguments, bool NeedsStartupFilter);

/// <summary>Escolhe o shell do terminal: PowerShell no Windows; no Linux/macOS o `$SHELL`, com /bin/bash de reserva,
/// iniciado via `setsid` quando disponível.</summary>
public static class ShellResolver
{
    public const string FallbackShell = "/bin/bash";

    public static ShellInfo Resolve(bool isWindows, Func<string, string?> getEnv, Func<string, bool> fileExists)
    {
        if (isWindows) return new ShellInfo("powershell.exe", "-NoLogo -NoExit", false);

        var fromEnv = getEnv("SHELL")?.Trim();
        var shell = !string.IsNullOrEmpty(fromEnv) && fromEnv.StartsWith('/') && fileExists(fromEnv)
            ? fromEnv
            : FallbackShell;

        // Sem terminal de controle: um `bash -i` que herda o terminal de quem abriu o app (ex.: `dotnet run` no
        // terminal do VS Code) assume o primeiro plano dele e o app recebe SIGTTIN/SIGTTOU e fica parado.
        // `setsid` (util-linux) cria uma sessão nova e dá exec direto, então o pid do shell não muda.
        var setsid = SetsidPaths.FirstOrDefault(fileExists);
        return setsid != null
            ? new ShellInfo(setsid, $"\"{shell}\" -i", IsBashLike(shell))
            : new ShellInfo(shell, "-i", IsBashLike(shell));
    }

    private static readonly string[] SetsidPaths = { "/usr/bin/setsid", "/bin/setsid" };

    private static bool IsBashLike(string path)
    {
        var name = path[(path.LastIndexOf('/') + 1)..];
        return name is "bash" or "sh" or "dash";
    }
}
