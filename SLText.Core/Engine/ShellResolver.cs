namespace SLText.Core.Engine;

/// <param name="NeedsStartupFilter">
/// Shells estilo bash imprimem ruído de inicialização antes do prompt (`$`/`#`), que o terminal descarta.
/// Outros shells (zsh, fish…) têm prompts diferentes: nada pode ser filtrado.
/// </param>
public sealed record ShellInfo(string FileName, string Arguments, bool NeedsStartupFilter);

/// <summary>Escolhe o shell do terminal: PowerShell no Windows; no Linux/macOS o `$SHELL`, com /bin/bash de reserva.</summary>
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

        return new ShellInfo(shell, "-i", IsBashLike(shell));
    }

    private static bool IsBashLike(string path)
    {
        var name = path[(path.LastIndexOf('/') + 1)..];
        return name is "bash" or "sh" or "dash";
    }
}
