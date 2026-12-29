using System;
using System.Collections.Generic;

namespace TenFoot
{
    // The ground itself: heights, roads cut into it, who owns which half metre, and how deep it all is. What stands on it is in County.Places.cs and County.Props.cs.
    public sealed partial class County
    {
        const int W = Size + 1;
        public static County Build() { var c = new County(); new Maker(c).Run(); return c; }

        sealed class RoadPlan { public string Name, Edge; public Region Reg; public float HW; public Surf S; public bool Main; public float[] P; public int Stride; public V2[] Pts; public float[] Len, H; public Region[] R; public int Id; }
        sealed class AreaPlan { public string Name; public Region Reg; public float X, Z, HX, HZ, Yaw; public bool Oval, Ice; public Surf S; public float Y = float.NaN; /* the way in from the road, if they do not touch */ public (float x, float z, float hx, float hz, float yaw) Gate; }

        /// <summary>Everything that is only needed while building.</summary>
        sealed partial class Maker
        {
            readonly County c; readonly List<RoadPlan> roads = new(); readonly List<AreaPlan> areas = new(); readonly List<Site> sites = new(); readonly List<Prop> props = new(); readonly List<Solid> solids = new(); readonly List<WarmSpot> warm = new(); readonly List<(float x, float z, float y, float w)> anchors = new();
            float[] H, natural; byte[] keep; RoadPlan main;
            const float D2R = MathF.PI / 180;
            public Maker(County county) { c = county; }

            public void Run()
            {
                c.LakeCentre = new V2(600, 380); c.LakeRX = 90; c.LakeRZ = 58; c.LakeY = 14; c.Isle = new V2(581, 377); c.IsleR = 7;
                PlanRoads(); foreach (var r in roads) Trace(r); main = roads[0];
                Terrain(); foreach (var r in roads) Profile(r);
                PlanAreas(); PlanSites(); PlaceSolids();
                Pads(); Carve(); Footings(); Lake(); Talus(); Portal(); Island(); City(); SpringDip();
                Paint(); Regions(); Segments(); Drifts();
                PlanProps(); Finish();
            }

            // ---- roads ----
            RoadPlan Road(string name, Region reg, float hw, Surf s, string edge, params float[] p) { var r = new RoadPlan { Name = name, Reg = reg, HW = hw, S = s, Edge = edge, P = p, Stride = 2, Id = roads.Count }; roads.Add(r); return r; }
            static void Trace(RoadPlan r)
            {
                int st = r.Stride, n = r.P.Length / st; V2 P(int i) => i < 0 ? P(0) * 2 - P(1) : i >= n ? P(n - 1) * 2 - P(n - 2) : new V2(r.P[i * st], r.P[i * st + 1]);
                var fine = new List<V2>(); var at = new List<float>();
                for (int i = 0; i < n - 1; i++)
                {
                    V2 a = P(i - 1), b = P(i), d = P(i + 1), e = P(i + 2); float t1 = MathF.Sqrt((b - a).Len) + 1e-3f, t2 = t1 + MathF.Sqrt((d - b).Len) + 1e-3f, t3 = t2 + MathF.Sqrt((e - d).Len) + 1e-3f; int m = Math.Max(4, (int)((d - b).Len / 1.5f));
                    for (int k = 0; k < m; k++)
                    {
                        float t = t1 + (t2 - t1) * k / m; V2 A1 = V2.Lerp(a, b, t / t1), A2 = V2.Lerp(b, d, (t - t1) / (t2 - t1)), A3 = V2.Lerp(d, e, (t - t2) / (t3 - t2)), B1 = V2.Lerp(A1, A2, t / t2), B2 = V2.Lerp(A2, A3, (t - t1) / (t3 - t1));
                        fine.Add(V2.Lerp(B1, B2, (t - t1) / (t2 - t1))); at.Add(i + (float)k / m);
                    }
                }
                fine.Add(P(n - 1)); at.Add(n - 1);
                float total = 0; for (int i = 1; i < fine.Count; i++) total += (fine[i] - fine[i - 1]).Len;
                int count = Math.Max(2, (int)MathF.Round(total / 2)); float step = total / count; var pts = new V2[count + 1]; var ctl = new float[count + 1]; pts[0] = fine[0]; float run = 0; int o = 1;
                for (int i = 1; i < fine.Count; i++)
                {
                    float l = (fine[i] - fine[i - 1]).Len; while (o < count && run + l >= o * step) { float k = (o * step - run) / MathF.Max(1e-6f, l); pts[o] = V2.Lerp(fine[i - 1], fine[i], k); ctl[o] = Mth.Lerp(at[i - 1], at[i], k); o++; }
                    run += l;
                }
                for (; o <= count; o++) { pts[o] = fine[fine.Count - 1]; ctl[o] = n - 1; }
                r.Pts = pts; r.Len = new float[count + 1]; for (int i = 1; i <= count; i++) r.Len[i] = r.Len[i - 1] + (pts[i] - pts[i - 1]).Len;
                r.R = new Region[count + 1]; for (int i = 0; i <= count; i++) r.R[i] = st == 4 ? (Region)(int)r.P[Math.Min(n - 1, (int)(ctl[i] + .5f)) * st + 3] : r.Reg;
                if (st != 4) return;
                r.H = new float[count + 1]; for (int i = 0; i <= count; i++) { int k = Math.Min(n - 2, (int)ctl[i]); r.H[i] = Mth.Lerp(r.P[k * st + 2], r.P[(k + 1) * st + 2], ctl[i] - k); }
                // grade evened out between the levels that were asked for
                var known = new List<int> { 0 }; for (int k = 1; k < n; k++) for (int i = known[known.Count - 1]; i <= count; i++) if (ctl[i] >= k - .001f || i == count) { known.Add(i); break; }
                for (int k = 0; k + 1 < known.Count; k++) { int a = known[k], b = known[k + 1]; float ya = r.P[k * st + 2], yb = r.P[(k + 1) * st + 2]; for (int i = a; i <= b; i++) r.H[i] = b == a ? yb : Mth.Lerp(ya, yb, (r.Len[i] - r.Len[a]) / MathF.Max(.01f, r.Len[b] - r.Len[a])); }
                Smooth(r.H, 70);
            }
            static void Smooth(float[] h, int times) { for (int k = 0; k < times; k++) { float p = h[0]; for (int i = 1; i < h.Length - 1; i++) { float q = h[i]; h[i] = .25f * p + .5f * q + .25f * h[i + 1]; p = q; } } }
            /// <summary>Nearest traced road that already has its levels.</summary>
            bool Near(V2 p, float within, RoadPlan not, out RoadPlan road, out int at)
            {
                road = null; at = 0; float best = within * within; foreach (var r in roads) { if (r == not || r.H == null) continue; for (int i = 0; i < r.Pts.Length; i++) { float d = (r.Pts[i] - p).Len2; if (d < best) { best = d; road = r; at = i; } } }
                return road != null;
            }
            void Profile(RoadPlan r)
            {
                if (r.H != null) return; int n = r.Pts.Length; var h = new float[n]; for (int i = 0; i < n; i++) h[i] = Bi(H, r.Pts[i].X, r.Pts[i].Z);
                bool pa = false, pb = false; if (Near(r.Pts[0], 9, r, out var a, out int ai)) { pa = true; h[0] = a.H[ai]; for (int i = 1; i < n && r.Len[i] < a.HW + 1.5f; i++) h[i] = h[0]; }
                if (Near(r.Pts[n - 1], 9, r, out var b, out int bi)) { pb = true; h[n - 1] = b.H[bi]; for (int i = n - 2; i > 0 && r.Len[n - 1] - r.Len[i] < b.HW + 1.5f; i--) h[i] = h[n - 1]; }
                if (r.Edge == "slip") for (int i = 0; i < n; i++) h[i] = Mth.Lerp(h[0], c.LakeY, Mth.Clamp01((r.Len[i] - 3) / (r.Len[n - 1] - 9)));
                Smooth(h, r.Edge == "slip" ? 6 : 90); const float g = .13f;
                if (r.Edge != "slip") for (int k = 0; k < 6; k++) { if (pa || !pb) for (int i = 1; i < (pb ? n - 1 : n); i++) { float d = g * (r.Len[i] - r.Len[i - 1]); h[i] = Mth.Clamp(h[i], h[i - 1] - d, h[i - 1] + d); } if (pb) for (int i = n - 2; i >= (pa ? 1 : 0); i--) { float d = g * (r.Len[i + 1] - r.Len[i]); h[i] = Mth.Clamp(h[i], h[i + 1] - d, h[i + 1] + d); } }
                Smooth(h, 8); r.H = h;
            }

            // ---- terrain ----
            void Anchor(float x, float z, float y, float w = 1) => anchors.Add((x, z, y, w));
            static float CityEdge(float x, float z) { float dx = MathF.Max(0, MathF.Abs(x - 707) - 88), dz = MathF.Max(0, MathF.Abs(z - 728) - 74); return MathF.Sqrt(dx * dx + dz * dz); }
            void Terrain()
            {
                PlanAnchors(); foreach (var r in roads) if (r.Main) for (int i = 0; i < r.Pts.Length; i += 9) Anchor(r.Pts[i].X, r.Pts[i].Z, r.H[i], 1.2f);
                const int st = 16, n = Size / st + 1; var g = new float[(n + 2) * (n + 2)]; int gw = n + 2;
                for (int j = 0; j < gw; j++) for (int i = 0; i < gw; i++)
                {
                    float x = (i - 1) * st, z = (j - 1) * st, sw = 0, sh = 0; foreach (var a in anchors) { float dx = a.x - x, dz = a.z - z, d = dx * dx + dz * dz + 90, w = a.w / (d * d); sw += w; sh += w * a.y; }
                    float y = sh / sw, e = MathF.Min(MathF.Min(x * .92f, Size - x), z * 1.2f), en = Size - z;
                    // the county ends in hills, so nobody sees the edge of it
                    float rim = 1 - Mth.Smooth(8, 135, e), top = 1 - Mth.Smooth(4, 78, en); top *= Mth.Lerp(.12f, 1, Mth.Smooth(45, 125, MathF.Abs(x - 478))); y += rim * (38 + 46 * Noise.Fbm(x * .011f, z * .011f, 2, 5)) + top * (22 + 46 * Noise.Fbm(x * .013f, 3, 2, 9)); g[j * gw + i] = y;
                }
                H = new float[W * W]; Spline(g, gw, st, H);
                // hillocks and crags, coarse grid then smoothed in between
                const int s2 = 4; int m = Size / s2 + 1, mw = m + 2; var f = new float[mw * mw];
                for (int j = 0; j < mw; j++) for (int i = 0; i < mw; i++)
                {
                    float x = (i - 1) * s2, z = (j - 1) * s2, y = H[Math.Clamp((int)z, 0, Size) * W + Math.Clamp((int)x, 0, Size)], hi = Mth.Smooth(35, 130, y), n1 = Noise.Fbm(x * .017f, z * .017f, 3, 21) - .5f;
                    float rough = 0; if (hi > .02f) { float q = Noise.Fbm(x * .021f, z * .021f, 3, 40); rough = 1 - MathF.Abs(q * 2 - 1); rough = (rough * rough - .6f) * 15 * hi; }
                    f[j * mw + i] = (n1 * (5 + 14 * hi) + rough) * Mth.Smooth(20, 84, CityEdge(x, z));
                }
                var det = new float[W * W]; Spline(f, mw, s2, det); for (int i = 0; i < H.Length; i++) H[i] += det[i];
                for (int z = 540; z < 912; z++) for (int x = 520; x < 896; x++) { float d = CityEdge(x, z); if (d > 96) continue; int i = z * W + x; float bowl = 60 + 9 * Mth.Smooth(4, 70, d); H[i] = Mth.Lerp(bowl, H[i], Mth.Smooth(62, 96, d)); }
                c.Heights = H;
            }
            /// <summary>A coarse grid (with one spare row all round) spread smoothly over the metre grid: cubic B-spline.</summary>
            static void Spline(float[] g, int gw, int st, float[] o)
            {
                var wt = new float[st * 4]; for (int k = 0; k < st; k++) { float t = (float)k / st, u = 1 - t; wt[k * 4] = u * u * u / 6; wt[k * 4 + 1] = (3 * t * t * t - 6 * t * t + 4) / 6; wt[k * 4 + 2] = (-3 * t * t * t + 3 * t * t + 3 * t + 1) / 6; wt[k * 4 + 3] = t * t * t / 6; }
                var row = new float[gw * W]; for (int j = 0; j < gw; j++) for (int x = 0; x < W; x++) { int i = x / st, k = (x - i * st) * 4, a = j * gw + i, l = j * gw + gw - 1; row[j * W + x] = g[a] * wt[k] + g[a + 1] * wt[k + 1] + g[a + 2] * wt[k + 2] + g[Math.Min(a + 3, l)] * wt[k + 3]; }
                for (int z = 0; z < W; z++) { int j = z / st, k = (z - j * st) * 4; int a = j * W, b = a + W, d = b + W, e = Math.Min(j + 3, gw - 1) * W, q = z * W; float w0 = wt[k], w1 = wt[k + 1], w2 = wt[k + 2], w3 = wt[k + 3]; for (int x = 0; x < W; x++) o[q + x] = row[a + x] * w0 + row[b + x] * w1 + row[d + x] * w2 + row[e + x] * w3; }
            }
            static void Turn(float yaw, out float s, out float k) { s = MathF.Sin(yaw); k = MathF.Cos(yaw); }
            void Flat(float px, float pz, float hx, float hz, float yaw, float y, float soft, bool oval = false)
            {
                Turn(yaw, out float s, out float k); float r = MathF.Sqrt(hx * hx + hz * hz) + soft; int x0 = Math.Max(0, (int)(px - r)), x1 = Math.Min(Size, (int)(px + r) + 1), z0 = Math.Max(0, (int)(pz - r)), z1 = Math.Min(Size, (int)(pz + r) + 1);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    float dx = x - px, dz = z - pz, lx = dx * k - dz * s, lz = dx * s + dz * k, d; if (oval) { float q = MathF.Sqrt(lx * lx / (hx * hx) + lz * lz / (hz * hz)); d = (q - 1) * MathF.Min(hx, hz); } else { float ex = MathF.Max(0, MathF.Abs(lx) - hx), ez = MathF.Max(0, MathF.Abs(lz) - hz); d = MathF.Sqrt(ex * ex + ez * ez); }
                    if (d >= soft) continue; int i = z * W + x; H[i] = Mth.Lerp(y, H[i], Mth.Smooth(0, soft, d));
                }
            }
            float PadLevel(V2 p, float give) { float g = Bi(H, p.X, p.Z); if (!Near(p, 70, null, out var r, out int i)) return g; float y = r.H[i], d = (r.Pts[i] - p).Len - r.HW; return y + Mth.Clamp(g - y, -give - d * .06f, give + d * .06f); }
            void Pads()
            {
                natural = H; var level = new List<float>(); foreach (var a in areas) level.Add(a.Ice ? c.LakeY : float.IsNaN(a.Y) ? PadLevel(new V2(a.X, a.Z), .25f) : a.Y); var sl = new List<float>(); foreach (var s in sites) sl.Add(PadLevel(s.Pos, .7f));
                for (int i = 0; i < areas.Count; i++) if (!areas[i].Ice) { var a = areas[i]; Flat(a.X, a.Z, a.HX + 1, a.HZ + 1, a.Yaw, level[i], 11, a.Oval); }
                for (int i = 0; i < sites.Count; i++) { var s = sites[i]; if (OnLake(s.Pos)) continue; float y = sl[i]; for (int k = 0; k < areas.Count; k++) if (!areas[k].Ice && Inside(areas[k], s.Pos)) y = level[k]; if (s.Model == "tunnel_portal") y = Halt; bool small = s.HX < 4.5f; Flat(s.Pos.X, s.Pos.Z, small ? s.HX * .6f : s.HX - 1, small ? s.HZ * .6f : s.HZ - 1, s.Yaw, y, small ? 4 : 9); }
                Flat(314, 710, 8, 14, 0, Halt, 7); // the line runs level into the hill
            }
            bool OnLake(V2 p, float k = 1) { float dx = (p.X - c.LakeCentre.X) / c.LakeRX, dz = (p.Z - c.LakeCentre.Z) / c.LakeRZ; return dx * dx + dz * dz < k; }
            static bool Inside(AreaPlan a, V2 p) { Turn(a.Yaw, out float s, out float k); float dx = p.X - a.X, dz = p.Z - a.Z, lx = (dx * k - dz * s) / a.HX, lz = (dx * s + dz * k) / a.HZ; return a.Oval ? lx * lx + lz * lz < 1 : MathF.Abs(lx) < 1 && MathF.Abs(lz) < 1; }
            void Carve()
            {
                var aw = new float[W * W]; var ah = new float[W * W]; near = new float[W * W]; Array.Fill(near, 99f); const float verge = 1.3f, soft = 11;
                foreach (var r in roads)
                {
                    float R = r.HW + verge + soft; for (int i = 0; i + 1 < r.Pts.Length; i += 2)
                    {
                        int e = Math.Min(i + 2, r.Pts.Length - 1); V2 a = r.Pts[i], b = r.Pts[e]; float ya = r.H[i], yb = r.H[e], vx = b.X - a.X, vz = b.Z - a.Z, inv = 1 / MathF.Max(1e-4f, vx * vx + vz * vz);
                        int x0 = Math.Max(0, (int)(MathF.Min(a.X, b.X) - R)), x1 = Math.Min(Size, (int)(MathF.Max(a.X, b.X) + R) + 1), z0 = Math.Max(0, (int)(MathF.Min(a.Z, b.Z) - R)), z1 = Math.Min(Size, (int)(MathF.Max(a.Z, b.Z) + R) + 1);
                        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                        {
                            float px = x - a.X, pz = z - a.Z, t = (px * vx + pz * vz) * inv; t = t < 0 ? 0 : t > 1 ? 1 : t; float dx = px - vx * t, dz = pz - vz * t, d2 = dx * dx + dz * dz; if (d2 > R * R) continue; int k = z * W + x; float w = 1 / (d2 + 1.5f); w *= w; aw[k] += w; ah[k] += w * (ya + (yb - ya) * t); float d = MathF.Sqrt(d2) - r.HW - verge; if (d < near[k]) near[k] = d;
                        }
                    }
                }
                for (int i = 0; i < H.Length; i++) if (near[i] < soft) { float y = ah[i] / aw[i]; H[i] = near[i] <= 0 ? y : Mth.Lerp(y, H[i], Mth.Smooth(0, soft, near[i])); }
            }
            float[] near;
            /// <summary>Buildings get a level floor after the roads have been cut.</summary>
            void Footings()
            {
                foreach (var s in sites)
                {
                    var (fx, fz) = Foot(s.Model); fx *= s.Scale; fz *= s.Scale; if (fx + fz < 2.6f || OnLake(s.Pos) || s.Kind == SiteKind.Spring || s.Model == "tunnel_portal") continue; V2 front = s.Pos + V2.Dir(s.Yaw) * (fz + 1.5f); float y = .35f * Bi(H, s.Pos.X, s.Pos.Z) + .65f * Bi(H, front.X, front.Z); float hx = fx + .8f, hz = fz + .8f, soft = fx + fz < 4 ? 3 : 5, R = MathF.Sqrt(hx * hx + hz * hz) + soft; Turn(s.Yaw, out float sn, out float cs);
                    for (int z = Math.Max(0, (int)(s.Pos.Z - R)); z <= Math.Min(Size, s.Pos.Z + R); z++) for (int x = Math.Max(0, (int)(s.Pos.X - R)); x <= Math.Min(Size, s.Pos.X + R); x++)
                    { float dx = x - s.Pos.X, dz = z - s.Pos.Z, ex = MathF.Max(0, MathF.Abs(dx * cs - dz * sn) - hx), ez = MathF.Max(0, MathF.Abs(dx * sn + dz * cs) - hz), d = MathF.Sqrt(ex * ex + ez * ez); if (d >= soft) continue; int i = z * W + x; H[i] = Mth.Lerp(H[i], y, (1 - Mth.Smooth(0, soft, d)) * Mth.Smooth(-.2f, 2.5f, near[i])); }
                }
            }
            void Lake()
            {
                V2 m = c.LakeCentre; for (int z = (int)(m.Z - c.LakeRZ - 26); z < m.Z + c.LakeRZ + 26; z++) for (int x = (int)(m.X - c.LakeRX - 26); x < m.X + c.LakeRX + 26; x++)
                {
                    float dx = (x - m.X) / c.LakeRX, dz = (z - m.Z) / c.LakeRZ, q = MathF.Sqrt(dx * dx + dz * dz); int i = z * W + x; float d = (q - 1) * 68; if (d <= .6f) H[i] = c.LakeY; else if (d < 18) H[i] = Mth.Lerp(c.LakeY, MathF.Max(H[i], c.LakeY + .25f), Mth.Smooth(.6f, 18, d));
                }
            }
            /// <summary>No cutting stands up like a wall: earth lies back from every road and yard at a slope snow can rest on, with ledges in it. Between two roads one above the other it is as steep as it has to be.</summary>
            void Talus()
            {
                const float K = .74f, KD = K * 1.4142f, Far = 1e6f; int n = W * W; var E = new float[n]; var F = new float[n]; var lo = new float[n]; var hi = new float[n]; var still = new bool[n]; Array.Fill(E, Far); Array.Fill(F, -Far);
                for (int i = 0; i < n; i++) if (near[i] <= .4f) Seed(i);
                foreach (var a in areas) if (!a.Ice) Raster(a.X, a.Z, a.HX + 1, a.HZ + 1, a.Yaw, a.Oval, 1, (i, x, z) => Seed(z * W + x)); foreach (var s in sites) { var (fx, fz) = Foot(s.Model); if (fx + fz > 2.6f && !OnLake(s.Pos)) Raster(s.Pos.X, s.Pos.Z, fx + 1.5f, fz + 1.5f, s.Yaw, false, 1, (i, x, z) => Seed(z * W + x)); }
                Raster(314, 710, 8.5f, 14, 0, false, 1, (i, x, z) => Seed(z * W + x));
                void Seed(int i) { still[i] = true; E[i] = F[i] = lo[i] = hi[i] = H[i]; }
                void Step(int i, int j, float d) { if (still[i]) return; float e = E[j] + d; if (e < E[i]) { E[i] = e; lo[i] = lo[j]; } e = F[j] - d; if (e > F[i]) { F[i] = e; hi[i] = hi[j]; } }
                for (int z = 1; z < W - 1; z++) for (int x = 1; x < W - 1; x++) { int i = z * W + x; Step(i, i - 1, K); Step(i, i - W, K); Step(i, i - W - 1, KD); Step(i, i - W + 1, KD); }
                for (int z = W - 2; z > 0; z--) for (int x = W - 2; x > 0; x--) { int i = z * W + x; Step(i, i + 1, K); Step(i, i + W, K); Step(i, i + W + 1, KD); Step(i, i + W - 1, KD); }
                for (int z = 1; z < W - 1; z++) for (int x = 1; x < W - 1; x++)
                {
                    int i = z * W + x; if (still[i] || E[i] > Far / 2 || OnLake(new V2(x, z), 1.3f)) continue; float up = E[i] - lo[i], down = hi[i] - F[i], y = H[i], ledge = (Noise.Fbm(x * .045f, z * .045f, 2, 97) - .5f) * MathF.Min(9, up * .55f);
                    if (E[i] < F[i]) { float t = up / MathF.Max(.01f, up + down); t = t * t * (3 - 2 * t) * .4f + t * .6f; H[i] = Mth.Lerp(lo[i], hi[i], t); }
                    else { float top = MathF.Max(F[i], E[i] + ledge), over = y - top; if (over > 0) H[i] = top + 10 * (1 - MathF.Exp(-over / 40)) * Mth.Smooth(2, 26, up); else if (y < F[i]) H[i] = F[i]; }
                }
                for (int x = 0; x < W; x++) { H[x] = H[x + W]; H[(W - 1) * W + x] = H[(W - 2) * W + x]; } for (int z = 0; z < W; z++) { H[z * W] = H[z * W + 1]; H[z * W + W - 1] = H[z * W + W - 2]; }
            }
            /// <summary>The hill the tunnel goes into, right up to the stones round the hole.</summary>
            void Portal()
            {
                var s = Find("tunnel"); if (s.Model != "tunnel_portal") return; Turn(s.Yaw, out float sn, out float cs); float y0 = Bi(H, s.Pos.X, s.Pos.Z); for (int z = (int)s.Pos.Z - 60; z < s.Pos.Z + 60; z++) for (int x = (int)s.Pos.X - 70; x < s.Pos.X + 20; x++)
                { float dx = x - s.Pos.X, dz = z - s.Pos.Z, lx = MathF.Abs(dx * cs - dz * sn), lz = dx * sn + dz * cs; int i = z * W + x; if (near[i] < 3) continue; float back = 1 - Mth.Smooth(-2.2f, .2f, lz), k = back * (1 - Mth.Smooth(11, 30, lx)) * (1 - Mth.Smooth(24, 58, -lz)); if (k > 0) H[i] = MathF.Max(H[i], Mth.Lerp(y0, y0 + 9.2f + MathF.Min(6, -lz * .22f), k)); }
            }
            /// <summary>Spoon Mere has one island, with four trees and an opinion of itself.</summary>
            void Island() { V2 o = c.Isle; for (int z = (int)o.Z - 11; z <= o.Z + 11; z++) for (int x = (int)o.X - 11; x <= o.X + 11; x++) { V2 q = new(x - o.X, z - o.Z); float r = q.Len / (c.IsleR * (1 + .22f * MathF.Sin(MathF.Atan2(q.X, q.Z) * 3 + 1))); if (r < 1.15f) H[z * W + x] = c.LakeY - .1f + 1.9f * (1 - Mth.Smooth(.1f, 1.15f, r)); } }
            void City()
            {
                c.Pack = new float[W * W]; for (int z = 550; z < 906; z++) for (int x = 530; x < 890; x++)
                {
                    float d = CityEdge(x, z); if (d > 86) continue; int i = z * W + x; float top = 69.15f + (Noise.Value(x * .03f, z * .03f, 77) - .5f) * .7f * (1 - Mth.Smooth(10, 60, d)); c.Pack[i] = MathF.Max(0, top - H[i]) * (1 - Mth.Smooth(64, 79, d));
                }
            }
            void SpringDip() { if (c.SpringR <= 0) return; float y = Bi(H, c.Spring.X, c.Spring.Z); c.SpringY = y - .3f; int R = (int)c.SpringR + 2; for (int z = (int)c.Spring.Z - R; z <= c.Spring.Z + R; z++) for (int x = (int)c.Spring.X - R; x <= c.Spring.X + R; x++) { float d = (new V2(x, z) - c.Spring).Len; H[z * W + x] = Mth.Lerp(y - 1.1f, H[z * W + x], Mth.Smooth(c.SpringR * .55f, c.SpringR, d)); } }

            // ---- what the ground is made of, and who it belongs to ----
            void Paint()
            {
                int n = Size * Size; c.Surface = new byte[n]; c.RoadAcross = new float[n]; c.RoadAlong = new float[n]; c.RoadHalf = new float[n]; var best = new float[n]; Array.Fill(best, 99f); Array.Fill(c.RoadAcross, 99f); Array.Fill(c.RoadHalf, 3.5f);
                for (int z = 0; z < Size; z++) for (int x = 0; x < Size; x++)
                {
                    int i = z * W + x; float gx = H[i + 1] - H[i], gz = H[i + W] - H[i], s2 = gx * gx + gz * gz; float y = H[i]; c.Surface[z * Size + x] = (byte)(s2 > (y > 90 ? .42f : .75f) ? Surf.Rock : Surf.Grass);
                }
                for (int z = 640; z < 816; z++) for (int x = 606; x < 808; x++) if (CityEdge(x, z) < 6) c.Surface[z * Size + x] = (byte)Surf.Paving;
                foreach (var a in areas) Raster(a.X, a.Z, a.HX, a.HZ, a.Yaw, a.Oval, 1, (i, x, z) => c.Surface[i] = (byte)a.S);
                foreach (var r in roads)
                {
                    float R = r.HW + 9, bias = r.Main ? -1.5f : 0; for (int i = 0; i + 1 < r.Pts.Length; i++)
                    {
                        V2 a = r.Pts[i], b = r.Pts[i + 1]; float vx = b.X - a.X, vz = b.Z - a.Z, L = MathF.Max(1e-3f, MathF.Sqrt(vx * vx + vz * vz)); vx /= L; vz /= L;
                        int x0 = Math.Max(0, (int)(MathF.Min(a.X, b.X) - R)), x1 = Math.Min(Size - 1, (int)(MathF.Max(a.X, b.X) + R)), z0 = Math.Max(0, (int)(MathF.Min(a.Z, b.Z) - R)), z1 = Math.Min(Size - 1, (int)(MathF.Max(a.Z, b.Z) + R));
                        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                        {
                            float px = x + .5f - a.X, pz = z + .5f - a.Z, t = px * vx + pz * vz, tc = t < 0 ? 0 : t > L ? L : t, dx = px - vx * tc, dz = pz - vz * tc, d = MathF.Sqrt(dx * dx + dz * dz), q = d - r.HW + bias; int k = z * Size + x; if (d > R || q >= best[k]) continue; best[k] = q; float side = px * vz - pz * vx;
                            c.RoadAcross[k] = side >= 0 ? d : -d; c.RoadAlong[k] = r.Len[i] + tc; c.RoadHalf[k] = r.HW; if (d < r.HW + .4f) c.Surface[k] = (byte)r.S; else if (d < r.HW + 1.4f && r.S == Surf.Asphalt && c.Surface[k] == (byte)Surf.Grass) c.Surface[k] = (byte)Surf.Gravel;
                        }
                    }
                }
                V2 m = c.LakeCentre; for (int z = (int)(m.Z - c.LakeRZ); z <= m.Z + c.LakeRZ; z++) for (int x = (int)(m.X - c.LakeRX); x <= m.X + c.LakeRX; x++) if (OnLake(new V2(x + .5f, z + .5f))) c.Surface[z * Size + x] = (byte)((new V2(x + .5f, z + .5f) - c.Isle).Len < c.IsleR ? Surf.Grass : Surf.Ice);
            }
            /// <summary>Visits the cells of a turned box or oval on a grid with k cells to the metre.</summary>
            static void Raster(float px, float pz, float hx, float hz, float yaw, bool oval, int k, Action<int, int, int> hit)
            {
                Turn(yaw, out float s, out float co); float r = oval ? MathF.Max(hx, hz) : MathF.Sqrt(hx * hx + hz * hz), st = 1f / k; int n = Size * k, x0 = Math.Max(0, (int)((px - r) * k)), x1 = Math.Min(n - 1, (int)((px + r) * k)), z0 = Math.Max(0, (int)((pz - r) * k)), z1 = Math.Min(n - 1, (int)((pz + r) * k));
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float dx = (x + .5f) * st - px, dz = (z + .5f) * st - pz, lx = dx * co - dz * s, lz = dx * s + dz * co; if (oval ? lx * lx / (hx * hx) + lz * lz / (hz * hz) < 1 : MathF.Abs(lx) < hx && MathF.Abs(lz) < hz) hit(z * n + x, x, z); }
            }
            void Regions()
            {
                const int st = 16, n = Size / st + 1; var g = new float[5][]; for (int r = 0; r < 5; r++) { g[r] = new float[n * n]; Array.Fill(g[r], 1e9f); }
                var pts = new List<(V2 p, int r)>(); foreach (var r in roads) for (int i = 0; i < r.Pts.Length; i += 6) pts.Add((r.Pts[i], (int)r.R[i])); foreach (var a in areas) pts.Add((new V2(a.X, a.Z), (int)a.Reg));
                for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) foreach (var (p, r) in pts) { float d = (p - new V2(i * st, j * st)).Len2; if (d < g[r][j * n + i]) g[r][j * n + i] = d; }
                for (int r = 0; r < 5; r++) for (int i = 0; i < n * n; i++) g[r][i] = MathF.Sqrt(g[r][i]);
                near5 = g; nearN = n; c.RegionAt = new byte[Size * Size];
                for (int z = 0; z < Size; z++) for (int x = 0; x < Size; x++) { int xi = x / st, zi = z / st, k = zi * n + xi; float fx = (x - xi * st + .5f) / st, fz = (z - zi * st + .5f) / st, b = 1e9f; int br = 0; for (int r = 0; r < 5; r++) { var q = g[r]; float u = q[k] + (q[k + 1] - q[k]) * fx, v = q[k + n] + (q[k + n + 1] - q[k + n]) * fx, d = u + (v - u) * fz; if (d < b) { b = d; br = r; } } c.RegionAt[z * Size + x] = (byte)br; }
            }
            float[][] near5; int nearN;

            void Segments()
            {
                var segs = new List<Segment>(); var own = c.Owner = new ushort[OwnN * OwnN]; float mainLen = main.Len[main.Len.Length - 1]; c.Roads = new Road[roads.Count];
                foreach (var r in roads)
                {
                    var road = c.Roads[r.Id] = new Road { Id = r.Id, Name = r.Name, Region = r.Reg, HalfWidth = r.HW, Surface = r.S, Main = r.Main, Pts = r.Pts, Len = r.Len }; float L = r.Len[r.Len.Length - 1]; int n = Math.Max(1, (int)MathF.Round(L / 50)), first = segs.Count;
                    for (int i = 0; i < n; i++)
                    {
                        float s0 = L * i / n, s1 = L * (i + 1) / n; V2 mid = road.At((s0 + s1) / 2); int k = Array.BinarySearch(r.Len, (s0 + s1) / 2); if (k < 0) k = Math.Min(~k, r.R.Length - 1); float rad = MathF.Max((road.At(s0) - mid).Len, (road.At(s1) - mid).Len) + r.HW;
                        segs.Add(new Segment { Id = segs.Count, RoadId = r.Id, S0 = s0, S1 = s1, Region = r.R[k], Name = r.Main ? MainName(r.R[k], (s0 + s1) / 2) : r.Name, Mid = mid, Radius = rad, Main = r.Main, Order = r.Main ? (s0 + s1) / 2 / mainLen : 0 });
                    }
                    float R = r.HW + .5f; for (int i = 0; i + 1 < r.Pts.Length; i++)
                    {
                        V2 a = r.Pts[i], b = r.Pts[i + 1]; float vx = b.X - a.X, vz = b.Z - a.Z, inv = 1 / MathF.Max(1e-4f, vx * vx + vz * vz); ushort id = (ushort)(first + Math.Min(n - 1, (int)((r.Len[i] + r.Len[i + 1]) / 2 / L * n)) + 1);
                        int x0 = Math.Max(0, (int)((MathF.Min(a.X, b.X) - R) * 2)), x1 = Math.Min(OwnN - 1, (int)((MathF.Max(a.X, b.X) + R) * 2)), z0 = Math.Max(0, (int)((MathF.Min(a.Z, b.Z) - R) * 2)), z1 = Math.Min(OwnN - 1, (int)((MathF.Max(a.Z, b.Z) + R) * 2));
                        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { int k = z * OwnN + x; if (own[k] != 0) continue; float px = (x + .5f) * .5f - a.X, pz = (z + .5f) * .5f - a.Z, t = Mth.Clamp01((px * vx + pz * vz) * inv), dx = px - vx * t, dz = pz - vz * t; if (dx * dx + dz * dz <= R * R) own[k] = id; }
                    }
                }
                int roadSegs = segs.Count; foreach (var a in areas) segs.Add(new Segment { Id = segs.Count, RoadId = -1, Region = a.Reg, Name = a.Name, Mid = new V2(a.X, a.Z), Radius = MathF.Sqrt(a.HX * a.HX + a.HZ * a.HZ), Ice = a.Ice });
                int siteBase = segs.Count + 1; for (int i = 0; i < sites.Count; i++) { var s = sites[i]; s.Id = i; ushort id = (ushort)(siteBase + i); Raster(s.Pos.X, s.Pos.Z, s.HX, s.HZ, s.Yaw, false, 2, (k, x, z) => { if (own[k] == 0 || s.Model == "station_gate") own[k] = id; }); }
                for (int i = 0; i < areas.Count; i++) { var a = areas[i]; ushort id = (ushort)(roadSegs + i + 1); if (a.Ice) IcePatch(id, (int)a.Y); else Raster(a.X, a.Z, a.HX, a.HZ, a.Yaw, a.Oval, 2, (k, x, z) => { if (own[k] == 0) own[k] = id; }); }
                foreach (var a in areas) if (a.Gate.hx > 0) { ushort id = (ushort)(roadSegs + areas.IndexOf(a) + 1); Raster(a.Gate.x, a.Gate.z, a.Gate.hx, a.Gate.hz, a.Gate.yaw * D2R, false, 2, (k, x, z) => { if (own[k] == 0) own[k] = id; }); }
                foreach (var s in solids) Raster(s.Pos.X, s.Pos.Z, s.HX + .5f, s.HZ + .5f, s.Yaw, false, 2, (k, x, z) => own[k] = 0);
                // areas, and which piece touches which
                var count = new int[siteBase + sites.Count]; var touch = new Dictionary<int, int>(); int ns = segs.Count; var sx = new float[ns + 1]; var sz = new float[ns + 1];
                for (int z = 0; z < OwnN - 1; z++) for (int x = 0, k = z * OwnN; x < OwnN - 1; x++, k++) { int o = own[k]; if (o == 0) continue; count[o]++; if (o <= ns) { sx[o] += x; sz[o] += z; int a = own[k + 1], b = own[k + OwnN]; if (a != o && a != 0 && a <= ns) Bump(touch, o, a); if (b != o && b != 0 && b <= ns) Bump(touch, o, b); } }
                var next = new List<int>[ns]; for (int i = 0; i < ns; i++) next[i] = new List<int>(); foreach (var kv in touch) if (kv.Value >= 5) { int a = kv.Key / 4096 - 1, b = kv.Key % 4096 - 1; next[a].Add(b); next[b].Add(a); }
                for (int i = 1; i < roadSegs; i++) if (segs[i].RoadId == segs[i - 1].RoadId && !next[i].Contains(i - 1)) { next[i].Add(i - 1); next[i - 1].Add(i); } // a gate may stand between two pieces
                for (int i = 0; i < ns; i++) { var s = segs[i]; next[i].Sort(); s.Next = next[i].ToArray(); s.Area = count[i + 1] * .25f; if (s.Ice && count[i + 1] > 0) { s.Mid = new V2(sx[i + 1] / count[i + 1] * .5f, sz[i + 1] / count[i + 1] * .5f); s.Radius = MathF.Sqrt(s.Area) * .75f; } }
                foreach (var s in sites) s.Area = count[siteBase + s.Id] * .25f;
                // side roads take their place in the order from the piece of main road they hang from
                var dist = new int[ns]; var q = new Queue<int>(); for (int i = 0; i < ns; i++) if (segs[i].Main) q.Enqueue(i); else dist[i] = -1; while (q.Count > 0) { int i = q.Dequeue(); foreach (int j in segs[i].Next) if (dist[j] < 0) { dist[j] = dist[i] + 1; segs[j].Order = MathF.Min(1, segs[i].Order + .0004f); q.Enqueue(j); } }
                // several pieces of one street: say which
                for (int i = 0; i < ns;) { int j = i + 1; while (j < roadSegs && i < roadSegs && segs[j].RoadId == segs[i].RoadId && segs[j].Name == segs[i].Name) j++; for (int k = i; k < j; k++) segs[k].Full = j - i > 1 && !string.IsNullOrEmpty(segs[k].Name) ? segs[k].Name + ", " + (k - i + 1) + " of " + (j - i) : segs[k].Name; i = j; }
                c.Segments = segs.ToArray(); c.Sites = sites.ToArray();
            }
            static void Bump(Dictionary<int, int> t, int a, int b) { int k = Math.Min(a, b) * 4096 + Math.Max(a, b); t.TryGetValue(k, out int n); t[k] = n + 1; }
            /// <summary>The lake in eighteen pieces: a middle, a ring of six and a ring of eleven.</summary>
            void IcePatch(ushort id, int patch)
            {
                if (patch != 0) return; int first = id; V2 m = c.LakeCentre; var own = c.Owner; for (int z = (int)(m.Z - c.LakeRZ) * 2; z <= (m.Z + c.LakeRZ) * 2; z++) for (int x = (int)(m.X - c.LakeRX) * 2; x <= (m.X + c.LakeRX) * 2; x++)
                {
                    int k = z * OwnN + x; if (own[k] != 0 || (new V2((x + .5f) * .5f, (z + .5f) * .5f) - c.Isle).Len < c.IsleR + .8f) continue; float dx = ((x + .5f) * .5f - m.X) / c.LakeRX, dz = ((z + .5f) * .5f - m.Z) / c.LakeRZ, q = dx * dx + dz * dz; if (q >= .985f) continue; float r = MathF.Sqrt(q), a = MathF.Atan2(dx, dz) / (2 * MathF.PI) + 1; int p = r < .24f ? 0 : r < .62f ? 1 + (int)(a * 6 + .25f) % 6 : 7 + (int)(a * 11) % 11; own[k] = (ushort)(first + p);
                }
            }

            // ---- snow ----
            void Drifts()
            {
                float[] deep = { .82f, 1.35f, 1.95f, 2.0f, 2.65f }, wild = { .42f, .62f, 1.05f, .8f, 1.3f };
                const int st = 4; int m = Size / st + 1, mw = m + 2; var g = new float[mw * mw]; float wx = .8f, wz = -.6f; Span<float> d = stackalloc float[5]; // the wind comes from the north-west
                for (int j = 0; j < mw; j++) for (int i = 0; i < mw; i++)
                {
                    float x = Mth.Clamp((i - 1) * st, 0, Size - 1), z = Mth.Clamp((j - 1) * st, 0, Size - 1), sw = 0, b = 0, w = 0; int xi = Math.Min((int)x / 16, nearN - 2), zi = Math.Min((int)z / 16, nearN - 2), k = zi * nearN + xi; float fx = x / 16 - xi, fz = z / 16 - zi, min = 1e9f;
                    for (int r = 0; r < 5; r++) { var q = near5[r]; float u = q[k] + (q[k + 1] - q[k]) * fx, v = q[k + nearN] + (q[k + nearN + 1] - q[k + nearN]) * fx; d[r] = u + (v - u) * fz; min = MathF.Min(min, d[r]); }
                    for (int r = 0; r < 5; r++) { float t = Mth.Clamp01(1 - (d[r] - min) / 60); t *= t; sw += t; b += t * deep[r]; w += t * wild[r]; }
                    b /= sw; w /= sw; float al = x * wx + z * wz, ac = -x * wz + z * wx; // long drifts across the wind
                    float n1 = Noise.Fbm(al * .045f, ac * .014f, 3, 61), n2 = Noise.Value(al * .16f, ac * .05f, 63); int hx = Math.Clamp((int)x, 5, Size - 5), hz = Math.Clamp((int)z, 5, Size - 5); float lee = (H[(int)(hz - wz * 4) * W + (int)(hx - wx * 4)] - H[(int)(hz + wz * 4) * W + (int)(hx + wx * 4)]) / 8;
                    float y = b + w * ((n1 - .5f) * 2.6f + (n2 - .5f) * .5f) + Mth.Clamp(lee, -.35f, .6f) * 1.1f; g[j * mw + i] = Mth.Clamp(y, b * .45f, b * 1.9f + .3f);
                }
                var S = c.Snow = new float[W * W]; Spline(g, mw, st, S);
                // drifts lean on whatever stands in the wind
                foreach (var s in solids)
                {
                    float r = MathF.Max(s.HX, s.HZ), high = MathF.Min(1.5f, .35f + r * .13f); if (r < 1) continue; Turn(s.Yaw, out float sn, out float cs); float reach = MathF.Min(9, 3 + r * .6f); float R = MathF.Sqrt(s.HX * s.HX + s.HZ * s.HZ) + reach;
                    for (int z = Math.Max(0, (int)(s.Pos.Z - R)); z <= Math.Min(Size, s.Pos.Z + R); z++) for (int x = Math.Max(0, (int)(s.Pos.X - R)); x <= Math.Min(Size, s.Pos.X + R); x++)
                    { float dx = x - s.Pos.X, dz = z - s.Pos.Z, lx = dx * cs - dz * sn, lz = dx * sn + dz * cs, ex = MathF.Max(0, MathF.Abs(lx) - s.HX), ez = MathF.Max(0, MathF.Abs(lz) - s.HZ), e = MathF.Sqrt(ex * ex + ez * ez); if (e >= reach) continue; float side = (dx * wx + dz * wz) / MathF.Max(1, MathF.Sqrt(dx * dx + dz * dz)), k = 1 - e / reach; int i = z * W + x; S[i] = MathF.Max(S[i], S[i] * .82f + high * (.45f + .4f * side) * k * k); }
                }
                foreach (var (x, z, len, wide, high, yaw) in Monsters())
                {
                    Turn(yaw * D2R, out float sn, out float cs); float R = len + wide; for (int j = Math.Max(0, (int)(z - R)); j <= Math.Min(Size, z + R); j++) for (int i = Math.Max(0, (int)(x - R)); i <= Math.Min(Size, x + R); i++)
                    { float dx = i - x, dz = j - z, lx = (dx * cs - dz * sn) / len, lz = (dx * sn + dz * cs) / wide, q = lx * lx + lz * lz; if (q >= 1) continue; float t = 1 - q; t = t * t * (3 - 2 * t); int k = j * W + i; S[k] = MathF.Max(S[k], Mth.Lerp(S[k], high * (.93f + .14f * Noise.Value(i * .2f, j * .2f, 88)), t)); }
                }
                FirstPeel(S);
                foreach (var a in c.Spring.X > 0 ? new[] { (c.Spring, c.SpringR + 2.5f) } : Array.Empty<(V2, float)>()) for (int z = (int)(a.Item1.Z - 12); z < a.Item1.Z + 12; z++) for (int x = (int)(a.Item1.X - 12); x < a.Item1.X + 12; x++) S[z * W + x] *= Mth.Smooth(a.Item2 - 2, a.Item2 + 2, (new V2(x, z) - a.Item1).Len);
            }
            /// <summary>The first sixty metres: calf deep, even, just asking for it.</summary>
            void FirstPeel(float[] S)
            {
                for (int i = 0; i < main.Pts.Length && main.Len[i] < 110; i += 2) { V2 p = main.Pts[i]; float hold = 1 - Mth.Smooth(58, 105, main.Len[i]); for (int z = (int)p.Z - 13; z <= p.Z + 13; z++) for (int x = (int)p.X - 13; x <= p.X + 13; x++) { float d = (new V2(x, z) - p).Len, k = (1 - Mth.Smooth(5.5f, 13, d)) * hold; if (k <= 0) continue; int q = z * W + x; float want = .55f + (Noise.Value(x * .11f, z * .11f, 91) - .5f) * .1f; S[q] = Mth.Lerp(S[q], want, k * .5f); } }
                // clear at the depot door, so the truck stands on tarmac
                V2 o = c.Start; V2 f = V2.Dir(c.StartYaw); for (int z = (int)o.Z - 14; z <= o.Z + 14; z++) for (int x = (int)o.X - 14; x <= o.X + 14; x++) { V2 d = new V2(x, z) - o; float al = d.Dot(f), ac = MathF.Abs(d.Dot(f.Right)); float k = Mth.Smooth(2.2f, 5, al) + Mth.Smooth(4.5f, 8, ac); S[z * W + x] *= Mth.Clamp01(k + .02f); }
                // and none of it on the depot floor: it has a roof
                V2 h = V2.Dir(c.DepotYaw); for (int z = (int)c.Depot.Z - 12; z <= c.Depot.Z + 12; z++) for (int x = (int)c.Depot.X - 12; x <= c.Depot.X + 12; x++) { V2 d = new V2(x, z) - c.Depot; if (MathF.Abs(d.Dot(h)) < 7.4f && MathF.Abs(d.Dot(h.Right)) < 8.5f) S[z * W + x] = 0; }
            }

            void Finish()
            {
                c.Props = props.ToArray(); c.Solids = solids.ToArray(); foreach (var s in c.Sites) if (s.Warmth > 0) warm.Add(new WarmSpot { Pos = s.Pos, Radius = s.Warmth, SiteId = s.Key == "depot" ? -1 : s.Id }); c.Warm = warm.ToArray();
                c.Regions = new RegionInfo[5]; for (int r = 0; r < 5; r++) { var i = c.Regions[r] = RegionCard((Region)r); var a = new List<int>(); var b = new List<int>(); foreach (var s in c.Segments) if ((int)s.Region == r) a.Add(s.Id); foreach (var s in c.Sites) if ((int)s.Region == r) b.Add(s.Id); i.Segments = a.ToArray(); i.Sites = b.ToArray(); }
                PlanSlopes(); PlanStreams();
            }
            Site Find(string key) { foreach (var s in sites) if (s.Key == key) return s; return sites[0]; }
            /// <summary>Lets a stream find its own way down from here.</summary>
            void Stream(float x, float z, int most = 60)
            {
                var l = new List<V2> { new V2(x, z) }; V2 p = l[0], dir = default; float y = Bi(H, x, z);
                for (int i = 0; i < most; i++) { V2 best = p; float low = 1e9f; for (int k = 0; k < 16; k++) { V2 d = V2.Dir(k * MathF.PI / 8); V2 t = p + d * 7; float h = Bi(H, t.X, t.Z) - d.Dot(dir) * .5f + (RoadGap(t.X, t.Z) < 1.5f ? .9f : 0); if (h < low) { low = h; best = t; } } float ny = Bi(H, best.X, best.Z); bool loop = false; for (int q = 0; q < l.Count - 2; q++) if ((l[q] - best).Len2 < 36) loop = true; if (loop || CityEdge(best.X, best.Z) < 66 || ny > y + .25f || best.X < 12 || best.Z < 12 || best.X > Size - 12 || best.Z > Size - 12) break; dir = (best - p).Unit; p = best; y = MathF.Min(y, ny); l.Add(p); if (OnLake(p, .94f)) break; }
                if (l.Count > 5) { for (int k = 0; k < 2; k++) for (int i = 1; i < l.Count - 1; i++) l[i] = l[i] * .5f + (l[i - 1] + l[i + 1]) * .25f; c.Streams.Add(l.ToArray()); }
            }
        }
    }
}
