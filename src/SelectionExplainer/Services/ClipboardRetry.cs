using System.Runtime.InteropServices;

namespace SelectionExplainer.Services;

public static class ClipboardRetry
{
    public static async Task<bool> ExecuteAsync(Action copy)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                copy();
                return true;
            }
            catch (ExternalException) when (attempt < 3)
            {
                await Task.Delay(100);
            }
            catch (ExternalException)
            {
                return false;
            }
        }
    }
}
