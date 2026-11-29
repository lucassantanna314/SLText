using SkiaSharp;

namespace SLText.View.Layout;

/// <summary>Entradas do cálculo de layout (tudo que influencia a geometria).</summary>
public readonly record struct LayoutInput(
    float WindowWidth,
    float WindowHeight,
    bool ExplorerVisible,
    float ExplorerWidth,
    bool TerminalVisible,
    float TerminalHeight,
    float TabHeight);

/// <summary>Retângulos calculados. Terminal só é significativo quando visível (senão é Empty).</summary>
public readonly record struct LayoutResult(
    SKRect Explorer,
    SKRect Tabs,
    SKRect Terminal,
    SKRect Editor,
    SKRect StatusBar,
    SKRect Overlay);

/// <summary>Cálculo puro (sem GL; só o struct SKRect) da posição de cada componente.</summary>
public static class LayoutManager
{
    public const float FooterHeight = 25;

    public static LayoutResult Compute(LayoutInput i)
    {
        float width = i.WindowWidth;
        float height = i.WindowHeight;
        float terminalHeight = i.TerminalVisible ? i.TerminalHeight : 0;
        float explorerWidth = i.ExplorerVisible ? i.ExplorerWidth : 0;
        float contentBottom = height - FooterHeight;
        float editorBottom = contentBottom - terminalHeight;

        return new LayoutResult(
            Explorer: new SKRect(0, 0, explorerWidth, contentBottom),
            Tabs: new SKRect(explorerWidth, 0, width, i.TabHeight),
            Terminal: i.TerminalVisible
                ? new SKRect(explorerWidth, editorBottom, width, contentBottom)
                : SKRect.Empty,
            Editor: new SKRect(explorerWidth, i.TabHeight, width, editorBottom),
            StatusBar: new SKRect(0, contentBottom, width, height),
            Overlay: new SKRect(0, 0, width, height));
    }
}
