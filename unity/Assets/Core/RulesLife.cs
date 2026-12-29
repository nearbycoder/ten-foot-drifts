using System;
using System.Collections.Generic;

namespace TenFoot
{
    public sealed partial class Rules
    {
        // ---------------------------------------------------------------- heat
        readonly List<WarmSpot> warm = new(); readonly List<string> warmNames = new(); float iced, tow; bool lowSaid, wasWarm; int depotWarm;
        /// <summary>0..1, set by the weather if there is any. The station makes its own.</summary>
        public float Blizzard; public bool InWarm { get; private set; } public bool Iced => iced > 0; /// <summary>Seconds of warmth left at this rate, for the gauge.</summary>
        public float SecondsLeft { get; private set; } = 75; public IReadOnlyList<WarmSpot> WarmSpots => warm;
        void FindWarm()
        {
            warm.Clear(); warmNames.Clear(); warm.Add(new WarmSpot { Pos = C.Depot, Radius = 14 * T.WarmReach, SiteId = -1 }); warmNames.Add("the depot");
            if (C.Warm != null) foreach (var w in C.Warm) { if (w.SiteId >= 0 && !(w.SiteId < S.SiteOpen.Length && S.SiteOpen[w.SiteId])) continue; var k = w; k.Radius *= T.WarmReach; warm.Add(k); warmNames.Add(w.SiteId >= 0 ? C.Sites[w.SiteId].Name : (w.Pos - C.Spring).Len < 25 ? "the hot spring" : (w.Pos - C.Depot).Len < 25 ? "the depot" : "the brazier"); }
            for (int i = 0; i < C.Sites.Length; i++) { var t = C.Sites[i]; if (t.Warmth <= 0 || !S.SiteOpen[i]) continue; bool had = false; foreach (var w in warm) if (w.SiteId == i) { had = true; break; } if (had) continue; warm.Add(new WarmSpot { Pos = t.Pos, Radius = MathF.Max(t.Warmth, MathF.Max(t.HX, t.HZ) + 5) * T.WarmReach, SiteId = i }); warmNames.Add(t.Name); }
            foreach (var p in S.Stalls) { warm.Add(new WarmSpot { Pos = p, Radius = 11 * T.WarmReach, SiteId = -1 }); warmNames.Add("your tea stall"); }
        }
        /// <summary>1 beside something warm, falling to 0 at the edge.</summary>
        public float WarmthAt(V2 p) { float k = 0; for (int i = 0; i < warm.Count; i++) { float r = warm[i].Radius; float d2 = (warm[i].Pos - p).Len2; if (d2 < r * r) k = MathF.Max(k, Mth.Clamp01(1.6f * (1 - MathF.Sqrt(d2) / r) + .15f)); } return k; }
        /// <summary>How fast the cold gets in here: 1 in the village on a still day, 0 where it is spring.</summary>
        public float ColdAt(V2 p) { int r = (int)C.RegionOf(p.X, p.Z); if (S.Thawed[r] || S.Ended) return 0; return Balance.Cold[r] * (1 + MathF.Max(0, C.Ground(p.X, p.Z) - 90) * .0022f) * (1 + .5f * Mth.Clamp01(Blizzard)); }
        int NearWarm(V2 p) { int b = 0; float bd = 1e9f; for (int i = 0; i < warm.Count; i++) { float d = (warm[i].Pos - p).Len - warm[i].Radius * .5f; if (d < bd) { bd = d; b = i; } } return b; }
        public V2 NearestWarm(V2 p) => warm.Count == 0 ? C.Depot : warm[NearWarm(p)].Pos; public string WarmName(V2 p) => warm.Count == 0 ? "the depot" : warmNames[NearWarm(p)];
        /// <summary>Somebody is reading the map: the stove waits.</summary>
        public bool Still; bool FirstRoad { get { if (!anyOpen) for (int i = 0; i < S.SegOpen.Length && !anyOpen; i++) anyOpen = S.SegOpen[i]; return anyOpen; } }
        void Warmth(float dt)
        {
            float w = WarmthAt(Truck), cold = ColdAt(Truck); InWarm = w > 0; float drain = cold * T.HeatDrain * (1 + .012f * Speed) / (Balance.FirstTank * T.HeatMax); if (S.TotalPounds < 400 && !FirstRoad) drain *= .4f; /* nobody freezes before their first road is open */ SecondsLeft = drain > 0 ? S.Heat / drain : 999;
            if (iced > 0) { iced -= dt; S.Heat = 0; if (InWarm) { iced = 0; } else if (iced <= 0) { iced = 0; TowHome(); } if (iced > 0) return; }
            if (InWarm) { S.Heat = MathF.Min(1, S.Heat + dt / 3.4f * (.6f + .5f * w)); lowSaid = false; if (T.Flask) S.FlaskFull = true; if (!wasWarm) { wasWarm = true; Say(Ev.Warm, at: NearestWarm(Truck)); } return; }
            wasWarm = false; if (Still) return; if (cold <= 0) { S.Heat = MathF.Min(1, S.Heat + dt * .08f); return; }
            if (T.StoveFloor > 0 && S.Heat < T.StoveFloor) drain *= .28f; S.Heat -= drain * dt; if (S.Heat < .24f && !lowSaid) { lowSaid = true; Say(Ev.HeatLow, at: NearestWarm(Truck)); Radio.Cue("low"); } else if (S.Heat > .4f) lowSaid = false;
            if (S.Heat > 0) return; S.Heat = 0; if (T.Flask && S.FlaskFull) { UseFlask(); return; } iced = 6; Say(Ev.IcedOver, at: Truck); Radio.Cue("iced");
        }
        /// <summary>One full warm-up, wherever you are.</summary>
        public bool UseFlask() { if (!T.Flask || !S.FlaskFull || S.Heat > .97f) return false; S.FlaskFull = false; S.Heat = 1; iced = 0; Say(Ev.Toast, text: "Flask of tea. It refills anywhere warm."); return true; }
        void TowHome() { V2 at = NearestWarm(Truck); S.Tows++; S.Heat = .55f; Say(Ev.Towed, S.Tows, at: at, text: "Towed to " + WarmName(at) + ". Nothing lost."); Radio.Cue("towed"); }
        /// <summary>She asked for it herself, over the radio: the way out of any corner. Costs nothing.</summary>
        public void CallTow() { iced = 0; float h = S.Heat; TowHome(); S.Heat = MathF.Max(h, S.Heat); }
        /// <summary>Puts a tea stall down here. Moves the oldest one if they are all out.</summary>
        public bool PlaceStall(V2 at) { int max = L("teastall"); if (max <= 0 || float.IsNaN(at.X + at.Z)) return false; while (S.Stalls.Count >= max) S.Stalls.RemoveAt(0); S.Stalls.Add(at); FindWarm(); Say(Ev.Toast, text: "Tea stall open. It is warm here now."); return true; }
        public int StallsLeft => Math.Max(0, L("teastall") - S.Stalls.Count);
        /// <summary>The nearest thing still under the snow that is worth digging for.</summary>
        public Site ProbeNear(V2 p, float range) { Site best = null; float bd = range; for (int i = 0; i < C.Sites.Length; i++) { var t = C.Sites[i]; if (S.SiteOpen[i] || Under(t)) continue; float d = (t.Pos - p).Len; if (d < bd) { bd = d; best = t; } } return best; }

        // ---------------------------------------------------------------- regions and spring
        public float RegionProgress(int r) { if (r < 0 || r > 4) return 0; if (S.Thawed[r]) return 1; if (mainArea[r] <= 0) return RegionDug(r); float a = 0; foreach (var g in C.Segments) if (g.Main && (int)g.Region == r && S.SegOpen[g.Id]) a += g.Area; return Mth.Clamp01(a / mainArea[r]); }
        /// <summary>For the sign at the top: like RegionProgress, but a road that is half cleared counts for half, so the bar moves from the first metre. The last one per cent waits until every piece is open.</summary>
        public float RegionShown(int r) { float k = RegionProgress(r); if (k > .999f || r < 0 || r > 4 || mainArea[r] <= 0) return k; float a = 0; foreach (var g in C.Segments) if (g.Main && (int)g.Region == r && !S.SegOpen[g.Id]) a += g.Area * Math.Min(1, Snow.SegmentDone(g.Id)); return Math.Min(.99f, k + a / mainArea[r]); }
        public float RegionDug(int r) { if (r < 0 || r > 4 || allArea[r] <= 0) return 0; float a = 0; foreach (var g in C.Segments) if ((int)g.Region == r && S.SegOpen[g.Id]) a += g.Area; foreach (var t in C.Sites) if ((int)t.Region == r && !t.NeedsThaw && t.Kind != SiteKind.Depot && S.SiteOpen[t.Id]) a += t.Area; return Mth.Clamp01(a / allArea[r]); }
        /// <summary>How much of everything has to be out before a place can have its spring.</summary>
        public const float ThawNeed = .6f; public bool CanThaw(int r) => r >= 0 && r < 4 && !S.Thawed[r] && !S.Ended && S.ThawRegion < 0 && RegionProgress(r) > .999f && RegionDug(r) >= ThawNeed;
        public (string a, string b) ThawChoices(int r) => r switch { 0 => ("sp_urns", "sp_spanners"), 1 => ("sp_skaters", "sp_anglers"), 2 => ("sp_guide", "sp_brass"), 3 => ("sp_trams", "sp_cinema"), _ => ("", "") };
        /// <summary>0 frozen .. 1 spring, while it rolls and after.</summary>
        public float ThawLevel(int r) => r < 0 || r > 4 ? 0 : S.ThawRegion == r ? Mth.Clamp01(S.Thawing) : S.Thawed[r] ? 1 : 0;
        /// <summary>Levels of a tune-up that go with the snow: half of them, rounded down.</summary>
        public int TuneLoss(string id) => Find(id) is { Tune: true } ? Level(id) / 2 : 0;
        const float ThawSeconds = 14;
        /// <summary>Spring, for good. Costs the money and half of every tune-up; the bolt-ons and the people stay.</summary>
        public void Thaw(int r, string choice)
        {
            if (!CanThaw(r)) return; var (a, b) = ThawChoices(r); if (choice != a && choice != b) choice = a; S.Pounds = 0; foreach (var u in all) if (u.Tune && Level(u.Id) > 0) S.Levels[u.Id] -= TuneLoss(u.Id);
            S.Levels[choice] = 1; S.Choice = S.Choice.Length == 0 ? choice : S.Choice + "," + choice; S.Thawed[r] = true; S.ThawRegion = r; S.Thawing = 0; S.Heat = 1; iced = 0; Refit(); Say(Ev.ThawStart, r, at: C.Regions[r].ThawFrom); Radio.Cue("thaw" + r);
        }
        void Thawing(float dt)
        {
            int r = S.ThawRegion; if (r < 0) return; S.Thawing = MathF.Min(1, MathF.Max(0, S.Thawing) + dt / ThawSeconds); V2 from = C.Regions[r].ThawFrom; float wave = S.Thawing >= 1 ? 1e6f : S.Thawing * 1.15f * MathF.Max(60, C.Regions[r].Radius); int k = 0;
            for (int i = 0; i < C.Segments.Length; i++) if (!S.SegOpen[i] && (int)C.Segments[i].Region == r && (C.Segments[i].Mid - from).Len < wave) { OpenSegment(i, false); if (++k > 2 && S.Thawing < 1) break; } k = 0;
            for (int i = 0; i < C.Sites.Length; i++) if (!S.SiteOpen[i] && (int)C.Sites[i].Region == r && C.Sites[i].Kind != SiteKind.Machine && (C.Sites[i].Pos - from).Len < wave) { OpenSite(i, false); if (++k > 1 && S.Thawing < 1) break; }
            if (S.Thawing < 1) return; Snow.SetThaw(r, 1); /* the view takes it down slowly before this */ S.ThawRegion = -1; S.Thawing = -1; stale = true; FindWarm(); Say(Ev.ThawDone, r, at: from); Recount(); double gift = Income * Balance.WhipRound + PayRate(Math.Min(4, r + 1)) * 120; Earn(gift); Toast(C.Regions[r].Name + " had a whip-round for you: " + Words.Money(gift) + "."); Radio.Cue("thawed" + r);
        }

        // ---------------------------------------------------------------- slopes
        readonly List<(int id, float t)> falling = new();
        /// <summary>Sounds the horn. Any slope in range that is still up there comes down.</summary>
        public bool Horn(V2 at, float yaw)
        {
            S.Horns++; bool went = false; if (C.Slopes != null) for (int i = 0; i < C.Slopes.Length; i++) { var s = C.Slopes[i]; if (S.SlopeGone[i] || falling.Exists(f => f.id == i) || (s.Trigger - at).Len > (T.Horn ? s.TriggerRadius + T.HornRange : MathF.Max(8, s.TriggerRadius * .6f))) continue; falling.Add((i, 16)); Say(Ev.Avalanche, i, at: s.Top, text: s.Name); went = true; }
            if (went) Radio.Cue("avalanche"); return went;
        }
        public bool Falling(int slope) { foreach (var f in falling) if (f.id == slope) return true; return false; }
        /// <summary>The snow has landed: moves it, pays for it, frees the road below.</summary>
        public bool AvalancheDone(int slope)
        {
            falling.RemoveAll(f => f.id == slope); if (C.Slopes == null || slope < 0 || slope >= C.Slopes.Length || S.SlopeGone[slope]) return false; S.SlopeGone[slope] = true; var s = C.Slopes[slope]; float w = MathF.Max(8, s.Width);
            for (int k = 0; k < 5; k++) Snow.Add(V2.Lerp(s.Top, s.Bottom, k / 5f), w * .5f, -1.6f); Snow.Add(s.Bottom, w * .55f, .7f); int r = (int)C.RegionOf(s.Bottom.X, s.Bottom.Z); double pay = PayRate(r) * 1500; Earn(pay); Say(Ev.Toast, slope, pay, text: s.Name + " came down. " + Words.Money(pay) + " from the insurers.", at: s.Bottom); return true;
        }

        // ---------------------------------------------------------------- drivers
        readonly double[] driverRate = new double[8]; static readonly string[] Crew = { "Moira", "Desmond", "The Twins", "The Vicar" }; static readonly string[] CrewModel = { "moira", "person_b", "person_d", "person_f" };
        public double DriverRate(int i) => i >= 0 && i < S.Drivers.Count ? driverRate[i] : 0;
        void Hire(string id) { int i = Math.Clamp(id[^1] - '1', 0, 3); while (S.Drivers.Count <= i) { int k = S.Drivers.Count; var d = new Driver { Name = Crew[k], Model = CrewModel[k], Id = "driver_" + (k + 1) }; S.Drivers.Add(d); Round(k); Say(Ev.DriverHired, k, text: d.Name, at: C.Depot); } }
        double DriverPay(int i)
        {
            var d = S.Drivers[i]; int n = d.Path.Length; if (n < 2) return 0; double k = 0; for (int j = 0; j < 48; j++) { V2 p = d.Path[(int)((j + .5f) / 48 * n)]; int o = C.OwnerAt(p.X, p.Z) - 1; int r = (int)C.RegionOf(p.X, p.Z); if (S.Thawed[r]) k += RegionPay(r) * 2; else if (o >= 0 && (o < C.Segments.Length ? S.SegOpen[o] : o - C.Segments.Length < S.SiteOpen.Length && S.SiteOpen[o - C.Segments.Length])) k += RegionPay(r); }
            return k / 48 * T.DriverSpeed * Unit * Balance.DriverPerMetre * trafficMul * (T.Dispatch ? 2 : 1);
        }
        readonly List<int> run = new(), bestRun = new();
        /// <summary>A sensible round along open road for somebody nobody has shown one: down one side and back up the other, on the left.</summary>
        void Round(int who)
        {
            var d = S.Drivers[who]; bestRun.Clear(); float best = -1; for (int r = 0; r < C.Roads.Length; r++)
            {
                run.Clear(); float len = 0; bool used = false; void Take() { float k = (used ? .35f : 1) * MathF.Min(len, 420) * (1 + .4f * (float)Math.Log10(RegionPay((int)C.Roads[r].Region))); if (run.Count > 0 && k > best) { best = k; bestRun.Clear(); bestRun.AddRange(run); } run.Clear(); len = 0; used = false; }
                for (int i = 0; i < C.Segments.Length; i++) { var g = C.Segments[i]; if (g.RoadId != r) continue; if (!S.SegOpen[i] || len > 420) Take(); if (!S.SegOpen[i]) continue; run.Add(i); len += g.S1 - g.S0; for (int o = 0; o < S.Drivers.Count; o++) if (o != who && S.Drivers[o].Path.Length > 4 && C.OwnerAt(S.Drivers[o].Path[S.Drivers[o].Path.Length / 4].X, S.Drivers[o].Path[S.Drivers[o].Path.Length / 4].Z) == i + 1) used = true; } Take();
            }
            if (bestRun.Count == 0) { d.Path = Array.Empty<V2>(); d.Yaw = Array.Empty<float>(); return; }
            var road = C.Roads[C.Segments[bestRun[0]].RoadId]; float a = 1e9f, b = -1e9f; foreach (int i in bestRun) { a = MathF.Min(a, C.Segments[i].S0); b = MathF.Max(b, C.Segments[i].S1); } a += 4; b = MathF.Max(a + 4, b - 4); const float step = .6f; int m = Math.Max(8, (int)((b - a) / step)), turn = 14; var path = new V2[m * 2 + turn * 2]; var yaw = new float[path.Length]; float side = road.HalfWidth * .45f; int w = 0;
            for (int i = 0; i < m; i++) { float s = a + (b - a) * i / m; path[w++] = road.At(s) - road.Dir(s).Right * side; } for (int i = 0; i < turn; i++) { float t = MathF.PI * i / turn; var u = road.Dir(b); path[w++] = road.At(b) - u.Right * (side * MathF.Cos(t)) + u * (side * MathF.Sin(t)); }
            for (int i = 0; i < m; i++) { float s = b - (b - a) * i / m; path[w++] = road.At(s) + road.Dir(s).Right * side; } for (int i = 0; i < turn; i++) { float t = MathF.PI * i / turn; var u = road.Dir(a); path[w++] = road.At(a) + u.Right * (side * MathF.Cos(t)) - u * (side * MathF.Sin(t)); }
            for (int i = 0; i < w; i++) yaw[i] = (path[(i + 1) % w] - path[(i + w - 1) % w]).Yaw; d.Path = path; d.Yaw = yaw; d.At = 0; d.Back = false; d.Auto = true; stale = true;
        }
        float brush; int brushWho;
        void Drive(float dt)
        {
            for (int i = 0; i < falling.Count; i++) { var f = falling[i]; f.t -= dt; falling[i] = f; if (f.t <= 0) { AvalancheDone(f.id); break; } }
            dusted = MathF.Max(0, dusted - dt); bool clean = dusted > 0 && (brush -= dt) < 0 && S.Drivers.Count > 0; if (clean) { brush = .2f; brushWho = (brushWho + 1) % S.Drivers.Count; }
            for (int i = 0; i < S.Drivers.Count; i++)
            {
                var d = S.Drivers[i]; int n = d.Path.Length; if (n < 2) { if (d.Auto && (d.At += dt) > 5) { d.At = 0; Round(i); } continue; } d.Earned += driverRate[i] * dt; bool loop = (d.Path[0] - d.Path[n - 1]).Len < 9; float k = dt * 10 * (T.DriverSpeed / 6); if (d.Back) k = -k; d.At += k;
                if (d.At >= n - 1) { if (loop) { d.At = 0; if (d.Auto) { Round(i); n = d.Path.Length; if (n < 2) continue; } } else { d.At = n - 1.001f; d.Back = true; } } else if (d.At < 0) { d.At = 0; d.Back = false; if (d.Auto) { Round(i); n = d.Path.Length; if (n < 2) continue; } }
                int q = Math.Clamp((int)d.At, 0, n - 2); float t = Mth.Clamp01(d.At - q); V2 p = V2.Lerp(d.Path[q], d.Path[q + 1], t); d.Speed = (d.Path[q + 1] - d.Path[q]).Len * 10 * (T.DriverSpeed / 6); d.Pos = p; d.Heading = d.Yaw.Length > q + 1 ? d.Yaw[q] + Mth.Angle(d.Yaw[q], d.Yaw[q + 1]) * t : 0; if (d.Back) d.Heading += MathF.PI;
                if (clean && i == brushWho && !S.Thawed[(int)C.RegionOf(p.X, p.Z)]) { int o = C.OwnerAt(p.X, p.Z) - 1; if (o >= 0 && o < S.SegOpen.Length && S.SegOpen[o]) Snow.Clear(p, 1.7f); }
            }
        }
        const int Ring = 900; readonly V2[] ringPos = new V2[Ring]; readonly float[] ringYaw = new float[Ring]; int ringAt, ringN; float recClock; int recDriver = -1; readonly List<V2> recPos = new(); readonly List<float> recYaw = new();
        public bool Recording => recDriver >= 0; public int RecordingDriver => recDriver; public float RecordingSeconds => recPos.Count * .1f;
        void Record(float dt)
        {
            recClock += dt; if (recClock < .1f) return; recClock = MathF.Min(recClock - .1f, .1f); if (ringN > 0 && (ringPos[(ringAt + Ring - 1) % Ring] - Truck).Len2 < .0025f) return; ringPos[ringAt] = Truck; ringYaw[ringAt] = S.Yaw; ringAt = (ringAt + 1) % Ring; ringN = Math.Min(Ring, ringN + 1);
            if (recDriver < 0) return; recPos.Add(Truck); recYaw.Add(S.Yaw); if (recPos.Count >= 2400) StopRecording();
        }
        public void StartRecording(int driver) { if (driver < 0 || driver >= S.Drivers.Count) return; recPos.Clear(); recYaw.Clear(); recDriver = driver; Say(Ev.Toast, driver, text: S.Drivers[driver].Name + (driver == 2 ? " are" : " is") + " watching. Drive the round."); }
        public void StopRecording() { int k = recDriver; recDriver = -1; if (k < 0) return; if (recPos.Count < 30) { Say(Ev.Toast, k, text: "That was not much of a round. " + S.Drivers[k].Name + " kept the old one."); return; } Teach(k, recPos.ToArray(), recYaw.ToArray()); recPos.Clear(); recYaw.Clear(); }
        /// <summary>Gives a driver the last minute and a half of your own driving.</summary>
        public void LearnLast(int driver) { if (driver < 0 || driver >= S.Drivers.Count || ringN < 30) return; var p = new V2[ringN]; var y = new float[ringN]; for (int i = 0; i < ringN; i++) { int j = (ringAt - ringN + i + Ring) % Ring; p[i] = ringPos[j]; y[i] = ringYaw[j]; } Teach(driver, p, y); }
        /// <summary>Lets a driver pick their own round again.</summary>
        public void Forget(int driver) { if (driver >= 0 && driver < S.Drivers.Count) Round(driver); }
        void Teach(int k, V2[] p, float[] y) { var d = S.Drivers[k]; d.Path = p; d.Yaw = y; d.At = 0; d.Back = false; d.Auto = false; stale = true; Say(Ev.DriverRoute, k, text: d.Name + (k == 2 ? " know" : " knows") + " the round now. Exactly your way.", at: p[0]); Radio.Cue("route"); }

        // ---------------------------------------------------------------- the ending
        int hall = -1; void InitPlaces() { for (int i = 0; i < C.Sites.Length; i++) { var t = C.Sites[i]; if (t.Kind == SiteKind.Cinema && t.Region == Region.City) hall = i; if (t.Kind == SiteKind.Depot) S.SiteOpen[i] = true; } Refit(); }
        /// <summary>Where the Further Notice is waiting (the Regal, which is also the council), and whether it can be fetched yet.</summary>
        public V2 NoticeAt => hall >= 0 ? C.Sites[hall].Pos : C.Regions[3].ThawFrom; public bool NoticeReady => S.Thawed[3] || hall >= 0 && S.SiteOpen[hall];
        /// <summary>Picks up the Further Notice. Happens by itself when the truck comes near.</summary>
        public bool TakeNotice() { if (S.Notice || !NoticeReady || S.Ended) return false; S.Notice = true; Say(Ev.Notice, at: NoticeAt, text: "The Further Notice. One page. Second class post."); Radio.Cue("notice"); return true; }
        public bool AtMachine(V2 at) => (C.Machine - at).Len < 15;
        /// <summary>Puts it in the machine. It stops snowing.</summary>
        public bool DeliverNotice(V2 at) { if (S.Ended || !S.Notice || !AtMachine(at)) return false; S.Ended = true; S.Heat = 1; iced = 0; for (int i = 0; i < C.Sites.Length; i++) if (C.Sites[i].Kind == SiteKind.Machine && !S.SiteOpen[i]) OpenSite(i, false); Say(Ev.Ending, at: C.Machine); Radio.Cue("ending"); return true; }
        /// <summary>After the credits: it all comes down again overnight, for fun. Money, parts, people and what the roads pay stay; the digging is there to be done again. The view resets the snow.</summary>
        public void OneMoreDay()
        {
            if (!S.Ended) return; if (stale) Recount(); S.Pension = Math.Max(S.Pension, Income); S.Endless = true; S.Homecoming = true; dust = 600; for (int i = 0; i < 5; i++) S.Thawed[i] = false; S.ThawRegion = -1; S.Thawing = -1; Array.Clear(S.SegOpen, 0, S.SegOpen.Length); for (int i = 0; i < S.SiteOpen.Length; i++) S.SiteOpen[i] = C.Sites[i].Kind == SiteKind.Depot;
            for (int i = 0; i < S.SlopeGone.Length; i++) S.SlopeGone[i] = true; S.Riders = 0; stale = true; FindWarm(); Radio.Cue("endless");
        }

        // ---------------------------------------------------------------- while you were gone
        public Away Offline(long now)
        {
            var a = new Away { Lines = Array.Empty<string>() }; long then = S.SavedAt; S.SavedAt = now; if (then <= 0) return a; double sec = now - (double)then; if (!(sec > 45) || sec > 86400.0 * 3660) return a; if (stale) Recount(); a.Seconds = sec; a.Pounds = Math.Min(sec, 12 * 3600) * Income; Earn(a.Pounds); foreach (var d in S.Drivers) d.Earned += Math.Min(sec, 12 * 3600) * DriverRate(S.Drivers.IndexOf(d)); S.Heat = 1; a.Lines = Radio.AwayLines(a); return a;
        }

        // ---------------------------------------------------------------- the one useful next thing
        string hint = ""; V2? hintAt; float hintClock; public string Hint() { if (hint.Length == 0) FindHint(); return hint; } public V2? HintAt() { if (hint.Length == 0) FindHint(); return hintAt; }
        void HintTick(float dt) { if ((hintClock -= dt) > 0) return; hintClock = .6f; FindHint(); }
        void Set(string t, V2? at) { hint = t; hintAt = at; }
        /// <summary>The next closed bit of the main road, in order, that can be worked on.</summary>
        public int NextMain() { int b = -1; float bo = 1e9f; foreach (var g in C.Segments) if (g.Main && !S.SegOpen[g.Id] && g.Order < bo) { bo = g.Order; b = g.Id; } return b; }
        /// <summary>The main road goes first; a little way into the next place is allowed before the last one has had its spring.</summary>
        void FindHint()
        {
            if (S.Ended) { if (!S.Homecoming) Set("Drive home. They have left the lights on.", C.Depot); else Set(S.Endless ? "Nothing needs doing. Plough something anyway." : "All done. Stay as long as you like.", null); return; }
            if (iced > 0) { Set("Iced over. Sit tight: a flask is on its way.", null); return; } if (!InWarm && S.Heat < .27f) { Set("Get warm: " + WarmName(Truck) + ".", NearestWarm(Truck)); return; }
            if (S.PlayTime < 14 && S.TotalPounds < 5) { Set("Drive. The blade is already down.", null); return; }
            if (S.Notice && S.Act >= 4 && RegionProgress(4) > .999f) { Set("Take the Notice to the forecasting machine.", C.Machine); return; }
            for (int r = 0; r < 4; r++) if (CanThaw(r)) { Set(C.Regions[r].Name + " is ready for spring. Open the map and let it in.", C.Regions[r].ThawFrom); return; }
            if (NoticeReady && !S.Notice) { Set("Fetch the envelope from the Regal.", NoticeAt); return; }
            Upgrade buy = null; foreach (var u in all) if (CanBuy(u.Id) && (buy == null || u.Big && !buy.Big || u.Big == buy.Big && Price(u.Id) > Price(buy.Id))) buy = u; if (buy != null && (buy.Big || S.Pounds > Price(buy.Id) * 1.6 || S.Levels.Count == 0)) { Set(buy.Name + ((C.Depot - Truck).Len > 260 ? ": you can afford it. The map has a lift to the depot." : ": you can afford it. The depot is open."), C.Depot); return; }
            if (T.TeaStall && StallsLeft > 0 && !InWarm && S.Act > 0 && (NearestWarm(Truck) - Truck).Len > 70) { Set("Nowhere warm for a while. Stop here and put a tea stall down.", null); return; }
            int next = NextMain(); if (next >= 0)
            {
                var g = C.Segments[next]; if (SegBlocked(next)) { var s = C.Slopes[segSlope[next]]; Set(T.Horn ? s.Name + " is hanging over the road. Sound the horn at it." : s.Name + " is hanging over the road. Get close and honk.", s.Trigger); return; }
                int gr = (int)g.Region; for (int r = 0; r < gr && r < 4; r++) if (!S.Thawed[r] && RegionProgress(r) > .999f && RegionDug(r) < ThawNeed && (gr > r + 1 || RegionProgress(r + 1) > .28f)) { int k = Undug(r, out V2 q); if (k >= 0) { Set(C.Regions[r].Name + " wants more dug out before spring. Try " + Low(Name(k)) + ".", q); return; } }
                bool most = Snow.SegmentDone(next) > .3f; Set((most ? "Finish off " : "Clear ") + Low(g.Full ?? g.Name) + ".", most ? Missed(g) : g.Mid); return;
            }
            for (int r = 0; r < 5; r++) if (!S.Thawed[r]) { int k = Undug(r, out V2 q); if (k >= 0) { Set("Dig out " + Low(Name(k)) + ".", q); return; } } if (S.Notice) { Set("Take the Notice to the forecasting machine.", C.Machine); return; } Set("Plough whatever you like.", null);
        }
        /// <summary>The middle of the nearest strip that still has snow on it.</summary>
        V2 Missed(Segment g)
        {
            V2 near = g.Mid; float bd = 1e9f; int r = (int)MathF.Min(40, g.Radius + 4), o = g.Id + 1; V2 nose = Truck + V2.Dir(S.Yaw) * 3; for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { float x = g.Mid.X + i, z = g.Mid.Z + j; float d = (new V2(x, z) - nose).Len2; if (d < bd && C.OwnerAt(x, z) == o && Snow.Depth(x, z) > .12f) { bd = d; near = new V2(x, z); } }
            if (bd > 1e8f) return g.Mid; V2 sum = default; int n = 0; for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) { float x = near.X + i, z = near.Z + j; if (C.OwnerAt(x, z) == o && Snow.Depth(x, z) > .12f) { sum = sum + new V2(x, z); n++; } } return n > 0 ? sum * (1f / n) : near;
        }
        /// <summary>A name in the middle of a sentence.</summary>
        static string Low(string n) => n.StartsWith("The ") ? "the " + n.Substring(4) : n.StartsWith("A ") ? "a " + n.Substring(2) : n.StartsWith("An ") ? "an " + n.Substring(3) : n;
        string Name(int k) => k < C.Segments.Length ? C.Segments[k].Name : C.Sites[k - C.Segments.Length].Name;
        /// <summary>The nearest closed thing in a region: a segment, or Segments.Length + a site.</summary>
        public int Undug(int r, out V2 at)
        {
            int b = -1; float bd = 1e9f; at = Truck; foreach (var g in C.Segments) if ((int)g.Region == r && !S.SegOpen[g.Id] && !SegBlocked(g.Id)) { float d = (g.Mid - Truck).Len; if (d < bd) { bd = d; b = g.Id; at = g.Mid; } } foreach (var t in C.Sites) if ((int)t.Region == r && !S.SiteOpen[t.Id] && !t.NeedsThaw && t.Kind != SiteKind.Secret) { float d = (t.Pos - Truck).Len; if (d < bd) { bd = d; b = C.Segments.Length + t.Id; at = t.Pos; } } return b;
        }
        static readonly double[] Marks = { 100, 1000, 10000, 100000, 1e6, 1e7, 1e8, 1e9, 1e10, 1e12 };
        void Milestones(double was, double now) { for (int i = 0; i < Marks.Length; i++) if (was < Marks[i] && now >= Marks[i]) Say(Ev.Milestone, i, Marks[i], Words.Mark(i)); }
    }
}
