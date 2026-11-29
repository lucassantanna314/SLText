using SLText.Core.Abstractions;

namespace SLText.Testing.Fakes;

/// <summary>Sistema de arquivos em memória. Escrever exige que a pasta pai exista (como o real).</summary>
public class FakeFileSystem : IFileSystem
{
    private readonly Dictionary<string, string> _files = new();
    private readonly HashSet<string> _dirs = new();

    /// <summary>Se definido, WriteAllText lança esta exceção.</summary>
    public Exception? WriteFailure { get; set; }
    public List<(string Path, string Contents)> Writes { get; } = new();

    public IReadOnlyDictionary<string, string> Files => _files;

    public FakeFileSystem AddDirectory(string path) { _dirs.Add(path); return this; }

    public FakeFileSystem AddFile(string path, string contents = "")
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) _dirs.Add(dir);
        _files[path] = contents;
        return this;
    }

    public string ReadAllText(string path) =>
        _files.TryGetValue(path, out var c) ? c : throw new FileNotFoundException(path);

    public void WriteAllText(string path, string contents)
    {
        if (WriteFailure != null) throw WriteFailure;
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !_dirs.Contains(dir))
            throw new DirectoryNotFoundException(dir);
        _files[path] = contents;
        Writes.Add((path, contents));
    }

    public bool FileExists(string path) => _files.ContainsKey(path);
    public bool DirectoryExists(string path) => _dirs.Contains(path);

    public void CreateDirectory(string path) => _dirs.Add(path);

    public string[] GetFileSystemEntries(string directory)
    {
        if (!_dirs.Contains(directory)) throw new DirectoryNotFoundException(directory);
        var prefix = directory.TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
        return _files.Keys.Concat(_dirs)
            .Where(p => p.StartsWith(prefix, StringComparison.Ordinal) && p.IndexOfAny(new[] { '/', '\\' }, prefix.Length) < 0)
            .Distinct().ToArray();
    }

    public string[] FindFiles(string root, string fileName)
    {
        var prefix = root.TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
        return _files.Keys
            .Where(p => p.StartsWith(prefix, StringComparison.Ordinal) && Path.GetFileName(p) == fileName)
            .ToArray();
    }
}
