using System.Text;
using SelectionExplainer.Models;
using SelectionExplainer.Services;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class SettingsStoreTests
{
    [Fact]
    public async Task Settings_RoundTripAndSecrets_AreNotPlaintext()
    {
        var directory = Directory.CreateTempSubdirectory("explainer-tests-");
        try
        {
            var store = new SettingsStore(directory.FullName);
            var settings = AppSettings.CreateDefault() with { Hotkey = "Ctrl+Shift+E", StartWithWindows = true };
            await store.SaveAsync(settings);
            await store.SaveApiKeyAsync("kimi", "sk-test-secret");

            var loaded = await store.LoadAsync();
            Assert.Equal("Ctrl+Shift+E", loaded.Hotkey);
            Assert.True(loaded.StartWithWindows);
            Assert.Equal("sk-test-secret", await store.GetApiKeyAsync("kimi"));
            Assert.DoesNotContain("sk-test-secret", await File.ReadAllTextAsync(Path.Combine(directory.FullName, "secrets.json"), Encoding.UTF8));
            Assert.DoesNotContain("sk-test-secret", await File.ReadAllTextAsync(Path.Combine(directory.FullName, "settings.json"), Encoding.UTF8));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task MissingFiles_ReturnDefaultsAndEmptyKey()
    {
        var directory = Directory.CreateTempSubdirectory("explainer-tests-");
        try
        {
            var store = new SettingsStore(directory.FullName);
            Assert.Equal("kimi", (await store.LoadAsync()).ActiveProfileId);
            Assert.Equal("", await store.GetApiKeyAsync("kimi"));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
