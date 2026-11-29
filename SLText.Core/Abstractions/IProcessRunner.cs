namespace SLText.Core.Abstractions;

/// <summary>Inicia processos interativos (shell do terminal) com stdin/stdout/stderr redirecionados.</summary>
public interface IProcessRunner
{
    IShellProcess Start(string fileName, string arguments, string workingDirectory);
}

public interface IShellProcess : IDisposable
{
    /// <summary>Pode lançar InvalidOperationException depois de Dispose (comportamento do Process real).</summary>
    bool HasExited { get; }
    TextReader StandardOutput { get; }
    TextReader StandardError { get; }
    void Write(string text);
    void Kill();
}
