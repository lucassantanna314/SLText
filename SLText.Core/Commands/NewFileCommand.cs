using SLText.Core.Interfaces;

namespace SLText.Core.Commands;

public class NewFileCommand : ICommand
{
    private readonly Action<string?, bool> _onSuccess;

    public NewFileCommand(Action<string?, bool> onSuccess)
    {
        _onSuccess = onSuccess;
    }

    public void Execute()
    {
        _onSuccess?.Invoke(null, true);
    }

    public void Undo() { }
}