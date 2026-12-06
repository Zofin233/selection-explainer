using System.Net;
using SelectionExplainer.Models;
using SelectionExplainer.Services;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class ExplanationClientTests
{
    [Fact]
    public void Endpoint_AppendsChatCompletionsExactlyOnce()
    {
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1/", Model = "kimi-k3.1-pro" };
        Assert.Equal("https://api.moonshot.cn/v1/chat/completions", EndpointBuilder.ChatCompletions(profile).AbsoluteUri);
    }

    [Fact]
    public void Parser_ReadsContentAndAcceptsEmptyChoices()
    {
        const string content = "{\"choices\":[{\"delta\":{\"content\":\"你好\"}}]}";
        const string usage = "{\"choices\":[]}";
        Assert.Equal("你好", ChatCompletionParser.ExtractContent(content));
        Assert.Equal("", ChatCompletionParser.ExtractContent(usage));
    }

    [Fact]
    public void Endpoint_RejectsNonHttpAndMissingModel()
    {
        var invalid = new ProviderProfile { Id = "custom", DisplayName = "自定义", BaseUrl = "file:///tmp/api", Model = "" };
        Assert.Throws<ExplanationException>(() => EndpointBuilder.ChatCompletions(invalid));
    }

    [Fact]
    public async Task Stream_ThrowsWhenDoneMarkerIsMissing()
    {
        var client = new ExplanationClient(new HttpClient(new IncompleteStreamHandler()));
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };
        var request = new ExplanationRequest(profile, "key", "原文");

        await Assert.ThrowsAsync<ExplanationException>(async () =>
        {
            await foreach (var delta in client.StreamExplanationAsync(request, CancellationToken.None)) { }
        });
    }

    [Fact]
    public void Prompt_SeparatesSelectionFromBackground()
    {
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };
        var request = new ExplanationRequest(profile, "key", "它") { BeforeContext = "前文", AfterContext = "后文" };

        var message = ExplainPrompt.BuildUserMessage(request);

        Assert.Contains("【待解释选文】", message);
        Assert.Contains("【选文前文】", message);
        Assert.Contains("【选文后文】", message);
        Assert.True(message.IndexOf("前文", StringComparison.Ordinal) < message.IndexOf("待解释选文", StringComparison.Ordinal));
    }

    [Fact]
    public void Prompt_WithoutContext_KeepsLegacyFormat()
    {
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };
        var request = new ExplanationRequest(profile, "key", " 原文 ");
        Assert.Equal("请解释以下原文：\n\n原文", ExplainPrompt.BuildUserMessage(request));
    }

    private sealed class IncompleteStreamHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("data: {\"choices\":[{\"delta\":{\"content\":\"部分回答\"}}]}\n\n")
            });
    }
}
