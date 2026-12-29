using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using TenFoot;

static class Program
{
    static string dir; static int fails;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) fails++; }

    /// <summary>A pretend county: flat arrays, a road going north at x = 64, 7 m wide, in 50 m segments, a diagonal road, and a site.</summary>
    static County Fake(float depth, float drift = .35f)
    {
        const int S = County.Size; var c = new County { Heights = new float[(S + 1) * (S + 1)], Pack = new float[(S + 1) * (S + 1)], Snow = new float[(S + 1) * (S + 1)], Surface = new byte[S * S], RegionAt = new byte[S * S], Owner = new ushort[County.OwnN * County.OwnN], RoadAcross = new float[S * S], RoadAlong = new float[S * S], RoadHalf = new float[S * S] };
        for (int z = 0; z <= S; z++) for (int x = 0; x <= S; x++) c.Snow[z * (S + 1) + x] = MathF.Max(0, depth * (1 + (Noise.Fbm(x * .07f, z * .07f, 3, 3) - .5f) * 2 * drift));
        for (int z = 0; z < S; z++) for (int x = 0; x < S; x++) { c.RegionAt[z * S + x] = (byte)(x < 512 ? 0 : z < 512 ? 1 : z < 768 ? 2 : 4); c.Surface[z * S + x] = (byte)(x >= 512 && z < 512 ? Surf.Ice : Surf.Asphalt); }
        c.Segments = new Segment[8]; for (int i = 0; i < 8; i++) c.Segments[i] = new Segment { Id = i, Mid = new V2(64, 25 + i * 50), Radius = 26, Region = Region.Village }; c.Sites = new[] { new Site { Id = 0, Pos = new V2(100, 60), HX = 6, HZ = 5 } };
        for (int j = 0; j < 800; j++) for (int k = 0; k < 400; k++) { float x = (k + .5f) * .5f, z = (j + .5f) * .5f; int o = 0; if (MathF.Abs(x - 64) < 3.5f) o = 1 + Math.Min(7, (int)(z / 50)); if (MathF.Abs(x - 100) < 6 && MathF.Abs(z - 60) < 5) o = 9; c.Owner[j * County.OwnN + k] = (ushort)o; }
        return c;
    }
    static Blade Std(float w = 2.8f, float bite = 1.6f, Cast cast = Cast.Right, float angle = 0) => new() { Width = w, Bite = bite, Throw = 1.5f, Cast = cast, Angle = angle };
    /// <summary>Drives a path given by distance; the pose at every frame is on the exact path.</summary>
    static Swept Drive(SnowField f, Blade b, Func<float, V2> at, float len, float speed, float fps, float from = 0)
    {
        Swept t = default; double s = from; V2 p = at(from); float yp = (at(from + .05f) - at(from - .05f)).Yaw; while (s < len) { s += speed / fps; float q = (float)Math.Min(s, len); V2 n = at(q); float y = (at(q + .05f) - at(q - .05f)).Yaw; t.Add(f.Sweep(b, p, yp, n, y)); p = n; yp = y; } return t;
    }
    static Func<float, V2> Line(float x, float z, float yaw) => s => new V2(x, z) + V2.Dir(yaw) * s;
    static Func<float, V2> Snake(float x, float z, float amp, float wave) => s => new V2(x + amp * MathF.Sin(s * 2 * MathF.PI / wave), z + s);
    static double Sum(SnowField f, int x0, int y0, int x1, int y1) { double s = 0; for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) s += f.Raw(x, y); return s / 256 / 16; }

    static int Main(string[] a)
    {
        dir = a.Length > 0 ? a[0] : "."; Directory.CreateDirectory(dir); var clock = Stopwatch.StartNew(); var c = Fake(1f); clock.Restart(); var f = new SnowField(c); Console.WriteLine($"construct {clock.ElapsedMilliseconds} ms");
        // untouched and touched agree
        { var g = new SnowField(c); var before = new ushort[300 * 300]; g.CopyWindow(100, 100, 300, 300, before, null); bool same = true; for (int y = 0; y < 300; y++) for (int x = 0; x < 300; x++) same &= before[y * 300 + x] == g.Raw(100 + x, 100 + y); g.Clear(new V2(60, 60), .2f); for (int y = 0; y < 300; y++) for (int x = 0; x < 300; x++) { float d = (new V2((x + 100.5f) * .25f, (y + 100.5f) * .25f) - new V2(60, 60)).Len; if (d > 2.2f) same &= before[y * 300 + x] == g.Raw(100 + x, 100 + y); } Check(same, "untouched and touched ground agree exactly"); }
        // volume and leftovers
        var full = c; c = Fake(.7f);
        foreach (var (name, path, len) in new (string, Func<float, V2>, float)[] { ("straight", Line(200, 40, 0), 60), ("diagonal", Line(200, 40, .6f), 60), ("snake", Snake(200, 40, 6, 40), 70) }) foreach (var cast in new[] { Cast.Right, Cast.Left, Cast.Both, Cast.Far })
        {
            var g = new SnowField(c); var b = Std(cast: cast); if (cast == Cast.Far) b.Throw = 9; double v0 = Sum(g, 640, 60, 1400, 560); var t = Drive(g, b, path, len, 9, 60); double v1 = Sum(g, 640, 60, 1400, 560); double kept = 1 - (v0 - v1) / t.Volume; int left = 0; for (float s = .3f; s < len - .3f; s += .1f) { V2 p = path(s), r = (path(s + .05f) - path(s - .05f)).Unit.Right; for (float u = -1.35f; u <= 1.35f; u += .12f) { V2 q = p + r * u; int cx = (int)(q.X * 4), cy = (int)(q.Z * 4); V2 m = new V2((cx + .5f) * .25f, (cy + .5f) * .25f) - p; if (MathF.Abs(m.Dot(r)) < 1.36f && g.Raw(cx, cy) != 0) left++; } }
            float top = 0; for (int y = 60; y < 560; y++) for (int x = 640; x < 1400; x++) top = MathF.Max(top, g.Raw(x, y) / 256f); Check(left == 0 && kept is > .4 and < .68, $"{name} {cast}: moved {t.Volume:0.0} m3, kept {kept:0.00}, leftovers {left}, highest {top:0.00} m, bared {t.Bared:0} m2 (path {len * 2.8f:0})");
        }
        c = full;
        // frame rates
        foreach (var (name, path) in new (string, Func<float, V2>)[] { ("diagonal", Line(200, 40, .6f)), ("snake", Snake(200, 40, 6, 40)) })
        {
            SnowField q = null; foreach (float fps in new[] { 240f, 120, 60, 30, 15 }) { var g = new SnowField(c); Drive(g, Std(), path, 60, 12, fps); if (q == null) { q = g; continue; } double e = 0, m = 0; int n = 0; for (int y = 160; y < 420; y++) for (int x = 720; x < 1000; x++) { double d = Math.Abs(g.Raw(x, y) - q.Raw(x, y)) / 256.0; if (g.State(x, y) != 0 || q.State(x, y) != 0) { e += d; n++; } m = Math.Max(m, d); } Check(e / n < .02, $"{name}: {fps} fps against 240: mean {e / n * 100:0.00} cm, worst {m * 100:0.0} cm"); }
        }
        // bite
        { var g = new SnowField(Fake(2.4f, .1f)); var b = Std(bite: 1f); Drive(g, b, Line(200, 40, .3f), 30, 8, 60); V2 p = Line(200, 40, .3f)(15); float d1 = g.Depth(p.X, p.Z); Drive(g, b, Line(200, 40, .3f), 30, 8, 60); float d2 = g.Depth(p.X, p.Z); Drive(g, b, Line(200, 40, .3f), 30, 8, 60); Check(d1 is > 1.1f and < 1.7f && MathF.Abs(d1 - d2 - 1) < .02f && g.Depth(p.X, p.Z) == 0, $"bite of 1 m in 2.4 m: {d1:0.00}, {d2:0.00}, {g.Depth(p.X, p.Z):0.00}"); }
        // the road: three lanes, neighbours stay clean
        {
            var g = new SnowField(c); float paid = 0; paid += Drive(g, Std(), Line(64, 0, 0), 150, 10, 60).Paid; float s0 = g.SegmentDone(0); paid += Drive(g, Std(), Line(66.2f, 0, 0), 150, 10, 60).Paid; float s1 = g.SegmentDone(0), clean = g.Depth(64, 25); paid += Drive(g, Std(), s => new V2(61.8f, 150 - s), 150, 10, 60).Paid; float s2 = g.SegmentDone(0); Pic(g, "road", 200, 40, 120, 260);
            Check(clean == 0 && s2 > .95f, $"road lanes: {s0:0.00} {s1:0.00} {s2:0.00}, middle {clean:0.00} m, paid {paid:0} m2 of {3 * 50 * 7}"); float again = Drive(g, Std(), Line(64, 0, 0), 150, 10, 60).Paid; Check(again < 1, $"nothing is paid twice: {again:0.00}");
                if (a.Length > 1 && a[1] == "dump") for (int y = 200; y < 216; y++) { for (int x = 268; x < 282; x++) Console.Write($"{g.Raw(x, y),5}"); Console.WriteLine(); }
        // casting across a clean lane
            var h = new SnowField(c); Drive(h, Std(), Line(65.6f, 0, 0), 150, 10, 60); Drive(h, Std(cast: Cast.Right), Line(63f, 0, 0), 150, 10, 60); bool ok = true; for (float z = 5; z < 140; z += .25f) for (float x = 64.5f; x < 66.8f; x += .25f) ok &= h.Raw((int)(x * 4), (int)(z * 4)) == 0; Check(ok, "a bank thrown across a clean lane lands beyond it"); Pic(h, "across", 200, 40, 120, 160);
            g.FinishSegment(1); Check(g.SegmentDone(1) == 1, "finish"); g.FinishSite(0); Check(g.SiteDone(0) == 1, "finish site"); Pic(g, "finish", 200, 160, 280, 160);
            var bk = new int[2]; g.Add(new V2(64, 75), 6, 2); Check(g.SegmentDone(1) < .8f, $"buried again {g.SegmentDone(1):0.00}"); float mp = 0; for (int i = 0; i < 400; i++) mp += g.Melt(new V2(64, 75), 5, .8f, 1 / 60f); Check(mp > 20 && g.Depth(64, 75) == 0, $"melt pays {mp:0} m2, centre {g.Depth(64, 75):0.00}");
        }
        // save, cut, scramble
        {
            var g = new SnowField(c); Paint(g); clock.Restart(); var s = g.Save(); double t1 = clock.Elapsed.TotalMilliseconds; clock.Restart(); g.Save(); double t2 = clock.Elapsed.TotalMilliseconds; var h = new SnowField(c); clock.Restart(); h.Load(s); double t3 = clock.Elapsed.TotalMilliseconds; int worst = 0; for (int y = 0; y < 1000; y++) for (int x = 0; x < 1400; x++) worst = Math.Max(worst, Math.Abs(g.Raw(x, y) - h.Raw(x, y))); bool books = true; for (int i = 0; i < 8; i++) books &= MathF.Abs(g.SegmentDone(i) - h.SegmentDone(i)) < .002f;
            Check(worst <= 3 && books, $"save {s.Length / 1024} KB for {g.TouchedChunks} chunks ({s.Length / g.TouchedChunks} B each), {t1:0.0} ms, again {t2:0.00} ms, load {t3:0.0} ms, worst {worst}/256 m");
            var rnd = new Random(5); bool fine = true; try { for (int i = 0; i < 60; i++) { var b = (byte[])s.Clone(); if (i % 3 == 0) Array.Resize(ref b, rnd.Next(b.Length)); else for (int k = 0; k < 1 + i * 3; k++) b[rnd.Next(i % 3 == 1 ? b.Length : 400)] = (byte)rnd.Next(256); h.Load(b); fine &= h.SegmentDone(0) is >= 0 and <= 1; } h.Load(null); h.Load(new byte[3]); h.Load(new byte[4000]); fine &= h.SegmentDone(0) == 0 && h.TouchedChunks == 0; } catch (Exception e) { fine = false; Console.WriteLine(e); } Check(fine, "damaged saves are survived"); h.Load(s); var s2 = h.Save(); Check(s2.Length == s.Length, "saving a loaded field gives the same size");
        }
        // time and garbage
        {
            var g = new SnowField(c); Drive(g, Std(), Snake(200, 40, 6, 40), 400, 12, 60); g = new SnowField(c); Drive(g, Std(), Snake(200, 40, 6, 40), 900, 12, 60); foreach (var (n, b) in new[] { ("plain", Std()), ("wide vee", new Blade { Width = 5, Bite = 3, Throw = 3, Vee = true, Cast = Cast.Both, Scrape = true }), ("rotary", new Blade { Width = 5, Bite = 4, Throw = 14, Cast = Cast.Far, Scrape = true }) }) { long m0 = GC.GetAllocatedBytesForCurrentThread(); clock.Restart(); Drive(g, b, Snake(200, 42, 6, 40), 900, 12, 60); double ms = clock.Elapsed.TotalMilliseconds / (900 / 12f * 60); long mem = GC.GetAllocatedBytesForCurrentThread() - m0; Check(ms < .3, $"sweep {n}: {ms * 1000:0} us a frame, {mem} bytes"); }
            var d = new ushort[512 * 512]; var st = new byte[512 * 512]; clock.Restart(); for (int i = 0; i < 20; i++) g.CopyWindow(600 + i, 100, 512, 512, d, st); Console.WriteLine($"  window 512: {clock.Elapsed.TotalMilliseconds / 20:0.00} ms"); clock.Restart(); g.CopyWindow(-50, 3900, 512, 512, d, st); g.CopyWindow(3900, -300, 512, 512, d, st); Console.WriteLine($"  untouched, over the edge: {clock.Elapsed.TotalMilliseconds / 2:0.00} ms"); var cd = new ushort[1024 * 1024]; var cs = new byte[1024 * 1024]; clock.Restart(); g.CopyCoarse(0, 0, 1024, 1024, cd, cs); Console.WriteLine($"  coarse 1024: {clock.Elapsed.TotalMilliseconds:0.00} ms");
            clock.Restart(); g.SetThaw(0, .5f); Console.WriteLine($"  thaw step {clock.Elapsed.TotalMilliseconds:0.00} ms, depth {g.Depth(300, 300):0.00} (of {g.Raw(1200, 1200) / 256f:0.00})"); g.SetThaw(0, 1); Check(g.Depth(300, 300) == 0 && g.Depth(700, 300) > .3f && g.SegmentDone(3) == 1, "thaw"); g.Dust(.035f); for (int i = 0; i < 2000; i++) g.TakeDirty(out _);
        }
        // the real county, starter blade (skewed), everything opened, the way it is saved
        {
            clock.Restart(); var rc = County.Build(); Console.WriteLine($"  county {clock.ElapsedMilliseconds} ms"); clock.Restart(); var g = new SnowField(rc); Console.WriteLine($"  field {clock.ElapsedMilliseconds} ms"); var b = new Blade { Width = 2.8f, Bite = 1.05f, Throw = 2.2f, Angle = .42f, Cast = Cast.Right }; V2 d = V2.Dir(rc.StartYaw), at = rc.Start + d * 4.1f; Drive(g, b, s => at + d * s, 45, 7, 60); Pic(g, "start", (int)(at.X * 4) - 160, (int)(at.Z * 4) - 120, 320, 240, 5);
            double most = 0; foreach (var rd in rc.Roads) for (int nl = (int)MathF.Ceiling((2 * rd.HalfWidth + 1) / 2.7f), il = 0; il < nl; il++) { float lane = (il + .5f - nl * .5f) * (2 * rd.HalfWidth + 1) / nl; var w = new Blade { Width = 2.9f, Throw = 2, Cast = lane > 0 ? Cast.Right : Cast.Left }; float ln = lane; /* what a careful player has by then */ clock.Restart(); for (float s0 = 0; s0 < rd.Length - 1; s0 += 12) { V2 h0 = rd.At(s0); w.Bite = a.Length > 2 ? float.Parse(a[2]) : new[] { 1.4f, 2.3f, 3.2f, 4.5f, 5.5f }[(int)rc.RegionOf(h0.X, h0.Z)]; Drive(g, w, s => rd.At(s) + rd.Dir(s).Right * ln, MathF.Min(s0 + 12, rd.Length - 1), 12, 60, s0); } most = Math.Max(most, clock.Elapsed.TotalMilliseconds / (rd.Length / 12 * 60)); }
            float worst = 1; int openMain = 0, mains = 0; foreach (var q in rc.Segments) if (q.RoadId >= 0) { float k = g.SegmentDone(q.Id); worst = MathF.Min(worst, k); mains++; if (k > .9f) openMain++; } V2 mid = rc.Roads[0].At(rc.Roads[0].Length * .5f); Pic(g, "county", (int)(mid.X * 4) - 200, (int)(mid.Z * 4) - 150, 400, 300);
            var by = new int[5]; var of = new int[5]; foreach (var q in rc.Segments) if (q.RoadId >= 0) { of[(int)q.Region]++; if (g.SegmentDone(q.Id) > .9f) by[(int)q.Region]++; } var left = new int[5, 3]; var dp = new List<float>[5]; for (int i = 0; i < 5; i++) dp[i] = new(); for (int y = 0; y < 2048; y++) for (int x = 0; x < 2048; x++) { int w0 = rc.Owner[y * County.OwnN + x]; if (w0 == 0 || w0 > rc.Segments.Length || rc.Segments[w0 - 1].RoadId < 0) continue; int rg = (int)rc.Segments[w0 - 1].Region; dp[rg].Add(rc.Snow[(y / 2) * 1025 + x / 2]); if (g.Raw(x * 2, y * 2) <= 10) { left[rg, 0]++; continue; } int st = g.State(x * 2, y * 2); left[rg, st == 0 ? 1 : 2]++; }
            for (int i = 0; i < 5; i++) { dp[i].Sort(); Console.WriteLine($"  region {i}: clear {left[i, 0]}, never touched {left[i, 1]}, left or thrown {left[i, 2]}; depth median {dp[i][dp[i].Count / 2]:0.00}, 80 % {dp[i][dp[i].Count * 4 / 5]:0.00}, 95 % {dp[i][dp[i].Count * 19 / 20]:0.00}, most {dp[i][^1]:0.00}"); }
            Console.WriteLine($"  per region {string.Join(" ", by)} of {string.Join(" ", of)}"); clock.Restart(); double slow = 0; foreach (var q in rc.Segments) { double t0 = clock.Elapsed.TotalMilliseconds; g.FinishSegment(q.Id); slow = Math.Max(slow, clock.Elapsed.TotalMilliseconds - t0); } foreach (var q in rc.Sites) g.FinishSite(q.Id); Console.WriteLine($"  finishing everything {clock.ElapsedMilliseconds} ms, slowest {slow:0.0}"); if (a.Length > 1 && a[1] == "isle") for (int y = 710; y > 670; y--) { for (int x = 1130; x < 1175; x++) { int w0 = rc.OwnerAt((x + .5f) * .25f, (y + .5f) * .25f); Console.Write($"{(g.Raw(x, y) <= 10 ? "." : g.Raw(x, y) / 26 > 9 ? "#" : (g.Raw(x, y) / 26).ToString())}{(w0 == 0 ? " " : ((char)(97 + w0 % 26)).ToString())}"); } Console.WriteLine(); } Pic(g, "green", 1180, 560, 420, 320); Pic(g, "green2", 1000, 440, 700, 420, 2); Pic(g, "passroad", 760, 2050, 420, 300); clock.Restart(); var sv = g.Save(); Check(sv.Length < 1500000, $"whole county: {openMain}/{mains} road segments over 90 % after one drive each lane, worst {worst:0.00}, {most * 1000:0} us a frame; save {sv.Length / 1024} KB, {g.TouchedChunks} chunks, {clock.ElapsedMilliseconds} ms");
        }
        // pictures
        { var k = new SnowField(c); Drive(k, Std(angle: .42f), Snake(90, 40, 5, 40), 70, 10, 60); Drive(k, Std(3.7f, 1.4f, angle: .42f), Line(105, 40, .5f), 45, 10, 60); Drive(k, Std(angle: .42f), Line(120, 40, -1.2f), 45, 14, 60); Pic(k, "skew", 280, 140, 300, 300); }
        { var g = new SnowField(c); Paint(g); Pic(g, "paint", 160, 140, 420, 300); Pic(g, "close", 330, 200, 130, 90, 8); var w = new SnowField(Fake(2.2f)); Drive(w, new Blade { Width = 3.4f, Bite = 3, Throw = 2, Vee = true, Cast = Cast.Both }, Snake(60, 30, 5, 45), 80, 10, 60); Drive(w, new Blade { Width = 3f, Bite = 3, Throw = 10, Cast = Cast.Far }, Line(90, 30, .25f), 80, 10, 60); Drive(w, new Blade { Width = 3f, Bite = 1.2f, Throw = 1, Cast = Cast.Right }, Line(120, 30, -.1f), 70, 10, 60); Drive(w, Std(3, 3), Snake(150, 30, 4, 60), 70, 10, 60); Pic(w, "deep", 160, 100, 520, 360, 3); }
        { // the whole outfit: rotary, wings on both sides, brine behind; then a second lane whose bank reaches the clean one
            var g = new SnowField(Fake(1.5f)); var at = Line(60, 40, 1.26f); var m = new Blade { Width = 5.2f, Bite = 7, Throw = 22, Cast = Cast.Far, Scrape = true }; for (float s = 0; s < 60; s += .2f) { V2 p = at(s), q = at(s + .2f), fw = V2.Dir(1.26f); g.Sweep(m, p, 1.26f, q, 1.26f); foreach (int k in new[] { 1, -1 }) g.Sweep(new Blade { Width = 1.8f, Bite = 3, Throw = 3, Cast = k > 0 ? Cast.Right : Cast.Left }, p + fw.Right * (3.4f * k) - fw * 1.2f, 1.26f, q + fw.Right * (3.4f * k) - fw * 1.2f, 1.26f); g.Melt(q - fw * 8.2f, 3.6f, .55f, 1 / 50f); }
            { var ic = new SnowField(Fake(1.5f)); var la = Line(600, 40, 3.49f + 3.14159f); V2 f0 = V2.Dir(3.49f + 3.14159f); for (float s = 0; s < 40; s += .15f) { V2 p = la(s), q = la(s + .15f); float yw = 3.49f + 3.14159f; ic.Sweep(m, p, yw, q, yw); foreach (int k in new[] { 1, -1 }) ic.Sweep(new Blade { Width = 1.8f, Bite = 7, Throw = 22, Scrape = true, Cast = k > 0 ? Cast.Right : Cast.Left }, p + f0.Right * (3.35f * k) - f0 * 1.2f, yw, q + f0.Right * (3.35f * k) - f0 * 1.2f, yw); ic.Melt(q - f0 * 8.2f, 3.6f, .55f, 1 / 50f); }
              int dull = 0, all = 0; for (float s = 12; s < 25; s += .13f) for (float u = -4; u < 4; u += .13f) { V2 p = la(s) + f0.Right * u; int st = ic.State((int)(p.X * 4), (int)(p.Z * 4)); all++; if (st < 128) { dull++; if (dull < 6) Console.WriteLine($"  dull ice at {u:0.00}: state {st}, {ic.Raw((int)(p.X * 4), (int)(p.Z * 4))}"); } } Check(dull == 0, $"one pass polishes the whole width: {dull} of {all} dull"); }
            Drive(g, Std(cast: Cast.Left), Line(60, 28.5f, 1.2f), 60, 9, 60); Pic(g, "outfit", 240, 100, 260, 160, 6);
        }
        Console.WriteLine(fails == 0 ? "all good" : fails + " failures"); return fails;
    }
    static void Paint(SnowField f)
    {
        Drive(f, Std(), Line(64, 0, 0), 150, 10, 60); Drive(f, Std(), Line(66.2f, 0, 0), 150, 10, 60); Drive(f, Std(cast: Cast.Left), Line(61.8f, 0, 0), 150, 10, 60);
        Drive(f, Std(), Snake(90, 40, 5, 40), 70, 10, 60); Drive(f, Std(), Line(105, 40, .5f), 45, 10, 60); { V2 e = Line(105, 40, .5f)(45); f.Sweep(Std(), e, .5f, e - V2.Dir(.5f) * .1f, .5f); } Drive(f, Std(cast: Cast.Both), Line(130, 45, -.3f), 50, 10, 60);
        Drive(f, Std(), s => new V2(112 + 7 * MathF.Cos(s / 7), 88 - 7 * MathF.Sin(s / 7)), 40, 10, 60);
    }

    // ---- pictures: low sun from the west, blue shadows, ground grey
    static void Pic(SnowField f, string name, int cx, int cy, int w, int h, int z = 4)
    {
        int W = w * z, H = h * z; var px = new byte[W * H * 3]; float D(float x, float y) => f.Depth(x, y); V2 sun = new V2(-.86f, .5f); float tan = .55f;
        System.Threading.Tasks.Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float wx = (cx + (x + .5f) / z) * .25f, wz = (cy + h - (y + .5f) / z) * .25f, e = .12f, d = D(wx, wz), nx = (D(wx - e, wz) - D(wx + e, wz)) / (2 * e), nz = (D(wx, wz - e) - D(wx, wz + e)) / (2 * e), il = 1 / MathF.Sqrt(nx * nx + nz * nz + 1); float lx = sun.X * .876f, lz = sun.Z * .876f, ly = .482f, li = MathF.Max(0, (nx * lx + nz * lz + ly) * il); float sh = 1; for (float t = .15f; t < 5; t += .12f) { float over = D(wx + sun.X * t, wz + sun.Z * t) - (d + t * tan); if (over > 0) { sh = MathF.Min(sh, 1 - Mth.Clamp01(over * 12)); if (sh <= 0) break; } }
                float ao = 0; for (int k = 0; k < 8; k++) { V2 q = V2.Dir(k * .785f); ao += MathF.Max(0, D(wx + q.X * .5f, wz + q.Z * .5f) - d) * .06f; } ao = MathF.Max(.35f, 1 - ao); li *= sh; int s = f.State((int)(wx * 4), (int)(wz * 4)); float gr = Mth.Smooth(.03f, .09f, d); float r = Mth.Lerp(.20f, .95f, gr), g = Mth.Lerp(.21f, .96f, gr), b = Mth.Lerp(.24f, 1f, gr); if (s >= 128) { b += .2f; g += .1f; }
                float sr = li * 1.25f + .33f * ao, sg = li * 1.12f + .42f * ao, sb = li * .92f + .60f * ao; int o = (y * W + x) * 3; px[o] = B(r * sr); px[o + 1] = B(g * sg); px[o + 2] = B(b * sb);
            }
        });
        Png(Path.Combine(dir, name + ".png"), W, H, px);
    }
    static byte B(float v) => (byte)Math.Clamp((int)(MathF.Pow(Mth.Clamp01(v * .72f), 1 / 1.8f) * 255), 0, 255);
    static void Png(string file, int w, int h, byte[] rgb)
    {
        using var o = File.Create(file); o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); void Part(string t, byte[] d) { var b = new byte[d.Length + 12]; b[0] = (byte)(d.Length >> 24); b[1] = (byte)(d.Length >> 16); b[2] = (byte)(d.Length >> 8); b[3] = (byte)d.Length; for (int i = 0; i < 4; i++) b[4 + i] = (byte)t[i]; d.CopyTo(b, 8); uint c = 0xFFFFFFFF; for (int i = 4; i < 8 + d.Length; i++) { c ^= b[i]; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; } c = ~c; int e = 8 + d.Length; b[e] = (byte)(c >> 24); b[e + 1] = (byte)(c >> 16); b[e + 2] = (byte)(c >> 8); b[e + 3] = (byte)c; o.Write(b); }
        Part("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0 }); var raw = new byte[(w * 3 + 1) * h]; for (int y = 0; y < h; y++) Buffer.BlockCopy(rgb, y * w * 3, raw, y * (w * 3 + 1) + 1, w * 3); using var ms = new MemoryStream(); using (var zs = new ZLibStream(ms, CompressionLevel.Fastest, true)) zs.Write(raw); Part("IDAT", ms.ToArray()); Part("IEND", Array.Empty<byte>());
    }
}
