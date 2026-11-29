using SkiaSharp;
using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.View.Abstractions;
using SLText.View.Rendering;
using SLText.View.Styles;

namespace SLText.View.Components;

public readonly record struct TabHit(int Index, bool IsCloseButton);

public class TabComponent : IComponent, IThemeable
{
    public SKRect Bounds { get; set; }
    private readonly DocumentManager _documents;
    private readonly SKFont _font = PaintCache.Shared.Font(12);
    private EditorTheme _theme = EditorTheme.Dark;
    
    private const float TabMinWidth = 130;
    private const float TabHeight = 35;
    private const float TabSpacing = 2;
    private const float CloseButtonThreshold = 100;

    private float _scrollX = 0;
    public float ScrollX { get => _scrollX; set => _scrollX = value; }

    public TabComponent(DocumentManager documents)
    {
        _documents = documents;
    }

    public void ApplyTheme(EditorTheme theme) => _theme = theme;

    public void Render(SKCanvas canvas)
    {
        if (_documents.Documents.Count == 0) return;

        var cache = PaintCache.Shared;
        canvas.DrawRect(Bounds, cache.Fill(_theme.StatusBarBackground, antiAlias: false));

        canvas.Save();
        canvas.ClipRect(Bounds);
        canvas.Translate(-_scrollX, 0);

        float currentX = Bounds.Left + 5;

        for (int i = 0; i < _documents.Documents.Count; i++)
        {
            var tab = _documents.Documents[i];
            bool isActive = i == _documents.ActiveIndex;

            var tabRect = new SKRect(currentX, Bounds.Top + 5, currentX + TabMinWidth, Bounds.Bottom);

            var tabColor = tab.IsDirty
                ? _theme.TabDirtyBackground
                : (isActive ? _theme.Background : _theme.LineHighlight.WithAlpha(150));
            canvas.DrawRoundRect(tabRect, 4, 4, cache.Fill(tabColor));

            {
                var textPaint = cache.Fill(tab.IsDirty
                    ? _theme.TabDirtyForeground
                    : (isActive ? _theme.Foreground : _theme.Foreground.WithAlpha(150)));
                
                float textY = tabRect.MidY + (_font.Size / 3);

                string dirtyPrefix = tab.IsDirty ? "* " : "";
                string title = dirtyPrefix + tab.Title;

                if (_font.MeasureText(title) > TabMinWidth - 40)
                {
                    title = title.Substring(0, Math.Min(title.Length, 10)) + "...";
                }

                canvas.DrawText(title, tabRect.Left + 10, textY, _font, textPaint);

                if (isActive)
                {
                    var accentPaint = cache.Fill(_theme.TabActiveAccent, antiAlias: false);
                    var accentRect = new SKRect(tabRect.Left, tabRect.Bottom - 3, tabRect.Right, tabRect.Bottom);
                    canvas.DrawRect(accentRect, accentPaint);

                    canvas.DrawText("×", tabRect.Right - 20, textY, _font, textPaint);
                }
            }

            currentX += TabMinWidth + 2;
        }
        
        canvas.DrawLine(Bounds.Left, Bounds.Bottom, Bounds.Right, Bounds.Bottom,
            cache.Fill(_theme.LineHighlight.WithAlpha(100), antiAlias: false));

        canvas.Restore();
    }

    public int GetTabIndexAt(float x, float y)
    {
        if (!Bounds.Contains(x, y)) return -1;

        float adjustedX = x - Bounds.Left + _scrollX;
        int index = (int)(adjustedX / (TabMinWidth + 2));

        if (index >= 0 && index < _documents.Documents.Count) return index;
        return -1;
    }

    /// <summary>
    /// Hit-test do clique: aba sob o ponto e se caiu na zona do botão de fechar.
    /// Preserva a geometria histórica do handler de mouse: passo de aba (130 + 2) e zona de fechar
    /// a partir de 100 px, medidos a partir de Bounds.Left (somando o scroll horizontal).
    /// </summary>
    public TabHit? HitTest(float x, float y)
    {
        int index = GetTabIndexAt(x, y);
        if (index == -1) return null;

        float relativeX = (x - Bounds.Left + _scrollX) % (TabMinWidth + TabSpacing);
        return new TabHit(index, relativeX > CloseButtonThreshold);
    }

    public void ApplyScroll(float deltaX)
    {
        float totalWidth = _documents.Documents.Count * (TabMinWidth + 2);
        float maxScroll = Math.Max(0, totalWidth - Bounds.Width + 20);
        _scrollX = Math.Clamp(_scrollX + deltaX, 0, maxScroll);
    }
    
    public void EnsureActiveTabVisible()
    {
        if (_documents.ActiveIndex == -1) return;

        float tabStartX = 5 + (_documents.ActiveIndex * (TabMinWidth + 2));
        float tabEndX = tabStartX + TabMinWidth;

        if (tabStartX < _scrollX)
        {
            _scrollX = tabStartX - 10; 
        }
        else if (tabEndX > _scrollX + Bounds.Width)
        {
            _scrollX = tabEndX - Bounds.Width + 10;
        }

        ApplyScroll(0); 
    }

    public float GetRequiredHeight() => TabHeight;
    public void Update(double deltaTime) { }
}