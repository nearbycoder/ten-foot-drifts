using System;
using System.Globalization;

namespace Kit
{
    public enum BigStyle { Suffix, Scientific, Engineering, Letters }

    /// <summary>Money and other large numbers. They are plain doubles (good to 1e308); this keeps them finite and prints them.</summary>
    public static class Big
    {
        public const double Max = 1e308;
        /// <summary>How numbers are shown everywhere. Settings changes it.</summary>
        public static BigStyle Style = BigStyle.Suffix;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly string[] Names = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc", "UDc", "DDc", "TDc", "QaDc", "QiDc", "SxDc", "SpDc", "OcDc", "NoDc", "Vg" };

        public static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        /// <summary>NaN becomes the fallback, infinity the largest number. Put this round every value that comes out of a power or a division.</summary>
        public static double Safe(double v, double fallback = 0) => double.IsNaN(v) ? fallback : v > Max ? Max : v < -Max ? -Max : v;
        public static double Add(double a, double b) => Safe(a + b, a);
        public static double Mul(double a, double b) => Safe(a * b);
        public static double Div(double a, double b, double fallback = 0) => b == 0 ? fallback : Safe(a / b, fallback);
        public static double Pow(double a, double b) => Safe(Math.Pow(a, b));

        /// <summary>1234567 as "1.23M". Below a thousand it prints whole numbers, or up to `small` decimals.</summary>
        public static string Text(double v, int small = 0) => Text(v, Style, small);
        public static string Text(double v, BigStyle style, int small = 0)
        {
            if (double.IsNaN(v)) return "0"; if (double.IsInfinity(v)) v = v > 0 ? Max : -Max;
            if (v < 0) { var t = Text(-v, style, small); return t == "0" ? t : "-" + t; }
            if (v < 999.5) return Trim(Floor(v, small), small);
            int e = (int)Math.Floor(Math.Log10(v)); if (v >= Pow10(e + 1)) e++; else if (v < Pow10(e)) e--;
            if (style == BigStyle.Scientific) { double m = Floor(v / Pow10(e), 2); return m.ToString("0.00", Inv) + "e" + e; }
            int g = e / 3; double k = v / Pow10(g * 3); int dec = k < 10 ? 2 : k < 100 ? 1 : 0; k = Floor(k, dec); if (k < 1) k = 1;
            string n = k.ToString(dec == 2 ? "0.00" : dec == 1 ? "0.0" : "0", Inv);
            if (style == BigStyle.Engineering) return n + "e" + g * 3;
            if (style == BigStyle.Suffix && g < Names.Length) return n + Names[g];
            if (style == BigStyle.Suffix) return Text(v, BigStyle.Scientific, small);
            if (g < 5) return n + Names[g]; int i = g - 5; return n + (char)('a' + i / 26 % 26) + (char)('a' + i % 26);
        }
        /// <summary>1,234,567 while it fits in nine digits, then short.</summary>
        public static string Whole(double v) => Math.Abs(v) < 1e9 && Ok(v) ? Math.Floor(v).ToString("#,0", Inv) : Text(v);
        public static string Percent(double k, int dec = 0) => (Safe(k) * 100).ToString("F" + dec, Inv) + "%";
        public static string Times(double k) => "x" + Text(k, 2);
        /// <summary>Seconds as "8s", "3m 20s", "2h 5m", "4d 3h".</summary>
        public static string Time(double s)
        {
            if (!Ok(s) || s > 3.2e9) return "ages"; if (s < 0) s = 0; long t = (long)Math.Ceiling(s - 1e-9);
            if (t < 60) return t + "s"; if (t < 3600) return t / 60 + "m" + (t % 60 > 0 ? " " + t % 60 + "s" : ""); if (t < 86400) return t / 3600 + "h" + (t / 60 % 60 > 0 ? " " + t / 60 % 60 + "m" : ""); return t / 86400 + "d" + (t / 3600 % 24 > 0 ? " " + t / 3600 % 24 + "h" : "");
        }
        static double Pow10(int e) => e > 308 ? double.PositiveInfinity : double.Parse("1e" + e, Inv);
        // Rounds down so that a price never looks affordable when it is not, with a hair of slack for 0.1 + 0.2.
        static double Floor(double v, int dec) { double p = dec == 0 ? 1 : dec == 1 ? 10 : dec == 2 ? 100 : Math.Pow(10, dec); return Math.Floor(v * p * (1 + 1e-13) + 1e-9) / p; }
        static string Trim(double v, int dec) => v.ToString(dec <= 0 ? "0" : "0." + new string('#', dec), Inv);
    }
}
