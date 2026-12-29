using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>
    /// The set pieces and the big turns: what happens when a road opens, a house comes back, a slope lets go, a place thaws, and it stops snowing.
    /// Also the weather. Scenes are iterators run by Step, one at a time; every one can be skipped after a moment, and what a scene changes is put right after its loops, so a skipped scene ends exactly as a watched one.
    /// </summary>
    public partial class Acts : MonoBehaviour
    {
        // ---------------------------------------------------------------- the air. Look, Fx and Snd read these
        /// <summary>How much snow is falling, 0..1. Night and Aurora are what a scene asks for on top of the mood of a region.</summary>
        public float Snowfall = .35f, Gust, Storm, Night, Aurora; /// <summary>1: the snow stands still in the air.</summary>
        public float Hang; /// <summary>1: it comes straight down, all of it, and no more follows.</summary>
        public float Plumb; /// <summary>1: a scene has the camera and the truck. The HUD should be out of the way.</summary>
        public bool Cinematic; /// <summary>What is running, for tests: "thaw 0", "avalanche 2", "machine", "home", or "".</summary>
        public string Scene = ""; /// <summary>Somebody wants the scene to be over (the autopilot).</summary>
        public bool Hurry;
        public Vector2 Wind = new(.8f, -.6f);

        IEnumerator run; readonly Queue<(string name, Func<IEnumerator> make)> next = new(); Action tidy; bool skip, boostWas; float since, Dt; readonly System.Random dice = new(97);
        float R01 => (float)dice.NextDouble(); static bool Calm => G.Set.ReducedMotion; Truck T => G.Truck;

        public void Init()
        {
            G.On -= Hear; G.On += Hear; region = (int)G.C.RegionOf(T.Pos.X, T.Pos.Z); MoodNow(region, 0); Snowfall = FallGoal(region); entered = G.R.S.Act; if (G.R.S.PlayTime > 5) named = true; 
        }
        void OnDestroy() { G.On -= Hear; }

        // ---------------------------------------------------------------- scenes
        /// <summary>Queue a scene. It starts as soon as nothing else is running.</summary>
        void Begin(string name, Func<IEnumerator> make) => next.Enqueue((name, make));
        void End()
        {
            bool on = Scene == "machine"; run = null; Scene = ""; skip = false; var t = tidy; tidy = null; try { t?.Invoke(); } catch (Exception e) { Debug.LogException(e); } Cinematic = on && next.Count > 0;
        }
        void Scenes()
        {
            if (run == null && next.Count > 0 && G.Boot.Mode is Mode.Play or Mode.Thaw or Mode.Ending) { var n = next.Dequeue(); Scene = n.name; since = 0; skip = false; try { run = n.make(); } catch (Exception e) { Debug.LogException(e); End(); } }
            if (run == null) return; since += Dt; bool held = G.Inp.Boost; if (since > 1.1f && (Pressed || held && !boostWas) || Hurry) skip = true; boostWas = held;
            try { int free = 0; while (run != null) { if (!run.MoveNext()) { End(); break; } if (!skip || ++free > 4000) break; if (run.Current is string s && s == "hold") break; } } catch (Exception e) { Debug.LogException(e); End(); }
        }
        static bool Pressed { get { var i = G.Inp; return i && (i.Tap || i.Use || i.Back); } }
        /// <summary>Takes the wheel and the camera for a while.</summary>
        void Take(Mode mode = Mode.Thaw) { Cinematic = true; if (G.Boot.Mode == Mode.Play) G.Boot.Mode = mode; T.Speed = 0; Glide(1.4f); }
        void GiveBack(float seconds = 1.2f) { G.Eye.Release(skip ? .4f : seconds); if (G.Boot.Mode == Mode.Thaw) G.Boot.Mode = Mode.Play; Cinematic = false; }

        // ---------------------------------------------------------------- camera
        struct Pose { public Vector3 At, Look; public float Fov; }
        Pose was, now; float blend, blendFor;
        Pose Here() { var c = G.Eye.Cam; if (!c) return now; var t = c.transform; return new Pose { At = t.position, Look = t.position + t.forward * 24, Fov = c.fieldOfView }; }
        void Glide(float seconds) { was = Here(); blend = 0; blendFor = Calm ? .01f : seconds; }
        void Aim(Vector3 at, Vector3 look, float fov, bool clear = true)
        {
            if (clear) at = Clear(at, look); if (blend < blendFor) { blend += Dt; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(blend / blendFor)); at = Vector3.Lerp(was.At, at, k); look = Vector3.Lerp(was.Look, look, k); fov = Mathf.Lerp(was.Fov, fov, k); }
            now = new Pose { At = at, Look = look, Fov = fov }; G.Eye.Hold(at, look, fov, 0);
        }
        /// <summary>Lifts a camera until the ground is not in the way of what it looks at.</summary>
        static Vector3 Clear(Vector3 at, Vector3 look, float gap = 1.6f)
        {
            at.y = Mathf.Max(at.y, G.Top(at.x, at.z) + gap); for (int i = 1; i <= 9; i++) { float u = i * .1f; var p = Vector3.Lerp(at, look, u); float need = G.Top(p.x, p.z) + .4f - p.y; if (need > 0 && u < .85f) at.y += Mathf.Min(40, need / (1 - u)); } return at;
        }
        static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

        // ---------------------------------------------------------------- frame
        public void Step(float dt)
        {
            Dt = Mathf.Min(dt, .05f); if (G.R == null || !T) return; Turns(); Weather(); if (G.Boot.Mode == Mode.Title) { Auto.Tick(Dt); return; } Opened(); Scenes(); Shore(); Machine(); Board(); Cards(); SkipHint(); Auto.Tick(Dt);
        }

        // ---------------------------------------------------------------- the lake is a lake again
        float wetAt = -99; internal static float Lake(V2 p) { var c = G.C; float dx = (p.X - c.LakeCentre.X) / (c.LakeRX * .99f), dz = (p.Z - c.LakeCentre.Z) / (c.LakeRZ * .99f); return dx * dx + dz * dz; }
        /// <summary>After its spring Spoon Mere is water: she slides along the shore instead of driving out on it.</summary>
        void Shore()
        {
            if (!G.R.S.Thawed[1] || G.Boot.Mode != Mode.Play || Cinematic || Lake(T.Pos) > 1.3f) return; if (Lake(T.Pos) < .72f) { V2 dry = Dry(T.Pos, out float y); T.Place(dry, y); T.Speed = 0; return; }
            bool wet = false; for (int k = -1; k < 2; k++) { V2 p = T.Pos + T.Fwd * (k * 2.8f); float q = Lake(p); if (q >= 1) continue; wet = true; V2 m = G.C.LakeCentre; T.Pos = T.Pos + (p - m) * (1 / Mathf.Sqrt(Mathf.Max(.01f, q)) - 1); }
            if (!wet) return; if (Mathf.Abs(T.Speed) > 3.5f) T.Speed *= 1 - Mathf.Min(1, 3 * Dt); if (G.Boot.Clock - wetAt < 25) return; wetAt = G.Boot.Clock; Sounds("splash", .5f); G.Fx.Burst("splash", G.At(T.Pos + T.Fwd * 3.5f, .3f), 1.5f); G.UI.Toast("It is a lake again. Round the outside.");
        }
        /// <summary>The nearest bit of road that is not in the lake.</summary>
        static V2 Dry(V2 p, out float yaw) { yaw = 0; V2 best = p; float bd = 1e9f; foreach (var r in G.C.Roads) for (int i = 1; i + 1 < r.Pts.Length; i++) { float d = (r.Pts[i] - p).Len2; if (d >= bd || Lake(r.Pts[i]) < 1.15f || Route.Blocked(r.Pts[i], 2)) continue; bd = d; best = r.Pts[i]; yaw = (r.Pts[i + 1] - r.Pts[i - 1]).Yaw; } return best; }

        // ---------------------------------------------------------------- where we are
        int region = -1, maybe; float sure; int entered; bool named; readonly int[] shown = new int[5];
        static void MoodNow(int r, float seconds) => G.Look.Mood(Look.Auto, seconds);
        void Turns()
        {
            int r = (int)G.C.RegionOf(T.Pos.X, T.Pos.Z); if (r != maybe) { maybe = r; sure = 0; } else sure += Dt; if (r != region && sure > .7f) { region = r; MoodNow(r, 5); }
            if (!named && G.Boot.Mode == Mode.Play && G.Boot.Clock > 4 && G.R.S.PlayTime > 14) { named = true; Title(region); }
        }
        void Title(int r) { if (r < 0 || r > 4 || shown[r] > 0) return; shown[r] = 1; var i = G.C.Regions[r]; Sign(i.Name, i.Sub, 5.2f, true); Sounds("sign", .7f); }

        // ---------------------------------------------------------------- weather
        float moodAt, gustAt = 6, gustFor, gustT, gustPower; static readonly float[] fall = { .34f, .22f, .5f, .4f, .95f };
        float FallGoal(int r) { if (r < 0) return .3f; if (G.R.S.Thawed[r] || G.R.S.Ended && !snowing) return 0; return fall[r] * (1 - .55f * G.R.RegionProgress(r)); }
        void Weather()
        {
            float open = region >= 0 ? G.R.RegionProgress(region) : 0; bool dry = region >= 0 && G.R.S.Thawed[region] || G.R.S.Ended && !snowing; bool own = Scene == "machine" || Scene == "home" || Scene == "day";
            if (!own) { Snowfall = Mth.Damp(Snowfall, FallGoal(region), .35f, Dt); Storm = Mth.Damp(Storm, dry ? 0 : region == 4 ? 1 - .7f * open : region == 2 ? .35f * (1 - open) : 0, .3f, Dt); Hang = Plumb = 0; Aurora = Mth.Damp(Aurora, G.R.S.Ended && !snowing ? .8f : 0, .3f, Dt); Night = Mth.Damp(Night, snowing || G.R.S.Ended ? .8f : 0, .3f, Dt); }
            cleared = Mth.Damp(cleared, dry || snowing || region < 0 ? 0 : open, .4f, Dt);
            gustAt -= Dt; if (gustAt <= 0 && gustFor <= 0) { gustFor = 2.4f + R01 * 2.5f; gustT = 0; gustPower = dry ? .22f : .4f + .3f * R01 + .5f * Storm; gustAt = gustFor + Mathf.Lerp(16, 5, Storm) * (.6f + R01); if (!dry && !Cinematic && G.Playing) Sounds("gust", .25f + .5f * gustPower, .9f + .2f * R01); }
            float g = 0; if (gustFor > 0) { gustT += Dt; float k = gustT / gustFor; if (k >= 1) gustFor = 0; else g = Mathf.Sin(k * Mathf.PI) * gustPower * (Calm ? .5f : 1); } Gust = Mathf.Clamp01(Mathf.Max(g, Storm * .25f)); if (Hang > 0) Gust *= 1 - Hang; float a = G.Boot.Clock * .013f; Wind = new Vector2(Mathf.Sin(a + 2.2f), Mathf.Cos(a * .7f + 2.2f)).normalized; G.R.Blizzard = dry ? 0 : Mathf.Clamp01(Storm * .8f + g * .4f); if (!own && !dry) { float k = g * (.35f + .5f * Storm); if (k > G.Look.Gust) G.Look.Gust = k; } if (snowing && G.Boot.Mode == Mode.Play && (moodAt -= Dt) < 0) { moodAt = 2; G.Look.Mood(Look.Endless, 4); }
        }

        // ---------------------------------------------------------------- everything the rules say
        void Hear(GameEvent e)
        {
            switch (e.Kind)
            {
                case Ev.SegmentOpen: roads.Enqueue(e); break;
                case Ev.SiteOpen: places.Enqueue(e); break;
                case Ev.ActStart: if (e.A > 0 || named) { named = true; Title(e.A); } break;
                case Ev.ThawStart: { int r = e.A; Begin("thaw " + r, () => Thaw(r)); } break;
                case Ev.Avalanche: { int s = e.A; Begin("avalanche " + s, () => Slide(s)); } break;
                case Ev.Towed: { var at = e.At; Begin("towed", () => Tow(at)); } break;
                case Ev.Notice: Begin("notice", Form); break;
                case Ev.Ending: if (Scene != "machine") Begin("machine", Stops); break;
            }
        }

        /// <summary>The cab froze: the picture goes dark, and comes back outside somewhere warm.</summary>
        IEnumerator Tow(V2 at)
        {
            bool moved = false; void Move() { if (moved) return; moved = true; var p = Route.Safe(at, out float yaw); T.Place(p, float.IsNaN(yaw) ? T.Yaw : yaw); T.Speed = 0; G.Eye.Snap(); }
            tidy = () => { Move(); Curtain(0); }; for (float t = 0; t < 1; t += Dt * 2.6f) { Curtain(t); T.Speed = 0; yield return null; }
            Curtain(1); Move(); for (float t = 0; t < .5f; t += Dt) yield return null; for (float t = 1; t > 0; t -= Dt * 1.8f) { Curtain(t); yield return null; }
        }

        // ---------------------------------------------------------------- a road opens, a house comes back
        readonly Queue<GameEvent> roads = new(), places = new(); float wait, tell, sayAt, rebuild = -1; double sum; int batch; V2 sumAt;
        void Opened()
        {
            sayAt -= Dt; if (rebuild > 0 && (rebuild -= Dt) <= 0) G.Life.Rebuild(); if (batch > 0 && (tell -= Dt) <= 0) Tell(); wait -= Dt; if (wait > 0 || roads.Count == 0 && places.Count == 0) return;
            bool rush = roads.Count > 12; int n = rush ? 6 : 1; while (n-- > 0 && roads.Count > 0) Road(roads.Dequeue(), rush); if (places.Count > 0) Place(places.Dequeue()); wait = .11f;
        }
        void Road(in GameEvent e, bool quiet)
        {
            if (e.A < 0 || e.A >= G.C.Segments.Length) return; var s = G.C.Segments[e.A]; G.World.Light(e.A); rebuild = .35f; if (quiet || e.V <= 0 || Cinematic) return; batch++; sum += G.R.SegTraffic(e.A); sumAt = s.Mid; G.Eye.Shake(s.Main ? .16f : .1f); tell = .7f;
        }
        /// <summary>What just began: money, every second, for ever. Several at once say it once.</summary>
        void Tell() { var at = (sumAt - T.Pos).Len < 45 ? G.At(sumAt, 3) : G.At(T.Pos, 4.5f); G.UI.Pop(at, (batch > 1 ? batch + " roads: " : "Traffic: ") + Words.PerSecond(sum), new Color(1, .86f, .45f), 1.05f + Mathf.Min(.5f, .1f * batch)); sum = 0; batch = 0; }
        void Place(in GameEvent e)
        {
            if (e.A < 0 || e.A >= G.C.Sites.Length) return; var s = G.C.Sites[e.A]; G.World.Open(e.A); rebuild = .35f; if (Cinematic) return; var at = G.At(s.Pos, 1.5f); bool grand = s.Kind is SiteKind.Train or SiteKind.Cinema or SiteKind.Hotel or SiteKind.Bandstand or SiteKind.Church;
            G.Fx.Burst("open", at, grand ? 2.4f : 1); G.Eye.Shake(grand ? .3f : .16f); if (e.V > 0) G.UI.Pop(G.At(s.Pos, 4.2f), "+" + Words.Biscuits(e.V), new Color(1, .74f, .5f), 1.15f); if (!string.IsNullOrEmpty(s.Line) && (sayAt <= 0 || grand)) { G.UI.Say(s.Name, s.Line, 0); sayAt = 4; }
            if (s.Kind == SiteKind.Train && G.Boot.Mode == Mode.Play) { int id = s.Id; Begin("found " + id, () => Found(id)); }
        }
        /// <summary>Three seconds to look at something that has been missing for ninety days.</summary>
        IEnumerator Found(int id)
        {
            var s = G.C.Sites[id]; Take(); tidy = () => GiveBack(); var c = G.At(s.Pos, 2.4f); var to = (T.Pos - s.Pos).Unit; float yaw = to.Yaw + .5f, r = 14 + Mathf.Max(s.HX, s.HZ) * 1.3f;
            for (float t = 0; t < 1 && !skip; t += Dt / 4.2f) { var d = V2.Dir(yaw - (Calm ? 0 : Ease(t) * .5f)); Aim(c + new Vector3(d.X * r, 7 - 2 * t, d.Z * r), c, 42); yield return null; }
        }
        float Wide_ => layerH > layerW ? .2f : 1;
        /// <summary>One page, second class.</summary>
        IEnumerator Form()
        {
            Take(); sheet = Sheet(); tidy = () => { if (sheet) Destroy(sheet); sheet = null; GiveBack(); }; Sounds("paper", .9f); var p = G.At(T.Pos, 1.8f); float y = T.Yaw + .55f; Sign("The Notice", "One page. Second class post.", 5, false);
            for (float t = 0; t < 1 && !skip; t += Dt / 5.2f)
            {
                var d = V2.Dir(y + (Calm ? 0 : t * .25f)); Aim(p + new Vector3(d.X * 7.5f, 1.2f, d.Z * 7.5f), p, 38); var f = (now.Look - now.At).normalized; var q = Quaternion.LookRotation(f); float up = Ease(Mathf.Clamp01((t - .12f) * 5)), gone = Ease(Mathf.Clamp01((t - .84f) * 6));
                sheet.transform.SetPositionAndRotation(now.At + f * 1.25f + q * new Vector3(.2f * Wide_, Mathf.Lerp(-.75f, -.075f, up) - gone * .8f, 0), q * Quaternion.Euler(8 + 24 * (1 - up), 16 - 22 * t, -5 + 3 * Mathf.Sin(t * 7))); yield return null;
            }
        }
    }
}
