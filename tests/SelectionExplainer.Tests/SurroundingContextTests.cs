using System.Runtime.InteropServices;
using SelectionExplainer.Models;
using SelectionExplainer.Services;

namespace SelectionExplainer.Tests;

public sealed class SurroundingContextTests
{
    [Fact]
    public void Limit_TrimsWhitespaceAndPreservesShortText()
    {
        var result = SurroundingContext.Limit("  前文  ", "  后文  ");
        Assert.Equal(new ContextWindow("前文", "后文", false), result);
    }

    [Fact]
    public void Limit_KeepsTextNearestSelectionAndMarksTruncation()
    {
        var before = new string('前', 1001);
        var after = new string('后', 1002);
        var result = SurroundingContext.Limit(before, after);
        Assert.Equal(1000, result.Before.Length);
        Assert.Equal(1000, result.After.Length);
        Assert.Equal(before[^1000..], result.Before);
        Assert.Equal(after[..1000], result.After);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Limit_ExactlyOneThousandCharacters_IsNotTruncated()
    {
        var result = SurroundingContext.Limit(new string('前', 1000), new string('后', 1000));
        Assert.False(result.Truncated);
    }

    [Fact]
    public void Limit_SurrogatePairCrossingBeforeBoundary_DoesNotSplitPair()
    {
        var result = SurroundingContext.Limit("😀" + new string('前', 999), "");

        Assert.Equal(new string('前', 999), result.Before);
        Assert.Equal(999, result.Before.Length);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Limit_SurrogatePairCrossingAfterBoundary_DoesNotSplitPair()
    {
        var result = SurroundingContext.Limit("", new string('后', 999) + "😀");

        Assert.Equal(new string('后', 999), result.After);
        Assert.Equal(999, result.After.Length);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Capture_Disabled_DoesNotInvokeReader()
    {
        var called = false;
        var result = SurroundingContext.Capture(false, 1, () => { called = true; throw new COMException("不应读取"); });
        Assert.Equal(SurroundingContext.None, result);
        Assert.False(called);
    }

    [Fact]
    public void Capture_MultipleRanges_DoesNotInvokeReader()
    {
        var called = false;
        var result = SurroundingContext.Capture(true, 2, () => { called = true; throw new COMException("不应读取"); });
        Assert.Equal(SurroundingContext.None, result);
        Assert.False(called);
    }

    [Fact]
    public void Capture_ComFailure_ReturnsNone()
    {
        var result = SurroundingContext.Capture(true, 1, () => throw new COMException("UIA failed"));
        Assert.Equal(SurroundingContext.None, result);
    }

    [Fact]
    public void ExplanationRequest_FromSelection_MapsOneSnapshot()
    {
        var profile = new ProviderProfile { Id = "kimi", DisplayName = "Kimi", BaseUrl = "https://api.moonshot.cn/v1", Model = "kimi-k3.1-pro" };
        var selection = SelectionResult.Success("选文") with { BeforeContext = "前文", AfterContext = "后文", ContextTruncated = true };

        var request = ExplanationRequest.FromSelection(profile, "key", selection);

        Assert.Equal("选文", request.SelectedText);
        Assert.Equal("前文", request.BeforeContext);
        Assert.Equal("后文", request.AfterContext);
        Assert.True(request.ContextTruncated);
        Assert.True(request.HasContext);
    }
}
