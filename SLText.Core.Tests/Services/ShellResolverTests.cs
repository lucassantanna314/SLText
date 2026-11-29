using SLText.Core.Engine;

namespace SLText.Core.Tests.Services;

public class ShellResolverTests
{
    private static ShellInfo Linux(string? shellEnv, params string[] existing)
    {
        var files = new HashSet<string>(existing);
        return ShellResolver.Resolve(isWindows: false,
            getEnv: name => name == "SHELL" ? shellEnv : null,
            fileExists: files.Contains);
    }

    [Fact]
    public void Windows_UsesPowerShell_WithoutStartupFilter()
    {
        var s = ShellResolver.Resolve(true, _ => null, _ => false);
        Assert.Equal("powershell.exe", s.FileName);
        Assert.Equal("-NoLogo -NoExit", s.Arguments);
        Assert.False(s.NeedsStartupFilter);
    }

    [Fact]
    public void Linux_WithoutShellVariable_FallsBackToBash()
    {
        var s = Linux(null);
        Assert.Equal("/bin/bash", s.FileName);
        Assert.Equal("-i", s.Arguments);
        Assert.True(s.NeedsStartupFilter);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Linux_EmptyShellVariable_FallsBackToBash(string value) =>
        Assert.Equal("/bin/bash", Linux(value).FileName);

    [Fact]
    public void Linux_ShellVariablePointingToMissingFile_FallsBackToBash() =>
        Assert.Equal("/bin/bash", Linux("/usr/bin/zsh").FileName);

    [Fact]
    public void Linux_RelativeShellVariable_FallsBackToBash() =>
        Assert.Equal("/bin/bash", Linux("zsh", "zsh").FileName);

    [Fact]
    public void Linux_UsesShellVariable_WhenItExists_AndSkipsStartupFilterForNonBash()
    {
        var s = Linux("/usr/bin/zsh", "/usr/bin/zsh");
        Assert.Equal("/usr/bin/zsh", s.FileName);
        Assert.Equal("-i", s.Arguments);
        Assert.False(s.NeedsStartupFilter);

        Assert.False(Linux("/usr/bin/fish", "/usr/bin/fish").NeedsStartupFilter);
    }

    [Theory]
    [InlineData("/bin/bash")]
    [InlineData("/usr/bin/bash")]
    [InlineData("/bin/sh")]
    [InlineData("/usr/bin/dash")]
    public void Linux_BashLikeShells_KeepStartupFilter(string path) =>
        Assert.True(Linux(path, path).NeedsStartupFilter);
}
