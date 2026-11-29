using SkiaSharp;
using SLText.Core.Abstractions;
using SLText.Core.Engine.Model;
using SLText.View.Abstractions;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

public class FileExplorerComponent : IComponent, IThemeable
{
    public SKRect Bounds { get; set; }
    public bool IsVisible { get; set; } = false;
    public float Width { get; set; } = 250;
    private EditorTheme _theme = EditorTheme.Dark;
    private readonly SKFont _font = PaintCache.Shared.Font(14);
    
    private readonly IFileSystem _fileSystem;
    private List<FileNode> _rootNodes = new();
    private string? _currentRootPath;
    private const float ItemHeight = 25;
    public string? RootDirectory => _currentRootPath;
    public event Action<string>? RootChanged;
    public bool HasRoot => !string.IsNullOrEmpty(_currentRootPath);
    
    private float _scrollY = 0;
    public float ScrollY { get => _scrollY; set => _scrollY = value; }
    private float _maxContentWidth = 0; 
    private string? _selectedFilePath;
    
    private float _scrollX = 0;
    public float ScrollX { get => _scrollX; set => _scrollX = value; }
    
    private float _lastMouseY;
    private float _lastMouseX;
    
    private bool _isDraggingVertical;
    private bool _isDraggingHorizontal;
    
    private readonly TextInputField _search = new();
    private string _searchText => _search.Text;
    public string SearchText => _searchText;
    public bool IsFocused { get; set; }
    private readonly FileTreeFilter _filter = new();
    private IEnumerable<FileNode> Roots => _filter.Roots(_rootNodes);
    
    public FileExplorerComponent(IFileSystem fileSystem) => _fileSystem = fileSystem;

    public void SetSelectedFile(string? path) => _selectedFilePath = path;
    
    public void HandleSearchInput(string text, bool backspace)
    {
        _search.Apply(text, backspace);
        ApplyFilter();
        // O filtro muda a altura da lista: sem voltar ao topo, os resultados podem ficar acima da área visível.
        _scrollY = 0;
        _scrollX = 0;
    }
    
    private void ApplyFilter()
    {
        if (string.IsNullOrEmpty(_searchText)) _filter.Clear();
        else _filter.Apply(_rootNodes, _searchText.ToLower(), LoadSubNodes);
    }
    
    public void SetRootDirectory(string path)
    {
        if (!_fileSystem.DirectoryExists(path)) return;
        
        if (_currentRootPath == path) return;

        _currentRootPath = path;
        _scrollY = 0;
        _maxContentWidth = 0;
        Refresh();
        RootChanged?.Invoke(path);
    }
    
    private float GetTotalHeight(IEnumerable<FileNode> nodes)
    {
        float height = 0;
        foreach (var node in nodes)
        {
            height += ItemHeight;
            if (_filter.IsOpen(node))
                height += GetTotalHeight(_filter.Children(node));
        }
        return height;
    }
    
    public void ApplyScroll(float deltaX, float deltaY)
    {
        float totalHeight = GetTotalHeight(Roots);
        float maxScrollY = Math.Max(0, totalHeight - Bounds.Height + 60);
        _scrollY = Math.Clamp(_scrollY + deltaY, 0, maxScrollY);

        float maxScrollX = Math.Max(0, _maxContentWidth - Bounds.Width + 40);
        _scrollX = Math.Clamp(_scrollX + deltaX, 0, maxScrollX);
    }
    
    public void Refresh()
    {
        if (string.IsNullOrEmpty(_currentRootPath)) return;
        
        _rootNodes.Clear();
        _rootNodes.AddRange(ListNodes(_currentRootPath, 0));
        if (!string.IsNullOrEmpty(_searchText)) ApplyFilter();
    }

    /// <summary>Pastas primeiro, depois por nome.</summary>
    private IEnumerable<FileNode> ListNodes(string directory, int level) =>
        _fileSystem.GetFileSystemEntries(directory)
            .OrderByDescending(e => _fileSystem.DirectoryExists(e))
            .ThenBy(e => e)
            .Select(e => new FileNode(e, _fileSystem, level));

    public void ApplyTheme(EditorTheme theme) => _theme = theme;
    
    private void DrawFolderIcon(SKCanvas canvas, float x, float y, bool isOpen)
    {
        float size = 12;
        float ty = y - size + 2;
        var paint = PaintCache.Shared.Fill(_theme.FolderIcon);
        
        var rect = new SKRect(x, ty, x + size, ty + (size * 0.8f));
        canvas.DrawRect(rect, paint);
        canvas.DrawRect(new SKRect(x, ty - 2, x + size * 0.4f, ty), paint);
    }
    
    private void DrawFileIcon(SKCanvas canvas, float x, float y, string fileName)
    {
        var paint = PaintCache.Shared.Fill(fileName.EndsWith(".cs") ? _theme.FileIconCSharp : _theme.FileIconDefault);
        float size = 10;
        float ty = y - size + 1;
        
        var rect = new SKRect(x, ty, x + size, ty + size + 2);
        canvas.DrawRect(rect, paint);
    }
    
    public void Render(SKCanvas canvas)
    {
        if (!IsVisible) return;
        _maxContentWidth = 0;

        var cache = PaintCache.Shared;
        canvas.DrawRect(Bounds, cache.Fill(_theme.ExplorerBackground, antiAlias: false));
        
        var searchRect = new SKRect(Bounds.Left + 5, Bounds.Top + 5, Bounds.Right - 5, Bounds.Top + 35);
        canvas.DrawRoundRect(searchRect, 4, 4, cache.Fill(_theme.StatusBarBackground, antiAlias: false));
        
        if (IsFocused)
            canvas.DrawRoundRect(searchRect, 4, 4, cache.Stroke(_theme.ExplorerItemActive, 0, antiAlias: false));

        var textPaint = cache.Fill(_theme.Foreground);
        canvas.DrawText(string.IsNullOrEmpty(_searchText) && !IsFocused ? "Search..." : _searchText, 
            searchRect.Left + 10, searchRect.MidY + 5, _font, textPaint);
        
        canvas.Save();
        var listBounds = new SKRect(Bounds.Left, Bounds.Top + 40, Bounds.Right, Bounds.Bottom);
        canvas.ClipRect(listBounds);
        canvas.Translate(-_scrollX, -_scrollY);
        
        float yOffset = Bounds.Top + 60;
        
        foreach (var node in Roots)
        {
            RenderNode(canvas, node, ref yOffset, textPaint);
        }
        
        canvas.Restore();
        DrawScrollbars(canvas);
        
        canvas.DrawLine(Bounds.Right, Bounds.Top, Bounds.Right, Bounds.Bottom, cache.Fill(_theme.LineHighlight.WithAlpha(120), antiAlias: false));
    }
    
    private void RenderNode(SKCanvas canvas, FileNode node, ref float y, SKPaint paint)
    {
        float relativeY = y - ScrollY;
        float xOffset = Bounds.Left + 15 + (node.Level * 20); 
        
        float textWidth = _font.MeasureText(node.Name);
        _maxContentWidth = Math.Max(_maxContentWidth, xOffset + textWidth + 50);

        if (relativeY >= Bounds.Top - ItemHeight && relativeY <= Bounds.Bottom + ItemHeight)
        {
            if (node.FullPath == _selectedFilePath)
            {
                var cache = PaintCache.Shared;
                canvas.DrawRect(new SKRect(Bounds.Left, y - 18, Bounds.Right, y + 7), cache.Fill(_theme.ExplorerSelection, antiAlias: false));
                canvas.DrawRect(new SKRect(Bounds.Left, y - 18, Bounds.Left + 3, y + 7), cache.Fill(_theme.ExplorerItemActive, antiAlias: false));
            }

            if (node.IsDirectory)
                DrawFolderIcon(canvas, xOffset, y, _filter.IsOpen(node));
            else
                DrawFileIcon(canvas, xOffset, y, node.Name);
            
            //highlight
            float currentX = xOffset + 20;
            string name = node.Name;
            string query = _searchText.ToLower();

            if (!string.IsNullOrEmpty(query) && name.ToLower().Contains(query))
            {
                int startIndex = name.ToLower().IndexOf(query);

                string prefix = name.Substring(0, startIndex);
                canvas.DrawText(prefix, currentX, y, _font, paint);
                currentX += _font.MeasureText(prefix);
                
                string match = name.Substring(startIndex, query.Length);
                var highlightRect = new SKRect(currentX, y - 13, currentX + _font.MeasureText(match), y + 3);
                canvas.DrawRect(highlightRect, PaintCache.Shared.Fill(_theme.LineHighlight.WithAlpha(180), antiAlias: false));
                
                canvas.DrawText(match, currentX, y, _font, paint);
                currentX += _font.MeasureText(match);
                
                string suffix = name.Substring(startIndex + query.Length);
                canvas.DrawText(suffix, currentX, y, _font, paint);
                
            }
            else
            {
                var namePaint = PaintCache.Shared.Fill(node.FullPath == _selectedFilePath ? SKColors.White : _theme.Foreground);
                canvas.DrawText(node.Name, xOffset + 20, y, _font, namePaint); 
            }
            
            
        }

        y += ItemHeight;

        if (_filter.IsOpen(node))
        {
            foreach (var child in _filter.Children(node))
                RenderNode(canvas, child, ref y, paint);
        }
    }
    
    public FileNode? GetNodeAt(float mouseX, float mouseY)
    {
        if (mouseY < Bounds.Top + 40) return null;
    
        if (!IsVisible || !Bounds.Contains(mouseX, mouseY)) return null;

        float adjustedMouseY = mouseY + _scrollY;
    
        float currentY = Bounds.Top + 60; 
    
        return FindNodeRecursive(Roots, adjustedMouseY, ref currentY);
    }
    
    private void DrawScrollbars(SKCanvas canvas)
    {
        var scrollPaint = PaintCache.Shared.Fill(_theme.LineHighlight.WithAlpha(150));

        float totalHeight = GetTotalHeight(Roots) + 60;
        if (totalHeight > Bounds.Height)
        {
            float viewRatio = Bounds.Height / totalHeight;
            float barHeight = Math.Max(20, Bounds.Height * viewRatio);
            float barY = Bounds.Top + (_scrollY / totalHeight) * Bounds.Height;
        
            var vBar = new SKRect(Bounds.Right - 7, barY, Bounds.Right - 1, barY + barHeight);
            canvas.DrawRoundRect(vBar, 3, 3, scrollPaint);
        }

        if (_maxContentWidth > Bounds.Width)
        {
            float viewRatio = Bounds.Width / _maxContentWidth;
            float barWidth = Math.Max(20, Bounds.Width * viewRatio);
            float barX = Bounds.Left + (_scrollX / _maxContentWidth) * Bounds.Width;
        
            var hBar = new SKRect(barX, Bounds.Bottom - 7, barX + barWidth, Bounds.Bottom - 1);
            canvas.DrawRoundRect(hBar, 3, 3, scrollPaint);
        }
    }
    
    private FileNode? FindNodeRecursive(IEnumerable<FileNode> nodes, float targetY, ref float currentY)
    {
        foreach (var node in nodes)
        {
            var rect = new SKRect(Bounds.Left, currentY - 15, Bounds.Right, currentY + 10);
        
            if (targetY >= rect.Top && targetY <= rect.Bottom)
            {
                return node;
            }

            currentY += ItemHeight;

            if (_filter.IsOpen(node))
            {
                var found = FindNodeRecursive(_filter.Children(node), targetY, ref currentY);
                if (found != null) return found;
            }
        }
        return null;
    }
    
    public void LoadSubNodes(FileNode node)
    {
        if (!node.IsDirectory) return;

        try
        {
            node.Children.Clear();
            node.Children.AddRange(ListNodes(node.FullPath, node.Level + 1));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro ao acessar pasta: {ex.Message}");
        }
    }
    
    public void OnFolderCollapsed()
    {
        _maxContentWidth = 0; 
    }
    
    public void ClearSearch()
    {
        _search.Clear();
        IsFocused = false;
        _filter.Clear();   // o filtro não altera os nós: a árvore volta como o usuário a deixou
        _scrollY = 0;
    }
    
    public void OnMouseDown(float x, float y)
    {
        _isDraggingVertical = false;
        _isDraggingHorizontal = false;

        float totalHeight = GetTotalHeight(Roots) + 60;
        if (totalHeight > Bounds.Height)
        {
            float viewRatio = Bounds.Height / totalHeight;
            float barHeight = Math.Max(20, Bounds.Height * viewRatio);
            float barY = Bounds.Top + (_scrollY / totalHeight) * Bounds.Height;
            var vBarRect = new SKRect(Bounds.Right - 10, barY, Bounds.Right, barY + barHeight); // Área de clique um pouco maior (10px)
        
            if (vBarRect.Contains(x, y)) {
                _isDraggingVertical = true;
                _lastMouseY = y;
                return;
            }
        }

        if (_maxContentWidth > Bounds.Width)
        {
            float viewRatio = Bounds.Width / _maxContentWidth;
            float barWidth = Math.Max(20, Bounds.Width * viewRatio);
            float barX = Bounds.Left + (_scrollX / _maxContentWidth) * Bounds.Width;
            var hBarRect = new SKRect(barX, Bounds.Bottom - 10, barX + barWidth, Bounds.Bottom);
        
            if (hBarRect.Contains(x, y)) {
                _isDraggingHorizontal = true;
                _lastMouseX = x;
            }
        }
    }
    
    public void OnMouseMove(float x, float y)
    {
        if (_isDraggingVertical)
        {
            float totalHeight = GetTotalHeight(Roots) + 60;
            float deltaY = y - _lastMouseY;
            float scrollDelta = (deltaY / Bounds.Height) * totalHeight;
            ApplyScroll(0, scrollDelta);
            _lastMouseY = y;
        }
        else if (_isDraggingHorizontal)
        {
            float deltaX = x - _lastMouseX;
            float scrollDelta = (deltaX / Bounds.Width) * _maxContentWidth;
            ApplyScroll(scrollDelta, 0);
            _lastMouseX = x;
        }
    }
    
    public bool WasDragging => _isDraggingVertical || _isDraggingHorizontal;
    public void OnMouseUp() 
    {
        _isDraggingVertical = false;
        _isDraggingHorizontal = false;
    }
    
    public bool IsOnResizeBorder(float x)
    {
        float borderX = Bounds.Right;
        return x >= borderX - 5 && x <= borderX + 5;
    }
    
    public void Update(double deltaTime) { }
}