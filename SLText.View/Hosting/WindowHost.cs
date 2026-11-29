using Silk.NET.Core;
using Silk.NET.Windowing;
using SkiaSharp;

namespace SLText.View.Hosting;

/// <summary>
/// Objeto "humble": janela Silk, contexto GL/Skia, surface e loop. Só repassa eventos;
/// nenhuma regra de editor mora aqui.
/// </summary>
public sealed class WindowHost : IDisposable
{
    private readonly IWindow _window;
    private GRContext _grContext = null!;
    private SKSurface _surface = null!;

    /// <summary>Disparado após GL/Skia/surface/ícone prontos.</summary>
    public event Action? Loaded;
    /// <summary>Desenho de um quadro; o host faz o Flush depois.</summary>
    public event Action<double, SKCanvas>? FrameRendered;
    public event Action<double>? Updated;
    public event Action? Closing;

    public WindowHost(string title, int width, int height)
    {
        var options = WindowOptions.Default;
        options.Size = new Silk.NET.Maths.Vector2D<int>(width, height);
        options.Title = title;
        _window = Silk.NET.Windowing.Window.Create(options);

        _window.Closing += () => Closing?.Invoke();
        _window.Load += OnLoad;
        _window.Render += OnRender;
        _window.Update += dt => Updated?.Invoke(dt);
        _window.FramebufferResize += _ => SetupSurface();
    }

    /// <summary>Janela Silk, para criar input e ouvir foco (o roteamento é da V3).</summary>
    public IWindow Window => _window;
    public float Width => _window.Size.X;
    public float Height => _window.Size.Y;

    public string Title
    {
        get => _window.Title;
        set => _window.Title = value;
    }

    public void Run() => _window.Run();

    private void OnLoad()
    {
        // Inicializa Skia com o contexto da GPU da Silk.NET
        // O resolver precisa vir do GLFW: GRGlInterface.Create() sem argumentos só reconhece GLX
        // e retorna null em Wayland (contexto EGL).
        var glContext = _window.GLContext
            ?? throw new InvalidOperationException("A janela não expõe um contexto OpenGL.");
        var interface_ = GRGlInterface.Create(proc => glContext.GetProcAddress(proc))
            ?? throw new InvalidOperationException("GRGlInterface.Create retornou null (driver OpenGL?).");
        _grContext = GRContext.CreateGl(interface_)
            ?? throw new InvalidOperationException("GRContext.CreateGl retornou null.");
        SetupSurface();
        SetWindowIcon();
        PlatformWindowService.ApplyDarkTitleBar(_window);

        Loaded?.Invoke();
    }

    private void OnRender(double dt)
    {
        FrameRendered?.Invoke(dt, _surface.Canvas);
        _grContext.Flush();
    }

    private void SetupSurface()
    {
        var target = new GRBackendRenderTarget(_window.Size.X, _window.Size.Y, 0, 8, new GRGlFramebufferInfo(0, 0x8058));
        _surface = SKSurface.Create(_grContext, target, GRSurfaceOrigin.BottomLeft, SKColorType.Rgba8888);
    }

    private void SetWindowIcon()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "icon.png");
        if (!File.Exists(path)) return;

        using var stream = File.OpenRead(path);
        using var bitmap = SKBitmap.Decode(stream);

        using var rgbaBitmap = new SKBitmap(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Premul);

        using (var canvas = new SKCanvas(rgbaBitmap))
        {
            canvas.DrawBitmap(bitmap, 0, 0);
        }

        var icon = new RawImage(rgbaBitmap.Width, rgbaBitmap.Height, rgbaBitmap.Bytes);
        _window.SetWindowIcon(new[] { icon });
    }

    public void Dispose()
    {
        _surface?.Dispose();
        _grContext?.Dispose();
        _window?.Dispose();
    }
}
