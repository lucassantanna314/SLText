using SLText.Core.Engine;

namespace SLText.Core.Input;

/// <summary>Resolve uma tecla pressionada para o comando registrado e classifica teclas especiais.</summary>
public sealed class ShortcutMap
{
    private readonly CommandRegistry _registry;

    public ShortcutMap(CommandRegistry registry) => _registry = registry;

    public EditorCommand? Resolve(KeyChord chord) => _registry.TryGetByChord(chord, out var c) ? c : null;

    public static bool IsMovementKey(string key) =>
        key.Contains("Arrow") || key == "Up" || key == "Down" || key == "Left" || key == "Right" ||
        key == "Home" || key == "End" || key == "PageUp" || key == "PageDown";

    /// <summary>Teclas que, havendo seleção, primeiro apagam a seleção.</summary>
    public static bool IsDestructiveKey(string key) =>
        key == "Backspace" || key == "Delete" || key == "Enter" || key == "Tab";
}
