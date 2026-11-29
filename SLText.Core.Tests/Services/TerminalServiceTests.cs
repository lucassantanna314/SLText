using System.Collections.Concurrent;
using SLText.Core.Engine;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Services;

public class TerminalServiceTests
{
    private static (TerminalService T, FakeProcessRunner R, ConcurrentQueue<string> Data) Create()
    {
        var runner = new FakeProcessRunner();
        var t = new TerminalService(runner);
        var data = new ConcurrentQueue<string>();
        t.OnDataReceived += data.Enqueue;
        return (t, runner, data);
    }

    private static void WaitFor(Func<bool> cond)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline && !cond()) Thread.Sleep(10);
    }

    [Fact]
    public void NotStarted_IsNotRunning_AndSendCommandIsNoOp()
    {
        var (t, _, _) = Create();
        Assert.False(t.IsProcessRunning());
        Assert.Null(Record.Exception(() => t.SendCommand("x")));
        Assert.Null(Record.Exception(() => t.Stop()));
    }

    [Fact]
    public void Start_UsesPlatformShellAndGivenWorkingDirectory()
    {
        var (t, r, _) = Create();
        t.Start("/work");
        try
        {
            var call = Assert.Single(r.StartCalls);
            Assert.Equal("/work", call.WorkingDirectory);
            if (OperatingSystem.IsWindows()) Assert.Equal("powershell.exe", call.FileName);
            else { Assert.Equal("/bin/bash", call.FileName); Assert.Equal("-i", call.Arguments); }
            Assert.True(t.IsProcessRunning());
        }
        finally { t.Stop(); }
    }

    [Fact]
    public void Start_UsesShellFromEnvironment_WhenAvailable()
    {
        if (OperatingSystem.IsWindows()) return;
        var runner = new FakeProcessRunner();
        var fs = new FakeFileSystem().AddFile("/usr/bin/zsh");
        var t = new TerminalService(runner, fs, name => name == "SHELL" ? "/usr/bin/zsh" : null);
        t.Start("/work");
        try
        {
            Assert.Equal("/usr/bin/zsh", Assert.Single(runner.StartCalls).FileName);
            Assert.Equal("/usr/bin/zsh", t.Shell!.FileName);
            Assert.False(t.Shell.NeedsStartupFilter);
        }
        finally { t.Stop(); }
    }

    [Fact]
    public void Start_WithoutDirectory_DefaultsToUserProfile()
    {
        var (t, r, _) = Create();
        t.Start();
        try { Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), r.StartCalls[0].WorkingDirectory); }
        finally { t.Stop(); }
    }

    [Fact]
    public void SendCommand_IsWrittenToProcess_AndEchoIsReceivedViaOnDataReceived()
    {
        var (t, r, data) = Create();
        t.Start("/work");
        try
        {
            t.SendCommand("echo sltext_marker_42\n");
            WaitFor(() => string.Concat(data).Contains("sltext_marker_42"));
            Assert.Equal(new[] { "echo sltext_marker_42\n" }, r.Last!.Written);
            Assert.Contains("sltext_marker_42", string.Concat(data));
        }
        finally { t.Stop(); }
    }

    [Fact]
    public void StderrOutput_AlsoReachesOnDataReceived()
    {
        var (t, r, data) = Create();
        t.Start("/work");
        try
        {
            r.Last!.EmitError("oops");
            WaitFor(() => string.Concat(data).Contains("oops"));
            Assert.Contains("oops", string.Concat(data));
        }
        finally { t.Stop(); }
    }

    [Fact]
    public void SendInterrupt_WritesCtrlC()
    {
        var (t, r, _) = Create();
        t.Start("/work");
        try
        {
            t.SendInterrupt();
            Assert.Equal(new[] { "\x03" }, r.Last!.Written);
        }
        finally { t.Stop(); }
    }

    [Fact]
    public void Restart_KillsOldProcessAndStartsNew()
    {
        var (t, r, _) = Create();
        t.Start("/a");
        t.Restart("/b");
        try
        {
            Assert.Equal(2, r.Processes.Count);
            Assert.True(r.Processes[0].Killed);
            Assert.Equal("/b", r.StartCalls[1].WorkingDirectory);
            Assert.True(t.IsProcessRunning());
        }
        finally { t.Stop(); }
    }

    [Fact]
    public void Stop_KillsProcess_AndIsProcessRunningReturnsFalse()
    {
        var (t, r, _) = Create();
        t.Start("/work");
        t.Stop();
        Assert.True(r.Last!.Killed);
        Assert.False(t.IsProcessRunning());
    }
}
