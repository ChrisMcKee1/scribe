using Scribe.Core.Audio;

namespace Scribe.Core.Tests;

public sealed class CaptureShortfallTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Theory]
    [InlineData(10.0, 4.342, 5.48)] // measured: a microphone that took 4.3 s to open, blamed on the end of the stream
    [InlineData(6.0, 0.695, 4.88)]
    [InlineData(6.0, 0.05, 5.0)]
    [InlineData(1.9, 0.0, 0.0)] // too short to conclude anything
    public void Time_spent_opening_the_microphone_is_not_a_stream_that_ended_early(double held, double open, double captured) =>
        Assert.Null(CaptureShortfall.AfterOpening(S(held), S(open), S(captured)));

    [Fact]
    public void A_stream_that_ended_early_reports_what_is_missing_after_the_open()
    {
        var missing = CaptureShortfall.AfterOpening(S(37), S(0.5), S(12));

        Assert.NotNull(missing);
        Assert.Equal(24.5, missing.Value.TotalSeconds, precision: 3);
    }
}
