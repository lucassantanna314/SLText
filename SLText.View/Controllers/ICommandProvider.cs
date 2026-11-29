using SLText.Core.Input;

namespace SLText.View.Controllers;

/// <summary>Controller que registra seus próprios comandos no <see cref="CommandRegistry"/> (atalhos e paleta).</summary>
public interface ICommandProvider
{
    void RegisterCommands(CommandRegistry registry);
}
