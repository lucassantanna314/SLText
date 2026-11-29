using SLText.Core.Engine;
using SLText.Testing.Builders;

namespace SLText.Core.Tests.Editing;

public class CursorManagerTests
{
    private static (TextBuffer b, CursorManager c) Make(string text)
    {
        var b = TextBufferBuilder.With(text);
        return (b, new CursorManager(b));
    }

    [Fact]
    public void Initial_AtOrigin_NoSelection()
    {
        var (_, c) = Make("abc");
        Assert.Equal((0, 0), (c.Line, c.Column));
        Assert.False(c.HasSelection);
        Assert.Null(c.GetSelectionRange());
    }

    [Fact]
    public void MoveRight_WrapsToNextLine_AndStopsAtEnd()
    {
        var (_, c) = Make("a\nb");
        c.MoveRight(); Assert.Equal((0, 1), (c.Line, c.Column));
        c.MoveRight(); Assert.Equal((1, 0), (c.Line, c.Column));
        c.MoveRight(); Assert.Equal((1, 1), (c.Line, c.Column));
        c.MoveRight(); Assert.Equal((1, 1), (c.Line, c.Column));
    }

    [Fact]
    public void MoveLeft_WrapsToPreviousLineEnd_AndStopsAtStart()
    {
        var (_, c) = Make("ab\ncd");
        c.SetPosition(1, 0);
        c.MoveLeft(); Assert.Equal((0, 2), (c.Line, c.Column));
        c.SetPosition(0, 0);
        c.MoveLeft(); Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void MoveUpDown_ClampAtBufferEdges()
    {
        var (_, c) = Make("a\nb");
        c.MoveUp(); Assert.Equal(0, c.Line);
        c.MoveDown(); c.MoveDown(); Assert.Equal(1, c.Line);
    }

    [Fact]
    public void MoveUpDown_RemembersDesiredColumn()
    {
        var (_, c) = Make("abcdef\nab\nabcdef");
        c.SetPosition(0, 5);
        c.MoveDown(); Assert.Equal((1, 2), (c.Line, c.Column));
        c.MoveDown(); Assert.Equal((2, 5), (c.Line, c.Column));
    }

    [Fact]
    public void MoveLeftRight_ResetsDesiredColumn()
    {
        var (_, c) = Make("abcdef\nab\nabcdef");
        c.SetPosition(0, 5);
        c.MoveDown();
        c.MoveLeft();
        c.MoveDown();
        Assert.Equal((2, 1), (c.Line, c.Column));
    }

    [Fact]
    public void SetPosition_Clamps()
    {
        var (_, c) = Make("ab\ncd");
        c.SetPosition(99, 99);
        Assert.Equal((1, 2), (c.Line, c.Column));
        c.SetPosition(-4, -4);
        Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void Insert_AdvancesColumnAndWritesToBuffer()
    {
        var (b, c) = Make("");
        c.Insert('a'); c.Insert('b');
        Assert.Equal("ab", b.GetLine(0));
        Assert.Equal(2, c.Column);
    }

    [Fact]
    public void StartSelection_AnchorsAtCursor_OnlyOnce()
    {
        var (_, c) = Make("abcd");
        c.SetPosition(0, 1);
        c.StartSelection();
        c.MoveRight(); c.MoveRight();
        c.StartSelection();
        Assert.Equal((0, 1), (c.SelectionAnchorLine, c.SelectionAnchorColumn));
        Assert.True(c.HasSelection);
        Assert.Equal((0, 1, 0, 3), c.GetSelectionRange());
    }

    [Fact]
    public void ClearSelection_RemovesAnchor()
    {
        var (_, c) = Make("abcd");
        c.StartSelection();
        c.ClearSelection();
        Assert.False(c.HasSelection);
        Assert.Null(c.SelectionAnchorLine);
        Assert.Null(c.SelectionAnchorColumn);
        Assert.Null(c.GetSelectionRange());
    }

    [Fact]
    public void GetSelectionRange_NormalizesBackwardSelection()
    {
        var (_, c) = Make("abcd\nefgh");
        c.SetPosition(1, 2);
        c.StartSelection();
        c.SetPosition(0, 1);
        Assert.Equal((0, 1, 1, 2), c.GetSelectionRange());
    }

    [Fact]
    public void GetSelectionRange_AnchorEqualsCursor_IsReturnedAsEmptyRange()
    {
        var (_, c) = Make("abcd");
        c.SetPosition(0, 2);
        c.StartSelection();
        Assert.True(c.HasSelection);
        Assert.Equal((0, 2, 0, 2), c.GetSelectionRange());
    }

    [Fact]
    public void SetSelection_SetsAnchorAndClampsCursor()
    {
        var (_, c) = Make("abc\nde");
        c.SetSelection(0, 1, 99, 99);
        Assert.Equal((0, 1), (c.SelectionAnchorLine, c.SelectionAnchorColumn));
        Assert.Equal((1, 2), (c.Line, c.Column));
        Assert.Equal((0, 1, 1, 2), c.GetSelectionRange());
    }

    [Fact]
    public void SetSelection_AnchorIsClamped()
    {
        var (_, c) = Make("abc");
        c.SetSelection(50, 50, 0, 0);
        Assert.Equal((0, 3), (c.SelectionAnchorLine, c.SelectionAnchorColumn));
    }

    [Fact]
    public void CursorAndAnchor_ReclampAfterExternalBufferChange()
    {
        var (b, c) = Make("abc\ndefgh");
        c.SetSelection(0, 2, 1, 5);
        b.RemoveLine(1);
        Assert.Equal((0, 3), (c.Line, c.Column));
        Assert.Equal((0, 2), (c.SelectionAnchorLine, c.SelectionAnchorColumn));
        b.RestoreSnapshot(new TextMemento(new List<List<char>> { new() { 'a' } }, 0, 0));
        Assert.Equal((0, 1), (c.Line, c.Column));
        Assert.Equal((0, 1), (c.SelectionAnchorLine, c.SelectionAnchorColumn));
    }

    [Fact]
    public void SelectAll_SelectsWholeBuffer()
    {
        var (_, c) = Make("abc\nde");
        c.SelectAll();
        Assert.Equal((0, 0, 1, 2), c.GetSelectionRange());
        Assert.Equal((1, 2), (c.Line, c.Column));
    }

    [Fact]
    public void UpdateSelectionRange_ChangesAnchorAndCursorLine_KeepsColumn()
    {
        var (_, c) = Make("abc\nde\nfg");
        c.SetPosition(0, 2);
        c.UpdateSelectionRange(0, 2);
        Assert.Equal(0, c.SelectionAnchorLine);
        Assert.Equal(2, c.Line);
        Assert.Equal(2, c.Column);
    }

    [Fact]
    public void Cursor_ReclampedWhenBufferShrinksExternally()
    {
        var (b, c) = Make("abcdef\nxyz");
        c.SetPosition(1, 3);
        b.RemoveLine(1);
        Assert.Equal((0, 3), (c.Line, c.Column));
    }

    [Fact]
    public void MoveDown_AfterBufferShrank_ClampsLineToBuffer()
    {
        var (b, c) = Make("a\nb\nc");
        c.SetPosition(2, 0);
        b.RemoveLine(2);
        b.RemoveLine(1);
        c.MoveDown();
        Assert.Equal(0, c.Line);
    }

    [Fact]
    public void EmptyBuffer_MovesAreNoOps()
    {
        var (_, c) = Make("");
        c.MoveLeft(); c.MoveRight(); c.MoveUp(); c.MoveDown();
        Assert.Equal((0, 0), (c.Line, c.Column));
    }

    [Fact]
    public void Emoji_OccupiesTwoColumns()
    {
        var (_, c) = Make("😀");
        c.MoveRight();
        Assert.Equal(1, c.Column); // cai no meio do par surrogate
        c.MoveRight();
        Assert.Equal(2, c.Column);
    }
}
