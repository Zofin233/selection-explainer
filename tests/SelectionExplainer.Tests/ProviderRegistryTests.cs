using SelectionExplainer.Models;
using SelectionExplainer.Services;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class ProviderRegistryTests
{
    [Fact]
    public void Defaults_ContainCurrentCompatibleEndpoints()
    {
        var profiles = ProviderRegistry.CreateDefaults();

        Assert.Equal("https://api.moonshot.cn/v1", profiles.Single(p => p.Id == "kimi").BaseUrl);
        Assert.Equal("https://api.deepseek.com", profiles.Single(p => p.Id == "deepseek").BaseUrl);
        Assert.Equal("https://api.openai.com/v1", profiles.Single(p => p.Id == "openai").BaseUrl);
        Assert.Equal(4, profiles.Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public void DefaultSettings_UseCtrlAltQAndKimi()
    {
        var settings = AppSettings.CreateDefault();

        Assert.Equal("Ctrl+Alt+Q", settings.Hotkey);
        Assert.Equal("kimi", settings.ActiveProfileId);
        Assert.False(settings.StartWithWindows);
    }
}
