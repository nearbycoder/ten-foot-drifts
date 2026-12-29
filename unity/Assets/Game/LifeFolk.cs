using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>The people. Little puppets in big coats, moved by sums and not by recordings.</summary>
    public sealed partial class Life
    {
        enum Do : byte { Idle, Door, Walk, Wave, Clap, Shovel, Point, Sit, Warm, Chat, Cheer, Dance, Jump, Skate, Angel, Throw, Look, Lantern, Lie, Drink, Stomp }
        enum Role : byte { None, Home, Stroll, Skate, Verge, Warm }
        /// <summary>A model taken apart at the joints. Side: which way x goes for the arm called left.</summary>
        sealed class Rig { public Part Body, Head, ArmL, ArmR, LegL, LegR, Whole; public Rig Low; public bool Plain; public float K = 1, SideL = 1, SideR = -1, ArmY = 1.12f, ArmX = .2f; public bool Leans; public string Name; }
        struct Pose { public float LX, LZ, RX, RZ, GL, GR, GZ, Pitch, Roll, Twist, Yaw, Nod, Bob; }
        sealed class Person
        {
            public bool On, Seen, Thrown; public Rig Rig; public Role Role; public Do Act, Was; public float Scale, Yaw, Y, T, Dur, Phase, Pace, Seed, Speed, Look, LookUp, Hop, S, Side, Breath, Delay, Mood, Cool, Fade; public V2 P, Goal, Spot, Face, Vel; public int Site, Slot, Road, Dir; public Pose Now; public Vector4 Dye; public bool Lamp, Kid, Dog; public Person Pal;
        }
        Person[] folk = Array.Empty<Person>(); int folkN; readonly Rig[] rigs = new Rig[12]; Rig skaterRig, keeperRig, moiraRig, kidRig, vicarRig, councilRig, paulineRig; Part shovel, lantern, ball, mug;
        static readonly string[] Ordinary = { "person_a", "person_b", "person_c", "person_g", "person_e", "person_a", "person_g", "person_b", "person_c" };
        Rig[] adults = Array.Empty<Rig>();
        // sites
        bool[] siteLive; int siteScan; float strollT, skateT; V2[] warmAt = Array.Empty<V2>(); bool[] warmLive; int warmScan;

        void InitFolk()
        {
            var list = new List<Rig>(); foreach (var n in Ordinary) { var r = MakeRig(n); if (r != null) list.Add(r); } kidRig = MakeRig("person_d"); moiraRig = MakeRig("moira"); keeperRig = MakeRig("keeper"); skaterRig = MakeRig("skater"); vicarRig = MakeRig("person_f"); councilRig = MakeRig("person_e"); paulineRig = MakeRig("pauline");
            if (list.Count == 0) { if (moiraRig != null) list.Add(moiraRig); else if (kidRig != null) list.Add(kidRig); } adults = list.ToArray(); if (skaterRig != null) skaterRig.Leans = true;
            shovel = PartOf(Shovel()); lantern = PartOf("lantern") ?? PartOf(Lantern()); ball = PartOf(Snowball()); mug = PartOf("tin");
            int n2 = 144; folk = new Person[n2]; for (int i = 0; i < n2; i++) folk[i] = new Person { Seed = Hash(i, 3), Site = -1 };
            siteLive = new bool[G.C.Sites.Length]; var w = new List<V2>(); if (G.C.Props != null) foreach (var p in G.C.Props) if (p.Model != null && p.Model.Contains("brazier")) w.Add(p.Pos); warmAt = w.ToArray(); warmLive = new bool[warmAt.Length];
        }
        readonly Dictionary<string, Rig> rigByName = new();
        Rig MakeRig(string n)
        {
            if (rigByName.TryGetValue(n, out var have)) return have; rigByName[n] = null; if (!Models.Has(n)) return null; var r = new Rig { Name = n, Body = PartOf(n, "body"), Head = PartOf(n, "head"), ArmL = PartOf(n, "arm_l"), ArmR = PartOf(n, "arm_r"), LegL = PartOf(n, "leg_l"), LegR = PartOf(n, "leg_r") };
            if (r.Body == null) r.Whole = PartOf(n); if (r.ArmL != null) r.SideL = r.ArmL.Mesh.bounds.center.x >= 0 ? 1 : -1; r.SideR = -r.SideL; r.Plain = !n.StartsWith("person_") || n.StartsWith("person_e") || n.StartsWith("person_f"); if (n.StartsWith("person_d")) r.K = .6f; if (r.ArmL != null) { var ab = r.ArmL.Mesh.bounds; if (ab.max.y < 1.12f * r.K - .06f) { r.ArmY = (ab.max.y - .04f) / r.K; r.ArmX = Mathf.Abs(ab.center.x) / r.K; } } /* an arm that comes out of a cape turns where the cape ends */ if (!n.EndsWith("_far")) r.Low = MakeRig(n + "_far"); rigByName[n] = r; return r.Body == null && r.Whole == null ? null : r;
        }
        static Mesh Shovel()
        {
            var b = new Models.Batch(); uint wood = Models.Col(0xB58E5E), steel = Models.Col(0x8D949A), red = Models.Col(0xB8281C), ws = Models.Surf(6, .6f, .3f), ss = Models.Surf(11, .6f, .55f, .8f), ps = Models.Surf(7, .5f, .6f);
            b.Rod(new Vector3(0, .1f, 0), new Vector3(0, -.86f, 0), .016f, .018f, 8, wood, ws); b.Box(new Vector3(0, .13f, 0), new Vector3(.065f, .015f, .015f), .008f, wood, ws);
            b.Box(new Vector3(0, -1.0f, .012f), new Vector3(.17f, .17f, .008f), .006f, red, ps, Quaternion.Euler(8, 0, 0)); b.Box(new Vector3(0, -1.17f, .034f), new Vector3(.17f, .014f, .009f), .006f, steel, ss, Quaternion.Euler(8, 0, 0)); b.Box(new Vector3(-.165f, -1.0f, .03f), new Vector3(.007f, .165f, .025f), .005f, red, ps); b.Box(new Vector3(.165f, -1.0f, .03f), new Vector3(.007f, .165f, .025f), .005f, red, ps); return b.Build("shovel");
        }
        static Mesh Lantern()
        {
            var b = new Models.Batch(); uint iron = Models.Col(0x2F3438), glow = Models.Col(0xFFD08A, .9f), si = Models.Surf(11, .5f, .5f, .6f), sg = Models.Surf(22, 0, .5f);
            b.Rod(new Vector3(0, .02f, 0), new Vector3(0, .05f, 0), .075f, .07f, 10, iron, si); b.Rod(new Vector3(0, .05f, 0), new Vector3(0, .2f, 0), .05f, .046f, 10, glow, sg); b.Rod(new Vector3(0, .2f, 0), new Vector3(0, .25f, 0), .075f, .03f, 10, iron, si); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; var o = new Vector3(Mathf.Cos(a) * .062f, 0, Mathf.Sin(a) * .062f); b.Rod(o + Vector3.up * .04f, o + Vector3.up * .21f, .006f, .006f, 5, iron, si); } b.Rod(new Vector3(-.05f, .25f, 0), new Vector3(0, .32f, 0), .005f, .005f, 5, iron, si); b.Rod(new Vector3(.05f, .25f, 0), new Vector3(0, .32f, 0), .005f, .005f, 5, iron, si); return b.Build("lantern");
        }
        static Mesh Snowball()
        {
            var b = new Models.Batch(); uint c = Models.Col(0xEEF3FA), s = Models.Surf(0, .5f, .35f); const int R = 5, Q = 8; for (int i = 0; i <= R; i++) for (int j = 0; j < Q; j++) { float a = Mathf.PI * i / R, h = Mathf.PI * 2 * j / Q; var n = new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(h)); b.Point(new Models.Vert { P = n * (.055f + .006f * Hash(i, j)), N = Models.Pack(n), C = c, U = s }); }
            for (int i = 0; i < R; i++) for (int j = 0; j < Q; j++) { int k = (j + 1) % Q; b.Quad(i * Q + j, i * Q + k, (i + 1) * Q + k, (i + 1) * Q + j); } return b.Build("snowball");
        }

        // ---------------------------------------------------------------- who lives where
        static int Heads(Site s)
        {
            if (s.Model == "snowman") return 3; switch (s.Kind)
            {
                case SiteKind.House: return 2 + (Hash(s.Id, 1) > .6f ? 1 : 0); case SiteKind.Shop: return 3; case SiteKind.Pub: return 5; case SiteKind.Church: return 4; case SiteKind.School: return 6; case SiteKind.Depot: return 1; case SiteKind.PhoneBox: return 2; case SiteKind.PostBox: return 1; case SiteKind.Bandstand: return 7; case SiteKind.Bench: return 1;
                case SiteKind.Statue: return 2; case SiteKind.Fountain: return 3; case SiteKind.Boat: return 1; case SiteKind.IceHut: return 2; case SiteKind.Spring: return 3; case SiteKind.Hotel: return 5; case SiteKind.Hut: return 1; case SiteKind.Cinema: return 5; case SiteKind.Kiosk: return 2; case SiteKind.Playground: return 6; case SiteKind.Car: case SiteKind.Van: return 1; case SiteKind.Bus: return 4; case SiteKind.Tram: return 3; case SiteKind.Train: return 3; case SiteKind.Machine: case SiteKind.Tower: return 1; default: return 0;
            }
        }
        Rig RigFor(Site s, int i)
        {
            if (adults.Length == 0) return null; string k = s.Key ?? ""; if (i == 0) { if (k.Contains("moira") && moiraRig != null) return moiraRig; if ((k.Contains("pauline") || k.Contains("radio")) && paulineRig != null) return paulineRig; if (s.Kind == SiteKind.Church && vicarRig != null) return vicarRig; if (s.Kind == SiteKind.Depot && councilRig != null) return councilRig; if (s.Region == Region.Station && keeperRig != null) return keeperRig; }
            if (kidRig != null && (s.Model == "snowman" && i < 2 || (s.Kind == SiteKind.School || s.Kind == SiteKind.Playground) && i > 0 || (s.Kind == SiteKind.House || s.Kind == SiteKind.Bandstand || s.Kind == SiteKind.Fountain) && i == 2)) return kidRig; return adults[(int)(Hash(s.Id * 7 + i, 5) * 997) % adults.Length];
        }
        static readonly Vector4[] Dyes = { new(1, 1, 1, 1), new(1, 1, 1, 1), new(.72f, .86f, 1.12f, 1), new(1.08f, .84f, .7f, 1), new(.78f, 1, .82f, 1), new(1.02f, .74f, .84f, 1), new(.62f, .64f, .74f, 1), new(1.1f, 1, .72f, 1) };
        Person Take(Role role, Rig rig, V2 p, float yaw)
        {
            if (rig == null) return null; int cap = Mathf.Min(maxFolk, folk.Length); Person f = null; for (int i = 0; i < cap; i++) if (!folk[i].On) { f = folk[i]; break; }
            if (f == null) { float far = 60; for (int i = 0; i < cap; i++) { var o = folk[i]; if (o.Role == Role.Verge) continue; float d = TruckDist(o.P); if (d > far && !o.Seen) { far = d; f = o; } } if (f == null) return null; Drop(f); }
            f.On = true; f.Role = role; f.Rig = rig; f.Kid = rig == kidRig; f.Scale = Rnd(.94f, 1.05f); f.P = f.Goal = f.Spot = p; f.Yaw = yaw; f.Face = V2.Dir(yaw); f.Y = FeetY(p); f.Act = f.Was = Do.Idle; f.T = 0; f.Dur = Rnd(1, 5); f.Phase = Rnd(0, 6); f.Pace = f.Kid ? Rnd(1.7f, 2.3f) : Rnd(1.0f, 1.5f); f.Speed = 0; f.Site = -1; f.Slot = 0; f.Road = -1; f.Dir = 1; f.Side = 1; f.Look = f.LookUp = 0; f.Hop = 0; f.Vel = default; f.Now = default; f.Lamp = false; f.Dog = false; f.Breath = Rnd(0, 3); f.Delay = 0; f.Cool = Rnd(0, 2); f.Pal = null; f.Fade = 1; f.Thrown = false; f.Mood = Rnd(); f.Seen = false; f.Dye = rig.Plain ? Vector4.one : Dyes[(int)(Rnd() * Dyes.Length) % Dyes.Length]; folkN++; return f;
        }
        void Drop(Person f) { if (!f.On) return; f.On = false; f.Role = Role.None; if (f.Pal != null) { f.Pal.Pal = null; f.Pal = null; } folkN--; }
        static bool Out(Site s) => G.R.S.SiteOpen != null && s.Id < G.R.S.SiteOpen.Length && G.R.S.SiteOpen[s.Id];
        /// <summary>Standing room near the front of a place.</summary>
        V2 Room(Site s, int i)
        {
            V2 f = V2.Dir(s.Yaw), r = f.Right; float hz = s.HZ + .5f, hx = s.HX + .3f; V2 best = s.Pos + f * (hz + 1); float score = -99;
            for (int k = 0; k < 12; k++)
            {
                float a = Rnd(-1, 1), u = Rnd(-.6f, 2.2f); bool beside = k % 4 == 3 || hz < 1.6f; V2 p = beside ? s.Pos + r * ((hx + Rnd(.2f, 1.6f)) * (a < 0 ? -1 : 1)) + f * Rnd(-hz, hz) : s.Pos + f * (hz + u) + r * (a * (hx + .5f)); int b = BlockAt(p); if (b == 1) continue; float q = -G.Snow.Depth(p.X, p.Z) * 2 - (b == 2 ? 4 : 0) + Rnd() * .8f;
                for (int j = 0; j < folk.Length; j++) { var o = folk[j]; if (o.On && (o.Spot - p).Len2 < 1.1f) q -= 3; } if (q > score) { score = q; best = p; }
            }
            return best;
        }
        V2 Doorway(Site s) { float z = Models.Has(s.Model) ? Models.Bound(s.Model).max.z * s.Scale : s.HZ; return s.Pos + V2.Dir(s.Yaw) * Mathf.Min(z - .25f, s.HZ + .5f); }
        /// <summary>Everybody who belongs to a place. first: it has only just been dug out, so they come out of the door one after another.</summary>
        void People(Site s, bool first)
        {
            siteLive[s.Id] = true; int n = Heads(s); if (tier <= 0 && n > 2) n = (n + 1) / 2 + 1; V2 dir = V2.Dir(s.Yaw); Person last = null;
            for (int i = 0; i < n; i++)
            {
                V2 spot = Room(s, i), at = first ? Doorway(s) : spot; if (Wet(spot)) continue; var f = Take(Role.Home, RigFor(s, i), at, first ? s.Yaw : Rnd(-3, 3)); if (f == null) return; f.Site = s.Id; f.Slot = i; f.Spot = f.Goal = spot; f.Face = (s.Pos - spot) * -1;
                if (first) { f.Act = Do.Door; f.Delay = .5f + i * Rnd(.8f, 1.5f); f.T = 0; f.Fade = 0; } else if (s.Model == "bench" && i == 0) SitOn(f, s);
                if (last != null && last.Pal == null && !f.Kid && !last.Kid && (last.Spot - f.Spot).Len < 3.2f) { f.Pal = last; last.Pal = f; } last = f;
            }
        }
        void SitOn(Person f, Site s) { f.P = f.Goal = f.Spot = s.Pos + V2.Dir(s.Yaw) * .08f; f.Yaw = s.Yaw; f.Act = Do.Sit; f.T = 0; f.Dur = 1e6f; }
        void OpenedSite(int id)
        {
            if (id < 0 || id >= siteLive.Length) return; var s = G.C.Sites[id]; if (!siteLive[id]) People(s, true); float r = 45;
            for (int i = 0; i < folk.Length; i++) { var f = folk[i]; if (f.On && f.Site != id && (f.P - s.Pos).Len < r && f.Act != Do.Jump && f.Act != Do.Sit) Begin(f, Rnd() < .5f ? Do.Clap : Do.Cheer, Rnd(2, 4)); }
            if (s.Kind is SiteKind.Bandstand or SiteKind.Pub or SiteKind.Church or SiteKind.School or SiteKind.Cinema or SiteKind.Hotel) Sound("town_cheer", s.Pos, .8f, 1, 200);
        }
        void ThawFolk(int region) { for (int i = 0; i < folk.Length; i++) { var f = folk[i]; if (f.On && (int)G.C.RegionOf(f.P.X, f.P.Z) == region && f.Act != Do.Jump) { if (f.Role == Role.Skate) { Drop(f); continue; } Begin(f, Rnd() < .4f ? Do.Dance : Rnd() < .5f ? Do.Cheer : Do.Clap, Rnd(5, 9)); } } }
        void HonkFolk() { for (int i = 0; i < folk.Length; i++) { var f = folk[i]; if (f.On && TruckDist(f.P) < 62 && f.Act is not (Do.Jump or Do.Door or Do.Skate or Do.Lantern)) { f.Was = f.Act; f.Delay = Rnd(.1f, .7f); if (f.Act != Do.Sit) Begin(f, Do.Wave, Rnd(2.2f, 4)); f.Cool = 6; } } }
        void Scare() { for (int i = 0; i < folk.Length; i++) { var f = folk[i]; if (f.On && TruckDist(f.P) < 90 && f.Act is not (Do.Jump or Do.Door or Do.Skate)) Begin(f, Do.Point, Rnd(2, 5)); } }

        void RebuildFolk()
        {
            for (int i = 0; i < folk.Length; i++) Drop(folk[i]); Array.Clear(siteLive, 0, siteLive.Length); Array.Clear(warmLive, 0, warmLive.Length); folkN = 0; if (line != null) { Array.Clear(lineAt, 0, lineAt.Length); StepLine(true); return; } for (int i = 0; i < G.C.Sites.Length; i++) Scan(i, true); int walk = 0, ice = 0; for (int i = 0; i < openSegs.Count; i++) if (TruckDist(G.C.Segments[openSegs[i]].Mid) < farFolk) walk++; for (int i = 0; i < iceSegs.Count; i++) if (TruckDist(G.C.Segments[iceSegs[i]].Mid) < farFolk + 40) ice++; walk = Mathf.Min(maxFolk / 3, walk * 3 / 2); ice = Mathf.Min(maxFolk / 4, ice * 2); for (int i = 0; i < walk; i++) AddStroller(true); for (int i = 0; i < ice; i++) AddSkater(true);
        }
        void Scan(int i, bool now)
        {
            var s = G.C.Sites[i]; float d = TruckDist(s.Pos); if (siteLive[i]) { if (d > farFolk + 45 && !InView(s.Pos, 12)) { siteLive[i] = false; for (int k = 0; k < folk.Length; k++) if (folk[k].On && folk[k].Site == i) Drop(folk[k]); } return; }
            if (line != null || !Out(s) || d > farFolk + 15) return; if (now || !InView(s.Pos, 10) || EyeDist(s.Pos) > farFolk * .8f) People(s, false);
        }

        // ---------------------------------------------------------------- along the roads
        float RoadEdge(Road r) => Mathf.Max(1.2f, r.HalfWidth - .45f);
        void AddStroller(bool now)
        {
            if (adults.Length == 0 || openSegs.Count == 0) return; for (int k = 0; k < 6; k++)
            {
                var g = G.C.Segments[openSegs[(int)(Rnd() * openSegs.Count) % openSegs.Count]]; if (g.RoadId < 0) continue; float d = TruckDist(g.Mid); if (d > farFolk) continue; var r = G.C.Roads[g.RoadId]; float s = Rnd(g.S0, g.S1), side = Rnd() < .5f ? -1 : 1; int dir = Rnd() < .5f ? -1 : 1; V2 p = r.At(s) + r.Dir(s).Right * (side * RoadEdge(r)); if (BlockAt(p) == 1) continue; if (!now && InView(p, 2) && EyeDist(p) < farFolk * .75f) continue;
                var f = Take(Role.Stroll, kidRig != null && Rnd() < .16f ? kidRig : adults[(int)(Rnd() * adults.Length) % adults.Length], p, (r.Dir(s) * dir).Yaw); if (f == null) return; f.Road = r.Id; f.S = s; f.Side = side; f.Dir = dir; f.Act = Do.Walk; f.Dur = Rnd(8, 30); f.Dog = !f.Kid && Rnd() < .22f; return;
            }
        }
        void AddSkater(bool now)
        {
            if (skaterRig == null && adults.Length == 0 || iceSegs.Count == 0 || G.R.S.Thawed[1]) return; for (int k = 0; k < 6; k++)
            {
                var g = G.C.Segments[iceSegs[(int)(Rnd() * iceSegs.Count) % iceSegs.Count]]; float a = Rnd(0, 6.28f), q = Mathf.Sqrt(Rnd()) * g.Radius * .8f; V2 p = g.Mid + new V2(Mathf.Sin(a), Mathf.Cos(a)) * q; if (TruckDist(p) > farFolk + 40 || G.Snow.Depth(p.X, p.Z) > .1f || BlockAt(p) == 1) continue; if (!now && InView(p, 2) && EyeDist(p) < farFolk * .6f && k < 5) continue;
                bool kid = kidRig != null && Rnd() < .25f; var f = Take(Role.Skate, kid ? kidRig : skaterRig ?? adults[0], p, Rnd(-3, 3)); if (f == null) return; f.Act = Do.Skate; f.Speed = Rnd(2.5f, 4.5f); f.Pace = f.Kid ? Rnd(2, 3) : Rnd(3.2f, 5.4f); f.Side = Rnd() < .5f ? -1 : 1; f.Dur = Rnd(6, 16); return;
            }
        }

        // ---------------------------------------------------------------- the last drive home
        V2[] line; float[] lineLen; Person[] lineAt; const float Gap = 3.4f;
        /// <summary>Everybody stands along this road, both sides, waving, with lanterns. Call once with the way home, and with false to send them back to bed.</summary>
        public void LineTheRoad(V2[] route, bool on)
        {
            if (!ready) return; for (int i = 0; i < folk.Length; i++) if (folk[i].Role is Role.Verge) Drop(folk[i]); if (!on || route == null || route.Length < 2) { if (line != null) { line = null; Array.Clear(siteLive, 0, siteLive.Length); } return; }
            for (int i = 0; i < folk.Length; i++) Drop(folk[i]); Array.Clear(siteLive, 0, siteLive.Length); Array.Clear(warmLive, 0, warmLive.Length); line = route; lineLen = new float[route.Length]; for (int i = 1; i < route.Length; i++) lineLen[i] = lineLen[i - 1] + (route[i] - route[i - 1]).Len; lineAt = new Person[(int)(lineLen[^1] / Gap) + 2]; lineS = 0; StepLine(true);
        }
        V2 OnLine(float s, out V2 dir) { int i = Array.BinarySearch(lineLen, s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, line.Length - 1); dir = (line[i] - line[i - 1]).Unit; float l = lineLen[i] - lineLen[i - 1]; return V2.Lerp(line[i - 1], line[i], l > 1e-4f ? Mth.Clamp01((s - lineLen[i - 1]) / l) : 0); }
        float lineS;
        void StepLine(bool first)
        {
            // where the truck is along the way: look a little way on from the last answer, or everywhere the first time
            float best = 1e9f, at = lineS; float a = first ? 0 : Mathf.Max(0, lineS - 30), b = first ? lineLen[^1] : Mathf.Min(lineLen[^1], lineS + 60); for (float s = a; s <= b; s += 4) { float d = (OnLine(s, out _) - truck).Len2; if (d < best) { best = d; at = s; } } lineS = at;
            int span = Mathf.Max(6, Mathf.Min(maxFolk, folk.Length) - 6), i0 = Mathf.Max(0, (int)(at / Gap) - span / 4), i1 = Mathf.Min(lineAt.Length, i0 + span); for (int i = 0; i < lineAt.Length; i++) if (lineAt[i] != null && (i < i0 || i >= i1)) { Drop(lineAt[i]); lineAt[i] = null; }
            for (int i = i0; i < i1; i++)
            {
                if (lineAt[i] != null || adults.Length == 0) continue; V2 p = OnLine(i * Gap + Hash(i, 8) * 1.6f, out var d); float side = i % 2 == 0 ? -1 : 1; float w = Mathf.Max(Half(p) + .4f, bladeHalf + .5f) + Hash(i, 9) * 1.3f; V2 q = p + d.Right * (side * w); for (int k = 0; k < 4 && BlockAt(q) == 1; k++) { side = -side; q = p + d.Right * (side * (w + k * .4f)); } if (BlockAt(q) == 1) continue;
                var f = Take(Role.Verge, kidRig != null && Hash(i, 11) < .2f ? kidRig : Hash(i, 12) < .04f && vicarRig != null ? vicarRig : adults[(int)(Hash(i, 10) * 997) % adults.Length], q, (d.Right * -side).Yaw); if (f == null) return; f.Act = Do.Lantern; f.Lamp = Hash(i, 13) < .62f; f.Dur = 1e6f; f.Face = d.Right * -side; f.Phase = Hash(i, 14) * 6; lineAt[i] = f;
            }
        }
        static float Half(V2 p) { int i = Mathf.Clamp((int)p.Z, 0, S - 1) * S + Mathf.Clamp((int)p.X, 0, S - 1); float h = G.C.RoadHalf != null ? G.C.RoadHalf[i] : 3; return h > .5f && h < 12 ? h : 3; }

        // ---------------------------------------------------------------- the frame
        void Begin(Person f, Do act, float dur) { f.Was = f.Act; f.Act = act; f.T = 0; f.Dur = dur; f.Thrown = false; }
        void StepFolk(float dt)
        {
            if (adults.Length == 0) return; int n = G.C.Sites.Length; for (int i = 0; i < 6 && n > 0; i++) { siteScan = (siteScan + 1) % n; Scan(siteScan, false); }
            if (line != null) StepLine(false);
            else
            {
                if ((strollT -= dt) < 0) { strollT = .35f; int have = 0, near = 0; for (int i = 0; i < folk.Length; i++) if (folk[i].On && folk[i].Role == Role.Stroll) have++; for (int i = 0; i < openSegs.Count; i++) if (TruckDist(G.C.Segments[openSegs[i]].Mid) < farFolk) near++; if (have < Mathf.Min(maxFolk / 3, near * 3 / 2)) AddStroller(false); }
                if ((skateT -= dt) < 0) { skateT = .5f; int have = 0, near = 0; for (int i = 0; i < folk.Length; i++) if (folk[i].On && folk[i].Role == Role.Skate) have++; for (int i = 0; i < iceSegs.Count; i++) if (TruckDist(G.C.Segments[iceSegs[i]].Mid) < farFolk + 40) near++; int club = G.R.S.Choice != null && G.R.S.Choice.Contains("sp_skaters") ? 2 : 1; if (have < Mathf.Min(maxFolk / 4, near * 2 * club)) AddSkater(false); }
                for (int i = 0; i < warmAt.Length; i++) Braziers(i);
            }
            for (int i = 0; i < folk.Length; i++) { var f = folk[i]; if (f.On) { StepPerson(f, dt); if (f.On) DrawPerson(f, dt); } } StepBalls(dt);
        }
        void Braziers(int i)
        {
            float d = TruckDist(warmAt[i]); if (warmLive[i]) { if (d > farFolk + 40) { warmLive[i] = false; for (int k = 0; k < folk.Length; k++) if (folk[k].On && folk[k].Role == Role.Warm && folk[k].Slot == i) Drop(folk[k]); } return; }
            if (d > farFolk || Thawed(warmAt[i])) return; if (InView(warmAt[i], 3) && EyeDist(warmAt[i]) < farFolk * .7f && clock > 2) return; warmLive[i] = true; int n = 2 + (int)(Hash(i, 21) * 2.5f); float a0 = Hash(i, 22) * 6; for (int k = 0; k < n; k++) { float a = a0 + k * 6.28f / n + Rnd(-.3f, .3f); V2 p = warmAt[i] + new V2(Mathf.Sin(a), Mathf.Cos(a)) * 1.05f; if (BlockAt(warmAt[i] + new V2(Mathf.Sin(a), Mathf.Cos(a)) * 1.9f) == 1) continue; var f = Take(Role.Warm, adults[(int)(Rnd() * adults.Length) % adults.Length], p, a + Mathf.PI); if (f == null) return; f.Slot = i; f.Act = Do.Warm; f.Dur = Rnd(6, 20); f.Face = warmAt[i] - p; }
        }
        /// <summary>What a person with nothing to do does next.</summary>
        void Next(Person f)
        {
            if (f.Role == Role.Verge) { Begin(f, Do.Lantern, 1e6f); return; }
            bool warm = Thawed(f.P); float r = Rnd(), near = TruckDist(f.P); if (near < 24 && f.Cool <= 0) { f.Cool = Rnd(9, 20); Begin(f, r < .72f ? Do.Wave : r < .86f ? Do.Point : Do.Clap, Rnd(2, 3.6f)); return; }
            if (f.Role == Role.Home && (f.P - f.Spot).Len2 > 7 && f.Act != Do.Walk) { f.Goal = f.Spot; Begin(f, Do.Walk, 14); return; }
            if (f.Role == Role.Stroll) { if (f.Act == Do.Walk) Begin(f, r < .35f ? Do.Look : r < .6f ? Do.Idle : r < .75f ? Do.Point : r < .9f ? Do.Stomp : Do.Drink, Rnd(1.6f, 4)); else Begin(f, Do.Walk, Rnd(8, 34)); return; }
            if (f.Role == Role.Warm) { Begin(f, r < .7f ? Do.Warm : r < .85f ? Do.Stomp : Do.Chat, Rnd(4, 12)); return; }
            var kind = f.Site >= 0 ? G.C.Sites[f.Site].Kind : SiteKind.House;
            if (f.Kid)
            {
                if (!warm && r < .28f && G.Snow.Depth(f.P.X, f.P.Z) < .7f) { Begin(f, Do.Throw, 1.1f); return; } if (!warm && r < .4f) { Begin(f, Do.Angel, Rnd(4, 7)); return; } if (r < .85f) { Wander(f, 5.5f); return; } Begin(f, Do.Dance, Rnd(2, 4)); return;
            }
            if (kind == SiteKind.Bandstand) { Begin(f, r < .45f ? Do.Dance : r < .75f ? Do.Clap : r < .85f ? Do.Cheer : Do.Idle, Rnd(4, 9)); return; }
            if (kind == SiteKind.Pub && r < .4f) { Begin(f, Do.Drink, Rnd(3, 7)); return; }
            if (kind is SiteKind.Car or SiteKind.Van && r < .3f) { Begin(f, Do.Point, 2); return; }
            if (warm) { if (r < .22f) Begin(f, Do.Dance, Rnd(3, 6)); else if (r < .42f && BlockAt(f.P) == 0) Begin(f, Do.Sit, Rnd(9, 24)); else if (r < .6f && f.Pal != null) Begin(f, Do.Chat, Rnd(4, 9)); else if (r < .82f) Wander(f, 6); else Begin(f, Do.Look, Rnd(2, 5)); return; }
            if (f.Pal != null && r < .34f) { Begin(f, Do.Chat, Rnd(4, 9)); return; } if (r < .54f && !f.Rig.Name.StartsWith("person_c")) { Begin(f, Do.Shovel, Rnd(6, 14)); return; } if (r < .66f) { Begin(f, Do.Stomp, Rnd(2, 4)); return; } if (r < .84f) { Wander(f, 3.5f); return; } Begin(f, r < .92f ? Do.Look : Do.Idle, Rnd(2, 6));
        }
        void Wander(Person f, float r)
        {
            for (int k = 0; k < 6; k++) { float a = Rnd(0, 6.28f), d = Rnd(1.2f, r); V2 p = f.Spot + new V2(Mathf.Sin(a), Mathf.Cos(a)) * d; if (BlockAt(p) != 0 || BlockAt(V2.Lerp(f.P, p, .5f)) == 1 || BlockAt(V2.Lerp(f.P, p, .8f)) == 1 || BlockAt(V2.Lerp(f.P, p, .25f)) == 1) continue; if (G.Snow.Depth(p.X, p.Z) > 1.1f) continue; f.Goal = p; Begin(f, Do.Walk, 14); return; } Begin(f, Do.Idle, Rnd(1, 3));
        }

        void StepPerson(Person f, float dt)
        {
            if (Wet(f.P)) { f.Fade -= dt * 2; if (f.Fade <= 0) Drop(f); return; } // the ice went from under them: nobody walks on water
            float d = TruckDist(f.P); if (d > farFolk + 60 && f.Role is Role.Stroll or Role.Skate) { if (d > farFolk + 60) { Drop(f); return; } }
            f.T += dt; f.Cool -= dt; float want = 0; V2 face = f.Face; bool turn = true;
            // the blade is coming
            V2 rel = f.P - truck; float ahead = rel.Dot(truckDir), across = rel.Dot(truckRight); float reach = 6.4f + Mathf.Max(0, truckSpeed) * .75f; bool danger = d < 30 && ahead > (truckSpeed < -.3f ? -7 : -5) && ahead < reach && Mathf.Abs(across) < bladeHalf + .35f;
            if (danger && f.Role != Role.Verge && f.Act != Do.Jump && f.Act != Do.Door) { float side = across == 0 ? f.Side : Mathf.Sign(across); if (BlockAt(f.P + truckRight * (side * 2)) == 1 && BlockAt(f.P - truckRight * (side * 2)) != 1) side = -side; f.Side = f.Role == Role.Stroll ? f.Side : side; Begin(f, Do.Jump, .62f); float need = Mathf.Max(1.2f, bladeHalf + .9f - across * side); f.Vel = truckRight * (side * need / .45f); if (d < 20) { Sound(f.Kid ? "gasp_kid" : "gasp", f.P, .5f, f.Kid ? 1.3f : Rnd(.9f, 1.1f), 25); } }
            switch (f.Act)
            {
                case Do.Door:
                    if (f.Delay > 0) { f.Delay -= dt; f.T = 0; f.Fade = 0; return; } f.Fade = Mathf.Min(1, f.Fade + dt * 5);
                    { var s = G.C.Sites[f.Site]; V2 step = s.Pos + V2.Dir(s.Yaw) * (s.HZ + .6f); if (f.T < 1.6f) { want = f.Pace; face = step - f.P; if ((step - f.P).Len < .4f) f.T = 1.6f; } else if (f.T < 3.2f) { face = truck - f.P; } else { Begin(f, Do.Wave, 2.6f); f.Cool = 12; } } break;
                case Do.Walk:
                    if (f.Role == Role.Stroll) { Stroll(f, dt, ref face); want = f.Pace; if (f.T > f.Dur) { if (d < 24 || Rnd() < .5f) Next(f); else f.T = 0; } }
                    else { V2 to = f.Goal - f.P; if (to.Len < .25f || f.T > f.Dur) { f.Act = Do.Idle; f.T = 0; f.Dur = Rnd(.4f, 2); } else { want = f.Kid ? f.Pace * 1.35f : f.Pace * .8f; face = to; } } break;
                case Do.Jump: { float k = Mth.Clamp01(f.T / f.Dur); if (f.T < .45f) f.P += f.Vel * dt; f.Hop = Mathf.Sin(Mathf.Min(1, f.T / .45f) * Mathf.PI) * .42f; face = truck - f.P; if (k >= 1) { f.Hop = 0; if (f.Role == Role.Stroll) { f.Act = Do.Look; f.T = 0; f.Dur = 1.6f; } else { Begin(f, Do.Wave, 2.2f); if (f.Role == Role.Home) f.Goal = f.P; } f.Cool = 8; } break; }
                case Do.Skate: Skate(f, dt); turn = false; break;
                case Do.Wave: case Do.Clap: case Do.Cheer: case Do.Point: case Do.Look: face = d < 70 ? truck - f.P : f.Face; if (f.T > f.Dur) Next(f); break;
                case Do.Lantern: face = d < 26 ? truck - f.P : f.Face; break;
                case Do.Chat: if (f.Pal != null && f.Pal.On) { face = f.Pal.P - f.P; if (f.Pal.Act == Do.Idle) { Begin(f.Pal, Do.Chat, f.Dur - f.T + .5f); } } if (f.T > f.Dur) Next(f); break;
                case Do.Warm: face = warmAt.Length > f.Slot && f.Role == Role.Warm ? warmAt[f.Slot] - f.P : f.Face; if (f.T > f.Dur) Next(f); break;
                case Do.Sit: turn = f.Dur < 1e5f; if (f.T > f.Dur) Next(f); break;
                case Do.Throw: { V2 at = f.P + f.Face.Unit * 6; for (int i = 0; i < folk.Length; i++) { var o = folk[i]; if (o.On && o.Kid && o != f && (o.P - f.P).Len2 < 100) { at = o.P; break; } } if (d < 14) at = truck; face = at - f.P; if (!f.Thrown && f.T > .62f) { f.Thrown = true; Throw(f, at); } if (f.T > f.Dur) Next(f); break; }
                default: if (f.T > f.Dur) Next(f); break;
            }
            if (f.Act != Do.Skate) f.Speed = Mathf.MoveTowards(f.Speed, want, dt * 4);
            if (turn && face.Len2 > .01f) { float dy = Mth.Angle(f.Yaw, face.Yaw); f.Yaw += dy * (1 - Mathf.Exp(-(f.Act == Do.Jump ? 14 : 6) * dt)); }
            if (f.Speed > .01f && f.Act is Do.Walk or Do.Door) { if (f.Role != Role.Stroll || f.Act == Do.Door) f.P += V2.Dir(f.Yaw) * (f.Speed * dt); }
            // whatever else happens, nobody is ever inside the lorry
            rel = f.P - truck; ahead = rel.Dot(truckDir); across = rel.Dot(truckRight); if (ahead > -4.3f && ahead < 5.1f && Mathf.Abs(across) < bladeHalf - .2f) f.P += truckRight * ((across < 0 ? -1 : 1) * (bladeHalf - .2f - Mathf.Abs(across)));
            f.Phase += f.Speed * dt * (f.Kid ? 5.6f : 3.7f); f.Y = Mth.Damp(f.Y, FeetY(f.P), 9, dt);
            // eyes on the lorry
            float ly = 0, lp = 0; if (d < 42 && f.Act is not (Do.Angel or Do.Shovel)) { float a = Mth.Angle(f.Yaw, (truck - f.P).Yaw); if (Mathf.Abs(a) < 2.2f) { ly = Mathf.Clamp(a, -1.25f, 1.25f); lp = -.12f * Mathf.Clamp01(1 - d / 20); } } else if (f.Act == Do.Look) ly = Mathf.Sin(f.T * 1.4f + f.Seed * 6) * .8f; else if (f.Act is Do.Idle or Do.Walk) ly = (Noise.Value(clock * .3f + f.Seed * 90, 3) - .5f) * 1.1f;
            f.Look = Mth.Damp(f.Look, ly, 5, dt); f.LookUp = Mth.Damp(f.LookUp, lp, 5, dt);
        }
        void Stroll(Person f, float dt, ref V2 face)
        {
            var r = G.C.Roads[f.Road]; f.S += f.Dir * f.Speed * dt; int seg = SegOn(f.Road, f.S + f.Dir * 2.5f); if (f.S + f.Dir < 1 || f.S + f.Dir > r.Length - 1 || seg < 0 || !G.R.S.SegOpen[seg]) { f.Dir = -f.Dir; f.S = Mathf.Clamp(f.S, 0, r.Length); f.S += f.Dir * .4f; }
            V2 d = r.Dir(f.S), mid = r.At(f.S), goal = mid + d.Right * (f.Side * (r.HalfWidth + .55f)); if (BlockAt(goal) == 1 || G.Snow.Depth(goal.X, goal.Z) > .45f) goal = mid + d.Right * (f.Side * RoadEdge(r)); face = d * f.Dir; V2 off = goal - f.P; float l = off.Len; float most = (f.Speed + 1.2f) * dt; f.P = l <= most ? goal : f.P + off * (most / l); if (l > 1.2f) face = off;
        }
        bool Skateable(V2 p) => BlockAt(p) != 1 && G.Snow.Depth(p.X, p.Z) < .09f && G.C.SurfaceAt(p.X, p.Z) == Surf.Ice;
        void Skate(Person f, float dt)
        {
            // glide in big curves; when there is no polished ice ahead, lean towards the side where there is
            V2 d = V2.Dir(f.Yaw); float look = 2.2f + f.Speed * .9f, rate = Mathf.Sin(clock * .33f + f.Seed * 40) * .35f + f.Side * .16f; bool ok = Skateable(f.P + d * look) && Skateable(f.P + d * (look * .5f)); V2 rel = truck - f.P; bool lorry = rel.Len < 13 && rel.Dot(d) > -4;
            if (!ok || lorry) { bool l = Skateable(f.P + V2.Dir(f.Yaw - .8f) * look), r = Skateable(f.P + V2.Dir(f.Yaw + .8f) * look); if (l != r) f.Side = r ? 1 : -1; if (lorry) f.Side = rel.Cross(d) > 0 ? -1 : 1; rate = f.Side * (ok ? 1.5f : 2.6f); f.Speed = Mathf.MoveTowards(f.Speed, 1.7f, dt * 4); } else f.Speed = Mathf.MoveTowards(f.Speed, f.Pace, dt * 1.6f);
            if (f.T > f.Dur) { f.T = 0; f.Dur = Rnd(9, 20); if (Rnd() < .4f) f.Side = -f.Side; } // the spin is in the pose
            if ((f.Delay -= dt) < 0) { f.Delay = 1.36f; if (TruckDist(f.P) < 34) Sound("skates", f.P, .7f, Rnd(.92f, 1.1f), 34); if (EyeDist(f.P) < 60 && f.Speed > 2) Puff(new Vector3(f.P.X, f.Y + .05f, f.P.Z), new Vector3(-d.X * .6f, .5f, -d.Z * .6f), .05f, .22f, .5f, Snowy, .5f, 1); }
            f.Vel = new V2(Mth.Damp(f.Vel.X, rate, 4, dt), 0); f.Yaw += f.Vel.X * dt; V2 p = f.P + V2.Dir(f.Yaw) * (f.Speed * dt); if (Skateable(p)) f.P = p; else { f.Yaw += f.Side * 3.2f * dt; if (!Skateable(f.P) && !InView(f.P, 2)) Drop(f); }
        }

        // ---------------------------------------------------------------- snowballs
        struct Lob { public Vector3 P, V; public float T; public bool On; } readonly Lob[] lobs = new Lob[16]; int lobAt;
        void Throw(Person f, V2 at) { var a = G.At(f.P, 0); a.y = f.Y + 1.15f * f.Scale * f.Rig.K; var b = G.At(at, .7f); float t = Mathf.Clamp((b - a).magnitude / 9, .35f, 1.2f); lobs[lobAt] = new Lob { P = a, V = new Vector3((b.x - a.x) / t, (b.y - a.y) / t + 4.9f * t, (b.z - a.z) / t), On = true }; lobAt = (lobAt + 1) % lobs.Length; }
        void StepBalls(float dt)
        {
            for (int i = 0; i < lobs.Length; i++) { ref var b = ref lobs[i]; if (!b.On) continue; b.T += dt; b.V.y -= 9.8f * dt; b.P += b.V * dt; float y = G.Top(b.P.x, b.P.z); var p = new V2(b.P.x, b.P.z); V2 rel = p - truck; bool lorry = Mathf.Abs(rel.Dot(truckRight)) < 1.3f && Mathf.Abs(rel.Dot(truckDir)) < 3.6f && b.P.y < y + 2.9f; if (b.P.y < y || lorry || b.T > 3) { b.On = false; for (int k = 0; k < 6; k++) Puff(b.P, new Vector3(Rnd(-1, 1), Rnd(.3f, 1.6f), Rnd(-1, 1)), .07f, .32f, .5f, Snowy, .8f, 2.5f); Sound("snowball", p, .5f, Rnd(.9f, 1.15f), 40); continue; } Put(ball, Matrix4x4.Translate(b.P), true); }
        }

        // ---------------------------------------------------------------- how they stand
        const float D = Mathf.Rad2Deg;
        void DrawPerson(Person f, float dt)
        {
            float size = f.Scale * f.Fade; if (size < .05f) return; var root = new Vector3(f.P.X, f.Y + f.Hop, f.P.Z); float dist = (root - eye).magnitude; bool near = dist < shadowFar; f.Seen = dist < farFolk + 40 && InView(root + Vector3.up, near ? 5 : 1.4f); if (!f.Seen) { f.Now = Think(f); return; }
            var goal = Think(f); float k = 1 - Mathf.Exp(-(f.Act == Do.Jump ? 26 : 14) * dt); if (f.Act is Do.Walk or Do.Door) k = 1 - Mathf.Exp(-24 * dt); ref var o = ref f.Now;
            o.LX += (goal.LX - o.LX) * k; o.LZ += (goal.LZ - o.LZ) * k; o.RX += (goal.RX - o.RX) * k; o.RZ += (goal.RZ - o.RZ) * k; o.GL += (goal.GL - o.GL) * k; o.GR += (goal.GR - o.GR) * k; o.GZ += (goal.GZ - o.GZ) * k; o.Pitch += (goal.Pitch - o.Pitch) * k; o.Roll += (goal.Roll - o.Roll) * k; o.Twist += (goal.Twist - o.Twist) * k; o.Bob += (goal.Bob - o.Bob) * k; o.Yaw = f.Look; o.Nod += (goal.Nod + f.LookUp - o.Nod) * k;
            var rig = f.Rig.Low != null && dist > (tier >= 2 ? 27 : 13) ? f.Rig.Low : f.Rig; float q = rig.K; float spin = f.Act == Do.Skate && f.Seed > .45f ? Mth.Smooth(f.Dur - 2.2f, f.Dur, f.T) * 6.2832f * 3 * f.Side : 0; var r = At(root, f.Yaw + spin, size); r = r * Matrix4x4.Translate(new Vector3(0, o.Bob * q, 0)); if (rig.Whole != null) { Put(rig.Whole, r, near); return; }
            var hip = new Vector3(0, .62f * q, 0); var b = About(r, f.Act == Do.Angel ? new Vector3(0, 0, 0) : hip, Quaternion.Euler(o.Pitch, o.Twist, o.Roll)); Matrix4x4 low = f.Act == Do.Angel || o.Pitch < -50 ? b : About(r, new Vector3(0, .1f * q, 0), Quaternion.Euler(0, 0, o.Roll * .35f));
            Put(rig.Body, b, near, f.Dye); Put(rig.Head, About(b, new Vector3(0, 1.24f * q, 0), Quaternion.Euler(o.Nod, o.Yaw * D - o.Twist, 0)), near);
            var al = About(b, new Vector3(rig.ArmX * q * rig.SideL, rig.ArmY * q, 0), Quaternion.Euler(o.LX, 0, 0) * Quaternion.Euler(0, 0, o.LZ * rig.SideL)); var ar = About(b, new Vector3(rig.ArmX * q * rig.SideR, rig.ArmY * q, 0), Quaternion.Euler(o.RX, 0, 0) * Quaternion.Euler(0, 0, o.RZ * rig.SideR));
            Put(rig.ArmL, al, near, f.Dye); Put(rig.ArmR, ar, near, f.Dye); Put(rig.LegL, About(low, new Vector3(.088f * q * rig.SideL, .6f * q, 0), Quaternion.Euler(o.GL, 0, o.GZ * rig.SideL)), near); Put(rig.LegR, About(low, new Vector3(.088f * q * rig.SideR, .6f * q, 0), Quaternion.Euler(o.GR, 0, o.GZ * rig.SideR)), near);
            var hand = new Vector3(.27f * q * rig.SideR, .64f * q, .05f);
            if (f.Act == Do.Shovel && dist < 90) { var h = ar * Matrix4x4.Translate(hand); Put(shovel, h * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(24, 0, 0), new Vector3(.8f, .8f, .8f)), near); if (Mathf.Sin(ShovelBeat(f)) > .93f && Rnd() < dt * 40) { var tip = h.MultiplyPoint3x4(new Vector3(0, -.8f, .4f)); Puff(tip, new Vector3(Mathf.Sin(f.Yaw + 1.2f) * 1.6f, 1.5f, Mathf.Cos(f.Yaw + 1.2f) * 1.6f), .1f, .3f, .6f, Snowy, .7f, 3); } }
            if (f.Lamp) { var h = ar.MultiplyPoint3x4(hand); float sway = Mathf.Sin(clock * 1.9f + f.Phase) * 9; var m = Matrix4x4.TRS(h, Quaternion.Euler(sway, f.Yaw * D, sway * .6f), new Vector3(1, 1, 1)); Put(lantern, m * Matrix4x4.Translate(new Vector3(0, -LanternH, 0)), near); var at = h - new Vector3(0, .2f, 0); float fl = .85f + .15f * Mathf.Sin(clock * 9 + f.Seed * 50) * Mathf.Sin(clock * 5.3f + f.Seed * 20); Glow(at, .55f * fl, Warm, .5f); Pool(new Vector3(root.x, f.Y + .06f, root.z), 1.7f, 1.7f, 0, Warm, .32f * fl); }
            // breath
            if (dist < 45 && (f.Breath -= dt) < 0) { f.Breath = f.Speed > 2 ? 1.1f : Rnd(2.2f, 3.6f); if (!Thawed(f.P)) { var m = b.MultiplyPoint3x4(new Vector3(0, 1.36f * q, .24f * q)); V2 fd = V2.Dir(f.Yaw + f.Look); for (int i = 0; i < 3; i++) Puff(m, new Vector3(fd.X * (.34f + i * .13f), .05f + i * .03f, fd.Z * (.34f + i * .13f)), .018f, .085f + i * .025f, .75f + i * .1f, Snowy, .20f, -.12f); } }
        }
        static float lanternH = -1; static float LanternH { get { if (lanternH < 0) lanternH = Models.Has("lantern") ? Models.Bound("lantern").max.y : .32f; return lanternH; } }
        float ShovelBeat(Person f) => (f.T + f.Seed * 3) * 3.1f;
        /// <summary>The pose this person is after. Degrees. Arms: X negative is forward and up, Z is out to the side.</summary>
        Pose Think(Person f)
        {
            var p = new Pose(); float t = clock + f.Seed * 30, br = Mathf.Sin(t * 1.7f); p.LZ = p.RZ = 5; p.LX = br * 1.5f; p.RX = -br * 1.5f; p.Pitch = br * .8f; bool warm = f.Role != Role.Skate && Thawed(f.P); if (!warm) { p.LX -= 10; p.RX -= 10; p.Pitch += 3; }
            if (f.Rig.Leans) { p.LX = p.RX = 0; p.LZ = p.RZ = 0; p.Pitch = 0; }
            switch (f.Act)
            {
                case Do.Idle: { float w = Mathf.Sin(t * .7f); p.Roll = w * 3; p.GL = Mathf.Max(0, w) * -4; p.GR = Mathf.Max(0, -w) * -4; p.Bob = -.008f * w * w; break; }
                case Do.Look: p.Twist = Mathf.Sin(f.T * 1.4f + f.Seed * 6) * 14; p.RX = f.Mood > .5f ? -128 : p.RX; p.RZ = f.Mood > .5f ? 18 : p.RZ; break;
                case Do.Stomp: { float s = f.T * 9; p.GL = Mathf.Max(0, Mathf.Sin(s)) * -32; p.GR = Mathf.Max(0, -Mathf.Sin(s)) * -32; p.Bob = Mathf.Abs(Mathf.Sin(s)) * .035f; p.LX = -52; p.RX = -52; p.LZ = -22 + Mathf.Sin(s * 2) * 7; p.RZ = -22 - Mathf.Sin(s * 2) * 7; break; }
                case Do.Walk: case Do.Door: Walk(f, ref p); break;
                case Do.Wave: { float s = Mathf.Sin(f.T * 10 + f.Seed * 9); bool both = f.Mood > .78f || f.Kid; p.RZ = 150 + s * 22; p.RX = 14; if (both) { p.LZ = 150 - s * 22; p.LX = 14; } p.Roll = s * 1.6f; p.Bob = f.Kid ? Mathf.Abs(Mathf.Sin(f.T * 7)) * .14f : Mathf.Abs(s) * .012f; p.Pitch = -3; break; }
                case Do.Clap: { float s = Mathf.Abs(Mathf.Sin(f.T * 8.5f + f.Seed * 7)); p.LX = p.RX = -74; p.LZ = p.RZ = -28 + s * 34; p.Bob = s * .02f; p.Pitch = 2; break; }
                case Do.Cheer: { float s = Mathf.Abs(Mathf.Sin(f.T * 6 + f.Seed * 7)); p.LZ = p.RZ = 152 - s * 14; p.LX = p.RX = 12; p.Bob = s * (f.Kid ? .22f : .12f); p.GL = p.GR = s * 6; p.Pitch = -5; break; }
                case Do.Shovel: { float s = Mathf.Sin(ShovelBeat(f)); p.Pitch = 20 - s * 12; p.Twist = s > 0 ? s * 34 : s * 8; p.RX = -48 - s * 26; p.LX = -62 - s * 26; p.LZ = -18; p.RZ = 4; p.GL = -8; p.GR = 9; p.Bob = -.02f; p.Nod = 14; break; }
                case Do.Point: { float s = Mathf.Sin(f.T * 5); p.RX = -92 + s * 3; p.RZ = 6; p.Pitch = 4; p.LZ = 18; p.LX = -8; p.Twist = -8; break; }
                case Do.Sit: { bool bench = f.Dur > 1e5f; p.GL = p.GR = -84; p.GL += Mathf.Sin(t * 1.9f) * 6; p.GR -= Mathf.Sin(t * 1.9f) * 6; p.GZ = 6; p.Bob = bench ? -.1f : -.5f; p.LX = -34; p.RX = -34; p.Pitch = bench ? -2 : -9; if (!bench) { p.LX = 24; p.RX = 24; p.LZ = p.RZ = 16; } if (TruckDist(f.P) < 30) { p.RZ = 140 + Mathf.Sin(t * 9) * 20; p.RX = 0; } break; }
                case Do.Warm: { float s = Mathf.Sin(t * 5); p.LX = -66 + s * 4; p.RX = -66 - s * 4; p.LZ = p.RZ = -8; p.Pitch = 7; p.Roll = Mathf.Sin(t * .8f) * 2.5f; p.Nod = 6; break; }
                case Do.Chat: { float s = Mathf.Sin(t * 3.1f), w = Noise.Value(t * .8f, f.Seed * 40); if (w > .5f) { p.RX = -58 + s * 16; p.RZ = 10 + s * 8; p.LX = -30 - s * 8; } p.Nod = Mathf.Sin(t * 4) * 5; p.Roll = s * 2; p.Bob = Mathf.Abs(s) * .008f; break; }
                case Do.Drink: { float s = Mathf.Sin(f.T * 1.6f); p.RX = s > .2f ? -118 : -58; p.RZ = -14; p.Nod = s > .2f ? -14 : 0; p.LX = -10; break; }
                case Do.Dance: { float s = f.T * 6.2f; p.Twist = Mathf.Sin(s * .5f) * 28; p.Roll = Mathf.Sin(s) * 7; p.Bob = Mathf.Abs(Mathf.Sin(s)) * .06f; p.LX = -60 + Mathf.Sin(s) * 45; p.RX = -60 - Mathf.Sin(s) * 45; p.LZ = p.RZ = 26; p.GL = Mathf.Max(0, Mathf.Sin(s)) * -30; p.GR = Mathf.Max(0, -Mathf.Sin(s)) * -30; break; }
                case Do.Jump: { float s = Mathf.Sin(f.T * 26); p.LZ = p.RZ = 118 + s * 24; p.LX = p.RX = 6; p.GL = -24; p.GR = 22; p.GZ = 12; p.Pitch = -10; p.Bob = 0; break; }
                case Do.Angel: { float s = Mathf.Sin(f.T * 3.6f), k = Mth.Smooth(0, .5f, f.T) * (1 - Mth.Smooth(f.Dur - .5f, f.Dur, f.T)); p.Pitch = -88 * k; p.LZ = p.RZ = (62 + s * 50) * k; p.GZ = (15 + s * 13) * k; p.Bob = .14f * k; p.Nod = 0; p.LX = p.RX = 0; break; }
                case Do.Throw: { float a = f.T < .5f ? f.T / .5f : 1, b2 = Mth.Smooth(.5f, .68f, f.T); p.RX = Mathf.Lerp(-10, -205, a) + b2 * 160; p.RZ = 8; p.Twist = Mathf.Lerp(0, 34, a) * (1 - b2) - b2 * 24; p.LX = -40; p.LZ = 20; p.Pitch = -8 * a * (1 - b2) + b2 * 18; p.GL = -14; p.GR = 12; break; }
                case Do.Lantern: { bool close = TruckDist(f.P) < 34; float s = Mathf.Sin(t * 8.5f); if (close) { p.LZ = 146 + s * 24; p.LX = 12; p.Bob = Mathf.Abs(Mathf.Sin(t * 5)) * (f.Kid ? .16f : .035f); if (!f.Lamp) { p.RZ = 146 - s * 24; p.RX = 12; } } else p.Roll = Mathf.Sin(t) * 3; if (f.Lamp) { p.RX = -78 + Mathf.Sin(t * 1.4f) * 6; p.RZ = 12; } break; }
                case Do.Skate: Glide(f, ref p); break;
            }
            return p;
        }
        void Walk(Person f, ref Pose p)
        {
            float k = Mathf.Clamp01(f.Speed / 1.1f), s = Mathf.Sin(f.Phase), amp = (f.Kid ? 40 : 29) * k; p.GL = s * amp; p.GR = -s * amp; p.LX = -s * amp * .85f - 6; p.RX = s * amp * .85f - 6; p.LZ = p.RZ = 7; p.Bob = Mathf.Abs(Mathf.Cos(f.Phase)) * .035f * k - .012f; p.Roll = Mathf.Cos(f.Phase) * 2.6f * k; p.Twist = s * 5 * k; p.Pitch = 4 * k + (f.Kid ? 4 : 0); if (f.Lamp) { p.RX = -60; p.RZ = 8; } if (f.Dog) p.RX = -22;
        }
        void Glide(Person f, ref Pose p)
        {
            float s = Mathf.Sin(clock * 2.3f + f.Seed * 9), lean = Mathf.Clamp(-f.Vel.X * 13, -24, 24); bool spin = f.T > f.Dur - 2.2f && f.Seed > .45f;
            if (f.Rig.Leans) { p.Roll = lean + s * 4; p.GR = -14 + s * 16; p.GL = -s * 9; p.Pitch = -5 + s * 3; if (f.Seed > .5f) { p.LZ = p.RZ = 36 + s * 14; } if (spin) { p.Pitch = -20; p.GR = -40; } }
            else { p.Roll = lean + s * 6; p.GR = s > 0 ? s * 38 : s * 8; p.GL = s < 0 ? -s * 38 : -s * 8; p.Pitch = 15; p.LZ = p.RZ = 52 + s * 12; p.LX = s * 26; p.RX = -s * 26; }
        }
    }
}
