using SLText.Core.Commands;
using SLText.Core.Documents;

namespace SLText.Core.Input;

internal static class SelectionEditor
{
    /// <summary>Apaga a seleção do documento como um passo desfazível.</summary>
    public static void DeleteSelected(EditorDocument doc)
    {
        doc.Undo.ExecuteCommand(new DeleteSelectionCommand(doc.Buffer, doc.Cursor));
        doc.Cursor.ClearSelection();
    }
}
