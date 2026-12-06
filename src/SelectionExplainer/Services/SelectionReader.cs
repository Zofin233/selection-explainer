using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using Interop.UIAutomationClient;
using Clipboard = System.Windows.Clipboard;

namespace SelectionExplainer.Services;

public enum SelectionStatus { Success, Empty, Password, Unsupported, ClipboardFailure }
public sealed record SelectionResult(SelectionStatus Status, string Text)
{
    public string BeforeContext { get; init; } = "";
    public string AfterContext { get; init; } = "";
    public bool ContextTruncated { get; init; }

    public static SelectionResult Success(string text) => new(SelectionStatus.Success, text);
    public static SelectionResult Empty() => new(SelectionStatus.Empty, "");
    public static SelectionResult Password() => new(SelectionStatus.Password, "");
    public static SelectionResult ClipboardFailure() => new(SelectionStatus.ClipboardFailure, "");
}

public interface ISelectionReader
{
    Task<SelectionResult> ReadAsync(bool includeSurroundingContext, CancellationToken cancellationToken);
}

public interface IClipboardAdapter
{
    object? Capture();
    string? ReadText();
    void Restore(object? snapshot);
}

public sealed class WpfClipboardAdapter : IClipboardAdapter
{
    public object? Capture() => Clipboard.GetDataObject();
    public string? ReadText() => Clipboard.ContainsText() ? Clipboard.GetText() : null;
    public void Restore(object? snapshot)
    {
        if (snapshot is System.Windows.IDataObject data) Clipboard.SetDataObject(data, true);
        else Clipboard.Clear();
    }
}

public sealed class ClipboardSelectionReader(IClipboardAdapter clipboard, Func<Task> copyAsync)
{
    public async Task<SelectionResult> ReadAsync(CancellationToken cancellationToken)
    {
        var snapshot = clipboard.Capture();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await copyAsync();
            var text = (clipboard.ReadText() ?? "").Trim();
            return text.Length == 0 ? SelectionResult.Empty() : SelectionResult.Success(text);
        }
        catch (Exception error) when (error is InvalidOperationException or ExternalException)
        {
            return SelectionResult.ClipboardFailure();
        }
        finally
        {
            try
            {
                clipboard.Restore(snapshot);
            }
            catch (Exception error) when (error is InvalidOperationException or ExternalException)
            {
                // 剪贴板可能被其他应用占用，恢复失败不能覆盖已读取结果或取消。
            }
        }
    }
}

public sealed class WindowsSelectionReader : ISelectionReader
{
    public async Task<SelectionResult> ReadAsync(bool includeSurroundingContext, CancellationToken cancellationToken)
    {
        var uiResult = ReadWithUiAutomation(includeSurroundingContext);
        if (uiResult is not null) return uiResult;

        var clipboardReader = new ClipboardSelectionReader(new WpfClipboardAdapter(), async () =>
        {
            SendKeys.SendWait("^c");
            await Task.Delay(350, cancellationToken);
        });
        return await clipboardReader.ReadAsync(cancellationToken);
    }

    private static SelectionResult? ReadWithUiAutomation(bool includeSurroundingContext)
    {
        IUIAutomation? automation = null;
        IUIAutomationElement? focused = null;
        IUIAutomationTextPattern? textPattern = null;
        IUIAutomationTextRangeArray? ranges = null;
        var selectedRanges = new List<IUIAutomationTextRange>();
        try
        {
            automation = new CUIAutomation();
            focused = automation.GetFocusedElement();
            if (focused.CurrentIsPassword != 0) return SelectionResult.Password();
            textPattern = focused.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) as IUIAutomationTextPattern;
            if (textPattern is null) return null;
            ranges = textPattern.GetSelection();
            if (ranges.Length == 0) return SelectionResult.Empty();
            var parts = new List<string>();
            for (var i = 0; i < ranges.Length; i++)
            {
                var range = ranges.GetElement(i);
                selectedRanges.Add(range);
                parts.Add(range.GetText(-1));
            }
            var text = string.Join(Environment.NewLine, parts).Trim();
            if (text.Length == 0) return SelectionResult.Empty();
            var context = SurroundingContext.Capture(
                includeSurroundingContext,
                selectedRanges.Count,
                () => UiAutomationContextReader.Read(selectedRanges[0]));
            return SelectionResult.Success(text) with
            {
                BeforeContext = context.Before,
                AfterContext = context.After,
                ContextTruncated = context.Truncated
            };
        }
        catch (COMException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        finally
        {
            foreach (var range in selectedRanges) Release(range);
            Release(ranges);
            Release(textPattern);
            Release(focused);
            Release(automation);
        }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
    }
}
