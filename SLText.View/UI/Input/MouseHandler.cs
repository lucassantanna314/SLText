using Silk.NET.Input;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.View.Components;
using SLText.View.Components.Canvas;

namespace SLText.View.UI.Input;

public class MouseHandler
{
    private readonly EditorComponent _editor;
    private readonly IActiveDocumentProvider _documents;
    private CursorManager _cursor => _documents.Active.Cursor;
    private readonly InputHandler _inputHandler;
    private readonly IModifierKeys _modifiers;
    private readonly ModalComponent _modal;
    private bool _isMouseDown;

    public MouseHandler(
        EditorComponent editor, 
        IActiveDocumentProvider documents, 
        InputHandler inputHandler, 
        IModifierKeys modifiers,
        ModalComponent modal) 
    {
        _editor = editor;
        _documents = documents;
        _inputHandler = inputHandler;
        _modifiers = modifiers;
        _modal = modal;
    }

    public void OnMouseDown(float x, float y, MouseButton button)
    {
        if (_modal.HandleClick(x, y)) return;

        _inputHandler.ResetTypingState();

        if (button == MouseButton.Left)
        {
            float gutterWidth = _editor.GetGutterWidth();

            if (x < _editor.Bounds.Left + gutterWidth)
            {
                _editor.HandleGutterClick(x, y);
                return;
            }

            if (_editor.Bounds.Contains(x, y))
            {
                _isMouseDown = true;
                var (line, col) = _editor.GetTextPositionFromMouse(x, y);
            
                _cursor.ClearSelection();
                _cursor.SetPosition(line, col);
                _cursor.StartSelection();
            }
        }
    }

    public void OnMouseMove(IMouse mouse, System.Numerics.Vector2 position)
    {
        if (_modal.IsVisible) return;
        
        if (_isMouseDown)
        {
            if (_editor.Bounds.Contains(position.X, position.Y))
            {
                var (line, col) = _editor.GetTextPositionFromMouse(position.X, position.Y);
                _cursor.SetPosition(line, col);
                _editor.RequestScrollToCursor();
            }
        }
    }

    public void OnMouseUp(IMouse mouse, MouseButton button)
    {
        if (_modal.IsVisible)
        {
            _isMouseDown = false;
            return;
        }
        
        if (button == MouseButton.Left)
        {
            _isMouseDown = false;
        
            var range = _cursor.GetSelectionRange(); 
            if (range != null && range.Value.startLine == range.Value.endLine && 
                range.Value.startCol == range.Value.endCol)
            {
                _cursor.ClearSelection();
            }
        }
    }

    public void OnMouseScroll(IMouse mouse, ScrollWheel scroll)
    {
        if (_modal.IsVisible) return;
        
        _inputHandler.HandleMouseScroll(scroll.Y, _modifiers.Ctrl, _modifiers.Shift);
    }
}