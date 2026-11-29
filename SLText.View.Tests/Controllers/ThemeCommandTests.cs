using SLText.View.Tests.Composition;

namespace SLText.View.Tests.Controllers;

public class ThemeCommandTests
{
    [Fact]
    public void ToggleThemeCommand_SwitchesTheme_ViaShortcut()
    {
        var app = TestApp.Create().App;
        Assert.True(app.Themes.IsDark);

        app.Input.HandleShortcut(true, false, "T");
        Assert.False(app.Themes.IsDark);

        app.Input.Commands.Find("Toggle Light/Dark Theme")!.Action();
        Assert.True(app.Themes.IsDark);
    }
}
