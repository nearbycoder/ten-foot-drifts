using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>What runs along the roads: street lamps that come on one after another, telegraph and tram wires, bunting.</summary>
    public sealed partial class WorldView
    {
        // ---------------------------------------------------------------- lamps
        int[][] lampsOf = Array.Empty<int[]>(); bool[] lit = Array.Empty<bool>(); struct Due { public int Item, Note; public float At; public bool Struck; } readonly List<Due> due = new(); int note;
        static readonly string[] Ticks = { "lamp_on_1", "lamp_on_2", "lamp_on_3", "lamp_on_4" };
        readonly List<int> asleep = new(); readonly Dictionary<int, int> lampId = new(); int[] bins = Array.Empty<int>(); float packWas = 1; int lanternFrom = int.MaxValue;
        void InitLamps()
        {
            var segs = G.C.Segments ?? Array.Empty<Segment>(); lampsOf = new int[segs.Length][]; lit = new bool[segs.Length]; bins = new int[segs.Length]; var l = new List<int>[segs.Length]; var seen = new int[segs.Length];
            for (int i = 0; i < itemN; i++) { if (!items[i].K.Lamp) continue; int s = SegmentNear(new V2(items[i].P.x, items[i].P.z)); if (s < 0) continue; (l[s] ??= new()).Add(i); if (!Under(i, 1)) seen[s]++; }
            // roads that never had lamps, and streets whose lamps are under nine metres of snow, get lanterns on sticks
            var kind = Lantern(); lanternFrom = itemN; bool grit = Models.Has("grit_bin"); for (int i = 0; i < segs.Length; i++)
            {
                bins[i] = -1; var g = segs[i]; if (g.RoadId < 0 || g.RoadId >= G.C.Roads.Length) continue; var road = G.C.Roads[g.RoadId]; int n = 0; float step = g.Main ? 15 : 19;
                if (seen[i] < 2) for (float d = g.S0 + step * .5f; d < g.S1; d += step, n++) { V2 dir = road.Dir(d), at = road.At(d) + dir.Right * ((road.HalfWidth + 1.15f) * ((n & 1) == 0 ? 1 : -1)); if (Blocked(at) || Crowded(at, lanternFrom)) continue; int k = PutKind(kind, at, (dir.Right * ((n & 1) == 0 ? -1 : 1)).Yaw + (Noise.Hash(i, n, 3) - .5f) * .5f, .95f + .15f * Noise.Hash(i, n, 4), (int)g.Region); items[k].Grow = 0; items[k].OnPack = g.Region == Region.City; (l[i] ??= new()).Add(k); }
                if (grit) { float d = g.S0 + 3; V2 dir = road.Dir(d), at = road.At(d) + dir.Right * (road.HalfWidth + 1.3f); if (!Blocked(at)) { bins[i] = Put("grit_bin", at, (dir.Right * -1).Yaw, 1, 0, (int)g.Region, 0); items[bins[i]].Grow = 0; } }
            }
            for (int i = 0; i < l.Length; i++) lampsOf[i] = l[i] != null ? l[i].ToArray() : Array.Empty<int>(); packWas = G.PackLevel;
        }
        bool Crowded(V2 p, int upTo) { for (int i = 0; i < upTo; i++) { float x = items[i].P.x - p.X; if (x > 1.3f || x < -1.3f) continue; float z = items[i].P.z - p.Z; if (z < 1.3f && z > -1.3f) return true; } return false; }
        static bool Blocked(V2 p) { if (p.X < 2 || p.Z < 2 || p.X > County.Size - 2 || p.Z > County.Size - 2) return true; foreach (var s in G.C.Solids) { var d = p - s.Pos; var f = V2.Dir(s.Yaw); if (Mathf.Abs(d.Dot(f)) < s.HZ + .5f && Mathf.Abs(d.Dot(f.Right)) < s.HX + .5f) return true; } float a = Mathf.Abs(G.C.RoadAcross[(int)p.Z * County.Size + (int)p.X]), h = G.C.RoadHalf[(int)p.Z * County.Size + (int)p.X]; return a < h - .4f; }
        /// <summary>Braziers burn from the start, and so do the factory chimneys. Done on the first frame, when everybody is there.</summary>
        void Kindle()
        {
            for (int i = 0; i < itemN; i++)
            {
                string n = items[i].K.Name; bool pan = n == "brazier", stack = n == "chimney"; if (!pan && !stack) continue; ref var t = ref items[i]; t.Lit = 1; if (pan && t.Reg == 3 && G.C.PackAt(t.P.x, t.P.z) > 1) { t.OnPack = true; t.P.y = t.M.m13 = G.Floor(t.P.x, t.P.z); } var top = t.M.MultiplyPoint3x4(new Vector3(t.K.B.center.x, t.K.B.max.y, t.K.B.center.z));
                if (G.Fx) { int fire = pan ? G.Fx.Embers(top) : G.Fx.Smoke(top); if (t.OnPack) pans.Add((i, fire)); } if (pan && G.Look) lampId[i] = G.Look.Lamp(top + Vector3.up * .4f, 12, new Color(1, .5f, .16f));
            }
        }
        bool kindled; readonly List<(int item, int fire)> pans = new();
        bool IsLantern(int i) => i >= lanternFrom && items[i].K == lanternKind; Kind lanternKind;
        /// <summary>Is the light of this lamp still under the pack?</summary>
        bool Under(int i, float pack) { ref var t = ref items[i]; if (t.OnPack || t.Reg != 3) return false; return t.P.y + t.K.LampAt.y * t.S < G.C.Ground(t.P.x, t.P.z) + G.C.PackAt(t.P.x, t.P.z) * pack + .3f; }
        /// <summary>A hazel pole with a crook and a storm lantern on it, pushed into the bank.</summary>
        Kind Lantern()
        {
            var b = new Models.Batch(); uint wood = Models.Col(0x6B4C31), pale = Models.Col(0x9A7447), iron = Models.Col(0x2F3438), red = Models.Col(0xB8281C), glow = Models.Col(0xFFC878), ws = Models.Surf(13, .7f, .15f), ps = Models.Surf(6, .6f, .25f), ms = Models.Surf(11, .5f, .45f, .5f), gs = Models.Surf(20, 0, .5f), rs = Models.Surf(7, .6f, .6f);
            Vector3 a = new(0, -.8f, 0), c = new(.03f, 1.2f, .02f), d = new(0, 2.35f, 0), e = new(0, 2.62f, .16f), f = new(0, 2.66f, .42f), g = new(0, 2.56f, .56f); b.Rod(a, c, .045f, .038f, 9, wood, ws); b.Rod(c, d, .038f, .032f, 9, wood, ws); b.Rod(d, e, .032f, .026f, 8, wood, ws); b.Rod(e, f, .026f, .022f, 8, wood, ws); b.Rod(f, g, .022f, .014f, 8, wood, ws); b.Rod(new Vector3(.03f, .92f, .02f), new Vector3(.03f, 1.06f, .02f), .05f, .05f, 10, red, rs); b.Rod(new Vector3(.02f, 1.5f, .01f), new Vector3(.02f, 1.55f, .01f), .043f, .043f, 9, pale, ps);
            Vector3 o = new(0, 2.02f, .5f); b.Rod(o + Vector3.up * .34f, g, .006f, .006f, 5, iron, ms, false); b.Rod(o - Vector3.up * .02f, o + Vector3.up * .035f, .105f, .115f, 12, iron, ms); b.Rod(o + Vector3.up * .035f, o + Vector3.up * .23f, .082f, .074f, 12, glow, gs); b.Rod(o + Vector3.up * .23f, o + Vector3.up * .26f, .11f, .10f, 12, iron, ms); b.Rod(o + Vector3.up * .26f, o + Vector3.up * .33f, .09f, .03f, 12, iron, ms); for (int i = 0; i < 4; i++) { float q = i * 1.5708f + .785f; var r = new Vector3(Mathf.Cos(q) * .093f, 0, Mathf.Sin(q) * .093f); b.Rod(o + r + Vector3.up * .02f, o + r + Vector3.up * .25f, .006f, .006f, 5, iron, ms, false); }
            // a little snow on the crook and the lid
            uint snow = Models.Col(0xEEF3FA), ss = Models.Surf(0, .4f, .35f); var s0 = b.ToPart("body"); b.Clear(); b.Rod(o + Vector3.up * .295f, o + Vector3.up * .37f, .095f, .03f, 12, snow, ss); b.Rod(e + new Vector3(0, .02f, 0), f + new Vector3(0, .022f, 0), .026f, .024f, 8, snow, ss); var s1 = b.ToPart("snow");
            var k = lanternKind = new Kind { Name = "lantern_pole", Real = true, B = s0.B, R = s0.B.extents.magnitude, H = s0.B.max.y, Lamp = true, HasSnow = true, LampAt = o + Vector3.up * .13f }; b.Clear(); b.Add(s0, Matrix4x4.identity); var bare = b.Build("lantern_pole"); b.Clear(); b.Add(s1, Matrix4x4.identity); k.Snow = Make(b.Build("lantern_pole/snow"), true); b.Add(s0, Matrix4x4.identity); var white = b.Build("lantern_pole+snow");
            for (int i = 0; i < 3; i++) { k.Runs[i * 3] = Make(white, i == 0); k.Runs[i * 3 + 1] = k.Runs[i * 3 + 2] = Make(bare, i == 0); } return k;
        }
        int PutKind(Kind k, V2 at, float yaw, float scale, int region)
        {
            if (itemN == items.Length) Array.Resize(ref items, itemN * 2); var pos = new Vector3(at.X, G.Floor(at.X, at.Z), at.Z); items[itemN] = new Item { K = k, P = pos, S = scale, R = k.R * scale, M = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0), Vector3.one * scale), Reg = (byte)region, Phase = Noise.Hash((int)(at.X * 8), (int)(at.Z * 8), 5), Grow = 1 }; return itemN++;
        }
        /// <summary>The piece of road or square that a thing on the verge belongs to.</summary>
        static int SegmentNear(V2 p)
        {
            int n = G.C.Segments.Length, best = -1; for (float r = 0; r <= 9; r += 1.5f) for (int a = 0; a < (r == 0 ? 1 : 12); a++) { var q = p + V2.Dir(a * Mathf.PI / 6) * r; if (q.X < 1 || q.Z < 1 || q.X > County.Size - 1 || q.Z > County.Size - 1) continue; int o = G.C.OwnerAt(q.X, q.Z); if (o > 0 && o <= n) return o - 1; }
            float d = 60 * 60; for (int i = 0; i < n; i++) { float e = (G.C.Segments[i].Mid - p).Len2; if (e < d) { d = e; best = i; } } return best;
        }
        /// <summary>The lamps along a road that has just been opened come on one after another, starting at the truck. Instant: they simply are on.</summary>
        public void Light(int segment, bool instant = false)
        {
            if (segment < 0 || segment >= lit.Length || lit[segment]) return; lit[segment] = true; if (hung) Hang(segment, instant); if (binsOut) BinOut(segment, instant); var l = lampsOf[segment]; if (l.Length == 0) return;
            if (instant) { foreach (int i in l) { if (IsLantern(i) && items[i].OnPack && G.PackLevel < .5f) continue; if (Under(i, G.PackLevel)) { asleep.Add(i); continue; } items[i].Lit = 1; items[i].Grow = 1; Shine(i); } return; }
            var from = G.Truck ? G.Truck.Pos : G.C.Segments[segment].Mid; Array.Sort(l, (a, b) => (new V2(items[a].P.x, items[a].P.z) - from).Len2.CompareTo((new V2(items[b].P.x, items[b].P.z) - from).Len2)); int n = 0;
            foreach (int i in l) { if (Under(i, G.PackLevel)) { asleep.Add(i); continue; } if (IsLantern(i) && items[i].OnPack && G.PackLevel < .5f) continue; due.Add(new Due { Item = i, Note = note + n, At = clock + .25f + n * .17f }); n++; } note = (note + 1) % 4;
        }
        void Shine(int i)
        {
            if (!G.Look || lampId.ContainsKey(i)) return; ref var t = ref items[i]; bool city = t.Reg == 3 && !IsLantern(i); lampId[i] = G.Look.Lamp(t.M.MultiplyPoint3x4(t.K.LampAt), (IsLantern(i) ? 9.5f : city ? 15 : 13) * Mathf.Clamp(t.S, .7f, 1.4f), city ? new Color(1, .58f, .22f) : IsLantern(i) ? new Color(1, .64f, .30f) : new Color(1, .72f, .40f));
        }
        void StepLamps()
        {
            if (G.PackLevel != packWas) Sunk();
            for (int i = due.Count - 1; i >= 0; i--)
            {
                var d = due[i]; float t = clock - d.At; if (t < 0) continue; ref var it = ref items[d.Item]; bool stick = IsLantern(d.Item); if (stick && t < .45f) it.Grow = Mathf.Max(.02f, 1 + 1.9f * Mathf.Pow(t / .45f - 1, 3) + .9f * Mathf.Pow(t / .45f - 1, 2)); else if (stick) it.Grow = 1; if (stick) t -= .3f; if (t < 0) { continue; }
                if (!d.Struck) { d.Struck = true; due[i] = d; Shine(d.Item); if (G.Snd) G.Snd.At(Ticks[d.Note & 3], it.P + Vector3.up * 3, .55f, 1 + (d.Note % 8) * .035f); }
                it.Lit = t < .06f ? .7f : t < .13f ? .15f : t < .4f ? 1 + (.4f - t) : 1; if (t > 1) { it.Lit = 1; it.Grow = 1; due.RemoveAt(i); }
            }
        }
        /// <summary>The pack is going down: street lamps that were lit all along come out of it, and the lanterns that stood on top are no longer needed.</summary>
        void Sunk()
        {
            float pack = packWas = G.PackLevel; for (int i = asleep.Count - 1; i >= 0; i--) if (!Under(asleep[i], pack)) { due.Add(new Due { Item = asleep[i], Note = i & 3, At = clock + Noise.Hash(i, 7) * .8f }); asleep.RemoveAt(i); }
            for (int i = lanternFrom; i < itemN; i++) { ref var t = ref items[i]; if (!t.OnPack || t.Grow <= 0) continue; t.Grow = Mathf.Min(t.Grow, Mathf.Clamp01((pack - .45f) * 5)); t.P.y = t.M.m13 = G.Floor(t.P.x, t.P.z); if (lampId.TryGetValue(i, out int id) && G.Look) { if (t.Grow <= .02f) { G.Look.LampOff(id); lampId.Remove(i); t.Grow = 0; } else G.Look.LampMove(id, t.M.MultiplyPoint3x4(t.K.LampAt)); } }
            for (int i = 0; i < flags.Count; i++) flags[i].Drop = flags[i].City ? (1 - pack) : 0; if (pack <= 0 && hung) Rehang();
            for (int i = 0; i < pans.Count; i++) { var (n, fire) = pans[i]; ref var t = ref items[n]; t.P.y = t.M.m13 = G.Floor(t.P.x, t.P.z); var top = t.M.MultiplyPoint3x4(new Vector3(t.K.B.center.x, t.K.B.max.y, t.K.B.center.z)); if (G.Look && lampId.TryGetValue(n, out int id)) G.Look.LampMove(id, top + Vector3.up * .4f); if (pack <= 0 && G.Fx) { G.Fx.Stop(fire); pans[i] = (n, G.Fx.Embers(top)); } }
        }

        // ---------------------------------------------------------------- grit bins and tea stalls
        bool binsOut; readonly List<Vector3> stallAt = new(); readonly List<int> stallLamp = new(); Kind stallKind;
        void Bins(bool instant) { if (binsOut) return; binsOut = true; for (int i = 0; i < lit.Length; i++) if (lit[i]) BinOut(i, instant); }
        void BinOut(int seg, bool instant) { int i = bins[seg]; if (i < 0 || items[i].Grow >= 1) return; items[i].Grow = 1; if (!instant) Burst("bank", items[i].P, .4f); }
        void Stalls()
        {
            var l = G.R.S.Stalls; if (l == null) return; bool same = l.Count == stallAt.Count; for (int i = 0; same && i < l.Count; i++) same = Mathf.Abs(l[i].X - stallAt[i].x) + Mathf.Abs(l[i].Z - stallAt[i].z) < .01f; if (!same) { foreach (int id in stallLamp) if (G.Look) G.Look.LampOff(id); stallLamp.Clear(); stallAt.Clear(); stallKind ??= KindOf("tea_stall"); for (int i = 0; i < l.Count; i++) { var at = G.At(l[i]); stallAt.Add(new Vector3(l[i].X, clock > 1 ? clock : -9, l[i].Z)); if (G.Look) stallLamp.Add(G.Look.Lamp(at + new Vector3(0, 2.1f, 0), 11, new Color(1, .68f, .36f))); if (clock > 1 && i == l.Count - 1) Burst("open", at, 1); } }
            for (int i = 0; i < stallAt.Count; i++) { var a = stallAt[i]; var p = new Vector3(a.x, G.Floor(a.x, a.z), a.z); if ((p - eye).sqrMagnitude > view * view || !Seen(p + Vector3.up, 6)) continue; float t = Mathf.Clamp01((clock - a.y) / .5f), e = t < 1 ? 1 + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2) : 1; if (i < l.Count - 1) e = 1; float yaw = StallYaw(new V2(a.x, a.z)); var m = Matrix4x4.TRS(p, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0), Vector3.one * Mathf.Max(.02f, e)); Add(stallKind.Runs[2], m, new Vector4(1, 1, i * .3f, 0)); }
        }
        /// <summary>A stall stands with its counter to the road.</summary>
        static float StallYaw(V2 p) { int i = Mathf.Clamp((int)p.Z, 1, County.Size - 2) * County.Size + Mathf.Clamp((int)p.X, 1, County.Size - 2); var a = G.C.RoadAcross; if (Mathf.Abs(a[i]) > 40) return 0; float gx = Mathf.Abs(a[i + 1]) - Mathf.Abs(a[i - 1]), gz = Mathf.Abs(a[i + County.Size]) - Mathf.Abs(a[i - County.Size]); return new V2(-gx, -gz).Yaw; }

        // ---------------------------------------------------------------- wires
        sealed class Line { public Mesh Mesh; public Bounds B; } readonly List<Line> lines = new(); static readonly uint WireCol = Models.Col(0x23262A), WireSurf = Models.Surf(16, .2f, .4f), RimeCol = Models.Col(0xE8EEF6), RimeSurf = Models.Surf(0, .4f, .4f);
        static bool IsPole(string n) => n.Contains("telegraph") || n.Contains("telephone_pole") || n.Contains("wire_pole") || n.StartsWith("pole"); static bool IsTram(string n) => n.Contains("tram_pole") || n.Contains("tram_mast") || n.Contains("tram_wire"); static bool IsPylon(string n) => n.StartsWith("pylon");
        void InitWires()
        {
            var chunks = new Dictionary<int, Models.Batch>(); var tops = new List<int>(); var spans = new List<(Vector3 a, Vector3 b, float sag, int side)>(); for (int i = 0; i < itemN; i++) { string n = items[i].K.Name; if (IsPole(n) || IsTram(n) || IsPylon(n)) tops.Add(i); }
            for (int a = 0; a + 1 < tops.Count; a++)
            {
                ref var p = ref items[tops[a]]; int b = -1; for (int j = a + 1; j <= a + 2 && j < tops.Count; j++) { ref var o = ref items[tops[j]]; float gap = new Vector2(o.P.x - p.P.x, o.P.z - p.P.z).magnitude; if (o.K.Name == p.K.Name && gap > 4 && gap < (IsPylon(p.K.Name) ? 140 : 62)) { b = tops[j]; break; } } if (b < 0) continue; ref var q = ref items[b];
                var box = p.K.B; float w = Mathf.Max(box.extents.x, box.extents.z), y = box.max.y; bool wideX = box.extents.x >= box.extents.z; int count = IsTram(p.K.Name) ? 1 : IsPylon(p.K.Name) ? 2 : 4; float thick = IsPylon(p.K.Name) ? .028f : .016f; int key = CellOf((p.P + q.P) * .5f); if (!chunks.TryGetValue(key, out var batch)) chunks[key] = batch = new Models.Batch();
                for (int i = 0; i < count; i++)
                {
                    float side = count == 1 ? .8f : count == 2 ? i * 2 - 1 : (i - 1.5f) / 1.5f, off = side * w * .86f, h = y - (count == 4 ? .32f : count == 1 ? .45f : .5f); var la = wideX ? new Vector3(off, h, 0) : new Vector3(0, h, off); var A = p.M.MultiplyPoint3x4(la); var B = q.M.MultiplyPoint3x4(la); var C = q.M.MultiplyPoint3x4(new Vector3(-la.x, la.y, -la.z)); if ((C - A).sqrMagnitude < (B - A).sqrMagnitude - .5f && count > 1 && Vector3.Dot(p.M.GetColumn(0), q.M.GetColumn(0)) < 0) B = C; Wire(batch, A, B, thick, count == 1 ? .012f : .028f + .004f * (i % 3), true); if (count == 2) spans.Add((A, B, .028f + .004f * (i % 3), i));
                }
            }
            // the chairs have been hanging there since October
            if (Models.Has("chair")) foreach (var (a, b, sag, side) in spans) { float len = (b - a).magnitude; var way = new V2(b.x - a.x, b.z - a.z) * (side == 0 ? 1 : -1); int n = Mathf.Max(1, (int)(len / 13)); for (int i = 0; i < n; i++) { float t = (i + .5f) / n; var h = Vector3.Lerp(a, b, t); h.y -= 4 * sag * len * t * (1 - t); Put("chair", new V2(h.x, h.z), way.Yaw, 1, 0, (int)G.C.RegionOf(h.x, h.z), h.y - G.C.Ground(h.x, h.z)); } }
            foreach (var c in chunks) { var m = c.Value.Build("wires " + c.Key); if (m.vertexCount > 0) lines.Add(new Line { Mesh = m, B = m.bounds }); }
        }
        /// <summary>A wire hangs in a curve and carries a little snow on its back.</summary>
        static void Wire(Models.Batch b, Vector3 A, Vector3 B, float r, float sag, bool rime)
        {
            float len = (B - A).magnitude; int n = Mathf.Clamp((int)(len / 4), 4, 16); var side = Vector3.Cross(Vector3.up, B - A).normalized; Vector3 P(int i) { float t = i / (float)n; var p = Vector3.Lerp(A, B, t); p.y -= 4 * sag * len * t * (1 - t); return p; } int w0 = b.VCount;
            for (int i = 0; i <= n; i++) { var p = P(i); for (int k = 0; k < 3; k++) { float a = k * 2.0944f + 1.5708f; var o = side * Mathf.Cos(a) - Vector3.up * Mathf.Sin(a); b.Point(new Models.Vert { P = p + o * r, N = Models.Pack(o), C = WireCol, U = WireSurf }); } }
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) { int a = w0 + i * 3 + k, c = w0 + i * 3 + (k + 1) % 3; b.Quad(a, c, c + 3, a + 3); b.Quad(a, a + 3, c + 3, c); }
            if (!rime) return; w0 = b.VCount; for (int i = 0; i <= n; i++) { var p = P(i); float h = r * (2.2f + 1.6f * Noise.Value(p.x * 1.7f, p.z * 1.7f, 4)); b.Point(new Models.Vert { P = p - side * r * 1.5f + Vector3.up * r * .3f, N = Models.Pack(-side), C = RimeCol, U = RimeSurf }); b.Point(new Models.Vert { P = p + Vector3.up * h, N = Models.Pack(Vector3.up), C = RimeCol, U = RimeSurf }); b.Point(new Models.Vert { P = p + side * r * 1.5f + Vector3.up * r * .3f, N = Models.Pack(side), C = RimeCol, U = RimeSurf }); }
            for (int i = 0; i < n; i++) { int a = w0 + i * 3; b.Quad(a, a + 3, a + 4, a + 1); b.Quad(a, a + 1, a + 4, a + 3); b.Quad(a + 1, a + 4, a + 5, a + 2); b.Quad(a + 1, a + 2, a + 5, a + 4); }
        }
        void DrawLines()
        {
            var mat = G.Look ? G.Look.World : null; if (!mat) return; var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera };
            for (int i = 0; i < lines.Count; i++) { var l = lines[i]; if (!l.Mesh || l.B.SqrDistance(eye) > Mathf.Min(view, 190) * Mathf.Min(view, 190) || !SeenBox(l.B, 1)) continue; rp.worldBounds = l.B; Graphics.RenderMesh(rp, l.Mesh, 0, Matrix4x4.identity); Batches++; }
            for (int i = 0; i < flags.Count; i++) { var f = flags[i]; if (!f.Mesh || f.B.SqrDistance(eye) > 170 * 170 || !SeenBox(f.B, 1)) continue; rp.worldBounds = f.B; float t = Mathf.Clamp01(clock - f.Up), e = t < 1 ? 1 + 1.7f * Mathf.Pow(t - 1, 3) + .7f * Mathf.Pow(t - 1, 2) : 1; if (t <= 0) continue; Graphics.RenderMesh(rp, f.Mesh, 0, Matrix4x4.TRS(new Vector3(0, (1 - e) * f.B.max.y - f.Drop * 9.1f, 0), Quaternion.identity, new Vector3(1, Mathf.Max(e, .01f), 1))); Batches++; }
        }
        void StepLines(float dt) { if (!kindled) { kindled = true; Kindle(); } StepLamps(); if (!hung && G.R.Level("bunting") > 0) Bunting(clock < 1); if (!binsOut && G.R.Level("gritbins") > 0) Bins(clock < 1); Stalls(); }
        void CloseLines() { foreach (var l in lines) if (l.Mesh) Destroy(l.Mesh); foreach (var f in flags) if (f.Mesh) Destroy(f.Mesh); lines.Clear(); flags.Clear(); }

        // ---------------------------------------------------------------- bunting
        sealed class Flags { public Mesh Mesh; public Bounds B; public float Up, Drop; public int Seg; public bool City; } readonly List<Flags> flags = new(); bool hung;
        static readonly uint[] FlagCols = { 0xB8281C, 0xEFE3C2, 0x2F5C86, 0xE9B824, 0x2E5B46, 0xE8871E };
        /// <summary>From now on every opened road has little flags across it.</summary>
        void Bunting(bool instant) { if (hung) return; hung = true; for (int i = 0; i < lit.Length; i++) if (lit[i]) Hang(i, instant); }
        void Rehang() { for (int i = flags.Count - 1; i >= 0; i--) if (flags[i].City) { int g = flags[i].Seg; Destroy(flags[i].Mesh); flags.RemoveAt(i); Hang(g, true); } }
        void Hang(int seg, bool instant)
        {
            var s = G.C.Segments[seg]; if (s.RoadId < 0 || s.RoadId >= G.C.Roads.Length) return; var road = G.C.Roads[s.RoadId]; var b = new Models.Batch(); int n = 0;
            for (float d = s.S0 + 12; d < s.S1 - 4; d += 26, n++)
            {
                var p = road.At(d); var r = road.Dir(d).Right * (road.HalfWidth + 1.1f); V2 a = p - r, c = p + r; Vector3 A = G.At(a, 6.1f), B = G.At(c, 6.1f); Post(b, a); Post(b, c); float len = (B - A).magnitude; int m = Mathf.Max(6, (int)(len / .42f)); Wire(b, A, B, .012f, .05f, false); var along = (B - A).normalized; var face = Vector3.Cross(Vector3.up, along);
                for (int i = 1; i < m; i++) { float t = i / (float)m; var q = Vector3.Lerp(A, B, t); q.y -= 4 * .05f * len * t * (1 - t); uint col = Models.Col(FlagCols[(i + n * 2 + seg) % FlagCols.Length]), surf = Models.Surf(12, .5f, .1f); float twist = (Noise.Hash(i, seg, n) - .5f) * .5f; var o = along * .14f; var tip = q + Vector3.down * .36f + face * twist * .3f; for (int k = 0; k < 2; k++) { uint nn = Models.Pack((k == 0 ? face : -face)); int v = b.Point(new Models.Vert { P = q - o, N = nn, C = col, U = surf }); b.Point(new Models.Vert { P = q + o, N = nn, C = col, U = surf }); b.Point(new Models.Vert { P = tip, N = nn, C = col, U = surf }); if (k == 0) b.Tri(v, v + 1, v + 2); else b.Tri(v, v + 2, v + 1); } }
            }
            if (b.VCount == 0) return; var mesh = b.Build("bunting " + seg); flags.Add(new Flags { Seg = seg, City = s.Region == Region.City, Mesh = mesh, B = mesh.bounds, Up = instant ? -10 : clock + .8f });
        }
        static void Post(Models.Batch b, V2 at) { var p = G.At(at, -.3f); b.Rod(p, p + Vector3.up * 6.5f, .055f, .04f, 7, Models.Col(0xE9E6DC), Models.Surf(7, .6f, .5f)); b.Rod(p + Vector3.up * 6.48f, p + Vector3.up * 6.62f, .075f, .02f, 7, Models.Col(0xD0A64C), Models.Surf(16, .2f, .8f, 1)); }
    }
}
