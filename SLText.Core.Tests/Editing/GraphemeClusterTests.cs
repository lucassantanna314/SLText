using SLText.Core.Commands;
using SLText.Core.Engine;
using static SLText.Core.Tests.Commands.CommandTestHelper;

namespace SLText.Core.Tests.Editing;

/// <summary>Cursor, seleção e apagar operam em fronteiras de grapheme cluster (colunas continuam UTF-16).</summary>
public class GraphemeClusterTests
{
    private const string Smile = "😀";            // 2 chars
    private const string Family = "👨‍👩‍👧";      // 8 chars (ZWJ)
    private const string Flag = "🇧🇷";            // 4 chars
    private const string Accent = "é";      // 2 chars

    public static IEnumerable<object[]> Clusters => new[]
    {
        new object[] { Smile }, new object[] { Family }, new object[] { Flag }, new object[] { Accent },
        new object[] { "❤️" },
    };

    [Theory, MemberData(nameof(Clusters))]
    public void MoveRight_ThenLeft_StepsWholeCluster(string cluster)
    {
        var (_, c) = Setup("a" + cluster + "b", 0, 1);
        c.MoveRight();
        Assert.Equal(1 + cluster.Length, c.Column);
        c.MoveRight();
        Assert.Equal(2 + cluster.Length, c.Column);
        c.MoveLeft(); c.MoveLeft();
        Assert.Equal(1, c.Column);
        c.MoveLeft();
        Assert.Equal(0, c.Column);
    }

    [Theory, MemberData(nameof(Clusters))]
    public void SetPosition_InsideCluster_SnapsBack(string cluster)
    {
        var (_, c) = Setup("a" + cluster + "b");
        for (int k = 1; k < cluster.Length; k++)
        {
            c.SetPosition(0, 1 + k);
            Assert.Equal(1, c.Column);
        }
        c.SetPosition(0, 1 + cluster.Length);
        Assert.Equal(1 + cluster.Length, c.Column);
    }

    [Fact]
    public void TwoFlags_AreTwoClusters()
    {
        var (_, c) = Setup(Flag + Flag);
        c.MoveRight(); Assert.Equal(4, c.Column);
        c.MoveRight(); Assert.Equal(8, c.Column);
    }

    [Fact]
    public void LineStartAndEnd_AreNoOpsAndWrap()
    {
        var (_, c) = Setup(Smile + "\n" + Smile);
        c.MoveLeft(); Assert.Equal((0, 0), (c.Line, c.Column));
        c.MoveRight(); c.MoveRight();
        Assert.Equal((1, 0), (c.Line, c.Column));
        c.MoveLeft();
        Assert.Equal((0, 2), (c.Line, c.Column));
        c.MoveDown(); c.MoveRight(); c.MoveRight();
        Assert.Equal((1, 2), (c.Line, c.Column));
    }

    [Fact]
    public void SetSelection_SnapsBothEnds()
    {
        var (_, c) = Setup("a" + Family + "b");
        c.SetSelection(0, 3, 0, 5);
        Assert.Equal((0, 1, 0, 1), c.GetSelectionRange()!.Value);
        c.SetSelection(0, 1, 0, 1 + Family.Length);
        Assert.Equal((0, 1, 0, 1 + Family.Length), c.GetSelectionRange()!.Value);
    }

    [Fact]
    public void UpDown_KeepsDesiredColumn_AndSnapsOnEmojiLine()
    {
        var (_, c) = Setup("abcdef\na" + Smile + Smile + "\nabcdef", 0, 3);
        c.MoveDown();
        Assert.Equal((1, 3), (c.Line, c.Column)); // 3 é fronteira (entre os dois emoji)
        c.SetPosition(0, 2);
        c.MoveDown();
        Assert.Equal(1, c.Column); // 2 cai dentro do 1º emoji -> encaixa para trás
        c.MoveDown();
        Assert.Equal(2, c.Column); // desired (2) volta a valer em linha ASCII
    }

    [Fact]
    public void Backspace_RemovesWholeCluster()
    {
        foreach (var cl in new[] { Smile, Family, Flag, Accent })
        {
            var (b, c) = Setup("a" + cl + "b", 0, 1 + cl.Length);
            new BackspaceCommand(b, c).Execute();
            Assert.Equal("ab", Text(b));
            Assert.Equal(1, c.Column);
        }
    }

    [Fact]
    public void Delete_RemovesWholeCluster()
    {
        foreach (var cl in new[] { Smile, Family, Flag, Accent })
        {
            var (b, c) = Setup("a" + cl + "b", 0, 1);
            new DeleteCommand(b, c).Execute();
            Assert.Equal("ab", Text(b));
            Assert.Equal(1, c.Column);
        }
    }

    [Fact]
    public void Backspace_Delete_UndoRedo_RestoreText()
    {
        var (b, c) = Setup("a" + Family + "b", 0, 1 + Family.Length);
        var bs = new BackspaceCommand(b, c);
        bs.Execute();
        bs.Undo();
        Assert.Equal("a" + Family + "b", Text(b));
        Assert.Equal(1 + Family.Length, c.Column);
        bs.Execute();
        Assert.Equal("ab", Text(b));

        var (b2, c2) = Setup("a" + Flag + "b", 0, 1);
        var del = new DeleteCommand(b2, c2);
        del.Execute();
        del.Undo();
        Assert.Equal("a" + Flag + "b", Text(b2));
        Assert.Equal(1, c2.Column);
    }

    [Fact]
    public void Backspace_AtLineStart_JoinsLines_WithEmojiBefore()
    {
        var (b, c) = Setup(Smile + "\nx", 1, 0);
        new BackspaceCommand(b, c).Execute();
        Assert.Equal(Smile + "x", Text(b));
        Assert.Equal((0, 2), (c.Line, c.Column));
    }

    [Fact]
    public void DeleteWordLeft_DoesNotSplitCluster()
    {
        var (b, c) = Setup("foo " + Accent + Smile, 0, 4 + Accent.Length + Smile.Length);
        new DeleteWordLeftCommand(c, b).Execute();
        var t = Text(b);
        Assert.DoesNotContain(Smile, t);
        Assert.Equal(t, t.Normalize()); // nada de acento órfão/surrogate solto
        Assert.Equal(c.Column, t.Length);
    }

    [Fact]
    public void MoveWordRight_OverAccent_AdvancesAndStopsOnBoundary()
    {
        var (b, c) = Setup("éé x", 0, 0);
        new MoveWordRightCommand(c, b).Execute();
        Assert.True(c.Column > 0);
        Assert.Equal(c.Column, GraphemeBoundaries.Snap(b.GetLineSpan(0), c.Column));
    }

    [Fact]
    public void MoveWordLeft_LandsOnBoundary()
    {
        var (b, c) = Setup("ab " + Smile + Smile, 0, 3 + 4);
        new MoveWordLeftCommand(c, b).Execute();
        Assert.Equal(c.Column, GraphemeBoundaries.Snap(b.GetLineSpan(0), c.Column));
    }

    [Fact]
    public void DeleteSelection_WithSnappedClusters()
    {
        var (b, c) = Setup("a" + Family + "b");
        c.SetSelection(0, 3, 0, 1 + Family.Length); // início encaixa em 1
        new DeleteSelectionCommand(b, c).Execute();
        Assert.Equal("ab", Text(b));
    }

    [Fact]
    public void Boundaries_AsciiFastPath_AndEdges()
    {
        var s = "hello".AsSpan();
        Assert.Equal(3, GraphemeBoundaries.Snap(s, 3));
        Assert.Equal(4, GraphemeBoundaries.Next(s, 3));
        Assert.Equal(2, GraphemeBoundaries.Prev(s, 3));
        Assert.Equal(5, GraphemeBoundaries.Next(s, 5));
        Assert.Equal(0, GraphemeBoundaries.Prev(s, 0));
        Assert.Equal(5, GraphemeBoundaries.Snap(s, 99));
    }

    [Fact]
    public void LoneSurrogate_DoesNotThrow()
    {
        var (b, c) = Setup("a\uD83Db");
        c.MoveRight(); c.MoveRight(); c.MoveRight();
        c.MoveLeft(); c.MoveLeft();
        new BackspaceCommand(b, c).Execute();
        Assert.Equal("\uD83Db", Text(b));
    }
}
