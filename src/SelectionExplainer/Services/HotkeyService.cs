using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace SelectionExplainer.Services;

public sealed record HotkeyDefinition(uint Modifiers, uint VirtualKey, string Text)
{
    public static HotkeyDefinition Parse(string gesture)
    {
        var parts = gesture.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) throw new FormatException("快捷键必须包含修饰键和一个普通按键。");
        var modifiers = 0u;
        foreach (var part in parts[..^1])
        {
            modifiers |= part.ToLowerInvariant() switch
            {
                "ctrl" or "control" => 0x0002u,
                "alt" => 0x0001u,
                "shift" => 0x0004u,
                "win" => 0x0008u,
                _ => throw new FormatException("不支持的修饰键：" + part)
            };
        }
        if (modifiers == 0) throw new FormatException("快捷键至少需要一个修饰键。");
        if (parts[^1].ToLowerInvariant() is "ctrl" or "control" or "alt" or "shift" or "win")
            throw new FormatException("快捷键必须以一个普通按键结尾。");
        if (new KeyConverter().ConvertFromString(parts[^1]) is not Key key || key == Key.None)
            throw new FormatException("普通按键无效。");
        var virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        var text = string.Join('+', parts[..^1].Select(NormalizeModifier).Append(parts[^1].ToUpperInvariant()));
        return new HotkeyDefinition(modifiers | 0x4000u, virtualKey, text);
    }

    private static string NormalizeModifier(string value) => value.ToLowerInvariant() switch
    {
        "ctrl" or "control" => "Ctrl",
        "alt" => "Alt",
        "shift" => "Shift",
        "win" => "Win",
        _ => value
    };
}

public sealed class HotkeyService : IDisposable
{
    private const int HotkeyId = 0x51E1;
    private const int WmHotkey = 0x0312;
    private readonly HwndSource _source;

    public event EventHandler? Triggered;

    public HotkeyService()
    {
        _source = new HwndSource(0, 0, 0, 0, 0, 0, 0, "SelectionExplainerHotkey", IntPtr.Zero);
        _source.AddHook(WindowProcedure);
    }

    public void Register(HotkeyDefinition hotkey)
    {
        UnregisterHotKey(_source.Handle, HotkeyId);
        if (!RegisterHotKey(_source.Handle, HotkeyId, hotkey.Modifiers, hotkey.VirtualKey))
            throw new ExplanationException("快捷键已被其他程序占用，请在设置中更换。");
    }

    private IntPtr WindowProcedure(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            Triggered?.Invoke(this, EventArgs.Empty);
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterHotKey(_source.Handle, HotkeyId);
        _source.RemoveHook(WindowProcedure);
        _source.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
