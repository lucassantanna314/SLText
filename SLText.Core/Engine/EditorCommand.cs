using SLText.Core.Input;
using SLText.Core.Interfaces;

namespace SLText.Core.Engine;

/// <summary>
/// Comando do editor: aparece na paleta e, se tiver <see cref="Chord"/>, responde ao atalho.
/// (Namespace mantido em Engine para não quebrar a View; a V1 pode movê-lo.)
/// </summary>
public class EditorCommand
{
    public string Name { get; set; }
    public string Category { get; set; }
    public Action Action { get; set; }
    public KeyChord? Chord { get; }
    /// <summary>Texto de atalho para comandos sem chord real (ex.: "Ctrl++"); sobrepõe o chord na exibição.</summary>
    public string? ShortcutLabel { get; }
    /// <summary>Quando false o comando só responde ao atalho e não é listado na paleta.</summary>
    public bool InPalette { get; }
    /// <summary>Quando não nulo, o comando é desfazível: o registro o executa pelo UndoManager.</summary>
    public Func<ICommand>? Factory { get; private init; }
    public bool IsUndoable => Factory != null;

    public string Shortcut => !string.IsNullOrEmpty(ShortcutLabel) ? ShortcutLabel : Chord?.ToString() ?? "";

    /// <summary>Comando só de paleta (shortcut é apenas texto).</summary>
    public EditorCommand(string category, string name, Action action, string shortcut = "")
    {
        Category = category;
        Name = name;
        Action = action;
        ShortcutLabel = shortcut;
        InPalette = true;
    }

    public EditorCommand(string category, string name, Action action, KeyChord chord, bool inPalette = true, string? label = null)
    {
        Category = category;
        Name = name;
        Action = action;
        Chord = chord;
        ShortcutLabel = label;
        InPalette = inPalette;
    }

    /// <summary>Comando desfazível: cada execução cria um novo <see cref="ICommand"/> pela fábrica.</summary>
    public static EditorCommand Undoable(string category, string name, Func<ICommand> factory, KeyChord? chord = null, bool inPalette = true)
    {
        var command = chord is { } c
            ? new EditorCommand(category, name, () => { }, c, inPalette) { Factory = factory }
            : new EditorCommand(category, name, () => { }, "") { Factory = factory };
        return command;
    }

    public string FullName => $"{Category}: {Name}";
}
