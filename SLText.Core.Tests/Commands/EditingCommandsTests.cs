using SLText.Core.Commands;
using static SLText.Core.Tests.Commands.CommandTestHelper;

namespace SLText.Core.Tests.Commands;

public class TypingCommandTests
{
    [Fact]
    public void Execute_BeforeFinalize_IsNoOp()
    {
        var (b, c) = Setup("ab", 0, 1);
        var cmd = new TypingCommand(b, c);
        c.Insert('x');
        cmd.Execute();
        Assert.Equal("axb", Text(b));
    }

    [Fact]
    public void Undo_RestoresTextAndCursor_ThenExecuteReapplies()
    {
        var (b, c) = Setup("ab", 0, 1);
        var cmd = new TypingCommand(b, c);
        c.Insert('x'); c.Insert('y');
        cmd.FinalizeCommand();

        cmd.Undo();
        Assert.Equal("ab", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));

        cmd.Execute();
        Assert.Equal("axyb", Text(b));
        Assert.Equal((0, 3), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_TypeAndUndo()
    {
        var (b, c) = Setup("");
        var cmd = new TypingCommand(b, c);
        c.Insert('a');
        cmd.FinalizeCommand();
        cmd.Undo();
        Assert.Equal("", Text(b));
        Assert.Equal(1, b.LineCount);
    }
}

public class BackspaceCommandTests
{
    [Fact]
    public void MidLine_RemovesPreviousChar()
    {
        var (b, c) = Setup("abc", 0, 2);
        new BackspaceCommand(b, c).Execute();
        Assert.Equal("ac", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));
    }

    [Fact]
    public void StartOfLine_JoinsWithPreviousLine()
    {
        var (b, c) = Setup("ab\ncd", 1, 0);
        new BackspaceCommand(b, c).Execute();
        Assert.Equal("abcd", Text(b));
        Assert.Equal((0, 2), (c.Line, c.Column));
    }

    [Fact]
    public void StartOfFile_IsNoOp_AndUndoKeepsText()
    {
        var (b, c) = Setup("ab");
        var cmd = new BackspaceCommand(b, c);
        cmd.Execute();
        Assert.Equal("ab", Text(b));
        cmd.Undo();
        Assert.Equal("ab", Text(b));
    }

    [Fact]
    public void EmptyBuffer_NoOp()
    {
        var (b, c) = Setup("");
        new BackspaceCommand(b, c).Execute();
        Assert.Equal("", Text(b));
    }

    [Fact]
    public void Undo_RestoresTextAndCursor()
    {
        var (b, c) = Setup("ab\ncd", 1, 0);
        var cmd = new BackspaceCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("ab\ncd", Text(b));
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void Undo_BeforeExecute_IsNoOp()
    {
        var (b, c) = Setup("ab", 0, 1);
        new BackspaceCommand(b, c).Undo();
        Assert.Equal("ab", Text(b));
    }
}

public class DeleteCommandTests
{
    [Fact]
    public void MidLine_RemovesCharAtCursor_CursorStays()
    {
        var (b, c) = Setup("abc", 0, 1);
        new DeleteCommand(b, c).Execute();
        Assert.Equal("ac", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));
    }

    [Fact]
    public void EndOfLine_JoinsNextLine()
    {
        var (b, c) = Setup("ab\ncd", 0, 2);
        new DeleteCommand(b, c).Execute();
        Assert.Equal("abcd", Text(b));
    }

    [Fact]
    public void EndOfFile_IsNoOp()
    {
        var (b, c) = Setup("ab", 0, 2);
        new DeleteCommand(b, c).Execute();
        Assert.Equal("ab", Text(b));
    }

    [Fact]
    public void EmptyBuffer_NoOp()
    {
        var (b, c) = Setup("");
        new DeleteCommand(b, c).Execute();
        Assert.Equal("", Text(b));
    }

    [Fact]
    public void Undo_Restores()
    {
        var (b, c) = Setup("ab\ncd", 0, 2);
        var cmd = new DeleteCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("ab\ncd", Text(b));
        Assert.Equal((0, 2), (c.Line, c.Column));
    }
}

public class DeleteWordLeftCommandTests
{
    [Theory]
    [InlineData("foo bar", 7, "foo ", 4)]
    [InlineData("foo bar  ", 9, "foo ", 4)]
    [InlineData("foo.bar", 7, "foo.", 4)]
    [InlineData("foo.", 4, "foo", 3)]
    [InlineData("foo", 3, "", 0)]
    [InlineData("foo bar", 2, "o bar", 0)]
    [InlineData("   foo", 3, "foo", 0)]
    public void RemovesWordOrPunctuationBeforeCursor(string text, int col, string expected, int expectedCol)
    {
        var (b, c) = Setup(text, 0, col);
        new DeleteWordLeftCommand(c, b).Execute();
        Assert.Equal(expected, Text(b));
        Assert.Equal(expectedCol, c.Column);
    }

    [Fact]
    public void StartOfLine_JoinsWithPrevious_CursorEndsAtEndOfJoinedLine_Bug()
    {
        // BUG (ACHADOS F1b): o comprimento é lido DEPOIS do Backspace, então o cursor vai para o fim
        // da linha unida (col 4) e não para o ponto da junção (col 2, como faz o BackspaceCommand).
        var (b, c) = Setup("ab\ncd", 1, 0);
        new DeleteWordLeftCommand(c, b).Execute();
        Assert.Equal("abcd", Text(b));
        Assert.Equal((0, 4), (c.Line, c.Column));
    }

    [Fact]
    public void StartOfFile_NoOp()
    {
        var (b, c) = Setup("ab");
        new DeleteWordLeftCommand(c, b).Execute();
        Assert.Equal("ab", Text(b));
    }

    [Fact]
    public void EmptyBuffer_NoOp()
    {
        var (b, c) = Setup("");
        new DeleteWordLeftCommand(c, b).Execute();
        Assert.Equal("", Text(b));
    }

    [Fact]
    public void Undo_Restores()
    {
        var (b, c) = Setup("foo bar", 0, 7);
        var cmd = new DeleteWordLeftCommand(c, b);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("foo bar", Text(b));
        Assert.Equal(7, c.Column);
    }
}

public class DeleteSelectionCommandTests
{
    [Fact]
    public void SingleLineSelection_Removed()
    {
        var (b, c) = Setup("abcdef", 0, 1);
        Select(c, 0, 1, 0, 4);
        new DeleteSelectionCommand(b, c).Execute();
        Assert.Equal("aef", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));
        Assert.False(c.HasSelection);
    }

    [Fact]
    public void BackwardSelection_Removed()
    {
        var (b, c) = Setup("abcdef");
        Select(c, 0, 4, 0, 1);
        new DeleteSelectionCommand(b, c).Execute();
        Assert.Equal("aef", Text(b));
        Assert.Equal(1, c.Column);
    }

    [Fact]
    public void MultiLineSelection_JoinsEnds()
    {
        var (b, c) = Setup("abc\ndef\nghi");
        Select(c, 0, 2, 2, 1);
        new DeleteSelectionCommand(b, c).Execute();
        Assert.Equal("abhi", Text(b));
        Assert.Equal((0, 2), (c.Line, c.Column));
    }

    [Fact]
    public void SelectAll_LeavesEmptyBuffer()
    {
        var (b, c) = Setup("abc\ndef");
        c.SelectAll();
        new DeleteSelectionCommand(b, c).Execute();
        Assert.Equal("", Text(b));
        Assert.Equal(1, b.LineCount);
    }

    [Fact]
    public void NoSelection_IsNoOp()
    {
        var (b, c) = Setup("abc", 0, 1);
        new DeleteSelectionCommand(b, c).Execute();
        Assert.Equal("abc", Text(b));
    }

    [Fact]
    public void Undo_RestoresTextAndCursor_NotSelection()
    {
        var (b, c) = Setup("abcdef");
        Select(c, 0, 1, 0, 4);
        var cmd = new DeleteSelectionCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("abcdef", Text(b));
        Assert.Equal((0, 4), (c.Line, c.Column));
        Assert.False(c.HasSelection); // caracterização: seleção não é restaurada
    }
}

public class DeleteLineCommandTests
{
    [Fact]
    public void MiddleLine_Removed_CursorToColumnZeroOfNextLine()
    {
        var (b, c) = Setup("a\nb\nc", 1, 1);
        new DeleteLineCommand(b, c).Execute();
        Assert.Equal("a\nc", Text(b));
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void LastLine_CursorMovesToNewLastLine()
    {
        var (b, c) = Setup("a\nb", 1, 1);
        new DeleteLineCommand(b, c).Execute();
        Assert.Equal("a", Text(b));
        Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void FirstLine_Removed()
    {
        var (b, c) = Setup("a\nb");
        new DeleteLineCommand(b, c).Execute();
        Assert.Equal("b", Text(b));
    }

    [Fact]
    public void SingleLine_IsClearedNotRemoved()
    {
        var (b, c) = Setup("abc", 0, 2);
        new DeleteLineCommand(b, c).Execute();
        Assert.Equal("", Text(b));
        Assert.Equal(1, b.LineCount);
        Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_NoOp()
    {
        var (b, c) = Setup("");
        new DeleteLineCommand(b, c).Execute();
        Assert.Equal(1, b.LineCount);
    }

    [Fact]
    public void Undo_ReinsertsLine()
    {
        var (b, c) = Setup("a\nb\nc", 1, 1);
        var cmd = new DeleteLineCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("a\nb\nc", Text(b));
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void Undo_OnSingleLineBuffer_AddsExtraLine_Bug()
    {
        // BUG (ACHADOS F1b): RemoveLine só limpa quando há 1 linha, mas Undo faz InsertLine => 2 linhas.
        var (b, c) = Setup("abc");
        var cmd = new DeleteLineCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("abc\n", Text(b));
        Assert.Equal(2, b.LineCount);
    }
}

public class DuplicateLineCommandTests
{
    [Fact]
    public void DuplicatesBelow_CursorFollowsKeepingColumn()
    {
        var (b, c) = Setup("ab\ncd", 0, 1);
        new DuplicateLineCommand(b, c).Execute();
        Assert.Equal("ab\nab\ncd", Text(b));
        Assert.Equal((1, 1), (c.Line, c.Column));
    }

    [Fact]
    public void LastLine()
    {
        var (b, c) = Setup("ab\ncd", 1, 2);
        new DuplicateLineCommand(b, c).Execute();
        Assert.Equal("ab\ncd\ncd", Text(b));
        Assert.Equal((2, 2), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_AddsEmptyLine()
    {
        var (b, c) = Setup("");
        new DuplicateLineCommand(b, c).Execute();
        Assert.Equal(2, b.LineCount);
        Assert.Equal(1, c.Line);
    }

    [Fact]
    public void Undo_Restores()
    {
        var (b, c) = Setup("ab\ncd", 0, 1);
        var cmd = new DuplicateLineCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("ab\ncd", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));
    }
}
