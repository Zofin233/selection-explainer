using System.Net;
using SelectionExplainer.Models;
using SelectionExplainer.Services;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class ConnectionTesterTests
{
    private static readonly ProviderProfile Profile = new()
    {
        Id = "kimi",
        DisplayName = "Kimi",
        BaseUrl = "https://api.moonshot.cn/v1",
        Model = "kimi-k3.1-pro"
    };

    [Fact]
    public async Task TestAsync_RejectsMissingApiKey()
    {
        var tester = new ConnectionTester(new HttpClient(new StubHandler(HttpStatusCode.OK)));
        await Assert.ThrowsAsync<ExplanationException>(() => tester.TestAsync(Profile, "", CancellationToken.None));
    }

    [Fact]
    public async Task TestAsync_RejectsUnsuccessfulResponse()
    {
        var tester = new ConnectionTester(new HttpClient(new StubHandler(HttpStatusCode.Unauthorized)));
        var error = await Assert.ThrowsAsync<ExplanationException>(() => tester.TestAsync(Profile, "key", CancellationToken.None));
        Assert.Contains("401", error.Message);
    }

    [Fact]
    public async Task TestAsync_AcceptsSuccessfulResponse()
    {
        var tester = new ConnectionTester(new HttpClient(new StubHandler(HttpStatusCode.OK)));
        await tester.TestAsync(Profile, "key", CancellationToken.None);
    }

    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("{}") });
    }
}
