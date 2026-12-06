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
            before.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, TextUnit.TextUnit_Paragraph, -1);
            before.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start);
            after.MoveEndpointByRange(TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start, selectedRange, TextPatternRangeEndpoint.TextPatternRangeEndpoint_End);
            after.MoveEndpointByUnit(TextPatternRangeEndpoint.TextPatternRangeEndpoint_End, TextUnit.TextUnit_Paragraph, 1);
            return SurroundingContext.Limit(before.GetText(-1), after.GetText(-1));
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
