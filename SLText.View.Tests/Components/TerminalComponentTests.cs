using Silk.NET.Input;
using SkiaSharp;
using SLText.Testing.Fakes;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class TerminalComponentTests : IDisposable
{
    private readonly FakeProcessRunner _runner = new() { EchoInput = false };
    private readonly TerminalComponent _term;

    static TerminalComponentTests()
    {
        // Cada aba de terminal bloqueia 2 threads do pool lendo stdout/stderr; processos de outros testes que
        // nunca são encerrados podem esgotar o pool e atrasar a entrega de saída (ver ACHADOS T1 #5).
        ThreadPool.GetMinThreads(out var worker, out var io);
        ThreadPool.SetMinThreads(Math.Max(worker, 64), io);
    }

    public TerminalComponentTests()
    {
        _term = new TerminalComponent(_runner)
        {
            Bounds = new SKRect(0, 100, 600, 300),
            IsVisible = true,
        };
    }

    public void Dispose() => _term.ShutdownAllTerminals();

    // Terminal ativo novo e isolado ("T" não colide com os títulos "bash (n)").
    private TerminalInstance NewTab(string title = "T") => _term.CreateNewTab(title);

    [Fact]
    public void Constructor_StartsOneShellTab()
    {
        Assert.Single(_runner.StartCalls);
        Assert.Single(_runner.Processes);
    }

    [Fact]
    public void CreateNewTab_ForceNewBash_NumbersTitles()
    {
        var t = _term.CreateNewTab("bash", forceNew: true);
        Assert.Equal("bash (2)", t.Title);
        Assert.Equal(2, _runner.StartCalls.Count);
    }

    [Fact]
    public void CreateNewTab_BashUsesWorkingDirectoryFolderName()
    {
        _term.SetWorkingDirectory("/home/x/proj");
        var t = _term.CreateNewTab("bash", forceNew: true);
        Assert.Equal("proj (1)", t.Title);
        Assert.Equal("/home/x/proj", _runner.StartCalls[^1].WorkingDirectory);
    }

    [Fact]
    public void CreateNewTab_SameTitleWithoutForce_ReusesAndRestarts()
    {
        var a = NewTab("Run");
        var first = _runner.Last!;
        var b = NewTab("Run");
        Assert.Same(a, b);
        Assert.Equal(3, _runner.StartCalls.Count); // shell inicial + Run + restart
        Assert.True(first.Killed);
        Assert.Equal(new[] { "" }, b.OutputLines);
    }

    [Fact]
    public void Typing_InsertsAndSendsEachCharToProcess()
    {
        var t = NewTab();
        _term.HandleKeyDown("l");
        _term.HandleKeyDown("s");
        Assert.Equal("ls", t.CurrentInput);
        Assert.Equal(new[] { "l", "s" }, _runner.Last!.Written);
    }

    [Fact]
    public void Backspace_RemovesAndSendsDel_OnlyWhenThereIsInput()
    {
        var t = NewTab();
        _term.HandleKeyDown("Backspace");
        Assert.Empty(_runner.Last!.Written);
        _term.HandleKeyDown("a");
        _term.HandleKeyDown("Backspace");
        Assert.Equal("", t.CurrentInput);
        Assert.Equal(new[] { "a", "\x7f" }, _runner.Last!.Written);
    }

    [Fact]
    public void MultiCharToken_IsIgnored()
    {
        var t = NewTab();
        _term.HandleKeyDown("Tab");
        Assert.Equal("", t.CurrentInput);
        Assert.Empty(_runner.Last!.Written);
    }

    [Fact]
    public void Enter_AddsToHistory_ClearsInput_AndSendsNewline()
    {
        var t = NewTab();
        _term.HandleKeyDown("l"); _term.HandleKeyDown("s");
        _term.HandleKeyDown("\n");
        Assert.Equal(new[] { "ls" }, t.CommandHistory);
        Assert.Equal("", t.CurrentInput);
        Assert.Equal(-1, t.HistoryIndex);
        Assert.Equal("\n", _runner.Last!.Written[^1]);
    }

    [Fact]
    public void Enter_BlankInput_NotAddedToHistory()
    {
        var t = NewTab();
        _term.HandleKeyDown(" ");
        _term.HandleKeyDown("\r");
        Assert.Empty(t.CommandHistory);
    }

    [Fact]
    public void Enter_ClearCommand_WipesOutput_AndSkipsHistory()
    {
        var t = NewTab();
        t.OutputLines.Add("old");
        foreach (var c in "CLEAR") _term.HandleKeyDown(c.ToString());
        _term.HandleKeyDown("\n");
        Assert.Equal(new[] { "" }, t.OutputLines);
        Assert.Empty(t.CommandHistory);
        Assert.Equal("", t.CurrentInput);
    }

    private TerminalInstance WithHistory(params string[] cmds)
    {
        var t = NewTab();
        foreach (var cmd in cmds)
        {
            foreach (var c in cmd) _term.HandleKeyDown(c.ToString());
            _term.HandleKeyDown("\n");
        }
        return t;
    }

    [Fact]
    public void History_UpWalksBackAndStopsAtOldest()
    {
        var t = WithHistory("ls", "pwd");
        _term.HandleSpecialKey(Key.Up);
        Assert.Equal("pwd", t.CurrentInput);
        _term.HandleSpecialKey(Key.Up);
        Assert.Equal("ls", t.CurrentInput);
        _term.HandleSpecialKey(Key.Up);
        Assert.Equal("ls", t.CurrentInput);
    }

    [Fact]
    public void History_DownWalksForwardAndEndsEmpty()
    {
        var t = WithHistory("ls", "pwd");
        _term.HandleSpecialKey(Key.Up);
        _term.HandleSpecialKey(Key.Up);
        _term.HandleSpecialKey(Key.Down);
        Assert.Equal("pwd", t.CurrentInput);
        _term.HandleSpecialKey(Key.Down);
        Assert.Equal("", t.CurrentInput);
        Assert.Equal(-1, t.HistoryIndex);
        _term.HandleSpecialKey(Key.Down);
        Assert.Equal("", t.CurrentInput);
    }

    [Fact]
    public void History_Up_ReplacesPartialInputAndSendsErasure()
    {
        var t = WithHistory("ls");
        _term.HandleKeyDown("x");
        _term.HandleSpecialKey(Key.Up);
        Assert.Equal("ls", t.CurrentInput);
        var written = _runner.Last!.Written;
        Assert.Contains("\x7f", written);
    }

    [Fact]
    public void History_EmptyHistory_UpDoesNothing()
    {
        var t = NewTab();
        _term.HandleSpecialKey(Key.Up);
        Assert.Equal("", t.CurrentInput);
    }

    [Fact]
    public void Interrupt_SendsCtrlC_ToActiveTerminalOnly()
    {
        var shell = _runner.Processes[0];
        NewTab();
        _term.InterruptActiveTerminal();
        Assert.Equal("\x03", _runner.Last!.Written[^1]);
        Assert.DoesNotContain("\x03", shell.Written);
    }

    [Fact]
    public void Output_FromProcess_ArrivesAsLines()
    {
        var t = NewTab();
        _runner.Last!.EmitOutput("$ hello\nworld");
        Assert.True(RenderHarness.WaitFor(() => { lock (t.OutputLines) return t.OutputLines.Contains("$ hello"); }));
        Assert.True(RenderHarness.WaitFor(() => { lock (t.OutputLines) return t.OutputLines.Contains("world"); }));
    }

    [Fact]
    public void CloseTab_StopsProcess_AndSelectsNeighbour()
    {
        var shell = _runner.Processes[0];
        NewTab("A");
        var a = _runner.Last!;
        _term.CloseTab(1);
        Assert.Contains("exit\n", a.Written);
        Assert.True(a.Killed);
        Assert.False(shell.Killed);
        // aba ativa voltou para o shell inicial
        _term.HandleKeyDown("z");
        Assert.Equal("z", shell.Written[^1]);
    }

    [Fact]
    public void CloseTab_OutOfRange_IsIgnored()
    {
        _term.CloseTab(5);
        _term.CloseTab(-1);
        Assert.True(_term.IsVisible);
    }

    [Fact]
    public void CloseTab_Last_HidesTerminal_AndInterruptIsSafe()
    {
        _term.CloseTab(0);
        Assert.False(_term.IsVisible);
        _term.InterruptActiveTerminal();
        using var bmp = RenderHarness.Draw(600, 400, _term.Render);
        Assert.False(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void KeyDown_WithNoTabs_Throws_Characterization()
    {
        // Caracterização (ACHADOS T1 #2): sem abas, ActiveTerminal indexa lista vazia.
        _term.CloseTab(0);
        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => _term.HandleKeyDown("a"));
    }

    [Fact]
    public void ShutdownAllTerminals_KillsEveryProcess()
    {
        NewTab();
        _term.ShutdownAllTerminals();
        Assert.All(_runner.Processes, p => Assert.True(p.Killed));
    }

    [Fact]
    public void OnMouseDown_TabBody_SelectsTab()
    {
        NewTab("B");
        var first = _runner.Processes[0];
        _term.OnMouseDown(10, 100 + 20); // aba 0 (y abaixo da zona de resize de 15 px)
        _term.HandleKeyDown("q");
        Assert.Equal("q", first.Written[^1]);
    }

    [Fact]
    public void OnMouseDown_CloseZone_ClosesTab()
    {
        NewTab("B");
        _term.OnMouseDown(140 + 1 + 120, 100 + 20); // zona do "×" da aba 1
        Assert.True(_runner.Processes[1].Killed);
        Assert.False(_runner.Processes[0].Killed);
    }

    [Fact]
    public void OnMouseDown_PlusButton_CreatesTab()
    {
        _term.OnMouseDown(1 * 141 + 10, 100 + 20);
        Assert.Equal(2, _runner.StartCalls.Count);
    }

    [Fact]
    public void Resize_DragOnTopBorder_ChangesHeightWithinLimits()
    {
        _term.OnMouseDown(300, 100 + 3);
        Assert.True(_term.IsResizing);
        _term.OnMouseMove(300, 100 - 47, 800); // 50 px para cima
        Assert.Equal(250, _term.Height);
        _term.OnMouseMove(300, -5000, 800);
        Assert.Equal(600, _term.Height);       // windowHeight - 200
        _term.OnMouseMove(300, 5000, 800);
        Assert.Equal(100, _term.Height);       // mínimo
        _term.OnMouseUp();
        Assert.False(_term.IsResizing);
    }

    [Fact]
    public void OnMouseDown_FirstFifteenPixelsOfTabBar_StartsResizeInsteadOfTabClick()
    {
        // Caracterização: a zona de resize (|y - top| < 15) engole cliques nas abas (ACHADOS T1 #3).
        _term.OnMouseDown(10, 100 + 10);
        Assert.True(_term.IsResizing);
    }

    [Fact]
    public void ApplyScroll_ClampsToOutput()
    {
        var t = NewTab();
        _term.ApplyScroll(500);
        Assert.Equal(0, t.ScrollY);
        for (int i = 0; i < 100; i++) t.OutputLines.Add("line " + i);
        _term.ApplyScroll(100000);
        float expected = (100 * (13 + 5) + 20) - (200 - 35);
        Assert.Equal(expected, t.ScrollY);
        _term.ApplyScroll(-100000);
        Assert.Equal(0, t.ScrollY);
    }

    [Fact]
    public void Update_BlinksCursor_ChangingPixels()
    {
        NewTab().OutputLines.Add("x");
        using var a = RenderHarness.Draw(600, 400, _term.Render);
        _term.Update(0.6);
        using var b = RenderHarness.Draw(600, 400, _term.Render);
        Assert.False(RenderHarness.SamePixels(a, b));
    }

    [Fact]
    public void Render_Hidden_DrawsNothing()
    {
        _term.IsVisible = false;
        using var bmp = RenderHarness.Draw(600, 400, _term.Render);
        Assert.False(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_WithColoredOutputAndScrollbar_DoesNotThrow()
    {
        var t = NewTab();
        lock (t.OutputLines)
        {
            t.OutputLines.Add("user@host:~$ ls");
            t.OutputLines.Add("ERROR failed WARN INFO http://x.y /path task");
            for (int i = 0; i < 60; i++) t.OutputLines.Add("line " + i);
        }
        using var bmp = RenderHarness.Draw(600, 400, _term.Render);
        Assert.True(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        _term.ApplyTheme(EditorTheme.Dark);
        using var dark = RenderHarness.Draw(600, 400, _term.Render);
        _term.ApplyTheme(EditorTheme.Light);
        using var light = RenderHarness.Draw(600, 400, _term.Render);
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}

public class TerminalInstanceTests
{
    [Fact]
    public void NewInstance_HasDefaults()
    {
        var t = new TerminalInstance("x", new FakeProcessRunner());
        Assert.Equal("x", t.Title);
        Assert.Equal(-1, t.HistoryIndex);
        Assert.Equal("", t.CurrentInput);
        Assert.Empty(t.CommandHistory);
        Assert.Empty(t.OutputLines);
    }

    [Fact]
    public void CurrentInput_IsBackedByInputField()
    {
        var t = new TerminalInstance("x", new FakeProcessRunner());
        t.CurrentInput = "abc";
        Assert.Equal("abc", t.Input.Text);
        t.Input.Insert("d");
        Assert.Equal("abcd", t.CurrentInput);
    }
}
