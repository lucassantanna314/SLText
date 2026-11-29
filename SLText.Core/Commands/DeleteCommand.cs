using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class DeleteCommand : DeleteRangeCommand
{
    public DeleteCommand(TextBuffer buffer, CursorManager cursor) : base(buffer, cursor) { }

    protected override void Apply() => Buffer.Delete(Cursor.Line, Cursor.Column);
}
