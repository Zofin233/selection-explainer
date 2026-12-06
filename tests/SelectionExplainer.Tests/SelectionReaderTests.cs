using SelectionExplainer.Services;
using Xunit;

namespace SelectionExplainer.Tests;

public sealed class SelectionReaderTests
{
    [Fact]
    public async Task ClipboardFallback_RestoresSnapshotAfterReading()
    {
        var clipboard = new FakeClipboardAdapter();
        var reader = new ClipboardSelectionReader(clipboard, () => { clipboard.Text = "  选中文本  "; return Task.CompletedTask; });

        var result = await reader.ReadAsync(CancellationToken.None);

        Assert.Equal(SelectionStatus.Success, result.Status);
        Assert.Equal("选中文本", result.Text);
        Assert.Same(clipboard.Snapshot, clipboard.Restored);
    }

    [Fact]
    public async Task ClipboardFallback_RestoresSnapshotWhenCopyFails()
    {
        var clipboard = new FakeClipboardAdapter();
        var reader = new ClipboardSelectionReader(clipboard, () => throw new InvalidOperationException("copy failed"));

        var result = await reader.ReadAsync(CancellationToken.None);

        Assert.Equal(SelectionStatus.ClipboardFailure, result.Status);
        Assert.Same(clipboard.Snapshot, clipboard.Restored);
    }

    private sealed class FakeClipboardAdapter : IClipboardAdapter
    {
        public object Snapshot { get; } = new();
        public object? Restored { get; private set; }
        public string? Text { get; set; }
        public object? Capture() => Snapshot;
        public string? ReadText() => Text;
        public void Restore(object? snapshot) => Restored = snapshot;
    }
}
