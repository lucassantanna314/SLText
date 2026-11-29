using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class MoveFourLinesUpCommand : MoveLinesCommand
{
    public MoveFourLinesUpCommand(CursorManager cursor) : base(cursor, -4) { }
}
