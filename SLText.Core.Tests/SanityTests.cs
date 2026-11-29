using SLText.Testing.Builders;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests;

public class SanityTests
{
    [Fact]
    public void TextBufferBuilder_LoadsLines()
    {
        var buffer = TextBufferBuilder.With("a\nb");
        Assert.Equal(2, buffer.LineCount);
        Assert.Equal("b", buffer.GetLine(1));
    }

    [Fact]
    public void FakeDialogService_ReturnsQueuedAnswersAndRecordsCalls()
    {
        var dialog = new FakeDialogService().EnqueueAskToSave(true).EnqueueSaveFile("/tmp/x.txt");
        Assert.True(dialog.AskToSave("f.txt"));
        Assert.Equal("/tmp/x.txt", dialog.SaveFile("*.txt", "/tmp"));
        Assert.Null(dialog.OpenFile("*", "/"));
        Assert.Single(dialog.AskToSaveCalls);
        Assert.Single(dialog.OpenFileCalls);
    }
}
