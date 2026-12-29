using System;
using System.Collections.Generic;

namespace TenFoot
{
    /// <summary>Everything that is true about the game and has nothing to do with drawing it. Deterministic, no engine types.</summary>
    public sealed partial class Rules
    {
        public readonly County C; public readonly SnowField Snow; public readonly State S; public Stats T; public readonly Queue<GameEvent> Events = new(); public readonly Story Radio;
        /// <summary>Set by the truck while the flame bar is held.</summary>
        public bool Flaming; /// <summary>0..1, how hard the blade is pushing.</summary>
        public float Load01 { get; private set; } /// <summary>Pounds per second that arrive whether you drive or not.</summary>
        public double Income { get; private set; } /// <summary>What the last frames of ploughing paid per second, smoothed.</summary>
        public double DrivePay { get; private set; }
        public V2 Truck { get; private set; } public float Speed { get; private set; } /// <summary>The region the truck is in now.</summary>
        public int Here { get; private set; }
        readonly Upgrade[] all; readonly Dictionary<string, Upgrade> byId = new();
        readonly int[] siteSeg, segSlope; readonly int[] sitesBy; readonly bool[] linked; readonly float[] mainArea = new float[5], allArea = new float[5]; bool stale = true; int scan; double payFrame; float dust = 420, trim;

        public Rules(County c, SnowField snow, State s = null)
        {
            C = c; Snow = snow; S = s ?? new State(); all = Upgrades.All.ToArray(); foreach (var u in all) byId[u.Id] = u;
            int n = c.Segments.Length, m = c.Sites.Length; S.SegOpen = Fit(S.SegOpen, n); S.SiteOpen = Fit(S.SiteOpen, m); S.SlopeGone = Fit(S.SlopeGone, c.Slopes?.Length ?? 0); S.Thawed = Fit(S.Thawed, 5); if (s == null) { S.Pos = c.Start; S.Yaw = c.StartYaw; }
            linked = new bool[n]; siteSeg = new int[m]; sitesBy = new int[n]; segSlope = new int[n]; for (int i = 0; i < n; i++) segSlope[i] = -1;
            if (c.Slopes != null) for (int i = 0; i < c.Slopes.Length; i++) if (c.Slopes[i].Blocks != null) foreach (int g in c.Slopes[i].Blocks) if (g >= 0 && g < n) segSlope[g] = i;
            for (int i = 0; i < m; i++) { siteSeg[i] = NearSegment(c.Sites[i].Pos, 34); if (siteSeg[i] >= 0) sitesBy[siteSeg[i]]++; }
            foreach (var g in c.Segments) { int r = (int)g.Region; allArea[r] += g.Area; if (g.Main) mainArea[r] += g.Area; }
            foreach (var t in c.Sites) if (!t.NeedsThaw && t.Kind != SiteKind.Depot) allArea[(int)t.Region] += t.Area;
            Truck = S.Pos; Here = (int)c.RegionOf(S.Pos.X, S.Pos.Z); InitPlaces(); Radio = new Story(this); Refit();
            for (int r = 0; r < 5; r++) if (S.Thawed[r]) Snow.SetThaw(r, 1);
        }
        static bool[] Fit(bool[] a, int n) { if (a != null && a.Length == n) return a; var b = new bool[n]; if (a != null) Array.Copy(a, b, Math.Min(n, a.Length)); return b; }
        void Say(Ev k, int a = 0, double v = 0, string text = null, string who = null, V2 at = default) { if (Events.Count < 400) Events.Enqueue(new GameEvent { Kind = k, A = a, V = v, Text = text, Who = who, At = at }); }
        internal void Raise(Ev k, int a = 0, double v = 0, string text = null, string who = null, V2 at = default) => Say(k, a, v, text, who, at);
        public void Toast(string text) => Say(Ev.Toast, text: text);
        void Earn(double pounds) { if (!(pounds > 0) || double.IsInfinity(pounds)) return; double was = S.TotalPounds; S.Pounds += pounds; S.TotalPounds += pounds; Milestones(was, S.TotalPounds); }

        /// <summary>Money per second, heat, story, drivers. Once per frame.</summary>
        public void Tick(float dt, V2 truck, float speed)
        {
            if (!(dt > 0)) return; if (dt > .25f) dt = .25f; if (float.IsNaN(truck.X) || float.IsNaN(truck.Z)) truck = Truck; if (float.IsNaN(speed)) speed = 0;
            float moved = (truck - Truck).Len; if (moved < 30) S.Distance += moved; Truck = truck; Speed = MathF.Abs(speed); S.Pos = truck; S.PlayTime += dt; Here = (int)C.RegionOf(truck.X, truck.Z);
            DrivePay = DrivePay + (payFrame / dt - DrivePay) * (1 - Math.Exp(-dt / 1.5)); payFrame = 0; Load01 = Mth.Damp(Load01, loadGoal, 7, dt); loadGoal = Mth.Damp(loadGoal, 0, 5, dt);
            if (Here > S.Act && !S.Ended) { for (int i = S.Act + 1; i <= Here; i++) Radio.Cue("act" + i); S.Act = Here; Say(Ev.ActStart, Here, at: truck); stale = true; }
            if (stale) Recount(); Earn(Income * dt); Drive(dt); Warmth(dt); Thawing(dt); Coax(dt); Sweepstakes(dt); Near(dt); Record(dt); Radio.Tick(dt); HintTick(dt);
        }

        // ---------------------------------------------------------------- ploughing
        float loadGoal; const double Unit = .12; /* pounds for one plain square metre in the village */
        /// <summary>What a square metre is worth in a region right now.</summary>
        public double PayRate(int r) => Unit * RegionPay(r) * Springs() * payMul; double payMul = 1, trafficMul = 1;
        double RegionPay(int r) => Balance.RegionPay[r]; int springs; double Springs() => Math.Pow(Balance.SpringPay, springs);

        /// <summary>Blade, wings, brine and flame for this frame's move. a and b are the middle of the blade's edge before and after.</summary>
        public Swept Plough(V2 a, float yawA, V2 b, float yawB, float dt)
        {
            Swept w = default; if (!(dt > 0) || float.IsNaN(a.X + a.Z + b.X + b.Z + yawA + yawB)) return w; float len = (b - a).Len; if (len > 12) return w; V2 fa = V2.Dir(yawA), fb = V2.Dir(yawB);
            if (len > 1e-4f)
            {
                w = Snow.Sweep(T.Blade, a, yawA, b, yawB);
                if (T.WingR || T.WingL)
                {
                    var wb = T.Blade; wb.Width = T.WingWidth; wb.Vee = false; wb.Cast = Cast.Right; float off = (T.Blade.Width + T.WingWidth) * .5f - .3f;
                    if (T.WingR) w.Add(Snow.Sweep(wb, a + fa.Right * off - fa * 1.2f, yawA, b + fb.Right * off - fb * 1.2f, yawB));
                    if (T.WingL) { wb.Cast = Cast.Left; w.Add(Snow.Sweep(wb, a - fa.Right * off - fa * 1.2f, yawA, b - fb.Right * off - fb * 1.2f, yawB)); }
                }
                if (T.Brine) { float m = Snow.Melt(b - fb * 8.2f, T.BrineWidth * .5f, .55f, dt); w.Paid += m; w.Bared += m; }
            }
            if (Flaming && T.Flame) { float m = Snow.Melt(b + fb * (1.2f + T.MeltRadius), T.MeltRadius, T.MeltRate, dt); w.Paid += m; w.Bared += m; S.Heat = MathF.Min(1, S.Heat + dt * .03f); }
            int r = (int)C.RegionOf(b.X, b.Z); double rate = PayRate(r), pay = w.Paid * rate * (1 + .45 * Math.Max(0, w.Depth - .6)); if (T.SnowPrice > 0) pay += w.Volume * T.SnowPrice * rate; if (w.Polished > 0) { pay += w.Polished * rate * T.IceRate; S.Polished += w.Polished; }
            if (S.TotalPounds < Balance.FirstPounds) pay *= 2.2; /* the first minute of the first day */ if (pay > 0) { Earn(pay); payFrame += pay; } S.Bared += w.Bared; S.Volume += w.Volume;
            loadGoal = MathF.Max(loadGoal, Mth.Clamp01(Resist(w.Depth, r) * .42f + (w.Volume / dt) * .012f / MathF.Max(1, T.Push * .5f)));
            float half = T.Blade.Width * .5f + (T.WingR || T.WingL ? T.WingWidth : 0); for (int i = -2; i <= 2; i++) { V2 p = b + fb.Right * (half * .5f * i); Look(C.OwnerAt(p.X, p.Z)); }
            if (T.Brine) { V2 p = b - fb * 8.2f; Look(C.OwnerAt(p.X, p.Z)); } return w;
        }
        void Look(int owner) { if (owner <= 0) return; owner--; int n = C.Segments.Length; if (owner < n) TrySegment(owner); else if (owner - n < C.Sites.Length) TrySite(owner - n); }
        /// <summary>Share of a segment that has to be bare before the rest gives up.</summary>
        bool anyOpen; /// <summary>The very first road is asked for less: three passes and it is yours.</summary>
        float SegNeed(int i) { if (!anyOpen) { for (int k0 = 0; k0 < S.SegOpen.Length && !anyOpen; k0++) anyOpen = S.SegOpen[k0]; if (!anyOpen) return .74f; } float k = T.Anglers ? .76f : .89f; if (T.Projectionist && NextToOpen(i)) k = .5f; return k-Coaxed(i); }
        /// <summary>What share of a piece has to be clear, in per cent, for people to read.</summary>
        public int NeedShown(int i) => (uint)i < (uint)C.Segments.Length ? Math.Min(100, (int)MathF.Round(SegNeed(i) * 100) + 1) : 90;
        bool NextToOpen(int i) { foreach (int j in C.Segments[i].Next) if (j >= 0 && j < S.SegOpen.Length && S.SegOpen[j]) return true; return false; }
        public bool SegBlocked(int i) => segSlope[i] >= 0 && !S.SlopeGone[segSlope[i]];
        void TrySegment(int i) { if (S.SegOpen[i] || SegBlocked(i) || Snow.SegmentDone(i) < SegNeed(i)) return; OpenSegment(i, true); }
        void OpenSegment(int i, bool pays)
        {
            if (S.SegOpen[i]) return; S.SegOpen[i] = true; stale = true; var g = C.Segments[i]; if (pays) Snow.FinishSegment(i); double pay = pays ? g.Area * PayRate((int)g.Region) * Balance.OpenBonus : 0; Earn(pay); Say(Ev.SegmentOpen, i, pay, at: g.Mid);
            int r = (int)g.Region; if (pays && CanThaw(r) && S.Flags.Add("ready" + r)) Say(Ev.RegionReady, r, at: C.Regions[r].ThawFrom); Radio.Opened(i);
        }
        float SiteNeed(int i) => T.Projectionist && siteSeg[i] >= 0 && S.SegOpen[siteSeg[i]] ? .42f : .8f-Coaxed(C.Segments.Length+i);
        void TrySite(int i) { var t = C.Sites[i]; if (S.SiteOpen[i] || Under(t) || Snow.SiteDone(i) < SiteNeed(i)) return; OpenSite(i, true); }
        // The last awkward corner: whoever has been working at a half-cleared place for a while is asked for less and less of it.
        float[] coax; float coaxAt; float Coaxed(int k) => coax == null ? 0 : Mth.Clamp((coax[k]-20)/40, 0, 1)*.3f;
        void Coax(float dt)
        {
            if ((coaxAt -= dt) > 0) return; coaxAt = .5f; int n = C.Segments.Length; coax ??= new float[n+C.Sites.Length];
            for (int i = 0; i < n; i++) { if (S.SegOpen[i] || SegBlocked(i)) continue; var g = C.Segments[i]; if ((g.Mid-Truck).Len < 26 && Snow.SegmentDone(i) > .5f) coax[i] += .5f; }
            for (int i = 0; i < C.Sites.Length; i++) { var t = C.Sites[i]; if (S.SiteOpen[i] || Under(t)) continue; if ((t.Pos-Truck).Len < MathF.Max(t.HX, t.HZ)+9 && Snow.SiteDone(i) > .4f) coax[n+i] += .5f; }
        }
        /// <summary>At street level, below nine metres of old snow.</summary>
        bool Under(Site t) => t.NeedsThaw && !S.Thawed[(int)t.Region] && !S.Endless;
        void OpenSite(int i, bool dug)
        {
            if (S.SiteOpen[i]) return; S.SiteOpen[i] = true; stale = true; var t = C.Sites[i]; if (dug) Snow.FinishSite(i); int bis = Math.Max(0, t.Biscuits); S.Biscuits += bis; int r = (int)t.Region; double pay = Math.Max(20, t.Area) * PayRate(r) * Balance.SiteBonus; Earn(pay);
            Say(Ev.SiteOpen, i, bis, t.Line, t.Name, t.Pos); if (t.Kind == SiteKind.Secret) Say(Ev.Secret, i, bis, t.Line, t.Name, t.Pos); if (t.Warmth > 0) FindWarm();
            if (dug && T.Sledge && S.Riders < 6 && t.Kind != SiteKind.Secret && t.Kind != SiteKind.Machine) S.Riders++; if (dug && CanThaw(r) && S.Flags.Add("ready" + r)) Say(Ev.RegionReady, r, at: C.Regions[r].ThawFrom); Radio.Dug(i);
        }
        /// <summary>Looks at a few segments and sites each frame, for things that came free some other way (melting, avalanches).</summary>
        void Sweepstakes(float dt)
        {
            int n = C.Segments.Length + C.Sites.Length; if (n > 0) for (int k = 0; k < 3; k++) { scan = (scan + 1) % n; if (scan < C.Segments.Length) TrySegment(scan); else TrySite(scan - C.Segments.Length); }
            if (T.Anglers && (trim -= dt) < 0 && Speed > 1) { trim = .5f; float m = Snow.Melt(Truck, 7, .5f, .5f); if (m > 0) Earn(m * PayRate(Here) * .5); }
            if ((dust -= dt) < 0) { dust = 600; if (!S.Ended || S.Endless) { Snow.Dust(S.Endless ? .12f : .035f); dusted = 240; } }
        }
        float dusted;
        /// <summary>Things that happen because the truck is close: the tow hook, the sledge's passengers, the notice, home.</summary>
        void Near(float dt)
        {
            if (T.Tow) for (int i = 0; i < C.Sites.Length; i++) { var t = C.Sites[i]; if (S.SiteOpen[i] || !(t.Kind is SiteKind.Car or SiteKind.Van or SiteKind.Bus or SiteKind.Boat or SiteKind.Tram) || Under(t)) continue; if ((t.Pos - Truck).Len2 < T.TowRange * T.TowRange) { OpenSite(i, true); break; } }
            for (int i = 0; i < C.Sites.Length; i++) if (!S.SiteOpen[i] && C.Sites[i].Area < 1 && (C.Sites[i].Pos - Truck).Len2 < 100 && !Under(C.Sites[i])) OpenSite(i, false);
            if (S.Riders > 0 && InWarm) { int k = S.Riders; S.Riders = 0; S.Homes += k; S.Biscuits += k; stale = true; Say(Ev.Toast, k, k, k == 1 ? "One person home. One biscuit." : k + " people home, and they baked."); }
            if (NoticeReady && !S.Notice && (NoticeAt - Truck).Len < 16) TakeNotice(); if (S.Ended && !S.Homecoming && (C.Depot - Truck).Len < 45) { S.Homecoming = true; Say(Ev.Credits, at: Truck); }
        }

        // ---------------------------------------------------------------- traffic
        /// <summary>Open, and joined to the depot by open road.</summary>
        public bool Connected(int seg) => seg >= 0 && seg < linked.Length && linked[seg]; public float BusRoute { get; private set; } public int LinkedCount { get; private set; }
        readonly Queue<int> bfs = new(); float[] far; double traffic, crew, busPay;
        void Recount()
        {
            stale = false; Array.Clear(linked, 0, linked.Length); LinkedCount = 0; bfs.Clear(); int n = C.Segments.Length; float best = 1e9f; int first = -1;
            for (int i = 0; i < n; i++) if (S.SegOpen[i]) { float d = (C.Segments[i].Mid - C.Depot).Len - C.Segments[i].Radius; if (d < best) { best = d; first = i; } } if (first >= 0 && best < 70) { bfs.Enqueue(first); linked[first] = true; }
            while (bfs.Count > 0) { int i = bfs.Dequeue(); LinkedCount++; foreach (int j in C.Segments[i].Next) if (j >= 0 && j < n && S.SegOpen[j] && !linked[j]) { linked[j] = true; bfs.Enqueue(j); } }
            traffic = 0; double mean = 0; int open = 0; for (int i = 0; i < n; i++) if (S.SegOpen[i]) { double k = SegTraffic(i); traffic += k; mean += RegionPay((int)C.Segments[i].Region) * (S.Thawed[(int)C.Segments[i].Region] ? 2 : 1); open++; } mean = open > 0 ? mean / open : 1;
            if (T.Skaters) foreach (var g in C.Segments) if (g.Ice && S.SegOpen[g.Id]) traffic += g.Area * Unit * RegionPay(1) * .0015 * trafficMul;
            BusRoute = T.Bus && first >= 0 ? Longest(first) : 0; busPay = BusRoute * Unit * mean * Balance.BusPerMetre * trafficMul; crew = 0; for (int i = 0; i < S.Drivers.Count; i++) { driverRate[i] = DriverPay(i); crew += driverRate[i]; } Income = Math.Max(S.Pension, traffic + busPay + crew); if (double.IsNaN(Income) || double.IsInfinity(Income)) Income = 0;
        }
        /// <summary>Pounds per second from one open segment.</summary>
        public double SegTraffic(int i)
        {
            if (!S.SegOpen[i]) return 0; var g = C.Segments[i]; int r = (int)g.Region; int beside = 0; if (sitesBy[i] > 0) for (int k = 0; k < siteSeg.Length; k++) if (siteSeg[k] == i && S.SiteOpen[k]) beside++;
            return Unit * Balance.Traffic * Balance.RegionTraffic[r] * (g.Main ? 2 : 1) * (1 + .25 * Math.Min(8, beside)) * (S.Thawed[r] ? 5 : 1) * (linked[i] ? 1 : .25) * trafficMul;
        }
        float LenOf(int i) { var g = C.Segments[i]; float l = g.S1 - g.S0; return l > 1 ? l : g.Radius * 1.6f; }
        /// <summary>The longest way through the joined-up roads, in metres: walk to the farthest place, then from there to the farthest again.</summary>
        float Longest(int from) { int a = Farthest(from, out _); Farthest(a, out float d); return d; }
        int Farthest(int from, out float dist)
        {
            int n = C.Segments.Length; far ??= new float[n]; for (int i = 0; i < n; i++) far[i] = -1; far[from] = LenOf(from); bfs.Clear(); bfs.Enqueue(from); int best = from;
            while (bfs.Count > 0) { int i = bfs.Dequeue(); if (far[i] > far[best]) best = i; foreach (int j in C.Segments[i].Next) if (j >= 0 && j < n && linked[j] && far[j] < 0) { far[j] = far[i] + LenOf(j); bfs.Enqueue(j); } } dist = far[best]; return best;
        }
        int NearSegment(V2 p, float reach)
        {
            int best = -1; float bd = reach; for (int i = 0; i < C.Segments.Length; i++) { var g = C.Segments[i]; float d; if (g.RoadId >= 0 && g.RoadId < C.Roads.Length) { var rd = C.Roads[g.RoadId]; d = 1e9f; for (int k = 0; k <= 4; k++) d = MathF.Min(d, (rd.At(Mth.Lerp(g.S0, g.S1, k / 4f)) - p).Len); d -= rd.HalfWidth; } else d = (g.Mid - p).Len - g.Radius; if (d < bd) { bd = d; best = i; } } return best;
        }
    }

    /// <summary>The numbers the balance bot tunes.</summary>
    public static class Balance
    {
        /// <summary>Worth of a square metre by region, before springs and upgrades.</summary>
        public static readonly double[] RegionPay = { 1, 2.6, 7, 19, 50 };
        /// <summary>The same for what drives past every second: the first roads have to be worth hearing about.</summary>
        public static readonly double[] RegionTraffic = { 3, 5, 9, 19, 50 };
        public static readonly float[] Cold = { 1, 1.2f, 1.5f, 1.6f, 2.1f };
        public static double FirstPounds = 12, SpringPay = 2.2, /* she pulls this much harder after every thaw, so the next place is quicker straight away */ SpringPush = 3.8, Inflation = 10, WhipRound = 70, OpenBonus = .8, SiteBonus = 1.3, Traffic = .2, BusPerMetre = .012, DriverPerMetre = .3, FundPay = 1.2; public static float FirstTank = 75, EnginePush = 1.27f; /// <summary>How heavy the snow lies by region: wind packs it.</summary>
        public static double[] Heavy = { .74, 3.1, 45, 400, 1150 };
    }
}
