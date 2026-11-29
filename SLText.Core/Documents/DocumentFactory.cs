using SLText.Core.Abstractions;

namespace SLText.Core.Documents;

/// <summary>Único ponto de criação de documentos (lê o arquivo e normaliza tabs em 4 espaços).</summary>
public class DocumentFactory
{
    private readonly IFileSystem _fileSystem;

    public DocumentFactory(IFileSystem fileSystem) => _fileSystem = fileSystem;

    /// <summary>
    /// Sem caminho: documento vazio. Com caminho existente: carrega o conteúdo (exceções de leitura propagam).
    /// Com caminho inexistente: documento vazio associado ao caminho (o primeiro Save o cria).
    /// </summary>
    public EditorDocument Create(string? path = null)
    {
        var doc = new EditorDocument(filePath: string.IsNullOrEmpty(path) ? null : path);
        if (!string.IsNullOrEmpty(path) && _fileSystem.FileExists(path))
            doc.Buffer.LoadText(_fileSystem.ReadAllText(path).Replace("\t", "    "));
        return doc;
    }
}
