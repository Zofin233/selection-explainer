using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using SelectionExplainer.Models;
using SelectionExplainer.Services;

namespace SelectionExplainer.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsStore _store;
    private readonly ConnectionTester _tester;
    private AppSettings _settings = AppSettings.CreateDefault();

    public event EventHandler? SettingsSaved;

    public SettingsWindow(SettingsStore store, ConnectionTester tester)
    {
        InitializeComponent();
        _store = store;
        _tester = tester;
        Loaded += SettingsWindow_Loaded;
    }

    private async void SettingsWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _settings = await _store.LoadAsync();
        ProviderCombo.ItemsSource = _settings.Profiles;
        ProviderCombo.SelectedItem = _settings.Profiles.Single(p => p.Id == _settings.ActiveProfileId);
        HotkeyText.Text = _settings.Hotkey;
        IncludeContextCheck.IsChecked = _settings.IncludeSurroundingContext;
        StartupCheck.IsChecked = _settings.StartWithWindows;
        await LoadSelectedKeyAsync();
    }

    private ProviderProfile EditedProfile()
    {
        var selected = (ProviderProfile)ProviderCombo.SelectedItem;
        return selected with { BaseUrl = BaseUrlText.Text.Trim(), Model = ModelText.Text.Trim() };
    }

    private async Task LoadSelectedKeyAsync()
    {
        if (ProviderCombo.SelectedItem is ProviderProfile profile) ApiKeyPassword.Password = await _store.GetApiKeyAsync(profile.Id);
    }

    private async void ProviderCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProviderCombo.SelectedItem is not ProviderProfile profile) return;
        BaseUrlText.Text = profile.BaseUrl;
        ModelText.Text = profile.Model;
        await LoadSelectedKeyAsync();
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "正在测试连接…";
            await _tester.TestAsync(EditedProfile(), ApiKeyPassword.Password, CancellationToken.None);
            StatusText.Text = "连接成功。";
        }
        catch (Exception error) when (error is ExplanationException or HttpRequestException or TaskCanceledException)
        {
            StatusText.Text = error is ExplanationException ? error.Message : "连接失败，请检查网络和接口地址。";
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var edited = EditedProfile();
            _ = EndpointBuilder.ChatCompletions(edited);
            var hotkey = HotkeyDefinition.Parse(HotkeyText.Text);
            var profiles = _settings.Profiles.Select(p => p.Id == edited.Id ? edited : p).ToArray();
            _settings = _settings with
            {
                ActiveProfileId = edited.Id,
                Profiles = profiles,
                Hotkey = hotkey.Text,
                IncludeSurroundingContext = IncludeContextCheck.IsChecked == true,
                StartWithWindows = StartupCheck.IsChecked == true
            };
            await _store.SaveAsync(_settings);
            await _store.SaveApiKeyAsync(edited.Id, ApiKeyPassword.Password);
            StatusText.Text = "设置已保存。";
            SettingsSaved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception error) when (error is ExplanationException or FormatException)
        {
            StatusText.Text = error.Message;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
