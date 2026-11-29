namespace SLText.View.Input;

public enum FocusTarget { Editor, Explorer, Terminal, Palette, Search, Modal }

/// <summary>
/// Foco único. O "painel" focado é exclusivo entre Editor | Explorer | Terminal; Modal, Paleta e Busca
/// são sobreposições cuja presença vem da visibilidade registrada e têm precedência sobre o painel.
/// </summary>
public sealed class FocusManager
{
    private readonly List<(FocusTarget Target, Func<bool> IsVisible)> _overlays = new();
    private FocusTarget _pane = FocusTarget.Editor;

    public event Action<FocusTarget>? PaneChanged;

    /// <summary>Painel focado (Editor, Explorer ou Terminal).</summary>
    public FocusTarget Pane => _pane;

    /// <summary>Registra uma sobreposição; a ordem de registro define a precedência (primeira = mais alta).</summary>
    public void RegisterOverlay(FocusTarget target, Func<bool> isVisible)
    {
        if (target is FocusTarget.Editor or FocusTarget.Explorer or FocusTarget.Terminal)
            throw new ArgumentException("Apenas Modal, Palette e Search são sobreposições.", nameof(target));
        _overlays.Add((target, isVisible));
    }

    /// <summary>Foco efetivo: primeira sobreposição visível ou, se nenhuma, o painel.</summary>
    public FocusTarget Current
    {
        get
        {
            foreach (var (target, isVisible) in _overlays)
                if (isVisible()) return target;
            return _pane;
        }
    }

    public bool IsPane(FocusTarget target) => _pane == target;

    public void SetPane(FocusTarget target)
    {
        if (target is not (FocusTarget.Editor or FocusTarget.Explorer or FocusTarget.Terminal))
            throw new ArgumentException("Apenas Editor, Explorer e Terminal podem receber foco de painel.", nameof(target));
        if (_pane == target) return;
        _pane = target;
        PaneChanged?.Invoke(target);
    }

    /// <summary>Tira o foco de <paramref name="target"/> (volta ao Editor) se ele estiver focado.</summary>
    public void Release(FocusTarget target)
    {
        if (_pane == target) SetPane(FocusTarget.Editor);
    }
}
