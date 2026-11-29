using SLText.Core.Engine;
using SLText.Core.Input;
using SLText.View.Abstractions;
using SLText.View.Styles;

namespace SLText.View.Controllers;

/// <summary>Mantém os componentes temáveis registrados e aplica o tema a todos.</summary>
public class ThemeController : ICommandProvider
{
    private readonly List<IThemeable> _themeables = new();

    public EditorTheme Current { get; private set; }
    public bool IsDark => Current.Background.Red < 128;

    public event Action<EditorTheme>? ThemeChanged;

    public ThemeController(EditorTheme? initial = null) => Current = initial ?? EditorTheme.Dark;

    /// <summary>Registra componentes e já aplica o tema atual a eles.</summary>
    public void Register(params IThemeable[] themeables)
    {
        foreach (var t in themeables)
        {
            if (_themeables.Contains(t)) continue;
            _themeables.Add(t);
            t.ApplyTheme(Current);
        }
    }

    public void Apply(EditorTheme theme)
    {
        Current = theme;
        foreach (var t in _themeables) t.ApplyTheme(theme);
        ThemeChanged?.Invoke(theme);
    }

    public void RegisterCommands(CommandRegistry registry) =>
        registry.Register(new EditorCommand("View", "Toggle Light/Dark Theme", Toggle, KeyChord.Parse("Ctrl+T")));

    public void Toggle() => Apply(IsDark ? EditorTheme.Light : EditorTheme.Dark);
}
