using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class MoveWordLeftCommand : MoveWordCommand
{
    public MoveWordLeftCommand(CursorManager cursor, TextBuffer buffer) : base(cursor, buffer, -1) { }
}
