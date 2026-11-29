using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

public class ResetZoomCommand : ICommand
{
    private readonly IZoomable _zoomable;
    private readonly float _defaultSize;
    private float _previousSize;

    public ResetZoomCommand(IZoomable zoomable, float defaultSize = 16f)
    {
        _zoomable = zoomable;
        _defaultSize = defaultSize;
    }

    public void Execute()
    {
        _previousSize = _zoomable.FontSize;
        _zoomable.FontSize = _defaultSize;
    }

    public void Undo() => _zoomable.FontSize = _previousSize;
}