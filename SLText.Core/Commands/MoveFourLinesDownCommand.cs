using SLText.Core.Engine;

namespace SLText.Core.Commands;

public class MoveFourLinesDownCommand : MoveLinesCommand
{
    public MoveFourLinesDownCommand(CursorManager cursor) : base(cursor, 4) { }
}
