using SLText.Core.Commands.Helper;

namespace SLText.Core.Tests.Services;

public class SnippetProviderTests
{
    [Fact]
    public void Cw_ExpandsToConsoleWriteLine() =>
        Assert.Equal("Console.WriteLine(|);", SnippetProvider.GetSnippet("cw"));

    [Fact]
    public void Html5_IsFullDocument()
    {
        var s = SnippetProvider.GetSnippet("html5")!;
        Assert.StartsWith("<!DOCTYPE html>\n<html>", s);
        Assert.EndsWith("</html>", s);
        Assert.Contains("<title>|</title>", s);
    }

    [Theory]
    [InlineData("cw")] [InlineData("div")] [InlineData("a")] [InlineData("img")] [InlineData("ul")]
    [InlineData("html5")] [InlineData("script")] [InlineData("link")] [InlineData("flex")] [InlineData("media")]
    public void EverySnippet_HasExactlyOneCursorMarker(string key) =>
        Assert.Equal(1, SnippetProvider.GetSnippet(key)!.Count(c => c == '|'));

    [Theory]
    [InlineData("unknown")] [InlineData("")] [InlineData("CW")] [InlineData("Div")]
    public void UnknownOrDifferentCase_ReturnsNull(string key) =>
        Assert.Null(SnippetProvider.GetSnippet(key));
}
