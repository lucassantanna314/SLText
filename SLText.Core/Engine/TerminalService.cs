using SLText.Core.Abstractions;

namespace SLText.Core.Engine;

public class TerminalService : IDisposable
{
    private readonly IProcessRunner _runner;
    private readonly IFileSystem? _fileSystem;
    private readonly Func<string, string?> _getEnv;
    private volatile IShellProcess? _process;
    private CancellationTokenSource? _cts;
    public event Action<string>? OnDataReceived;

    /// <summary>Shell escolhido no último Start (null antes de iniciar).</summary>
    public ShellInfo? Shell { get; private set; }

    public TerminalService(IProcessRunner runner, IFileSystem? fileSystem = null, Func<string, string?>? getEnv = null)
    {
        _runner = runner;
        _fileSystem = fileSystem;
        _getEnv = getEnv ?? Environment.GetEnvironmentVariable;
    }

    public void Start(string? workingDirectory = null)
    {
        // Sem IFileSystem não dá para validar o $SHELL: usa o bash.
        var shell = ShellResolver.Resolve(OperatingSystem.IsWindows(), _getEnv, p => _fileSystem?.FileExists(p) ?? false);
        Shell = shell;

        var process = _runner.Start(
            shell.FileName,
            shell.Arguments,
            workingDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        _process = process;

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        // Threads dedicadas: Read bloqueia até o processo morrer e não deve ocupar o thread pool.
        Task.Factory.StartNew(() => ReadStream(process, process.StandardOutput, token), token,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Task.Factory.StartNew(() => ReadStream(process, process.StandardError, token), token,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    // Termina quando o leitor chega ao fim (count 0, processo morto/Kill) ou quando Stop cancela.
    private void ReadStream(IShellProcess process, TextReader reader, CancellationToken token)
    {
        char[] buffer = new char[1024];
        try
        {
            while (!token.IsCancellationRequested)
            {
                int count = reader.Read(buffer, 0, buffer.Length);
                if (count <= 0) break;
                if (token.IsCancellationRequested) break;
                OnDataReceived?.Invoke(new string(buffer, 0, count));
            }
        }
        catch (Exception) when (token.IsCancellationRequested || IsDisposed(process)) { /* encerrado por Stop */ }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
        catch (IOException) { }
    }

    private static bool IsDisposed(IShellProcess process)
    {
        try { _ = process.HasExited; return false; }
        catch (InvalidOperationException) { return true; }
    }

    public void SendCommand(string cmd)
    {
        _process?.Write(cmd);
    }

    public void Stop()
    {
        var process = _process;
        _process = null;
        try { _cts?.Cancel(); } catch { /* */ }
        if (process == null) return;
        try { if (!process.HasExited) process.Kill(); } catch { /* */ }
        try { process.Dispose(); } catch { /* */ }
    }

    public void Dispose() => Stop();

    public void SendInterrupt()
    {
        SendCommand("\x03");
    }

    public void Restart(string? workingDirectory = null)
    {
        Stop();
        Start(workingDirectory);
    }

    public bool IsProcessRunning()
    {
        var process = _process;
        if (process == null) return false;
        try { return !process.HasExited; }
        catch { return false; }
    }
}
