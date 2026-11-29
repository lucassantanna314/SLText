using SLText.Core.Abstractions;
using SLText.Core.Commands;
using SLText.Core.Documents;

namespace SLText.Core.Input;

/// <summary>Copiar, recortar e colar sobre o documento ativo, via <see cref="IClipboard"/>.</summary>
public sealed class ClipboardOperations
{
    private readonly IActiveDocumentProvider _documents;
    private readonly IClipboard _clipboard;
    private readonly TypingSession _typing;

    public ClipboardOperations(IActiveDocumentProvider documents, IClipboard clipboard, TypingSession typing)
    {
        _documents = documents;
        _clipboard = clipboard;
        _typing = typing;
    }

    public void Copy()
    {
        var doc = _documents.Active;
        var range = doc.Cursor.GetSelectionRange();
        if (range == null) return;
        var (sLine, sCol, eLine, eCol) = range.Value;
        var lines = doc.Buffer.GetLines().ToList();

        string text;
        if (sLine == eLine) text = lines[sLine].Substring(sCol, eCol - sCol);
        else
        {
            var selected = new List<string> { lines[sLine].Substring(sCol) };
            for (int i = sLine + 1; i < eLine; i++) selected.Add(lines[i]);
            selected.Add(lines[eLine].Substring(0, eCol));
            text = string.Join(Environment.NewLine, selected);
        }

        try { _clipboard.SetText(text); } catch { }
    }

    /// <summary>Com seleção copia e apaga; sem seleção apaga a linha (sem copiar).</summary>
    public void Cut()
    {
        var doc = _documents.Active;
        if (!doc.Cursor.HasSelection)
        {
            doc.Undo.ExecuteCommand(new DeleteLineCommand(doc.Buffer, doc.Cursor));
            return;
        }
        Copy();
        SelectionEditor.DeleteSelected(doc);
    }

    public void Paste(string text)
    {
        _typing.Finish();
        var doc = _documents.Active;
        if (doc.Cursor.HasSelection) SelectionEditor.DeleteSelected(doc);
        doc.Undo.ExecuteCommand(new PasteCommand(doc.Buffer, doc.Cursor, text));
    }

    /// <summary>Cola o texto atual da área de transferência (ignora vazio).</summary>
    public void PasteFromClipboard()
    {
        string? text = _clipboard.GetText();
        if (!string.IsNullOrEmpty(text)) Paste(text);
    }
}
