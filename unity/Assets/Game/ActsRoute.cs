using System;
using System.Collections.Generic;

namespace TenFoot
{
    /// <summary>Finds the way: along the segments that touch each other, and then down the middle of the roads they are made of. The drive home and the autopilot use it.</summary>
    public static class Route
    {
        static float[] far; static int[] via; static bool[] done;
        /// <summary>The segment nearest to a place.</summary>
        public static int Near(V2 p, bool mainOnly = false, Func<int, bool> ok = null)
        {
            var c = G.C; int own = c.OwnerAt(p.X, p.Z); if (own > 0 && own <= c.Segments.Length && (!mainOnly || c.Segments[own - 1].Main) && (ok == null || ok(own - 1))) return own - 1;
            int best = -1; float bd = float.MaxValue; foreach (var s in c.Segments) { if (mainOnly && !s.Main || ok != null && !ok(s.Id)) continue; float d = (Closest(s, p, out _) - p).Len2; if (d < bd) { bd = d; best = s.Id; } } return best;
        }
        /// <summary>Segment ids from one to another, both included, or null. Cost is a factor on the length of a segment.</summary>
        public static List<int> Find(int from, int to, Func<int, float> cost = null)
        {
            var seg = G.C.Segments; int n = seg.Length; if (from < 0 || to < 0 || from >= n || to >= n) return null; if (far == null || far.Length != n) { far = new float[n]; via = new int[n]; done = new bool[n]; }
            for (int i = 0; i < n; i++) { far[i] = float.MaxValue; via[i] = -1; done[i] = false; } far[from] = 0;
            while (true)
            {
                int k = -1; float b = float.MaxValue; for (int i = 0; i < n; i++) if (!done[i] && far[i] < b) { b = far[i]; k = i; } if (k < 0) return null; if (k == to) break; done[k] = true; var nx = seg[k].Next; if (nx == null) continue;
                foreach (int j in nx) { if (j < 0 || j >= n || done[j]) continue; float d = b + (seg[j].Mid - seg[k].Mid).Len * (cost?.Invoke(j) ?? 1); if (d < far[j]) { far[j] = d; via[j] = k; } }
            }
            var way = new List<int>(); for (int i = to; i >= 0; i = via[i]) way.Add(i); way.Reverse(); return way;
        }
        /// <summary>The point of a segment that is nearest, and how far along its road that is. Yards only have a middle, and a circle round it.</summary>
        public static V2 Closest(Segment s, V2 p, out float at)
        {
            at = 0; if (s.RoadId < 0) { var d = p - s.Mid; float l = d.Len, r = MathF.Max(0, s.Radius * .6f); return l <= r || l < .01f ? p : s.Mid + d * (r / l); }
            var road = G.C.Roads[s.RoadId]; V2 best = road.At(s.S0); float bd = float.MaxValue; for (float q = s.S0; ; q += 2) { bool last = q >= s.S1; if (last) q = s.S1; var a = road.At(q); float d = (a - p).Len2; if (d < bd) { bd = d; best = a; at = q; } if (last) break; } return best;
        }
        /// <summary>Points two metres apart from a place, along the segments, to another place.</summary>
        public static List<V2> Line(List<int> way, V2 from, V2 to, int smooth = 3)
        {
            var c = G.C; var raw = new List<V2> { from }; V2 cur = from;
            for (int i = 0; i < way.Count; i++)
            {
                var s = c.Segments[way[i]]; V2 aim = i + 1 < way.Count ? Closest(c.Segments[way[i + 1]], s.Mid, out _) : to;
                if (s.RoadId < 0) { if (i + 1 < way.Count && i > 0) { cur = Closest(s, cur, out _); raw.Add(cur); } continue; }
                var road = c.Roads[s.RoadId]; Closest(s, cur, out float a); if (i + 1 < way.Count) aim = Meet(s, c.Segments[way[i + 1]]); Closest(s, aim, out float b);
                float step = b >= a ? 2 : -2; int n = (int)(MathF.Abs(b - a) / 2); for (int k = 0; k <= n; k++) { cur = road.At(a + step * k); raw.Add(cur); } cur = road.At(b); raw.Add(cur);
            }
            raw.Add(to); return Even(raw, 2, smooth);
        }
        static V2 Meet(Segment a, Segment b)
        {
            var road = G.C.Roads[a.RoadId]; V2 best = road.At(a.S1); float bd = float.MaxValue; for (float q = a.S0; q <= a.S1 + .01f; q += 2) { var p = road.At(q); float d = (Closest(b, p, out _) - p).Len2; if (d < bd - .01f) { bd = d; best = p; } } var e = road.At(a.S1); if ((Closest(b, e, out _) - e).Len2 < bd + 1) best = e; return best;
        }
        /// <summary>The same line with its points evenly spaced and its corners rounded.</summary>
        public static List<V2> Even(List<V2> raw, float gap, int smooth)
        {
            var o = new List<V2> { raw[0] }; float left = gap; for (int i = 1; i < raw.Count; i++) { V2 a = raw[i - 1], b = raw[i]; float l = (b - a).Len, at = 0; if (l < .001f) continue; while (l - at >= left) { at += left; left = gap; o.Add(V2.Lerp(a, b, at / l)); } left -= l - at; } o.Add(raw[raw.Count - 1]);
            for (int k = 0; k < smooth; k++) { var was = o[0]; for (int i = 1; i + 1 < o.Count; i++) { var me = o[i]; o[i] = was * .25f + me * .5f + o[i + 1] * .25f; was = me; } } return o;
        }
        /// <summary>Inside something the truck cannot drive through.</summary>
        public static bool Blocked(V2 p, float room = 1.4f)
        {
            var so = G.C.Solids; if (so == null) return false; for (int i = 0; i < so.Length; i++) { ref var s = ref so[i]; float dx = p.X - s.Pos.X, dz = p.Z - s.Pos.Z, r = s.HX + s.HZ + room; if (dx > r || dx < -r || dz > r || dz < -r) continue; float sn = MathF.Sin(s.Yaw), cs = MathF.Cos(s.Yaw), lx = dx * cs - dz * sn, lz = dx * sn + dz * cs; if (MathF.Abs(lx) < s.HX + room && MathF.Abs(lz) < s.HZ + room) return true; } return false;
        }
        /// <summary>Somewhere near here where a lorry can stand: this place if it is free, otherwise the nearest road.</summary>
        public static V2 Safe(V2 p, out float yaw)
        {
            yaw = float.NaN; if (!Blocked(p, 1.7f)) return p; V2 best = p; float bd = float.MaxValue; foreach (var r in G.C.Roads) for (int i = 1; i + 1 < r.Pts.Length; i += 2) { float d = (r.Pts[i] - p).Len2; if (d >= bd || Blocked(r.Pts[i], 2)) continue; bd = d; best = r.Pts[i]; yaw = (r.Pts[i + 1] - r.Pts[i - 1]).Yaw; } return best;
        }
    }
}
