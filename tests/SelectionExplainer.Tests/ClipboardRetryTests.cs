using System.Runtime.InteropServices;
using SelectionExplainer.Services;

namespace SelectionExplainer.Tests;

public sealed class ClipboardRetryTests
{
    [Fact]
    public async Task ExecuteAsync_RetriesTransientClipboardContention()
    {
        var attempts = 0;

        var copied = await ClipboardRetry.ExecuteAsync(() =>
        {
            attempts++;
            if (attempts < 3) throw new ExternalException("Clipboard busy", unchecked((int)0x800401D0));
        });

        Assert.True(copied);
        Assert.Equal(3, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsFalseAfterPersistentClipboardContention()
    {
        var attempts = 0;

        var copied = await ClipboardRetry.ExecuteAsync(() =>
        {
            attempts++;
            throw new ExternalException("Clipboard busy", unchecked((int)0x800401D0));
        });

        Assert.False(copied);
        Assert.Equal(3, attempts);
    }
}
