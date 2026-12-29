using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>Sheep, dogs, hens, deer, robins, crows, butterflies, bees, and a penguin nobody has explained.</summary>
    public sealed partial class Life
    {
        enum Pet : byte { Sheep, Lamb, Dog, Hen, Deer, Robin, Crow, Penguin }
        sealed class Fur { public Part Body, Head, Tail, WingL, WingR, LegFL, LegFR, LegBL, LegBR; public Vector3 Neck, Rump, HipF, HipB; public float SideL = 1, High; public bool Split; }
        sealed class Beast { public Pet Pet; public Fur Fur; public V2 P, Home, Goal; public float Yaw, Y, T, Dur, Phase, Speed, Seed, Scale, Head, HeadTo, Turn, Air, AirTo, Cool, Range; public int Act, Site = -1, Owner = -1; public bool Gone; public Vector3 V; }
        readonly List<Beast> beasts = new(); readonly Dictionary<Pet, Fur> furs = new();
        static readonly string[] PetModel = { "sheep", "sheep", "dog", "hen", "deer", "robin", "crow", "penguin" };
        Fur FurOf(Pet p)
        {
            if (furs.TryGetValue(p, out var f)) return f; string n = PetModel[(int)p]; furs[p] = null; if (!Models.Has(n)) return null; f = new Fur { Body = PartOf(n, "body"), Head = PartOf(n, "head"), Tail = PartOf(n, "tail"), WingL = PartOf(n, "wing_l"), WingR = PartOf(n, "wing_r"), LegFL = PartOf(n, "leg_fl"), LegFR = PartOf(n, "leg_fr"), LegBL = PartOf(n, "leg_bl"), LegBR = PartOf(n, "leg_br") }; f.Split = f.Body != null; if (!f.Split) { f.Body = PartOf(n); f.Head = f.Tail = f.WingL = f.WingR = null; } if (f.Body == null) return null;
            var b = Models.Bound(n); f.High = b.max.y; var body = f.Body.Mesh.bounds; if (f.Head != null) { var h = f.Head.Mesh.bounds; f.Neck = new Vector3(0, Mathf.Lerp(h.min.y, h.center.y, .3f), Mathf.Lerp(h.min.z, h.center.z, .35f)); } if (f.Tail != null) { var t = f.Tail.Mesh.bounds; f.Rump = new Vector3(0, Mathf.Lerp(t.center.y, t.max.y, .6f), t.max.z - .02f); } if (f.WingL != null) f.SideL = f.WingL.Mesh.bounds.center.x >= 0 ? 1 : -1;
            if (f.LegFL != null) f.HipF = new Vector3(0, f.LegFL.Mesh.bounds.max.y - .04f, f.LegFL.Mesh.bounds.center.z); if (f.LegBL != null) f.HipB = new Vector3(0, f.LegBL.Mesh.bounds.max.y - .04f, f.LegBL.Mesh.bounds.center.z); furs[p] = f; return f;
        }
        Beast Born(Pet p, V2 at, float scale, float range)
        {
            var fur = FurOf(p); if (fur == null) return null; var b = new Beast { Pet = p, Fur = fur, P = at, Home = at, Goal = at, Yaw = Rnd(-3.1f, 3.1f), Seed = Rnd(), Scale = scale * Rnd(.93f, 1.07f), Dur = Rnd(1, 8), Phase = Rnd(0, 6), Range = range, Y = FeetY(at) }; beasts.Add(b); return b;
        }
        V2 Clearing(V2 near, float r, uint salt, bool offRoad = true) { for (int k = 0; k < 24; k++) { float a = Noise.Hash(k, (int)salt, 5) * 6.283f, d = Mathf.Sqrt(Noise.Hash(k, (int)salt, 6)) * r; V2 p = near + new V2(Mathf.Sin(a), Mathf.Cos(a)) * d; if (p.X < 8 || p.Z < 8 || p.X > S - 8 || p.Z > S - 8) continue; int b = BlockAt(p); if (b == 1 || offRoad && b == 2) continue; if (Mathf.Abs(G.C.Ground(p.X + 1.5f, p.Z) - G.C.Ground(p.X - 1.5f, p.Z)) > 1.3f || Mathf.Abs(G.C.Ground(p.X, p.Z + 1.5f) - G.C.Ground(p.X, p.Z - 1.5f)) > 1.3f) continue; if (offRoad && G.C.SurfaceAt(p.X, p.Z) == Surf.Ice) continue; return p; } return near; }

        void InitBeasts() { }
        void RebuildBeasts()
        {
            beasts.Clear(); rng = 0x1234567; float few = tier <= 0 ? .5f : 1; var c = G.C;
            // sheep: a flock by the fold and one or two in every field that has room
            Vector2[] fields = { new(248, 118), new(420, 236), new(470, 330), new(196, 250), new(690, 300), new(520, 470), new(200, 468), new(760, 420) };
            for (int i = 0; i < fields.Length; i++) { V2 at = Clearing(new V2(fields[i].x, fields[i].y), 40, (uint)(i * 77 + 9)); int n = Mathf.RoundToInt((i == 6 ? 9 : 5 + Hash(i, 41) * 4) * few); for (int k = 0; k < n; k++) { V2 p = Clearing(at, 9, (uint)(i * 131 + k * 17 + 3)); if ((p - at).Len < 14) Born(Pet.Sheep, p, 1, 9); } for (int k = 0; k < 3; k++) { var l = Born(Pet.Lamb, Clearing(at, 8, (uint)(i * 91 + k * 7 + 11)), .52f, 8); if (l != null) l.Gone = true; } }
            // deer where the trees start
            Vector2[] edge = { new(150, 330), new(404, 540), new(230, 560), new(480, 610), new(360, 800), new(560, 300) }; for (int i = 0; i < edge.Length; i++) { V2 at = Clearing(new V2(edge[i].x, edge[i].y), 34, (uint)(i * 57 + 201)); for (int k = 0; k < (i % 2 == 0 ? 3 : 2); k++) Born(Pet.Deer, Clearing(at, 7, (uint)(i * 37 + k * 5 + 301)), k == 2 ? .72f : 1, 11); }
            // crows sit about in committees
            for (int i = 0; i < 12; i++) { var seg = c.Segments[(int)(Hash(i, 51) * 9973) % c.Segments.Length]; V2 at = Clearing(seg.Mid, 16, (uint)(i * 23 + 401)); int n = 3 + (int)(Hash(i, 52) * 4); for (int k = 0; k < n; k++) Born(Pet.Crow, Clearing(at, 4, (uint)(i * 19 + k * 3 + 501)), 1, 4); }
            // one robin to every few front doors, a hen or three behind them, and a dog
            for (int i = 0; i < c.Sites.Length; i++)
            {
                var s = c.Sites[i]; float h = Hash(i, 61); if (s.Region == Region.Station) continue; if (h < .3f || s.Kind is SiteKind.PostBox or SiteKind.PhoneBox or SiteKind.Bench) { var b = Born(Pet.Robin, s.Pos, 1, 5); if (b != null) { b.Site = i; b.Act = 0; } }
                if (s.Region <= Region.Lake && s.Kind == SiteKind.House && Hash(i, 62) < .4f) { V2 at = Clearing(s.Pos - V2.Dir(s.Yaw) * (s.HZ + 2), 5, (uint)(i * 29 + 7)); for (int k = 0; k < 3; k++) { var b = Born(Pet.Hen, Clearing(at, 3, (uint)(i * 31 + k)), 1, 4); if (b != null) b.Site = i; } }
                if (s.Kind is SiteKind.House or SiteKind.Pub or SiteKind.Depot && Hash(i, 63) < .3f) { var b = Born(Pet.Dog, s.Pos + V2.Dir(s.Yaw) * (s.HZ + 1.6f), 1, 9); if (b != null) b.Site = i; }
            }
            for (int i = 0; i < 6; i++) { var b = Born(Pet.Dog, new V2(-50, -50), Hash(i, 71) < .4f ? .72f : 1, 3); if (b != null) { b.Owner = 0; b.Gone = true; } } // these belong to whoever is out for a walk
            var pen = Born(Pet.Penguin, Clearing(c.LakeRX > 1 ? c.LakeCentre + new V2(c.LakeRX * .5f, 0) : c.Start, 20, 801, false), 1, 14); if (pen != null) pen.Cool = 5; InitWings(); foreach (var b in beasts) Hide(b);
        }
        /// <summary>Animals of a place come out with it.</summary>
        void Hide(Beast b) { if (b.Pet == Pet.Lamb) b.Gone = !Thawed(b.Home); else if (b.Site >= 0 && b.Pet != Pet.Robin) b.Gone = !Out(G.C.Sites[b.Site]); }
        void ThawBeasts(int r) { foreach (var b in beasts) { bool g = b.Gone; Hide(b); if (g && !b.Gone) b.Phase = 0; } }
        void HonkBeasts() { foreach (var b in beasts) if (!b.Gone && TruckDist(b.P) < 60) Startle(b, 1.3f); }
        void Startle(Beast b, float much)
        {
            V2 away = (b.P - truck).Unit; switch (b.Pet)
            {
                case Pet.Crow: if (b.Air < .1f && b.AirTo < .1f) { b.AirTo = Rnd(9, 17); b.V = new Vector3(away.X * 5 + Rnd(-2, 2), 3, away.Z * 5 + Rnd(-2, 2)); b.T = 0; b.Dur = Rnd(9, 20); Sound("crow", b.P, .5f, Rnd(.9f, 1.15f), 70); } break;
                case Pet.Robin: if (b.Act == 0) { b.Act = 1; b.T = 0; b.Cool = Rnd(6, 14); } break;
                case Pet.Penguin: b.Act = 5; b.T = 0; b.Dur = 2.6f; Sound("penguin", b.P, .7f, Rnd(.95f, 1.1f), 70); break;
                case Pet.Dog: b.Act = 3; b.T = 0; b.Dur = 2.2f; Sound("dog_bark", b.P, .55f, b.Scale < .85f ? 1.35f : Rnd(.9f, 1.05f), 60); break;
                default: b.Act = 2; b.T = 0; b.Dur = Rnd(1.4f, 2.6f) * much; b.Goal = b.P + away * Rnd(6, 13) + away.Right * Rnd(-5, 5); if (b.Pet == Pet.Hen) Sound("hen", b.P, .5f, Rnd(.9f, 1.2f), 40); else if (b.Pet is Pet.Sheep or Pet.Lamb && Rnd() < .35f) Sound("sheep", b.P, .5f, b.Pet == Pet.Lamb ? 1.5f : Rnd(.9f, 1.1f), 60); break;
            }
        }
        float hideT; int dogAt;
        void StepBeasts(float dt)
        {
            if ((hideT -= dt) < 0) { hideT = 1.5f; foreach (var b in beasts) if (b.Gone && b.Owner < 0) Hide(b); }
            // walking dogs: one for each stroller who has one
            dogAt = 0; for (int i = 0; i < beasts.Count; i++) { var b = beasts[i]; if (b.Owner < 0) continue; Person who = null; int seen = 0; for (int k = 0; k < folk.Length; k++) if (folk[k].On && folk[k].Dog && seen++ == dogAt) { who = folk[k]; break; } dogAt++; if (who == null || !who.Dog) { b.Gone = true; continue; } if (b.Gone || (b.P - who.P).Len > 14) { b.P = who.P; b.Y = who.Y; } b.Gone = false; b.Home = who.P + V2.Dir(who.Yaw) * (.5f + Mathf.Sin(clock * .5f + b.Seed * 9)) + V2.Dir(who.Yaw).Right * (.75f * who.Side * -1); }
            for (int i = 0; i < beasts.Count; i++) { var b = beasts[i]; if (b.Gone) continue; float d = TruckDist(b.P); if (d > farFolk + 50) continue; StepBeast(b, d, dt); DrawBeast(b); } StepWings(dt);
        }
        void StepBeast(Beast b, float d, float dt)
        {
            b.T += dt; b.Cool -= dt; float want = 0, look = 0; bool hop = false; V2 face = V2.Dir(b.Yaw); V2 rel = b.P - truck; float ah = rel.Dot(truckDir), ac = rel.Dot(truckRight); bool danger = ah > -5 && ah < 7 + Mathf.Max(0, truckSpeed) * .9f && Mathf.Abs(ac) < bladeHalf + .6f; float shy = b.Pet switch { Pet.Deer => 24, Pet.Crow => 15, Pet.Hen => 9, Pet.Sheep => 9, Pet.Lamb => 11, Pet.Robin => 7, _ => 0 };
            if ((danger || d < shy && Mathf.Abs(truckSpeed) > .7f) && b.Act != 2 && b.Cool < 3) { if (b.Pet is Pet.Dog or Pet.Penguin) { if (danger) { b.Act = 2; b.T = 0; b.Dur = .8f; b.Goal = b.P + truckRight * ((ac < 0 ? -1 : 1) * 5); } } else Startle(b, 1); }
            if (b.Pet == Pet.Crow) { Crow(b, dt); return; } if (b.Pet == Pet.Robin) { Robin(b, d, dt); return; }
            if (b.Owner >= 0) { V2 to = b.Home - b.P; float l = to.Len; if (l > .3f) { face = to; want = Mathf.Min(4.5f, .4f + l * 2.2f); } if (b.Act == 3 && b.T > b.Dur) b.Act = 0; }
            else switch (b.Act)
            {
                case 0: // stands, chews, looks
                    if (b.T > b.Dur) { b.T = 0; float r = Rnd(); if (b.Pet == Pet.Penguin && b.Cool < 0 && d > farFolk * .9f && !InView(b.P, 4)) { b.Cool = 60; Elsewhere(b); } if (r < .5f) { for (int k = 0; k < 5; k++) { float a = Rnd(0, 6.28f); V2 p = b.Home + new V2(Mathf.Sin(a), Mathf.Cos(a)) * Rnd(1, b.Range); if (BlockAt(p) == 0 || b.Pet == Pet.Penguin && BlockAt(p) != 1) { b.Goal = p; b.Act = 1; b.Dur = Rnd(3, 9); break; } } } else { b.HeadTo = b.Pet is Pet.Deer or Pet.Penguin ? 0 : r < .85f ? 1 : 0; b.Dur = Rnd(2, 7); if (b.Pet == Pet.Dog && d < 26 && b.Cool < 0) { b.Cool = Rnd(9, 22); Startle(b, 1); } if (b.Pet is Pet.Sheep && d < 34 && Rnd() < .16f) Sound("sheep", b.P, .4f, Rnd(.85f, 1.1f), 45); if (b.Pet == Pet.Hen && d < 20 && Rnd() < .2f) Sound("hen", b.P, .3f, Rnd(.9f, 1.2f), 25); } } break;
                case 1: { V2 to = b.Goal - b.P; if (to.Len < .3f || b.T > b.Dur) { b.Act = 0; b.T = 0; b.Dur = Rnd(2, 8); } else { face = to; want = b.Pet switch { Pet.Sheep => .55f, Pet.Lamb => 1.8f, Pet.Dog => 2.6f, Pet.Hen => .5f, Pet.Deer => .8f, _ => .42f }; hop = b.Pet == Pet.Lamb; } b.HeadTo = 0; break; }
                case 2: { V2 to = b.Goal - b.P; face = to; want = b.Pet switch { Pet.Deer => 8.5f, Pet.Sheep => 3.6f, Pet.Lamb => 4.2f, Pet.Hen => 2.8f, Pet.Dog => 5, _ => 1.7f }; hop = b.Pet is Pet.Deer or Pet.Lamb; b.HeadTo = 0; if (b.T > b.Dur || to.Len < .5f) { b.Act = 0; b.T = 0; b.Dur = Rnd(1, 3); b.Cool = 3; if ((b.P - b.Home).Len > 40) b.Home = b.P; } break; }
                case 3: face = truck - b.P; b.HeadTo = -.35f; if (b.T > b.Dur) { b.Act = 0; b.T = 0; } break;
                case 5: face = truck - b.P; if (b.T > b.Dur) { b.Act = 0; b.T = 0; } break;
            }
            if (b.Act == 0 && d < 40 && b.Pet is not Pet.Hen) { face = b.Pet is Pet.Penguin or Pet.Dog ? truck - b.P : face; float a = Mth.Angle(b.Yaw, (truck - b.P).Yaw); if (b.HeadTo < .5f && Mathf.Abs(a) < 2) look = Mathf.Clamp(a, -1, 1); if (b.Pet == Pet.Deer) b.HeadTo = 0; }
            b.Turn = Mth.Damp(b.Turn, look, 4, dt); b.Head = Mth.Damp(b.Head, b.HeadTo, 3.5f, dt); b.Speed = Mathf.MoveTowards(b.Speed, want, (b.Pet == Pet.Deer ? 12 : 6) * dt); if (face.Len2 > .01f) b.Yaw += Mth.Angle(b.Yaw, face.Yaw) * (1 - Mathf.Exp(-(b.Speed > 2 ? 7 : 3.5f) * dt)); V2 step = b.P + V2.Dir(b.Yaw) * (b.Speed * dt); if (BlockAt(step) != 1) b.P = step; else { b.Goal = b.Home; if (b.Speed > 0) b.Yaw += 2.4f * dt; }
            rel = b.P - truck; ah = rel.Dot(truckDir); ac = rel.Dot(truckRight); if (ah > -4.4f && ah < 5.2f && Mathf.Abs(ac) < bladeHalf) b.P += truckRight * ((ac < 0 ? -1 : 1) * (bladeHalf - Mathf.Abs(ac)));
            float stride = b.Pet switch { Pet.Deer => 2.6f, Pet.Sheep => 5, Pet.Lamb => 6, Pet.Dog => 6, Pet.Hen => 16, _ => 14 }; b.Phase += b.Speed * dt * stride; b.Air = hop ? Mathf.Abs(Mathf.Sin(b.Phase * (b.Pet == Pet.Deer ? .5f : .8f))) * Mathf.Min(1, b.Speed * .3f) * (b.Pet == Pet.Deer ? .75f : .3f) : Mathf.MoveTowards(b.Air, 0, 2 * dt); b.Y = Mth.Damp(b.Y, FeetY(b.P), 9, dt);
        }
        void Elsewhere(Beast b) { for (int k = 0; k < 12; k++) { if (openSegs.Count == 0) return; var g = G.C.Segments[openSegs[(int)(Rnd() * openSegs.Count) % openSegs.Count]]; float d = TruckDist(g.Mid); if (d < farFolk * .6f || d > farFolk * 1.6f) continue; V2 p = Clearing(g.Mid, 14, (uint)(clock * 10), false); if (InView(p, 4)) continue; b.P = b.Home = b.Goal = p; b.Y = FeetY(p); return; } }
        void Crow(Beast b, float dt)
        {
            if (b.AirTo > 0)
            {
                float ang = clock * .55f + b.Seed * 6.28f; var goal = new Vector3(b.Home.X + Mathf.Sin(ang) * (12 + b.Seed * 9), 0, b.Home.Z + Mathf.Cos(ang) * (12 + b.Seed * 9)); bool land = b.T > b.Dur && TruckDist(b.Home) > 24; if (land) goal = new Vector3(b.Goal.X, 0, b.Goal.Z); var to = new Vector3(goal.x - b.P.X, 0, goal.z - b.P.Z); float l = to.magnitude; to = to / Mathf.Max(l, .01f) * Mathf.Min(7, 1.2f + l); float k = 1 - Mathf.Exp(-1.6f * dt); b.V.x += (to.x - b.V.x) * k; b.V.z += (to.z - b.V.z) * k; b.P += new V2(b.V.x, b.V.z) * dt; float up = land ? Mathf.Min(b.AirTo, l * .7f) : b.AirTo; b.Air = Mathf.MoveTowards(b.Air, up, (land ? 3.2f : 4.6f) * dt); if (b.V.x * b.V.x + b.V.z * b.V.z > .2f) b.Yaw += Mth.Angle(b.Yaw, Mathf.Atan2(b.V.x, b.V.z)) * (1 - Mathf.Exp(-5 * dt)); if (land && l < .4f && b.Air < .1f) { b.AirTo = 0; b.Air = 0; b.T = 0; b.Dur = Rnd(2, 6); b.Speed = 0; } b.Phase += dt * (b.Air < b.AirTo - .5f ? 17 : 10); b.Y = Mth.Damp(b.Y, FeetY(b.P), 5, dt); return;
            }
            if (b.T > b.Dur) { b.T = 0; b.Dur = Rnd(1.5f, 5); b.HeadTo = Rnd() < .6f ? 1 : 0; if (Rnd() < .4f) { float a = Rnd(0, 6.28f); b.Goal = b.Home + new V2(Mathf.Sin(a), Mathf.Cos(a)) * Rnd(.4f, 2.6f); b.Speed = 1; } } if (b.Speed > 0) { V2 to = b.Goal - b.P; if (to.Len < .1f) { b.Speed = 0; b.Air = 0; } else { b.Yaw += Mth.Angle(b.Yaw, to.Yaw) * (1 - Mathf.Exp(-9 * dt)); b.P += to.Unit * Mathf.Min(to.Len, .9f * dt); b.Phase += dt * 9; b.Air = Mathf.Abs(Mathf.Sin(b.Phase)) * .07f; } } b.Head = Mth.Damp(b.Head, b.HeadTo * (.6f + .4f * Mathf.Sin(clock * 7 + b.Seed * 9)), 9, dt); b.Y = Mth.Damp(b.Y, FeetY(b.P), 9, dt);
        }
        void Robin(Beast b, float d, float dt)
        {
            // sits on top of its thing, comes down for a crumb, goes back up
            var s = b.Site >= 0 ? G.C.Sites[b.Site] : null; if (s == null) return; if (b.Dur < 100) { var bb = Models.Has(s.Model) ? Models.Bound(s.Model) : new Bounds(Vector3.up, Vector3.one * 2); b.Range = Mathf.Min(bb.max.y * s.Scale, 9) - .03f; bool roof = s.Kind is SiteKind.House or SiteKind.Shop or SiteKind.Pub or SiteKind.Church or SiteKind.School or SiteKind.Hotel; b.Dur = 1000; if (roof) { b.Range = -1; } b.Goal = s.Pos + V2.Dir(s.Yaw) * (s.HZ + .8f) + V2.Dir(s.Yaw).Right * Rnd(-1.5f, 1.5f); b.Home = roof ? b.Goal : s.Pos; b.P = b.Home; }
            float hop = Mathf.Repeat(clock * .5f + b.Seed * 7, 1) < .16f ? Mathf.Sin(Mathf.Repeat(clock * .5f + b.Seed * 7, 1) / .16f * Mathf.PI) * .06f : 0; float floor = Mathf.Max(FeetY(b.P), b.Range > 0 && (b.P - s.Pos).Len < .6f ? G.Floor(s.Pos.X, s.Pos.Z) + b.Range : -999);
            if (b.Act == 1) { V2 to = b.Goal - b.P; float l = to.Len, t = Mathf.Clamp01(b.T / 1.1f); b.P += to * (1 - Mathf.Exp(-4 * dt)); b.Yaw = l > .05f ? to.Yaw : b.Yaw; b.Phase += dt * 34; b.Air = Mathf.Sin(t * Mathf.PI) * 1.4f; if (t >= 1) { b.Act = 0; b.Air = 0; (b.Goal, b.Home) = (b.Home, b.Goal); b.P = b.Home; b.T = 0; } }
            else { b.Air = hop; if (hop > 0 && Rnd() < dt * 3) b.Yaw += Rnd(-1.4f, 1.4f); if (b.T > 7 + b.Seed * 9) { b.T = 0; b.Act = 1; if (d < 30) Sound("robin", b.P, .35f, Rnd(.95f, 1.1f), 30); } }
            b.Y = b.Act == 1 ? Mth.Damp(b.Y, floor, 5, dt) : Mth.Damp(b.Y, floor, 16, dt); b.Head = Mth.Damp(b.Head, Mathf.Sin(clock * 1.7f + b.Seed * 40) > .6f ? .8f : 0, 12, dt);
        }
        void DrawBeast(Beast b)
        {
            var at = new Vector3(b.P.X, b.Y + b.Air, b.P.Z); float dist = (at - eye).magnitude; bool small = b.Pet is Pet.Robin or Pet.Hen or Pet.Crow, near = dist < (small ? 26 : shadowFar); if (dist > (small ? 90 : farFolk + 40) || !InView(at + Vector3.up * .4f, near ? 4 : 1.2f)) return; var f = b.Fur; float s = Mathf.Sin(b.Phase), mv = Mathf.Min(1, b.Speed * .7f), roll = 0, pitch = 0, bob = 0;
            switch (b.Pet)
            {
                case Pet.Penguin: roll = s * 9 * Mathf.Min(1, b.Speed * 3); if (b.Act == 5) { bob = Mathf.Abs(Mathf.Sin(b.T * 9)) * .1f; roll = Mathf.Sin(b.T * 9) * 8; } break; case Pet.Hen: bob = Mathf.Abs(s) * .012f * mv; pitch = f.Head == null ? b.Head * 26 : 0; break; case Pet.Deer: pitch = b.Air > .02f ? Mathf.Cos(b.Phase * .5f) * -13 * mv : 0; break;
                case Pet.Crow: pitch = b.AirTo > 0 ? -8 : b.Head * 30; break; case Pet.Robin: pitch = b.Head * 24; break; case Pet.Dog: bob = Mathf.Abs(s) * .05f * mv + (b.Act == 3 ? Mathf.Max(0, Mathf.Sin(b.T * 16)) * .06f : 0); pitch = b.Act == 3 ? Mathf.Sin(b.T * 16) * 5 : s * 4 * mv; break; default: bob = Mathf.Abs(s) * .035f * mv; roll = s * 2.5f * mv; break;
            }
            var r = Matrix4x4.TRS(at + Vector3.up * bob, Quaternion.Euler(0, b.Yaw * D, 0) * Quaternion.Euler(pitch, 0, roll), Vector3.one * b.Scale); Put(f.Body, r, near); if (!f.Split) return;
            if (f.Head != null) Put(f.Head, About(r, f.Neck, Quaternion.Euler(Mathf.Clamp(b.Head, -.5f, 1) * (b.Pet == Pet.Penguin ? 20 : b.Pet == Pet.Hen ? 62 + Mathf.Sin(clock * 9 + b.Seed * 9) * 14 : 48), b.Turn * D, 0)), near);
            if (f.Tail != null) Put(f.Tail, About(r, f.Rump, Quaternion.Euler(0, b.Pet == Pet.Dog ? Mathf.Sin(clock * (b.Act == 3 || b.Owner >= 0 ? 17 : 9) + b.Seed * 9) * 26 : Mathf.Sin(clock * 3 + b.Seed * 40) * 6, 0)), near);
            if (f.WingL != null) { bool fly = b.Pet == Pet.Penguin ? b.Act == 5 : b.Air > .15f && b.Pet != Pet.Hen; float a = b.Pet == Pet.Penguin ? fly ? 50 + Mathf.Sin(b.T * 24) * 34 : 6 + Mathf.Abs(s) * 14 * Mathf.Min(1, b.Speed * 3) : fly ? 6 + Mathf.Sin(b.Phase) * 46 : b.Pet == Pet.Hen && b.Act == 2 ? 40 + Mathf.Sin(clock * 40) * 30 : 0; var wl = f.WingL.Mesh.bounds; float y = b.Pet == Pet.Penguin ? wl.max.y - .03f : wl.center.y, x = Mathf.Min(Mathf.Abs(wl.min.x), Mathf.Abs(wl.max.x)); Put(f.WingL, About(r, new Vector3(x * f.SideL, y, wl.center.z), Quaternion.Euler(0, 0, a * f.SideL)), near); if (f.WingR != null) Put(f.WingR, About(r, new Vector3(-x * f.SideL, y, wl.center.z), Quaternion.Euler(0, 0, -a * f.SideL)), near); }
            if (f.LegFL != null) { float a = s * (b.Pet == Pet.Deer && b.Speed > 3 ? 46 : 26) * mv; Put(f.LegFL, About(r, f.HipF, Quaternion.Euler(a, 0, 0)), near); Put(f.LegFR, About(r, f.HipF, Quaternion.Euler(-a, 0, 0)), near); Put(f.LegBL, About(r, f.HipB, Quaternion.Euler(-a, 0, 0)), near); Put(f.LegBR, About(r, f.HipB, Quaternion.Euler(a, 0, 0)), near); }
        }

        // ---------------------------------------------------------------- spring has wings
        struct Fly { public Vector3 P, Goal; public float Seed, Yaw, Rest; public byte Kind; public bool On; public Color C; } Fly[] flies = Array.Empty<Fly>();
        static readonly Color[] WingCol = { new(1, .82f, .3f), new(.96f, .95f, .9f), new(.95f, .48f, .16f), new(.42f, .62f, 1), new(.98f, .7f, .8f) };
        void InitWings() { flies = new Fly[tier <= 0 ? 16 : 44]; for (int i = 0; i < flies.Length; i++) { flies[i].Seed = Hash(i, 91); flies[i].Kind = (byte)(i % 4 == 3 ? 1 : 0); flies[i].C = WingCol[i % WingCol.Length]; } }
        void StepWings(float dt)
        {
            for (int i = 0; i < flies.Length; i++)
            {
                ref var f = ref flies[i]; if (!f.On || (f.P - eye).sqrMagnitude > 95 * 95 && TruckDist(new V2(f.P.x, f.P.z)) > 44) { f.On = false; if (Rnd() > dt * 2.5f) continue; float a = Rnd(0, 6.28f), d = Rnd(7, 36); V2 p = truck + new V2(Mathf.Sin(a), Mathf.Cos(a)) * d; if (!Thawed(p) || BlockAt(p) == 1 || G.C.RegionOf(p.X, p.Z) == Region.City) continue; f.On = true; f.P = G.At(p, Rnd(.4f, 1.6f)); f.Goal = f.P; f.Rest = 0; }
                float t = clock * 1.3f + f.Seed * 50; if (f.Rest > 0) f.Rest -= dt; else
                {
                    var to = f.Goal - f.P; if (to.sqrMagnitude < .16f || Rnd() < dt * .25f) { if (Rnd() < .35f) f.Rest = Rnd(1.5f, 4); V2 g = new V2(f.P.x + Rnd(-5, 5), f.P.z + Rnd(-5, 5)); if (Thawed(g) && BlockAt(g) != 1) f.Goal = G.At(g, Rnd(.25f, 1.9f)); }
                    float v = f.Kind == 1 ? 2.6f : 1.5f; var n = to.normalized * v + new Vector3(Mathf.Sin(t * 5.1f), Mathf.Sin(t * 7.7f) * 1.2f, Mathf.Cos(t * 4.3f)) * (f.Kind == 1 ? .8f : 1.1f); f.P += n * dt; float y = G.Floor(f.P.x, f.P.z) + .12f; if (f.P.y < y) f.P.y = y; f.Yaw += Mth.Angle(f.Yaw, Mathf.Atan2(n.x, n.z)) * (1 - Mathf.Exp(-6 * dt));
                }
                if (!InView(f.P, .4f)) continue; if (f.Kind == 1) { Wings(f.P, f.Yaw, .5f + .5f * Mathf.Sin(clock * 90 + f.Seed * 9), .035f, new Color(.95f, .72f, .16f)); } else Wings(f.P, f.Yaw, f.Rest > 0 ? .75f + .25f * Mathf.Sin(clock * 2 + f.Seed * 9) : .5f + .5f * Mathf.Sin(clock * 19 + f.Seed * 60), .1f, f.C);
            }
        }
    }
}
