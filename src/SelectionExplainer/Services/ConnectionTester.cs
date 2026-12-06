using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SelectionExplainer.Models;

namespace SelectionExplainer.Services;

public sealed class ConnectionTester(HttpClient httpClient)
{
    public async Task TestAsync(ProviderProfile profile, string apiKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new ExplanationException("请先填写 API Key。");
        var payload = JsonSerializer.Serialize(new
        {
            model = profile.Model,
            messages = new[] { new { role = "user", content = "Reply only with OK." } }
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointBuilder.ChatCompletions(profile));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) throw new ExplanationException($"连接失败（HTTP {(int)response.StatusCode}），请检查 Key、模型和账户状态。");
    }
}
