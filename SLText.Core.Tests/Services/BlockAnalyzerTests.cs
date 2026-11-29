using SLText.Core.Engine;
using SLText.Testing.Builders;

namespace SLText.Core.Tests.Services;

public class BlockAnalyzerTests
{
    private static List<CodeBlock> Analyze(string text, string ext) =>
        new BlockAnalyzer().AnalyzeBlocks(TextBufferBuilder.With(text), ext);

    [Fact]
    public void Curly_SimpleBlock()
    {
        var b = Analyze("void F()\n{\n  x;\n}", ".cs");
        Assert.Equal(new[] { new CodeBlock(1, 3, 0) }, b);
    }

    [Fact]
    public void Curly_Nested_InnerClosesFirst_IndentFromOpeningLine()
    {
        var b = Analyze("class A {\n    void F() {\n        x;\n    }\n}", ".cs");
        Assert.Equal(new CodeBlock(1, 3, 4), b[0]);
        Assert.Equal(new CodeBlock(0, 4, 0), b[1]);
    }

    [Fact]
    public void Curly_SameLineBlock_IsIgnored() =>
        Assert.Empty(Analyze("{ }", ".cs"));

    [Fact]
    public void Curly_UnclosedBlock_IsIgnored() =>
        Assert.Empty(Analyze("{\n x", ".cs"));

    [Fact]
    public void Curly_Brackets_AreBlocksToo()
    {
        var b = Analyze("[\n1,\n2\n]", ".json");
        Assert.Equal(new[] { new CodeBlock(0, 3, 0) }, b);
    }

    [Fact]
    public void Curly_MismatchedCloser_DoesNotPop() =>
        Assert.Empty(Analyze("{\n]\n", ".cs"));

    [Fact]
    public void Curly_TabCountsAsFourSpaces()
    {
        var b = Analyze("\t{\n\tx\n\t}", ".cs");
        Assert.Equal(4, b[0].IndentLevel);
    }

    [Fact]
    public void Html_MultiLineTag()
    {
        var b = Analyze("<div>\n  <p>\n  x\n  </p>\n</div>", ".html");
        Assert.Equal(new CodeBlock(1, 3, 2), b[0]);
        Assert.Equal(new CodeBlock(0, 4, 0), b[1]);
    }

    [Fact]
    public void Html_VoidTagsAndSingleLineTags_Ignored() =>
        Assert.Empty(Analyze("<br>\n<img src='a'>\n<p>x</p>", ".html"));

    [Fact]
    public void Xml_SelfClosingTag_DoesNotBlockParent()
    {
        var block = Assert.Single(Analyze("<a>\n<b/>\n</a>", ".xml"));
        Assert.Equal((0, 2), (block.StartLine, block.EndLine));
    }

    [Fact]
    public void Html_UppercaseExtension_UsesHtmlAnalysis() =>
        Assert.Single(Analyze("<a>\n x\n</a>", ".HTML"));

    [Fact]
    public void Curly_BracesInStringsAndComments_AreIgnored()
    {
        var code = "var s = \"{\";\nchar c = '{';\n// {\n/* {\n { */\nif (x)\n{\n  y;\n}";
        var block = Assert.Single(Analyze(code, ".cs"));
        Assert.Equal((6, 8), (block.StartLine, block.EndLine));
    }

    [Fact]
    public void Html_MismatchedClose_StaysUnmatched() =>
        Assert.Empty(Analyze("<div>\n</span>\n", ".html"));

    [Fact]
    public void UnknownExtension_UsesCurly() =>
        Assert.Single(Analyze("{\n}", ".zzz"));
}
