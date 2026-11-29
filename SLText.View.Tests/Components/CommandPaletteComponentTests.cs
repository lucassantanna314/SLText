using SkiaSharp;
using SLText.Core.Engine;
using SLText.View.Components;
using SLText.View.Styles;

namespace SLText.View.Tests.Components;

public class CommandPaletteComponentTests
{
    private static List<EditorCommand> Commands(Action? onSave = null) => new()
    {
        new EditorCommand("File", "Save", onSave ?? (() => { }), "Ctrl+S"),
        new EditorCommand("File", "Open Folder", () => { }),
        new EditorCommand("View", "Toggle Terminal", () => { }, "Ctrl+`"),
    };

    private static CommandPaletteComponent Make(List<EditorCommand>? cmds = null)
    {
        var p = new CommandPaletteComponent { Bounds = new SKRect(0, 0, 800, 600), IsVisible = true };
        p.LoadCommands(cmds ?? Commands());
        return p;
    }

    [Fact]
    public void LoadCommands_SelectsFirst()
        => Assert.Equal("File: Save", Make().GetSelectedCommand()!.FullName);

    [Fact]
    public void LoadCommands_Empty_NoSelection() => Assert.Null(Make(new()).GetSelectedCommand());

    [Fact]
    public void Filter_IsCaseInsensitiveSubstringOnFullName()
    {
        var p = Make();
        p.HandleInput("terminal", false);
        Assert.Equal("View: Toggle Terminal", p.GetSelectedCommand()!.FullName);
        p.HandleInput("", true); // backspace
        p.HandleInput("view: ", false);
        // texto atual "termina" + "view: " não casa com nada
        Assert.Null(p.GetSelectedCommand());
    }

    [Fact]
    public void Filter_MatchesCategory()
    {
        var p = Make();
        p.HandleInput("file", false);
        p.MoveSelection(1);
        Assert.Equal("File: Open Folder", p.GetSelectedCommand()!.FullName);
    }

    [Fact]
    public void Filter_Backspace_RestoresList()
    {
        var p = Make();
        p.HandleInput("x", false);
        Assert.Null(p.GetSelectedCommand());
        p.HandleInput("", true);
        Assert.NotNull(p.GetSelectedCommand());
    }

    [Fact]
    public void MoveSelection_WrapsBothWays()
    {
        var p = Make();
        p.MoveSelection(-1);
        Assert.Equal("View: Toggle Terminal", p.GetSelectedCommand()!.FullName);
        p.MoveSelection(1);
        Assert.Equal("File: Save", p.GetSelectedCommand()!.FullName);
        p.MoveSelection(1);
        Assert.Equal("File: Open Folder", p.GetSelectedCommand()!.FullName);
    }

    [Fact]
    public void MoveSelection_WithNoMatches_DoesNothing()
    {
        var p = Make();
        p.HandleInput("zzz", false);
        p.MoveSelection(1);
        Assert.Null(p.GetSelectedCommand());
    }

    [Fact]
    public void SelectionIndex_IsClampedWhenFilterShrinks()
    {
        var p = Make();
        p.MoveSelection(2); // Toggle Terminal
        p.HandleInput("save", false);
        Assert.Equal("File: Save", p.GetSelectedCommand()!.FullName);
    }

    [Fact]
    public void LoadCommands_ResetsFilterAndSelection()
    {
        var p = Make();
        p.HandleInput("terminal", false);
        p.LoadCommands(Commands());
        Assert.Equal("File: Save", p.GetSelectedCommand()!.FullName);
    }

    [Fact]
    public void ExecuteSelected_RunsCommandAction()
    {
        int runs = 0;
        var p = Make(Commands(() => runs++));
        p.GetSelectedCommand()!.Action();
        Assert.Equal(1, runs);
    }

    [Fact]
    public void Shortcut_ComesFromLabel()
        => Assert.Equal("Ctrl+S", Make().GetSelectedCommand()!.Shortcut);

    [Fact]
    public void Render_Hidden_DrawsNothing()
    {
        var p = Make();
        p.IsVisible = false;
        using var bmp = RenderHarness.Draw(800, 600, p.Render);
        Assert.False(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_Visible_DrawsOverlay()
    {
        using var bmp = RenderHarness.Draw(800, 600, Make().Render);
        Assert.True(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_ManyCommands_DoesNotThrow()
    {
        var many = Enumerable.Range(0, 80).Select(i => new EditorCommand("Cat", $"Cmd {i}", () => { }, "Ctrl+X")).ToList();
        using var bmp = RenderHarness.Draw(800, 600, Make(many).Render);
        Assert.True(RenderHarness.HasDrawnPixels(bmp));
    }

    [Fact]
    public void Render_FilterAndSelection_ChangePixels()
    {
        var p = Make();
        using var a = RenderHarness.Draw(800, 600, p.Render);
        p.MoveSelection(1);
        using var b = RenderHarness.Draw(800, 600, p.Render);
        Assert.False(RenderHarness.SamePixels(a, b));
        p.HandleInput("save", false);
        using var c = RenderHarness.Draw(800, 600, p.Render);
        Assert.False(RenderHarness.SamePixels(b, c));
    }

    [Fact]
    public void Render_LightVsDark_DiffersPixels()
    {
        var p = Make();
        p.ApplyTheme(EditorTheme.Dark);
        using var dark = RenderHarness.Draw(800, 600, p.Render);
        p.ApplyTheme(EditorTheme.Light);
        using var light = RenderHarness.Draw(800, 600, p.Render);
        Assert.False(RenderHarness.SamePixels(dark, light));
    }
}
