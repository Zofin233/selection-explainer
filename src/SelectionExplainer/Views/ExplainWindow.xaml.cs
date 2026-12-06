using System.Windows;
using System.Windows.Input;
using SelectionExplainer.Services;
using SelectionExplainer.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Clipboard = System.Windows.Clipboard;

namespace SelectionExplainer.Views;

public partial class ExplainWindow : Window
{
    private ExplanationRequest? _request;
    private CancellationTokenSource? _cancellation;

    public ExplainWindow(ExplainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    public async Task RunAsync(ExplanationRequest request)
    {
        var viewModel = (ExplainViewModel)DataContext;
        if (viewModel.IsBusy) return;
        _request = request;
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        await viewModel.ExplainAsync(request, _cancellation.Token);
    }

    private async void Copy_Click(object sender, RoutedEventArgs e)
    {
        var viewModel = (ExplainViewModel)DataContext;
        var copied = await ClipboardRetry.ExecuteAsync(() => Clipboard.SetText(viewModel.AnswerMarkdown));
        if (!copied) viewModel.Status = "复制失败，剪贴板正被其他程序占用，请稍后重试。";
    }
    private async void Regenerate_Click(object sender, RoutedEventArgs e)
    {
        if (_request is not null) await RunAsync(_request);
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Close();
    }
    protected override void OnClosed(EventArgs e)
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        base.OnClosed(e);
    }
}
