using SLText.Core.Commands;
using static SLText.Core.Tests.Commands.CommandTestHelper;

namespace SLText.Core.Tests.Commands;

public class EnterCommandTests
{
    [Fact]
    public void SplitsLine_AtCursor()
    {
        var (b, c) = Setup("abcd", 0, 2);
        new EnterCommand(b, c, null).Execute();
        Assert.Equal("ab\ncd", Text(b));
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void KeepsIndentation()
    {
        var (b, c) = Setup("    abc", 0, 7);
        new EnterCommand(b, c, "x.cs").Execute();
        Assert.Equal("    abc\n    ", Text(b));
        Assert.Equal((1, 4), (c.Line, c.Column));
    }

    [Fact]
    public void Indentation_WithTabs_IsCopiedLiterally()
    {
        var (b, c) = Setup("\tabc", 0, 4);
        new EnterCommand(b, c, null).Execute();
        Assert.Equal("\tabc\n\t", Text(b));
        Assert.Equal((1, 1), (c.Line, c.Column));
    }

    [Fact]
    public void CursorInsideIndent_RestOfLineMovesDown_WithIndent()
    {
        var (b, c) = Setup("    abc", 0, 2);
        new EnterCommand(b, c, null).Execute();
        Assert.Equal("  \n      abc", Text(b));
        Assert.Equal((1, 4), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyBuffer_AddsLine()
    {
        var (b, c) = Setup("");
        new EnterCommand(b, c, null).Execute();
        Assert.Equal(2, b.LineCount);
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void ExpandsEmptyBraces()
    {
        var (b, c) = Setup("    {}", 0, 5);
        new EnterCommand(b, c, "a.cs").Execute();
        Assert.Equal("    {\n        \n    }", Text(b));
        Assert.Equal((1, 8), (c.Line, c.Column));
    }

    [Fact]
    public void ExpandsBraces_NoIndent()
    {
        var (b, c) = Setup("{}", 0, 1);
        new EnterCommand(b, c, null).Execute();
        Assert.Equal("{\n    \n}", Text(b));
        Assert.Equal((1, 4), (c.Line, c.Column));
    }

    [Fact]
    public void BracesNotAdjacentToCursor_DoNotExpand()
    {
        var (b, c) = Setup("{ }", 0, 1);
        new EnterCommand(b, c, "a.cs").Execute();
        Assert.Equal("{\n }", Text(b));
    }

    [Fact]
    public void Html_ExpandsBetweenTags()
    {
        var (b, c) = Setup("<div></div>", 0, 5);
        new EnterCommand(b, c, "p.html").Execute();
        Assert.Equal("<div>\n    \n</div>", Text(b));
        Assert.Equal((1, 4), (c.Line, c.Column));
    }

    [Fact]
    public void Html_DoesNotExpandBraces()
    {
        var (b, c) = Setup("{}", 0, 1);
        new EnterCommand(b, c, "p.html").Execute();
        Assert.Equal("{\n}", Text(b));
    }

    [Fact]
    public void Undo_Restores_AfterExpansion()
    {
        var (b, c) = Setup("  {}", 0, 3);
        var cmd = new EnterCommand(b, c, null);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("  {}", Text(b));
        Assert.Equal((0, 3), (c.Line, c.Column));
    }

    [Fact]
    public void Undo_Restores_AfterStandard()
    {
        var (b, c) = Setup("abcd", 0, 2);
        var cmd = new EnterCommand(b, c, null);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("abcd", Text(b));
        Assert.Equal((0, 2), (c.Line, c.Column));
    }
}

public class InsertTabCommandTests
{
    [Fact]
    public void Plain_InsertsFourSpaces()
    {
        var (b, c) = Setup("xb", 0, 1);
        new InsertTabCommand(b, c).Execute();
        Assert.Equal("x    b", Text(b));
        Assert.Equal(5, c.Column);
    }

    [Fact]
    public void SingleLetterWord_a_ExpandsAnchorSnippet_InHtmlFile()
    {
        var (b, c) = Setup("a", 0, 1);
        new InsertTabCommand(b, c, "x.HTML").Execute();
        Assert.Equal("<a href=\"#\"></a>", Text(b));
        Assert.Equal(12, c.Column);
    }

    [Theory]
    [InlineData("x.cs")]
    [InlineData("x.txt")]
    [InlineData(null)]
    public void SingleLetterWord_a_DoesNotExpandHtmlSnippet_OutsideHtmlFiles(string? path)
    {
        var (b, c) = Setup("a", 0, 1);
        new InsertTabCommand(b, c, path).Execute();
        Assert.Equal("a    ", Text(b));
    }

    [Theory]
    [InlineData("x.htm")] [InlineData("x.razor")] [InlineData("x.cshtml")]
    public void HtmlSnippet_ExpandsInMarkupExtensions(string path)
    {
        var (b, c) = Setup("div", 0, 3);
        new InsertTabCommand(b, c, path).Execute();
        Assert.Equal("<div></div>", Text(b));
    }

    [Fact]
    public void EmptyBuffer_InsertsFourSpaces()
    {
        var (b, c) = Setup("");
        new InsertTabCommand(b, c).Execute();
        Assert.Equal("    ", Text(b));
        Assert.Equal(4, c.Column);
    }

    [Fact]
    public void UnknownWord_InsertsSpaces()
    {
        var (b, c) = Setup("foo", 0, 3);
        new InsertTabCommand(b, c).Execute();
        Assert.Equal("foo    ", Text(b));
    }

    [Fact]
    public void SingleLineSnippet_cw_PlacesCursorAtPipe()
    {
        var (b, c) = Setup("cw", 0, 2);
        new InsertTabCommand(b, c).Execute();
        Assert.Equal("Console.WriteLine();", Text(b));
        Assert.Equal(18, c.Column);
    }

    [Fact]
    public void Snippet_ReplacesOnlyWordBeforeCursor()
    {
        var (b, c) = Setup("x = cw", 0, 6);
        new InsertTabCommand(b, c).Execute();
        Assert.Equal("x = Console.WriteLine();", Text(b));
        Assert.Equal(22, c.Column);
    }

    [Fact]
    public void Snippet_div_PlacesCursorInsideTag()
    {
        var (b, c) = Setup("div", 0, 3);
        new InsertTabCommand(b, c, "x.html").Execute();
        Assert.Equal("<div></div>", Text(b));
        Assert.Equal(5, c.Column);
    }

    [Fact]
    public void WordMustEndAtCursor_SnippetNotExpandedMidWord()
    {
        var (b, c) = Setup("cwx", 0, 3);
        new InsertTabCommand(b, c).Execute();
        Assert.Equal("cwx    ", Text(b));
    }

    [Fact]
    public void MultilineSnippet_ul_Inserted()
    {
        var (b, c) = Setup("ul", 0, 2);
        new InsertTabCommand(b, c, "x.html").Execute();
        Assert.Equal("<ul>\n    <li></li>\n</ul>", Text(b));
        Assert.Equal((1, 8), (c.Line, c.Column));
    }

    [Fact]
    public void MultilineSnippet_html5_Inserted()
    {
        var (b, c) = Setup("html5", 0, 5);
        new InsertTabCommand(b, c, "x.html").Execute();
        Assert.Equal(9, b.LineCount);
        Assert.Equal("<!DOCTYPE html>", b.GetLine(0));
        Assert.Equal("    <title></title>", b.GetLine(3));
        Assert.Equal((3, 11), (c.Line, c.Column));
    }

    [Fact]
    public void Undo_Restores_Plain()
    {
        var (b, c) = Setup("ab", 0, 1);
        var cmd = new InsertTabCommand(b, c);
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("ab", Text(b));
        Assert.Equal(1, c.Column);
    }

    [Fact]
    public void Undo_Restores_Snippet()
    {
        var (b, c) = Setup("ul", 0, 2);
        var cmd = new InsertTabCommand(b, c, "x.html");
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("ul", Text(b));
        Assert.Equal((0, 2), (c.Line, c.Column));
    }
}

public class PasteCommandTests
{
    // PasteCommand recebe o texto pronto; o ClipboardService estático só é usado no InputHandler (F1c/R1).

    [Fact]
    public void SingleLine_InsertedAtCursor()
    {
        var (b, c) = Setup("ad", 0, 1);
        new PasteCommand(b, c, "bc").Execute();
        Assert.Equal("abcd", Text(b));
        Assert.Equal((0, 3), (c.Line, c.Column));
    }

    [Fact]
    public void MultiLine_SplitsLine()
    {
        var (b, c) = Setup("ad", 0, 1);
        new PasteCommand(b, c, "x\ny\nz").Execute();
        Assert.Equal("ax\ny\nzd", Text(b));
        Assert.Equal((2, 1), (c.Line, c.Column));
    }

    [Fact]
    public void NormalizesCrLfAndCr()
    {
        var (b, c) = Setup("");
        new PasteCommand(b, c, "a\r\nb\rc").Execute();
        Assert.Equal("a\nb\nc", Text(b));
        Assert.Equal((2, 1), (c.Line, c.Column));
    }

    [Fact]
    public void EmptyText_NoChange()
    {
        var (b, c) = Setup("ab", 0, 1);
        new PasteCommand(b, c, "").Execute();
        Assert.Equal("ab", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));
    }

    [Fact]
    public void TrailingNewline_CreatesEmptyLineAndCursorThere()
    {
        var (b, c) = Setup("ab", 0, 2);
        new PasteCommand(b, c, "x\n").Execute();
        Assert.Equal("abx\n", Text(b));
        Assert.Equal((1, 0), (c.Line, c.Column));
    }

    [Fact]
    public void Paste_ReplacesSelection_UndoRestoresTextAndSelection()
    {
        var (b, c) = Setup("abcd");
        Select(c, 0, 1, 0, 3);
        var cmd = new PasteCommand(b, c, "X");
        cmd.Execute();
        Assert.Equal("aXd", Text(b));
        Assert.False(c.HasSelection);
        Assert.Equal((0, 2), (c.Line, c.Column));
        cmd.Undo();
        Assert.Equal("abcd", Text(b));
        Assert.Equal((0, 1, 0, 3), c.GetSelectionRange());
        cmd.Execute();
        Assert.Equal("aXd", Text(b));
    }

    [Fact]
    public void Paste_ReplacesBackwardSelection()
    {
        var (b, c) = Setup("abcd");
        Select(c, 0, 3, 0, 1);
        new PasteCommand(b, c, "X").Execute();
        Assert.Equal("aXd", Text(b));
    }

    [Fact]
    public void Undo_Restores_AndRedoReappliesWithoutReinserting()
    {
        var (b, c) = Setup("ad", 0, 1);
        var cmd = new PasteCommand(b, c, "x\nbc");
        cmd.Execute();
        cmd.Undo();
        Assert.Equal("ad", Text(b));
        Assert.Equal((0, 1), (c.Line, c.Column));

        cmd.Execute();
        Assert.Equal("ax\nbcd", Text(b));
        Assert.Equal((1, 2), (c.Line, c.Column));
    }
}
