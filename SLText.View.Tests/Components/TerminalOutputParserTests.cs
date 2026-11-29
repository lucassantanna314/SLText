using SLText.Core.Engine;
using SLText.Testing.Fakes;
using SLText.View.Components;

namespace SLText.View.Tests.Components;

public class TerminalOutputParserTests
{
    private static TerminalInstance Term() => new("t", new FakeProcessRunner()) { InitialCleanupDone = true };

    [Fact]
    public void Append_BeforeFirstPrompt_DropsBanner_ButKeepsPromptLine()
    {
        // O ruído antes do primeiro '$'/'#' é descartado, mas a linha do prompt é preservada.
        var t = new TerminalInstance("t", new FakeProcessRunner());
        TerminalOutputParser.Append(t, "banner\nmotd\n");
        Assert.Empty(t.OutputLines);
        TerminalOutputParser.Append(t, "user@h:~$ ");
        Assert.Equal("user@h:~$ ", t.OutputLines[^1]);
        Assert.True(t.InitialCleanupDone);
    }

    [Fact]
    public void Append_NonBashShell_KeepsAllOutput_EvenWithoutDollarPrompt()
    {
        if (OperatingSystem.IsWindows()) return;
        // zsh/fish terminam o prompt com '%'/'>': sem '$'/'#' o filtro de ruído do bash engoliria tudo.
        var fs = new FakeFileSystem().AddFile("/usr/bin/zsh");
        var service = new TerminalService(new FakeProcessRunner(), fs, n => n == "SHELL" ? "/usr/bin/zsh" : null);
        var t = new TerminalInstance("t", new FakeProcessRunner(), service);
        service.Start("/work");
        try
        {
            TerminalOutputParser.Append(t, "welcome\nuser@h ~ % ");
            Assert.Equal(new[] { "welcome", "user@h ~ % " }, t.OutputLines);
        }
        finally { service.Stop(); }
    }

    [Fact]
    public void Append_Backspace_RemovesLastCharOfCurrentLine()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "abc\x7f\b");
        Assert.Equal("a", t.OutputLines[^1]);
    }

    [Fact]
    public void Append_SplitsOnNewline_AndKeepsPartialLine()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "ab\ncd");
        Assert.Equal("ab", t.OutputLines[0]);
        Assert.Equal("cd", t.OutputLines[^1]);
    }

    [Fact]
    public void Append_StripsAnsiColorEscapes()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1B[31mred\x1B[0m\n");
        Assert.Equal("red", t.OutputLines[0]);
    }

    [Fact]
    public void Append_StripsOscSequences()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1B]0;title\x07ok\n");
        Assert.Equal("ok", t.OutputLines[0]);
    }

    [Fact]
    public void Append_UpdatesLastDataReceived_AndInvokesCallback()
    {
        var t = Term();
        bool called = false;
        TerminalOutputParser.Append(t, "x", () => called = true);
        Assert.True(called);
        Assert.True((DateTime.Now - t.LastDataReceived).TotalSeconds < 5);
    }
}
