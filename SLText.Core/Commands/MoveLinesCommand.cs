using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

/// <summary>Move o cursor |count| linhas: count &gt; 0 para baixo, count &lt; 0 para cima.</summary>
public class MoveLinesCommand : ICommand
{
    private readonly CursorManager _cursor;
    private readonly int _count;

    public MoveLinesCommand(CursorManager cursor, int count)
    {
        _cursor = cursor;
        _count = count;
    }

    public void Execute()
    {
        for (int i = 0; i < Math.Abs(_count); i++)
        {
            if (_count > 0) _cursor.MoveDown(); else _cursor.MoveUp();
        }
    }

    public void Undo() { }
}
