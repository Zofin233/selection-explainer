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
            KeepBefore(cleanBefore),
            KeepAfter(cleanAfter),
            truncated);
    }

    private static string KeepBefore(string text)
    {
        if (text.Length <= MaxSideLength) return text;
        var start = text.Length - MaxSideLength;
        if (char.IsLowSurrogate(text[start]) && char.IsHighSurrogate(text[start - 1])) start++;
        return text[start..];
    }

    private static string KeepAfter(string text)
    {
        if (text.Length <= MaxSideLength) return text;
        var length = MaxSideLength;
        if (char.IsHighSurrogate(text[length - 1]) && char.IsLowSurrogate(text[length])) length--;
        return text[..length];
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
