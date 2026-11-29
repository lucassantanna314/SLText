namespace SLText.View.Services;

/// <summary>Configurações do usuário (padrões embutidos + override em settings.json).</summary>
public sealed class EditorSettings
{
    public const float MinFontSize = 8;
    public const float MaxFontSize = 72;
    public const int MinTabSize = 1;
    public const int MaxTabSize = 16;

    public float FontSize { get; set; } = 16f;
    public string Theme { get; set; } = "Dark";
    public int TabSize { get; set; } = 4;
}

/// <summary>Estado de sessão, salvo à parte em session.json.</summary>
public sealed class SessionState
{
    public string? LastRootDirectory { get; set; }
    public List<string> OpenTabs { get; set; } = new();
    public string? ActiveTab { get; set; }
}
