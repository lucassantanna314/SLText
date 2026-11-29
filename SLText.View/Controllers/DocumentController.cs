using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.Core.Input;
using SLText.View.Components;

namespace SLText.View.Controllers;

/// <summary>
/// Novo/abrir/salvar/fechar/trocar de aba. A UI não é religada à mão: quem quiser reagir assina
/// <see cref="DocumentManager.ActiveChanged"/> / <see cref="DocumentManager.DocumentDirtyChanged"/>
/// (ver <see cref="DocumentViewSync"/>).
/// </summary>
public sealed class DocumentController : ICommandProvider
{
    private readonly DocumentManager _documents;
    private readonly DocumentFactory _factory;
    private readonly InputHandler _input;
    private readonly ModalComponent _modal;

    /// <summary>Disparado depois que um arquivo com caminho foi aberto (ou selecionado).</summary>
    public event Action<string>? FileOpened;
    /// <summary>Disparado depois que o documento ativo foi salvo e seu caminho atualizado.</summary>
    public event Action<EditorDocument>? Saved;

    public DocumentController(DocumentManager documents, DocumentFactory factory, InputHandler input,
        ModalComponent modal, EditorRequests requests)
    {
        _documents = documents;
        _factory = factory;
        _input = input;
        _modal = modal;

        requests.FileAction += HandleFileAction;
        // Trocar de aba encerra o grupo de digitação pendente.
        _documents.ActiveChanged += _ => _input.FinalizeTypingState();
    }

    public void RegisterCommands(CommandRegistry registry)
    {
        registry.Register(new EditorCommand("Tabs", "Close Tab", CloseActive, KeyChord.Parse("Ctrl+W")));
        registry.Register(new EditorCommand("Tabs", "Next Tab", _documents.Next, KeyChord.Parse("Ctrl+Tab")));
        registry.Register(new EditorCommand("Tabs", "Previous Tab", _documents.Previous, KeyChord.Parse("Ctrl+Shift+Tab")));
    }

    /// <summary>Callback dos comandos de arquivo do Core: (path, true) = novo/abrir; (path, false) = salvo.</summary>
    private void HandleFileAction(string? path, bool isOpening)
    {
        if (path != null) _input.UpdateLastDirectory(path);

        if (isOpening) Open(path);
        else OnSaveSuccess(path);
    }

    /// <summary>Sem caminho: nova aba vazia. Com caminho: seleciona a aba existente ou abre o arquivo.</summary>
    public void Open(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            _documents.Add(_factory.Create());
            return;
        }

        var existing = _documents.FindByPath(path);
        if (existing != null)
        {
            _documents.Select(_documents.IndexOf(existing));
        }
        else
        {
            var doc = _factory.Create(path);
            // Abrir sobre a única aba vazia substitui o documento; com rascunho digitado, abre em nova aba
            // (nunca descarta texto sem salvar).
            var only = _documents.Documents.Count == 1 ? _documents.Documents[0] : null;
            if (only != null && string.IsNullOrEmpty(only.FilePath) && !only.IsDirty)
                _documents.Replace(0, doc);
            else
                _documents.Add(doc);
        }

        FileOpened?.Invoke(path);
        _input.UpdateLastDirectory(path);
    }

    public void OnSaveSuccess(string? path)
    {
        var active = _documents.ActiveOrNull;
        if (active == null || path == null) return;

        active.FilePath = path;
        active.IsDirty = false;
        Saved?.Invoke(active);
    }

    /// <summary>Seleciona a aba pelo índice (clique na barra de abas).</summary>
    public void SelectTab(int index)
    {
        _documents.Select(index);
        _input.FinalizeTypingState();
    }

    /// <summary>Fecha a aba ativa; se estiver suja, pergunta salvar / não salvar / cancelar.</summary>
    public void CloseActive()
    {
        var active = _documents.ActiveOrNull;
        if (active == null) return;

        if (!active.IsDirty)
        {
            FinishClosing();
            return;
        }

        _modal.Show(
            title: "Salvar alterações?",
            message: $"O arquivo '{active.Title}' possui alterações não salvas. Deseja salvar antes de fechar?",
            onYes: () =>
            {
                _input.HandleShortcut(true, false, "S");
                // Falha ao salvar ou diálogo cancelado: o documento continua sujo e a aba não fecha.
                if (!active.IsDirty) FinishClosing();
            },
            onNo: FinishClosing,
            onCancel: () => { });
    }

    private void FinishClosing()
    {
        int index = _documents.ActiveIndex;
        if (index == -1) return;

        _documents.Close(index);

        // Sem abas restantes, o editor sempre mantém uma aba vazia.
        if (_documents.Documents.Count == 0) Open(null);
    }
}
