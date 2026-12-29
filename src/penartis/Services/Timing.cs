using System.Diagnostics;

namespace penartis.Services;

// Opt in for desktop QA. Retain only a fixed number of recent timings.
internal sealed class Timing
{
    public static readonly bool Enabled = Environment.GetEnvironmentVariable("PENARTIS_PROFILE") == "1";
    readonly long[] samples = Enabled ? new long[8192] : [];
    long count;
    public void Record(long ticks)
    {
        if (Enabled) samples[count++ % samples.Length] = ticks;
    }
    public double P95()
    {
        if (count == 0) return 0;
        var values = samples[..(int)Math.Min(count, samples.Length)];
        Array.Sort(values);
        return values[(int)Math.Ceiling(values.Length * .95) - 1] * 1000d / Stopwatch.Frequency;
    }
}
