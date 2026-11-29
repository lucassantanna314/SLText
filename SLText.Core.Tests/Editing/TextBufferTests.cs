using SLText.Core.Engine;
using SLText.Testing.Builders;

namespace SLText.Core.Tests.Editing;

public class TextBufferTests
{
    [Fact]
    public void NewBuffer_HasOneEmptyLine()
    {
        var b = new TextBuffer();
        Assert.Equal(1, b.LineCount);
        Assert.Equal("", b.GetLine(0));
        Assert.Equal(0, b.GetLineLength(0));
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("a", 1)]
    [InlineData("a\nb", 2)]
    [InlineData("a\n", 2)]
    [InlineData("\n\n", 3)]
    public void LoadText_SplitsLines(string text, int expected)
    {
        Assert.Equal(expected, TextBufferBuilder.With(text).LineCount);
    }

    [Fact]
    public void LoadText_StripsCarriageReturns()
    {
        var b = TextBufferBuilder.With("a\r\nb\r\n");
        Assert.Equal(3, b.LineCount);
        Assert.Equal("a", b.GetLine(0));
        Assert.Equal("b", b.GetLine(1));
    }

    [Fact]
    public void LoadText_ReplacesPreviousContent()
    {
        var b = TextBufferBuilder.With("x\ny\nz");
        b.LoadText("q");
        Assert.Equal(1, b.LineCount);
        Assert.Equal("q", b.GetLine(0));
    }

    [Fact]
    public void GetAllText_JoinsWithEnvironmentNewLine()
    {
        var b = TextBufferBuilder.With("a\nb");
        Assert.Equal("a" + Environment.NewLine + "b", b.GetAllText());
    }

    [Fact]
    public void GetLines_ReturnsAllLines()
    {
        Assert.Equal(new[] { "a", "", "c" }, TextBufferBuilder.With("a\n\nc").GetLines());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void GetLine_OutOfRange_ReturnsEmpty(int idx)
    {
        var b = TextBufferBuilder.With("abc");
        Assert.Equal("", b.GetLine(idx));
        Assert.Equal(0, b.GetLineLength(idx));
    }

    // ---- Insert ----
    [Fact]
    public void InsertChar_InsertsAtColumn()
    {
        var b = TextBufferBuilder.With("ac");
        b.Insert(0, 1, 'b');
        Assert.Equal("abc", b.GetLine(0));
    }

    [Fact]
    public void InsertChar_ClampsColumn()
    {
        var b = TextBufferBuilder.With("ab");
        b.Insert(0, 99, 'c');
        b.Insert(0, -5, 'z');
        Assert.Equal("zabc", b.GetLine(0));
    }

    [Fact]
    public void InsertChar_BeyondLastLine_CreatesLines()
    {
        var b = TextBufferBuilder.With("a");
        b.Insert(3, 0, 'x');
        Assert.Equal(4, b.LineCount);
        Assert.Equal("", b.GetLine(1));
        Assert.Equal("x", b.GetLine(3));
    }

    [Fact]
    public void InsertString_InsertsAndClamps()
    {
        var b = TextBufferBuilder.With("ad");
        b.Insert(0, 1, "bc");
        Assert.Equal("abcd", b.GetLine(0));
        b.Insert(0, 100, "!");
        Assert.Equal("abcd!", b.GetLine(0));
    }

    [Fact]
    public void InsertString_WithNewlineChar_SplitsLines()
    {
        var b = TextBufferBuilder.With("ab");
        b.Insert(0, 1, "x\ny\r\nz");
        Assert.Equal(3, b.LineCount);
        Assert.Equal(new[] { "ax", "y", "zb" }, b.GetLines());
    }

    [Fact]
    public void Insert_UnicodeAndEmoji_CountsUtf16Units()
    {
        var b = TextBufferBuilder.With("");
        b.Insert(0, 0, "á😀");
        Assert.Equal("á😀", b.GetLine(0));
        Assert.Equal(3, b.GetLineLength(0)); // emoji = 2 chars UTF-16
    }

    [Fact]
    public void Backspace_InsideSurrogatePair_RemovesOnlyOneUnit()
    {
        var b = TextBufferBuilder.With("😀");
        b.Backspace(0, 2);
        Assert.Equal(1, b.GetLineLength(0));
    }

    // ---- InsertLine / RemoveLine ----
    [Fact]
    public void InsertLine_InsertsAndClampsIndex()
    {
        var b = TextBufferBuilder.With("a\nc");
        b.InsertLine(1, "b");
        b.InsertLine(99, "d");
        b.InsertLine(-3, "z");
        Assert.Equal(new[] { "z", "a", "b", "c", "d" }, b.GetLines());
    }

    [Fact]
    public void RemoveLine_RemovesLine()
    {
        var b = TextBufferBuilder.With("a\nb\nc");
        b.RemoveLine(1);
        Assert.Equal(new[] { "a", "c" }, b.GetLines());
    }

    [Fact]
    public void RemoveLine_LastRemainingLine_OnlyClearsIt()
    {
        var b = TextBufferBuilder.With("abc");
        b.RemoveLine(0);
        Assert.Equal(1, b.LineCount);
        Assert.Equal("", b.GetLine(0));
    }

    [Fact]
    public void RemoveLine_OutOfRange_IsNoOp()
    {
        var b = TextBufferBuilder.With("a\nb");
        b.RemoveLine(-1);
        b.RemoveLine(2);
        Assert.Equal(new[] { "a", "b" }, b.GetLines());
    }

    // ---- RemoveRange ----
    [Fact]
    public void RemoveRange_SameLine()
    {
        var b = TextBufferBuilder.With("abcdef");
        b.RemoveRange(0, 1, 0, 4);
        Assert.Equal("aef", b.GetLine(0));
    }

    [Fact]
    public void RemoveRange_SameLine_EmptyOrInvertedRange_IsNoOp()
    {
        var b = TextBufferBuilder.With("abc");
        b.RemoveRange(0, 2, 0, 2);
        b.RemoveRange(0, 2, 0, 1);
        Assert.Equal("abc", b.GetLine(0));
    }

    [Fact]
    public void RemoveRange_MultiLine_JoinsPrefixAndSuffix()
    {
        var b = TextBufferBuilder.With("abc\ndef\nghi");
        b.RemoveRange(0, 1, 2, 2);
        Assert.Equal(1, b.LineCount);
        Assert.Equal("ai", b.GetLine(0));
    }

    [Fact]
    public void RemoveRange_AdjacentLines()
    {
        var b = TextBufferBuilder.With("abc\ndef");
        b.RemoveRange(0, 3, 1, 0);
        Assert.Equal(new[] { "abcdef" }, b.GetLines());
    }

    [Fact]
    public void RemoveRange_OutOfRangeLine_ClampsToBufferEnd()
    {
        var b = TextBufferBuilder.With("abc\ndef");
        b.RemoveRange(0, 1, 5, 99);
        Assert.Equal("a", b.GetAllText());
    }

    [Fact]
    public void RemoveRange_InvertedMultiLine_IsNormalized()
    {
        var b = TextBufferBuilder.With("abc\ndef\nghi");
        b.RemoveRange(2, 2, 0, 1);
        Assert.Equal("ai", b.GetLine(0));
        Assert.Equal(1, b.LineCount);
    }

    [Fact]
    public void RemoveRange_NegativeStart_Clamped()
    {
        var b = TextBufferBuilder.With("abc");
        b.RemoveRange(-3, -1, 0, 2);
        Assert.Equal("c", b.GetLine(0));
    }

    // ---- BreakLine ----
    [Fact]
    public void BreakLine_SplitsAtColumn()
    {
        var b = TextBufferBuilder.With("abcd");
        b.BreakLine(0, 2);
        Assert.Equal(new[] { "ab", "cd" }, b.GetLines());
    }

    [Fact]
    public void BreakLine_AtEndAndStart()
    {
        var b = TextBufferBuilder.With("ab");
        b.BreakLine(0, 2);
        Assert.Equal(new[] { "ab", "" }, b.GetLines());
        b.BreakLine(0, 0);
        Assert.Equal(new[] { "", "ab", "" }, b.GetLines());
    }

    [Fact]
    public void BreakLine_ClampsColumn()
    {
        var b = TextBufferBuilder.With("ab");
        b.BreakLine(0, 50);
        Assert.Equal(new[] { "ab", "" }, b.GetLines());
        b.BreakLine(0, -1);
        Assert.Equal(new[] { "", "ab", "" }, b.GetLines());
    }

    [Fact]
    public void BreakLine_BeyondLastLine_CreatesLines()
    {
        var b = TextBufferBuilder.With("a");
        b.BreakLine(2, 0);
        Assert.Equal(4, b.LineCount);
    }

    // ---- Backspace / Delete ----
    [Fact]
    public void Backspace_RemovesPreviousChar()
    {
        var b = TextBufferBuilder.With("abc");
        b.Backspace(0, 2);
        Assert.Equal("ac", b.GetLine(0));
    }

    [Fact]
    public void Backspace_AtColumnZero_JoinsWithPreviousLine()
    {
        var b = TextBufferBuilder.With("ab\ncd");
        b.Backspace(1, 0);
        Assert.Equal(new[] { "abcd" }, b.GetLines());
    }

    [Fact]
    public void Backspace_AtStartOfBuffer_IsNoOp()
    {
        var b = TextBufferBuilder.With("ab");
        b.Backspace(0, 0);
        Assert.Equal("ab", b.GetLine(0));
    }

    [Fact]
    public void Backspace_ColumnBeyondEnd_ClampsToEnd()
    {
        var b = TextBufferBuilder.With("abc");
        b.Backspace(0, 99);
        Assert.Equal("ab", b.GetLine(0));
    }

    [Fact]
    public void Backspace_InvalidLine_IsNoOp()
    {
        var b = TextBufferBuilder.With("abc");
        b.Backspace(-1, 0);
        b.Backspace(7, 0);
        Assert.Equal("abc", b.GetLine(0));
    }

    [Fact]
    public void Delete_RemovesCharAtColumn()
    {
        var b = TextBufferBuilder.With("abc");
        b.Delete(0, 1);
        Assert.Equal("ac", b.GetLine(0));
    }

    [Fact]
    public void Delete_AtEndOfLine_JoinsNextLine()
    {
        var b = TextBufferBuilder.With("ab\ncd");
        b.Delete(0, 2);
        Assert.Equal(new[] { "abcd" }, b.GetLines());
    }

    [Fact]
    public void Delete_AtEndOfBuffer_IsNoOp()
    {
        var b = TextBufferBuilder.With("ab");
        b.Delete(0, 2);
        Assert.Equal("ab", b.GetLine(0));
    }

    [Fact]
    public void Delete_InvalidLine_IsNoOp()
    {
        var b = TextBufferBuilder.With("ab");
        b.Delete(5, 0);
        b.Delete(-1, 0);
        Assert.Equal("ab", b.GetLine(0));
    }

    // ---- Snapshot ----
    [Fact]
    public void Snapshot_RestoresContentAndIsIndependentCopy()
    {
        var b = TextBufferBuilder.With("abc\ndef");
        var snap = b.TakeSnapshot(1, 2);
        b.Insert(0, 0, "ZZ");
        b.RemoveLine(1);
        Assert.Equal(1, snap.CursorLine);
        Assert.Equal(2, snap.CursorColumn);
        b.RestoreSnapshot(snap);
        Assert.Equal(new[] { "abc", "def" }, b.GetLines());
        b.Insert(0, 0, "Q");
        Assert.Equal("abc", new string(snap.Lines[0].ToArray()));
    }

    [Fact]
    public void RestoreSnapshot_EmptyMemento_YieldsOneEmptyLine()
    {
        var b = TextBufferBuilder.With("abc");
        b.RestoreSnapshot(new TextMemento(new List<List<char>>(), 0, 0));
        Assert.Equal(1, b.LineCount);
        Assert.Equal("", b.GetLine(0));
    }

    // ---- SearchAll ----
    [Fact]
    public void SearchAll_FindsAllCaseInsensitive()
    {
        var b = TextBufferBuilder.With("Foo foo\nbar\nFOO");
        var r = b.SearchAll("foo");
        Assert.Equal(3, r.Count);
        Assert.Equal((0, 0, 3), (r[0].Line, r[0].Column, r[0].Length));
        Assert.Equal((0, 4, 3), (r[1].Line, r[1].Column, r[1].Length));
        Assert.Equal((2, 0, 3), (r[2].Line, r[2].Column, r[2].Length));
    }

    [Fact]
    public void SearchAll_NonOverlapping()
    {
        var r = TextBufferBuilder.With("aaaa").SearchAll("aa");
        Assert.Equal(new[] { 0, 2 }, r.Select(x => x.Column));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("zzz")]
    public void SearchAll_EmptyOrMissing_ReturnsEmpty(string? term)
    {
        Assert.Empty(TextBufferBuilder.With("abc").SearchAll(term!));
    }

    [Fact]
    public void SearchAll_Unicode()
    {
        var r = TextBufferBuilder.With("ação AÇÃO").SearchAll("ação");
        Assert.Equal(2, r.Count);
    }

    // ---- FindNext ----
    [Fact]
    public void FindNext_FindsOnSameLineFromColumn()
    {
        var b = TextBufferBuilder.With("foo bar foo");
        Assert.Equal((0, 8), b.FindNext("foo", 0, 1));
    }

    [Fact]
    public void FindNext_IncludesStartPosition()
    {
        var b = TextBufferBuilder.With("foo bar foo");
        Assert.Equal((0, 0), b.FindNext("foo", 0, 0));
    }

    [Fact]
    public void FindNext_FindsOnLaterLine()
    {
        var b = TextBufferBuilder.With("abc\nxfoo");
        Assert.Equal((1, 1), b.FindNext("foo", 0, 0));
    }

    [Fact]
    public void FindNext_WrapsToBeginning()
    {
        var b = TextBufferBuilder.With("foo\nbar\nbaz");
        Assert.Equal((0, 0), b.FindNext("foo", 2, 0));
    }

    [Fact]
    public void FindNext_WrapSameLine_ReturnsOccurrenceBeforeStart()
    {
        var b = TextBufferBuilder.With("foo bar");
        Assert.Equal((0, 0), b.FindNext("foo", 0, 3));
    }

    [Fact]
    public void FindNext_OccurrenceOnStartLineAfterStart()
    {
        var b = TextBufferBuilder.With("xx\nfoo");
        Assert.Equal((1, 0), b.FindNext("foo", 1, 0));
    }

    [Fact]
    public void FindNext_CaseInsensitive()
    {
        Assert.Equal((0, 2), TextBufferBuilder.With("abFOO").FindNext("foo", 0, 0));
    }

    [Fact]
    public void FindNext_NotFound_ReturnsNull()
    {
        Assert.Null(TextBufferBuilder.With("abc").FindNext("zzz", 0, 0));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void FindNext_EmptyQuery_ReturnsNull(string? q)
    {
        Assert.Null(TextBufferBuilder.With("abc").FindNext(q!, 0, 0));
    }

    [Fact]
    public void FindNext_StartColBeyondLineEnd_IsClamped()
    {
        var b = TextBufferBuilder.With("foo\nbar foo");
        Assert.Equal((1, 4), b.FindNext("foo", 0, 99));
    }

    [Fact]
    public void FindNext_StartLineBeyondBuffer_DoesNotThrow()
    {
        // Corrigido em R4 (ACHADOS F1a #2): startLine fora do buffer recomeça do início.
        Assert.Equal((0, 0), TextBufferBuilder.With("foo").FindNext("foo", 5, 0));
        Assert.Null(TextBufferBuilder.With("foo").FindNext("zzz", 5, 0));
    }

    [Fact]
    public void FindNext_Wrap_SameLine_ReturnsFirstOccurrence()
    {
        var b = TextBufferBuilder.With("foo foo");
        Assert.Equal((0, 0), b.FindNext("foo", 0, 7));
    }

    [Fact]
    public void FindNext_Emoji()
    {
        var b = TextBufferBuilder.With("a😀b😀");
        Assert.Equal((0, 4), b.FindNext("😀", 0, 2));
    }
}
