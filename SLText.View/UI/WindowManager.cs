using SLText.View.Components;
using SLText.View.Controllers;
using SLText.View.Hosting;
using SLText.View.UI.Input;

namespace SLText.View.UI;

/// <summary>Casca: liga o <see cref="WindowHost"/> ao render e ao input. Sem regra de editor.</summary>
public sealed class WindowManager : IDisposable
{
    private readonly WindowHost _host;

    public WindowManager(WindowHost host, FrameRenderer frame, WindowInputBinder input,
        DocumentViewSync documentSync, TerminalComponent terminal)
    {
        _host = host;

        host.Loaded += () =>
        {
            input.Attach(host.Window);
            documentSync.Initialize();
        };
        host.FrameRendered += (_, canvas) => frame.Render(canvas, host.Width, host.Height);
        host.Updated += dt =>
        {
            frame.Update(dt);
            input.Update(dt);
        };
        host.Closing += () =>
        {
            terminal.ShutdownAllTerminals();
            Console.WriteLine("Aplicação e sub-processos encerrados com sucesso.");
        };
    }

    public void Run() => _host.Run();

    public void Dispose() => _host.Dispose();
}
