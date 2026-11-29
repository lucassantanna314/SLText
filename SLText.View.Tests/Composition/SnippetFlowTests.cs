using Silk.NET.Input;

namespace SLText.View.Tests.Composition;

public class SnippetFlowTests
{
    [Fact]
    public void Tab_AfterCw_InCsFile_ExpandsConsoleWriteLine()
    {
        var t = TestApp.Create("/p/a.cs", x => { x.Fs.AddDirectory("/p"); x.Fs.AddFile("/p/a.cs", ""); });
        var app = t.App;
        app.Type("cw");
        app.Key(Key.Tab);
        Assert.Contains("Console.WriteLine(", app.Text());
    }

    [Fact]
    public void Tab_AfterPlainWord_InsertsFourSpaces()
    {
        var app = TestApp.Create(null, x => x.Fs.AddDirectory("/p")).App;
        app.Type("zzz");
        app.Key(Key.Tab);
        Assert.Equal("zzz    ", app.Text());
    }
}
