using System.Text.RegularExpressions;
using SkiaSharp;
using SLText.View.Styles;

namespace SLText.View.Tests.Styles;

public class SyntaxProviderTests
{
    // Tema com uma cor unica por papel, para identificar a regra que casou.
    private static readonly EditorTheme T = new()
    {
        Foreground = new SKColor(1, 1, 1), Comment = new SKColor(2, 0, 0), String = new SKColor(3, 0, 0),
        Keyword = new SKColor(4, 0, 0), Type = new SKColor(5, 0, 0), Method = new SKColor(6, 0, 0),
        Number = new SKColor(7, 0, 0), Operator = new SKColor(8, 0, 0), Attribute = new SKColor(9, 0, 0),
        GutterForeground = new SKColor(10, 0, 0), Cursor = new SKColor(11, 0, 0),
        SelectionBackground = new SKColor(12, 0, 0)
    };

    private static readonly SyntaxProvider P = new();

    private static bool Has(string file, string text, string expected, SKColor color)
    {
        foreach (var (pattern, c) in P.GetRulesForFile(file, T))
            if (c == color && Regex.Matches(text, pattern).Any(m => m.Value == expected)) return true;
        return false;
    }

    [Theory]
    [InlineData("a.cs", "C#")] [InlineData("A.CS", "C#")]
    [InlineData("a.html", "HTML")] [InlineData("a.htm", "HTML")]
    [InlineData("a.css", "CSS")] [InlineData("a.js", "JavaScript")]
    [InlineData("a.razor", "Razor")] [InlineData("a.cshtml", "Razor")]
    [InlineData("a.xml", "XML/Project")] [InlineData("a.csproj", "XML/Project")] [InlineData("a.props", "XML/Project")]
    [InlineData("a.json", "JSON")] [InlineData("a.rhex", "JSON")]
    [InlineData("a.gcode", "G-Code")] [InlineData("a.nc", "G-Code")] [InlineData("a.cnc", "G-Code")] [InlineData("a.tap", "G-Code")]
    [InlineData("a.txt", "Plain Text")] [InlineData("noext", "Plain Text")]
    [InlineData(null, "Plain Text")] [InlineData("", "Plain Text")]
    [InlineData("/x/y.z/arquivo.cs", "C#")]
    public void GetLanguageName_ByExtension(string? file, string expected)
        => Assert.Equal(expected, P.GetLanguageName(file));

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("a.txt")] [InlineData("README")]
    public void UnknownOrEmptyPath_NoRules(string? file) => Assert.Empty(P.GetRulesForFile(file, T));

    [Fact]
    public void KnownExtension_HasRules_AndUsesThemeColors()
    {
        var dark = P.GetRulesForFile("a.cs", EditorTheme.Dark);
        var light = P.GetRulesForFile("a.cs", EditorTheme.Light);
        Assert.NotEmpty(dark);
        Assert.Equal(dark.Count, light.Count);
        Assert.Contains(dark, r => r.color == EditorTheme.Dark.Keyword);
        Assert.Contains(light, r => r.color == EditorTheme.Light.Keyword);
    }

    [Fact]
    public void AllPatterns_AreValidRegex()
    {
        foreach (var f in new[] { "a.cs", "a.html", "a.css", "a.js", "a.razor", "a.xml", "a.json", "a.gcode" })
            foreach (var (pattern, _) in P.GetRulesForFile(f, T))
                Regex.Match("sample <a b=\"c\"> { } 12 // x", pattern);
    }

    // --- C# ---
    [Fact] public void CSharp_Keyword() => Assert.True(Has("a.cs", "public class Foo", "class", T.Keyword));
    [Fact] public void CSharp_LineComment() => Assert.True(Has("a.cs", "int x; // hi", "// hi", T.Comment));
    [Fact] public void CSharp_BlockComment() => Assert.True(Has("a.cs", "/* a b */", "/* a b */", T.Comment));
    [Fact] public void CSharp_String() => Assert.True(Has("a.cs", "var s = \"abc\";", "\"abc\"", T.String));
    [Fact] public void CSharp_Number() => Assert.True(Has("a.cs", "x = 3.14;", "3.14", T.Number));
    [Fact] public void CSharp_Type_UppercaseNotFollowedByParen() => Assert.True(Has("a.cs", "List items", "List", T.Type));
    [Fact] public void CSharp_Method() => Assert.True(Has("a.cs", "Console.WriteLine(x)", "WriteLine", T.Method));
    [Fact] public void CSharp_Attribute() => Assert.True(Has("a.cs", "[Fact]", "[Fact]", T.Attribute));
    [Fact] public void CSharp_Operator() => Assert.True(Has("a.cs", "a + b", "+", T.Operator));
    [Fact] public void CSharp_KeywordNotInsideIdentifier() => Assert.False(Has("a.cs", "classify", "class", T.Keyword));

    // --- JS ---
    [Fact] public void Js_Keyword() => Assert.True(Has("a.js", "const a = 1", "const", T.Keyword));
    [Fact] public void Js_Comment() => Assert.True(Has("a.js", "a // c", "// c", T.Comment));
    [Fact] public void Js_StringsBothQuotes()
    {
        Assert.True(Has("a.js", "x = 'a'", "'a'", T.String));
        Assert.True(Has("a.js", "x = \"a\"", "\"a\"", T.String));
    }
    [Fact] public void Js_Literals_UseNumberColor() => Assert.True(Has("a.js", "x = true", "true", T.Number));
    [Fact] public void Js_FunctionCall_Method() => Assert.True(Has("a.js", "run(1)", "run", T.Method));

    // --- JSON ---
    [Fact] public void Json_KeyUsesTypeColor() => Assert.True(Has("a.json", "{\"name\": \"x\"}", "\"name\"", T.Type));
    [Fact] public void Json_ValueUsesStringColor() => Assert.True(Has("a.json", "{\"name\": \"x\"}", "\"x\"", T.String));
    [Fact] public void Json_Literals() => Assert.True(Has("a.json", "{\"a\": null}", "null", T.Keyword));
    [Fact] public void Json_Number() => Assert.True(Has("a.json", "{\"a\": 42}", "42", T.Number));

    // --- XML ---
    [Fact] public void Xml_Tag() => Assert.True(Has("a.csproj", "<Project Sdk=\"x\">", "<Project", T.Keyword));
    [Fact] public void Xml_Attribute() => Assert.True(Has("a.xml", "<a b=\"c\">", "b=", T.Type));
    [Fact] public void Xml_AttributeValue() => Assert.True(Has("a.xml", "<a b=\"c\">", "\"c\"", T.String));

    // --- HTML ---
    [Fact] public void Html_TagName() => Assert.True(Has("a.html", "<div class=\"a\">", "div", T.Keyword));
    [Fact] public void Html_ClosingTagName() => Assert.True(Has("a.html", "</div>", "/div", T.Keyword));
    [Fact] public void Html_AttributeName() => Assert.True(Has("a.html", "<div class=\"a\">", "class", T.Type));
    [Fact] public void Html_AttributeValue() => Assert.True(Has("a.html", "<div class=\"a\">", "\"a\"", T.String));
    [Fact] public void Html_Punctuation_UsesGutterForeground() => Assert.True(Has("a.html", "<div>", "<", T.GutterForeground));
    [Fact] public void Html_IncludesEmbeddedJsRules() => Assert.True(Has("a.htm", "let a", "let", T.Keyword));

    // --- Razor ---
    [Fact] public void Razor_AtDirective() => Assert.True(Has("a.razor", "@page", "@page", T.Keyword));
    [Fact] public void Razor_Tag() => Assert.True(Has("a.cshtml", "<h1>", "h1", T.Keyword));
    [Fact] public void Razor_CodeBlockOpen_UsesCursorColor() => Assert.True(Has("a.razor", "@{", "@{", T.Cursor));
    [Fact] public void Razor_String() => Assert.True(Has("a.razor", "<a href=\"x\">", "\"x\"", T.String));

    // --- CSS ---
    [Fact] public void Css_Property() => Assert.True(Has("a.css", "color: red;", "color", T.Keyword));
    // Caracterizacao: o valor casa com o espaco inicial (lookbehind ":\s*" nao consome o espaco).
    [Fact] public void Css_Value_IncludesLeadingSpace() => Assert.True(Has("a.css", "color: red;", " red", T.String));
    [Fact] public void Css_Selector() => Assert.True(Has("a.css", ".box { }", ".box", T.Method));
    [Fact] public void Css_Comment() => Assert.True(Has("a.css", "/* x */", "/* x */", T.Comment));

    // --- G-Code ---
    [Fact] public void GCode_Command() => Assert.True(Has("a.gcode", "G01 X10", "G01", T.Keyword));
    [Fact] public void GCode_Axis() => Assert.True(Has("a.nc", "G01 X10.5", "X10.5", T.Type));
    [Fact] public void GCode_Tool() => Assert.True(Has("a.cnc", "T1 M06", "T1", T.Method));
    [Fact] public void GCode_ParenComment() => Assert.True(Has("a.tap", "(start) G0", "(start)", T.Comment));
    [Fact] public void GCode_SemicolonComment() => Assert.True(Has("a.gcode", "G0 ; go", "; go", T.Comment));

    // Caracterizacao (ver ACHADOS T2): a regra de comentario de HTML/XML tem padrao vazio.
    [Theory]
    [InlineData("a.html")] [InlineData("a.xml")]
    public void MarkupComment_RuleHasEmptyPattern_SoCommentsAreNotHighlighted(string file)
    {
        var rules = P.GetRulesForFile(file, T);
        Assert.Contains(rules, r => r.pattern == "" && r.color == T.Comment);
        Assert.False(Has(file, "<!-- c -->", "<!-- c -->", T.Comment));
    }
}
