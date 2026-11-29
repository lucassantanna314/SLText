using SLText.Core.Engine;
using SLText.Testing.Fakes;
using SLText.View.Components;

namespace SLText.View.Tests.Components;

public class TerminalOutputParserTests
{
    private static TerminalInstance Term() => new("t", new FakeProcessRunner()) { InitialCleanupDone = true };

    private const string BashNoise =
        "bash: cannot set terminal process group (-1): Inappropriate ioctl for device\n" +
        "bash: no job control in this shell\n";

    [Fact]
    public void Append_StartupNoise_IsDropped_AndPromptWithoutDollarIsShown()
    {
        // Sem terminal de controle o bash avisa sobre job control. Prompts como o do starship ('❯') não têm
        // '$'/'#': o filtro não pode ficar esperando por eles.
        var t = new TerminalInstance("t", new FakeProcessRunner());
        TerminalOutputParser.Append(t, BashNoise + "\n");
        Assert.True(t.OutputLines.Count == 0 || t.OutputLines.All(l => l == ""));
        TerminalOutputParser.Append(t, "lucas ~ ❯ ");
        Assert.Equal("lucas ~ ❯ ", t.OutputLines[^1]);
        Assert.True(t.InitialCleanupDone);
        Assert.DoesNotContain(t.OutputLines, l => l.Contains("job control") || l.Contains("terminal process group"));
    }

    [Fact]
    public void Append_StartupNoise_SplitAcrossChunks_IsStillDropped()
    {
        var t = new TerminalInstance("t", new FakeProcessRunner());
        TerminalOutputParser.Append(t, "bash: cannot set terminal pro");
        TerminalOutputParser.Append(t, "cess group (-1): Inappropriate ioctl for device\nbash: no job ");
        TerminalOutputParser.Append(t, "control in this shell\n\nuser@h:~$ ");
        Assert.Equal("user@h:~$ ", t.OutputLines[^1]);
        Assert.DoesNotContain(t.OutputLines, l => l.Contains("bash:"));
    }

    [Fact]
    public void Append_RealOutputBeforePrompt_IsKept()
    {
        // Só o ruído conhecido do bash é descartado; qualquer outra saída (inclusive erros do .bashrc) aparece.
        var t = new TerminalInstance("t", new FakeProcessRunner());
        TerminalOutputParser.Append(t, BashNoise + "bash: /x/.bashrc: No such file or directory\nuser@h:~$ ");
        Assert.Contains("bash: /x/.bashrc: No such file or directory", t.OutputLines);
        Assert.Equal("user@h:~$ ", t.OutputLines[^1]);
    }

    [Fact]
    public void Append_CarriageReturn_MakesNextTextOverwriteTheLine()
    {
        // O readline redesenha o prompt a cada tecla com '\r' + prompt + texto: a linha não pode acumular cópias.
        var t = Term();
        TerminalOutputParser.Append(t, "user ❯ \ruser ❯ e\ruser ❯ ec\ruser ❯ ech");
        Assert.Equal(new[] { "user ❯ ech" }, t.OutputLines);
    }

    [Fact]
    public void Append_CarriageReturnAcrossChunks_StillOverwrites()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "prompt ❯ \r");
        TerminalOutputParser.Append(t, "prompt ❯ x");
        Assert.Equal(new[] { "prompt ❯ x" }, t.OutputLines);
    }

    [Fact]
    public void Append_CrLf_IsJustANewLine()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "one\r\ntwo\r\n");
        Assert.Equal(new[] { "one", "two", "" }, t.OutputLines);
    }

    [Fact]
    public void Append_TrailingCarriageReturn_KeepsTheLineUntilMoreTextArrives()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "prompt ❯ \r");
        Assert.Equal(new[] { "prompt ❯ " }, t.OutputLines);
    }

    // Sequências reais do readline (sem terminal) para cada tecla: eco do caractere, '\r', prompt de novo e
    // 'ESC[C' (cursor à direita) uma vez por caractere já digitado. O texto digitado fica porque o prompt só
    // sobrescreve o início da linha.
    private static string Redraw(int typedLength) => "\rP> " + string.Concat(Enumerable.Repeat("\x1b[C", typedLength));

    [Fact]
    public void Append_ReadlineKeystrokes_ShowTypedTextAfterSinglePrompt()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "P> ");
        TerminalOutputParser.Append(t, "e" + Redraw(1));
        TerminalOutputParser.Append(t, "c" + Redraw(2));
        TerminalOutputParser.Append(t, "h" + Redraw(3));
        Assert.Equal(new[] { "P> ech" }, t.OutputLines);
    }

    [Fact]
    public void Append_ReadlineBackspace_RemovesLastTypedChar()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "P> ");
        TerminalOutputParser.Append(t, "e" + Redraw(1));
        TerminalOutputParser.Append(t, "c" + Redraw(2));
        TerminalOutputParser.Append(t, "\b\x1b[K" + Redraw(1));      // Backspace
        Assert.Equal(new[] { "P> e" }, t.OutputLines);
        TerminalOutputParser.Append(t, "x" + Redraw(2));              // digitar de novo continua certo
        Assert.Equal(new[] { "P> ex" }, t.OutputLines);
    }

    [Fact]
    public void Append_ThenEnter_OutputGoesToNextLines()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "P> ");
        TerminalOutputParser.Append(t, "h" + Redraw(1));
        TerminalOutputParser.Append(t, "i" + Redraw(2));
        TerminalOutputParser.Append(t, "\r\nhi\r\n\r\nP> ");
        Assert.Equal(new[] { "P> hi", "hi", "", "P> " }, t.OutputLines);
    }

    [Fact]
    public void Append_CsiCursorBackAndEraseToEnd_EditTheCurrentLine()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "abcdef\x1b[3D\x1b[K");      // volta 3 e apaga até o fim
        Assert.Equal(new[] { "abc" }, t.OutputLines);
        TerminalOutputParser.Append(t, "Z");
        Assert.Equal(new[] { "abcZ" }, t.OutputLines);
    }

    [Fact]
    public void Append_EraseWholeLine_ClearsIt()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "abc\x1b[2Kxy");
        Assert.Equal(new[] { "xy" }, t.OutputLines);
    }

    [Fact]
    public void Append_SingleCharEscapes_DoNotSwallowTheNextLetter()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b=abc\x1b>def\x1b(Bghi");   // ESC = / ESC > / ESC ( B
        Assert.Equal(new[] { "abcdefghi" }, t.OutputLines);
    }

    [Fact]
    public void Append_OscTerminatedBySt_DoesNotSwallowFollowingOutput()
    {
        // OSC 3008 (integração de shell do systemd/Fedora) termina com ESC \, não com BEL.
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b]3008;start=abc;type=shell\x1b\\hello\n\x1b]0;title\x07world");
        Assert.Equal(new[] { "hello", "world" }, t.OutputLines);
    }

    [Fact]
    public void Append_OscStSplitAcrossChunks_IsHandled()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b]3008;start=abc\x1b");
        TerminalOutputParser.Append(t, "\\after");
        Assert.Equal(new[] { "after" }, t.OutputLines);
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

    // ---------- cores ANSI (SGR) ----------

    private static TermStyle StyleAt(TerminalInstance t, int line, int col) => t.StylesFor(line)![col];

    [Fact]
    public void Append_BasicForegroundColor_StylesOnlyTheColoredChars()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b[31mred\x1b[0m plain");
        Assert.Equal(new[] { "red plain" }, t.OutputLines);
        for (int i = 0; i < 3; i++) Assert.Equal(AnsiPalette.Basic(1), StyleAt(t, 0, i).Fg);
        for (int i = 3; i < 9; i++) Assert.Equal(default, StyleAt(t, 0, i));
    }

    [Fact]
    public void Append_TruecolorForegroundAndBackground_AreParsed()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b[48;2;249;226;175;38;2;17;17;27mAB\x1b[0m");
        var st = StyleAt(t, 0, 0);
        Assert.Equal(new SkiaSharp.SKColor(17, 17, 27), st.Fg);
        Assert.Equal(new SkiaSharp.SKColor(249, 226, 175), st.Bg);
        Assert.Equal(st, StyleAt(t, 0, 1));
    }

    [Fact]
    public void Append_Color256_UsesCubeAndGrayscale()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b[38;5;196mA\x1b[38;5;244mB\x1b[38;5;2mC");
        Assert.Equal(new SkiaSharp.SKColor(255, 0, 0), StyleAt(t, 0, 0).Fg);          // 196 = cubo (5,0,0)
        Assert.Equal(new SkiaSharp.SKColor(128, 128, 128), StyleAt(t, 0, 1).Fg);      // 244 = cinza 8+10*12
        Assert.Equal(AnsiPalette.Basic(2), StyleAt(t, 0, 2).Fg);                      // 0-15 = paleta básica
    }

    [Fact]
    public void Append_BrightColorsBoldReverseAndResets()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b[92mA\x1b[1mB\x1b[7mC\x1b[22mD\x1b[27mE\x1b[39mF\x1b[mG");
        Assert.Equal(AnsiPalette.Basic(10), StyleAt(t, 0, 0).Fg);
        Assert.True(StyleAt(t, 0, 1).Bold);
        Assert.True(StyleAt(t, 0, 2).Reverse);
        Assert.False(StyleAt(t, 0, 3).Bold);
        Assert.True(StyleAt(t, 0, 3).Reverse);
        Assert.False(StyleAt(t, 0, 4).Reverse);
        Assert.Null(StyleAt(t, 0, 5).Fg);          // 39 = cor padrão
        Assert.Equal(default, StyleAt(t, 0, 6));   // ESC[m = reset
    }

    [Fact]
    public void Append_StyleSurvivesNewLinesAndChunkBoundaries()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b[3");
        TerminalOutputParser.Append(t, "2mgreen\nstill");
        Assert.Equal(AnsiPalette.Basic(2), StyleAt(t, 0, 0).Fg);
        Assert.Equal(AnsiPalette.Basic(2), StyleAt(t, 1, 0).Fg);
    }

    [Fact]
    public void Append_StylesStayAlignedWithText_ThroughOverwriteBackspaceAndErase()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "abcdef");
        TerminalOutputParser.Append(t, "\r\x1b[31mXY");                 // sobrescreve as 2 primeiras
        Assert.Equal("XYcdef", t.OutputLines[0]);
        Assert.Equal(AnsiPalette.Basic(1), StyleAt(t, 0, 1).Fg);
        Assert.Equal(default, StyleAt(t, 0, 2));
        TerminalOutputParser.Append(t, "\x1b[0m\x1b[C\x1b[K");            // cursor na col 3: apaga dali ao fim
        Assert.Equal("XYc", t.OutputLines[0]);
        Assert.Equal(3, t.StylesFor(0)!.Count);
        TerminalOutputParser.Append(t, "\b");                             // backspace no fim
        Assert.Equal("XY", t.OutputLines[0]);
        Assert.Equal(2, t.StylesFor(0)!.Count);
    }

    [Fact]
    public void ClearOutput_ResetsLinesAndStyles()
    {
        var t = Term();
        TerminalOutputParser.Append(t, "\x1b[31mred\nmore");
        t.ClearOutput();
        Assert.Equal(new[] { "" }, t.OutputLines);
        Assert.Empty(t.StylesFor(0)!);
    }
}
