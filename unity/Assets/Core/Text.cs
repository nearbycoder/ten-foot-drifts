using System;
using System.Globalization;

namespace TenFoot
{
    /// <summary>Numbers and small words, said the way the council would say them.</summary>
    public static class Words
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static readonly string[] Big = { "", "k", "m", "bn", "tn", "qn" };
        /// <summary>Money in full until six figures, then short: £940, £12,300, £1.24m.</summary>
        public static string Money(double v) => (v < 0 ? "-£" : "£") + Num(Math.Abs(v));
        public static string Num(double v)
        {
            if (double.IsNaN(v)) return "0"; if (double.IsInfinity(v) || v >= 1e18) return "rather a lot"; if (v < 10 && v != Math.Floor(v)) return v.ToString("0.0", Inv); if (v < 100000) return Math.Floor(v).ToString("#,0", Inv);
            int k = 0; while (v >= 1000 && k < Big.Length - 1) { v /= 1000; k++; } v = Math.Floor(v * (v < 10 ? 100 : v < 100 ? 10 : 1)) / (v < 10 ? 100 : v < 100 ? 10 : 1); return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0", Inv) + Big[k];
        }
        public static string PerSecond(double v) => v < .995 ? "\u00A3" + Math.Max(1, Math.Round(v * 60)).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " a minute" : Money(v) + " a second";
        public static string Biscuits(double n) => n == 1 ? "1 biscuit" : Num(n) + " biscuits";
        /// <summary>"3 h 12 min", "8 min", "40 seconds".</summary>
        public static string Time(double s) { if (!(s > 0)) return "no time"; if (s < 90) return Math.Round(s).ToString(Inv) + " seconds"; int m = (int)(s / 60); if (m < 60) return m + " min"; int h = m / 60; if (h < 48) return h + " h " + (m % 60) + " min"; return h / 24 + " days"; }
        public static string Mark(int i) => Marks[Math.Clamp(i, 0, Marks.Length - 1)];
        static readonly string[] Marks = { "£100 earned. The council has noticed.", "£1,000 earned. The council has asked for a receipt.", "£10,000 earned. The road fund now has a fund.", "£100,000 earned. The treasurer has sat down.", "£1m earned. The treasurer has stood up again.", "£10m earned. There is talk of a roundabout.", "£100m earned. There is talk of two roundabouts.", "£1bn earned. Little Mither could buy France. It is not going to.", "£10bn earned. The treasurer has gone to live by the sea.", "£1tn earned. Nobody knows what this is." };
    }
}
