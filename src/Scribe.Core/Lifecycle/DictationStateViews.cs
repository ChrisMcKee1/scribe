namespace Scribe.Core.Lifecycle;

/// <summary>
/// Shows one dictation state change on its two independent views, the tray icon and then the recording pill. Each view
/// receives the change exactly once, and a view that throws never keeps the other from receiving it: when the tray throws,
/// the pill still runs before that exception goes on; an exception from the pill goes on after both ran.
/// </summary>
/// <remarks>
/// It only calls the two views, on the caller's thread, in order: nothing here posts, waits or blocks. The tray view the
/// shell passes catches and logs its own failures; the pill's calls do not, so their exception still reaches the
/// presentation relay, which logs it, and the caller skips whatever follows, as it did before.
/// </remarks>
public static class DictationStateViews
{
    /// <summary>Shows a state on both views, the tray first.</summary>
    public static void Show(Action tray, Action pill)
    {
        ArgumentNullException.ThrowIfNull(tray);
        ArgumentNullException.ThrowIfNull(pill);
        try
        {
            tray();
        }
        finally
        {
            pill();
        }
    }
}
