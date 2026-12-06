namespace SelectionExplainer.Models;

public sealed record ProviderProfile
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string BaseUrl { get; init; }
    public required string Model { get; init; }
}

public sealed record AppSettings
{
    public required string ActiveProfileId { get; init; }
    public required IReadOnlyList<ProviderProfile> Profiles { get; init; }
    public required string Hotkey { get; init; }
    public required bool StartWithWindows { get; init; }
    public bool IncludeSurroundingContext { get; init; } = true;

    public static AppSettings CreateDefault() => new()
    {
        ActiveProfileId = "kimi",
        Profiles = Services.ProviderRegistry.CreateDefaults(),
        Hotkey = "Ctrl+Alt+Q",
        StartWithWindows = false
    };
}
