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

    private readonly List<EditorTheme> _available;

    /// <summary>Nomes dos temas disponíveis (embutidos + usuário).</summary>
    public IReadOnlyList<string> AvailableThemes => _available.Select(t => t.Name).ToList();

    /// <param name="initial">Tema inicial (padrão Dark).</param>
    /// <param name="available">Temas selecionáveis por nome (ex.: <see cref="ThemeLoadResult.Themes"/>); padrão Dark e Light.</param>
    public ThemeController(EditorTheme? initial = null, IEnumerable<EditorTheme>? available = null)
    {
        Current = initial ?? EditorTheme.Dark;
        _available = (available ?? new[] { EditorTheme.Dark, EditorTheme.Light }).ToList();
    }

    /// <summary>Aplica um tema pelo nome (sem diferenciar maiúsculas). Retorna false se não existir.</summary>
    public bool Apply(string name)
    {
        var theme = _available.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        if (theme == null) return false;
        Apply(theme);
        return true;
    }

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

    public void RegisterCommands(CommandRegistry registry)
    {
        registry.Register(new EditorCommand("View", "Next Theme", Next, KeyChord.Parse("Ctrl+T")));
        // A paleta não tem seletor de segundo nível: um comando por tema ("View: Theme: <nome>").
        foreach (var name in AvailableThemes)
        {
            var n = name;
            registry.Register(new EditorCommand("View", $"Theme: {n}", () => Apply(n)));
        }
    }

    /// <summary>Passa para o próximo tema da lista, voltando ao primeiro depois do último.</summary>
    public void Next()
    {
        if (_available.Count == 0) return;
        int i = _available.FindIndex(t => string.Equals(t.Name, Current.Name, StringComparison.OrdinalIgnoreCase));
        Apply(_available[(i + 1) % _available.Count]);
    }

    public void Toggle()
    {
        var target = IsDark ? "Light" : "Dark";
        if (!Apply(target)) Apply(IsDark ? EditorTheme.Light : EditorTheme.Dark);
    }
}
