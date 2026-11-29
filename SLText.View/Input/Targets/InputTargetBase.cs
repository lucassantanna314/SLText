using Silk.NET.Input;
using SLText.View.Abstractions;

namespace SLText.View.Input.Targets;

/// <summary>Base com "não consumi" por padrão; cada adaptador sobrescreve só o que trata.</summary>
public abstract class InputTargetBase : IInputTarget
{
    public virtual bool HandleKey(Key key, bool ctrl, bool shift, bool alt) => false;
    public virtual bool HandleChar(char c, bool ctrl) => false;
    public virtual bool HandleMouse(float x, float y, MouseButton button) => false;
}

/// <summary>Alvo definido por delegates (guardas e passos sem componente próprio).</summary>
public sealed class DelegateInputTarget : InputTargetBase
{
    private readonly Func<Key, bool, bool, bool, bool>? _key;
    private readonly Func<char, bool, bool>? _char;
    private readonly Func<float, float, MouseButton, bool>? _mouse;

    public DelegateInputTarget(Func<Key, bool, bool, bool, bool>? key = null, Func<char, bool, bool>? ch = null,
        Func<float, float, MouseButton, bool>? mouse = null)
    {
        _key = key; _char = ch; _mouse = mouse;
    }

    public override bool HandleKey(Key key, bool ctrl, bool shift, bool alt) => _key?.Invoke(key, ctrl, shift, alt) ?? false;
    public override bool HandleChar(char c, bool ctrl) => _char?.Invoke(c, ctrl) ?? false;
    public override bool HandleMouse(float x, float y, MouseButton button) => _mouse?.Invoke(x, y, button) ?? false;
}
