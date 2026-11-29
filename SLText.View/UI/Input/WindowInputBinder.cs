using Silk.NET.Input;
using Silk.NET.Windowing;
using SLText.Core.Engine;
using SLText.View.Input;

namespace SLText.View.UI.Input;

/// <summary>Liga os eventos de teclado/mouse da Silk ao <see cref="InputRouter"/> e ao <see cref="PointerInteraction"/>.</summary>
public sealed class WindowInputBinder
{
    private readonly InputRouter _router;
    private readonly KeyRepeatController _repeat;
    private readonly PointerInteraction _pointer;
    private readonly SilkModifierKeys _modifiers;
    private readonly InputHandler _input;

    private IWindow? _window;
    private IKeyboard? _activeKeyboard;
    private IMouse? _primaryMouse;

    public WindowInputBinder(InputRouter router, KeyRepeatController repeat, PointerInteraction pointer,
        SilkModifierKeys modifiers, InputHandler input)
    {
        _router = router;
        _repeat = repeat;
        _pointer = pointer;
        _modifiers = modifiers;
        _input = input;
    }

    /// <summary>Cria o contexto de input da janela (só existe depois do Load).</summary>
    public void Attach(IWindow window)
    {
        _window = window;
        var input = window.CreateInput();
        _modifiers.Attach(input);
        _primaryMouse = input.Mice[0];

        foreach (var keyboard in input.Keyboards)
        {
            _activeKeyboard = keyboard;
            keyboard.KeyDown += (_, key, _) =>
            {
                _repeat.KeyDown(key);
                ProcessKeyPress(key);
            };
            keyboard.KeyUp += (_, key, _) => _repeat.KeyUp(key);
            keyboard.KeyChar += (k, c) =>
            {
                bool ctrl = k.IsKeyPressed(Key.ControlLeft) || k.IsKeyPressed(Key.ControlRight);
                _router.RouteChar(c, ctrl);
            };
        }

        foreach (var mouse in input.Mice)
        {
            mouse.MouseDown += (m, button) => _router.RouteMouseDown(m.Position.X, m.Position.Y, button);
            mouse.MouseMove += (m, pos) => _pointer.Move(m, pos, input.Mice, window.Size.Y);
            mouse.MouseUp += (m, button) => _pointer.Up(m, button);
            mouse.Scroll += (m, scroll) => _pointer.Scroll(m, scroll);
        }

        window.FocusChanged += isFocused =>
        {
            if (isFocused) _input.ResetTypingState();
        };
    }

    /// <summary>Repetição de teclas e formato do cursor; chamado a cada atualização.</summary>
    public void Update(double dt)
    {
        if (_activeKeyboard != null && _repeat.Update(dt) is { } repeatKey)
            ProcessKeyPress(repeatKey);

        if (_primaryMouse != null) _pointer.UpdateCursorShape(_primaryMouse);
    }

    private void ProcessKeyPress(Key key)
    {
        var k = _activeKeyboard!;
        bool ctrl = k.IsKeyPressed(Key.ControlLeft) || k.IsKeyPressed(Key.ControlRight);
        bool shift = k.IsKeyPressed(Key.ShiftLeft) || k.IsKeyPressed(Key.ShiftRight);
        _router.RouteKey(key, ctrl, shift);
    }
}
