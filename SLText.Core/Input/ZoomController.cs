using SLText.Core.Commands;
using SLText.Core.Interfaces;

namespace SLText.Core.Input;

/// <summary>Zoom e rolagem do mouse: traduz a roda em eventos para a View.</summary>
public sealed class ZoomController
{
    public const float ScrollSpeed = 60f;

    /// <summary>Alvo do "Reset Zoom"; definido pela View quando o editor existe.</summary>
    public IZoomable? Zoomable { get; set; }

    /// <summary>Tamanho de fonte restaurado por "Reset Zoom" (vem das configurações).</summary>
    public float DefaultFontSize { get; set; } = 16f;

    public event Action<float>? ZoomRequested;
    public event Action<float, float>? ScrollRequested;

    public void RequestZoom(float delta) => ZoomRequested?.Invoke(delta);

    public void Reset()
    {
        if (Zoomable != null) new ResetZoomCommand(Zoomable, DefaultFontSize).Execute();
    }

    public void HandleScroll(float deltaY, bool ctrl, bool shift)
    {
        if (ctrl) RequestZoom(deltaY > 0 ? 1f : -1f);
        else if (shift) ScrollRequested?.Invoke(deltaY * ScrollSpeed, 0);
        else ScrollRequested?.Invoke(0, deltaY * ScrollSpeed);
    }
}
