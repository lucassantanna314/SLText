using SLText.Core.Engine.Model;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Files;

public sealed class FileNodeTests
{
    private const string Dir = "/proj";
    private readonly FakeFileSystem _fs = new FakeFileSystem().AddDirectory(Dir);

    [Fact]
    public void Directory_IsDetectedAndNamed()
    {
        var node = new FileNode(Dir, _fs, 2);
        Assert.True(node.IsDirectory);
        Assert.Equal("proj", node.Name);
        Assert.Equal(Dir, node.FullPath);
        Assert.Equal(2, node.Level);
    }

    [Fact]
    public void ExistingFile_IsNotDirectory()
    {
        var f = Dir + "/a.cs";
        _fs.AddFile(f);
        var node = new FileNode(f, _fs);
        Assert.False(node.IsDirectory);
        Assert.Equal("a.cs", node.Name);
        Assert.Equal(0, node.Level);
    }

    [Fact]
    public void NonExistingPath_IsNotDirectory_AndDefaultsAreFalseEmpty()
    {
        var node = new FileNode(Dir + "/nada", _fs);
        Assert.False(node.IsDirectory);
        Assert.False(node.IsExpanded);
        Assert.False(node.IsSelected);
        Assert.Empty(node.Children);
    }
}
