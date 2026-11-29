using System.Diagnostics;
using System.Text;
using SLText.Core.Abstractions;

namespace SLText.View.Services;

public class SystemProcessRunner : IProcessRunner
{
    public IShellProcess Start(string fileName, string arguments, string workingDirectory)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory,
            StandardOutputEncoding = Encoding.UTF8
        };
        var process = new Process { StartInfo = startInfo };
        process.Start();
        return new SystemShellProcess(process);
    }

    private sealed class SystemShellProcess : IShellProcess
    {
        private readonly Process _process;
        private readonly StreamWriter _input;

        public SystemShellProcess(Process process)
        {
            _process = process;
            _input = new StreamWriter(process.StandardInput.BaseStream, new UTF8Encoding()) { AutoFlush = true };
        }

        public bool HasExited => _process.HasExited;
        public TextReader StandardOutput => _process.StandardOutput;
        public TextReader StandardError => _process.StandardError;

        public void Write(string text)
        {
            _input.Write(text);
            _input.Flush();
        }

        public void Kill() => _process.Kill(true);
        public void Dispose() => _process.Dispose();
    }
}
