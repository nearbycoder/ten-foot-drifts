using System;

namespace Kit
{
    /// <summary>
    /// Runs the rules in equal steps however fast the screen is drawn. Feed it real seconds; it says how many steps to run.
    /// Time it could not catch up on (a hidden tab, a closed laptop) is not lost: it lands in Missed, to be paid out as time away.
    /// </summary>
    public class RulesClock
    {
        public readonly double Step; public readonly int MostSteps; double left;
        /// <summary>Steps run so far.</summary>
        public long Ticks; public double Missed { get; private set; }
        /// <summary>Game speed. The autopilot turns this up. 0 is a pause, and a pause earns nothing.</summary>
        public double Speed = 1;
        public RulesClock(double step = 1 / 30.0, int mostSteps = 15) { Step = step; MostSteps = mostSteps; }
        public int Feed(double seconds)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds)) return 0; left += seconds * Speed; int most = (int)Math.Max(MostSteps, MostSteps * Speed); int n = (int)Math.Min(left / Step + 1e-9, int.MaxValue);
            if (n > most) { Missed += (n - most) * Step; left -= (n - most) * Step; n = most; } left = Math.Max(0, left - n * Step); Ticks += n; return n;
        }
        /// <summary>How far between two steps the picture is, 0 to 1. Draw at Lerp(before, now, Blend).</summary>
        public float Blend => (float)Math.Min(1, left / Step);
        public double TakeMissed() { double m = Missed; Missed = 0; return m; }
        public double Seconds => Ticks * Step;
    }

    /// <summary>Time away. UTC only, so a flight or daylight saving changes nothing, and a clock that was set back costs the player nothing but that one visit.</summary>
    public static class Away
    {
        public struct Result { /// <summary>Seconds to pay out.</summary>
            public double Seconds; /// <summary>Seconds that really went by.</summary>
            public double Real; public bool Capped, ClockWentBack; public bool Worth => Seconds >= 60; }
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        /// <summary>lastMs comes from the save (SaveStore.SavedAt). 0 or less means there was no last time.</summary>
        public static Result Since(long lastMs, double capSeconds = 12 * 3600, long nowMs = 0)
        {
            if (nowMs == 0) nowMs = Now; var r = new Result(); if (lastMs <= 0) return r; double d = (nowMs - lastMs) / 1000.0; if (d < 0) { r.ClockWentBack = d < -5; return r; } r.Real = d; r.Capped = d > capSeconds; r.Seconds = Math.Min(d, capSeconds); return r;
        }
        /// <summary>
        /// Runs a long absence in coarse steps: never more than `most` calls, each at least `step` long. Use it when income depends on things that fill up or run out.
        /// </summary>
        public static void Simulate(double seconds, Action<double> tick, double step = 1, int most = 2000) { if (!(seconds > 0)) return; double h = Math.Max(step, seconds / most); while (seconds > 1e-9) { double d = Math.Min(h, seconds); tick(d); seconds -= d; } }
    }
}
