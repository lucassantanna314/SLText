using Silk.NET.Input;

namespace SLText.View.UI.Input;

/// <summary>Estado atual das teclas modificadoras (Ctrl/Shift), para o roteamento do mouse.</summary>
public interface IModifierKeys
{
    bool Ctrl { get; }
    bool Shift { get; }
    /// <summary>Shift em qualquer teclado conectado.</summary>
    bool AnyShift { get; }
}

/// <summary>Lê as modificadoras dos teclados da Silk; sem teclados (antes do Load) tudo é falso.</summary>
public sealed class SilkModifierKeys : IModifierKeys
{
    private IInputContext? _input;

    public void Attach(IInputContext input) => _input = input;

    private static bool Down(IKeyboard k, Key a, Key b) => k.IsKeyPressed(a) || k.IsKeyPressed(b);

    // Mantém o comportamento histórico: o mouse consulta o primeiro teclado.
    public bool Ctrl => _input is { Keyboards.Count: > 0 } i && Down(i.Keyboards[0], Key.ControlLeft, Key.ControlRight);
    public bool Shift => _input is { Keyboards.Count: > 0 } i && Down(i.Keyboards[0], Key.ShiftLeft, Key.ShiftRight);
    public bool AnyShift => _input != null && _input.Keyboards.Any(k => Down(k, Key.ShiftLeft, Key.ShiftRight));
}
