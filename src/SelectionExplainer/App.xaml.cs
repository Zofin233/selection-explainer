using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Forms;
using SelectionExplainer.Services;
using SelectionExplainer.Views;
using Application = System.Windows.Application;

namespace SelectionExplainer;

public partial class App : Application
{
    private readonly NotifyIcon _tray = new();
    private SettingsStore? _store;
    private HotkeyService? _hotkey;
    private ConnectionTester? _tester;
    private SettingsWindow? _settingsWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SelectionExplainer");
        _store = new SettingsStore(directory);
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        var coordinator = new ExplainCoordinator(new WindowsSelectionReader(), _store, new ExplanationClient(http));
        _tester = new ConnectionTester(http);
        _hotkey = new HotkeyService();
        _hotkey.Triggered += async (_, _) =>
        {
            try { await coordinator.ExplainSelectionAsync(); }
            catch (Exception error) when (error is ExplanationException or InvalidOperationException)
            {
                System.Windows.MessageBox.Show(error.Message, "划词解释");
            }
        };
        _tray.Icon = SystemIcons.Information;
        _tray.Text = "划词解释";
        _tray.Visible = true;
        _tray.ContextMenuStrip = new ContextMenuStrip();
        _tray.ContextMenuStrip.Items.Add("设置", null, (_, _) => ShowSettings());
        _tray.ContextMenuStrip.Items.Add("退出", null, (_, _) => Shutdown());
        _tray.DoubleClick += (_, _) => ShowSettings();
        await ApplySettingsAsync();
        if (e.Args.Contains("--settings", StringComparer.OrdinalIgnoreCase)) ShowSettings();
    }

    private async Task ApplySettingsAsync()
    {
        if (_store is null || _hotkey is null) return;
        var settings = await _store.LoadAsync();
        try
        {
            _hotkey.Register(HotkeyDefinition.Parse(settings.Hotkey));
            StartupService.Apply(settings.StartWithWindows);
        }
        catch (Exception error) when (error is ExplanationException or FormatException or UnauthorizedAccessException)
        {
            System.Windows.MessageBox.Show(error.Message, "划词解释设置");
            ShowSettings();
        }
    }

    private void ShowSettings()
    {
        if (_store is null || _tester is null) return;
        if (_settingsWindow is { IsLoaded: true })
        {
            _settingsWindow.Activate();
            return;
        }
        _settingsWindow = new SettingsWindow(_store, _tester);
        _settingsWindow.SettingsSaved += async (_, _) => await ApplySettingsAsync();
        _settingsWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkey?.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.OnExit(e);
    }
}
