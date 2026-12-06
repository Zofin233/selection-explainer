using System.Windows;
using System.Windows.Forms;
using SelectionExplainer.ViewModels;
using SelectionExplainer.Views;

namespace SelectionExplainer.Services;

public sealed class ExplainCoordinator(ISelectionReader selectionReader, SettingsStore settingsStore, IExplanationClient client)
{
    private int _reading;

    public async Task ExplainSelectionAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _reading, 1) == 1) return;
        try
        {
            var settings = await settingsStore.LoadAsync(cancellationToken);
            var selection = await selectionReader.ReadAsync(settings.IncludeSurroundingContext, cancellationToken);
            if (selection.Status != SelectionStatus.Success)
            {
                var message = selection.Status switch
                {
                    SelectionStatus.Password => "密码输入框不会触发解释。",
                    SelectionStatus.ClipboardFailure => "无法读取选中文本，剪贴板已尝试恢复。",
                    _ => "请先选中要解释的内容。"
                };
                System.Windows.MessageBox.Show(message, "划词解释");
                return;
            }

            var profile = settings.Profiles.Single(p => p.Id == settings.ActiveProfileId);
            var apiKey = await settingsStore.GetApiKeyAsync(profile.Id, cancellationToken);
            var window = new ExplainWindow(new ExplainViewModel(client));
            window.SourceInitialized += (_, _) => PlaceNearCursor(window);
            window.Show();
            await window.RunAsync(ExplanationRequest.FromSelection(profile, apiKey, selection));
        }
        finally
        {
            Interlocked.Exchange(ref _reading, 0);
        }
    }

    private static void PlaceNearCursor(Window window)
    {
        var cursor = System.Windows.Forms.Cursor.Position;
        var screen = Screen.FromPoint(cursor).WorkingArea;
        var target = PresentationSource.FromVisual(window)?.CompositionTarget;
        if (target is null) return;
        var transform = target.TransformFromDevice;
        var cursorDip = transform.Transform(new System.Windows.Point(cursor.X, cursor.Y));
        var topLeft = transform.Transform(new System.Windows.Point(screen.Left, screen.Top));
        var bottomRight = transform.Transform(new System.Windows.Point(screen.Right, screen.Bottom));
        window.Left = Math.Max(topLeft.X, Math.Min(cursorDip.X + 12, bottomRight.X - window.Width));
        window.Top = Math.Max(topLeft.Y, Math.Min(cursorDip.Y + 12, bottomRight.Y - window.Height));
    }
}
