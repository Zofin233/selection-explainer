using System.Runtime.CompilerServices;
using SelectionExplainer.Models;
using SelectionExplainer.Services;
using SelectionExplainer.ViewModels;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class ExplainViewModelTests
{
    [Fact]
    public async Task ExplainAsync_AppendsDeltasAndClearsBusy()
    {
        var viewModel = new ExplainViewModel(new FakeClient());
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };

        await viewModel.ExplainAsync(new ExplanationRequest(profile, "key", "原文"), CancellationToken.None);

        Assert.Equal("简明解释", viewModel.AnswerMarkdown);
        Assert.Equal("解释完成", viewModel.Status);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData(false, "解释完成 · 已附加上下文")]
    [InlineData(true, "解释完成 · 上下文已截取")]
    public async Task ExplainAsync_WithContext_ReportsContextState(bool truncated, string expected)
    {
        var viewModel = new ExplainViewModel(new FakeClient());
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };
        var request = new ExplanationRequest(profile, "key", "原文") { BeforeContext = "前文", ContextTruncated = truncated };

        await viewModel.ExplainAsync(request, CancellationToken.None);

        Assert.Equal(expected, viewModel.Status);
    }

    [Fact]
    public async Task ExplainAsync_RepeatedRuns_UseTheSameRequestSnapshot()
    {
        var client = new FakeClient();
        var viewModel = new ExplainViewModel(client);
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };
        var request = new ExplanationRequest(profile, "key", "原文") { BeforeContext = "前文" };

        await viewModel.ExplainAsync(request, CancellationToken.None);
        await viewModel.ExplainAsync(request, CancellationToken.None);

        Assert.Equal(2, client.Requests.Count);
        Assert.Same(request, client.Requests[0]);
        Assert.Same(request, client.Requests[1]);
    }

    private sealed class FakeClient : IExplanationClient
    {
        public List<ExplanationRequest> Requests { get; } = [];

        public async IAsyncEnumerable<string> StreamExplanationAsync(ExplanationRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            Requests.Add(request);
            yield return "简明";
            await Task.Yield();
            yield return "解释";
        }
    }
}
