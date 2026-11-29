using SLText.Core.Editing;
using SLText.Core.Engine.Model;
using SLText.Testing.Builders;

namespace SLText.Core.Tests.Editing;

public class SearchTests
{
    [Fact]
    public void FindNext_TermAtEndOfLine()
    {
        var b = TextBufferBuilder.With("abc foo\nxyz");
        Assert.Equal((0, 4), b.FindNext("foo", 0, 0));
        Assert.Equal((0, 4), b.FindNext("foo", 0, 4));
    }

    [Fact]
    public void FindNext_MultipleOnSameLine_PicksNextAfterStart()
    {
        var b = TextBufferBuilder.With("foo foo foo");
        Assert.Equal((0, 4), b.FindNext("foo", 0, 1));
        Assert.Equal((0, 8), b.FindNext("foo", 0, 5));
    }

    [Fact]
    public void FindNext_Wrap_PicksFirstOccurrenceInDocument()
    {
        var b = TextBufferBuilder.With("x foo foo\nabc");
        Assert.Equal((0, 2), b.FindNext("foo", 1, 0));
        Assert.Equal((0, 2), b.FindNext("foo", 0, 9));
    }

    [Fact]
    public void FindNext_Wrap_OnlyOccurrenceBeforeStart()
    {
        var b = TextBufferBuilder.With("a\nfoo\nb\nc");
        Assert.Equal((1, 0), b.FindNext("foo", 3, 0));
        Assert.Equal((1, 0), b.FindNext("foo", 1, 1));
    }

    [Fact]
    public void FindNext_MultiLine_SkipsLinesWithoutMatch()
    {
        var b = TextBufferBuilder.With("a\n\nb\nxFoO");
        Assert.Equal((3, 1), b.FindNext("foo", 0, 0));
    }

    [Fact]
    public void FindNext_InvalidStartLine_Clamps()
    {
        var b = TextBufferBuilder.With("foo\nbar");
        Assert.Equal((0, 0), b.FindNext("foo", 99, 99));
        Assert.Equal((0, 0), b.FindNext("foo", -3, -3));
        Assert.Null(b.FindNext("zzz", 99, 0));
    }

    [Fact]
    public void FindNext_SingleMatchAtStart_ReturnsItself()
    {
        var b = TextBufferBuilder.With("foo");
        Assert.Equal((0, 0), b.FindNext("foo", 0, 0));
        Assert.Equal((0, 0), b.FindNext("foo", 0, 1));
    }

    [Fact]
    public void Session_FindAll_ThenNextPrevious_WrapAround()
    {
        var b = TextBufferBuilder.With("foo\nbar FOO\nfoo");
        var s = new SearchSession(b);
        s.SetTerm("foo");
        Assert.Equal(3, s.Results.Count);
        Assert.Equal(-1, s.CurrentIndex);

        Assert.Equal(new SearchResult(0, 0, 3), s.Next());
        Assert.Equal(new SearchResult(1, 4, 3), s.Next());
        Assert.Equal(new SearchResult(2, 0, 3), s.Next());
        Assert.Equal(new SearchResult(0, 0, 3), s.Next());
        Assert.Equal(new SearchResult(2, 0, 3), s.Previous());
        Assert.Equal(new SearchResult(1, 4, 3), s.Previous());
    }

    [Fact]
    public void Session_Previous_FromNoSelection_GoesToLast()
    {
        var s = new SearchSession(TextBufferBuilder.With("foo foo"));
        s.SetTerm("foo");
        Assert.Equal(new SearchResult(0, 4, 3), s.Previous());
    }

    [Fact]
    public void Session_MoveToNearest_SelectsFirstAtOrAfterPosition()
    {
        var s = new SearchSession(TextBufferBuilder.With("foo\nfoo\nfoo"));
        s.SetTerm("foo");
        Assert.Equal(new SearchResult(1, 0, 3), s.MoveToNearest(0, 1));
        Assert.Equal(1, s.CurrentIndex);
        Assert.Equal(new SearchResult(0, 0, 3), s.MoveToNearest(2, 1)); // wrap
    }

    [Fact]
    public void Session_NoResults_NextReturnsNull()
    {
        var s = new SearchSession(TextBufferBuilder.With("abc"));
        s.SetTerm("zzz");
        Assert.Null(s.Next());
        Assert.Null(s.Previous());
        Assert.Null(s.Current);
        s.SetTerm("");
        Assert.Empty(s.Results);
    }

    [Fact]
    public void Session_Refresh_ReflectsBufferChanges()
    {
        var b = TextBufferBuilder.With("foo");
        var s = new SearchSession(b);
        s.SetTerm("foo");
        b.Insert(0, 3, " foo");
        s.Refresh();
        Assert.Equal(2, s.Results.Count);
    }
}
