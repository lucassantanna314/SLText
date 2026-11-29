using System.Collections.Concurrent;
using SLText.Core.Engine;

namespace SLText.Core.Tests.Services;

public class TerminalServiceTests
{
    [Fact]
    public void NotStarted_IsNotRunning_AndSendCommandIsNoOp()
    {
        var t = new TerminalService();
        Assert.False(t.IsProcessRunning());
        Assert.Null(Record.Exception(() => t.SendCommand("x")));
        Assert.Null(Record.Exception(() => t.Stop()));
    }

    [Fact]
    public void Echo_IsReceivedViaOnDataReceived_AndStopKillsProcess()
    {
        // Shell fixo (/bin/bash): so roda em Linux; em outros SOs o teste e no-op (Skip dinamico nao existe no xunit 2).
        if (!OperatingSystem.IsLinux() || !File.Exists("/bin/bash")) return;

        var t = new TerminalService();
        var data = new ConcurrentQueue<string>();
        t.OnDataReceived += data.Enqueue;
        try
        {
            t.Start(Path.GetTempPath());
            Assert.True(t.IsProcessRunning());
            t.SendCommand("echo sltext_marker_$((40+2))\n");

            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline && !string.Concat(data).Contains("sltext_marker_42"))
                Thread.Sleep(50);

            Assert.Contains("sltext_marker_42", string.Concat(data));
        }
        finally
        {
            t.Stop();
        }
        // Achado: apos Stop() o Process e descartado e IsProcessRunning() lanca InvalidOperationException
        // (o try/catch cobre so o 2o HasExited, nao o do guard inicial).
        Thread.Sleep(200);
        Assert.Throws<InvalidOperationException>(() => t.IsProcessRunning());
    }
}
