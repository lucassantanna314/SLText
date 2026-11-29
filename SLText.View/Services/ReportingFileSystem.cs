using SLText.Core.Abstractions;

namespace SLText.View.Services;

/// <summary>
/// Decorator que avisa o usuário quando uma escrita falha. O Core engole a exceção ao salvar (o documento
/// continua sujo); a exceção é relançada para preservar esse contrato.
/// </summary>
public sealed class ReportingFileSystem : IFileSystem
{
    private readonly IFileSystem _inner;
    private readonly Action<string, Exception> _onWriteFailed;

    public ReportingFileSystem(IFileSystem inner, Action<string, Exception> onWriteFailed)
    {
        _inner = inner;
        _onWriteFailed = onWriteFailed;
    }

    public void WriteAllText(string path, string contents)
    {
        try { _inner.WriteAllText(path, contents); }
        catch (Exception ex)
        {
            _onWriteFailed(path, ex);
            throw;
        }
    }

    public string ReadAllText(string path) => _inner.ReadAllText(path);
    public bool FileExists(string path) => _inner.FileExists(path);
    public bool DirectoryExists(string path) => _inner.DirectoryExists(path);
    public void CreateDirectory(string path) => _inner.CreateDirectory(path);
    public string[] GetFileSystemEntries(string directory) => _inner.GetFileSystemEntries(directory);
    public string[] FindFiles(string root, string fileName) => _inner.FindFiles(root, fileName);
}
