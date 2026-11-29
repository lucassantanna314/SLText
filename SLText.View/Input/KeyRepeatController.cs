using Silk.NET.Input;

namespace SLText.View.Input;

/// <summary>Auto-repetição de teclas. Sem relógio próprio: o chamador informa dt em Update.</summary>
public sealed class KeyRepeatController
{
    private Key? _held;
    private double _timer;
    private bool _isFirst = true;

    public double InitialDelay { get; init; } = 0.5;
    public double Interval { get; init; } = 0.03;

    public Key? HeldKey => _held;

    /// <summary>Registra o pressionamento; só teclas repetíveis passam a repetir, as demais cancelam a repetição.</summary>
    public void KeyDown(Key key)
    {
        if (KeyClassifier.IsRepeatable(key))
        {
            _held = key;
            _timer = 0;
            _isFirst = true;
        }
        else
        {
            _held = null;
        }
    }

    public void KeyUp(Key key)
    {
        if (key == _held) _held = null;
    }

    /// <summary>Avança o tempo; devolve a tecla a repetir neste frame, se houver.</summary>
    public Key? Update(double dt)
    {
        if (_held is not { } key) return null;

        _timer += dt;
        double threshold = _isFirst ? InitialDelay : Interval;
        if (_timer < threshold) return null;

        _timer = 0;
        _isFirst = false;
        return key;
    }
}
