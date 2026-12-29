using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Text; using TenFoot;
/// <summary>Checks the county and draws it. North is up.</summary>
static class Map
{
    static County C; static int bad; static void Bad(string s) { bad++; Console.WriteLine("  BAD " + s); }
    static int Main(string[] a)
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); C = County.Build(); long t0 = w.ElapsedMilliseconds; w.Restart(); var again = County.Build(); Console.WriteLine($"built in {t0} ms, again {w.ElapsedMilliseconds} ms"); for (int i = 0; i < C.Heights.Length; i += 97) if (C.Heights[i] != again.Heights[i]) { Bad("not the same twice"); break; }
        if (a.Length < 2) foreach (var (n, x, z, k) in new[] { ("village", 215f, 40f, 270f), ("lake", 420, 240, 400), ("pass", 110, 430, 350), ("city", 580, 610, 260), ("mountain", 270, 770, 390) }) Draw((a.Length > 0 ? a[0] : "map.png").Replace("map.png", n + ".png"), x, z, k); Check(); Draw(a.Length > 0 ? a[0] : "map.png", a.Length > 3 ? float.Parse(a[1]) : 0, a.Length > 3 ? float.Parse(a[2]) : 0, a.Length > 3 ? float.Parse(a[3]) : 1024); Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " problems"); return 0;
    }
    static string At(V2 p) => $"({p.X:0},{p.Z:0})";
    static void Check()
    {
        foreach (var (n, f) in new[] { ("Heights", C.Heights), ("Pack", C.Pack), ("Snow", C.Snow), ("Across", C.RoadAcross) }) { float lo = 1e9f, hi = -1e9f; foreach (float v in f) { if (float.IsNaN(v)) { Bad("NaN in " + n); break; } lo = MathF.Min(lo, v); hi = MathF.Max(hi, v); } Console.WriteLine($"{n} {lo:0.00}..{hi:0.00}"); }
        float all = 0; foreach (var r in C.Roads)
        {
            all += r.Length; float worst = 0, at = 0; bool ice = r.Name.Contains("Slip"); for (float s = 0; s + 6 < r.Length; s += 2) { V2 p = r.At(s), q = r.At(s + 6); float g = MathF.Abs(C.Ground(q.X, q.Z) + C.PackAt(q.X, q.Z) - C.Ground(p.X, p.Z) - C.PackAt(p.X, p.Z)) / (q - p).Len; if (g > worst) { worst = g; at = s; } }
            float tilt = 0, ta = 0; for (float s = 4; s < r.Length - 4; s += 2) { V2 p = r.At(s), d = r.Dir(s).Right * r.HalfWidth; float t = MathF.Abs(C.Ground(p.X + d.X, p.Z + d.Z) - C.Ground(p.X - d.X, p.Z - d.Z)) / (2 * r.HalfWidth); if (t > tilt) { tilt = t; ta = s; } }
            Console.WriteLine($"road {r.Id,2} {r.Name,-16} {r.Length,5:0} m  grade {worst:0.000} at {at:0} {At(r.At(at))}  tilt {tilt:0.00} at {ta:0} {At(r.At(ta))}"); if (worst > (ice ? .22f : r.Main ? .16f : .19f)) Bad($"{r.Name} too steep"); if (tilt > .13f) Bad($"{r.Name} leans");
        }
        Console.WriteLine($"roads {all:0} m, segments {C.Segments.Length}, sites {C.Sites.Length}, props {C.Props.Length}, solids {C.Solids.Length}, streams {C.Streams.Count}, slopes {C.Slopes.Length}, warm {C.Warm.Length}");
        foreach (var info in C.Regions) { float road = 0, area = 0, dig = 0, b = 0; foreach (int i in info.Segments) { var s = C.Segments[i]; if (s.RoadId < 0) area += s.Area; else road += s.Area; } foreach (int i in info.Sites) { dig += C.Sites[i].Area; b += C.Sites[i].Biscuits; } Console.WriteLine($"  {info.Name,-14} segments {info.Segments.Length,3} roads {road,6:0} m2 yards {area,6:0} m2 sites {info.Sites.Length,3} {dig,6:0} m2 biscuits {b}"); }
        // along Next
        var seen = new bool[C.Segments.Length]; var q2 = new Queue<int>(); q2.Enqueue(0); seen[0] = true; while (q2.Count > 0) foreach (int j in C.Segments[q2.Dequeue()].Next) if (!seen[j]) { seen[j] = true; q2.Enqueue(j); }
        foreach (var s in C.Segments) { if (!seen[s.Id]) Bad($"segment {s.Id} {s.Name} {At(s.Mid)} is on its own"); if (s.Area < 40) Bad($"segment {s.Id} {s.Name} {At(s.Mid)} area {s.Area:0}"); }
        // by driving: a 3 m wide truck on a 1 m grid
        const int N = 1024; var block = new bool[N * N]; void Stamp(float px, float pz, float hx, float hz, float yaw) { float sn = MathF.Sin(yaw), cs = MathF.Cos(yaw), r = hx + hz + 1; for (int z = (int)(pz - r); z <= pz + r; z++) for (int x = (int)(px - r); x <= px + r; x++) { if (x < 0 || z < 0 || x >= N || z >= N) continue; float dx = x + .5f - px, dz = z + .5f - pz, lx = MathF.Abs(dx * cs - dz * sn), lz = MathF.Abs(dx * sn + dz * cs); if (lx < hx && lz < hz) block[z * N + x] = true; } }
        foreach (var s in C.Solids) Stamp(s.Pos.X, s.Pos.Z, s.HX + 1.5f, s.HZ + 1.5f, s.Yaw); foreach (var p in C.Props) if (p.Blocks > 0) Stamp(p.Pos.X, p.Pos.Z, p.Blocks + 1.3f, p.Blocks + 1.3f, 0);
        var go = new bool[N * N]; var qz = new Queue<int>(); int st = (int)C.Start.Z * N + (int)C.Start.X; if (block[st]) Bad("start is inside something"); go[st] = true; qz.Enqueue(st); while (qz.Count > 0) { int i = qz.Dequeue(); int x = i % N, z = i / N; float h = C.Heights[z * (N + 1) + x] + C.Pack[z * (N + 1) + x]; foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int nx = x + dx, nz = z + dz; if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue; int k = nz * N + nx; if (go[k] || block[k]) continue; float h2 = C.Heights[nz * (N + 1) + nx] + C.Pack[nz * (N + 1) + nx]; if (MathF.Abs(h2 - h) > .55f) continue; go[k] = true; qz.Enqueue(k); } }
        Go = go; int nseg = C.Segments.Length; var tot = new int[nseg + 1 + C.Sites.Length]; var ok = new int[tot.Length]; for (int z = 0; z < N * 2; z++) for (int x = 0; x < N * 2; x++) { int o = C.Owner[z * N * 2 + x]; if (o == 0) continue; tot[o]++; bool hit = false; for (int dz = -1; dz <= 1 && !hit; dz++) for (int dx = -1; dx <= 1 && !hit; dx++) { int gx = Math.Clamp(x / 2 + dx, 0, N - 1), gz = Math.Clamp(z / 2 + dz, 0, N - 1); hit = go[gz * N + gx]; } if (hit) ok[o]++; }
        for (int i = 1; i < tot.Length; i++) { float r = tot[i] == 0 ? 0 : (float)ok[i] / tot[i]; if (r < (i <= nseg ? .93f : .82f)) { if (i <= nseg) Bad($"segment {C.Segments[i - 1].Name} {At(C.Segments[i - 1].Mid)} only {r:0%} can be driven"); else { var s = C.Sites[i - 1 - nseg]; Bad($"site {s.Key} {At(s.Pos)} only {r:0%} can be driven"); } } }
        // solids on roads
        foreach (var s in C.Solids) { float sn = MathF.Sin(s.Yaw), cs = MathF.Cos(s.Yaw); foreach (var r in C.Roads) { bool hit = false; foreach (var p in r.Pts) { float dx = p.X - s.Pos.X, dz = p.Z - s.Pos.Z; if (dx * dx + dz * dz > 900) continue; float ex = MathF.Max(0, MathF.Abs(dx * cs - dz * sn) - s.HX), ez = MathF.Max(0, MathF.Abs(dx * sn + dz * cs) - s.HZ); if (MathF.Sqrt(ex * ex + ez * ez) < r.HalfWidth + 1.15f) hit = true; } if (hit) Bad($"solid at {At(s.Pos)} size {s.HX:0.0}x{s.HZ:0.0} is on {r.Name}"); } }
        foreach (var p in C.Props) if (p.Blocks > 0) { int cx = (int)p.Pos.X, cz = (int)p.Pos.Z; if (cx < 0 || cz < 0 || cx > 1023 || cz > 1023) { Bad("prop off the map " + p.Model); continue; } int k = cz * N + cx; if (MathF.Abs(C.RoadAcross[k]) - p.Blocks < C.RoadHalf[k] + .5f) Bad($"{p.Model} {At(p.Pos)} on a road"); }
        // sites: how much of the footprint is theirs, and who sits on whom
        foreach (var s in C.Sites) { if (s.Area < 12 && s.Model != "station_gate") Bad($"site {s.Key} {At(s.Pos)} area {s.Area:0}"); float free = s.HX * s.HZ * 4; int lost = 0, n = 0; float sn = MathF.Sin(s.Yaw), cs = MathF.Cos(s.Yaw); for (float lx = -s.HX + .5f; lx < s.HX; lx++) for (float lz = -s.HZ + .5f; lz < s.HZ; lz++) { int o = C.OwnerAt(s.Pos.X + lx * cs + lz * sn, s.Pos.Z - lx * sn + lz * cs); n++; if (o > nseg && o != nseg + 1 + s.Id) lost++; else if (o != 0 && o <= nseg && C.Segments[o - 1].RoadId >= 0) lost++; } if (lost > n * .12f) Bad($"site {s.Key} {At(s.Pos)} loses {100 * lost / n}% of its footprint"); }
        for (int i = 0; i < C.Solids.Length; i++) for (int j = i + 1; j < C.Solids.Length; j++) { var p = C.Solids[i]; var q = C.Solids[j]; if (p.HX + p.HZ < 3 || q.HX + q.HZ < 3 || p.Pos.Equals(q.Pos)) continue; if ((p.Pos - q.Pos).Len < MathF.Min(p.HX, p.HZ) + MathF.Min(q.HX, q.HZ)) Bad($"solids overlap {At(p.Pos)} {At(q.Pos)}"); }
        var keys = new HashSet<string>(); foreach (var s in C.Sites) if (!keys.Add(s.Key)) Bad("key twice " + s.Key);
        foreach (var s in C.Sites) if (s.HX > 5) { float lo = 1e9f, hi = -1e9f; var (fx, fz) = County.Foot(s.Model); foreach (var (ux, uz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { float lx = fx * ux, lz = fz * uz, sn = MathF.Sin(s.Yaw), cs = MathF.Cos(s.Yaw), h = C.Ground(s.Pos.X + lx * cs + lz * sn, s.Pos.Z - lx * sn + lz * cs); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); } if (hi - lo > .8f) Bad($"site {s.Key} {At(s.Pos)} stands on a slope of {hi - lo:0.0} m"); }
        var kinds = new SortedDictionary<string, int>(); foreach (var p in C.Props) { kinds.TryGetValue(p.Model, out int n); kinds[p.Model] = n + 1; } Console.WriteLine("  " + string.Join(", ", System.Linq.Enumerable.Select(kinds, k => k.Key + " " + k.Value)));
        foreach (var s in C.Slopes) Console.WriteLine($"  slope {s.Name} drop {C.Ground(s.Top.X, s.Top.Z) - C.Ground(s.Bottom.X, s.Bottom.Z):0} m blocks {s.Blocks.Length}"); foreach (var s in C.Streams) Console.WriteLine($"  stream {At(s[0])} to {At(s[^1])} {s.Length} pts, falls {C.Ground(s[0].X, s[0].Z) - C.Ground(s[^1].X, s[^1].Z):0} m");
        Console.WriteLine($"start snow {C.BaseSnow(C.Start.X, C.Start.Z):0.00}, at 12 m {Sn(12)}, 30 m {Sn(30)}, 60 m {Sn(60)}, 100 m {Sn(100)}, 150 m {Sn(150)}, 200 m {Sn(200)}"); string Sn(float s) { V2 p = C.Roads[0].At(s); return $"{C.BaseSnow(p.X, p.Z):0.00}"; }
    }
    static bool[] Go;
    // ---- picture ----
    static int P; static byte[] img; static float ox, oz, sc;
    static void Px(int x, int y, byte r, byte g, byte b, float k = 1) { if (x < 0 || y < 0 || x >= P || y >= P) return; int i = (y * P + x) * 3; img[i] = (byte)(img[i] + (r - img[i]) * k); img[i + 1] = (byte)(img[i + 1] + (g - img[i + 1]) * k); img[i + 2] = (byte)(img[i + 2] + (b - img[i + 2]) * k); }
    static (int, int) To(V2 p) => ((int)((p.X - ox) * sc), P - 1 - (int)((p.Z - oz) * sc));
    static void Box(V2 p, float hx, float hz, float yaw, byte r, byte g, byte b, float k = 1, bool edge = false) { float sn = MathF.Sin(yaw), cs = MathF.Cos(yaw), R = hx + hz + 1; var (x0, y1) = To(p - new V2(R, R)); var (x1, y0) = To(p + new V2(R, R)); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = x / sc + ox - p.X, dz = (P - 1 - y) / sc + oz - p.Z, lx = MathF.Abs(dx * cs - dz * sn) - hx, lz = MathF.Abs(dx * sn + dz * cs) - hz; float d = MathF.Max(lx, lz); if (d < 0 && (!edge || d > -1.2f / sc * 1.4f)) Px(x, y, r, g, b, k); } }
    static void Disc(V2 p, float rad, byte r, byte g, byte b, float k = 1) { var (cx, cy) = To(p); int R = Math.Max(1, (int)(rad * sc)); for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) if (x * x + y * y <= R * R) Px(cx + x, cy + y, r, g, b, k); }
    static void Line(V2 a, V2 b, byte r, byte g, byte bl, float k = 1) { float l = (b - a).Len * sc; for (int i = 0; i <= l; i++) { var (x, y) = To(V2.Lerp(a, b, i / MathF.Max(1, l))); Px(x, y, r, g, bl, k); Px(x + 1, y, r, g, bl, k); } }
    static void Draw(string file, float x0, float z0, float size)
    {
        P = 1600; img = new byte[P * P * 3]; ox = x0; oz = z0; sc = P / size; var rnd = new Random(4); int ns = C.Segments.Length; var col = new (byte, byte, byte)[ns + 1]; for (int i = 0; i <= ns; i++) { float h = i * .381966f % 1 * 6; float f(float n) { float k = (n + h) % 6; return 1 - .55f * MathF.Max(0, MathF.Min(MathF.Min(k, 4 - k), 1)); } col[i] = ((byte)(f(5) * 235), (byte)(f(3) * 235), (byte)(f(1) * 235)); }
        for (int y = 0; y < P; y++) for (int x = 0; x < P; x++)
        {
            float wx = Mth.Clamp(x / sc + ox, 1, 1022), wz = Mth.Clamp((P - 1 - y) / sc + oz, 1, 1022), h = C.Ground(wx, wz), gx = C.Ground(wx + 1, wz) - h, gz = C.Ground(wx, wz + 1) - h, l = (1 + gx * .75f - gz * .75f) / MathF.Sqrt((1 + gx * gx + gz * gz) * 2.1f); l = Mth.Clamp(l * 1.25f, .1f, 1.15f); float t = h / 210, r = 200 + 40 * t, g = 212 + 28 * t, b = 226 + 20 * t; if ((int)(h / 10) != (int)((h + gx / sc + gz / sc) / 10)) l *= .8f; float sd = C.BaseSnow(wx, wz); r -= Mth.Clamp(sd - 1, 0, 3) * 26; g -= Mth.Clamp(sd - 1, 0, 3) * 14; float pk = C.PackAt(wx, wz); if (pk > .3f) { r -= 18; g -= 24; }
            if (C.SurfaceAt(wx, wz) == Surf.Rock) { r *= .8f; g *= .76f; b *= .72f; }
            int i = (y * P + x) * 3; int o = C.OwnerAt(wx, wz); if (o > 0 && o <= ns) { var q = col[o]; float k = .62f; r += (q.Item1 - r) * k; g += (q.Item2 - g) * k; b += (q.Item3 - b) * k; } else if (o > ns) { r += (250 - r) * .55f; g += (190 - g) * .55f; b += (90 - b) * .55f; }
            img[i] = (byte)Mth.Clamp(r * l, 0, 255); img[i + 1] = (byte)Mth.Clamp(g * l, 0, 255); img[i + 2] = (byte)Mth.Clamp(b * l, 0, 255);
        }
        foreach (var s in C.Streams) for (int i = 1; i < s.Length; i++) Line(s[i - 1], s[i], 60, 120, 220);
        foreach (var p in C.Props) { bool tree = p.Model.StartsWith("pine") || p.Model is "oak" or "birch" or "apple"; if (tree) Disc(p.Pos, 2.1f * p.Scale, 40, 84, 62, .8f); else if (p.Model.Contains("lamp")) Disc(p.Pos, .8f, 250, 170, 30); else if (p.Model is "telegraph_pole" or "cross_marker") Disc(p.Pos, .6f, 200, 40, 40); else if (p.Model.StartsWith("block") || p.Model is "viaduct_arch" or "chimney") { var (fx, fz) = County.Foot(p.Model); Box(p.Pos, fx * p.Scale, fz * p.Scale, p.Yaw, 120, 90, 110); } else if (p.Model is "hedge" or "wall_stone") Box(p.Pos, 2, .4f, p.Yaw, 90, 80, 60); else Disc(p.Pos, 1, 90, 80, 90); }
        foreach (var s in C.Solids) if (s.HX + s.HZ > 2.6f) Box(s.Pos, s.HX, s.HZ, s.Yaw, 70, 50, 50, .85f, true);
        foreach (var s in C.Sites) { var (fx, fz) = County.Foot(s.Model); Box(s.Pos, fx * s.Scale, fz * s.Scale, s.Yaw, s.NeedsThaw ? (byte)110 : (byte)190, 60, s.NeedsThaw ? (byte)190 : (byte)50); Disc(s.Pos + V2.Dir(s.Yaw) * (fz * s.Scale), .8f, 255, 255, 120); }
        foreach (var s in C.Slopes) { Line(s.Top, s.Bottom, 230, 20, 20); Disc(s.Trigger, 2, 230, 20, 20); Disc(s.Bottom, s.Width * .5f, 230, 60, 60, .2f); }
        foreach (var s in C.Warm) Disc(s.Pos, s.Radius, 255, 120, 20, .12f); Disc(C.Start, 1.5f, 255, 255, 255); Line(C.Start, C.Start + V2.Dir(C.StartYaw) * 12, 255, 255, 255);
        Disc(C.Machine, 1.5f, 255, 0, 255);
        // labels are left to the caption tool: it reads this
        using (var f = new StreamWriter(file + ".txt")) { foreach (var s in C.Sites) { var (x, y) = To(s.Pos); f.WriteLine($"{x} {y} {s.Key}"); } foreach (var s in C.Segments) { var (x, y) = To(s.Mid); f.WriteLine($"{x} {y} #{s.Id}"); } }
        Png(file, P, P, img); Console.WriteLine("drew " + file);
    }
    static void Png(string file, int w, int h, byte[] rgb)
    {
        using var f = File.Create(file); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); void Chunk(string t, byte[] d) { var b = new byte[d.Length + 4]; Encoding.ASCII.GetBytes(t).CopyTo(b, 0); d.CopyTo(b, 4); uint c = 0xffffffff; foreach (byte x in b) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1; } c ^= 0xffffffff; f.Write(BE((uint)d.Length)); f.Write(b); f.Write(BE(c)); }
        static byte[] BE(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; var hd = new byte[13]; BE((uint)w).CopyTo(hd, 0); BE((uint)h).CopyTo(hd, 4); hd[8] = 8; hd[9] = 2; Chunk("IHDR", hd);
        var raw = new byte[(w * 3 + 1) * h]; for (int y = 0; y < h; y++) Buffer.BlockCopy(rgb, y * w * 3, raw, y * (w * 3 + 1) + 1, w * 3); using var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw); Chunk("IDAT", ms.ToArray()); Chunk("IEND", Array.Empty<byte>());
    }
}
