using SLText.Core.Engine;
using SLText.Core.Interfaces;

namespace SLText.Core.Input;

/// <summary>
/// Única fonte de verdade dos comandos: atalhos (<see cref="ShortcutMap"/>) e paleta leem daqui.
/// </summary>
public sealed class CommandRegistry
{
    private readonly List<EditorCommand> _commands = new();
    private readonly Dictionary<KeyChord, EditorCommand> _byChord = new();
    private readonly Action<ICommand> _executeUndoable;

    /// <param name="executeUndoable">Como executar comandos desfazíveis (normalmente via UndoManager do documento ativo).</param>
    public CommandRegistry(Action<ICommand> executeUndoable) => _executeUndoable = executeUndoable;

    public IReadOnlyList<EditorCommand> All => _commands;

    /// <summary>Comandos listados na paleta, na ordem de registro.</summary>
    public IReadOnlyList<EditorCommand> PaletteCommands => _commands.Where(c => c.InPalette).ToList();

    /// <summary>Registra o comando; um chord já usado é substituído pelo novo comando.</summary>
    public EditorCommand Register(EditorCommand command)
    {
        if (command.Factory is { } factory)
            command.Action = () => _executeUndoable(factory());

        if (command.Chord is { } chord)
        {
            if (_byChord.TryGetValue(chord, out var previous)) _commands.Remove(previous);
            _byChord[chord] = command;
        }
        _commands.Add(command);
        return command;
    }

    public bool TryGetByChord(KeyChord chord, out EditorCommand command) => _byChord.TryGetValue(chord, out command!);

    public EditorCommand? Find(string name) => _commands.FirstOrDefault(c => c.Name == name);
}
