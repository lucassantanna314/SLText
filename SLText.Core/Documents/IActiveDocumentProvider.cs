namespace SLText.Core.Documents;

/// <summary>Fornece o documento ativo; comandos e InputHandler operam sempre sobre ele.</summary>
public interface IActiveDocumentProvider
{
    EditorDocument Active { get; }
}
