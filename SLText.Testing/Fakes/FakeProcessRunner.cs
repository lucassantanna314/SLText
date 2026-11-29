using System.Collections.Concurrent;
using SLText.Core.Abstractions;

namespace SLText.Testing.Fakes;

/// <summary>Runner falso: cada Start cria um FakeShellProcess que "ecoa" o que foi escrito e permite emitir saída.</summary>
public class FakeProcessRunner : IProcessRunner
{
    public List<(string FileName, string Arguments, string WorkingDirectory)> StartCalls { get; } = new();
    public List<FakeShellProcess> Processes { get; } = new();
    public FakeShellProcess? Last => Processes.Count > 0 ? Processes[^1] : null;
    /// <summary>Se true, o processo ecoa em stdout tudo que recebe via Write.</summary>
    public bool EchoInput { get; set; } = true;

    public IShellProcess Start(string fileName, string arguments, string workingDirectory)
    {
        StartCalls.Add((fileName, arguments, workingDirectory));
        var p = new FakeShellProcess { EchoInput = EchoInput };
        Processes.Add(p);
        return p;
    }
}

public class FakeShellProcess : IShellProcess
{
    private readonly QueueReader _out = new();
    private readonly QueueReader _err = new();
    private volatile bool _exited;
    private volatile bool _disposed;

    public bool EchoInput { get; set; }
    public List<string> Written { get; } = new();
    public bool Killed { get; private set; }

    public bool HasExited => _disposed ? throw new InvalidOperationException("No process is associated (disposed).") : _exited;
    public TextReader StandardOutput => _out;
    public TextReader StandardError => _err;

    public void EmitOutput(string s) => _out.Enqueue(s);
    public void EmitError(string s) => _err.Enqueue(s);

    public void Write(string text)
    {
        Written.Add(text);
        if (EchoInput) _out.Enqueue(text);
    }

    public void Kill() { Killed = true; _exited = true; _out.Complete(); _err.Complete(); }
    public void Dispose() => _disposed = true;

    /// <summary>Leitor bloqueante: Read espera dados; retorna 0 quando completado.</summary>
    private sealed class QueueReader : TextReader
    {
        private readonly BlockingCollection<string> _q = new();
        private string _cur = "";
        private int _pos;

        public void Enqueue(string s) { if (!_q.IsAddingCompleted) _q.Add(s); }
        public void Complete() => _q.CompleteAdding();

        public override int Read(char[] buffer, int index, int count)
        {
            if (_pos >= _cur.Length)
            {
                if (!_q.TryTake(out var next, Timeout.Infinite)) return 0;
                _cur = next; _pos = 0;
            }
            int n = Math.Min(count, _cur.Length - _pos);
            _cur.CopyTo(_pos, buffer, index, n);
            _pos += n;
            return n;
        }
    }
}
