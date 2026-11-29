using System.Numerics;
using Silk.NET.Input;
using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.Input.Targets;

namespace SLText.View.UI.Input;

/// <summary>Movimento, soltar botão e rolagem do mouse (o clique passa pelo InputRouter), mais o formato do cursor.</summary>
public sealed class PointerInteraction
{
    private const float ScrollSpeed = 25f;

    private readonly FileExplorerComponent _explorer;
    private readonly TerminalComponent _terminal;
    private readonly TabComponent _tabs;
    private readonly EditorComponent _editor;
    private readonly MouseHandler _mouse;
    private readonly ExplorerInputTarget _explorerInput;
    private readonly DocumentController _documents;
    private readonly IModifierKeys _modifiers;

    public PointerInteraction(FileExplorerComponent explorer, TerminalComponent terminal, TabComponent tabs,
        EditorComponent editor, MouseHandler mouse, ExplorerInputTarget explorerInput, DocumentController documents,
        IModifierKeys modifiers)
    {
        _explorer = explorer;
        _terminal = terminal;
        _tabs = tabs;
        _editor = editor;
        _mouse = mouse;
        _explorerInput = explorerInput;
        _documents = documents;
        _modifiers = modifiers;
    }

    public void Move(IMouse mouse, Vector2 pos, IReadOnlyList<IMouse> allMice, float windowHeight)
    {
        if (_explorerInput.IsResizing)
        {
            _explorer.Width = Math.Clamp(pos.X, 100, 500);
            return;
        }

        if (_terminal.IsResizing)
        {
            _terminal.OnMouseMove(pos.X, pos.Y, windowHeight);
            foreach (var m in allMice) m.Cursor.StandardCursor = StandardCursor.VResize;
            return;
        }

        foreach (var m in allMice) m.Cursor.StandardCursor = StandardCursor.Default;

        if (_terminal.IsVisible) _terminal.OnMouseMove(pos.X, pos.Y, windowHeight);

        _editor.OnMouseMove(pos.X, pos.Y);

        if (_explorer.IsVisible) _explorer.OnMouseMove(pos.X, pos.Y);

        _mouse.OnMouseMove(mouse, pos);
    }

    public void Up(IMouse mouse, MouseButton button)
    {
        var pos = mouse.Position;

        _explorerInput.IsResizing = false;

        if (_explorer.IsVisible && _explorer.Bounds.Contains(pos.X, pos.Y))
        {
            if (!_explorer.WasDragging && _explorer.GetNodeAt(pos.X, pos.Y) is { } node)
            {
                if (node.IsDirectory)
                {
                    node.IsExpanded = !node.IsExpanded;
                    if (!node.IsExpanded) _explorer.OnFolderCollapsed();
                    if (node.IsExpanded && node.Children.Count == 0) _explorer.LoadSubNodes(node);
                }
                else
                {
                    _documents.Open(node.FullPath);
                }
            }
            _explorer.OnMouseUp();
            return;
        }

        _editor.OnMouseUp();
        _terminal.OnMouseUp();
        _explorer.OnMouseUp();
        _mouse.OnMouseUp(mouse, button);
    }

    public void Scroll(IMouse mouse, ScrollWheel scroll)
    {
        var pos = mouse.Position;

        if (_terminal.IsVisible && _terminal.Bounds.Contains(pos.X, pos.Y))
        {
            _terminal.ApplyScroll(-scroll.Y * ScrollSpeed);
            return;
        }

        if (_explorer.IsVisible && _explorer.Bounds.Contains(pos.X, pos.Y))
        {
            if (_modifiers.AnyShift) _explorer.ApplyScroll(-scroll.Y * ScrollSpeed, 0);
            else _explorer.ApplyScroll(0, -scroll.Y * ScrollSpeed);
        }
        else if (_tabs.Bounds.Contains(pos.X, pos.Y))
        {
            _tabs.ApplyScroll(-scroll.Y * ScrollSpeed);
        }
        else
        {
            _mouse.OnMouseScroll(mouse, scroll);
        }
    }

    /// <summary>Formato do cursor conforme o que está sob o mouse (divisores de redimensionamento).</summary>
    public void UpdateCursorShape(IMouse primary)
    {
        var pos = primary.Position;
        float mx = pos.X, my = pos.Y;
        float explorerWidth = _explorer.IsVisible ? _explorer.Width : 0;

        bool overTerminalSplitter = _terminal.IsVisible &&
                                    Math.Abs(my - _terminal.Bounds.Top) < 15 &&
                                    mx > explorerWidth;

        bool overExplorerSplitter = _explorer.IsVisible &&
                                    _explorer.IsOnResizeBorder(mx) &&
                                    (!_terminal.IsVisible || my < _terminal.Bounds.Top);

        var shape = StandardCursor.Default;
        if (_terminal.IsResizing || overTerminalSplitter) shape = StandardCursor.VResize;
        else if (_explorerInput.IsResizing || overExplorerSplitter) shape = StandardCursor.HResize;

        primary.Cursor.StandardCursor = shape;
    }
}
