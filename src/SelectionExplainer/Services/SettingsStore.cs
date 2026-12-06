using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SelectionExplainer.Models;

namespace SelectionExplainer.Services;

public sealed class SettingsStore
{
    private readonly string _settingsPath;
    private readonly string _secretsPath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public SettingsStore(string directory)
    {
        Directory.CreateDirectory(directory);
        _settingsPath = Path.Combine(directory, "settings.json");
        _secretsPath = Path.Combine(directory, "secrets.json");
    }

    public async Task<AppSettings> LoadAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_settingsPath)) return AppSettings.CreateDefault();
        await using var stream = File.OpenRead(_settingsPath);
        return await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonOptions, ct) ?? AppSettings.CreateDefault();
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken ct = default)
    {
        await using var stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, ct);
    }

    public async Task SaveApiKeyAsync(string profileId, string apiKey, CancellationToken ct = default)
    {
        var secrets = await ReadSecretsAsync(ct);
        secrets[profileId] = Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(apiKey), null, DataProtectionScope.CurrentUser));
        await using var stream = File.Create(_secretsPath);
        await JsonSerializer.SerializeAsync(stream, secrets, JsonOptions, ct);
    }

    public async Task<string> GetApiKeyAsync(string profileId, CancellationToken ct = default)
    {
        var secrets = await ReadSecretsAsync(ct);
        if (!secrets.TryGetValue(profileId, out var protectedValue) || string.IsNullOrEmpty(protectedValue)) return "";
        return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedValue), null, DataProtectionScope.CurrentUser));
    }

    private async Task<Dictionary<string, string>> ReadSecretsAsync(CancellationToken ct)
    {
        if (!File.Exists(_secretsPath)) return [];
        await using var stream = File.OpenRead(_secretsPath);
        return await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream, JsonOptions, ct) ?? [];
    }
}
