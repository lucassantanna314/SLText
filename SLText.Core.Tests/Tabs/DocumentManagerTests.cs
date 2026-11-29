using SLText.Core.Documents;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Tabs;

public class DocumentManagerTests
{
    private static void Add(DocumentManager m, string? path = null) => m.Add(new EditorDocument(filePath: path));

    private static DocumentManager WithDocs(int n)
    {
        var m = new DocumentManager();
        for (int i = 0; i < n; i++) Add(m, $"/p/f{i}.txt");
        return m;
    }

    [Fact]
    public void New_IsEmpty_NoActiveDocument()
    {
        var m = new DocumentManager();
        Assert.Empty(m.Documents);
        Assert.Equal(-1, m.ActiveIndex);
        Assert.Null(m.ActiveOrNull);
        Assert.Throws<InvalidOperationException>(() => m.Active);
    }

    [Fact]
    public void Add_ActivatesNewDocument()
    {
        var m = WithDocs(3);
        Assert.Equal(3, m.Documents.Count);
        Assert.Equal(2, m.ActiveIndex);
        Assert.Same(m.Documents[2], m.Active);
        Assert.Equal("/p/f2.txt", m.Active.FilePath);
    }

    [Fact]
    public void Add_WithoutPath_HasNullPath()
    {
        var m = new DocumentManager();
        Add(m);
        Assert.Null(m.Active.FilePath);
    }

    [Fact]
    public void Close_InvalidIndex_IsNoOp()
    {
        var m = WithDocs(2);
        m.Close(-1); m.Close(2);
        Assert.Equal(2, m.Documents.Count);
        Assert.Equal(1, m.ActiveIndex);
    }

    [Fact]
    public void Close_Last_ResetsActiveToMinusOne()
    {
        var m = WithDocs(1);
        m.Close(0);
        Assert.Equal(-1, m.ActiveIndex);
        Assert.Null(m.ActiveOrNull);
    }

    [Fact]
    public void Close_ActiveLast_MovesActiveToNewLast()
    {
        var m = WithDocs(3);
        m.Close(2);
        Assert.Equal(1, m.ActiveIndex);
    }

    [Fact]
    public void Close_ActiveInMiddle_KeepsIndex_SoNextDocumentBecomesActive()
    {
        var m = WithDocs(3);
        m.Select(1);
        var next = m.Documents[2];
        m.Close(1);
        Assert.Equal(1, m.ActiveIndex);
        Assert.Same(next, m.Active);
    }

    [Fact]
    public void Close_BeforeActive_AtEnd_KeepsSameDocument()
    {
        var m = WithDocs(3);
        var oldActive = m.Active;
        m.Close(0);
        Assert.Equal(1, m.ActiveIndex);
        Assert.Same(oldActive, m.Active);
    }

    [Fact]
    public void Close_BeforeActive_NotAtEnd_KeepsSameDocument()
    {
        // Mudança de comportamento (ACHADOS F1a #9 corrigido): o índice ativo é decrementado.
        var m = WithDocs(4);
        m.Select(2);
        var oldActive = m.Active;
        m.Close(0);
        Assert.Equal(1, m.ActiveIndex);
        Assert.Same(oldActive, m.Active);
    }

    [Fact]
    public void Close_AfterActive_KeepsActive()
    {
        var m = WithDocs(3);
        m.Select(0);
        var active = m.Active;
        m.Close(2);
        Assert.Same(active, m.Active);
    }

    [Fact]
    public void Next_Cycles()
    {
        var m = WithDocs(3);
        m.Select(0);
        m.Next(); Assert.Equal(1, m.ActiveIndex);
        m.Next(); Assert.Equal(2, m.ActiveIndex);
        m.Next(); Assert.Equal(0, m.ActiveIndex);
    }

    [Fact]
    public void Previous_Cycles()
    {
        var m = WithDocs(3);
        m.Select(0);
        m.Previous(); Assert.Equal(2, m.ActiveIndex);
        m.Previous(); Assert.Equal(1, m.ActiveIndex);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void NextPrevious_WithZeroOrOneDocument_NoOp(int n)
    {
        var m = WithDocs(n);
        var idx = m.ActiveIndex;
        m.Next(); m.Previous();
        Assert.Equal(idx, m.ActiveIndex);
    }

    [Fact]
    public void Select_ClampsIndex()
    {
        var m = WithDocs(3);
        m.Select(99); Assert.Equal(2, m.ActiveIndex);
        m.Select(-5); Assert.Equal(0, m.ActiveIndex);
    }

    [Fact]
    public void Select_OnEmptyManager_IsNoOp()
    {
        // Mudança de comportamento (ACHADOS F1a #10 corrigido): antes lançava ArgumentException.
        var m = new DocumentManager();
        m.Select(0);
        Assert.Equal(-1, m.ActiveIndex);
    }

    [Fact]
    public void AddAfterCloseAll_WorksAgain()
    {
        var m = WithDocs(2);
        m.Close(0); m.Close(0);
        Add(m, "/x.txt");
        Assert.Equal(0, m.ActiveIndex);
    }

    [Fact]
    public void Replace_SwapsDocumentAndNotifiesWhenActive()
    {
        var m = WithDocs(1);
        var old = m.Active;
        var seen = new List<EditorDocument?>();
        m.ActiveChanged += seen.Add;
        var doc = new EditorDocument(filePath: "/n.txt");
        m.Replace(0, doc);
        Assert.Same(doc, m.Active);
        Assert.Equal(new[] { doc }, seen);
        old.IsDirty = true;  // documento removido não notifica mais
    }

    [Fact]
    public void FindByPath_And_IndexOf()
    {
        var m = WithDocs(3);
        var d = m.FindByPath("/p/f1.txt");
        Assert.NotNull(d);
        Assert.Equal(1, m.IndexOf(d!));
        Assert.Null(m.FindByPath("/nope"));
    }

    // ---------- eventos ----------

    [Fact]
    public void ActiveChanged_FiresOnlyWhenActiveIdentityChanges()
    {
        var m = new DocumentManager();
        var seen = new List<EditorDocument?>();
        m.ActiveChanged += seen.Add;

        Add(m, "/a"); Add(m, "/b");
        Assert.Equal(2, seen.Count);

        m.Select(1);                 // já ativa
        m.Select(0);
        m.Close(1);                  // fecha não-ativa: sem mudança
        Assert.Equal(3, seen.Count);

        m.Close(0);                  // fecha a última: ativa vira null
        Assert.Equal(4, seen.Count);
        Assert.Null(seen[^1]);
    }

    [Fact]
    public void Close_BeforeActive_DoesNotFireActiveChanged()
    {
        var m = WithDocs(3);
        int fired = 0;
        m.ActiveChanged += _ => fired++;
        m.Close(0);
        Assert.Equal(0, fired);
    }

    [Fact]
    public void DocumentDirtyChanged_ForwardsOnlyRealChanges_AndStopsAfterClose()
    {
        var m = WithDocs(2);
        var seen = new List<EditorDocument>();
        m.DocumentDirtyChanged += seen.Add;
        var doc = m.Documents[0];

        doc.IsDirty = true;
        doc.IsDirty = true;   // sem mudança
        doc.IsDirty = false;
        Assert.Equal(new[] { doc, doc }, seen);

        m.Close(0);
        doc.IsDirty = true;
        Assert.Equal(2, seen.Count);
    }
}

public class EditorDocumentTests
{
    [Fact]
    public void Title_NoPath_IsNewFile()
    {
        Assert.Equal("New File", new EditorDocument().Title);
        Assert.Equal("New File", new EditorDocument(filePath: "").Title);
    }

    [Fact]
    public void Title_IsFileName_AndFollowsPathChange()
    {
        var d = new EditorDocument(filePath: "/x/y/a.cs");
        Assert.Equal("a.cs", d.Title);
        d.FilePath = "/a/b.txt";
        Assert.Equal("b.txt", d.Title);
    }

    [Fact]
    public void Defaults()
    {
        var d = new EditorDocument();
        Assert.False(d.IsDirty);
        Assert.Equal(0f, d.SavedScrollX);
        Assert.Equal(0f, d.SavedScrollY);
        Assert.False(string.IsNullOrEmpty(d.Id));
    }

    [Fact]
    public void Id_IsUniquePerDocument() => Assert.NotEqual(new EditorDocument().Id, new EditorDocument().Id);

    [Fact]
    public void EachDocument_OwnsItsUndoManager()
    {
        var a = new EditorDocument();
        var b = new EditorDocument();
        Assert.NotSame(a.Undo, b.Undo);
        Assert.NotSame(a.Buffer, b.Buffer);
    }
}

public class DocumentFactoryTests
{
    [Fact]
    public void Create_WithoutPath_IsEmptyUntitled()
    {
        var doc = new DocumentFactory(new FakeFileSystem()).Create();
        Assert.Null(doc.FilePath);
        Assert.Equal("", doc.Buffer.GetAllText());
        Assert.False(doc.IsDirty);
    }

    [Fact]
    public void Create_ExistingFile_LoadsAndNormalizesTabsToFourSpaces()
    {
        var fs = new FakeFileSystem().AddFile("/p/a.cs", "\tx\n\t\ty");
        var doc = new DocumentFactory(fs).Create("/p/a.cs");
        Assert.Equal("/p/a.cs", doc.FilePath);
        Assert.Equal(new[] { "    x", "        y" }, doc.Buffer.GetLines());
    }

    [Fact]
    public void Create_MissingFile_IsEmptyButKeepsPath()
    {
        var doc = new DocumentFactory(new FakeFileSystem()).Create("/p/novo.txt");
        Assert.Equal("/p/novo.txt", doc.FilePath);
        Assert.Equal("", doc.Buffer.GetAllText());
    }

    [Fact]
    public void Create_EachCallGivesIndependentDocument()
    {
        var f = new DocumentFactory(new FakeFileSystem().AddFile("/a", "x"));
        Assert.NotSame(f.Create("/a").Buffer, f.Create("/a").Buffer);
    }
}
