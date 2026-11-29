using Silk.NET.Input;
using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

public class SearchControllerTests
{
    private static TestApp WithText(string text)
    {
        var t = TestApp.Create();
        t.App.Documents.Active.Buffer.LoadText(text);
        return t;
    }

    private static string? Selected(TestApp t)
    {
        var doc = t.App.Documents.Active;
        var r = doc.Cursor.GetSelectionRange();
        if (r == null) return null;
        var (sl, sc, el, ec) = r.Value;
        return $"{sl}:{sc}-{el}:{ec}";
    }

    [Fact]
    public void CtrlF_OpensSearch_AndClearsPreviousText()
    {
        var t = WithText("abc");
        var app = t.App;
        app.Search.Open();
        app.Search.TypeChar('a');
        app.Search.Close();

        app.Input.HandleShortcut(true, false, "F");

        Assert.True(app.Search.IsOpen);
        Assert.Equal("", app.Search.Term);
    }

    [Fact]
    public void TypingTerm_SelectsFirstMatch_CaseInsensitive()
    {
        var t = WithText("one\nTwo two\nthree TWO");
        t.App.Search.Open();
        t.App.Search.TypeChar('t');
        t.App.Search.TypeChar('w');
        t.App.Search.TypeChar('o');

        Assert.Equal("1:0-1:3", Selected(t));
        Assert.Equal((1, 3), (t.App.Documents.Active.Cursor.Line, t.App.Documents.Active.Cursor.Column));
    }

    [Fact]
    public void Backspace_RecomputesFromFirstMatch()
    {
        var t = WithText("xx\nfoo foobar");
        t.App.Search.Open();
        foreach (char c in "foob") t.App.Search.TypeChar(c);
        Assert.Equal("1:4-1:8", Selected(t));

        t.App.Search.Backspace();   // "foo"
        Assert.Equal("1:0-1:3", Selected(t));
    }

    [Fact]
    public void NoMatch_LeavesSelectionUntouched()
    {
        var t = WithText("abc");
        t.App.Search.Open();
        t.App.Search.TypeChar('z');
        Assert.Null(Selected(t));
    }

    [Fact]
    public void Enter_GoesToNextMatch_AndWrapsAround()
    {
        var t = WithText("a1\nb\na2");
        var app = t.App;
        app.Search.Open();
        app.Search.TypeChar('a');              // seleciona 0:0
        app.Search.Next();
        Assert.Equal("2:0-2:1", Selected(t));
        app.Search.Next();                     // volta ao início
        Assert.Equal("0:0-0:1", Selected(t));
    }

    [Fact]
    public void Enter_WithEmptyTerm_DoesNothing()
    {
        var t = WithText("abc");
        t.App.Search.Open();
        t.App.Search.Next();
        Assert.Null(Selected(t));
    }

    [Fact]
    public void Escape_ClosesAndClearsSelection()
    {
        var t = WithText("abc");
        t.App.Search.Open();
        t.App.Search.TypeChar('b');
        Assert.NotNull(Selected(t));

        t.App.Search.Close();

        Assert.False(t.App.Search.IsOpen);
        Assert.Null(Selected(t));
    }

    [Fact]
    public void Router_WhileSearchOpen_ConsumesCharsAndKeys()
    {
        var t = WithText("hello");
        var app = t.App;
        app.Search.Open();

        Assert.True(app.Router.RouteChar('l', false));
        Assert.Equal("l", app.Search.Term);
        Assert.Equal("hello", app.Documents.Active.Buffer.GetAllText());   // não digitou no editor

        Assert.True(app.Router.RouteKey(Key.Enter, false, false));
        Assert.True(app.Router.RouteKey(Key.Backspace, false, false));
        Assert.Equal("", app.Search.Term);

        Assert.True(app.Router.RouteKey(Key.Escape, false, false));
        Assert.False(app.Search.IsOpen);
    }

    [Fact]
    public void SwitchingTabs_DoesNotThrow_AndSearchStillWorksOnNewBuffer()
    {
        var t = WithText("aaa");
        var app = t.App;
        app.Search.Open();
        app.Search.TypeChar('a');
        app.Input.HandleShortcut(true, false, "N");   // nova aba vazia
        app.Documents.Active.Buffer.LoadText("zzz a");

        app.Search.Close();
        app.Search.Open();
        app.Search.TypeChar('z');
        Assert.Equal("0:0-0:1", Selected(t));
    }
}
