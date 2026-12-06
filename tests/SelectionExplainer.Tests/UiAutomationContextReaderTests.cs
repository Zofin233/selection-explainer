using System.Reflection;
using Interop.UIAutomationClient;
using SelectionExplainer.Services;

namespace SelectionExplainer.Tests;

public sealed class UiAutomationContextReaderTests
{
    private const string BoundaryDocument = "OUTER_BEFORE\r\nALPHA 前段\r\n中段开头TARGETWORD中段结尾。\r\nOMEGA 后段\r\nOUTER_AFTER";

    [Fact]
    public void Read_SelectionInsideMiddleParagraph_IncludesAdjacentParagraphs()
    {
        const string document = "ALPHA 前段\r\n中段开头TARGETWORD中段结尾。\r\nOMEGA 后段";
        var selected = CreateSelection(document, "TARGETWORD");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal("ALPHA 前段\r\n中段开头", result.Before);
        Assert.Equal("中段结尾。\r\nOMEGA 后段", result.After);
        Assert.False(result.Truncated);
    }

    [Fact]
    public void Read_LongAdjacentParagraphs_KeepsNearestThousandAndMarksTruncated()
    {
        var document = $"{new string('A', 1100)}\r\n中段开头TRUNCWORD中段结尾。\r\n{new string('B', 1100)}";
        var selected = CreateSelection(document, "TRUNCWORD");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal(1000, result.Before.Length);
        Assert.Equal(1000, result.After.Length);
        Assert.EndsWith("中段开头", result.Before);
        Assert.StartsWith("中段结尾。", result.After);
        Assert.Contains('A', result.Before);
        Assert.Contains('B', result.After);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Read_VeryLongAdjacentParagraphs_BoundsReadsAndPreservesNearestText()
    {
        var document = $"{new string('A', 20000)}\r\n中段开头TRUNCWORD中段结尾。\r\n{new string('B', 20000)}";
        var selected = CreateSelection(document, "TRUNCWORD");
        var proxy = (TextRangeProxy)(object)selected;

        var result = UiAutomationContextReader.Read(selected);

        Assert.NotEmpty(proxy.GetTextLengths);
        Assert.All(proxy.GetTextLengths, length => Assert.InRange(length, 0, 1001));
        Assert.Equal(1000, result.Before.Length);
        Assert.Equal(1000, result.After.Length);
        Assert.EndsWith("中段开头", result.Before);
        Assert.StartsWith("中段结尾。", result.After);
        Assert.Contains('A', result.Before);
        Assert.Contains('B', result.After);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Read_SelectionStartingAtParagraphStart_DoesNotIncludeEarlierParagraph()
    {
        var selected = CreateSelection(BoundaryDocument, "中段开头TARGETWORD");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal("ALPHA 前段", result.Before);
        Assert.Equal("中段结尾。\r\nOMEGA 后段", result.After);
    }

    [Fact]
    public void Read_SelectionEndingAtParagraphEnd_DoesNotIncludeLaterParagraph()
    {
        var selected = CreateSelection(BoundaryDocument, "TARGETWORD中段结尾。");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal("ALPHA 前段\r\n中段开头", result.Before);
        Assert.Equal("OMEGA 后段", result.After);
    }

    [Fact]
    public void Read_WholeParagraphSelection_DoesNotIncludeOuterParagraphs()
    {
        var selected = CreateSelection(BoundaryDocument, "中段开头TARGETWORD中段结尾。");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal("ALPHA 前段", result.Before);
        Assert.Equal("OMEGA 后段", result.After);
    }

    [Fact]
    public void Read_SelectionEndingAtNextParagraphStart_DoesNotIncludeFollowingParagraph()
    {
        var selected = CreateSelection(BoundaryDocument, "中段开头TARGETWORD中段结尾。\r\n");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal("ALPHA 前段", result.Before);
        Assert.Equal("OMEGA 后段", result.After);
    }

    [Fact]
    public void Read_WhitespaceAtBeforeProbeBoundary_PreservesReadTruncation()
    {
        var before = new string('A', 1000);
        var selected = CreateSelection($"{before} TARGETWORD", "TARGETWORD");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal(before, result.Before);
        Assert.Equal("", result.After);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void Read_WhitespaceAtAfterProbeBoundary_PreservesReadTruncation()
    {
        var after = new string('B', 1000);
        var selected = CreateSelection($"TARGETWORD{after} ", "TARGETWORD");

        var result = UiAutomationContextReader.Read(selected);

        Assert.Equal("", result.Before);
        Assert.Equal(after, result.After);
        Assert.True(result.Truncated);
    }

    private static IUIAutomationTextRange CreateSelection(string document, string selectedText)
    {
        var start = document.IndexOf(selectedText, StringComparison.Ordinal);
        Assert.True(start >= 0);
        return TextRangeProxy.Create(document, start, start + selectedText.Length);
    }

    public class TextRangeProxy : DispatchProxy
    {
        private string _document = null!;
        private int _start;
        private int _end;

        public List<int> GetTextLengths { get; private set; } = new();

        public static IUIAutomationTextRange Create(string document, int start, int end, List<int>? getTextLengths = null)
        {
            var range = Create<IUIAutomationTextRange, TextRangeProxy>();
            var proxy = (TextRangeProxy)(object)range;
            proxy._document = document;
            proxy._start = start;
            proxy._end = end;
            if (getTextLengths is not null) proxy.GetTextLengths = getTextLengths;
            return range;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            args ??= Array.Empty<object?>();
            switch (targetMethod!.Name)
            {
                case nameof(IUIAutomationTextRange.Clone):
                    return Create(_document, _start, _end, GetTextLengths);
                case nameof(IUIAutomationTextRange.GetText):
                {
                    var maxLength = (int)args[0]!;
                    GetTextLengths.Add(maxLength);
                    var text = _document[_start.._end];
                    return maxLength < 0 ? text : text[..Math.Min(maxLength, text.Length)];
                }
                case nameof(IUIAutomationTextRange.CompareEndpoints):
                {
                    var endpoint = (TextPatternRangeEndpoint)args[0]!;
                    var other = (TextRangeProxy)(object)args[1]!;
                    var otherEndpoint = (TextPatternRangeEndpoint)args[2]!;
                    return Position(endpoint).CompareTo(other.Position(otherEndpoint));
                }
                case nameof(IUIAutomationTextRange.MoveEndpointByRange):
                {
                    var endpoint = (TextPatternRangeEndpoint)args[0]!;
                    var other = (TextRangeProxy)(object)args[1]!;
                    var otherEndpoint = (TextPatternRangeEndpoint)args[2]!;
                    var position = other.Position(otherEndpoint);
                    SetPosition(endpoint, position);
                    return null;
                }
                case nameof(IUIAutomationTextRange.MoveEndpointByUnit):
                {
                    var endpoint = (TextPatternRangeEndpoint)args[0]!;
                    var unit = (TextUnit)args[1]!;
                    var count = (int)args[2]!;
                    if (unit == TextUnit.TextUnit_Paragraph)
                    {
                        if (endpoint == TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start) MoveStart(count);
                        else MoveEnd(count);
                        return count;
                    }

                    Assert.Equal(TextUnit.TextUnit_Character, unit);
                    var oldPosition = Position(endpoint);
                    var newPosition = Math.Clamp(oldPosition + count, 0, _document.Length);
                    SetPosition(endpoint, newPosition);
                    return newPosition - oldPosition;
                }
                default:
                    throw new NotSupportedException(targetMethod.Name);
            }
        }

        private int Position(TextPatternRangeEndpoint endpoint) =>
            endpoint == TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start ? _start : _end;

        private void SetPosition(TextPatternRangeEndpoint endpoint, int position)
        {
            if (endpoint == TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start) _start = position;
            else _end = position;
        }

        private void MoveStart(int count)
        {
            for (var i = 0; i < -count; i++)
            {
                var start = FindParagraphStart(_start);
                if (start == _start && _start > 0) start = FindParagraphStart(_start - 2);
                _start = start;
            }
        }

        private void MoveEnd(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var end = FindParagraphEnd(_end);
                if (end == _end && _end < _document.Length) end = FindParagraphEnd(_end + 2);
                _end = end;
            }
        }

        private int FindParagraphStart(int position)
        {
            if (position <= 0) return 0;
            var breakIndex = _document.LastIndexOf("\r\n", position - 1, StringComparison.Ordinal);
            return breakIndex < 0 ? 0 : breakIndex + 2;
        }

        private int FindParagraphEnd(int position)
        {
            var breakIndex = _document.IndexOf("\r\n", position, StringComparison.Ordinal);
            return breakIndex < 0 ? _document.Length : breakIndex;
        }
    }
}
