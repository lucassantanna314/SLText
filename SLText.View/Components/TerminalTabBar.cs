using SkiaSharp;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

/// <summary>Desenho da barra de abas do terminal.</summary>
public static class TerminalTabBar
{
    public static void Render(SKCanvas canvas, SKRect bounds, IReadOnlyList<TerminalInstance> terminals, int activeTabIndex,
        bool cursorVisible, SKFont font, EditorTheme theme, float tabHeight, float tabWidth)
    {
        float currentX = bounds.Left;
        var cache = PaintCache.Shared;
        canvas.DrawRect(bounds.Left, bounds.Top, bounds.Width, tabHeight, cache.Fill(theme.StatusBarBackground, antiAlias: false));

        for (int i = 0; i < terminals.Count; i++)
        {
            var term = terminals[i];
            bool isActive = i == activeTabIndex;
            var tabRect = new SKRect(currentX, bounds.Top, currentX + tabWidth, bounds.Top + tabHeight);

            canvas.DrawRect(tabRect, cache.Fill(isActive ? theme.Background : SKColors.Transparent, antiAlias: false));

            bool isBusy = (DateTime.Now - term.LastDataReceived).TotalSeconds < 2;

            if (isBusy)
            {
                canvas.DrawCircle(tabRect.Left + 10, tabRect.MidY, 3.5f,
                    cache.Fill(SKColors.LightGreen.WithAlpha((byte)(cursorVisible ? 255 : 150))));
            }

            var textP = cache.Fill(isActive ? theme.Foreground : theme.Foreground.WithAlpha(150));
    
            string title = term.Title;
            if (title.Length > 10) title = title.Substring(0, 8) + "..";
        
            float textOffsetX = isBusy ? 22 : 12;
            canvas.DrawText(title, tabRect.Left + textOffsetX, tabRect.MidY + 5, font, textP);

            canvas.DrawText("×", tabRect.Right - 20, tabRect.MidY + 5, font, textP);

            if (isActive) {
                canvas.DrawRect(tabRect.Left, tabRect.Bottom - 2, tabWidth, 2, cache.Fill(theme.TabActiveAccent, antiAlias: false));
            }
            currentX += tabWidth + 1;
        }

        canvas.DrawText("+", currentX + 10, bounds.Top + tabHeight/2 + 6, font, cache.Fill(theme.Foreground.WithAlpha(180)));
    }
}
