using System.Runtime.InteropServices;

namespace SelectionExplainer.Services;

public readonly record struct ContextWindow(string Before, string After, bool Truncated);

public static class SurroundingContext
{
    public const int MaxSideLength = 1000;
    public static ContextWindow None => new("", "", false);

    public static ContextWindow Limit(string? before, string? after)
    {
        var cleanBefore = (before ?? "").Trim();
        var cleanAfter = (after ?? "").Trim();
        var truncated = cleanBefore.Length > MaxSideLength || cleanAfter.Length > MaxSideLength;
        return new ContextWindow(
            cleanBefore.Length > MaxSideLength ? cleanBefore[^MaxSideLength..] : cleanBefore,
            cleanAfter.Length > MaxSideLength ? cleanAfter[..MaxSideLength] : cleanAfter,
            truncated);
    }

    public static ContextWindow Capture(bool include, int selectionRangeCount, Func<ContextWindow> reader)
    {
        if (!include || selectionRangeCount != 1) return None;
        try { return reader(); }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            return None;
        }
    }
}
