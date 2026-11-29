using Silk.NET.Input;
using SLText.View.Abstractions;

namespace SLText.View.Input;

/// <summary>Encaminha o clique pela cadeia de alvos (cada um faz o próprio hit-test); o primeiro que consumir encerra.</summary>
public sealed class MouseRouter
{
    private readonly IReadOnlyList<IInputTarget> _chain;

    public MouseRouter(IReadOnlyList<IInputTarget> chain) => _chain = chain;

    public bool Down(float x, float y, MouseButton button)
    {
        foreach (var target in _chain)
            if (target.HandleMouse(x, y, button)) return true;
        return false;
    }
}
