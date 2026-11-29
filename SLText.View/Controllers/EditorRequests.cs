namespace SLText.View.Controllers;

/// <summary>
/// Ponte entre os comandos do Core (que só recebem callbacks) e os controllers da View.
/// Quebra o ciclo InputHandler ↔ controllers: o InputHandler dispara aqui, os controllers assinam.
/// </summary>
public sealed class EditorRequests
{
    /// <summary>(caminho, abrindo): abrir/novo (true) ou salvo com sucesso (false).</summary>
    public event Action<string?, bool>? FileAction;
    public event Action? SearchRequested;

    public void RaiseFileAction(string? path, bool isOpening) => FileAction?.Invoke(path, isOpening);
    public void RaiseSearchRequested() => SearchRequested?.Invoke();
}
