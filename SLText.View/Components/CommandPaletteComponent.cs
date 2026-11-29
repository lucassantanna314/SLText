using SkiaSharp;
using SLText.Core.Engine;
using SLText.View.Abstractions;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

public class CommandPaletteComponent : IComponent, IThemeable
{
    public SKRect Bounds { get; set; }
    public bool IsVisible { get; set; }
    private EditorTheme _theme = EditorTheme.Dark;
    
    private readonly TextInputField _filter = new();
    private List<EditorCommand> _allCommands = new();
    private List<EditorCommand> _filteredCommands = new();
    private int _selectedIndex = 0;
    
    private readonly SKFont _font = PaintCache.Shared.Font(14);
    private readonly SKFont _shortcutFont = PaintCache.Shared.Font(11);
    
    public void ApplyTheme(EditorTheme theme) 
    {
        _theme = theme;
    }
    
    public void LoadCommands(List<EditorCommand> commands)
    {
        _allCommands = commands;
        _filter.Clear();
        _selectedIndex = 0;
        ApplyFilter();
    }
    
    public void HandleInput(string text, bool backspace)
    {
        _filter.Apply(text, backspace);
        ApplyFilter();
    }
    
    private void ApplyFilter()
    {
        _filteredCommands = _allCommands
            .Where(c => c.FullName.Contains(_filter.Text, StringComparison.OrdinalIgnoreCase))
            .ToList();
        
        _selectedIndex = Math.Clamp(_selectedIndex, 0, Math.Max(0, _filteredCommands.Count - 1));
    }
    
    public void MoveSelection(int delta)
    {
        if (_filteredCommands.Count == 0) return;
        _selectedIndex = (_selectedIndex + delta + _filteredCommands.Count) % _filteredCommands.Count;
    }
    
    public EditorCommand? GetSelectedCommand()
    {
        if (_selectedIndex >= 0 && _selectedIndex < _filteredCommands.Count)
            return _filteredCommands[_selectedIndex];
        return null;
    }

    public void Render(SKCanvas canvas)
    {
        if (!IsVisible) return;

        var windowBounds = Bounds;
        
        var cache = PaintCache.Shared;
        canvas.DrawRect(windowBounds, cache.Fill(SKColors.Black.WithAlpha(150), antiAlias: false));
        
        float width = 500;
        float height = Math.Min(400, 40 + (_filteredCommands.Count * 35));
        var panelRect = new SKRect(
            windowBounds.MidX - width / 2,
            windowBounds.Top + 100,
            windowBounds.MidX + width / 2,
            windowBounds.Top + 100 + height
        );

        canvas.DrawRoundRect(panelRect, 8, 8, cache.Fill(_theme.StatusBarBackground));
        
        float y = panelRect.Top + 30;
        canvas.DrawText($"> {_filter.Text}_", panelRect.Left + 20, y, _font, cache.Fill(_theme.Foreground));
        
        canvas.DrawLine(panelRect.Left, y + 10, panelRect.Right, y + 10, cache.Fill(_theme.LineHighlight));
        
        y += 35;
        for (int i = 0; i < _filteredCommands.Count; i++)
        {
            var cmd = _filteredCommands[i];
            bool isSelected = i == _selectedIndex;

            if (isSelected)
            {
                canvas.DrawRect(new SKRect(panelRect.Left, y - 22, panelRect.Right, y + 10), cache.Fill(_theme.ExplorerSelection));
            }

            var textPaint = cache.Fill(isSelected 
                ? (_theme.Background.Red > 128 ? SKColors.Black : SKColors.White) 
                : _theme.Foreground);

            canvas.DrawText(cmd.FullName, panelRect.Left + 20, y, _font, textPaint);
            
            if (!string.IsNullOrEmpty(cmd.Shortcut))
            {
                canvas.DrawText(cmd.Shortcut, panelRect.Right - 120, y, _shortcutFont, cache.Fill(_theme.Foreground.WithAlpha(120)));
            }

            y += 30;
            if (y > panelRect.Bottom - 10) break;
        }
    }

    public void Update(double deltaTime) { }
}