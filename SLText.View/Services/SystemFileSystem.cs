using SLText.Core.Abstractions;

namespace SLText.View.Services;

public class SystemFileSystem : IFileSystem
{
    public string ReadAllText(string path) => File.ReadAllText(path);
    public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents);
    public bool FileExists(string path) => File.Exists(path);
    public bool DirectoryExists(string path) => Directory.Exists(path);
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);
    public string[] GetFileSystemEntries(string directory) => Directory.GetFileSystemEntries(directory);
    public string[] FindFiles(string root, string fileName) => Directory.GetFiles(root, fileName, SearchOption.AllDirectories);
}
