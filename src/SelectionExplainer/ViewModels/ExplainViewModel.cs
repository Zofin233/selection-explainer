using CommunityToolkit.Mvvm.ComponentModel;
using System.Net.Http;
using SelectionExplainer.Services;

namespace SelectionExplainer.ViewModels;

public partial class ExplainViewModel(IExplanationClient client) : ObservableObject
{
    [ObservableProperty] private string answerMarkdown = "";
    [ObservableProperty] private string status = "正在生成解释…";
    [ObservableProperty] private bool isBusy;

    public async Task ExplainAsync(ExplanationRequest request, CancellationToken cancellationToken)
    {
        if (IsBusy) return;
        IsBusy = true;
        AnswerMarkdown = "";
        Status = "正在生成解释…";
        try
        {
            await foreach (var delta in client.StreamExplanationAsync(request, cancellationToken)) AnswerMarkdown += delta;
            Status = request.HasContext
                ? request.ContextTruncated ? "解释完成 · 上下文已截取" : "解释完成 · 已附加上下文"
                : "解释完成";
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Status = "请求超时，请稍后重试。";
        }
        catch (OperationCanceledException)
        {
            Status = AnswerMarkdown.Length == 0 ? "已取消" : "回答未完成，已取消";
        }
        catch (ExplanationException error)
        {
            Status = error.Message;
        }
        catch (HttpRequestException)
        {
            Status = "无法连接模型服务，请检查网络、接口地址或代理设置。";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
