using Silk.NET.Input;
using SkiaSharp;
using SLText.View.Composition;

namespace SLText.View.Tests.Composition;

/// <summary>Atalhos para dirigir o grafo real pelo roteador (como a janela faria), sem GL.</summary>
public static class AppDriver
{
    public static bool Key(this EditorApp app, Key key, bool ctrl = false, bool shift = false, bool alt = false) =>
        app.Router.RouteKey(key, ctrl, shift, alt);

    public static void Type(this EditorApp app, string text)
    {
        foreach (char c in text) app.Router.RouteChar(c, false);
    }

    public static bool Click(this EditorApp app, float x, float y, MouseButton button = MouseButton.Left) =>
        app.Router.RouteMouseDown(x, y, button);

    public static string Text(this EditorApp app) => app.Documents.Active.Buffer.GetAllText();

    /// <summary>Define limites de layout (800x600) como o FrameRenderer faria.</summary>
    public static void Layout(this EditorApp app, bool explorer = false, bool terminal = false)
    {
        app.Explorer.IsVisible = explorer;
        app.Terminal.IsVisible = terminal;
        var l = SLText.View.Layout.LayoutManager.Compute(new SLText.View.Layout.LayoutInput(
            800, 600, explorer, app.Explorer.Width, terminal, app.Terminal.Height, app.Tabs.GetRequiredHeight()));
        app.Explorer.Bounds = l.Explorer;
        app.Tabs.Bounds = l.Tabs;
        app.Editor.Bounds = l.Editor;
        app.Terminal.Bounds = l.Terminal;
        app.StatusBar.Bounds = l.StatusBar;
    }

    public static SKBitmap Render(Action<SKCanvas> draw, int w = 800, int h = 600)
    {
        var bmp = new SKBitmap(w, h);
        using var canvas = new SKCanvas(bmp);
        draw(canvas);
        return bmp;
    }

    public static bool SameBits(SKBitmap a, SKBitmap b) => a.Bytes.AsSpan().SequenceEqual(b.Bytes);
}
