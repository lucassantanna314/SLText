using SkiaSharp;
using SLText.View.Abstractions;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

public class SearchComponent : IThemeable
{
    public bool IsVisible { get; set; }
    private readonly TextInputField _input = new();
    public string SearchText => _input.Text;
    public bool IsFilesMode { get; set; } 
    
    private SKRect _bounds;
    private readonly SKFont _font = PaintCache.Shared.Font(14, subpixel: true);
    private EditorTheme _theme = EditorTheme.Dark;
    
    public void ApplyTheme(EditorTheme theme) => _theme = theme;
    
    public void Render(SKCanvas canvas, SKRect windowBounds, EditorTheme theme)
    {
        if (!IsVisible) return;

        float width = 350; 
        float height = 45;
        
        _bounds = new SKRect(
            windowBounds.Right - width - 20, 
            windowBounds.Top + 20, 
            windowBounds.Right - 20, 
            windowBounds.Top + 20 + height
        );

        var cache = PaintCache.Shared;
        canvas.DrawRoundRect(_bounds, 6, 6, cache.Fill(theme.Background));
        canvas.DrawRoundRect(_bounds, 6, 6, cache.Stroke(theme.LineHighlight, 1));

        var textPaint = cache.Fill(theme.Foreground);
        
        string prefix = IsFilesMode ? "Search Files: " : "Find: ";
        string fullText = prefix + SearchText + "_"; // Cursor visual simples
        
        canvas.DrawText(fullText, _bounds.Left + 15, _bounds.MidY + (_font.Size / 3), _font, textPaint);
    }

    public void HandleInput(string key, bool backspace)
    {
        if (backspace) _input.Backspace();
        else if (key.Length == 1) _input.Insert(key);
    }

    public void Clear() => _input.Clear();
}