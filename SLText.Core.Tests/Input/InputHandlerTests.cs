using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Input;
using SLText.Core.Interfaces;
using SLText.Testing.Builders;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Input;

/// <summary>Caracterizacao do InputHandler atual (tabela de atalhos, auto-pairing, undo agrupado, zoom).</summary>
public sealed class InputHandlerTests
{
    private const string _dir = "/proj";

    private sealed class Zoom : IZoomable { public float FontSize { get; set; } = 30f; }

    private sealed class Harness
    {
        public DocumentManager Docs = new();
        public TextBuffer Buffer => Docs.Active.Buffer;
        public CursorManager Cursor => Docs.Active.Cursor;
        public UndoManager Undo => Docs.Active.Undo;
        public FakeDialogService Dialog = new();
        public FakeFileSystem Fs = new FakeFileSystem().AddDirectory(_dir);
        public FakeClipboard Clip = new();
        public InputHandler Input = null!;
        public List<(string? Path, bool IsOpening)> FileActions = new();
        public int SearchCalls;
        public List<string> Events = new();
        public List<float> Zooms = new();
        public List<(float X, float Y)> Scrolls = new();

        public Harness(string text)
        {
            Docs.Add(new EditorDocument(TextBufferBuilder.With(text)));
            Input = new InputHandler(Docs, Dialog, Fs, Clip,
                (p, o) => FileActions.Add((p, o)), () => SearchCalls++);
            RegisterViewCommands();
            Input.Zoom.ZoomRequested += Zooms.Add;
            Input.Zoom.ScrollRequested += (x, y) => Scrolls.Add((x, y));
        }

        /// <summary>Reproduz o registro que a View faz (o Core não conhece explorer/terminal/tema).</summary>
        private void RegisterViewCommands()
        {
            void Reg(string cat, string name, string chord, string ev, bool palette = true) =>
                Input.Commands.Register(new EditorCommand(cat, name, () => Events.Add(ev), KeyChord.Parse(chord), palette));
            Reg("File", "Open Folder", "Ctrl+Shift+O", "openfolder");
            Reg("View", "Toggle Explorer", "Ctrl+B", "explorer");
            Reg("View", "Toggle Terminal", "Ctrl+Shift+T", "terminal");
            Reg("View", "Toggle Light/Dark Theme", "Ctrl+T", "theme");
            Reg("Search", "Focus Explorer Search", "Ctrl+Shift+F", "explorersearch");
            Reg("Tabs", "Close Tab", "Ctrl+W", "close");
            Reg("Tabs", "Next Tab", "Ctrl+Tab", "next");
            Reg("Tabs", "Previous Tab", "Ctrl+Shift+Tab", "prev");
            Reg("Terminal", "Interrupt Terminal", "Ctrl+Shift+C", "interrupt", palette: false);
            Reg("Run", "Run Configuration", "F5", "run");
            Reg("Run", "Select Run Template...", "Ctrl+F5", "runselect");
            Reg("Run", "Stop Execution", "Ctrl+Shift+F5", "stop");
        }

        public void Type(string s) { foreach (var c in s) Input.HandleTextInput(c); }
        public void Key(string key, bool ctrl = false, bool shift = false) => Input.HandleShortcut(ctrl, shift, key);
        public string Text => Buffer.GetAllText().Replace(Environment.NewLine, "\n");
    }

    // ---------- digitação, auto-pairing ----------

    [Fact]
    public void TextInput_InsertsCharAndAdvancesCursor()
    {
        var h = new Harness("");
        h.Type("ab");
        Assert.Equal("ab", h.Text);
        Assert.Equal(2, h.Cursor.Column);
    }

    [Theory]
    [InlineData('(', "()")]
    [InlineData('[', "[]")]
    [InlineData('{', "{}")]
    [InlineData('"', "\"\"")]
    [InlineData('\'', "''")]
    public void AutoPairing_InsertsClosingAndPlacesCursorBetween(char open, string expected)
    {
        var h = new Harness("");
        h.Input.HandleTextInput(open);
        Assert.Equal(expected, h.Text);
        Assert.Equal(1, h.Cursor.Column);
    }

    [Theory]
    [InlineData(')')]
    [InlineData(']')]
    [InlineData('}')]
    public void TypingClosingChar_SkipsOverExistingClosing(char close)
    {
        var h = new Harness("");
        h.Type(close == ')' ? "(" : close == ']' ? "[" : "{");
        h.Input.HandleTextInput(close);
        Assert.Equal(2, h.Text.Length);
        Assert.Equal(2, h.Cursor.Column);
    }

    [Fact]
    public void TypingClosingQuote_SkipsOver()
    {
        var h = new Harness("");
        h.Type("\"ab\"");
        Assert.Equal("\"ab\"", h.Text);
    }

    [Fact]
    public void Quote_AfterWordChar_IsNotPaired()
    {
        var h = new Harness("");
        h.Type("don'");
        Assert.Equal("don'", h.Text);
    }

    [Fact]
    public void ClosingChar_WhenNextCharDiffers_IsInserted()
    {
        var h = new Harness("");
        h.Type(")");
        Assert.Equal(")", h.Text);
    }

    [Fact]
    public void PaletteUndoRedo_FinalizePendingTyping()
    {
        var h = new Harness("");
        h.Type("abc");
        h.Input.Commands.PaletteCommands.Single(c => c.Name == "Undo").Action();
        Assert.Equal("", h.Text);
        h.Input.Commands.PaletteCommands.Single(c => c.Name == "Redo").Action();
        Assert.Equal("abc", h.Text);
    }

    [Fact]
    public void TextInput_WithSelection_ReplacesSelection()
    {
        var h = new Harness("abc");
        h.Cursor.SetSelection(0, 0, 0, 3);
        h.Input.HandleTextInput('x');
        Assert.Equal("x", h.Text);
    }

    [Fact]
    public void Typing_IsGroupedIntoSingleUndo_OnNonTypingShortcut()
    {
        var h = new Harness("");
        h.Type("hello");
        Assert.Equal(0, h.Undo.HistoryCount);  // ainda nao finalizado
        h.Key("Z", ctrl: true);                // finaliza e desfaz o grupo
        Assert.Equal("", h.Text);
        h.Key("Y", ctrl: true);
        Assert.Equal("hello", h.Text);
    }

    [Fact]
    public void ResetTypingState_CommitsGroupToHistory()
    {
        var h = new Harness("");
        h.Type("abc");
        h.Input.ResetTypingState();
        Assert.Equal(1, h.Undo.HistoryCount);
        h.Input.ResetTypingState(); // idempotente
        Assert.Equal(1, h.Undo.HistoryCount);
    }

    [Fact]
    public void PlainPrintableKey_WithoutCtrl_IsIgnoredByHandleShortcut()
    {
        var h = new Harness("");
        h.Key("a");
        Assert.Equal("", h.Text);
        Assert.Equal(0, h.Undo.HistoryCount);
    }

    // ---------- teclas especiais (undoable) ----------

    [Fact]
    public void Enter_BreaksLineKeepingIndent_AndIsUndoable()
    {
        var h = new Harness("    ab");
        h.Cursor.SetPosition(0, 6);
        h.Key("Enter");
        Assert.Equal("    ab\n    ", h.Text);
        h.Key("Z", ctrl: true);
        Assert.Equal("    ab", h.Text);
    }

    [Fact]
    public void Tab_InsertsFourSpaces()
    {
        var h = new Harness("");
        h.Key("Tab");
        Assert.Equal("    ", h.Text);
    }

    [Fact]
    public void Backspace_DeletesCharBeforeCursor()
    {
        var h = new Harness("abc");
        h.Cursor.SetPosition(0, 3);
        h.Key("Backspace");
        Assert.Equal("ab", h.Text);
    }

    [Fact]
    public void Delete_DeletesCharAfterCursor()
    {
        var h = new Harness("abc");
        h.Key("Delete");
        Assert.Equal("bc", h.Text);
    }

    [Fact]
    public void CtrlBackspace_DeletesWordLeft()
    {
        var h = new Harness("foo bar");
        h.Cursor.SetPosition(0, 7);
        h.Key("Backspace", ctrl: true);
        Assert.Equal("foo ", h.Text);
    }

    [Fact]
    public void Backspace_WithSelection_DeletesOnlySelection()
    {
        var h = new Harness("abcdef");
        h.Cursor.SetSelection(0, 1, 0, 4);
        h.Key("Backspace");
        Assert.Equal("aef", h.Text);
    }

    [Fact]
    public void Enter_WithSelection_DeletesSelectionThenBreaksLine()
    {
        var h = new Harness("abcdef");
        h.Cursor.SetSelection(0, 1, 0, 4);
        h.Key("Enter");
        Assert.Equal("a\nef", h.Text);
    }

    [Fact]
    public void CtrlShiftK_DeletesLine()
    {
        var h = new Harness("a\nb\nc");
        h.Cursor.SetPosition(1, 0);
        h.Key("K", ctrl: true, shift: true);
        Assert.Equal("a\nc", h.Text);
    }

    [Fact]
    public void CtrlD_DuplicatesLine()
    {
        var h = new Harness("a\nb");
        h.Key("D", ctrl: true);
        Assert.Equal("a\na\nb", h.Text);
    }

    [Fact]
    public void CtrlShiftDown_MovesLineDown_CtrlShiftUp_MovesBack()
    {
        var h = new Harness("a\nb\nc");
        h.Key("DownArrow", ctrl: true, shift: true);
        Assert.Equal("b\na\nc", h.Text);
        h.Key("UpArrow", ctrl: true, shift: true);
        Assert.Equal("a\nb\nc", h.Text);
    }

    // ---------- movimento / seleção ----------

    [Fact]
    public void Arrows_MoveCursor()
    {
        var h = new Harness("ab\ncd");
        h.Key("RightArrow"); Assert.Equal((0, 1), (h.Cursor.Line, h.Cursor.Column));
        h.Key("DownArrow"); Assert.Equal((1, 1), (h.Cursor.Line, h.Cursor.Column));
        h.Key("LeftArrow"); Assert.Equal((1, 0), (h.Cursor.Line, h.Cursor.Column));
        h.Key("UpArrow"); Assert.Equal((0, 0), (h.Cursor.Line, h.Cursor.Column));
    }

    [Fact]
    public void ShiftArrows_ExtendSelection()
    {
        var h = new Harness("abc");
        h.Key("RightArrow", shift: true);
        h.Key("RightArrow", shift: true);
        Assert.True(h.Cursor.HasSelection);
        Assert.Equal((0, 0, 0, 2), h.Cursor.GetSelectionRange());
    }

    [Fact]
    public void PlainArrow_ClearsSelection()
    {
        var h = new Harness("abc");
        h.Key("RightArrow", shift: true);
        h.Key("RightArrow");
        Assert.False(h.Cursor.HasSelection);
    }

    [Fact]
    public void CtrlRightLeft_MovesByWord()
    {
        var h = new Harness("foo bar baz");
        h.Key("RightArrow", ctrl: true);
        var afterFirst = h.Cursor.Column;
        Assert.InRange(afterFirst, 3, 4);
        h.Key("RightArrow", ctrl: true);
        Assert.True(h.Cursor.Column > afterFirst);
        var afterSecond = h.Cursor.Column;
        h.Key("LeftArrow", ctrl: true);
        Assert.True(h.Cursor.Column < afterSecond);
    }

    [Fact]
    public void CtrlShiftRight_SelectsWord()
    {
        var h = new Harness("foo bar");
        h.Key("RightArrow", ctrl: true, shift: true);
        Assert.True(h.Cursor.HasSelection);
        Assert.Equal(0, h.Cursor.SelectionAnchorColumn);
        Assert.True(h.Cursor.Column >= 3);
    }

    [Fact]
    public void CtrlDownUp_MovesCursorFourLines()
    {
        var h = new Harness(string.Join("\n", Enumerable.Range(0, 10).Select(i => "l" + i)));
        h.Key("DownArrow", ctrl: true);
        Assert.Equal(4, h.Cursor.Line);
        h.Key("DownArrow", ctrl: true);
        Assert.Equal(8, h.Cursor.Line);
        h.Key("UpArrow", ctrl: true);
        Assert.Equal(4, h.Cursor.Line);
    }

    [Fact]
    public void CtrlL_SelectsLine()
    {
        var h = new Harness("abc\ndef");
        h.Key("L", ctrl: true);
        Assert.True(h.Cursor.HasSelection);
        var r = h.Cursor.GetSelectionRange()!.Value;
        Assert.Equal(0, r.startLine);
    }

    [Fact]
    public void CtrlA_SelectsAll()
    {
        var h = new Harness("ab\ncd");
        h.Key("A", ctrl: true);
        Assert.Equal((0, 0, 1, 2), h.Cursor.GetSelectionRange());
    }

    // ---------- undo / redo ----------

    [Fact]
    public void CtrlZ_CtrlY_UndoRedoCommand()
    {
        var h = new Harness("abc");
        h.Key("Delete");
        Assert.Equal("bc", h.Text);
        h.Key("Z", ctrl: true);
        Assert.Equal("abc", h.Text);
        h.Key("Y", ctrl: true);
        Assert.Equal("bc", h.Text);
    }

    // ---------- copy / cut / paste ----------

    [Fact]
    public void Paste_InsertsTextAtCursor_AndIsUndoable()
    {
        var h = new Harness("ab");
        h.Cursor.SetPosition(0, 1);
        h.Input.HandlePaste("XY");
        Assert.Equal("aXYb", h.Text);
        h.Key("Z", ctrl: true);
        Assert.Equal("ab", h.Text);
    }

    [Fact]
    public void Paste_MultiLine_SplitsLines()
    {
        var h = new Harness("");
        h.Input.HandlePaste("a\nb");
        Assert.Equal(2, h.Buffer.LineCount);
    }

    [Fact]
    public void Paste_WithSelection_ReplacesSelection()
    {
        var h = new Harness("abcd");
        h.Cursor.SetSelection(0, 1, 0, 3);
        h.Input.HandlePaste("Z");
        Assert.Equal("aZd", h.Text);
    }

    [Fact]
    public void Copy_WithoutSelection_DoesNothing()
    {
        var h = new Harness("abc");
        Assert.Null(Record.Exception(() => h.Input.HandleCopy()));
        Assert.Equal("abc", h.Text);
    }

    [Fact]
    public void Copy_WithSelection_LeavesBufferUntouched_AndNeverThrows()
    {
        // Falha do clipboard (ex.: sem xclip/wl-copy no Linux) e engolida (catch vazio).
        var h = new Harness("abc\ndef");
        h.Clip.SetFailure = new InvalidOperationException("sem clipboard");
        h.Cursor.SetSelection(0, 1, 1, 2);
        Assert.Null(Record.Exception(() => h.Input.HandleCopy()));
        Assert.Equal("abc\ndef", h.Text);
        Assert.True(h.Cursor.HasSelection);
    }

    [Fact]
    public void Copy_WithSelection_PutsSelectedTextOnClipboard()
    {
        var h = new Harness("abcdef");
        h.Cursor.SetSelection(0, 1, 0, 4);
        h.Input.HandleCopy();
        Assert.Equal("bcd", h.Clip.Text);
        Assert.Equal("abcdef", h.Text);
    }

    [Fact]
    public void Copy_MultiLineSelection_JoinsWithNewLine()
    {
        var h = new Harness("abc\ndef");
        h.Cursor.SetSelection(0, 1, 1, 2);
        h.Input.HandleCopy();
        Assert.Equal("bc" + Environment.NewLine + "de", h.Clip.Text);
    }

    [Fact]
    public void Cut_Then_PasteViaPalette_RoundtripsThroughClipboard()
    {
        var h = new Harness("abcdef");
        h.Cursor.SetSelection(0, 1, 0, 4);
        h.Key("X", ctrl: true);
        Assert.Equal("bcd", h.Clip.Text);
        Assert.Equal("aef", h.Text);

        h.Cursor.SetPosition(0, 3);
        h.Input.Commands.PaletteCommands.Single(c => c.Name == "Paste").Action();
        Assert.Equal("aefbcd", h.Text);
    }

    [Fact]
    public void PasteCommand_WithEmptyOrNullClipboard_DoesNothing()
    {
        var h = new Harness("ab");
        var paste = h.Input.Commands.PaletteCommands.Single(c => c.Name == "Paste");
        h.Clip.Text = null;
        paste.Action();
        h.Clip.Text = "";
        paste.Action();
        Assert.Equal("ab", h.Text);
    }

    [Fact]
    public void Cut_WithSelection_RemovesSelectedText()
    {
        var h = new Harness("abcdef");
        h.Cursor.SetSelection(0, 1, 0, 4);
        h.Key("X", ctrl: true);
        Assert.Equal("aef", h.Text);
        h.Key("Z", ctrl: true);
        Assert.Equal("abcdef", h.Text);
    }

    [Fact]
    public void Cut_WithoutSelection_DeletesCurrentLine()
    {
        var h = new Harness("a\nb");
        h.Input.HandleCut();
        Assert.Equal("b", h.Text);
    }

    // ---------- comandos de arquivo ----------

    [Fact]
    public void CtrlS_WithoutPath_AsksSaveDialog_AndNotifiesFileAction()
    {
        var path = _dir + "/s.txt";
        var h = new Harness("conteudo");
        h.Dialog.EnqueueSaveFile(path);
        h.Key("S", ctrl: true);

        Assert.Equal("conteudo", h.Fs.ReadAllText(path));
        Assert.Equal(new[] { ((string?)path, false) }, h.FileActions);
    }

    [Fact]
    public void CtrlS_WithDocumentPath_SavesWithoutDialog()
    {
        var path = _dir + "/t.txt";
        var h = new Harness("x");
        h.Docs.Active.FilePath = path;
        h.Key("S", ctrl: true);

        Assert.Empty(h.Dialog.SaveFileCalls);
        Assert.True(h.Fs.FileExists(path));
    }

    [Fact]
    public void CtrlO_OpensDialogAndNotifiesWithIsOpening()
    {
        var h = new Harness("");
        h.Dialog.EnqueueOpenFile("/x/y.cs");
        h.Key("O", ctrl: true);
        Assert.Equal(new[] { ((string?)"/x/y.cs", true) }, h.FileActions);
    }

    [Fact]
    public void CtrlO_UsesLastDirectory()
    {
        var h = new Harness("");
        h.Input.UpdateLastDirectory("/proj/sub/file.cs");
        h.Key("O", ctrl: true);
        Assert.Equal("/proj/sub", h.Dialog.OpenFileCalls[0].DefaultDirectory);
        Assert.Equal("/proj/sub", h.Input.GetLastDirectory());
    }

    [Fact]
    public void UpdateLastDirectory_IgnoresEmptyAndRootlessPaths()
    {
        var h = new Harness("");
        var before = h.Input.GetLastDirectory();
        h.Input.UpdateLastDirectory("");
        h.Input.UpdateLastDirectory("file.txt"); // GetDirectoryName == "" => ignorado
        Assert.Equal(before, h.Input.GetLastDirectory());
    }

    [Fact]
    public void CtrlN_NotifiesNewFile()
    {
        var h = new Harness("");
        h.Key("N", ctrl: true);
        Assert.Equal(new[] { ((string?)null, true) }, h.FileActions);
    }

    [Fact]
    public void CtrlF_TriggersSearch()
    {
        var h = new Harness("");
        h.Key("F", ctrl: true);
        Assert.Equal(1, h.SearchCalls);
    }

    // ---------- atalhos que viram eventos ----------

    public static IEnumerable<object[]> EventShortcuts => new[]
    {
        new object[] { "O", true, true, "openfolder" },
        new object[] { "F", true, true, "explorersearch" },
        new object[] { "W", true, false, "close" },
        new object[] { "Tab", true, false, "next" },
        new object[] { "Tab", true, true, "prev" },
        new object[] { "B", true, false, "explorer" },
        new object[] { "T", true, false, "theme" },
        new object[] { "T", true, true, "terminal" },
        new object[] { "C", true, true, "interrupt" },
        new object[] { "F5", false, false, "run" },
        new object[] { "F5", true, false, "runselect" },
        new object[] { "F5", true, true, "stop" },
    };

    [Theory]
    [MemberData(nameof(EventShortcuts))]
    public void Shortcut_RaisesExpectedEvent(string key, bool ctrl, bool shift, string expected)
    {
        var h = new Harness("");
        h.Key(key, ctrl, shift);
        Assert.Equal(new[] { expected }, h.Events);
    }

    [Fact]
    public void Shortcuts_FinalizePendingTyping()
    {
        var h = new Harness("");
        h.Type("ab");
        h.Key("B", ctrl: true);
        Assert.Equal(1, h.Undo.HistoryCount);
    }

    // ---------- zoom / scroll ----------

    [Fact]
    public void CtrlScroll_RaisesZoomInOut()
    {
        var h = new Harness("");
        h.Input.HandleMouseScroll(3, ctrl: true, shift: false);
        h.Input.HandleMouseScroll(-1, ctrl: true, shift: false);
        Assert.Equal(new[] { 1f, -1f }, h.Zooms);
        Assert.Empty(h.Scrolls);
    }

    [Fact]
    public void Scroll_Vertical_Speed60()
    {
        var h = new Harness("");
        h.Input.HandleMouseScroll(2, ctrl: false, shift: false);
        Assert.Equal(new[] { (0f, 120f) }, h.Scrolls);
    }

    [Fact]
    public void ShiftScroll_IsHorizontal()
    {
        var h = new Harness("");
        h.Input.HandleMouseScroll(-1, ctrl: false, shift: true);
        Assert.Equal(new[] { (-60f, 0f) }, h.Scrolls);
    }

    [Fact]
    public void Ctrl0_WithoutAddEditorShortcuts_DoesNothing()
    {
        var h = new Harness("");
        h.Key("0", ctrl: true);
        Assert.Empty(h.Zooms);
    }

    [Fact]
    public void Ctrl0_AfterAddEditorShortcuts_ResetsFontTo16()
    {
        var h = new Harness("");
        var z = new Zoom();
        h.Input.AddEditorShortcuts(z);
        h.Key("0", ctrl: true);
        Assert.Equal(16f, z.FontSize);
    }

    // ---------- troca de aba / paleta ----------

    [Fact]
    public void SwitchingDocument_FinalizesTypingIntoOldDocumentUndo_AndTargetsNewOne()
    {
        var h = new Harness("");
        var first = h.Docs.Active;
        h.Type("a");
        var second = new EditorDocument(TextBufferBuilder.With("zz"));
        h.Docs.Add(second);
        h.Input.FinalizeTypingState();
        Assert.Equal(1, first.Undo.HistoryCount);
        Assert.Equal(0, second.Undo.HistoryCount);

        h.Key("Delete");
        Assert.Equal("z", second.Buffer.GetAllText());
        Assert.Equal("a", first.Buffer.GetAllText());
    }

    [Fact]
    public void TypingAfterSwitch_WithoutExplicitFinalize_StillCommitsToOldDocument()
    {
        var h = new Harness("");
        var first = h.Docs.Active;
        h.Type("a");
        h.Docs.Add(new EditorDocument());
        h.Type("b");
        Assert.Equal(1, first.Undo.HistoryCount);
        Assert.Equal("a", first.Buffer.GetAllText());
        Assert.Equal("b", h.Buffer.GetAllText());
    }

    [Fact]
    public void CtrlZ_InOneTab_DoesNotUndoTheOtherTab()
    {
        // P6 corrigido: cada aba tem o seu UndoManager (substitui o teste de caracterização
        // UndoManager_IsSharedAcrossTabs_UndoAffectsWrongBuffer, que fixava o bug).
        var h = new Harness("abc");
        var tab1 = h.Docs.Active;
        h.Key("Delete");                       // aba 1: "bc"
        var tab2 = new EditorDocument(TextBufferBuilder.With("zz"));
        h.Docs.Add(tab2);

        h.Key("Z", ctrl: true);                // aba 2 não tem histórico: nada acontece
        Assert.Equal("zz", tab2.Buffer.GetAllText());
        Assert.Equal("bc", tab1.Buffer.GetAllText());

        h.Key("Delete");                       // aba 2: "z"
        h.Docs.Select(0);
        h.Key("Z", ctrl: true);                // desfaz só a aba 1
        Assert.Equal("abc", tab1.Buffer.GetAllText());
        Assert.Equal("z", tab2.Buffer.GetAllText());

        h.Docs.Select(1);
        h.Key("Z", ctrl: true);
        Assert.Equal("zz", tab2.Buffer.GetAllText());
        h.Key("Y", ctrl: true);                // redo também é por aba
        Assert.Equal("z", tab2.Buffer.GetAllText());
        Assert.Equal("abc", tab1.Buffer.GetAllText());
    }

    [Fact]
    public void EnterCommand_UsesActiveDocumentPath()
    {
        var h = new Harness("");
        h.Docs.Active.FilePath = "/p/a.cs";
        h.Type("if (x)");
        h.Key("Enter");
        h.Docs.Add(new EditorDocument(filePath: "/p/b.txt"));
        h.Type("  y");
        h.Key("Enter");
        Assert.Equal("  y\n  ", h.Text);  // .txt: sem estratégia de chaves, mantém a indentação
    }

    [Fact]
    public void GetRegisteredCommands_ListsAllPaletteEntriesWithShortcuts()
    {
        var cmds = new Harness("").Input.Commands.PaletteCommands;
        var names = cmds.Select(c => c.FullName).ToList();

        Assert.Equal(names.Count, names.Distinct().Count());
        foreach (var expected in new[]
        {
            "File: New File", "File: Open File", "File: Open Folder", "File: Save", "File: Save As",
            "Edit: Undo", "Edit: Redo", "Edit: Copy", "Edit: Cut", "Edit: Paste",
            "Edit: Duplicate Line", "Edit: Delete Line",
            "View: Toggle Explorer", "View: Zoom In", "View: Zoom Out", "View: Reset Zoom",
            "View: Toggle Terminal", "View: Toggle Light/Dark Theme",
            "Search: Find in File", "Search: Focus Explorer Search",
            "Tabs: Close Tab", "Tabs: Next Tab", "Tabs: Previous Tab",
            "Selection: Select All", "Selection: Select Line",
            "Run: Run Configuration", "Run: Select Run Template...", "Run: Stop Execution",
        })
            Assert.Contains(expected, names);
        Assert.Equal(28, cmds.Count);
        Assert.Equal("Ctrl+Shift+K", cmds.Single(c => c.Name == "Delete Line").Shortcut);
        Assert.All(cmds, c => Assert.False(string.IsNullOrEmpty(c.Shortcut)));
    }

    [Fact]
    public void PaletteCommands_ExecuteTheirActions()
    {
        var h = new Harness("a\nb");
        var cmds = h.Input.Commands.PaletteCommands;
        void Run(string name) => cmds.Single(c => c.Name == name).Action();

        Run("Toggle Explorer"); Run("Zoom In"); Run("Zoom Out"); Run("Reset Zoom");
        Run("Run Configuration"); Run("Stop Execution"); Run("Find in File");
        Assert.Equal(new[] { "explorer", "run", "stop" }, h.Events);
        // "Reset Zoom" agora reseta de verdade via IZoomable (antes disparava zoom 0, um no-op); sem alvo nada ocorre.
        Assert.Equal(new[] { 1f, -1f }, h.Zooms);
        Assert.Equal(1, h.SearchCalls);

        // R3: comandos desfazíveis da paleta passam pelo UndoManager (antes "Duplicate Line" não era desfeito).
        Run("Duplicate Line");
        Assert.Equal("a\na\nb", h.Text);
        Run("Undo");
        Assert.Equal("a\nb", h.Text);
        Run("Redo");
        Assert.Equal("a\na\nb", h.Text);
        h.Key("D", ctrl: true);
        Assert.Equal("a\na\na\nb", h.Text);
        Run("Undo");
        Assert.Equal("a\na\nb", h.Text);
        Run("Select All");
        Assert.True(h.Cursor.HasSelection);
    }
}
