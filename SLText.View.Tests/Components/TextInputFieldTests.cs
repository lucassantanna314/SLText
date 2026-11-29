using SLText.Testing.Fakes;
using SLText.View.Components;

namespace SLText.View.Tests.Components;

public class TextInputFieldTests
{
    [Fact]
    public void Insert_AppendsAndMovesCaret()
    {
        var f = new TextInputField();
        f.Insert("a"); f.Insert("bc");
        Assert.Equal("abc", f.Text);
        Assert.Equal(3, f.Caret);
    }

    [Fact]
    public void Backspace_RemovesLastChar_AndReportsFalseWhenEmpty()
    {
        var f = new TextInputField();
        f.Insert("ab");
        Assert.True(f.Backspace());
        Assert.Equal("a", f.Text);
        Assert.True(f.Backspace());
        Assert.False(f.Backspace());
        Assert.Equal("", f.Text);
    }

    [Fact]
    public void Insert_Empty_DoesNothing()
    {
        var f = new TextInputField();
        int changes = 0;
        f.Changed += () => changes++;
        f.Insert("");
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Clear_ResetsTextAndCaret()
    {
        var f = new TextInputField();
        f.Insert("abc");
        f.Clear();
        Assert.True(f.IsEmpty);
        Assert.Equal(0, f.Caret);
    }

    [Fact]
    public void SetText_PutsCaretAtEnd()
    {
        var f = new TextInputField();
        f.SetText("hello");
        Assert.Equal(5, f.Caret);
    }

    [Fact]
    public void InsertAndBackspace_RespectCaretInMiddle()
    {
        var f = new TextInputField();
        f.SetText("ac");
        f.MoveCaret(-1);
        f.Insert("b");
        Assert.Equal("abc", f.Text);
        Assert.Equal(2, f.Caret);
        f.Backspace();
        Assert.Equal("ac", f.Text);
    }

    [Fact]
    public void MoveCaret_ClampsToBounds()
    {
        var f = new TextInputField();
        f.SetText("ab");
        f.MoveCaret(-10);
        Assert.Equal(0, f.Caret);
        f.MoveCaret(10);
        Assert.Equal(2, f.Caret);
    }

    [Fact]
    public void Paste_InsertsClipboard_FlatteningNewlines()
    {
        var clip = new FakeClipboard { Text = "a\r\nb\nc" };
        var f = new TextInputField();
        f.Insert(">");
        Assert.True(f.Paste(clip));
        Assert.Equal(">a b c", f.Text);
    }

    [Fact]
    public void Paste_EmptyClipboard_ReturnsFalse()
    {
        var f = new TextInputField();
        Assert.False(f.Paste(new FakeClipboard { Text = null }));
        Assert.False(f.Paste(new FakeClipboard { Text = "" }));
        Assert.True(f.IsEmpty);
    }

    [Fact]
    public void Apply_BackspaceFlag_DeletesOtherwiseInserts()
    {
        var f = new TextInputField();
        f.Apply("x", false);
        f.Apply("y", false);
        f.Apply("", true);
        Assert.Equal("x", f.Text);
    }

    [Fact]
    public void Changed_FiresOnEachMutation()
    {
        var f = new TextInputField();
        int changes = 0;
        f.Changed += () => changes++;
        f.Insert("a"); f.Backspace(); f.SetText("z"); f.Clear();
        Assert.Equal(4, changes);
    }
}
