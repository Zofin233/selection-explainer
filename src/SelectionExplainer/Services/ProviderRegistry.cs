using SelectionExplainer.Models;

namespace SelectionExplainer.Services;

public static class ProviderRegistry
{
    public static IReadOnlyList<ProviderProfile> CreateDefaults() =>
    [
        new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" },
        new ProviderProfile { Id = "deepseek", DisplayName = "DeepSeek", BaseUrl = "https://api.deepseek.com", Model = "deepseek-flash" },
        new ProviderProfile { Id = "openai", DisplayName = "OpenAI", BaseUrl = "https://api.openai.com/v1", Model = "gpt-5-mini" },
        new ProviderProfile { Id = "custom", DisplayName = "自定义", BaseUrl = "", Model = "" }
    ];
}
