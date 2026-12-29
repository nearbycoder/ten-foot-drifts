using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>What drives on the roads you opened: little cars on the left, trams, the number 9, the train that was late, and the people you pay to plough.</summary>
    public sealed partial class Life
    {
        enum Way : byte { Lane, Turn, Park }
        /// <summary>A vehicle model: the body, wheels when they are apart, and where things are on it.</summary>
        sealed class Make { public string Name; public uint Paint; public Part Body, Snow, Lamp; public Make Low; public Part[] Wheel; public Vector3[] Axle; public float Radius = .34f, Long = 3.6f, Wide = 1.6f, Tall = 1.5f, LightY = .65f, LightX = .55f, LightZ = 1.8f; }
        sealed class Car
        {
            public bool On, Seen, Rise; public Make Make; public Way Way; public int Road, Dir, Id; public float S, V, Top, Off, OffTo, T, Dur, U, TurnLen, Y, Pitch, Roll, Spin, Yaw, Stuck, Toot, Lean, Fade, Flash, Seed, Hushed, Over; public V2 P, A, B, C, D; public int ToRoad, ToDir; public float ToS;
        }
        readonly List<Make> makes = new(), cityMakes = new(); Car[] cars = Array.Empty<Car>(); int carN; float spawnT, wantT; int wantCars;
        // the network
        struct Link { public int From, To; public float SFrom, STo; } Link[][] links = Array.Empty<Link[]>(); int[][] roadSegs = Array.Empty<int[]>(); readonly List<int> openSegs = new(), iceSegs = new(); readonly List<(int seg, float t)> fresh = new();

        static readonly uint[] Paints = { 0xB8281C, 0x2F5C86, 0x7FA9A3, 0xE3D6B4, 0x4B6B46, 0xD98A2B, 0x8C2F45, 0xBFC6C9, 0x35506E, 0xCDB64A };
        void InitCars()
        {
            void Add(List<Make> to, string n, int paints) { if (!Models.Has(n)) return; for (int i = 0; i < paints; i++) { var m = MakeOf(n, paints == 1 ? 0 : Paints[(i * 3 + n.Length) % Paints.Length]); if (m != null) to.Add(m); } }
            Add(makes, "car_a", 6); Add(makes, "car_b", 5); Add(makes, "van", 3); Add(makes, "tractor", 1); Add(cityMakes, "taxi", 1); Add(cityMakes, "taxi", 1); Add(cityMakes, "car_a", 4); Add(cityMakes, "car_b", 4); Add(cityMakes, "van", 2);
            cars = new Car[64]; for (int i = 0; i < cars.Length; i++) cars[i] = new Car { Id = i, Seed = Hash(i, 31) }; Network(); InitBig();
        }
        Make MakeOf(string n, uint paint)
        {
            if (!Models.Has(n)) return null; var nodes = Models.Nodes(n); var m = new Make { Name = n, Paint = paint }; var b = Models.Bound(n); m.Long = b.size.z; m.Wide = b.size.x; m.Tall = b.size.y; m.LightY = Mathf.Min(.95f, b.size.y * .42f); m.LightX = b.extents.x * .66f; m.LightZ = b.max.z - .04f;
            var wheels = new List<Part>(); var axles = new List<Vector3>(); bool split = false; foreach (var w in nodes) if (w.StartsWith("wheel")) split = true;
            if (split || Array.IndexOf(nodes, "lamp") >= 0)
            {
                // one mesh of everything that does not turn
                var q = new Models.Batch(); foreach (var p in Models.Find(n).Parts) if (!Models.Special(p.Node) && !p.Node.StartsWith("wheel")) q.Add(p, Matrix4x4.identity, paint); m.Body = PartOf(q.Build(n + "/still"));
                foreach (var w in nodes) if (w.StartsWith("wheel")) { var p = PartOf(n, w, paint); if (p == null) continue; var c = p.Mesh.bounds; wheels.Add(p); axles.Add(c.center); m.Radius = Mathf.Max(.2f, c.extents.y); }
            }
            else m.Body = PartOf(n, null, paint);
            // wheels that are a model of their own, axle along x
            if (wheels.Count == 0) { string far = n.EndsWith("_far") ? "_far" : "", c0 = far == "" ? n : n[..^4], w = Models.Has("wheel_" + c0 + far) ? "wheel_" + c0 + far : Models.Has(c0 + "_wheel" + far) ? c0 + "_wheel" + far : null; if (w != null) { var p = PartOf(w); float r = Models.Bound(w).extents.y, x = b.extents.x - .16f, zf = b.max.z - m.Long * .2f, zb = b.min.z + m.Long * .2f; m.Radius = r; for (int i = 0; i < 4; i++) { wheels.Add(p); axles.Add(new Vector3((i & 1) == 0 ? -x : x, r, i < 2 ? zf : zb)); } } }
            m.Wheel = wheels.ToArray(); m.Axle = axles.ToArray(); m.Snow = PartOf(n, "snow"); if (!n.EndsWith("_far")) m.Low = MakeOf(n + "_far", paint); return m.Body == null ? null : m;
        }
        void Network()
        {
            var c = G.C; int n = c.Segments.Length; var by = new List<int>[c.Roads.Length]; for (int i = 0; i < by.Length; i++) by[i] = new(); for (int i = 0; i < n; i++) if (c.Segments[i].RoadId >= 0 && c.Segments[i].RoadId < by.Length) by[c.Segments[i].RoadId].Add(i);
            roadSegs = new int[by.Length][]; for (int i = 0; i < by.Length; i++) { by[i].Sort((a, b) => c.Segments[a].S0.CompareTo(c.Segments[b].S0)); roadSegs[i] = by[i].ToArray(); }
            links = new Link[n][]; var l = new List<Link>(); for (int i = 0; i < n; i++)
            {
                l.Clear(); var a = c.Segments[i]; if (a.RoadId >= 0 && a.Next != null) foreach (int j in a.Next)
                {
                    if (j < 0 || j >= n) continue; var b = c.Segments[j]; if (b.RoadId < 0 || b.RoadId == a.RoadId) continue; var ra = c.Roads[a.RoadId]; var rb = c.Roads[b.RoadId]; float best = 14 * 14, sa = 0, sb = 0;
                    for (float s = a.S0; s <= a.S1 + .1f; s += 2) { V2 p = ra.At(s); for (float u = b.S0; u <= b.S1 + .1f; u += 2) { float d = (rb.At(u) - p).Len2; if (d < best) { best = d; sa = s; sb = u; } } } if (best < 14 * 14) l.Add(new Link { From = i, To = j, SFrom = sa, STo = sb });
                }
                links[i] = l.ToArray();
            }
        }
        int SegOn(int road, float s) { if (road < 0 || road >= roadSegs.Length) return -1; var a = roadSegs[road]; for (int i = 0; i < a.Length; i++) { var g = G.C.Segments[a[i]]; if (s >= g.S0 - .01f && s <= g.S1 + .01f) return a[i]; } return -1; }
        bool Open(int seg) => seg >= 0 && G.R.S.SegOpen != null && seg < G.R.S.SegOpen.Length && G.R.S.SegOpen[seg];
        void OpenList() { openSegs.Clear(); iceSegs.Clear(); for (int i = 0; i < G.C.Segments.Length; i++) if (Open(i)) { if (G.C.Segments[i].RoadId >= 0) openSegs.Add(i); if (G.C.Segments[i].Ice) iceSegs.Add(i); } }
        void OpenedRoad(int id)
        {
            OpenList(); Plan(); if (id < 0 || id >= G.C.Segments.Length) return; var g = G.C.Segments[id]; if (g.RoadId >= 0) fresh.Add((id, clock + 1.1f)); for (int i = 0; i < folk.Length; i++) { var f = folk[i]; if (f.On && TruckDist(f.P) < 40 && f.Act is Do.Idle or Do.Shovel or Do.Look or Do.Chat && f.Role == Role.Home) Begin(f, Do.Clap, Rnd(1.6f, 3)); }
        }
        void RebuildCars()
        {
            for (int i = 0; i < cars.Length; i++) cars[i].On = false; carN = 0; fresh.Clear(); OpenList(); Plan(); Count(); int n = wantCars; for (int i = 0; i < n * 2 && carN < n; i++) Spawn(true, -1);
        }
        void Count()
        {
            float near = 0, city = 0, all = 0; for (int i = 0; i < openSegs.Count; i++) { var g = G.C.Segments[openSegs[i]]; float l = g.S1 - g.S0; all += l; float d = TruckDist(g.Mid); if (d < farCars * .85f) { near += l; if (g.Region == Region.City) city += l * .7f; } }
            float busy = Mathf.Lerp(1 / 48f, 1 / 26f, Mathf.Clamp01(all / 2500)); if (G.R.T.TownRate > 1) busy *= Mathf.Min(1.5f, 1 + .08f * Mathf.Log(G.R.T.TownRate + 1)); wantCars = makes.Count == 0 ? 0 : Mathf.Min(Mathf.Min(maxCars, cars.Length), Mathf.CeilToInt((near + city) * busy)); if (line != null) wantCars = Mathf.Min(wantCars, 10);
        }

        // ---------------------------------------------------------------- coming and going
        static float LaneOf(Road r) => r.HalfWidth < 3 ? r.HalfWidth * .3f : Mathf.Min(r.HalfWidth * .47f, 1.9f);
        V2 LanePos(int road, float s, int dir, float extra, out V2 d) { var r = G.C.Roads[road]; d = r.Dir(s) * dir; return r.At(s) + Left(d) * (LaneOf(r) + extra); }
        void Spawn(bool now, int seg)
        {
            Car c = null; for (int i = 0; i < Mathf.Min(maxCars, cars.Length); i++) if (!cars[i].On) { c = cars[i]; break; } if (c == null || openSegs.Count == 0 || makes.Count == 0) return; bool forced = seg >= 0;
            for (int k = 0; k < (forced ? 14 : 8); k++)
            {
                int id = forced ? seg : openSegs[(int)(Rnd() * openSegs.Count) % openSegs.Count]; var g = G.C.Segments[id]; float dt = TruckDist(g.Mid); if (!forced && dt > farCars * .92f) continue; float len = g.S1 - g.S0; if (len < 8) continue; float s = Rnd(g.S0 + 4, g.S1 - 4); int dir = Rnd() < .5f ? -1 : 1; V2 p = LanePos(g.RoadId, s, dir, 0, out var d); if ((p - truck).Len < (forced ? 13 : 24)) continue; bool seen = InView(p, 3) && EyeDist(p) < farCars * .8f; bool clash = false; for (int i = 0; i < cars.Length; i++) if (cars[i].On && (cars[i].P - p).Len2 < 90) { clash = true; break; } if (clash) continue;
                if (seen && !now && !forced) continue; var r = G.C.Roads[g.RoadId]; var list = g.Region == Region.City && cityMakes.Count > 0 ? cityMakes : makes; c.Make = list[(int)(Rnd() * list.Count) % list.Count]; c.On = true; c.Way = Way.Lane; c.Road = g.RoadId; c.S = s; c.Dir = dir; c.Off = c.OffTo = 0; c.P = p; c.Yaw = d.Yaw; c.Top = Rnd(.85f, 1.15f); c.V = now ? 6 : 0; c.T = 0; c.Dur = Rnd(25, 90); c.Stuck = c.Over = c.Hushed = 0; c.Toot = Rnd(2, 6); c.Fade = 1; c.Flash = 0; c.Rise = false; c.Y = FeetY(p); c.Spin = 0; c.Pitch = c.Roll = c.Lean = 0; carN++;
                if (forced && seen || forced && k > 6)
                {
                    // out of a drift at the side of the road, where it has been since October
                    V2 side = Left(d); V2 from = p + side * (r.HalfWidth - LaneOf(r) + 3.2f) - d * 5; if (BlockAt(from) == 1) { from = p + side * 2.6f - d * 4; } float s2 = Mathf.Clamp(s + dir * 6, .5f, r.Length - .5f); V2 to = LanePos(g.RoadId, s2, dir, 0, out var d2); V2 dd = (to - from).Unit; TurnTo(c, from, (side * -1 + d).Unit, to, d2, g.RoadId, s2, dir); c.Rise = true; c.V = .6f; c.P = from; c.Yaw = dd.Yaw; c.Y = FeetY(from) - 1.3f; var at = G.At(from, G.Snow.Depth(from.X, from.Z)); for (int i = 0; i < 12; i++) Puff(at + new Vector3(Rnd(-1.2f, 1.2f), Rnd(0, .6f), Rnd(-1.2f, 1.2f)), new Vector3(Rnd(-1.6f, 1.6f), Rnd(1, 3.2f), Rnd(-1.6f, 1.6f)), .25f, 1.1f, 1.1f, Snowy, .75f, 3); if (G.Fx) G.Fx.Burst("puff", at, 1); Sound("car_horn", from, .5f, Rnd(.95f, 1.2f), 60);
                }
                return;
            }
        }
        static void TurnTo(Car c, V2 a, V2 da, V2 b, V2 db, int road, float s, int dir) { float l = (b - a).Len; float k = Mathf.Clamp(l * .45f, 1.6f, 7); c.Way = Way.Turn; c.A = a; c.B = a + da * k; c.C = b - db * k; c.D = b; c.U = 0; c.TurnLen = Mathf.Max(.5f, ((c.B - a).Len + (c.C - c.B).Len + (b - c.C).Len + l) * .5f); c.ToRoad = road; c.ToS = s; c.ToDir = dir; }
        static V2 Curve(Car c, float u, out V2 d) { float v = 1 - u; V2 p = c.A * (v * v * v) + c.B * (3 * v * v * u) + c.C * (3 * v * u * u) + c.D * (u * u * u); d = ((c.B - c.A) * (v * v) + (c.C - c.B) * (2 * v * u) + (c.D - c.C) * (u * u)).Unit; return p; }

        // ---------------------------------------------------------------- driving
        void StepCars(float dt)
        {
            if ((wantT -= dt) < 0) { wantT = .8f; Count(); } if ((spawnT -= dt) < 0) { spawnT = .22f; if (carN < wantCars) Spawn(false, -1); }
            for (int i = fresh.Count - 1; i >= 0; i--) if (clock > fresh[i].t) { int s = fresh[i].seg; fresh.RemoveAt(i); if (Open(s)) Spawn(false, s); }
            for (int i = 0; i < cars.Length; i++) { var c = cars[i]; if (c.On) { Drive(c, dt); if (c.On) DrawCar(c); } } StepBig(dt); StepDrivers(dt);
        }
        /// <summary>How far until something is in the way (99 none).</summary>
        bool meeting; float Clear(V2 p, V2 d, int me, float reach, float wide, ref bool lorry)
        {
            meeting = false;
            float best = 99; for (int k = 0; k < 3; k++) { V2 r0 = truck + truckDir * (k * 3.2f - 2.6f) - p; float a = r0.Dot(d), l = Mathf.Abs(r0.Cross(d)); if (a > 0 && a < reach + 4 && l < wide + 1.35f && a - 3.4f < best) { best = a - 3.4f; lorry = true; } }
            for (int i = 0; i < cars.Length; i++) { var o = cars[i]; if (!o.On || i == me) continue; V2 r = o.P - p; float a = r.Dot(d); if (a <= 0 || a > reach + 3) continue; float l = Mathf.Abs(r.Cross(d)); V2 od = V2.Dir(o.Yaw); if (l < 2.6f && od.Dot(d) < -.6f) meeting = true; if (l > wide + (Mathf.Abs(od.Dot(d)) > .7f ? .55f : 1.1f)) continue; float gap = a - o.Make.Long * .5f - 1.9f; if (gap < best) { best = gap; lorry = false; } }
            for (int i = 0; i < big.Length; i++) { var o = big[i]; if (o == null || !o.On || -2 - i == me) continue; V2 r = o.P - p; float a = r.Dot(d); if (a <= -2 || a > reach + 8) continue; if (Mathf.Abs(r.Cross(d)) > wide + 1.2f) continue; float gap = a - o.Make.Long * .5f - 2; if (gap < best) { best = gap; lorry = false; } }
            for (int i = 0; i < hired.Count; i++) { var o = hired[i]; if (!o.On) continue; V2 r = o.P - p; float a = r.Dot(d); if (a <= 0 || a > reach + 5) continue; if (Mathf.Abs(r.Cross(d)) > wide + 1.2f) continue; if (a - 5.2f < best) { best = a - 5.2f; lorry = false; } }
            return best;
        }
        void Drive(Car c, float dt)
        {
            float far = TruckDist(c.P); if (far > farCars + 30 && !InView(c.P, 4)) { c.On = false; carN--; return; }
            V2 dir = V2.Dir(c.Yaw); float grip = G.R.T.Grit ? 1 : .72f, top = (c.Make.Name == "tractor" ? 4.2f : 8.6f) * c.Top * grip; bool lorry = false; float reach = 3 + c.V * 1.5f; float gap = Clear(c.P, dir, c.Id, reach, .85f, ref lorry); bool oncoming = meeting;
            // bends
            if (c.Way == Way.Lane) { var r = G.C.Roads[c.Road]; float bend = Mathf.Abs(Mth.Angle(c.Yaw, (r.Dir(Mathf.Clamp(c.S + c.Dir * (3 + c.V), .1f, r.Length - .1f)) * c.Dir).Yaw)); top *= Mathf.Lerp(1, .42f, Mathf.Clamp01(bend * 1.3f)); } else if (c.Way == Way.Turn) top = Mathf.Min(top, c.Rise ? Mathf.Lerp(1.2f, 4, c.U) : 3.4f);
            // the lorry comes first: over to the side and wait
            if (c.Way != Way.Park) { V2 rel = truck - c.P; bool meets = rel.Len < 20 && rel.Dot(dir) > -5 && Mathf.Abs(rel.Cross(dir)) < 4.6f; c.OffTo = meets ? Mathf.Min(1.3f, Mathf.Max(.4f, G.C.Roads[c.Road].HalfWidth - LaneOf(G.C.Roads[c.Road]) - .5f)) : oncoming ? Mathf.Clamp(G.C.Roads[c.Road].HalfWidth - LaneOf(G.C.Roads[c.Road]) - .6f, 0, .8f) : 0; if (meets && rel.Dot(truckDir) < 0) top = Mathf.Min(top, rel.Len < 11 ? 0 : 2.6f); if (meets && c.Flash <= 0 && rel.Len < 16) { c.Flash = 5; } }
            if ((c.Over -= dt) > 0 && c.Way == Way.Lane) { c.OffTo = -LaneOf(G.C.Roads[c.Road]) * 2.1f; top = Mathf.Min(top, 5); } c.Flash -= dt; float want = gap < 90 ? Mathf.Min(top, Mathf.Max(0, (gap - .7f) * 1.5f)) : top; if (c.Over > 0 && c.Way == Way.Lane && !lorry) want = Mathf.Max(want, Mathf.Min(1.8f, gap + 2.2f)); if (c.Way == Way.Park) want = 0; if (want < .2f && c.Way != Way.Park) { c.Stuck += dt; if (c.Stuck > 5 && !lorry && c.Over <= 0) c.Over = 4.5f; if (c.Stuck > 11 && !lorry) want = 1.6f; if (c.Stuck > c.Toot && lorry && far < 14) { c.Toot = c.Stuck + Rnd(7, 14); Sound("car_horn", c.P, .35f, Rnd(1, 1.25f), 30); } } else if (c.V > 1.5f) { c.Stuck = 0; c.Toot = Rnd(4, 8); }
            float v0 = c.V; c.V = Mathf.MoveTowards(c.V, want, (want > c.V ? 2.2f : 7) * dt); c.Lean = Mth.Damp(c.Lean, Mathf.Clamp((v0 - c.V) / Mathf.Max(dt, .001f) * .012f, -.03f, .05f), 6, dt); c.Off = Mathf.MoveTowards(c.Off, c.OffTo, (.25f + c.V * .35f) * dt); V2 was = c.P; float yaw = c.Yaw;
            if (c.Way == Way.Turn)
            {
                c.U += c.V * dt / c.TurnLen; if (c.U >= 1) { c.Way = Way.Lane; c.Road = c.ToRoad; c.S = c.ToS; c.Dir = c.ToDir; c.P = c.D; c.Off = 0; c.Rise = false; } else { c.P = Curve(c, c.U, out var d); yaw = d.Yaw; }
            }
            else if (c.Way == Way.Lane)
            {
                c.S += c.V * dt * c.Dir; c.T += dt; var r = G.C.Roads[c.Road]; c.P = LanePos(c.Road, Mathf.Clamp(c.S, 0, r.Length), c.Dir, c.Off, out var d); yaw = d.Yaw; Decide(c, r, d);
            }
            else { c.T += dt; if (c.T > c.Dur) { c.Way = Way.Lane; c.OffTo = 0; c.T = 0; c.Dur = Rnd(30, 90); } }
            // nobody gets pushed about: the last metre belongs to the lorry
            V2 q = c.P - truck; float ah = q.Dot(truckDir), ac = q.Dot(truckRight); if (ah > -5.4f && ah < 6.2f && Mathf.Abs(ac) < 2.5f) { float push = 2.5f - Mathf.Abs(ac); c.P += truckRight * ((ac < 0 ? -1 : 1) * push); c.Off += Mathf.Min(push, 1) * dt * 3; c.Off = Mathf.Min(c.Off, 2.5f); c.V = Mathf.Min(c.V, .8f); }
            c.Yaw += Mth.Angle(c.Yaw, yaw) * (1 - Mathf.Exp(-9 * dt)); Settle(c.P, c.Yaw, c.Make.Long * .33f, dt, ref c.Y, ref c.Pitch, ref c.Roll, c.Rise ? 2.4f : 14); c.Spin += c.V * dt / c.Make.Radius;
            if (far < 9 && c.V > 2.5f && c.T > c.Hushed) { c.Hushed = c.T + 9; Sound("traffic_pass", c.P, .8f, c.Make.Name == "tractor" ? .75f : Rnd(.92f, 1.1f), 40); } else if (c.T < c.Hushed - 10) c.Hushed = 0;
        }
        void Settle(V2 p, float yaw, float half, float dt, ref float y, ref float pitch, ref float roll, float rate)
        {
            V2 d = V2.Dir(yaw), r = d.Right; float f = FeetY(p + d * half), b = FeetY(p - d * half), l = FeetY(p - r * .6f), k = FeetY(p + r * .6f); y = Mth.Damp(y, (f + b) * .5f, rate, dt); pitch = Mth.Damp(pitch, -Mathf.Atan2(f - b, half * 2), 8, dt); roll = Mth.Damp(roll, Mathf.Atan2(k - l, 1.2f), 8, dt);
        }
        /// <summary>Straight on, round the corner, stop for a paper, or turn round because the road does.</summary>
        void Decide(Car c, Road r, V2 d)
        {
            float ahead = c.S + c.Dir * 6.5f; int here = SegOn(c.Road, Mathf.Clamp(c.S, 0, r.Length)); bool end = ahead < .5f || ahead > r.Length - .5f || !Open(SegOn(c.Road, Mathf.Clamp(ahead, 0, r.Length))); if (here >= 0) for (int pass = 0; pass < 2; pass++)
            {
                int seg = pass == 0 ? here : SegOn(c.Road, Mathf.Clamp(ahead, 0, r.Length)); if (seg < 0 || pass == 1 && seg == here) break; var ls = links[seg]; for (int i = 0; i < ls.Length; i++)
                {
                    var l = ls[i]; float to = (l.SFrom - c.S) * c.Dir; if (to < 3 || to > 7.5f && !end || !Open(l.To)) continue; if (!end && Noise.Hash((int)(c.S * .15f) + i * 31, c.Id, (int)(clock * .12f)) > .3f) continue; var o = G.C.Roads[G.C.Segments[l.To].RoadId]; bool fore = l.STo + 9 < o.Length && Open(SegOn(o.Id, l.STo + 8)), back = l.STo - 9 > 0 && Open(SegOn(o.Id, l.STo - 8)); if (!fore && !back) continue; int nd = fore && back ? (Rnd() < .5f ? 1 : -1) : fore ? 1 : -1; float ns = l.STo + nd * 5.5f; V2 q = LanePos(o.Id, ns, nd, 0, out var qd); if ((q - c.P).Len > 26) continue; TurnTo(c, c.P, V2.Dir(c.Yaw), q, qd, o.Id, ns, nd); return;
                }
            }
            if (end) { V2 q = LanePos(c.Road, Mathf.Clamp(c.S - c.Dir * .5f, .2f, r.Length - .2f), -c.Dir, 0, out var qd); TurnTo(c, c.P, V2.Dir(c.Yaw), q, qd, c.Road, Mathf.Clamp(c.S - c.Dir * .5f, .2f, r.Length - .2f), -c.Dir); c.B = c.P + V2.Dir(c.Yaw) * 5.4f; c.C = q - qd * 5.4f; c.TurnLen = 9; return; }
            if (c.T > c.Dur) { c.T = 0; if (r.HalfWidth > 3 && Rnd() < .5f && !r.Main) { c.Way = Way.Park; c.Off = c.OffTo = Mathf.Max(0, r.HalfWidth - LaneOf(r) - .75f); c.Dur = Rnd(12, 40); } else c.Dur = Rnd(20, 60); }
        }
        void DrawCar(Car c) { c.Seen = Vehicle(c.Make, c.P, c.Y, c.Yaw, c.Pitch + c.Lean, c.Roll, c.Spin, c.Way != Way.Park, c.Flash > 4 && Mathf.Sin(clock * 22) > 0, c.V, 1); }
        static readonly Color Warm = new(1, .72f, .38f), Beam = new(1, .88f, .66f), Red = new(1, .1f, .05f), Snowy = new(.93f, .96f, 1);
        bool Vehicle(Make m, V2 p, float y, float yaw, float pitch, float roll, float spin, bool lights, bool flash, float v, float scale, Matrix4x4[] keep = null)
        {
            var at = new Vector3(p.X, y, p.Z); float dist = (at - eye).magnitude; bool near = dist < shadowFar * 1.35f; if (dist > farCars + 40 || !InView(at + Vector3.up, near ? m.Long * .5f + 6 : m.Long * .6f)) return false;
            if (m.Low != null && dist > (tier >= 2 ? 34 : 16)) m = m.Low; var q = Quaternion.Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, roll * Mathf.Rad2Deg); float hum = v > .1f ? Mathf.Sin(clock * 31 + p.X) * .004f : 0; var r = Matrix4x4.TRS(at + Vector3.up * hum, q, new Vector3(scale, scale, scale)); Put(m.Body, r, near); if (m.Snow != null && !Thawed(p)) Put(m.Snow, r, near);
            var turn = Quaternion.Euler(spin * Mathf.Rad2Deg % 360, 0, 0); for (int i = 0; i < m.Wheel.Length; i++) { bool own = m.Wheel[i].Mesh.bounds.center.sqrMagnitude < .01f; Put(m.Wheel[i], own ? r * Matrix4x4.TRS(m.Axle[i], (m.Axle[i].x < 0 ? Quaternion.Euler(0, 180, 0) : Quaternion.identity) * (m.Axle[i].x < 0 ? Quaternion.Inverse(turn) : turn), Vector3.one) : About(r, m.Axle[i], turn), near); }
            if (!lights || dist > 150) return true; float dark = .35f + .65f * night, k = flash ? 1.9f : 1; V2 d = V2.Dir(yaw);
            for (int s = -1; s <= 1; s += 2) { var h = r.MultiplyPoint3x4(new Vector3(m.LightX * s, m.LightY, m.LightZ)); var e = (eye - h).normalized; float face = e.x * d.X + e.z * d.Z; if (face > .05f) Glow(h, (.32f + .55f * face) * k * scale, Beam, .55f * dark * k); var b = r.MultiplyPoint3x4(new Vector3(m.LightX * s, m.LightY + .08f, -m.LightZ + .02f)); if (face < -.05f) Glow(b, .3f - .2f * face, Red, .4f * dark); }
            if (dist < 90) { V2 a = p + d * ((m.LightZ + 3.3f) * scale); Pool(new Vector3(a.X, FeetY(a) + .07f, a.Z), 1.7f * scale, 3.6f * scale, yaw, Beam, .34f * dark * k); } return true;
        }

        // ---------------------------------------------------------------- trams, the number 9, the train
        sealed class Big { public bool On; public Make Make; public V2[] Pts; public float[] Len; public float S, V, Top, Wait, Y, Pitch, Roll, Yaw, Spin, Lane, Bell; public int Dir = 1; public V2 P; public float[] Stops; public int NextStop; public bool Tram; }
        readonly Big[] big = new Big[5]; Make tramMake, busMake, loco, tender, coach; int routeSegs = -1; bool planned;
        void InitBig() { tramMake = MakeOf("tram", 0); busMake = MakeOf("bus", 0); loco = MakeOf("loco", 0); tender = MakeOf("tender", 0); coach = MakeOf("coach", 0); }
        /// <summary>Works out who should be running: called when roads open, places thaw or the bus is bought.</summary>
        void Plan() { planned = false; }
        void Replan()
        {
            planned = true; if (G.R.S.Thawed[3] && tramMake != null && big[0] == null)
            {
                Road best = null; foreach (var r in G.C.Roads) if (r.Region == Region.City && (best == null || r.Length + (r.Main ? 60 : 0) > best.Length + (best.Main ? 60 : 0))) best = r; if (best != null && best.Length > 40) for (int i = 0; i < 3; i++) { var b = new Big { On = true, Tram = true, Make = tramMake, Pts = best.Pts, Len = best.Len, Lane = Mathf.Min(1.7f, LaneOf(best)), Top = 6.4f, Dir = i == 1 ? -1 : 1, S = best.Length * (.15f + i * .33f) }; Stops(b, 62); big[i] = b; }
            }
            if (G.R.T.Bus && busMake != null) { if (routeSegs != openSegs.Count) { routeSegs = openSegs.Count; var pts = Longest(); if (pts != null && pts.Length > 3) { var b = new Big { On = true, Make = busMake, Pts = pts, Lane = 1.8f, Top = 8.5f }; b.Len = new float[pts.Length]; for (int i = 1; i < pts.Length; i++) b.Len[i] = b.Len[i - 1] + (pts[i] - pts[i - 1]).Len; b.S = b.Len[^1] * .5f; if (big[3] != null) { float bd = 1e9f; for (int i = 0; i < pts.Length; i++) { float q = (pts[i] - big[3].P).Len2; if (q < bd) { bd = q; b.S = b.Len[i]; } } b.V = big[3].V; b.Dir = big[3].Dir; } Stops(b, 90); big[3] = b; } } } else { big[3] = null; routeSegs = -1; }
        }
        void Stops(Big b, float every) { int n = Mathf.Max(2, (int)(b.Len[^1] / every)); b.Stops = new float[n]; for (int i = 0; i < n; i++) b.Stops[i] = b.Len[^1] * (i + .5f) / n; b.Y = -999; }
        /// <summary>The longest way through roads that are open and join up: there and back again from the far end.</summary>
        V2[] Longest()
        {
            int n = G.C.Segments.Length; var from = new int[n]; var dist = new float[n]; int a = -1; float most = 0; var q = new Queue<int>(); var seen = new bool[n]; for (int i = 0; i < openSegs.Count; i++) { int s = openSegs[i]; if (seen[s]) continue; int far = Walk(s, from, dist, q); float d = 0; int e = Walk(far, from, dist, q); d = dist[e]; for (int k = 0; k < n; k++) if (dist[k] >= 0) seen[k] = true; if (d > most || a < 0) { most = d; a = far; } } if (a < 0) return null; int b = Walk(a, from, dist, q);
            var ids = new List<int>(); for (int k = b; k >= 0; k = from[k]) ids.Add(k); var pts = new List<V2>(); V2 last = G.C.Segments[ids[0]].Mid;
            for (int i = 0; i < ids.Count; i++)
            {
                var g = G.C.Segments[ids[i]]; var r = G.C.Roads[g.RoadId]; V2 next = i + 1 < ids.Count ? G.C.Segments[ids[i + 1]].Mid : i > 0 ? r.At(g.S0) : r.At(g.S1); float s0 = g.S0 + .5f, s1 = g.S1 - .5f; // enter near the last one and leave near the next one
                if (pts.Count > 0) { s0 = Near(r, g, pts[^1]); } else s0 = (r.At(g.S0) - next).Len2 > (r.At(g.S1) - next).Len2 ? g.S0 + 3 : g.S1 - 3; if (i + 1 < ids.Count) s1 = Near(r, g, NearPoint(ids[i + 1], next)); else s1 = Mathf.Abs(g.S0 - s0) > Mathf.Abs(g.S1 - s0) ? g.S0 + 3 : g.S1 - 3; int c = Mathf.Max(1, (int)(Mathf.Abs(s1 - s0) / 2)); for (int k = 0; k <= c; k++) { V2 p = r.At(Mathf.Lerp(s0, s1, k / (float)c)); if (pts.Count == 0 || (p - pts[^1]).Len2 > 1) pts.Add(p); }
            }
            for (int pass = 0; pass < 2; pass++) for (int i = 1; i < pts.Count - 1; i++) pts[i] = (pts[i - 1] + pts[i] * 2 + pts[i + 1]) * .25f; return pts.ToArray();
        }
        V2 NearPoint(int seg, V2 to) { var g = G.C.Segments[seg]; var r = G.C.Roads[g.RoadId]; V2 a = r.At(g.S0), b = r.At(g.S1); return V2.Lerp(a, b, .5f); }
        static float Near(Road r, Segment g, V2 p) { float best = 1e9f, at = g.S0; for (float s = g.S0; s <= g.S1; s += 1.5f) { float d = (r.At(s) - p).Len2; if (d < best) { best = d; at = s; } } return at; }
        int Walk(int start, int[] from, float[] dist, Queue<int> q)
        {
            for (int i = 0; i < dist.Length; i++) { dist[i] = -1; from[i] = -1; } q.Clear(); q.Enqueue(start); dist[start] = 0; int far = start; while (q.Count > 0) { int s = q.Dequeue(); if (dist[s] > dist[far]) far = s; var g = G.C.Segments[s]; foreach (int k in g.Next) if (k >= 0 && k < dist.Length && dist[k] < 0 && Open(k) && G.C.Segments[k].RoadId >= 0) { dist[k] = dist[s] + (G.C.Segments[k].S1 - G.C.Segments[k].S0); from[k] = s; q.Enqueue(k); } } return far;
        }
        static V2 On(V2[] pts, float[] len, float s, out V2 d) { int i = Array.BinarySearch(len, s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, pts.Length - 1); float l = len[i] - len[i - 1]; d = (pts[i] - pts[i - 1]).Unit; return V2.Lerp(pts[i - 1], pts[i], l > 1e-4f ? Mth.Clamp01((s - len[i - 1]) / l) : 0); }
        void StepBig(float dt)
        {
            if (!planned) Replan(); for (int i = 0; i < 4; i++)
            {
                var b = big[i]; if (b == null || !b.On) continue; bool lorry = false; V2 d0 = V2.Dir(b.Yaw); float gap = Clear(b.P + d0 * (b.Make.Long * .5f - 1.5f), d0, -2 - i, 4 + b.V * 1.6f, 1.05f, ref lorry), want = b.Top; if (gap < 90) want = Mathf.Min(want, Mathf.Max(0, gap * .9f)); if (lorry && gap < 3 && (b.Bell -= dt) < 0) { b.Bell = 6; Sound(b.Tram ? "tram_bell" : "car_horn", b.P, .7f, b.Tram ? 1 : .7f, 60); }
                if (b.Wait > 0) { b.Wait -= dt; want = 0; if (b.Wait <= 0 && b.Tram) Sound("tram_bell", b.P, .5f, 1, 55); } else { float to = 1e9f; foreach (float s in b.Stops) { float k = (s - b.S) * b.Dir; if (k > .2f && k < to) to = k; } if (to < 1e8f) want = Mathf.Min(want, Mathf.Sqrt(Mathf.Max(0, to) * 2 * 1.3f) + .12f); if (to < .5f && b.V < 1.4f) { b.Wait = Rnd(3, 6); b.S += b.Dir * .55f; } }
                b.V = Mathf.MoveTowards(b.V, want, (want > b.V ? 1.1f : 4) * dt); b.S += b.V * b.Dir * dt; float L = b.Len[^1], half = b.Make.Long * .5f; if (b.S > L - half || b.S < half) { b.S = Mathf.Clamp(b.S, half, L - half); b.Dir = -b.Dir; b.Wait = 4; b.V = 0; }
                // both ends follow the road, the body lies between them
                V2 p = On(b.Pts, b.Len, b.S, out var dc), f = On(b.Pts, b.Len, Mathf.Clamp(b.S + half * .6f * b.Dir, 0, L), out _), k2 = On(b.Pts, b.Len, Mathf.Clamp(b.S - half * .6f * b.Dir, 0, L), out _); V2 d = (f - k2).Unit; float lane = b.Lane; V2 at = (f + k2) * .5f + Left(d) * lane; bool jump = (at - b.P).Len > 12 || b.Y < -900; b.P = jump ? at : V2.Lerp(b.P, at, 1 - Mathf.Exp(-3 * dt - b.V * dt)); float dy = Mth.Angle(b.Yaw, d.Yaw); if (jump) { b.Yaw = d.Yaw; b.Y = G.Floor(b.P.X, b.P.Z); } else b.Yaw += dy * (1 - Mathf.Exp(-(b.Wait > 0 ? 1.4f : 5) * dt)); Settle(b.P, b.Yaw, half * .6f, dt, ref b.Y, ref b.Pitch, ref b.Roll, 9); b.Spin += b.V * dt / b.Make.Radius; Vehicle(b.Make, b.P, b.Y, b.Yaw, b.Pitch, b.Roll, b.Spin, true, false, b.V, 1);
                if (b.Tram && b.V > 2 && Rnd() < dt * .7f && EyeDist(b.P) < 90) { var top = new Vector3(b.P.X, b.Y + b.Make.Tall + .1f, b.P.Z); for (int s = 0; s < 5; s++) Puff(top, new Vector3(Rnd(-1.5f, 1.5f), Rnd(.2f, 1.6f), Rnd(-1.5f, 1.5f)), .05f, .02f, .35f, Spark, 1, 6, true); }
            }
            StepTrain(dt);
        }
        static readonly Color Spark = new(.65f, .85f, 1);
        // the 8.14: dug out, thawed, and only ninety days late. Into the tunnel, and later out of it again, backwards, because that is the timetable.
        sealed class RailCar { public Make Make; public Site Site; public float At, Y, Pitch; } readonly List<RailCar> train = new(); bool trainKnown, steaming; float trainS, trainV, trainWait = 6, chuff, tunnelAt; int trainDir = 1; V2 railFrom, railDir;
        void FindRails()
        {
            trainKnown = true; if (loco == null) return; Site engine = null, hole = null; foreach (var s in G.C.Sites) { if (s.Model == "loco") engine = s; if (s.Model == "tunnel_portal") hole = s; } if (engine == null) return;
            railFrom = engine.Pos; railDir = hole != null && (hole.Pos - engine.Pos).Len < 120 ? (hole.Pos - engine.Pos).Unit : V2.Dir(engine.Yaw); tunnelAt = hole != null ? (hole.Pos - engine.Pos).Dot(railDir) : 70; train.Add(new RailCar { Make = loco, Site = engine }); if (tender != null) train.Add(new RailCar { Make = tender, At = -loco.Long * .5f - tender.Long * .5f - .2f });
            foreach (var s in G.C.Sites) if (s.Model == "coach" && coach != null) { float at = (s.Pos - railFrom).Dot(railDir); if (at < -4 && at > -120) train.Add(new RailCar { Make = coach, Site = s, At = at }); }
        }
        void StepTrain(float dt)
        {
            if (!trainKnown) FindRails(); if (train.Count == 0) return; if (!Out(train[0].Site) || !G.R.S.Thawed[2]) { for (int i = 1; i < train.Count; i++) { var w = train[i]; if (w.Site != null) continue; V2 q = railFrom + railDir * w.At; Vehicle(w.Make, q, G.C.Ground(q.X, q.Z) + .1f, railDir.Yaw, 0, 0, 0, false, false, 0, 1); } return; } /* the tender is ours from the start: World leaves it out, or there would be two */ float back = train[^1].At, away = tunnelAt - back + 14;
            if (!steaming) { steaming = true; trainWait = 9; trainS = 0; trainV = 0; trainDir = 1; } for (int i = 0; i < train.Count; i++) if (train[i].Site != null && G.World) { var o = G.World.SiteObject(train[i].Site.Id); if (o && o.activeSelf) o.SetActive(false); }
            V2 nose = railFrom + railDir * Mathf.Min(trainS, tunnelAt); if (trainWait > 0) { trainWait -= dt; if (trainWait <= 0) Sound("train_whistle", nose, 1, 1, 340); } else { float left = trainDir > 0 ? away - trainS : trainS; float top = trainDir > 0 ? 11 : Mathf.Min(6, Mathf.Sqrt(Mathf.Max(0, left) * .9f) + .2f); trainV = Mathf.MoveTowards(trainV, top, (trainDir > 0 ? .7f : 1.4f) * dt); trainS += trainV * trainDir * dt; if (left < .15f) { trainS = trainDir > 0 ? away : 0; trainV = 0; trainWait = trainDir > 0 ? 26 : 20; trainDir = -trainDir; } }
            for (int i = 0; i < train.Count; i++)
            {
                var c = train[i]; float at = c.At + trainS; if (at > tunnelAt + c.Make.Long * .55f) continue; float h = c.Make.Long * .3f; V2 a = railFrom + railDir * Mathf.Min(at + h, tunnelAt - 1), b = railFrom + railDir * Mathf.Min(at - h, tunnelAt - 1); float ya = G.C.Ground(a.X, a.Z), yb = G.C.Ground(b.X, b.Z); V2 p = railFrom + railDir * at; Vehicle(c.Make, p, (ya + yb) * .5f + .1f, railDir.Yaw, -Mathf.Atan2(ya - yb, h * 2), 0, trainS / Mathf.Max(.3f, c.Make.Radius), i == 0, false, trainV, 1);
            }
            if (trainS < tunnelAt && (chuff -= dt * (trainV > .2f ? trainV * .7f + .6f : .6f)) < 0) { chuff = 1; V2 p = railFrom + railDir * (trainS + loco.Long * .3f); if (EyeDist(p) < 260) { var c = G.At(p, loco.Tall + .2f); float drag = trainV * trainDir * .12f; if (G.Fx) G.Fx.Burst("steam", c, 3.2f); for (int i = 0; i < 2; i++) Puff(c, new Vector3(Rnd(-.4f, .4f) - railDir.X * drag, Rnd(1.8f, 3), Rnd(-.4f, .4f) - railDir.Z * drag), .5f, 2.6f, 3.4f, Snowy, .5f, -.2f); if (trainV > .3f) Sound("chuff", p, .5f, .9f + trainV * .02f, 90); } }
        }

        // ---------------------------------------------------------------- hired drivers
        sealed class Hired { public bool On; public V2 P; public float Yaw, Y, Pitch, Roll, Spin, V, Spray, Label, Wave; public Make Make; public Part Blade; public uint Paint; }
        readonly List<Hired> hired = new(); static readonly uint[] CrewPaint = { 0x2F5C86, 0x4B6B46, 0x8C2F45, 0x5A5F8C };
        void StepDrivers(float dt)
        {
            var list = G.R.S.Drivers; if (list == null) return; while (hired.Count < list.Count) { int i = hired.Count; uint paint = CrewPaint[i % CrewPaint.Length]; string n = Models.Has("truck") ? "truck" : Models.Has("truck_body") ? "truck_body" : "van"; hired.Add(new Hired { Paint = paint, Make = CrewLorry(n, paint), Blade = PartOf("blade_1") ?? PartOf("blade_2"), Y = -999 }); }
            for (int i = 0; i < hired.Count; i++)
            {
                var h = hired[i]; h.On = false; if (i >= list.Count) continue; var d = list[i]; if (d.Path == null || d.Path.Length < 8 || d.Yaw == null || d.Yaw.Length < d.Path.Length || h.Make == null) continue; float at = Mathf.Clamp(d.At, 0, d.Path.Length - 1.001f); int k = (int)at; float t = at - k; V2 p = V2.Lerp(d.Path[k], d.Path[k + 1], t); float yaw = d.Yaw[k] + Mth.Angle(d.Yaw[k], d.Yaw[k + 1]) * t; if (d.Back) yaw += Mathf.PI;
                h.V = dt > 1e-4f ? Mathf.Clamp((p - h.P).Len / dt, 0, 14) : h.V; bool jump = (p - h.P).Len > 8 || h.Y < -900; h.On = true; h.P = p; h.Yaw = jump ? yaw : h.Yaw + Mth.Angle(h.Yaw, yaw) * (1 - Mathf.Exp(-12 * dt)); if (jump) h.Y = FeetY(p); Settle(p, h.Yaw, 1.6f, dt, ref h.Y, ref h.Pitch, ref h.Roll, 12); h.Spin += h.V * dt / .47f; const float K = .84f; bool seen = Vehicle(h.Make, p, h.Y, h.Yaw, h.Pitch, h.Roll, h.Spin, true, false, h.V, K); if (!seen) continue;
                V2 dir = V2.Dir(h.Yaw); bool near = EyeDist(p) < shadowFar * 1.3f; if (h.Blade != null) Put(h.Blade, Matrix4x4.TRS(new Vector3(p.X, h.Y, p.Z), Quaternion.Euler(h.Pitch * D, h.Yaw * D, 0), new Vector3(K, K, K)) * Matrix4x4.Translate(BladeAt(h.Blade)), near);
                if (h.V > 1 && EyeDist(p) < 110 && (h.Spray -= dt * h.V) < 0) { h.Spray = .55f; V2 e = p + dir * 3.5f + dir.Right * .9f; var o = G.At(e, .25f); for (int s = 0; s < 3; s++) Puff(o, new Vector3(dir.Right.X * Rnd(1.6f, 3.4f) + dir.X * 1.4f, Rnd(1, 2.3f), dir.Right.Z * Rnd(1.6f, 3.4f) + dir.Z * 1.4f), .16f, .75f, .85f, Snowy, .55f, 4.5f); }
                // who is that
                h.Label -= dt; h.Wave -= dt; if (TruckDist(p) < 17 && h.Wave < 0) { h.Wave = 25; Sound("horn_1", p, .45f, 1.18f, 40); Named(d.Name, h); } else if (h.Label < 0 && Pointed(new Vector3(p.X, h.Y + 1.3f, p.Z), 3)) Named(d.Name, h);
            }
        }
        void Named(string name, Hired h) { h.Label = 1.7f; if (G.UI && !string.IsNullOrEmpty(name)) G.UI.Pop(new Vector3(h.P.X, h.Y + 3.4f, h.P.Z), name, new Color(1, .95f, .82f), .9f); }
        /// <summary>Is the pointer (or finger) on this.</summary>
        bool Pointed(Vector3 at, float r)
        {
            if (!cam || !G.Inp || !G.Playing || G.Inp.Pad) return false; var s = cam.WorldToScreenPoint(at); if (s.z < 1) return false; var p = G.Inp.Point; float size = r / s.z / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.pixelHeight * .5f; float x = s.x - p.x, y = s.y - p.y; return x * x + y * y < size * size;
        }
        static Vector3 BladeAt(Part blade) => blade.Mesh.bounds.center.z > 2 ? Vector3.zero : new Vector3(0, 0, 4.1f - blade.Mesh.bounds.max.z);
        /// <summary>A lorry like Maureen, in somebody else's colours: whatever is amber on her becomes theirs.</summary>
        Make CrewLorry(string n, uint paint)
        {
            if (n == "van") return MakeOf(n, paint); if (!Models.Has(n)) return null; var bb = Models.Bound(n); var m = new Make { Name = n, Paint = paint, Long = bb.size.z, Wide = bb.size.x, Tall = bb.size.y, Wheel = Array.Empty<Part>(), Axle = Array.Empty<Vector3>() }; var q = new Models.Batch(); uint pr = paint >> 16 & 255, pg = paint >> 8 & 255, pb = paint & 255;
            foreach (var p in Models.Find(n).Parts)
            {
                if (Models.Special(p.Node) || p.Node.StartsWith("wheel") || p.Node == "cat") continue; var v = (Models.Vert[])p.V.Clone(); for (int i = 0; i < v.Length; i++) { uint c = v[i].C, u = v[i].U; if ((u & 255) != 7) continue; float r = c & 255, g = c >> 8 & 255, b = c >> 16 & 255; if (r > 110 && r > b * 2.6f && g > r * .38f && g < r * .78f) { float k = r / 232f; v[i].C = (uint)Mathf.Min(255, pr * k) | (uint)Mathf.Min(255, pg * k) << 8 | (uint)Mathf.Min(255, pb * k) << 16 | c & 0xFF000000; } } q.Add(new Models.Part { Node = p.Node, V = v, I = p.I, B = p.B, Painted = p.Painted }, Matrix4x4.identity, paint);
            }
            m.Body = PartOf(q.Build("crew_" + n + paint)); string far = n.EndsWith("_far") ? "_far" : ""; if (far == "" && Models.Has(n + "_far")) m.Low = CrewLorry(n + "_far", paint); { var front = PartOf("wheel" + far) ?? PartOf("wheel"); var rear = PartOf("wheel_rear" + far) ?? front; if (front != null) { m.Radius = .55f; m.Wheel = new[] { front, front, rear, rear }; m.Axle = new[] { new Vector3(-1, .55f, 2.15f), new Vector3(1, .55f, 2.15f), new Vector3(-1, .55f, -1.75f), new Vector3(1, .55f, -1.75f) }; } } m.LightY = 1.15f; m.LightX = .8f; m.LightZ = 3.4f; return m;
        }
    }
}
