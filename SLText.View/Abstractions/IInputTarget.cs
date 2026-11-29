using Silk.NET.Input;

namespace SLText.View.Abstractions;

/// <summary>
/// Alvo de entrada do usuário. Cada método devolve true quando consumiu o evento
/// (false = repassa ao próximo alvo da cadeia). A prioridade fica no InputRouter.
/// </summary>
public interface IInputTarget
{
    bool HandleKey(Key key, bool ctrl, bool shift, bool alt);
    bool HandleChar(char c, bool ctrl);
    bool HandleMouse(float x, float y, MouseButton button);
}
