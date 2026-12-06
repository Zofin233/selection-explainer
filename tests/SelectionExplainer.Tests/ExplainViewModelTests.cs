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

    private sealed class FakeClient : IExplanationClient
    {
        public async IAsyncEnumerable<string> StreamExplanationAsync(ExplanationRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return "简明";
            await Task.Yield();
            yield return "解释";
        }
    }
}
