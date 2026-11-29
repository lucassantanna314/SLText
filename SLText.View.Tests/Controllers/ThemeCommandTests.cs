using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

public class ThemeCommandTests
{
    [Fact]
    public void ToggleThemeCommand_SwitchesTheme_ViaShortcut()
    {
        var app = TestApp.Create().App;
        var first = app.Themes.Current.Name;
        int count = app.Themes.AvailableThemes.Count;
        Assert.True(count > 2);

        app.Input.HandleShortcut(true, false, "T");
        var second = app.Themes.Current.Name;
        Assert.NotEqual(first, second);

        app.Input.Commands.Find("Next Theme")!.Action();
        Assert.NotEqual(second, app.Themes.Current.Name);

        // Dá a volta completa pela lista e retorna ao primeiro tema.
        for (int i = 2; i < count; i++) app.Input.HandleShortcut(true, false, "T");
        Assert.Equal(first, app.Themes.Current.Name);
    }
}
