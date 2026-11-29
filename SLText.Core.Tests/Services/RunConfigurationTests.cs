using SLText.Core.Engine.Model;

namespace SLText.Core.Tests.Services;

public class RunConfigurationTests
{
    [Fact]
    public void Defaults()
    {
        var c = new RunConfiguration();
        Assert.False(string.IsNullOrEmpty(c.Id));
        Assert.Equal("New Configuration", c.Name);
        Assert.Equal(RunType.Dotnet, c.Type);
        Assert.Equal("", c.Command);
        Assert.Empty(c.ChildrenIds);
        Assert.False(c.IsGenerated);
    }

    [Fact]
    public void Ids_AreUnique() =>
        Assert.NotEqual(new RunConfiguration().Id, new RunConfiguration().Id);

    [Fact]
    public void ToString_IsName() =>
        Assert.Equal("Api", new RunConfiguration { Name = "Api" }.ToString());
}
