using Silk.NET.Input;
using SLText.View.Abstractions;

namespace SLText.View.Input;

/// <summary>Os alvos de entrada da janela, nomeados; a ordem de prioridade é decidida só em <see cref="InputRouter.Standard"/>.</summary>
public sealed class InputTargetSet
{
    public required IInputTarget Modal { get; init; }
    public required IInputTarget Palette { get; init; }
    public required IInputTarget Terminal { get; init; }
    public required IInputTarget Explorer { get; init; }
    public required IInputTarget Search { get; init; }
    public required IInputTarget Editor { get; init; }
    public required IInputTarget StatusBar { get; init; }
    public required IInputTarget Tabs { get; init; }
    /// <summary>Clique no editor/explorer tira o foco do terminal (não consome).</summary>
    public required IInputTarget PaneClickFocus { get; init; }
    /// <summary>Consome caracteres quando não há documento ativo.</summary>
    public required IInputTarget NoDocumentGuard { get; init; }
    /// <summary>Consome caracteres com Ctrl pressionado (viram atalhos via KeyDown).</summary>
    public required IInputTarget CtrlCharGuard { get; init; }
}

/// <summary>
/// Cadeia de responsabilidade do input. A prioridade é declarada UMA vez, em <see cref="Standard"/>.
/// A ordem de teclas e a de caracteres diferem de propósito: reproduz o comportamento histórico.
/// </summary>
public sealed class InputRouter
{
    private readonly IReadOnlyList<IInputTarget> _keyChain;
    private readonly IReadOnlyList<IInputTarget> _charChain;
    private readonly MouseRouter _mouse;

    public InputRouter(IReadOnlyList<IInputTarget> keyChain, IReadOnlyList<IInputTarget> charChain, MouseRouter mouse)
    {
        _keyChain = keyChain;
        _charChain = charChain;
        _mouse = mouse;
    }

    public static InputRouter Standard(InputTargetSet t) => new(
        keyChain: new[] { t.Terminal, t.Palette, t.Explorer, t.Search, t.Modal, t.Editor },
        charChain: new[] { t.Palette, t.Explorer, t.NoDocumentGuard, t.Search, t.Modal, t.CtrlCharGuard, t.Terminal, t.Editor },
        mouse: new MouseRouter(new[] { t.StatusBar, t.Terminal, t.PaneClickFocus, t.Explorer, t.Tabs, t.Editor }));

    public bool RouteKey(Key key, bool ctrl, bool shift, bool alt = false)
    {
        foreach (var target in _keyChain)
            if (target.HandleKey(key, ctrl, shift, alt)) return true;
        return false;
    }

    public bool RouteChar(char c, bool ctrl)
    {
        foreach (var target in _charChain)
            if (target.HandleChar(c, ctrl)) return true;
        return false;
    }

    public bool RouteMouseDown(float x, float y, MouseButton button) => _mouse.Down(x, y, button);
}
