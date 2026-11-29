using SLText.Core.Engine;

namespace SLText.Core.Documents;

/// <summary>
/// Uma aba aberta: dona do seu buffer, cursor e histórico de undo.
/// Trocar de aba é trocar o documento ativo; nenhum outro objeto guarda buffer/cursor trocáveis.
/// </summary>
public class EditorDocument
{
    private bool _isDirty;

    public string Id { get; } = Guid.NewGuid().ToString();
    public TextBuffer Buffer { get; }
    public CursorManager Cursor { get; }
    public UndoManager Undo { get; } = new();
    public float SavedScrollX { get; set; }
    public float SavedScrollY { get; set; }
    public string? FilePath { get; set; }

    public string Title => string.IsNullOrEmpty(FilePath) ? "New File" : Path.GetFileName(FilePath);

    public bool IsDirty
    {
        get => _isDirty;
        set
        {
            if (_isDirty == value) return;
            _isDirty = value;
            DirtyChanged?.Invoke(this);
        }
    }

    public event Action<EditorDocument>? DirtyChanged;

    public EditorDocument(TextBuffer? buffer = null, string? filePath = null)
    {
        Buffer = buffer ?? new TextBuffer();
        Cursor = new CursorManager(Buffer);
        FilePath = filePath;
    }
}
