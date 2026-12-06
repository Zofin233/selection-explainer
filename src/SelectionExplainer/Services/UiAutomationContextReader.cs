using System.Runtime.InteropServices;
using Interop.UIAutomationClient;

namespace SelectionExplainer.Services;

public static class UiAutomationContextReader
{
    public static ContextWindow Read(IUIAutomationTextRange selectedRange)
    {
        IUIAutomationTextRange? before = null;
        IUIAutomationTextRange? after = null;
        try
        {
            before = selectedRange.Clone();
            after = selectedRange.Clone();
            before.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Character, 1);
            before.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Paragraph, -1);
            var startsAtParagraphStart = before.CompareEndpoints(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start) == 0;
            before.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start);
            before.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Paragraph, startsAtParagraphStart ? -1 : -2);
            before.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start);
            after.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, TextUnit.TextUnit_Character, -1);
            after.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, TextUnit.TextUnit_Paragraph, 1);
            var endsAtParagraphEnd = after.CompareEndpoints(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_End) == 0;
            after.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_End);
            after.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_End);
            after.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Character, 1);
            after.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Paragraph, -1);
            var endsAtParagraphStart = after.CompareEndpoints(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_End) == 0;
            after.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_End);
            after.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, TextUnit.TextUnit_Paragraph, endsAtParagraphEnd || endsAtParagraphStart ? 1 : 2);
            var beforeText = before.GetText(SurroundingContext.MaxSideLength + 1);
            var beforeReadTruncated = beforeText.Length > SurroundingContext.MaxSideLength;
            if (beforeReadTruncated)
            {
                before.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start);
                before.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Character, -(SurroundingContext.MaxSideLength + 1));
                beforeText = before.GetText(SurroundingContext.MaxSideLength + 1);
            }
            var afterText = after.GetText(SurroundingContext.MaxSideLength + 1);
            var afterReadTruncated = afterText.Length > SurroundingContext.MaxSideLength;
            var limited = SurroundingContext.Limit(beforeText, afterText);
            return limited with { Truncated = limited.Truncated || beforeReadTruncated || afterReadTruncated };
        }
        finally
        {
            Release(before);
            Release(after);
        }
    }

    private static void Release(IUIAutomationTextRange? range)
    {
        if (range is not null && Marshal.IsComObject(range)) Marshal.ReleaseComObject(range);
    }
}
