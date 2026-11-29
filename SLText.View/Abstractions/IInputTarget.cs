using Silk.NET.Input;

namespace SLText.View.Abstractions;

/// <summary>
/// Alvo de entrada do usuário. Cada método devolve true quando consumiu o evento.
/// Apenas o contrato: o roteamento por prioridade é responsabilidade do InputRouter.
/// </summary>
public interface IInputTarget
{
    bool HandleKey(Key key, bool ctrl, bool shift, bool alt);
    bool HandleChar(char c);
    bool HandleMouse(float x, float y, MouseButton button);
}
