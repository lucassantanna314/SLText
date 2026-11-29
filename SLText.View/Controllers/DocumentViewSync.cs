using SLText.Core.Documents;
using SLText.View.Components;

namespace SLText.View.Controllers;

/// <summary>
/// Reage aos eventos do <see cref="DocumentManager"/> e atualiza título, linguagem, seleção do explorer
/// e visibilidade da aba. Substitui o antigo SyncActiveTab manual: ninguém mais re-liga buffer/cursor.
/// </summary>
public sealed class DocumentViewSync
{
    private readonly DocumentManager _documents;
    private readonly EditorComponent _editor;
    private readonly StatusBarComponent _statusBar;
    private readonly FileExplorerComponent _explorer;
    private readonly TabComponent _tabs;
    private readonly Action<string> _setTitle;

    public DocumentViewSync(DocumentManager documents, DocumentController controller, EditorComponent editor,
        StatusBarComponent statusBar, FileExplorerComponent explorer, TabComponent tabs, Action<string> setTitle)
    {
        _documents = documents;
        _editor = editor;
        _statusBar = statusBar;
        _explorer = explorer;
        _tabs = tabs;
        _setTitle = setTitle;

        documents.ActiveChanged += OnActiveChanged;
        documents.DocumentDirtyChanged += _ => UpdateTitle();
        controller.Saved += doc => RefreshLanguageAndTitle(doc);
    }

    /// <summary>Estado inicial (chamado quando a janela carrega).</summary>
    public void Initialize()
    {
        if (_documents.ActiveOrNull is { } active) RefreshLanguageAndTitle(active);
    }

    private void OnActiveChanged(EditorDocument? active)
    {
        if (active == null) return;

        _explorer.SetSelectedFile(active.FilePath);
        RefreshLanguageAndTitle(active);
        _tabs.EnsureActiveTabVisible();
    }

    private void RefreshLanguageAndTitle(EditorDocument doc)
    {
        _statusBar.LanguageName = _editor.UpdateSyntax(doc.FilePath);
        UpdateTitle();
    }

    private void UpdateTitle()
    {
        var active = _documents.ActiveOrNull;
        if (active == null) return;
        _setTitle($"SLText - {active.Title}{(active.IsDirty ? "*" : "")}");
    }
}
