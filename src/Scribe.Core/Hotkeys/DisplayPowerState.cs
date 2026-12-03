using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Scribe.Core.Hotkeys;

/// <summary>
/// Whether Windows has the display turned off, so the hook watchdog can stay silent while it is.
///
/// The watchdog's liveness probe is injected input, and Windows turns a display back on for injected input exactly as
/// it does for a real key. The idle gate (<see cref="HookLivenessProbe.ShouldWithholdProbe"/>) cannot cover a display
/// the user turned off on purpose: the click or key that ran "turn the monitor off" is itself recent input, so the
/// next watchdog tick still read as "someone is here", probed, and woke the display within a period (issue #91).
///
/// The state comes from the power manager's own notification for GUID_CONSOLE_DISPLAY_STATE, registered with a
/// callback so no window is needed. Microsoft documents that the callback is invoked with the current value
/// immediately after registration, so no separate read is needed either. Until a value arrives, and whenever the
/// registration fails, the display counts as on: an unreadable state must not silently disable liveness detection.
/// One registration serves the process and is never removed; the callback is a static function, so nothing it
/// touches can go away under it.
/// </summary>
internal static unsafe partial class DisplayPowerState
{
    /// <summary>GUID_CONSOLE_DISPLAY_STATE: 0 is off, 1 is on, 2 is dimmed.</summary>
    internal static readonly Guid ConsoleDisplayState = new("6FE69556-704A-47A0-8F24-C28D936FDA47");

    internal const uint PBT_POWERSETTINGCHANGE = 0x8013;
    private const uint DEVICE_NOTIFY_CALLBACK = 2;
    private const int NotAvailable = -1;

    private static int _displayOff;
    private static int _registrationTried;
    private static int _registrationError;

    /// <summary>True only while the power manager has reported the display off.</summary>
    public static bool IsOff() => Volatile.Read(ref _displayOff) == 1;

    /// <summary>
    /// Registers for display state changes once per process. Returns 0 when registered (now or earlier), otherwise the
    /// Win32 error, or -1 when the API is missing. Never throws.
    /// </summary>
    public static int EnsureWatching()
    {
        if (Interlocked.Exchange(ref _registrationTried, 1) != 0)
        {
            return Volatile.Read(ref _registrationError);
        }

        int error;
        try
        {
            // Kept for the life of the process, like the registration that points at it.
            var parameters = (SubscribeParameters*)NativeMemory.AllocZeroed((nuint)sizeof(SubscribeParameters));
            parameters->Callback = &OnPowerSetting;
            error = (int)PowerSettingRegisterNotification(
                in ConsoleDisplayState, DEVICE_NOTIFY_CALLBACK, parameters, out _);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            error = NotAvailable;
        }

        Volatile.Write(ref _registrationError, error);
        return error;
    }

    /// <summary>
    /// What one power setting notification says about the display: true for off, false for on or dimmed, and null when
    /// the notification is not a display state value at all.
    /// </summary>
    internal static bool? Interpret(uint type, in Guid setting, uint dataLength, uint data)
    {
        if (type != PBT_POWERSETTINGCHANGE || setting != ConsoleDisplayState || dataLength < sizeof(uint))
        {
            return null;
        }

        return data == 0;
    }

    // Runs on a power manager thread. It only reads the notification and publishes one flag: no lock, no log, no throw.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint OnPowerSetting(void* context, uint type, void* setting)
    {
        if (setting is null)
        {
            return 0;
        }

        var notification = (PowerBroadcastSetting*)setting;
        var length = notification->DataLength;

        // Data is only as long as DataLength says, so it is not read unless a whole value is there.
        var data = length >= sizeof(uint) ? notification->Data : 0;
        if (Interpret(type, in notification->PowerSetting, length, data) is { } off)
        {
            Volatile.Write(ref _displayOff, off ? 1 : 0);
        }

        return 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SubscribeParameters
    {
        public delegate* unmanaged[Stdcall]<void*, uint, void*, uint> Callback;
        public void* Context;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerBroadcastSetting
    {
        public Guid PowerSetting;
        public uint DataLength;
        public uint Data;
    }

    [LibraryImport("powrprof.dll")]
    private static partial uint PowerSettingRegisterNotification(
        in Guid settingGuid, uint flags, void* recipient, out nint registrationHandle);
}
