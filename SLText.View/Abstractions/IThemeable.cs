using SLText.View.Styles;

namespace SLText.View.Abstractions;

/// <summary>Componente que precisa reagir à troca de tema.</summary>
public interface IThemeable
{
    void ApplyTheme(EditorTheme theme);
}
