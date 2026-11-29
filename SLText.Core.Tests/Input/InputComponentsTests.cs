using SLText.Core.Commands;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Input;
using SLText.Core.Interfaces;
using SLText.Testing.Builders;
using SLText.Testing.Fakes;
using static SLText.Core.Tests.Commands.CommandTestHelper;

namespace SLText.Core.Tests.Input;

public class KeyChordTests
{
    [Theory]
    [InlineData("Ctrl+Shift+K", true, true, false, "K")]
    [InlineData("F5", false, false, false, "F5")]
    [InlineData("Ctrl+Tab", true, false, false, "Tab")]
    [InlineData("ctrl+alt+Delete", true, false, true, "Delete")]
    [InlineData("Ctrl++", true, false, false, "+")]
    public void Parse_ReadsModifiersAndKey(string text, bool ctrl, bool shift, bool alt, string key)
        => Assert.Equal(new KeyChord(ctrl, shift, alt, key), KeyChord.Parse(text));

    [Theory]
    [InlineData("Ctrl+Shift+K")]
    [InlineData("F5")]
    [InlineData("Ctrl+Alt+X")]
    [InlineData("Ctrl++")]
    public void ToString_RoundTripsWithParse(string text)
        => Assert.Equal(text, KeyChord.Parse(text).ToString());

    [Theory]
    [InlineData("")]
    [InlineData("Foo+K")]
    public void Parse_InvalidThrows(string text) => Assert.Throws<FormatException>(() => KeyChord.Parse(text));

    [Fact]
    public void Equality_DistinguishesEachPart()
    {
        Assert.Equal(new KeyChord(true, false, "A"), new KeyChord(true, false, false, "A"));
        Assert.NotEqual(new KeyChord(true, false, "A"), new KeyChord(true, true, "A"));
        Assert.NotEqual(new KeyChord(true, false, false, "A"), new KeyChord(true, false, true, "A"));
        Assert.NotEqual(new KeyChord(true, false, "A"), new KeyChord(true, false, "B"));
    }
}

public class CommandRegistryTests
{
    private sealed class Spy : ICommand
    {
        public int Executed, Undone;
        public void Execute() => Executed++;
        public void Undo() => Undone++;
    }

    [Fact]
    public void NewShortcut_InOneLine_ShowsInPaletteAndFires()
    {
        var reg = new CommandRegistry(c => c.Execute());
        int fired = 0;
        reg.Register(new EditorCommand("Test", "Do It", () => fired++, KeyChord.Parse("Ctrl+Alt+J")));

        var palette = Assert.Single(reg.PaletteCommands);
        Assert.Equal("Test: Do It", palette.FullName);
        Assert.Equal("Ctrl+Alt+J", palette.Shortcut);

        Assert.True(reg.TryGetByChord(KeyChord.Parse("Ctrl+Alt+J"), out var byChord));
        byChord.Action();
        Assert.Equal(1, fired);
    }

    [Fact]
    public void NewShortcut_ThroughInputHandler_FiresFromKeyboardAndPalette()
    {
        var docs = new DocumentManager();
        docs.Add(new EditorDocument());
        var input = new InputHandler(docs, new FakeDialogService(), new FakeFileSystem(), new FakeClipboard(), (_, _) => { }, () => { });
        int fired = 0;
        input.Commands.Register(new EditorCommand("X", "Mine", () => fired++, KeyChord.Parse("Ctrl+Shift+J")));

        input.HandleShortcut(true, true, "J");
        input.Commands.PaletteCommands.Single(c => c.Name == "Mine").Action();
        Assert.Equal(2, fired);
    }

    [Fact]
    public void Hidden_IsResolvedByChordButNotListedInPalette()
    {
        var reg = new CommandRegistry(c => c.Execute());
        reg.Register(new EditorCommand("T", "Hidden", () => { }, KeyChord.Parse("F9"), inPalette: false));
        Assert.Empty(reg.PaletteCommands);
        Assert.True(reg.TryGetByChord(KeyChord.Parse("F9"), out _));
        Assert.Single(reg.All);
    }

    [Fact]
    public void ShortcutLabel_OverridesChordText_AndPaletteOnlyHasNoChord()
    {
        var reg = new CommandRegistry(c => c.Execute());
        reg.Register(new EditorCommand("V", "Zoom In", () => { }, "Ctrl++"));
        Assert.Equal("Ctrl++", reg.Find("Zoom In")!.Shortcut);
        Assert.Null(reg.Find("Zoom In")!.Chord);
        Assert.False(reg.TryGetByChord(KeyChord.Parse("Ctrl++"), out _));
    }

    [Fact]
    public void ReusingAChord_ReplacesThePreviousCommand()
    {
        var reg = new CommandRegistry(c => c.Execute());
        reg.Register(new EditorCommand("A", "First", () => { }, KeyChord.Parse("Ctrl+K")));
        reg.Register(new EditorCommand("A", "Second", () => { }, KeyChord.Parse("Ctrl+K")));
        Assert.Equal(new[] { "Second" }, reg.All.Select(c => c.Name));
        reg.TryGetByChord(KeyChord.Parse("Ctrl+K"), out var c);
        Assert.Equal("Second", c.Name);
    }

    [Fact]
    public void Undoable_GoesThroughTheExecutorWithAFreshCommandEachTime()
    {
        var executed = new List<ICommand>();
        var reg = new CommandRegistry(executed.Add);
        reg.Register(EditorCommand.Undoable("E", "Spy", () => new Spy(), KeyChord.Parse("Ctrl+9")));
        var cmd = reg.Find("Spy")!;
        Assert.True(cmd.IsUndoable);
        cmd.Action();
        cmd.Action();
        Assert.Equal(2, executed.Count);
        Assert.NotSame(executed[0], executed[1]);
    }

    [Fact]
    public void PaletteCommands_KeepRegistrationOrder()
    {
        var reg = new CommandRegistry(c => c.Execute());
        reg.Register(new EditorCommand("A", "One", () => { }));
        reg.Register(new EditorCommand("A", "Two", () => { }));
        Assert.Equal(new[] { "One", "Two" }, reg.PaletteCommands.Select(c => c.Name));
    }
}

public class ShortcutMapTests
{
    [Fact]
    public void Resolve_ReturnsRegisteredCommandOrNull()
    {
        var reg = new CommandRegistry(c => c.Execute());
        var map = new ShortcutMap(reg);
        var cmd = reg.Register(new EditorCommand("A", "B", () => { }, KeyChord.Parse("Ctrl+Shift+Q")));
        Assert.Same(cmd, map.Resolve(new KeyChord(true, true, "Q")));
        Assert.Null(map.Resolve(new KeyChord(true, false, "Q")));
        Assert.Null(map.Resolve(new KeyChord(true, true, true, "Q")));
    }

    [Theory]
    [InlineData("UpArrow", true)]
    [InlineData("Home", true)]
    [InlineData("PageDown", true)]
    [InlineData("A", false)]
    [InlineData("Backspace", false)]
    public void IsMovementKey(string key, bool expected) => Assert.Equal(expected, ShortcutMap.IsMovementKey(key));

    [Theory]
    [InlineData("Backspace", true)]
    [InlineData("Delete", true)]
    [InlineData("Enter", true)]
    [InlineData("Tab", true)]
    [InlineData("LeftArrow", false)]
    public void IsDestructiveKey(string key, bool expected) => Assert.Equal(expected, ShortcutMap.IsDestructiveKey(key));
}

public class TypingSessionTests
{
    private static (DocumentManager docs, TypingSession typing) Make(string text = "")
    {
        var docs = new DocumentManager();
        docs.Add(new EditorDocument(TextBufferBuilder.With(text)));
        return (docs, new TypingSession(docs));
    }

    [Fact]
    public void Type_GroupsIntoOneUndoStepOnFinish()
    {
        var (docs, typing) = Make();
        foreach (var c in "abc") typing.Type(c);
        Assert.Equal(0, docs.Active.Undo.HistoryCount);
        typing.Finish();
        Assert.Equal(1, docs.Active.Undo.HistoryCount);
        docs.Active.Undo.Undo();
        Assert.Equal("", docs.Active.Buffer.GetAllText());
    }

    [Fact]
    public void Finish_WithoutTyping_IsNoOp()
    {
        var (docs, typing) = Make();
        typing.Finish();
        Assert.Equal(0, docs.Active.Undo.HistoryCount);
    }

    [Theory]
    [InlineData('(', "()")]
    [InlineData('{', "{}")]
    [InlineData('"', "\"\"")]
    public void Type_AutoPairsAndPlacesCursorBetween(char open, string expected)
    {
        var (docs, typing) = Make();
        typing.Type(open);
        Assert.Equal(expected, docs.Active.Buffer.GetAllText());
        Assert.Equal(1, docs.Active.Cursor.Column);
    }

    [Fact]
    public void Type_WithSelection_ReplacesIt()
    {
        var (docs, typing) = Make("abc");
        docs.Active.Cursor.SetSelection(0, 0, 0, 3);
        typing.Type('z');
        Assert.Equal("z", docs.Active.Buffer.GetAllText());
    }

    [Fact]
    public void SwitchingDocument_CommitsPendingTypingToTheOriginalDocument()
    {
        var (docs, typing) = Make();
        var first = docs.Active;
        typing.Type('a');
        docs.Add(new EditorDocument());
        typing.Type('b');
        Assert.Equal(1, first.Undo.HistoryCount);
        Assert.Equal("a", first.Buffer.GetAllText());
        Assert.Equal("b", docs.Active.Buffer.GetAllText());
    }
}

public class ClipboardOperationsTests
{
    private static (DocumentManager docs, FakeClipboard clip, ClipboardOperations ops) Make(string text)
    {
        var docs = new DocumentManager();
        docs.Add(new EditorDocument(TextBufferBuilder.With(text)));
        var clip = new FakeClipboard();
        return (docs, clip, new ClipboardOperations(docs, clip, new TypingSession(docs)));
    }

    [Fact]
    public void Copy_SingleLineSelection_SetsClipboard()
    {
        var (docs, clip, ops) = Make("abcdef");
        docs.Active.Cursor.SetSelection(0, 1, 0, 4);
        ops.Copy();
        Assert.Equal("bcd", clip.Text);
        Assert.Equal("abcdef", docs.Active.Buffer.GetAllText());
    }

    [Fact]
    public void Copy_MultiLineSelection_JoinsWithNewLine()
    {
        var (docs, clip, ops) = Make("abc\ndef\nghi");
        docs.Active.Cursor.SetSelection(0, 1, 2, 2);
        ops.Copy();
        Assert.Equal(string.Join(Environment.NewLine, "bc", "def", "gh"), clip.Text);
    }

    [Fact]
    public void Copy_WithoutSelection_DoesNothing()
    {
        var (_, clip, ops) = Make("abc");
        ops.Copy();
        Assert.Null(clip.Text);
    }

    [Fact]
    public void Copy_SwallowsClipboardFailure()
    {
        var (docs, clip, ops) = Make("abc");
        clip.SetFailure = new InvalidOperationException();
        docs.Active.Cursor.SetSelection(0, 0, 0, 2);
        ops.Copy();
    }

    [Fact]
    public void Cut_WithSelection_CopiesAndDeletes_UndoRestores()
    {
        var (docs, clip, ops) = Make("abcdef");
        docs.Active.Cursor.SetSelection(0, 1, 0, 4);
        ops.Cut();
        Assert.Equal("bcd", clip.Text);
        Assert.Equal("aef", docs.Active.Buffer.GetAllText());
        docs.Active.Undo.Undo();
        Assert.Equal("abcdef", docs.Active.Buffer.GetAllText());
    }

    [Fact]
    public void Cut_WithoutSelection_DeletesLineWithoutTouchingClipboard()
    {
        var (docs, clip, ops) = Make("a\nb");
        ops.Cut();
        Assert.Equal("b", Text(docs.Active.Buffer));
        Assert.Null(clip.Text);
    }

    [Fact]
    public void Paste_ReplacesSelection_AsSingleUndoStep()
    {
        var (docs, _, ops) = Make("abcdef");
        docs.Active.Cursor.SetSelection(0, 1, 0, 3);
        ops.Paste("XY");
        Assert.Equal("aXYdef", docs.Active.Buffer.GetAllText());
        Assert.Equal(1, docs.Active.Undo.HistoryCount);
        docs.Active.Undo.Undo();
        Assert.Equal("abcdef", docs.Active.Buffer.GetAllText());
        Assert.True(docs.Active.Cursor.HasSelection);
    }

    [Fact]
    public void PasteFromClipboard_IgnoresNullAndEmpty()
    {
        var (docs, clip, ops) = Make("ab");
        clip.Text = null;
        ops.PasteFromClipboard();
        clip.Text = "";
        ops.PasteFromClipboard();
        Assert.Equal("ab", docs.Active.Buffer.GetAllText());
        clip.Text = "Z";
        ops.PasteFromClipboard();
        Assert.Equal("Zab", docs.Active.Buffer.GetAllText());
    }

    [Fact]
    public void Paste_FinalizesPendingTyping()
    {
        var docs = new DocumentManager();
        docs.Add(new EditorDocument());
        var typing = new TypingSession(docs);
        var ops = new ClipboardOperations(docs, new FakeClipboard(), typing);
        typing.Type('a');
        ops.Paste("b");
        Assert.Equal(2, docs.Active.Undo.HistoryCount);
    }
}

public class ZoomControllerTests
{
    private sealed class Zoom : IZoomable { public float FontSize { get; set; } = 30f; }

    [Fact]
    public void HandleScroll_RoutesZoomAndScroll()
    {
        var z = new ZoomController();
        var zooms = new List<float>();
        var scrolls = new List<(float, float)>();
        z.ZoomRequested += zooms.Add;
        z.ScrollRequested += (x, y) => scrolls.Add((x, y));
        z.HandleScroll(2, ctrl: true, shift: false);
        z.HandleScroll(2, false, false);
        z.HandleScroll(-1, false, true);
        Assert.Equal(new[] { 1f }, zooms);
        Assert.Equal(new[] { (0f, 120f), (-60f, 0f) }, scrolls);
    }

    [Fact]
    public void Reset_WithoutTarget_IsNoOp_WithTarget_SetsSixteen()
    {
        var z = new ZoomController();
        z.Reset();
        var target = new Zoom();
        z.Zoomable = target;
        z.Reset();
        Assert.Equal(16f, target.FontSize);
    }
}

public class ConsolidatedCommandsTests
{
    [Fact]
    public void MoveWordCommand_DirectionMatchesLeftRightSubclasses()
    {
        var (b, c) = Setup("foo bar baz", 0, 4);
        new MoveWordCommand(c, b, 1).Execute();
        Assert.Equal(7, c.Column);
        var (b2, c2) = Setup("foo bar baz", 0, 11);
        new MoveWordCommand(c2, b2, -1).Execute();
        Assert.Equal(8, c2.Column);
    }

    [Fact]
    public void MoveLinesCommand_MovesCountLines_Clamped()
    {
        var (b, c) = Setup("1\n2\n3\n4\n5\n6", 0, 0);
        new MoveLinesCommand(c, 2).Execute();
        Assert.Equal(2, c.Line);
        new MoveLinesCommand(c, -1).Execute();
        Assert.Equal(1, c.Line);
        new MoveLinesCommand(c, 100).Execute();
        Assert.Equal(5, c.Line);
    }

    [Fact]
    public void DeleteRangeCommands_ShareSnapshotUndo()
    {
        foreach (var make in new Func<TextBuffer, CursorManager, ICommand>[]
                 {
                     (b, c) => new BackspaceCommand(b, c),
                     (b, c) => new DeleteCommand(b, c),
                     (b, c) => new DeleteWordLeftCommand(c, b),
                 })
        {
            var (buffer, cursor) = Setup("hello world", 0, 5);
            var cmd = make(buffer, cursor);
            Assert.IsAssignableFrom<DeleteRangeCommand>(cmd);
            cmd.Execute();
            Assert.NotEqual("hello world", Text(buffer));
            cmd.Undo();
            Assert.Equal("hello world", Text(buffer));
            Assert.Equal(5, cursor.Column);
        }
    }
}
