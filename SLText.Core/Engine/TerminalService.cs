using SLText.Core.Abstractions;

namespace SLText.Core.Engine;

public class TerminalService
{
    private readonly IProcessRunner _runner;
    private IShellProcess? _process;
    public event Action<string>? OnDataReceived;

    public TerminalService(IProcessRunner runner)
    {
        _runner = runner;
    }

    public void Start(string? workingDirectory = null)
    {
        var isWindows = OperatingSystem.IsWindows();
        var shell = isWindows ? "powershell.exe" : "/bin/bash";

        var process = _runner.Start(
            shell,
            isWindows ? "-NoLogo -NoExit" : "-i",
            workingDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        _process = process;

        Task.Run(() => ReadStream(process, process.StandardOutput));
        Task.Run(() => ReadStream(process, process.StandardError));
    }

    private void ReadStream(IShellProcess process, TextReader reader)
    {
        char[] buffer = new char[1024];
        while (!process.HasExited)
        {
            int count = reader.Read(buffer, 0, buffer.Length);
            if (count > 0)
            {
                string data = new string(buffer, 0, count);
                OnDataReceived?.Invoke(data);
            }
        }
    }

    public void SendCommand(string cmd)
    {
        _process?.Write(cmd);
    }

    public void Stop()
    {
        try
        {
            if (_process != null && !_process.HasExited)
            {
                _process.Kill();
                _process.Dispose();
            }
        }
        catch {/* */ }
    }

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
        if (_process == null || _process.HasExited) return false;

        try
        {
            return !_process.HasExited;
        }
        catch { return false; }
    }
}
