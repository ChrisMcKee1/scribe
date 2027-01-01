using System.Windows.Controls;

namespace Scribe.App.Settings;

// The window's busy indicators animate only while they are shown (see BusyRingAnimation and BusyBarAnimation): left to
// WPF-UI and WPF, a hidden one keeps the UI thread rendering for as long as the process runs.
public partial class SettingsWindow
{
    private readonly List<BusyBarAnimation> _busyBars = [];
    private bool _busyAnimationsAttached;

    // Every status row on the AI cleanup page; each has a busy spinner.
    private SettingsStatusRow[] BusyStatusRows =>
        [FoundryStatusRow, AzureSignInStatusRow, AzureVerifyStatusRow, CustomStatusRow, CopilotStatusRow, LocalAppStatusRow];

    private void InitializeBusyAnimations()
    {
        foreach (var row in BusyStatusRows)
        {
            row.UseBusyAnimationLifecycle();
        }

        var style = BusyBarAnimation.LoadStyle();
        _busyBars.Add(new BusyBarAnimation(BusyBarIn(DictionarySuggestBusy), style));
        _busyBars.Add(new BusyBarAnimation(BusyBarIn(DictionaryCleanupBusy), style));
        _busyAnimationsAttached = true;
    }

    private static ProgressBar BusyBarIn(Panel busyPanel) => busyPanel.Children.OfType<ProgressBar>().Single();

    private void CloseBusyAnimations()
    {
        if (!_busyAnimationsAttached)
        {
            return;
        }

        _busyAnimationsAttached = false;
        foreach (var row in BusyStatusRows)
        {
            row.CloseBusyAnimation();
        }

        foreach (var bar in _busyBars)
        {
            bar.Close();
        }

        _busyBars.Clear();
    }
}
