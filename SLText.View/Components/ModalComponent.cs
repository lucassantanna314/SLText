using SkiaSharp;
using SLText.View.Abstractions;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

public class ModalComponent : IThemeable
{
    public bool IsVisible { get; set; }
    public string Title { get; set; } = "Confirmação";
    public string Message { get; set; } = "";
    
    /// <summary>Aviso simples: só o botão OK (fecha com Esc/Enter/S).</summary>
    public bool InfoOnly { get; private set; }

    public Action? OnYes { get; set; }
    public Action? OnNo { get; set; }
    public Action? OnCancel { get; set; }
    
    private SKRect _yesBtn;
    private SKRect _noBtn;
    private SKRect _cancelBtn;
    
    private readonly SKFont _font = PaintCache.Shared.Font(14, subpixel: false);
    private readonly SKFont _fontBold = PaintCache.Shared.Font(16, embolden: true);
    private DateTime _lastClosedTime = DateTime.MinValue;
    public bool IsRecentlyClosed => (DateTime.Now - _lastClosedTime).TotalMilliseconds < 100;
    
    private EditorTheme _theme = EditorTheme.Dark;
    public void ApplyTheme(EditorTheme theme) => _theme = theme;
    
    public void Render(SKCanvas canvas, SKRect windowBounds, EditorTheme theme)
    {
        if (!IsVisible) return;

        var cache = PaintCache.Shared;
        canvas.DrawRect(windowBounds, cache.Fill(new SKColor(0, 0, 0, 150), antiAlias: false));

        float width = 450;
        float height = 200;
        var rect = new SKRect(
            windowBounds.MidX - width / 2,
            windowBounds.MidY - height / 2,
            windowBounds.MidX + width / 2,
            windowBounds.MidY + height / 2
        );

        canvas.DrawRoundRect(rect, 8, 8, cache.Fill(theme.Background));
        canvas.DrawRoundRect(rect, 8, 8, cache.Stroke(theme.LineHighlight.WithAlpha(200), 1));

        var textPaint = cache.Fill(theme.Foreground);
        
        canvas.DrawText(Title, rect.Left + 20, rect.Top + 40, _fontBold, textPaint);

        float maxWidth = rect.Width - 40;
        float x = rect.Left + 20;
        float y = rect.Top + 80;
        float lineHeight = _font.Size + 5;

        string[] words = Message.Split(' ');
        string currentLine = "";

        foreach (var word in words)
        {
            string testLine = string.IsNullOrEmpty(currentLine) ? word : $"{currentLine} {word}";
            float measuredWidth = _font.MeasureText(testLine);

            if (measuredWidth > maxWidth && !string.IsNullOrEmpty(currentLine))
            {
                canvas.DrawText(currentLine, x, y, _font, textPaint);
                currentLine = word;
                y += lineHeight;
            }
            else
            {
                currentLine = testLine;
            }
        }

        if (!string.IsNullOrEmpty(currentLine))
        {
            canvas.DrawText(currentLine, x, y, _font, textPaint);
        }

        RenderButtons(canvas, rect, theme);
    }

    private void RenderButtons(SKCanvas canvas, SKRect dialogRect, EditorTheme theme)
    {
        float btnW = 90;
        float btnH = 30;
        float spacing = 10;
        float y = dialogRect.Bottom - 50;

        _cancelBtn = new SKRect(dialogRect.Right - 20 - btnW, y, dialogRect.Right - 20, y + btnH);
        _noBtn = new SKRect(_cancelBtn.Left - spacing - btnW, y, _cancelBtn.Left - spacing, y + btnH);
        _yesBtn = new SKRect(_noBtn.Left - spacing - btnW, y, _noBtn.Left - spacing, y + btnH);

        if (InfoOnly)
        {
            _yesBtn = _noBtn = default;
            DrawButton(canvas, _cancelBtn, "OK", theme);
            return;
        }

        DrawButton(canvas, _yesBtn, "Sim (S)", theme);
        DrawButton(canvas, _noBtn, "Não (N)", theme);
        DrawButton(canvas, _cancelBtn, "Esc", theme);
    }
    
    private void DrawButton(SKCanvas canvas, SKRect rect, string label, EditorTheme theme)
    {
        var cache = PaintCache.Shared;
        canvas.DrawRoundRect(rect, 4, 4, cache.Fill(theme.LineHighlight));
        
        var textPaint = cache.Fill(theme.Foreground);
        float textX = rect.MidX - (textPaint.MeasureText(label) / 2);
        canvas.DrawText(label, textX, rect.MidY + (_font.Size / 3), _font, textPaint);
    }
    
    public bool HandleKeyDown(string key)
    {
        if (!IsVisible) return false;

        if (key == "S" || key == "Enter") 
        {
            CloseWithAction(OnYes);
        }
        else if (key == "N") 
        {
            CloseWithAction(OnNo);
        }
        else if (key == "Escape") 
        {
            CloseWithAction(OnCancel);
        }

        return true;
    }
    
    public bool HandleClick(float x, float y)
    {
        if (!IsVisible) return false;

        if (_yesBtn.Contains(x, y)) { CloseWithAction(OnYes); return true; }
        if (_noBtn.Contains(x, y)) { CloseWithAction(OnNo); return true; }
        if (_cancelBtn.Contains(x, y)) { CloseWithAction(OnCancel); return true; }

        return true; 
    }
    
    public void Show(string title, string message, Action? onYes = null, Action? onNo = null, Action? onCancel = null)
    {
        Title = title;
        Message = message;
        OnYes = onYes;
        OnNo = onNo;
        OnCancel = onCancel;
        InfoOnly = false;
        IsVisible = true;
    }

    /// <summary>Mostra um aviso com um único botão OK.</summary>
    public void ShowMessage(string title, string message)
    {
        Show(title, message);
        InfoOnly = true;
    }
    
    private void CloseWithAction(Action? action)
    {
        IsVisible = false;
        _lastClosedTime = DateTime.Now;
        action?.Invoke();
    }
    
    public void TriggerRecentlyClosed()
    {
        _lastClosedTime = DateTime.Now;
    }
}