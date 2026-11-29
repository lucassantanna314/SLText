using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class MoveWordRightCommand : MoveWordCommand
{
    public MoveWordRightCommand(CursorManager cursor, TextBuffer buffer) : base(cursor, buffer, 1) { }
}
