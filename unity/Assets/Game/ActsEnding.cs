using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>The Forecasting Machine, the snow stopping, and the long drive home.</summary>
    public partial class Acts
    {
        // ---------------------------------------------------------------- at the machine
        bool armed = true; GameObject sheet; readonly List<(Transform t, int kind, Vector3 pivot)> works = new();
        /// <summary>Close to the machine with the form: the camera goes in, and there is one thing to hold.</summary>
        void Machine()
        {
            if (!installed && (T.Pos - G.C.Machine).Len < 170) Install(); var s = G.R.S; if (!s.Notice || s.Ended || run != null || G.Boot.Mode != Mode.Play) return; float d = (T.Pos - G.C.Machine).Len; if (!armed) { if (d > 22) armed = true; return; } if (d < 13.5f && Mathf.Abs(T.Speed) < 9) { armed = false; Begin("machine", Posting); }
        }
        /// <summary>How far the scene has to wait between its parts. Each part is skipped on its own.</summary>
        void Part() { skip = false; since = 0; }
        static bool Pressing { get { var i = G.Inp; return i && (i.Held || i.Boost || i.Fire); } }
        /// <summary>The Forecasting Machine stands inside the station, four metres across, facing the door. Its nodes turn about points of their own.</summary>
        GameObject engine; Vector3 engineAt; V2 engineFront; int engineLamp = -1; bool installed;
        void Install()
        {
            installed = true; var c = G.C; Site st = null; foreach (var s in c.Sites) if (s.Kind == SiteKind.Machine) st = s; engineFront = V2.Dir(st != null ? st.Yaw : c.MachineYaw); engineAt = st != null ? G.At(st.Pos, .6f) + Flat3(engineFront * -1.6f) : G.At(c.Machine); if (!Models.Has("machine")) return;
            engine = Models.Spawn("machine", transform, 0, true); engine.transform.SetPositionAndRotation(engineAt, Quaternion.Euler(0, engineFront.Yaw * Mathf.Rad2Deg, 0)); works.Clear();
            foreach (Transform t in engine.transform) { string n = t.name; if (n.StartsWith("dial_a")) works.Add((t, 1, new Vector3(0, 2.14f, .4f))); else if (n.StartsWith("dial_b")) works.Add((t, 1, new Vector3(.98f, 1.66f, .5f))); else if (n.StartsWith("lever")) works.Add((t, 2, new Vector3(1.72f, 1.06f, .6f))); }
        }
        float spun; void Works(float speed, float lever)
        {
            spun += speed * Dt; for (int i = 0; i < works.Count; i++) { var w = works[i]; if (!w.t) continue; var q = w.kind == 2 ? Quaternion.Euler(62 * lever, 0, 0) : Quaternion.Euler(0, 0, -(Mathf.Sin(spun * 1.7f + i * 2.1f) * 65 * Mathf.Clamp01(speed) + 55 * Mathf.Sin(spun * .6f + i * 1.3f))); w.t.SetLocalPositionAndRotation(w.pivot - q * w.pivot, q); }
        }
        IEnumerator Posting()
        {
            var c = G.C; Take(); if (!installed) Install(); bool gone = false; engineLamp = G.Look.Lamp(engineAt + Vector3.up * 3.1f + Flat3(engineFront * 2.1f), 9, new Color(.75f, .47f, .27f)); tidy = () => { if (!gone) { G.Look.LampOff(engineLamp); engineLamp = -1; } Prompt("", 0, false); if (sheet) Destroy(sheet); if (!gone) GiveBack(); Quiet(1, 1); };
            V2 front = engineFront, side = front.Right; var m = engineAt; var slot = m + Flat3(front * .74f, 1.33f); float back = 3.9f * Mathf.Lerp(1, Wide, .25f); sheet = Sheet(); float hold = 0, t = 0; Sounds("machine_loop", .5f);
            float outside = Snowfall; /* it does not snow in here */ Vector3 Eye_(float k) => m + Flat3(front * (back - .55f * k) + side * (1.15f - .35f * k), 1.85f - .1f * k);
            // in through the door
            var porch = m + Flat3(front * 11.5f + side * .5f, 1.9f); for (float k = 0; k < 1 && !skip; k += Dt / 1.5f) { Snowfall = outside * (1 - k); Storm = Mathf.Min(Storm, 1 - k); Works(.25f, 0); Aim(porch, m + Vector3.up * 1.5f, 46, false); yield return null; } Glide(1.7f); Part();
            // one thing to hold
            while (hold < 1)
            {
                t += Dt; bool press = (Pressing || Hurry) && t > .8f; float was = hold; hold = Mathf.Clamp01(hold + (press ? Dt / 1.7f : -Dt * .8f)); if (press && was <= 0) Sounds("paper", .7f); float e = Ease(hold); Aim(Eye_(e), Vector3.Lerp(m + Vector3.up * 1.35f, slot, e * .6f), 40 - 6 * e, false); Works(.25f + hold, 0); Snowfall = Storm = 0;
                sheet.transform.SetPositionAndRotation(Vector3.Lerp(m + Flat3(front * (back - 1.25f) + side * .42f, 1.22f + .015f * Mathf.Sin(t * 1.6f)), slot + Flat3(front * .16f), e), Quaternion.LookRotation(-Flat3(front), Vector3.up) * Quaternion.Euler(Mathf.Lerp(18, 84, e), Mathf.Lerp(-7, 0, e), Mathf.Lerp(-4, 0, e))); Prompt(G.Inp.Touch ? "Hold to post the form" : G.Inp.Pad ? "Hold A to post the form" : "Hold Space to post the form", hold, true);
                if (G.Inp.Back && t > .8f || G.Inp.Move.y < -.7f && t > 2.5f && hold <= 0) { skip = false; yield break; } skip = false; yield return "hold";
            }
            // it goes in
            gone = true; Prompt("", 0, false); T.Place(c.Machine + (T.Pos - c.Machine).Unit * Mathf.Min(12, (T.Pos - c.Machine).Len), T.Yaw); Sounds("stamp", 1); G.R.DeliverNotice(T.Pos); Cinematic = true; Part(); Quiet(.35f, 1);
            Snowfall = Storm = 0; for (float k = 0; k < 1 && !skip; k += Dt * 3) { sheet.transform.position = Vector3.Lerp(slot + Flat3(front * .16f), slot - Flat3(front * .5f), k); Aim(Eye_(1), slot, 34, false); Works(1.2f, 0); yield return null; }
            Destroy(sheet); sheet = null; run = null; Scene = "machine"; tidy = null; run = Stops(); yield return null;
        }

        // ---------------------------------------------------------------- it stops
        IEnumerator Stops()
        {
            var c = G.C; if (G.Boot.Mode == Mode.Play) G.Boot.Mode = Mode.Thaw; Cinematic = true; tidy = () => { Hang = Plumb = 0; Snowfall = 0; Storm = 0; Night = 1; Aurora = 1; Quiet(1, .5f); if (engineLamp >= 0) { G.Look.LampOff(engineLamp); engineLamp = -1; } Begin("home", Home); };
            Snowfall = Storm = 0; if (!installed) Install(); V2 front = engineFront, side = front.Right; var m = engineAt; float back = 3.9f * Mathf.Lerp(1, Wide, .25f), clunk = 0; var eye = m + Flat3(front * (back - .4f) + side * .8f, 1.8f);
            // the dials think about it; the lever drops
            for (float t = 0; t < 1 && !skip; t += Dt / 4.2f) { float sp = Mathf.Lerp(1.2f, 7, t); if ((clunk -= Dt) < 0) { clunk = Mathf.Lerp(.42f, .13f, t); Sounds("clunk", .22f + .25f * t, 1.2f + .4f * t); } Works(sp, Ease(Mathf.Clamp01((t - .86f) / .14f))); G.Eye.Shake(Dt * .35f * t); var e = eye + Flat3(side * (-.5f * t)); Aim(e, m + Vector3.up * 1.35f, 38 - 4 * t, false); yield return null; }
            Sounds("clunk", 1, .8f); G.Eye.Shake(.3f); Sounds("machine_stop", 1); Quiet(0, 3); Part(); for (float t = 0; t < 1 && !skip; t += Dt / 2.8f) { Works(Mathf.Lerp(7, 0, Mathf.Sqrt(t)), 1); Aim(eye + Flat3(side * -.5f), m + Vector3.up * 1.35f, 34, false); yield return null; }
            // outside. every flake stops where it is
            Part(); blendFor = 0; if (engineLamp >= 0) G.Look.LampLevel(engineLamp, .35f); V2 view = Lookout(c.Machine + front * 7, out V2 dir); var stand = G.At(view, 3.6f); var far = stand + Flat3(dir * 40, -1.5f); for (int k = 0; k < 6; k++) { V2 pk = view + dir * (17 - k) - dir.Right * (3.6f * (k % 2 == 0 ? 1 : -1)); if (Route.Blocked(pk, 2.6f) || G.Snow.Depth(pk.X, pk.Z) > .5f) continue; T.Place(pk, dir.Yaw + .12f); T.Speed = 0; break; } Snowfall = .75f; Sounds("hush", .6f); for (float t = 0; t < 1 && !skip; t += Dt / 4.6f) { Hang = Mathf.Clamp01(t * 9); Storm = Mathf.MoveTowards(Storm, 0, Dt * 1.5f); Snowfall = Mathf.Max(Snowfall, .75f); Aim(stand + Flat3(dir * (Calm ? 0 : 1.6f * t)), far, 50); yield return null; }
            // and then all of it comes straight down
            Part(); Sounds("puff", .8f, .7f); for (float t = 0; t < 1 && !skip; t += Dt / 2.8f) { Plumb = 1; Hang = Mathf.Clamp01(1 - t * 8); Snowfall = Mathf.Lerp(.75f, 0, t * t); Aim(stand + Flat3(dir * 1.6f), far, 50); yield return null; } Hang = 0; Snowfall = 0; Plumb = 0; Storm = 0;
            // the clouds part
            Part(); Quiet(1, 3); Music("ending"); var up = stand + Flat3(dir * 40, 15); for (float t = 0; t < 1 && !skip; t += Dt / 9) { float e = Ease(Mathf.Clamp01(t * 1.5f)), b = Ease(Mathf.Clamp01((t - .74f) / .26f)); Night = Mathf.Max(Night, Mathf.Clamp01(t * 3)); Aurora = Mathf.Clamp01((t - .18f) * 1.9f); Aim(stand + Flat3(dir * 1.6f), Vector3.Lerp(Vector3.Lerp(far, up, Calm ? .5f : e), far + Vector3.up * 3, b), 56, false); if (t > .3f && !said) { said = true; Sign("It has stopped.", "", 4, true); } yield return null; }
        }
        bool said;
        /// <summary>A place near the station that looks out over the valley: the way the ground falls furthest.</summary>
        static V2 Lookout(V2 from, out V2 dir)
        {
            V2 home = (G.C.Depot - from).Unit; dir = home; float best = -1e9f; for (int i = -5; i <= 5; i++) { V2 d = V2.Dir(home.Yaw + i * .16f); float drop = 0; for (int k = 1; k <= 8; k++) { V2 p = from + d * (k * 14); drop += Mathf.Clamp(G.C.Ground(from.X, from.Z) - G.C.Ground(Mathf.Clamp(p.X, 2, 1022), Mathf.Clamp(p.Z, 2, 1022)), -10, 22); } drop -= Mathf.Abs(i) * 4; if (drop > best) { best = drop; dir = d; } } return from + dir * 2;
        }

        // ---------------------------------------------------------------- the long drive home
        /// <summary>Metres and seconds of the drive, for tests.</summary>
        public float HomeAt, HomeLength; List<V2> road; float[] when; readonly List<float> cuts = new(); float HomeTime = 117; /* with the music: she turns in at the depot when the kettle goes on, two bars before the last light goes out */ const float Kettle = 125.7f, LastLight = 137.1f;
        void PlanHome()
        {
            var c = G.C; int a = Route.Near(T.Pos), b = Route.Near(c.Depot); var way = Route.Find(a, b, j => c.Segments[j].Main ? 1 : 3.5f) ?? new List<int> { a, b }; V2 park = c.Depot; var face = V2.Dir(c.DepotYaw); for (float d = 4; d < 34; d += 1) { park = c.Depot + face * d; if (!Route.Blocked(park, 2.2f)) { park += face * 1.5f; break; } }
            road = Route.Line(way, T.Pos, park, 5); foreach (int i in way) { if (!G.R.S.SegOpen[i]) { G.Snow.FinishSegment(i); G.World.Light(i, true); } }
            // three kilometres is too far for one piece of music at the speed of a lorry: like any film, it cuts from the best of one place to the best of the next
            int n = road.Count; when = new float[n]; var keep = new bool[n]; var span = new int[5, 2]; for (int r = 0; r < 5; r++) span[r, 0] = -1; for (int i = 0; i < n; i++) { int r = (int)c.RegionOf(road[i].X, road[i].Z); if (span[r, 0] < 0) span[r, 0] = i; span[r, 1] = i; }
            float lo = 20, hi = 1500, want = HomeTime * 15.5f / 2; for (int k = 0; k < 24; k++) { float m = (lo + hi) / 2, all = 0; for (int r = 0; r < 5; r++) if (span[r, 0] >= 0) all += Mathf.Min(m, span[r, 1] - span[r, 0] + 1); if (all < want) lo = m; else hi = m; }
            for (int r = 0; r < 5; r++) { if (span[r, 0] < 0) continue; int len = span[r, 1] - span[r, 0] + 1, take = Mathf.Min((int)lo, len), from = r == 4 ? span[r, 0] : r == 0 ? span[r, 1] - take + 1 : span[r, 0] + (len - take) / 2; for (int i = from; i < from + take && i < n; i++) keep[i] = true; } keep[0] = keep[n - 1] = true;
            float sum = 0; HomeLength = 0; for (int i = 1; i < n; i++) { if (keep[i] && keep[i - 1]) { V2 p = road[Mathf.Max(0, i - 4)], q = road[i], r = road[Mathf.Min(n - 1, i + 4)]; float bend = Mathf.Abs(Mth.Angle((q - p).Yaw, (r - q).Yaw)), v = Mathf.Lerp(1, .5f, Mathf.Clamp01(bend * 1.1f)) * Mathf.Clamp01(.22f + i / 26f) * Mathf.Clamp01(.12f + (n - 1 - i) / 22f); sum += 2 / v; HomeLength += 2; } when[i] = sum; }
            float scale = HomeTime / Mathf.Max(1, sum); cuts.Clear(); for (int i = 0; i < n; i++) { when[i] *= scale; if (i > 0 && !keep[i] && keep[i - 1]) cuts.Add(when[i]); }
        }
        V2 RoadAt(float i) { int a = Mathf.Clamp((int)i, 0, road.Count - 1), b = Mathf.Min(a + 1, road.Count - 1); return V2.Lerp(road[a], road[b], Mathf.Clamp01(i - a)); }
        IEnumerator Home()
        {
            var c = G.C; Music("ending"); float song = G.Snd.SongTime; HomeTime = song >= 0 && song < 40 ? Kettle - song : 118; PlanHome(); G.Boot.Mode = Mode.Ending; Cinematic = true; Night = 1; Aurora = 1; Snowfall = Storm = Hang = Plumb = 0; Crowd(true); int n = road.Count; var way = road.ToArray(); DepotLight(); int[] signAt = Billing(out var lines); bool parked = false;
            tidy = () => { ClearPosts(); Prompt("", 0, false); Curtain(0); Crowd(false); Quiet(1, 1); T.Place(road[n - 1], (road[n - 1] - road[Mathf.Max(0, n - 6)]).Yaw); T.Speed = 0; G.Eye.Release(2); G.R.S.Heat = 1; Finish(); };
            float clock = 0, side = 0, sideV = 0, yaw = T.Yaw, leave = 0, shotT = 0, low = 0; int at = 0, shot = -1, sign = 0, here = 4, line = 0; Curtain(1); blendFor = 0; bool cut = true;
            while (clock < HomeTime)
            {
                clock += Dt; int had = at; while (at + 2 < n && when[at + 1] <= clock) at++; if (at - had > 12) { cut = true; ClearPosts(); T.Place(road[at], (road[at + 1] - road[at]).Yaw); G.Life.LineTheRoad(way, true); } float span = Mathf.Max(1e-4f, when[at + 1] - when[at]), i = at + Mathf.Clamp01((clock - when[at]) / span), v = 2 / span; HomeAt = i * 2; float dip = Mathf.Clamp01(1 - clock / 2); foreach (float q in cuts) dip = Mathf.Max(dip, 1 - Mathf.Abs(clock - q) / .32f); Curtain(dip);
                // the road leads; the player leans
                V2 p = RoadAt(i), ahead = RoadAt(i + 2.4f), f = (ahead - RoadAt(i - .6f)).Unit; float half = 3.4f; int own = c.OwnerAt(p.X, p.Z) - 1; if (own >= 0 && own < c.Segments.Length && c.Segments[own].RoadId >= 0) half = c.Roads[c.Segments[own].RoadId].HalfWidth; var mv = G.Inp.Move; float want = 0; var cam = G.Eye.Cam; if (mv.sqrMagnitude > .02f && cam) { var w = cam.transform.right * mv.x + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * mv.y; want = Mathf.Clamp(w.x * f.Right.X + w.z * f.Right.Z, -1, 1); }
                float end = Mathf.Clamp01((n - 1 - i) / 12f), lim = Mathf.Max(0, half - 1.7f) * end; sideV = Mth.Damp(sideV, (want * lim - side) * 1.7f, 4, Dt); side = Mathf.Clamp(side + sideV * Dt, -lim, lim); V2 me = p + f.Right * side; yaw += Mth.Angle(yaw, (f + f.Right * (sideV / Mathf.Max(4, v))).Yaw) * (1 - Mathf.Exp(-6 * Dt)); if (cut) yaw = f.Yaw; T.Place(me, yaw); T.Speed = v; G.R.S.Heat = 1;
                // signs, places, and Pauline
                while (sign < lines.Count && at > signAt[sign] - 34) { var l = lines[sign]; int k = Mathf.Min(signAt[sign], n - 3); V2 q = road[k], qf = (road[Mathf.Min(k + 2, n - 1)] - road[Mathf.Max(0, k - 2)]).Unit; if (k > at + 4) Plant(G.At(q + qf.Right * ((sign % 4 != 3 ? 1 : -1) * (half + 2.6f)), 0), l.small, l.large, l.place); sign++; }
                int r = (int)c.RegionOf(me.X, me.Z); if (r < here) { here = r; Sounds("town_cheer", .5f); } if (line < Late.Length && clock > Late[line].at) { G.UI.Say(Late[line].who, Late[line].text, 6.5f); line++; }
                // cameras: mostly behind her, now and then from the verge or the hill
                shotT -= Dt; if (low is 2 or 3 && (G.Flat(fixedAt) - me).Len < 6.5f) shotT = 0; if (shotT <= 0 || cut) { shot++; shotT = Shots_[shot % Shots_.Length].seconds; int s = Shots_[shot % Shots_.Length].kind; if (Calm || HomeTime - clock < 14) s = 0; low = s; if (s == 2 || s == 3) { int k = Mathf.Min(at + (int)Mathf.Clamp(v * (s == 2 ? 3.2f : 4.4f) / 2, 10, 40), n - 2); V2 q = road[k], qf = (road[k + 1] - road[Mathf.Max(0, k - 1)]).Unit; float away = (s == 2 ? half + 4.2f : half + 15) * (shot % 2 == 0 ? 1 : -1); q += qf.Right * away; if (Route.Blocked(q, 2) || Walls_(q, road[k])) low = 0; else fixedAt = G.At(q, s == 2 ? 1.5f + G.Snow.Depth(q.X, q.Z) : 9); } if (cut || low is 2 or 3 || was_ is 2 or 3) blendFor = 0; else Glide(3); was_ = (int)low; cut = false; }
                V2 lf = V2.Dir(yaw); var body = G.At(me, 1.5f); float wd = Wide;
                if ((int)low == 0) Aim(body + Flat3(lf * (-10.5f * wd), 3.6f * wd), body + Flat3(lf * 9, .4f), 52); else if ((int)low == 1) Aim(body + Flat3(lf * (9.5f * wd) + lf.Right * 6.2f, 1.5f), body + Flat3(lf * -1.5f, .5f), 46); /* beside the beams, not in them */ else if ((int)low == 4) Aim(body + Flat3(lf * (-19 * wd) + lf.Right * 5, 11 * wd), body + Flat3(lf * 14), 50); else Aim(fixedAt, body, Mathf.Clamp(46 * 14 / Mathf.Max(8, (body - fixedAt).magnitude), 24, 58));
                // enough scenery, thank you
                bool go = Hurry || G.Inp.Boost && clock > 5; leave = Mathf.Clamp01(leave + (go ? Dt / 1.8f : -Dt)); if (leave > .02f) Prompt("Straight home", leave, true); else Prompt("", 0, false); if (leave >= 1) { Prompt("", 0, false); break; } skip = false; yield return "hold";
            }
            // she knows the way in
            Part(); if (at < n - 12) { Curtain(1); for (float t = 0; t < .5f; t += Dt) yield return null; } ClearPosts(); T.Place(road[n - 1], (road[n - 1] - road[Mathf.Max(0, n - 6)]).Yaw); T.Speed = 0; parked = true; here = 0;
            var pk = G.At(T.Pos, 1.6f); var df = V2.Dir(c.DepotYaw); var shed = G.At(c.Depot, 3); float wide = Wide; V2 st = T.Pos + (df * 11 + df.Right * 8.5f) * wide; var ey = G.At(st, 3.1f); var lk = Vector3.Lerp(pk, shed, .45f); blendFor = 0; bool off = false, dark = false; float t0 = LastLight - Kettle, cue = G.Snd.SongTime; if (cue > Kettle - 25 && cue < LastLight - 3) t0 = LastLight - cue; else if (cue >= 0 && cue < Kettle - 25) t0 = 9; if (parked) Sounds("engine_off", .8f); float all = t0 + 5.5f;
            for (float t = 0; t < all && !skip; t += Dt)
            {
                Curtain(t < 1 ? Mathf.Min(curtainNow, 1 - t) : t > all - 2.4f ? Mathf.Clamp01((t - all + 2.4f) / 2.2f) : 0); if (!off && t > 1.6f) { off = true; Sounds("radio_on", .4f); } if (!dark && t > t0) { dark = true; Sounds("lamp_on", .7f, .7f); DepotDark(true); } Aim(ey + Flat3(df * (Calm ? 0 : t * .1f), t * .05f), lk, 40); yield return null;
            }
        }
        Vector3 fixedAt; int was_;
        static readonly (int kind, float seconds)[] Shots_ = { (0, 15), (4, 9), (2, 6), (0, 13), (1, 9), (0, 11), (3, 7), (0, 12), (1, 8), (4, 9) };
        static bool Walls_(V2 a, V2 b) { for (int i = 1; i < 6; i++) if (Route.Blocked(V2.Lerp(a, b, i / 6f), .3f)) return true; return false; }
        static readonly (float at, string who, string text)[] Late =
        {
            (22, "Pauline", "Would whoever is coming down from Mount Dither please look out of the window. That is everybody. They have been out there an hour."),
            (52, "Pauline", "The school rang. They are open tomorrow. The children have asked us to check."), (84, "Pauline", "Main road open, end to end. I have been waiting ninety-one days to read that out."),
        };
        List<(string small, string large, bool place)> bill; int[] Billing(out List<(string small, string large, bool place)> lines)
        {
            var s = G.R.S; int cars = 0, houses = 0; for (int i = 0; i < s.SiteOpen.Length; i++) if (s.SiteOpen[i]) { var k = G.C.Sites[i].Kind; if (k is SiteKind.Car or SiteKind.Van or SiteKind.Bus or SiteKind.Tram) cars++; if (k is SiteKind.House or SiteKind.Shop or SiteKind.Pub) houses++; }
            string crew = ""; foreach (var d in s.Drivers) crew += (crew.Length > 0 ? ", " : "") + d.Name; int seg = 0; foreach (bool b in s.SegOpen) if (b) seg++;
            lines = new() { ("Thank you for visiting", "Mount Dither", true), ("", "Ten Foot Drifts", false), ("driven by", "You", false), ("and", "Maureen, as herself", false), ("on the wireless", "Pauline, 97.3", false), ("roads opened", seg.ToString(), false), ("snow moved", Words.Num(s.Volume) + " m\u00b3", false), ("vehicles returned", cars == 0 ? "None. They like it there" : cars.ToString(), false), ("front doors found", houses.ToString(), false), ("also driving", crew.Length > 0 ? crew : "Nobody. You did all of it", false), ("models, light and paint", "bloodshot", false), ("code, music and snow", "Claude", false), ("for", "nearbycoder", false), ("towed home", s.Tows == 0 ? "Not once" : s.Tows == 1 ? "Once. We all saw" : s.Tows + " times, with a flask", false), ("snow day requested by", "Moira, aged seven", false), ("granted by", "Form 9", false), ("nobody was hurt", "One hat is missing", false), ("please drive carefully", "Little Mither", true) };
            bill = lines; int n = lines.Count; var at = new int[n]; for (int i = 0; i < n; i++) { float t = Mathf.Lerp(7, HomeTime - 13, i / (float)(n - 1)); int k = 0; while (k + 1 < road.Count && when[k] < t) k++; at[i] = k; } return at;
        }

        /// <summary>The form itself: a curled sheet with some typing on it.</summary>
        GameObject Sheet()
        {
            const int nx = 6, ny = 12; var v = new List<Models.Vert>(); var ix = new List<int>(); uint C(int r, int g, int b) => (uint)(r | g << 8 | b << 16 | 6 << 24); static uint N(Vector3 q, float o) { int x = Mathf.RoundToInt(q.x * 127) & 255, y = Mathf.RoundToInt(q.y * 127) & 255, z = Mathf.RoundToInt(q.z * 127) & 255; return (uint)(x | y << 8 | z << 16 | (int)(o * 127) << 24); }
            const float w = .26f, h = .37f; for (int f = 0; f < 2; f++) { int b0 = v.Count; for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) { float u = x / (float)nx - .5f, q = y / (float)ny - .5f, z = .05f * q * q * 4 * .5f + .012f * Mathf.Sin(u * 5); var nn = new Vector3(-.05f * Mathf.Cos(u * 5), -.3f * q, 1).normalized * (f == 0 ? -1 : 1); v.Add(new Models.Vert { P = new Vector3(u * w, q * h, z + (f == 0 ? -.001f : .001f)), N = N(nn, 0), C = C(238, 229, 204), U = 16u | 60u << 16 }); } for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int a = b0 + y * (nx + 1) + x; if (f == 0) { ix.Add(a); ix.Add(a + nx + 1); ix.Add(a + 1); ix.Add(a + 1); ix.Add(a + nx + 1); ix.Add(a + nx + 2); } else { ix.Add(a); ix.Add(a + 1); ix.Add(a + nx + 1); ix.Add(a + 1); ix.Add(a + nx + 2); ix.Add(a + nx + 1); } } }
            void Bar(float x0, float x1, float y, float t, uint col) { int b = v.Count; float z = .1f * y * y / (h * h) - .004f; var nn = N(new Vector3(0, 0, -1), 0); foreach (var (px, py) in new[] { (x0, y - t), (x0, y + t), (x1, y - t), (x1, y + t) }) v.Add(new Models.Vert { P = new Vector3(px, py, z), N = nn, C = col, U = 16u | 40u << 16 }); ix.Add(b); ix.Add(b + 1); ix.Add(b + 2); ix.Add(b + 2); ix.Add(b + 1); ix.Add(b + 3); }
            uint ink = C(48, 50, 58), red = C(176, 52, 40); Bar(-.1f, .02f, .15f, .007f, ink); Bar(.05f, .11f, .15f, .012f, red); for (int i = 0; i < 9; i++) Bar(-.1f, -.1f + .2f * (.55f + .45f * Noise.Hash(i, 3)), .11f - i * .024f, .0028f, ink); Bar(-.1f, .0f, -.14f, .002f, ink); Bar(-.095f, -.03f, -.128f, .004f, C(40, 70, 130));
            var m = new Mesh { name = "form 9" }; m.SetVertexBufferParams(v.Count, Models.Layout); m.SetVertexBufferData(v, 0, 0, v.Count); m.SetTriangles(ix, 0); m.RecalculateBounds(); var g = new GameObject("Form 9"); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = G.Look.World; r.shadowCastingMode = ShadowCastingMode.On; return g;
        }

        // ---------------------------------------------------------------- after
        bool snowing;
        void Finish() { said = false; DepotDark(false); G.R.S.Homecoming = true; Debug.Log("TFD credits"); G.Boot.Mode = Mode.Credits; Card(); Store.Now(); }
        /// <summary>From the credits card: it snows again tonight, for fun. Everything you earned stays.</summary>
        public void OneMoreDay() { if (run != null) return; HideCard(); Begin("day", Day); if (G.Boot.Mode == Mode.Credits) G.Boot.Mode = Mode.Thaw; }
        /// <summary>From the credits card: just stay, and drive about in it.</summary>
        public void StayOut() { HideCard(); if (G.Boot.Mode == Mode.Credits) G.Boot.Mode = Mode.Play; }
        IEnumerator Day()
        {
            G.R.OneMoreDay(); snowing = true; Cinematic = true; Music(null); G.Look.Mood(Look.Endless, 6); G.Snow.Reset(); tidy = () => { for (int i = 0; i < 5; i++) { G.Snow.SetThaw(i, 0); G.Land.Climate(i, 0, 1); } Snowfall = .8f; Aurora = 0; Night = .85f; T.Place(T.Pos, T.Yaw); rebuild = .1f; G.Boot.Mode = Mode.Thaw; GiveBack(2); };
            Take(); Sign("One more day", "Snow, by request, until morning", 4, true); var p = G.At(T.Pos, 2); for (float t = 0; t < 1 && !skip; t += Dt / 7) { float e = Ease(t); Snowfall = Mathf.Max(Snowfall, e); Aurora = 1 - e; Night = .85f; for (int i = 0; i < 5; i++) { G.Snow.SetThaw(i, 1 - e); G.Land.Climate(i, 1 - e, 1); } var d = V2.Dir(T.Yaw + 2.6f + (Calm ? 0 : e * .5f)); Aim(p + Flat3(d * (14 + 6 * e) * Wide, 5 + 3 * e), p, 48); yield return null; }
        }
    }
}
