using Microsoft.Extensions.Logging.Abstractions;
using Scribe.Core.Hotkeys;
using Scribe.Core.Models;

namespace Scribe.Core.Tests;

public partial class HotkeyServiceTests
{
    [Fact]
    public void Start_higher_integrity_foreground_window_withholds_and_disarms_watchdog_probe_on_ci()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        Assert.True(NativeMethods.ThreadDesktopReceivesInput() == true, "This CI test needs the input desktop.");

        var higherIntegrity = true;
        using var service = new HotkeyService(
            NullLogger<HotkeyService>.Instance,
            new HotkeyCommandRouter(HotkeyBinding.DefaultDictation),
            () => true,
            foregroundWindow: () => 0x4242,
            processNameOfWindow: _ => "elevated",
            keyRepeatWindowMs: () => 1000,
            isHigherIntegrityWindow: _ => higherIntegrity)
        {
            WatchdogPeriodForTests = Timeout.InfiniteTimeSpan,
        };
        service.Start();
        var originalEngine = service.CurrentEngineForTests;

        service.ProbeKeyboardHookNowForTests();
        Assert.False(service.WatchdogProbeArmedForTests);
        service.ProbeKeyboardHookNowForTests();
        Assert.Same(originalEngine, service.CurrentEngineForTests);

        higherIntegrity = false;
        service.ProbeKeyboardHookNowForTests();
        Assert.True(service.WatchdogProbeArmedForTests);
    }

    [Fact]
    public void Start_display_off_withholds_and_disarms_watchdog_probe_on_ci()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        Assert.True(NativeMethods.ThreadDesktopReceivesInput() == true, "This CI test needs the input desktop.");

        var displayOff = true;
        using var service = new HotkeyService(
            NullLogger<HotkeyService>.Instance,
            new HotkeyCommandRouter(HotkeyBinding.DefaultDictation),
            () => true,
            foregroundWindow: () => 0,
            processNameOfWindow: _ => null,
            keyRepeatWindowMs: () => 1000,
            isDisplayOff: () => displayOff)
        {
            WatchdogPeriodForTests = Timeout.InfiniteTimeSpan,
        };
        service.Start();
        var originalEngine = service.CurrentEngineForTests;

        // Issue #91: no probe leaves while the display is off, so nothing is injected that could turn it back on.
        var before = service.CallbackCountForTests;
        service.ProbeKeyboardHookNowForTests();
        Assert.False(service.WatchdogProbeArmedForTests);
        Assert.Equal(before, service.CallbackCountForTests);
        service.ProbeKeyboardHookNowForTests();
        Assert.Same(originalEngine, service.CurrentEngineForTests);

        displayOff = false;
        service.ProbeKeyboardHookNowForTests();
        Assert.True(service.WatchdogProbeArmedForTests);
    }
}
