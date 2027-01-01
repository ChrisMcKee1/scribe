using Scribe.Core.Diagnostics;

namespace Scribe.Core.Infrastructure;

/// <summary>
/// Gates preview features by installer channel (<see cref="WindowsPackageIdentity.IsPackaged"/>) and
/// <see cref="PerfFlags"/>.
/// <para>
/// The Microsoft Store package keeps speech recognition strictly on this PC by default. Direct downloads (Velopack
/// installer and portable zip) can use preview cloud speech recognition directly.
/// </para>
/// </summary>
public static class InstallerFeatureGate
{
    /// <summary>
    /// True when MAI-Transcribe-2 cloud speech recognition may be selected and used.
    /// Direct installs allow it out of the box; packaged Microsoft Store installs keep it off unless
    /// <see cref="PerfFlags.MaiTranscribeSpeech"/> is set in <c>SCRIBE_PERF_FLAGS</c>.
    /// </summary>
    public static bool CanUseMaiTranscribe(bool isPackaged, PerfFlags? flags = null)
    {
        var active = flags ?? PerfFlags.None;
        return !isPackaged || active.IsOn(PerfFlags.MaiTranscribeSpeech);
    }
}
