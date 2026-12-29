using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>
    /// A driver with no hands. Plays the real build from a new game to the credits:  -auto [speed]  or  ?auto=8  uses the real truck and its real controls;  -autofast [speed]  slides along the roads and ploughs as it goes.
    /// Add -autoquit to close the game afterwards, -autoshop to visit the depot for real. Everything it has to say starts with AUTO; the last line is "AUTO DONE time=... errors=...".
    /// It never touches the save on disk. Acts.Step calls Tick once for every step of the game, so it steers properly at any speed.
    /// </summary>
    public static class Auto
    {
        public static bool On, Fast, Done; public static float Speed = 8; /// <summary>Exceptions and errors since it started, the first few of them, and how often it had to be freed.</summary>
        public static int Errors, Freed; public static readonly List<string> First = new(); public static string Doing = "";
        static bool asked, quit; static float time, real0, buyAt, markAt, lookAt, aliveAt, aliveBared, depotAt = 240, recordAt = -1; static int opened, dug, thaws; static V2 aliveFrom; static Vector2 stick; static bool boost;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { On = Fast = Done = asked = quit = false; Speed = 8; Errors = Freed = 0; First.Clear(); time = buyAt = markAt = lookAt = aliveAt = aliveBared = 0; depotAt = 240; recordAt = -1; opened = dug = thaws = 0; job = null; Application.logMessageReceived -= Heard; }
        static void Ask()
        {
            asked = true; string a = Boot.Arg("auto"), f = Boot.Arg("autofast"); if (a == null && f == null) return; if (float.TryParse(f ?? a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s) && s > 1) Speed = s; else if (f != null) Speed = 32; Begin(f != null);
        }
        public static void Begin(bool fast)
        {
            On = true; Fast = fast; Done = false; Store.Off = true; quit = Boot.Arg("autoquit") != null; real0 = Time.realtimeSinceStartup; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard; Application.runInBackground = true; G.On -= Event; G.On += Event; G.Inp.Auto = Hands; aliveFrom = G.Truck.Pos; aliveBared = -1; Say($"begins, speed {Speed}, {(fast ? "coarse" : "real truck")}, {G.C.Segments.Length} segments, {G.C.Sites.Length} sites");
        }
        static void Heard(string text, string stack, LogType t) { if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return; Errors++; if (First.Count < 12 && !First.Exists(x => x.StartsWith(text))) { int n = stack.IndexOf('\n'); First.Add(text + "  @ " + (n > 0 ? stack.Substring(0, n) : stack)); } }
        static string Clock(float s) => $"{(int)s / 3600}:{(int)s / 60 % 60:00}:{(int)s % 60:00}";
        static void Say(string s) => Debug.Log($"AUTO {Clock(time)} {s}");

        static void Event(GameEvent e)
        {
            var c = G.C; switch (e.Kind)
            {
                case Ev.SegmentOpen: if (++opened % 10 == 1) Say($"road {opened}: {c.Segments[e.A].Name} ({c.Segments[e.A].Region}) {Purse()}"); break;
                case Ev.SiteOpen: if (++dug % 10 == 1) Say($"dug out {dug}: {c.Sites[e.A].Name} {Purse()}"); break;
                case Ev.ActStart: Say($"reached {c.Regions[e.A].Name} {Purse()}"); break; case Ev.ThawStart: Say($"thaw begins: {c.Regions[e.A].Name}"); break; case Ev.ThawDone: thaws++; Say($"thawed: {c.Regions[e.A].Name}"); job = null; break;
                case Ev.Avalanche: Say("avalanche: " + e.Text); break; case Ev.Bought: if (G.R.Find(e.Text)?.Big ?? false) Say("bought " + G.R.Find(e.Text).Name); break; case Ev.Towed: Say("towed"); job = null; break; case Ev.Notice: Say("has the Notice"); job = null; break; case Ev.Ending: Say("the machine has the form"); break;
                case Ev.DriverHired: G.R.StartRecording(e.A); recordAt = time + 45; break; case Ev.Credits: if (G.R.S.Ended && G.Acts.Scene == "") Finish(); break;
            }
        }
        static string Purse() => $"[{Words.Money(G.R.S.Pounds)}, {G.R.S.Biscuits:0} biscuits, {Words.Money(G.R.Income)}/s]";
        static void Finish()
        {
            if (Done) return; Done = true; foreach (var f in First) Debug.Log("AUTO saw: " + f); Debug.Log($"AUTO DONE time={Clock(time)} real={Time.realtimeSinceStartup - real0:0}s errors={Errors} freed={Freed} roads={opened}/{G.C.Segments.Length} sites={dug}/{G.C.Sites.Length} thaws={thaws} tows={G.R.S.Tows} pounds={G.R.S.TotalPounds:0} memory={GC.GetTotalMemory(false) / 1048576}MB"); On = false; G.Truck.Ghost = false; if (G.Boot) G.Boot.Haste = 1; G.Inp.Auto = null; G.On -= Event; Application.logMessageReceived -= Heard;
            if (quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(Errors > 0 ? 1 : 0);
#else
                Application.Quit(Errors > 0 ? 1 : 0);
#endif
            }
        }

        // ---------------------------------------------------------------- hands on the controls
        static bool horn, use, any; static void Hands(Inp i) { i.Move = stick; i.Boost = boost; if (horn) i.Horn = true; if (use) i.Use = true; if (any) i.Tap = i.Any = true; horn = use = any = false; }
        static void Steer(V2 to, float amount = 1, bool reverse = false) { var d = to - G.Truck.Pos; float yaw = d.Yaw, off = Mth.Angle(G.Truck.Yaw, yaw); if (!reverse && Mathf.Abs(off) > 1.25f) { if (Mathf.Abs(off) < 2.6f || turning == 0) turning = off > 0 ? 1 : -1; yaw = G.Truck.Yaw + turning * 1.25f; } else turning = 0; /* round in a circle: pointing her straight back would make her reverse with the blade up */ float a = yaw - G.Eye.Heading; stick = d.Len < .05f ? Vector2.zero : new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * amount; }

        /// <summary>Once per step of the game, after everything else in it.</summary>
        public static void Tick(float dt)
        {
            if (!asked) Ask(); if (!On || Done || G.R == null) return; var b = G.Boot; b.Haste = Speed; G.Truck.Ghost = Fast; stick = Vector2.zero; boost = false;
            switch (b.Mode)
            {
                case Mode.Title: if (Time.realtimeSinceStartup - real0 > 1.5f) { any = true; stick = Vector2.up; if (Time.realtimeSinceStartup - real0 > 6) b.Mode = Mode.Play; } break;
                case Mode.Depot: time += dt; if ((lookAt += dt) > 3) { lookAt = 0; G.Depot.Leave(); if (b.Mode == Mode.Depot) b.Mode = Mode.Play; } break;
                case Mode.Map: case Mode.Menu: if ((lookAt += dt) > 1) { lookAt = 0; b.Mode = Mode.Play; } break;
                case Mode.Credits: Finish(); break;
                case Mode.Play: time += dt; if (G.Acts.Cinematic) { boost = G.Acts.Scene == "machine"; break; } Play(dt); break;
                default: time += dt; boost = G.Acts.Scene == "machine"; if (G.Acts.Scene == "home") stick = new Vector2(Mathf.Sin(time * .7f), .2f); break;
            }
            if (!Done) { G.Inp.Move = stick; if (b.Mode == Mode.Play) G.Inp.Boost = boost; }
        }

        // ---------------------------------------------------------------- what to do
        sealed class Job { public string Name; public List<V2> Path = new(); public int At, WorkAt; public float Since, Best, Still; public V2 Last; public int Seg = -1, Site = -1, Slope = -1; public bool Warm, Work, Goal; public Action Then; public int Tries; }
        static Job job; static readonly Dictionary<int, int> tried = new();
        static void Play(float dt)
        {
            var r = G.R; var s = r.S; var t = G.Truck; Shop(); if (recordAt > 0 && time > recordAt) { recordAt = -1; r.StopRecording(); }
            for (int i = 0; i < 4; i++) if (r.CanThaw(i)) { r.Thaw(i, dice.Next(2) == 0 ? r.ThawChoices(i).a : r.ThawChoices(i).b); job = null; return; }
            // no progress for a minute is a fault worth a line in the log
            if (s.Bared > aliveBared + 4 || (t.Pos - aliveFrom).Len > 25) { aliveBared = (float)s.Bared; aliveFrom = t.Pos; aliveAt = time; } else if (time - aliveAt > 60) { Freed++; Say($"STUCK at {t.Pos} doing {job?.Name ?? "nothing"} heat {s.Heat:0.00} iced {r.Iced} hint \"{r.Hint()}\""); aliveAt = time; Free(true); }
            if (r.Iced) return; if (job == null) job = Choose(); if (job == null) { Doing = "nothing"; return; } Doing = job.Name;
            // the leash
            if (!job.Warm && !r.InWarm && !Fast) { V2 w = r.NearestWarm(t.Pos); float away = (w - t.Pos).Len; if (r.SecondsLeft < away / Mathf.Max(2, r.T.TopSpeed * .5f) * 1.6f + 6) { job = Go("get warm", w); job.Warm = true; if (r.T.Flask && s.FlaskFull) r.UseFlask(); } }
            if (job.Warm && r.InWarm) { stick = Vector2.zero; if (s.Heat > .97f) job = null; else return; if (job == null) return; }
            if (job.Slope >= 0 && (G.C.Slopes[job.Slope].Trigger - t.Pos).Len < Mathf.Max(6, G.C.Slopes[job.Slope].TriggerRadius * .5f)) { if (s.SlopeGone[job.Slope]) { job = null; return; } if ((job.Still += dt) > .5f) { job.Still = 0; if (job.Tries++ % 2 == 0) horn = true; else r.Horn(t.Pos, t.Yaw); } return; }
            if (job.Seg >= 0 && s.SegOpen[job.Seg] || job.Site >= 0 && s.SiteOpen[job.Site]) { job = null; return; }
            if (Fast) Slide(dt); else Drive(dt);
        }
        static readonly System.Random dice = new(5);
        static void Shop()
        {
            if (time < buyAt) return; buyAt = time + 1.5f; var r = G.R; string best = null; double bp = double.MaxValue; foreach (var u in r.All) { if (!r.CanBuy(u.Id)) continue; double p = u.Coin == Coin.Biscuits ? r.Price(u.Id) * .001 : r.Price(u.Id) * (u.Big ? .5 : 1); if (p < bp) { bp = p; best = u.Id; } } if (best != null) { r.Buy(best); buyAt = time + .2f; }
            if (r.T.TeaStall && !r.InWarm && r.S.Stalls.Count < r.Level("teastall") && r.S.Act > 0 && (r.NearestWarm(G.Truck.Pos) - G.Truck.Pos).Len > 90) r.PlaceStall(G.Truck.Pos);
            if (time > depotAt && (G.Truck.Pos - G.C.Depot).Len < 17 && !Fast) { depotAt = time + 900; lookAt = 0; Say("looks in at the depot"); G.Depot.Enter(); }
        }
        /// <summary>Not a piece of ice that has gone: after its spring nobody takes the short way over Spoon Mere.</summary>
        static bool Dry(int k)
        {
            if (!G.R.S.Thawed[1]) return true; var g = G.C.Segments[k]; if (Acts.Lake(g.Mid) < 1.05f) return false; if (g.RoadId < 0) return true;
            var road = G.C.Roads[g.RoadId]; for (float q = g.S0; q <= g.S1; q += 6) if (Acts.Lake(road.At(q)) < 1.05f) return false; return true;
        }
        static Job Go(string name, V2 to) { var t = G.Truck; var j = new Job { Name = name, Last = t.Pos }; int a = Route.Near(t.Pos, false, Dry), b = Route.Near(to, false, Acts.Lake(to) < 1.05f ? null : Dry); var way = Route.Find(a, b, k => (G.R.S.SegOpen[k] ? 1 : 2.2f) * (G.R.SegBlocked(k) ? 30 : 1) * (Dry(k) ? 1 : 200)); if (way == null || a == b) j.Path.Add(to); else j.Path = Route.Line(way, t.Pos, to, 1); return j; }

        static Job Choose()
        {
            var c = G.C; var r = G.R; var s = r.S; V2 me = G.Truck.Pos; if (r.NoticeReady && !s.Notice) return Go("fetch the Notice", r.NoticeAt); if (s.Notice && !s.Ended) { int block = Blocking(4); if (block >= 0) return Horn(block); if (r.RegionProgress(4) > .999f || (tried.TryGetValue(-4, out int k4) ? k4 : 0) > 60) return Go("deliver the Notice", c.Machine + V2.Dir(c.MachineYaw) * 6); tried[-4] = (tried.TryGetValue(-4, out k4) ? k4 : 0) + 1; }
            for (int reg = 0; reg < 5; reg++)
            {
                if (s.Thawed[reg] || reg == 4 && !s.Notice) continue; int best = -1; float bd = 1e9f; bool site = false; bool main = r.RegionProgress(reg) < .999f;
                foreach (var g in c.Segments) { if ((int)g.Region != reg || s.SegOpen[g.Id] || g.Main != main && main || r.SegBlocked(g.Id)) continue; float d = main ? g.Order * 4000 + (g.Mid - me).Len * .2f : (g.Mid - me).Len; if (d < bd) { bd = d; best = g.Id; } }
                if (main) { int bl = Blocking(reg); if (bl >= 0 && (best < 0 || c.Segments[best].Order > FirstBlocked(bl))) return Horn(bl); }
                if (!main) foreach (var q in c.Sites) { if ((int)q.Region != reg || s.SiteOpen[q.Id] || q.NeedsThaw || q.Kind is SiteKind.Machine or SiteKind.Secret) continue; float d = (q.Pos - me).Len * .8f; if (d < bd) { bd = d; best = q.Id; site = true; } }
                if (best < 0) continue; int key = site ? 100000 + best : best; tried.TryGetValue(key, out int n); tried[key] = n + 1; if (n > 5) { Say($"gives up on {(site ? c.Sites[best].Name : c.Segments[best].Name)} #{best} at {(site ? G.Snow.SiteDone(best) : G.Snow.SegmentDone(best)):0.00} after {n} goes, clears it by hand"); if (site) G.Snow.FinishSite(best); else G.Snow.FinishSegment(best); tried[key] = 0; return null; }
                return site ? Dig(c.Sites[best], n) : Clear(c.Segments[best], n);
            }
            return null;
        }
        static int Blocking(int reg) { foreach (var g in G.C.Segments) if ((int)g.Region == reg && g.Main && !G.R.S.SegOpen[g.Id] && G.R.SegBlocked(g.Id)) for (int i = 0; i < G.C.Slopes.Length; i++) if (!G.R.S.SlopeGone[i] && G.C.Slopes[i].Blocks != null && Array.IndexOf(G.C.Slopes[i].Blocks, g.Id) >= 0) return i; return -1; }
        static float FirstBlocked(int slope) { float o = 9; foreach (int k in G.C.Slopes[slope].Blocks) o = Mathf.Min(o, G.C.Segments[k].Order); return o; }
        static Job Horn(int i) { var j = Go("honk at " + G.C.Slopes[i].Name, G.C.Slopes[i].Trigger); j.Slope = i; return j; }

        /// <summary>Up and down a piece of road until it is bare; a little to the side of the last time when it has to be done again.</summary>
        static Job Clear(Segment g, int again)
        {
            var c = G.C; V2 me = G.Truck.Pos; var lanes = new List<(V2 a, V2 b)>(); float w = Mathf.Max(2, G.R.T.Blade.Width * .82f), shift = again * .8f % 2; List<V2> work = new();
            if (g.RoadId >= 0) { var road = c.Roads[g.RoadId]; float hw = road.HalfWidth + .3f; bool flip = (road.At(g.S0) - me).Len > (road.At(g.S1) - me).Len; int n = Mathf.Max(1, Mathf.CeilToInt(2 * hw / w)); for (int k = 0; k < n; k++) { float off = n == 1 ? 0 : Mathf.Lerp(-hw + w * .5f, hw - w * .5f, k / (n - 1f)) + (again % 2 == 1 ? shift - 1 : 0); bool back = flip ^ (Fast && k % 2 == 1); /* the real one goes forwards, backs up, and takes the next strip, like anybody with a plough */ float a = g.S0 - 5, b = g.S1 + 5; int m = Mathf.Max(2, (int)((b - a) / 3)); for (int i = 0; i <= m; i++) { float q = Mathf.Clamp(back ? Mathf.Lerp(b, a, i / (float)m) : Mathf.Lerp(a, b, i / (float)m), 0, road.Length); work.Add(road.At(q) + road.Dir(q).Right * off); } } }
            else Rows(work, g.Mid, again * .9f, g.Radius + .5f, g.Radius + .5f, w, g.Radius, me, g.Id + 1);
            return Join($"clear {g.Name} #{g.Id}", work, j => j.Seg = g.Id);
        }
        static Job Dig(Site q, int again) { var work = new List<V2>(); float w = Mathf.Max(2, G.R.T.Blade.Width * .8f); Rows(work, q.Pos, again % 2 == 0 ? q.Yaw : q.Yaw + Mathf.PI / 2, (again % 2 == 0 ? q.HX : q.HZ) + 1.2f, (again % 2 == 0 ? q.HZ : q.HX) + 1.2f, w, 0, G.Truck.Pos, G.C.Segments.Length + 1 + q.Id); return Join($"dig out {q.Name} #{q.Id}", work, j => j.Site = q.Id); }
        /// <summary>Rows across a turned box (or a circle), without the places where a wall is, only where there is something of this owner to do.</summary>
        static void Rows(List<V2> to, V2 mid, float yaw, float hx, float hz, float w, float round, V2 me, int owner)
        {
            V2 f = V2.Dir(yaw), r = f.Right; int n = Mathf.Max(1, Mathf.CeilToInt(2 * hx / w)); bool back = (mid - f * hz - me).Len > (mid + f * hz - me).Len; for (int k = 0; k <= n; k++) { float x = Mathf.Lerp(-hx + w * .4f, hx - w * .4f, k / (float)n), z = round > 0 ? Mathf.Sqrt(Mathf.Max(0, round * round - x * x)) : hz; int m = Mathf.Max(1, (int)(2 * z / 2.5f)); int from = to.Count; bool need = false; for (int i = 0; i <= m; i++) { V2 p = mid + r * x + f * Mathf.Lerp(back ? z : -z, back ? -z : z, i / (float)m); if (G.Snow.Depth(p.X, p.Z) > .04f && G.C.OwnerAt(p.X, p.Z) == owner) need = true; if (!Route.Blocked(p, Fast ? .1f : 1.3f)) to.Add(p); } if (!need) to.RemoveRange(from, to.Count - from); else if (Fast) back = !back; }
            if (to.Count == 0) to.Add(mid);
        }
        static Job Join(string name, List<V2> work, Action<Job> set) { var j = Go(name, work[0]); j.Work = true; j.WorkAt = j.Path.Count; j.Path.AddRange(work); set(j); return j; }

        // ---------------------------------------------------------------- how to get there
        static void Drive(float dt)
        {
            var t = G.Truck; var j = job; j.Since += dt; V2 me = t.Pos, nose = me + V2.Dir(t.Yaw) * 2; if (j.At >= j.Path.Count) { bool goal = j.Seg < 0 && j.Site < 0 && !j.Warm && j.Slope < 0; job = null; if (goal && (j.Still += dt) < 0) return; return; }
            float near = j.At == j.Path.Count - 1 ? 2.2f : 3.6f; while (j.At < j.Path.Count && (j.Path[j.At] - me).Len < near) j.At++; if (j.At >= j.Path.Count) return; int look = Mathf.Min(j.At + 1, j.Path.Count - 1); V2 to = (j.Path[look] - j.Path[j.At]).Len < 5 ? j.Path[look] : j.Path[j.At];
            // against something: back off, then a different line
            if (back > 0) { back -= dt; Steer(me - V2.Dir(t.Yaw + bent) * 6, 1, true); if (back <= 0) { j.At = Mathf.Min(j.At + 2, j.Path.Count); j.Last = me; j.Still = 0; } return; }
            bool strip = j.Work && j.At >= j.WorkAt; if (!strip) while (j.At + 1 < j.Path.Count && (j.Path[j.At] - me).Len < 8 && Mathf.Abs(Mth.Angle(t.Yaw, (j.Path[j.At] - me).Yaw)) > 1.3f) j.At++; Steer(to, 1, strip); j.Still += dt; if ((me - j.Last).Len > 1.2f) { j.Last = me; j.Still = 0; j.Tries = 0; } else if (j.Still > 3.2f) { j.Still = 0; j.Tries++; back = 1.3f; bent = (dice.Next(3) - 1) * .7f; if (j.Tries > 4) { Freed++; Say($"wedged at {me} doing {j.Name}, point {j.At}/{j.Path.Count} {to}, depth {G.Snow.Depth(nose.X, nose.Z):0.0}: lifted on"); Free(false); } }
            if (G.R.T.Boost && G.Snow.Depth(nose.X, nose.Z) > 1.1f && time % 4 < 1.4f) boost = true;
        }
        static float back, bent; static int turning;
        /// <summary>A helping hand from above.</summary>
        static void Free(bool all)
        {
            back = 0; var t = G.Truck; if (job != null && !all && job.At < job.Path.Count) { int k = Mathf.Min(job.At + 2, job.Path.Count - 1); while (k < job.Path.Count - 1 && Route.Blocked(job.Path[k], 1.6f)) k++; V2 p = Route.Safe(job.Path[k], out float y); t.Place(p, float.IsNaN(y) ? t.Yaw : y); job.At = k; job.Tries = 0; job.Last = p; return; }
            int near = Route.Near(t.Pos); if (near >= 0) { var g = G.C.Segments[near]; V2 p = Route.Safe(Route.Closest(g, t.Pos, out _), out float y); t.Place(p, float.IsNaN(y) ? t.Yaw : y); } job = null; tried.Clear();
        }
        /// <summary>The coarse way: along the line at several times what she could do, ploughing on the way.</summary>
        static void Slide(float dt)
        {
            var t = G.Truck; var j = job; var r = G.R; float go = Mathf.Max(10, r.SpeedLimit(G.Snow.Depth(t.Pos.X, t.Pos.Z), 0, false) * 3) * dt; r.S.Heat = Mathf.Max(r.S.Heat, .5f); V2 p = t.Pos; float yaw = t.Yaw; int guard = 0; while (go > 0 && guard++ < 60)
            {
                if (j.At >= j.Path.Count) { job = null; break; } V2 d = j.Path[j.At] - p; float l = d.Len; if (l < .05f) { j.At++; continue; } float step = Mathf.Min(Mathf.Min(l, go), .8f); float y = d.Yaw; V2 q = p + d * (step / l); V2 ba = p + V2.Dir(yaw) * 4.1f, bb = q + V2.Dir(y) * 4.1f; if (Mathf.Abs(Mth.Angle(yaw, y)) > .5f) ba = p + V2.Dir(y) * 4.1f; if (step > .001f) r.Plough(ba - V2.Dir(y) * 4.1f, y, bb - V2.Dir(y) * 4.1f, y, dt); p = q; yaw = y; go -= step;
            }
            t.Place(p, yaw); t.Speed = 0;
        }
    }
}
