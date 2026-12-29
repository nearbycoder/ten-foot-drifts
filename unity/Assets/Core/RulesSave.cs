using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TenFoot
{
    public sealed partial class Rules
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static string N(double v) => v.ToString("R", Inv); static string N(float v) => v.ToString("0.###", Inv);
        /// <summary>One "key=value" per line. Unknown keys are ignored when read, missing ones keep their defaults.</summary>
        public string SaveText()
        {
            var b = new StringBuilder(4096); b.Append("tenfoot=1\n"); void P(string k, string v) => b.Append(k).Append('=').Append(v).Append('\n');
            P("pounds", N(S.Pounds)); P("biscuits", N(S.Biscuits)); P("spring", N(S.Spring)); P("total", N(S.TotalPounds)); P("time", N(S.PlayTime)); P("bared", N(S.Bared)); P("volume", N(S.Volume)); P("polished", N(S.Polished)); P("pension", N(S.Pension)); P("act", S.Act.ToString(Inv)); P("heat", N(S.Heat)); P("pos", N(S.Pos.X) + "," + N(S.Pos.Z) + "," + N(S.Yaw)); P("distance", N(S.Distance)); P("tows", S.Tows.ToString(Inv)); P("riders", S.Riders.ToString(Inv)); P("homes", S.Homes.ToString(Inv)); P("horns", S.Horns.ToString(Inv));
            P("bits", (S.Notice ? "n" : "") + (S.Ended ? "e" : "") + (S.Endless ? "x" : "") + (S.FlaskFull ? "f" : "") + (S.Homecoming ? "h" : "")); P("saved", S.SavedAt.ToString(Inv)); P("choice", S.Choice ?? ""); P("thawing", S.ThawRegion.ToString(Inv) + "," + N(S.Thawing));
            var t = new StringBuilder(); foreach (var k in S.Levels) t.Append(t.Length > 0 ? "," : "").Append(k.Key).Append(':').Append(k.Value.ToString(Inv)); P("levels", t.ToString()); P("off", string.Join(",", S.Off)); P("flags", string.Join(",", S.Flags)); P("segs", Bits(S.SegOpen)); P("slopes", Bits(S.SlopeGone)); P("thawed", Bits(S.Thawed));
            t.Clear(); foreach (var s in C.Sites) if (S.SiteOpen[s.Id]) t.Append(t.Length > 0 ? "," : "").Append(s.Key ?? "#" + s.Id); P("sites", t.ToString()); t.Clear(); foreach (var p in S.Stalls) t.Append(t.Length > 0 ? ";" : "").Append(N(p.X)).Append(',').Append(N(p.Z)); P("stalls", t.ToString());
            foreach (var d in S.Drivers) P("driver", d.Name + "|" + d.Model + "|" + (d.Id ?? "") + "|" + (d.Auto ? "1" : "0") + "|" + N(d.Earned) + "|" + N(d.At) + "|" + (d.Back ? "1" : "0") + "|" + (d.Auto ? "" : Pack(d))); b.Append("end=1\n"); return b.ToString();
        }
        static string Bits(bool[] a) { var c = new char[a.Length]; for (int i = 0; i < a.Length; i++) c[i] = a[i] ? '1' : '0'; return new string(c); }
        static void Unbits(string s, bool[] a) { for (int i = 0; i < a.Length && i < s.Length; i++) a[i] = s[i] == '1'; }
        /// <summary>A route in five centimetre steps, base 64.</summary>
        static string Pack(Driver d) { int n = d.Path.Length; var b = new byte[n * 5]; for (int i = 0; i < n; i++) { int x = Math.Clamp((int)MathF.Round(d.Path[i].X * 20), 0, 65535), z = Math.Clamp((int)MathF.Round(d.Path[i].Z * 20), 0, 65535); float y = d.Yaw.Length > i ? d.Yaw[i] / (2 * MathF.PI) : 0; b[i * 5] = (byte)x; b[i * 5 + 1] = (byte)(x >> 8); b[i * 5 + 2] = (byte)z; b[i * 5 + 3] = (byte)(z >> 8); b[i * 5 + 4] = (byte)(int)MathF.Round((y - MathF.Floor(y)) * 255); } return Convert.ToBase64String(b); }
        static void Unpack(string s, Driver d) { var b = Convert.FromBase64String(s); int n = Math.Min(4000, b.Length / 5); if (n < 2) return; d.Path = new V2[n]; d.Yaw = new float[n]; for (int i = 0; i < n; i++) { d.Path[i] = new V2((b[i * 5] | b[i * 5 + 1] << 8) / 20f, (b[i * 5 + 2] | b[i * 5 + 3] << 8) / 20f); d.Yaw[i] = b[i * 5 + 4] / 255f * 2 * MathF.PI; } d.Auto = false; }
        static double D(string s, double lo = 0, double hi = 1e300) => double.TryParse(s, NumberStyles.Float, Inv, out double v) && !double.IsNaN(v) && !double.IsInfinity(v) ? Math.Min(hi, Math.Max(lo, v)) : lo; static int I(string s, int lo, int hi) => (int)D(s, lo, hi);
        /// <summary>True if the text looks like one of ours at all.</summary>
        public static bool Looks(string text) => text != null && text.Length > 20 && text.IndexOf("tenfoot=", StringComparison.Ordinal) >= 0;
        /// <summary>Never throws: what cannot be read stays as it was on day one.</summary>
        public static Rules LoadText(County c, SnowField snow, string text)
        {
            if (!Looks(text)) return new Rules(c, snow); var s = new State { SegOpen = new bool[c.Segments.Length], SiteOpen = new bool[c.Sites.Length], SlopeGone = new bool[c.Slopes?.Length ?? 0], Pos = c.Start, Yaw = c.StartYaw, FlaskFull = false };
            foreach (var raw in text.Split('\n')) { string line = raw.Trim(); int e = line.IndexOf('='); if (e <= 0) continue; try { Read(c, s, line.Substring(0, e), line.Substring(e + 1)); } catch (Exception) { /* one bad line is one bad line */ } }
            for (int i = 1; i <= 4; i++) if (!s.Levels.ContainsKey("driver_" + i)) break; else while (s.Drivers.Count < i) s.Drivers.Add(new Driver { Name = Crew[s.Drivers.Count], Model = CrewModel[s.Drivers.Count], Id = "driver_" + (s.Drivers.Count + 1) });
            if (s.ThawRegion >= 0 && !s.Thawed[s.ThawRegion]) s.ThawRegion = -1; if (s.Endless) s.Ended = true; if (s.Pos.X < 1 || s.Pos.Z < 1 || s.Pos.X > County.Size - 1 || s.Pos.Z > County.Size - 1) s.Pos = c.Start; s.Biscuits = Math.Floor(s.Biscuits); s.Heat = MathF.Max(.35f, s.Heat);
            var r = new Rules(c, snow, s); for (int i = 0; i < s.Drivers.Count; i++) if (s.Drivers[i].Auto || s.Drivers[i].Path.Length < 2) r.Round(i);
            for (int i = 0; i < s.SegOpen.Length; i++) if (s.SegOpen[i] && !s.Thawed[(int)c.Segments[i].Region] && snow.SegmentDone(i) < .97f) snow.FinishSegment(i); for (int i = 0; i < s.SiteOpen.Length; i++) if (s.SiteOpen[i] && !s.Thawed[(int)c.Sites[i].Region] && snow.SiteDone(i) < .97f) snow.FinishSite(i); r.Recount(); return r;
        }
        static void Read(County c, State s, string k, string v)
        {
            switch (k)
            {
                case "pounds": s.Pounds = D(v); break; case "biscuits": s.Biscuits = D(v, 0, 1e6); break; case "spring": s.Spring = D(v, 0, 9); break; case "total": s.TotalPounds = D(v); break; case "time": s.PlayTime = D(v); break; case "bared": s.Bared = D(v); break; case "volume": s.Volume = D(v); break; case "polished": s.Polished = D(v); break; case "pension": s.Pension = D(v); break; case "act": s.Act = I(v, 0, 4); break; case "heat": s.Heat = (float)D(v, 0, 1); break; case "distance": s.Distance = (float)D(v, 0, 1e9); break; case "tows": s.Tows = I(v, 0, 1000000); break; case "riders": s.Riders = I(v, 0, 6); break; case "homes": s.Homes = I(v, 0, 100000); break; case "horns": s.Horns = I(v, 0, 1000000); break; case "saved": s.SavedAt = long.TryParse(v, NumberStyles.Integer, Inv, out long sv) ? sv : 0; break;
                case "pos": { var p = v.Split(','); s.Pos = new V2((float)D(p[0], 0, 1024), (float)D(p[1], 0, 1024)); s.Yaw = (float)D(p[2], -1000, 1000); break; } case "bits": s.Notice = v.Contains("n"); s.Ended = v.Contains("e"); s.Endless = v.Contains("x"); s.FlaskFull = v.Contains("f"); s.Homecoming = v.Contains("h"); break; case "thawing": { var p = v.Split(','); s.ThawRegion = I(p[0], -1, 4); s.Thawing = (float)D(p[1], -1, 1); break; }
                case "choice": s.Choice = v; break; case "levels": foreach (var q in v.Split(',')) { var p = q.Split(':'); if (p.Length != 2) continue; Upgrade u = null; foreach (var o in Upgrades.All) if (o.Id == p[0]) u = o; int l = u == null ? 0 : I(p[1], 0, u.Max); if (l > 0) s.Levels[p[0]] = l; } break; case "off": foreach (var q in v.Split(',')) if (q.Length > 0) s.Off.Add(q); break; case "flags": foreach (var q in v.Split(',')) if (q.Length > 0) s.Flags.Add(q); break;
                case "segs": Unbits(v, s.SegOpen); break; case "slopes": Unbits(v, s.SlopeGone); break; case "thawed": Unbits(v, s.Thawed); break; case "sites": { var h = new HashSet<string>(v.Split(',')); foreach (var t in c.Sites) if (h.Contains(t.Key ?? "#" + t.Id)) s.SiteOpen[t.Id] = true; break; }
                case "stalls": foreach (var q in v.Split(';')) { var p = q.Split(','); if (p.Length == 2) s.Stalls.Add(new V2((float)D(p[0], 0, 1024), (float)D(p[1], 0, 1024))); } break;
                case "driver": { var p = v.Split('|'); if (s.Drivers.Count >= 4 || p.Length < 7) break; var d = new Driver { Name = p[0], Model = p[1], Id = p[2], Auto = p[3] != "0", Earned = D(p[4]), At = (float)D(p[5], 0, 4000), Back = p[6] == "1" }; if (!d.Auto && p.Length > 7) { d.Auto = true; try { Unpack(p[7], d); } catch (FormatException) { } } if (d.At >= d.Path.Length) d.At = 0; s.Drivers.Add(d); break; }
            }
        }
    }
}
