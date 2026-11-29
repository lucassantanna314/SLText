namespace SLText.Core.Engine;

public class CursorManager
{
    private readonly TextBuffer _buffer;
    
    private int _line;
    private int _column;
    private int _desiredColumn = 0;
    private int? _anchorLine;
    private int? _anchorColumn;

    // Getters re-clampam: o buffer pode mudar por fora (RemoveLine, RestoreSnapshot...).
    public int Line
    {
        get => Math.Clamp(_line, 0, _buffer.LineCount - 1);
        private set => _line = value;
    }

    public int Column
    {
        get => Math.Clamp(_column, 0, _buffer.GetLineLength(Line));
        private set => _column = value;
    }

    public int? SelectionAnchorLine =>
        _anchorLine.HasValue ? Math.Clamp(_anchorLine.Value, 0, _buffer.LineCount - 1) : null;

    public int? SelectionAnchorColumn =>
        _anchorColumn.HasValue ? Math.Clamp(_anchorColumn.Value, 0, _buffer.GetLineLength(SelectionAnchorLine!.Value)) : null;

    public bool HasSelection => _anchorLine.HasValue;

    public CursorManager(TextBuffer buffer)
    {
        _buffer = buffer;
    }


    /// <summary>Encaixa a coluna na fronteira de grapheme cluster anterior (ou igual).</summary>
    private int SnapColumn(int line, int column) =>
        GraphemeBoundaries.Snap(_buffer.GetLineSpan(line), column);

    public void MoveUp()
    {
        Line = Math.Max(0, Line - 1);
        UpdateColumnToDesired();
    }

    public void MoveDown()
    {
        Line = Math.Min(_buffer.LineCount - 1, Line + 1);
        UpdateColumnToDesired();
    }
    
    public void MoveLeft()
    {
        if (Column > 0)
        {
            Column = GraphemeBoundaries.Prev(_buffer.GetLineSpan(Line), Column);
        }
        else if (Line > 0)
        {
            Line--;
            Column = _buffer.GetLineLength(Line);
        }
        _desiredColumn = Column;
    }
    
    public void MoveRight()
    {
        if (Column < _buffer.GetLineLength(Line))
        {
            Column = GraphemeBoundaries.Next(_buffer.GetLineSpan(Line), Column);
        }
        else if (Line < _buffer.LineCount - 1)
        {
            Line++;
            Column = 0;
        }
        _desiredColumn = Column;
    }

    public void SetPosition(int line, int column)
    {
        Line = Math.Clamp(line, 0, _buffer.LineCount - 1);
        Column = SnapColumn(Line, Math.Clamp(column, 0, _buffer.GetLineLength(Line)));
        _desiredColumn = Column;
    }
    
    public void SetSelection(int startLine, int startCol, int endLine, int endCol)
    {
        _anchorLine = Math.Clamp(startLine, 0, _buffer.LineCount - 1);
        _anchorColumn = SnapColumn(_anchorLine.Value, Math.Clamp(startCol, 0, _buffer.GetLineLength(_anchorLine.Value)));

        Line = Math.Clamp(endLine, 0, _buffer.LineCount - 1);
        Column = SnapColumn(Line, Math.Clamp(endCol, 0, _buffer.GetLineLength(Line)));
    
        _desiredColumn = Column;
    }

    private void UpdateColumnToDesired()
    {
        Column = SnapColumn(Line, Math.Min(_desiredColumn, _buffer.GetLineLength(Line)));
    }

    public void Insert(char c)
    {
        _buffer.Insert(Line, Column, c);
        Column++;
        _desiredColumn = Column;
    }

    public void StartSelection()
    {
        if (!HasSelection)
        {
            _anchorLine = Line;
            _anchorColumn = Column;
        }
    }
    
    public void ClearSelection()
    {
        _anchorLine = null;
        _anchorColumn = null;
    }
    
    public void SelectAll()
    {
        _anchorLine = 0;
        _anchorColumn = 0;
        Line = _buffer.LineCount - 1;
        Column = _buffer.GetLineLength(Line);
        _desiredColumn = Column;
    }
    
    public void UpdateSelectionRange(int newAnchorLine, int newCursorLine)
    {
        _anchorLine = newAnchorLine;
        Line = newCursorLine;
        Column = SnapColumn(Line, Column);
        _desiredColumn = Column; 
    }
    
    public (int startLine, int startCol, int endLine, int endCol)? GetSelectionRange()
    {
        if (!HasSelection) return null;

        var start = (l: SelectionAnchorLine!.Value, c: SelectionAnchorColumn!.Value);
        var end = (l: Line, c: Column);

        if (start.l < end.l || (start.l == end.l && start.c < end.c))
            return (start.l, start.c, end.l, end.c);
        
        return (end.l, end.c, start.l, start.c);
    }
}