using SLText.Core.Commands;
using static SLText.Core.Tests.Commands.CommandTestHelper;

namespace SLText.Core.Tests.Commands;

public class MoveLineCommandTests
{
    [Fact]
    public void Down_SwapsWithNext_CursorFollows()
    {
        var (b, c) = Setup("a\nb\nc", 0, 1);
        new MoveLineCommand(b, c, 1).Execute();
        Assert.Equal("b\na\nc", Text(b));
        Assert.Equal((1, 1), (c.Line, c.Column));
    }

    [Fact]
    public void Up_SwapsWithPrevious()
    {
        var (b, c) = Setup("a\nb\nc", 2, 0);
        new MoveLineCommand(b, c, -1).Execute();
        Assert.Equal("a\nc\nb", Text(b));
        Assert.Equal(1, c.Line);
    }

    [Fact]
    public void Up_AtFirstLine_NoOp()
    {
        var (b, c) = Setup("a\nb");
        new MoveLineCommand(b, c, -1).Execute();
        Assert.Equal("a\nb", Text(b));
        Assert.Equal(0, c.Line);
    }

    [Fact]
    public void Down_AtLastLine_NoOp()
    {
        var (b, c) = Setup("a\nb", 1, 0);
        new MoveLineCommand(b, c, 1).Execute();
        Assert.Equal("a\nb", Text(b));
    }

    [Fact]
    public void EmptyBuffer_NoOp()
    {
        var (b, c) = Setup("");
        new MoveLineCommand(b, c, 1).Execute();
        new MoveLineCommand(b, c, -1).Execute();
        Assert.Equal(1, b.LineCount);
    }

    [Fact]
    public void Undo_Restores()
    {
        var (b, c) = Setup("a\nb\nc", 0, 1);
        var cmd = new MoveLineCommand(b, c, 1);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("a\nb\nc", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));
    }

    [Fact]
    public void Selection_Down_MovesBlockBelowLineAbove()
    {
        var (b, c) = Setup("a\nb\nc\nd");
        Select(c, 0, 0, 1, 1); // linhas 0..1 selecionadas
        new MoveLineCommand(b, c, 1).Execute();
        Assert.Equal("c\na\nb\nd", Text(b));
        Assert.Equal((2, 1), (c.Line, c.Column));
        Assert.Equal(1, c.SelectionAnchorLine);
    }

    [Fact]
    public void Selection_Up_MovesLineAboveBelowBlock()
    {
        var (b, c) = Setup("a\nb\nc\nd");
        Select(c, 1, 0, 2, 1);
        new MoveLineCommand(b, c, -1).Execute();
        Assert.Equal("b\nc\na\nd", Text(b));
        Assert.Equal(1, c.Line);
        Assert.Equal(0, c.SelectionAnchorLine);
    }

    [Fact]
    public void Selection_Up_AtTop_NoOp()
    {
        var (b, c) = Setup("a\nb");
        Select(c, 0, 0, 1, 1);
        new MoveLineCommand(b, c, -1).Execute();
        Assert.Equal("a\nb", Text(b));
    }

    [Fact]
    public void Selection_Down_AtBottom_NoOp()
    {
        var (b, c) = Setup("a\nb");
        Select(c, 0, 0, 1, 1);
        new MoveLineCommand(b, c, 1).Execute();
        Assert.Equal("a\nb", Text(b));
    }

    [Fact]
    public void Selection_Undo_RestoresText()
    {
        var (b, c) = Setup("a\nb\nc");
        Select(c, 0, 0, 0, 1);
        var cmd = new MoveLineCommand(b, c, 1);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("a\nb\nc", Text(b));
    }
}

public class MoveWordLeftCommandTests
{
    [Theory]
    [InlineData("foo bar", 7, 4)]
    [InlineData("foo bar", 4, 0)]
    [InlineData("foo.bar", 3, 0)]
    [InlineData("foo   ", 6, 0)]
    [InlineData("foo", 1, 0)]
    public void MovesToWordStart(string text, int col, int expected)
    {
        var (b, c) = Setup(text, 0, col);
        new MoveWordLeftCommand(c, b).Execute();
        Assert.Equal(expected, c.Column);
    }

    [Theory]
    [InlineData("foo bar", 5, 0)] // esperado seria 4
    [InlineData("foo.bar", 4, 0)] // esperado seria 3
    public void CursorRightAfterFirstCharOfWord_SkipsTooFar_Bug(string text, int col, int actual)
    {
        // BUG (ACHADOS F1b): o laço parte de col-1, ignorando o caractere à esquerda do cursor.
        var (b, c) = Setup(text, 0, col);
        new MoveWordLeftCommand(c, b).Execute();
        Assert.Equal(actual, c.Column);
    }

    [Fact]
    public void StartOfLine_GoesToEndOfPreviousLine()
    {
        var (b, c) = Setup("abc\ndef", 1, 0);
        new MoveWordLeftCommand(c, b).Execute();
        Assert.Equal((0, 3), (c.Line, c.Column));
    }

    [Fact]
    public void StartOfFile_NoOp()
    {
        var (b, c) = Setup("abc");
        new MoveWordLeftCommand(c, b).Execute();
        Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_NoOp_AndUndoIsNoOp()
    {
        var (b, c) = Setup("");
        var cmd = new MoveWordLeftCommand(c, b);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal((0, 0), (c.Line, c.Column));
    }
}

public class MoveWordRightCommandTests
{
    [Theory]
    [InlineData("foo bar", 0, 3)]
    [InlineData("foo bar", 3, 7)]
    [InlineData("foo.bar", 3, 4)]
    [InlineData("foo.bar", 4, 7)]
    [InlineData("foo   ", 3, 6)]
    public void MovesToWordEnd(string text, int col, int expected)
    {
        var (b, c) = Setup(text, 0, col);
        new MoveWordRightCommand(c, b).Execute();
        Assert.Equal(expected, c.Column);
    }

    [Fact]
    public void EndOfLine_GoesToNextLineStart()
    {
        var (b, c) = Setup("abc\ndef", 0, 3);
        new MoveWordRightCommand(c, b).Execute();
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void EndOfFile_NoOp()
    {
        var (b, c) = Setup("abc", 0, 3);
        new MoveWordRightCommand(c, b).Execute();
        Assert.Equal((0, 3), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_NoOp_AndUndoIsNoOp()
    {
        var (b, c) = Setup("");
        var cmd = new MoveWordRightCommand(c, b);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal((0, 0), (c.Line, c.Column));
    }
}

public class MoveFourLinesCommandTests
{
    private const string Ten = "0\n1\n2\n3\n4\n5\n6\n7\n8\n9";

    [Fact]
    public void Down_MovesFourLines()
    {
        var (_, c) = Setup(Ten, 1, 0);
        new MoveFourLinesDownCommand(c).Execute();
        Assert.Equal(5, c.Line);
    }

    [Fact]
    public void Down_ClampsAtLastLine()
    {
        var (_, c) = Setup(Ten, 8, 0);
        new MoveFourLinesDownCommand(c).Execute();
        Assert.Equal(9, c.Line);
    }

    [Fact]
    public void Up_MovesFourLines()
    {
        var (_, c) = Setup(Ten, 6, 0);
        new MoveFourLinesUpCommand(c).Execute();
        Assert.Equal(2, c.Line);
    }

    [Fact]
    public void Up_ClampsAtFirstLine()
    {
        var (_, c) = Setup(Ten, 2, 0);
        new MoveFourLinesUpCommand(c).Execute();
        Assert.Equal(0, c.Line);
    }

    [Fact]
    public void EmptyBuffer_StaysAtOrigin_AndUndoIsNoOp()
    {
        var (_, c) = Setup("");
        var down = new MoveFourLinesDownCommand(c);
        var up = new MoveFourLinesUpCommand(c);
        down.Execute(); up.Execute(); down.Undo(); up.Undo();
        Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void KeepsDesiredColumn()
    {
        var (_, c) = Setup("abcdef\n\n\n\nabcdef", 0, 5);
        new MoveFourLinesDownCommand(c).Execute();
        Assert.Equal((4, 5), (c.Line, c.Column));
    }
}

public class SelectLineCommandTests
{
    [Fact]
    public void SelectsWholeCurrentLine()
    {
        var (b, c) = Setup("abc\ndef", 1, 1);
        new SelectLineCommand(c, b).Execute();
        Assert.Equal((1, 0, 1, 3), c.GetSelectionRange());
        Assert.Equal((1, 3), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_SelectionIsEmptyRange()
    {
        var (b, c) = Setup("");
        new SelectLineCommand(c, b).Execute();
        Assert.True(c.HasSelection);
        Assert.Equal((0, 0, 0, 0), c.GetSelectionRange());
    }

    [Fact]
    public void ReplacesPreviousSelection()
    {
        var (b, c) = Setup("abc\ndef\nghi", 0, 0);
        Select(c, 0, 1, 2, 1);
        new SelectLineCommand(c, b).Execute();
        Assert.Equal((2, 0, 2, 3), c.GetSelectionRange());
    }

    [Fact]
    public void Undo_WithoutPreviousSelection_ClearsSelectionAndRestoresCursor()
    {
        var (b, c) = Setup("abc\ndef", 1, 1);
        var cmd = new SelectLineCommand(c, b);
        cmd.Execute();
        cmd.Undo();
        Assert.False(c.HasSelection);
        Assert.Equal((1, 1), (c.Line, c.Column));
    }

    [Fact]
    public void Undo_WithPreviousSelection_RestoresAnchorLineButNotAnchorColumn_Bug()
    {
        // BUG (ACHADOS F1b): Undo restaura só a linha do anchor; a coluna fica 0 (valor do Execute).
        var (b, c) = Setup("abc\ndef");
        Select(c, 0, 2, 1, 1);
        var cmd = new SelectLineCommand(c, b);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal(0, c.SelectionAnchorLine);
        Assert.Equal(0, c.SelectionAnchorColumn); // original era 2
        Assert.Equal((1, 1), (c.Line, c.Column));
    }
}

public class ResetZoomCommandTests
{
    private sealed class FakeZoom : SLText.Core.Interfaces.IZoomable
    {
        public float FontSize { get; set; }
    }

    [Fact]
    public void Execute_SetsSize16_UndoRestoresPrevious()
    {
        var z = new FakeZoom { FontSize = 30f };
        var cmd = new ResetZoomCommand(z);
        cmd.Execute();
        Assert.Equal(16f, z.FontSize);
        cmd.Undo();
        Assert.Equal(30f, z.FontSize);
    }

    [Fact]
    public void AlreadyDefault_Idempotent()
    {
        var z = new FakeZoom { FontSize = 16f };
        var cmd = new ResetZoomCommand(z);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal(16f, z.FontSize);
    }
}

public class SimpleCommandsTests
{
    [Fact]
    public void AnonymousCommand_RunsActionOnExecute_UndoNoOp()
    {
        int n = 0;
        var cmd = new AnonymousCommand(() => n++);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal(1, n);
    }

    [Fact]
    public void SearchTriggerCommand_InvokesCallback_UndoNoOp()
    {
        int n = 0;
        var cmd = new SearchTriggerCommand(() => n++);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal(1, n);
    }
}
