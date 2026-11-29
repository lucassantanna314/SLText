namespace SLText.Core.Abstractions;

/// <summary>Acesso a arquivos/pastas; o Core nunca usa File/Directory diretamente.</summary>
public interface IFileSystem
{
    string ReadAllText(string path);
    void WriteAllText(string path, string contents);
    bool FileExists(string path);
    bool DirectoryExists(string path);
    /// <summary>Cria a pasta (e as intermediárias); não faz nada se já existir.</summary>
    void CreateDirectory(string path);
    /// <summary>Arquivos e pastas (caminhos completos) diretamente dentro de <paramref name="directory"/>.</summary>
    string[] GetFileSystemEntries(string directory);
    /// <summary>Todos os arquivos chamados <paramref name="fileName"/> sob <paramref name="root"/>, recursivamente.</summary>
    string[] FindFiles(string root, string fileName);
}
