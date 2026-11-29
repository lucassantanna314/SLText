using SLText.View.Services;

namespace SLText.View.Tests.Composition;

public class SystemFileSystemTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sltext_fs_" + Guid.NewGuid().ToString("N"));
    private readonly SystemFileSystem _fs = new();

    public SystemFileSystemTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void WriteRead_Roundtrip_AndExistence()
    {
        var f = Path.Combine(_dir, "a.txt");
        Assert.False(_fs.FileExists(f));
        _fs.WriteAllText(f, "olá");
        Assert.True(_fs.FileExists(f));
        Assert.True(_fs.DirectoryExists(_dir));
        Assert.Equal("olá", _fs.ReadAllText(f));
    }

    [Fact]
    public void Entries_AndFindFiles_AreListed()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "sub"));
        _fs.WriteAllText(Path.Combine(_dir, "x.txt"), "1");
        _fs.WriteAllText(Path.Combine(_dir, "sub", "x.txt"), "2");
        Assert.Equal(2, _fs.GetFileSystemEntries(_dir).Length);
        Assert.Equal(2, _fs.FindFiles(_dir, "x.txt").Length);
    }
}
