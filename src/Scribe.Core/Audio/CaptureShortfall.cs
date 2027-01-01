namespace Scribe.Core.Audio;

/// <summary>
/// Tells a microphone stream that ended early from a microphone that started late. Both leave a capture shorter than the
/// time the shortcut was held, but they lose different words: the end of the dictation, or the beginning.
/// </summary>
public static class CaptureShortfall
{
    /// <summary>The stop handshake, the final buffer and the first packet: an honest gap, not lost speech.</summary>
    public static readonly TimeSpan Allowance = TimeSpan.FromSeconds(1);

    /// <summary>Below this hold, the allowance is most of the recording and nothing can be concluded.</summary>
    public static readonly TimeSpan ShortestHold = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How much of the hold is missing after the microphone opened, or null when the capture covers it. The time the
    /// device took to open is not counted: nothing was recorded then, and the slow-open warning already reports it.
    /// </summary>
    public static TimeSpan? AfterOpening(TimeSpan held, TimeSpan openDuration, TimeSpan captured)
    {
        if (held <= ShortestHold)
        {
            return null;
        }

        var missing = held - openDuration - captured;
        return missing > Allowance ? missing : null;
    }
}
