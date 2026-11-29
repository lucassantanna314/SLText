using SLText.Testing.Fakes;
using SLText.View.Components;

namespace SLText.View.Tests.Components;

public class TerminalOutputParserTests
{
    private static TerminalInstance Term() => new("t", new FakeProcessRunner()) { InitialCleanupDone = true };

    [Fact]
    public void Append_BeforeFirstPrompt_DropsBanner_ThenKeepsFromDollarOn()
    {
        // Caracterização: fora do Windows, tudo antes do primeiro '$'/'#' é descartado.
        var t = new TerminalInstance("t", new FakeProcessRunner());
        TerminalOutputParser.Append(t, "banner\nmotd\n");
        Assert.Empty(t.OutputLines);
        TerminalOutputParser.Append(t, "user@h:~$ ");
        Assert.Equal("$ ", t.OutputLines[^1]); // o texto antes do "$" também se perde
        Assert.True(t.InitialCleanupDone);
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
