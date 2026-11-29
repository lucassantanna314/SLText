using SLText.Core.Engine.Strategies;

namespace SLText.Core.Tests.Services;

public class IndentationTests
{
    [Theory]
    [InlineData(".cs", typeof(CurlyBraceStrategy))]
    [InlineData(".js", typeof(CurlyBraceStrategy))]
    [InlineData(".css", typeof(CurlyBraceStrategy))]
    [InlineData(".html", typeof(HtmlIndentationStrategy))]
    [InlineData(".xml", typeof(HtmlIndentationStrategy))]
    [InlineData(".txt", typeof(CurlyBraceStrategy))]
    [InlineData("", typeof(CurlyBraceStrategy))]
    [InlineData(null, typeof(CurlyBraceStrategy))]
    [InlineData(".HTML", typeof(HtmlIndentationStrategy))]
    [InlineData(".Xml", typeof(HtmlIndentationStrategy))]
    public void Provider_PicksStrategyByExtension(string? ext, Type expected) =>
        Assert.IsType(expected, IndentationProvider.GetStrategy(ext));

    [Theory]
    [InlineData("    foo", "    ")]
    [InlineData("\t\tfoo", "\t\t")]
    [InlineData("foo", "")]
    [InlineData("  \t x", "  \t ")]
    [InlineData("", "")]
    public void BothStrategies_CopyLeadingWhitespace(string line, string expected)
    {
        Assert.Equal(expected, new CurlyBraceStrategy().GetIndentation(line, 0));
        Assert.Equal(expected, new HtmlIndentationStrategy().GetIndentation(line, 0));
    }

    [Theory]
    [InlineData("{}", 1, true)]
    [InlineData("{ }", 1, false)]
    [InlineData("{}", 0, false)]
    [InlineData("{}", 2, false)]   // cursor no fim
    [InlineData("()", 1, false)]
    [InlineData("a{}b", 2, true)]
    public void Curly_ShouldExpandBraces(string line, int col, bool expected) =>
        Assert.Equal(expected, new CurlyBraceStrategy().ShouldExpandBraces(line, col));

    [Theory]
    [InlineData("<div></div>", 5, true)]
    [InlineData("<div>x</div>", 5, false)]
    [InlineData("<div></div>", 0, false)]
    [InlineData("<div>", 5, false)]
    [InlineData("<div></", 5, true)]   // so exige '</' depois do cursor
    [InlineData("<div><", 5, false)]
    public void Html_ShouldExpandBraces(string line, int col, bool expected) =>
        Assert.Equal(expected, new HtmlIndentationStrategy().ShouldExpandBraces(line, col));
}
