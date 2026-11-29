using SLText.Core.Engine.Model;

namespace SLText.Core.Tests.Files;

public sealed class FileNodeTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sltext-f1c-" + Guid.NewGuid().ToString("N"));

    public FileNodeTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void Directory_IsDetectedAndNamed()
    {
        var node = new FileNode(_dir, 2);
        Assert.True(node.IsDirectory);
        Assert.Equal(Path.GetFileName(_dir), node.Name);
        Assert.Equal(_dir, node.FullPath);
        Assert.Equal(2, node.Level);
    }

    [Fact]
    public void ExistingFile_IsNotDirectory()
    {
        var f = Path.Combine(_dir, "a.cs");
        File.WriteAllText(f, "");
        var node = new FileNode(f);
        Assert.False(node.IsDirectory);
        Assert.Equal("a.cs", node.Name);
        Assert.Equal(0, node.Level);
    }

    [Fact]
    public void NonExistingPath_IsNotDirectory_AndDefaultsAreFalseEmpty()
    {
        var node = new FileNode(Path.Combine(_dir, "nada"));
        Assert.False(node.IsDirectory);
        Assert.False(node.IsExpanded);
        Assert.False(node.IsSelected);
        Assert.Empty(node.Children);
    }
}
