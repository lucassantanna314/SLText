using SLText.Core.Workspace;
using SLText.Testing.Fakes;

namespace SLText.Core.Tests.Files;

public class RunConfigurationScannerTests
{
    [Fact]
    public void MissingDirectory_ReturnsEmpty()
    {
        var scanner = new RunConfigurationScanner(new FakeFileSystem());
        Assert.Empty(scanner.Scan("/nope"));
        Assert.Empty(scanner.Scan(""));
    }

    [Fact]
    public void NoLaunchSettings_YieldsDefaultRun()
    {
        var fs = new FakeFileSystem().AddDirectory("/p");
        var cfg = Assert.Single(new RunConfigurationScanner(fs).Scan("/p"));
        Assert.Equal("Default Run", cfg.Name);
        Assert.Equal("dotnet run", cfg.Command);
        Assert.Equal("/p", cfg.WorkingDirectory);
        Assert.False(cfg.IsGenerated);
    }

    [Fact]
    public void ProfilesFromEveryLaunchSettings_AreListed_WithProjectWorkingDirectory()
    {
        var fs = new FakeFileSystem().AddDirectory("/p")
            .AddFile("/p/A/Properties/launchSettings.json", "{\"profiles\":{\"A\":{\"commandName\":\"Project\"}}}")
            .AddFile("/p/B/Properties/launchSettings.json", "{\"profiles\":{\"B\":{\"commandName\":\"IISExpress\"}}}");

        var list = new RunConfigurationScanner(fs).Scan("/p");

        Assert.Equal(2, list.Count);
        var a = list.Single(c => c.Name == "A");
        Assert.Equal("dotnet run", a.Command);
        Assert.Equal("/p/A", a.WorkingDirectory);
        Assert.True(a.IsGenerated);
        Assert.Equal("IISExpress", list.Single(c => c.Name == "B").Command);
    }

    [Fact]
    public void InvalidJson_IsIgnored_FallsBackToDefault()
    {
        var fs = new FakeFileSystem().AddDirectory("/p").AddFile("/p/A/Properties/launchSettings.json", "{ not json");
        var cfg = Assert.Single(new RunConfigurationScanner(fs).Scan("/p"));
        Assert.Equal("Default Run", cfg.Name);
    }

    [Fact]
    public void FileWithoutProfiles_FallsBackToDefault()
    {
        var fs = new FakeFileSystem().AddDirectory("/p").AddFile("/p/A/Properties/launchSettings.json", "{}");
        Assert.Equal("Default Run", Assert.Single(new RunConfigurationScanner(fs).Scan("/p")).Name);
    }
}
