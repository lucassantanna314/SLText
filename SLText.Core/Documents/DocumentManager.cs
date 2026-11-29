namespace SLText.Core.Documents;

public class DocumentManager : IActiveDocumentProvider
{
    private readonly List<EditorDocument> _documents = new();

    public IReadOnlyList<EditorDocument> Documents => _documents;
    public int ActiveIndex { get; private set; } = -1;
    public EditorDocument? ActiveOrNull => ActiveIndex >= 0 ? _documents[ActiveIndex] : null;

    /// <summary>Documento ativo; lança se não há abas (use ActiveOrNull quando puder estar vazio).</summary>
    public EditorDocument Active => ActiveOrNull
        ?? throw new InvalidOperationException("Nenhum documento aberto.");

    /// <summary>Disparado quando o documento ativo muda de identidade (null = nenhuma aba).</summary>
    public event Action<EditorDocument?>? ActiveChanged;
    public event Action<EditorDocument>? DocumentDirtyChanged;

    /// <summary>Disparado quando abas são adicionadas, trocadas, fechadas ou a ativa muda.</summary>
    public event Action? DocumentsChanged;

    public void Add(EditorDocument doc)
    {
        var before = ActiveOrNull;
        doc.DirtyChanged += OnDirtyChanged;
        _documents.Add(doc);
        ActiveIndex = _documents.Count - 1;
        RaiseIfChanged(before);
    }

    /// <summary>Troca o documento no índice (ex.: abrir arquivo sobre a aba vazia única).</summary>
    public void Replace(int index, EditorDocument doc)
    {
        if (index < 0 || index >= _documents.Count) return;
        var before = ActiveOrNull;
        _documents[index].DirtyChanged -= OnDirtyChanged;
        doc.DirtyChanged += OnDirtyChanged;
        _documents[index] = doc;
        RaiseIfChanged(before);
    }

    public void Close(int index)
    {
        if (index < 0 || index >= _documents.Count) return;
        var before = ActiveOrNull;

        _documents[index].DirtyChanged -= OnDirtyChanged;
        _documents.RemoveAt(index);

        if (_documents.Count == 0) ActiveIndex = -1;
        else if (index < ActiveIndex) ActiveIndex--;          // a aba ativa continua a mesma
        else if (ActiveIndex >= _documents.Count) ActiveIndex = _documents.Count - 1;

        RaiseIfChanged(before);
    }

    public void Next()
    {
        if (_documents.Count <= 1) return;
        Select((ActiveIndex + 1) % _documents.Count);
    }

    public void Previous()
    {
        if (_documents.Count <= 1) return;
        Select((ActiveIndex - 1 + _documents.Count) % _documents.Count);
    }

    public void Select(int index)
    {
        if (_documents.Count == 0) return;
        var before = ActiveOrNull;
        ActiveIndex = Math.Clamp(index, 0, _documents.Count - 1);
        RaiseIfChanged(before);
    }

    public int IndexOf(EditorDocument doc) => _documents.IndexOf(doc);

    public EditorDocument? FindByPath(string path) => _documents.FirstOrDefault(d => d.FilePath == path);

    private void OnDirtyChanged(EditorDocument doc) => DocumentDirtyChanged?.Invoke(doc);

    private void RaiseIfChanged(EditorDocument? before)
    {
        var after = ActiveOrNull;
        if (!ReferenceEquals(before, after)) ActiveChanged?.Invoke(after);
        DocumentsChanged?.Invoke();
    }
}
