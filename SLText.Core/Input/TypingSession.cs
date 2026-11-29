using SLText.Core.Commands;
using SLText.Core.Documents;

namespace SLText.Core.Input;

/// <summary>Digitação agrupada num único item de undo, com auto-pairing de delimitadores.</summary>
public sealed class TypingSession
{
    private static readonly Dictionary<char, char> Pairs = new()
    {
        { '(', ')' }, { '[', ']' }, { '{', '}' }, { '"', '"' }, { '\'', '\'' }
    };

    private static readonly HashSet<char> Closings = new(Pairs.Values);

    private readonly IActiveDocumentProvider _documents;
    private TypingCommand? _current;
    private EditorDocument? _document;

    public TypingSession(IActiveDocumentProvider documents) => _documents = documents;

    public void Type(char c)
    {
        var doc = _documents.Active;
        // Digitação em andamento pertence a outra aba: fecha antes de continuar nesta.
        if (_current != null && _document != doc) Finish();
        if (doc.Cursor.HasSelection) SelectionEditor.DeleteSelected(doc);

        if (_current == null)
        {
            _current = new TypingCommand(doc.Buffer, doc.Cursor);
            _document = doc;
        }

        var cursor = doc.Cursor;
        char next = cursor.Column < doc.Buffer.GetLineLength(cursor.Line) ? doc.Buffer.GetLineSpan(cursor.Line)[cursor.Column] : '\0';
        char prev = cursor.Column > 0 ? doc.Buffer.GetLineSpan(cursor.Line)[cursor.Column - 1] : '\0';

        // Fechamento já presente à frente: só avança o cursor ("type-over").
        if (next == c && Closings.Contains(c))
        {
            cursor.MoveRight();
            return;
        }

        // Aspas após caractere de palavra (don't, it's) são apóstrofo/fechamento: não pareia.
        if (c is '"' or '\'' && char.IsLetterOrDigit(prev))
        {
            cursor.Insert(c);
            return;
        }

        doc.Cursor.Insert(c);
        if (Pairs.TryGetValue(c, out char closing))
        {
            doc.Cursor.Insert(closing);
            doc.Cursor.MoveLeft();
        }
    }

    /// <summary>Fecha o grupo de digitação e o entrega ao histórico do documento onde começou.</summary>
    public void Finish()
    {
        if (_current == null) return;
        _current.FinalizeCommand();
        _document!.Undo.AddExternalCommand(_current);
        _current = null;
        _document = null;
    }
}
