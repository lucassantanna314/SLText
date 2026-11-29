using System.Runtime.InteropServices;
using SLText.Core.Editing;
using SLText.Core.Engine.Model;

namespace SLText.Core.Engine;

public class TextBuffer
{
    private List<List<char>> _lines = new() { new List<char>() };

    public int LineCount => _lines.Count;
    
    public int GetLineLength(int index) => 
        (index >= 0 && index < _lines.Count) ? _lines[index].Count : 0;
    
    public IEnumerable<string> GetLines() => 
        _lines.Select(l => new string(l.ToArray()));

    public string GetAllText() => string.Join(Environment.NewLine, GetLines());
    
    public ReadOnlySpan<char> GetLineSpan(int index) =>
        (index >= 0 && index < _lines.Count) ? CollectionsMarshal.AsSpan(_lines[index]) : ReadOnlySpan<char>.Empty;

    public List<SearchResult> SearchAll(string term) => SearchSession.FindAll(this, term);

    public (int line, int col)? FindNext(string query, int startLine, int startCol) =>
        SearchSession.FindNext(this, query, startLine, startCol);

    public void Insert(int line, int column, char c)
    {
        EnsureLineExists(line);
        column = Math.Clamp(column, 0, _lines[line].Count);
        _lines[line].Insert(column, c);
    }
    
    public void Insert(int line, int column, string text)
    {
        EnsureLineExists(line);
        column = Math.Clamp(column, 0, _lines[line].Count);
        if (text.IndexOf('\n') < 0 && text.IndexOf('\r') < 0)
        {
            _lines[line].InsertRange(column, text.ToCharArray());
            return;
        }

        // Quebra em linhas: o resto da linha original vai para o fim do último trecho.
        var parts = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var rest = _lines[line].GetRange(column, _lines[line].Count - column);
        _lines[line].RemoveRange(column, rest.Count);
        _lines[line].AddRange(parts[0]);
        for (int i = 1; i < parts.Length; i++)
            _lines.Insert(line + i, parts[i].ToList());
        _lines[line + parts.Length - 1].AddRange(rest);
    }
    
    public void InsertLine(int index, string text)
    {
        index = Math.Clamp(index, 0, _lines.Count);
        _lines.Insert(index, text.ToList());
    }

    public void RemoveLine(int index)
    {
        if (index >= 0 && index < _lines.Count)
        {
            if (_lines.Count > 1) _lines.RemoveAt(index);
            else _lines[0].Clear();
        }
    }
    
    public void RemoveRange(int startLine, int startCol, int endLine, int endCol)
    {
        startLine = Math.Clamp(startLine, 0, _lines.Count - 1);
        endLine = Math.Clamp(endLine, 0, _lines.Count - 1);
        startCol = Math.Clamp(startCol, 0, _lines[startLine].Count);
        endCol = Math.Clamp(endCol, 0, _lines[endLine].Count);

        // Intervalo invertido entre linhas: normaliza para início < fim.
        if (startLine > endLine)
        {
            (startLine, endLine) = (endLine, startLine);
            (startCol, endCol) = (endCol, startCol);
        }

        if (startLine == endLine)
        {
            int count = endCol - startCol;
            if (count > 0) _lines[startLine].RemoveRange(startCol, count);
            return;
        }

        var suffix = _lines[endLine].Skip(endCol).ToList();
        _lines[startLine].RemoveRange(startCol, _lines[startLine].Count - startCol);
        
        int linesToRemove = endLine - startLine;
        _lines.RemoveRange(startLine + 1, linesToRemove);
        
        _lines[startLine].AddRange(suffix);
    }

    public void BreakLine(int line, int column)
    {
        EnsureLineExists(line);
        column = Math.Clamp(column, 0, _lines[line].Count);
        
        var restOfLine = _lines[line].Skip(column).ToList();
        _lines[line].RemoveRange(column, restOfLine.Count);
        _lines.Insert(line + 1, restOfLine);
    }

    public void Backspace(int line, int column)
    {
        if (line < 0 || line >= _lines.Count) return;
    
        if (column > _lines[line].Count) 
        {
            column = _lines[line].Count; 
        }

        if (column > 0)
        {
            int start = GraphemeBoundaries.Prev(CollectionsMarshal.AsSpan(_lines[line]), column);
            _lines[line].RemoveRange(start, column - start);
        }
        else if (line > 0)
        {
            _lines[line - 1].AddRange(_lines[line]);
            _lines.RemoveAt(line);
        }
    }

    public void Delete(int line, int column)
    {
        if (line < 0 || line >= _lines.Count) return;
        if (column < 0) return;

        if (column < _lines[line].Count)
        {
            var span = CollectionsMarshal.AsSpan(_lines[line]);
            int start = GraphemeBoundaries.Snap(span, column);
            int end = GraphemeBoundaries.Next(span, column);
            _lines[line].RemoveRange(start, end - start);
        }
        else if (line < _lines.Count - 1)
        {
            _lines[line].AddRange(_lines[line + 1]);
            _lines.RemoveAt(line + 1);
        }
    }

    public TextMemento TakeSnapshot(int line, int col)
    {
        var linesCopy = _lines.Select(l => l.ToList()).ToList();
        return new TextMemento(linesCopy, line, col);
    }

    public void RestoreSnapshot(TextMemento memento)
    {
        this._lines = memento.Lines.Select(l => l.ToList()).ToList();
        if (this._lines.Count == 0) _lines.Add(new List<char>());
    }

    private void EnsureLineExists(int line)
    {
        while (_lines.Count <= line) _lines.Add(new List<char>());
    }
    
    public void LoadText(string content)
    {
        _lines = content.Replace("\r", "")
            .Split('\n')
            .Select(line => line.ToList())
            .ToList();
    
        if (_lines.Count == 0) _lines.Add(new List<char>());
    }
    
    public string GetLine(int index)
    {
        if (index < 0 || index >= _lines.Count) 
            return string.Empty;
        
        return new string(_lines[index].ToArray());
    }
}