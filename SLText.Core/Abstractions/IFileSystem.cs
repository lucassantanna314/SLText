namespace SLText.Core.Abstractions;

/// <summary>Acesso a arquivos/pastas; o Core nunca usa File/Directory diretamente.</summary>
public interface IFileSystem
{
    string ReadAllText(string path);
    void WriteAllText(string path, string contents);
    bool FileExists(string path);
    bool DirectoryExists(string path);
}
