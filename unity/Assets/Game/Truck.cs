using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>A weight on a spring. Implicit, so no frame time can blow it up.</summary>
    public struct Spring
    {
        public float X, V;
        public float Step(float goal, float hz, float damping, float dt) { if (dt <= 0) return X; float w = hz * 2 * Mathf.PI, k = w * w, c = 2 * damping * w; V = (V + dt * k * (goal - X)) / (1 + dt * c + dt * dt * k); X += V * dt; if (float.IsNaN(X + V)) X = V = 0; return X; }
        public void Set(float x) { X = x; V = 0; }
    }

    /// <summary>Everything you cannot drive through, in a grid of 16 m squares. The truck, the camera and the hired drivers ask here.</summary>
    public static class Walls
    {
        struct W { public float X, Z, HX, HZ, S, C, R; /* R > 0: a post of that radius; -1: only the camera minds */ }
        const int Sq = 16, N = County.Size / Sq; static W[] all = System.Array.Empty<W>(); static int[] from = new int[N * N + 1], idx = System.Array.Empty<int>(); static int[] seen = System.Array.Empty<int>(); static int stamp;
        public static void Build(County c)
        {
            var l = new List<W>(); if (c.Solids != null) foreach (var s in c.Solids) l.Add(new W { X = s.Pos.X, Z = s.Pos.Z, HX = Mathf.Max(.05f, s.HX), HZ = Mathf.Max(.05f, s.HZ), S = Mathf.Sin(s.Yaw), C = Mathf.Cos(s.Yaw) });
            if (c.Props != null) foreach (var p in c.Props) if (p.Blocks > 0) l.Add(new W { X = p.Pos.X, Z = p.Pos.Z, HX = p.Blocks, HZ = p.Blocks, S = 0, C = 1, R = p.Blocks });
            l.Add(new W { X = c.Depot.X, Z = c.Depot.Z, HX = 8.4f, HZ = 7.6f, S = Mathf.Sin(c.DepotYaw), C = Mathf.Cos(c.DepotYaw), R = -1 }); all = l.ToArray(); seen = new int[all.Length]; stamp = 0; var n = new int[N * N + 1];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < all.Length; i++) { Box(all[i], out int x0, out int z0, out int x1, out int z1); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (pass == 0) n[z * N + x]++; else idx[from[z * N + x] + --n[z * N + x]] = i; }
                if (pass == 0) { int t = 0; for (int i = 0; i < N * N; i++) { from[i] = t; t += n[i]; } from[N * N] = t; idx = new int[t]; }
            }
        }
        static void Box(in W w, out int x0, out int z0, out int x1, out int z1) { float ex = w.R > 0 ? w.R : Mathf.Abs(w.HX * w.C) + Mathf.Abs(w.HZ * w.S), ez = w.R > 0 ? w.R : Mathf.Abs(w.HX * w.S) + Mathf.Abs(w.HZ * w.C); x0 = Mathf.Clamp((int)((w.X - ex) / Sq), 0, N - 1); x1 = Mathf.Clamp((int)((w.X + ex) / Sq), 0, N - 1); z0 = Mathf.Clamp((int)((w.Z - ez) / Sq), 0, N - 1); z1 = Mathf.Clamp((int)((w.Z + ez) / Sq), 0, N - 1); }
        /// <summary>Does a disc touch anything? push is the way out.</summary>
        public static bool Push(V2 p, float r, out V2 push)
        {
            push = default; bool hit = false; if (all.Length == 0) return false; stamp++; int x0 = Mathf.Clamp((int)((p.X - r) / Sq), 0, N - 1), x1 = Mathf.Clamp((int)((p.X + r) / Sq), 0, N - 1), z0 = Mathf.Clamp((int)((p.Z - r) / Sq), 0, N - 1), z1 = Mathf.Clamp((int)((p.Z + r) / Sq), 0, N - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int k = from[z * N + x], e = from[z * N + x + 1]; k < e; k++)
            {
                int i = idx[k]; if (seen[i] == stamp) continue; seen[i] = stamp; ref W w = ref all[i]; if (w.R < 0) continue; float dx = p.X + push.X - w.X, dz = p.Z + push.Z - w.Z;
                if (w.R > 0) { float d2 = dx * dx + dz * dz, m = r + w.R; if (d2 >= m * m) continue; float d = Mathf.Sqrt(d2); push += d > 1e-3f ? new V2(dx / d, dz / d) * (m - d) : new V2(m, 0); hit = true; continue; }
                // local right is (C, -S), local forward is (S, C)
                float lx = dx * w.C - dz * w.S, lz = dx * w.S + dz * w.C, qx = Mathf.Clamp(lx, -w.HX, w.HX), qz = Mathf.Clamp(lz, -w.HZ, w.HZ), ox = lx - qx, oz = lz - qz, o2 = ox * ox + oz * oz; if (o2 >= r * r) continue; float px, pz;
                if (o2 > 1e-6f) { float o = Mathf.Sqrt(o2); px = ox / o * (r - o); pz = oz / o * (r - o); } else { float ax = w.HX - Mathf.Abs(lx), az = w.HZ - Mathf.Abs(lz); if (ax < az) { px = (lx < 0 ? -1 : 1) * (ax + r); pz = 0; } else { px = 0; pz = (lz < 0 ? -1 : 1) * (az + r); } }
                push += new V2(px * w.C + pz * w.S, -px * w.S + pz * w.C); hit = true;
            }
            return hit;
        }
        /// <summary>Trees and posts closer than r to this point: which way to lean to have none of them in your face.</summary>
        public static V2 Shy(V2 p, float r)
        {
            V2 away = default; if (all.Length == 0) return away; int x0 = Mathf.Clamp((int)((p.X - r) / Sq), 0, N - 1), x1 = Mathf.Clamp((int)((p.X + r) / Sq), 0, N - 1), z0 = Mathf.Clamp((int)((p.Z - r) / Sq), 0, N - 1), z1 = Mathf.Clamp((int)((p.Z + r) / Sq), 0, N - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int k = from[z * N + x], e = from[z * N + x + 1]; k < e; k++) { ref W w = ref all[idx[k]]; if (w.R <= 0) continue; float dx = p.X - w.X, dz = p.Z - w.Z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < r) away += d > .05f ? new V2(dx / d, dz / d) * (r - d) : new V2(r, 0); }
            float l = away.Len; return l > r ? away * (r / l) : away;
        }
        /// <summary>How far along a..b before the first wall, 0..1 (1 is clear). Things smaller than least across are ignored, and so is a wall you start inside.</summary>
        public static float Ray(V2 a, V2 b, float fat = 0, float least = 0)
        {
            float best = 1; if (all.Length == 0) return best; stamp++; var d = b - a; int x0 = Mathf.Clamp((int)((Mathf.Min(a.X, b.X) - fat) / Sq), 0, N - 1), x1 = Mathf.Clamp((int)((Mathf.Max(a.X, b.X) + fat) / Sq), 0, N - 1), z0 = Mathf.Clamp((int)((Mathf.Min(a.Z, b.Z) - fat) / Sq), 0, N - 1), z1 = Mathf.Clamp((int)((Mathf.Max(a.Z, b.Z) + fat) / Sq), 0, N - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) for (int k = from[z * N + x], e = from[z * N + x + 1]; k < e; k++)
            {
                int i = idx[k]; if (seen[i] == stamp) continue; seen[i] = stamp; ref W w = ref all[i]; if (Mathf.Min(w.HX, w.HZ) * (w.R > 0 ? 1 : 2) < least) continue; float ax = a.X - w.X, az = a.Z - w.Z, ox = ax * w.C - az * w.S, oz = ax * w.S + az * w.C, dx = d.X * w.C - d.Z * w.S, dz = d.X * w.S + d.Z * w.C, hx = w.HX + fat, hz = w.HZ + fat; if (Mathf.Abs(ox) < hx && Mathf.Abs(oz) < hz) continue;
                float t0 = 0, t1 = best; if (!Slab(ox, dx, hx, ref t0, ref t1) || !Slab(oz, dz, hz, ref t0, ref t1)) continue; best = Mathf.Min(best, t0);
            }
            return best;
        }
        static bool Slab(float o, float d, float h, ref float t0, ref float t1) { if (Mathf.Abs(d) < 1e-6f) return Mathf.Abs(o) <= h; float a = (-h - o) / d, b = (h - o) / d; if (a > b) (a, b) = (b, a); t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, b); return t0 <= t1; }
    }

    /// <summary>Maureen. Seven metres of council lorry that goes where you point, digs in when the snow is deep, surges out of it, and never gets stuck.</summary>
    public class Truck : MonoBehaviour
    {
        public const float Edge = 4.1f, AxleF = 2.15f, AxleR = -1.75f, Wheel = .55f, Track = 1.02f;
        /// <summary>Pos is her middle. Yaw is in radians, like V2.Yaw. Speed is along her nose, negative backwards. Steer -1..1. Load 0..1: how hard the blade is pushing.</summary>
        public V2 Pos; public float Yaw, Steer, Load; float speed;
        /// <summary>Metres a second along her nose. Setting it sets her going (or stops her dead).</summary>
        public float Speed { get => speed; set { speed = float.IsNaN(value) ? 0 : value; Vel = V2.Dir(Yaw) * speed; } }
        public bool Boosting, Flaming;
        /// <summary>What the blade did this frame.</summary>
        public Swept Last;
        /// <summary>The middle of the cutting edge, in the world.</summary>
        public Vector3 BladeAt; public Transform Body;
        /// <summary>For sounds, particles and the interface: how wound up the run-up is (0..1), how hard the engine works (0..1), how much of the run-up is left (1..0), and seconds since the horn.</summary>
        public float Charge, Revs, Surge, HornT = 99;
        /// <summary>Which way she is really going (she slides a little), how fast she turns (radians a second) and how fast she speeds up.</summary>
        public V2 Vel; public float YawRate, Accel;
        public bool Reversing, OnIce, Bare; public Surf Under; public float BladeWidth = 3, DepthAhead, BladeLift; /// <summary>How high what is on the front stands: the camera has to see over it.</summary>
        public float BladeTall = 1.3f;
        /// <summary>Where smoke comes out, and the end of the burner bar.</summary>
        public Vector3 Exhaust, FlameAt;
        /// <summary>Set by a set piece: nothing stops her.</summary>
        public bool Ghost;
        public V2 Fwd => V2.Dir(Yaw);

        /// <summary>Where the snow comes out of the blower.</summary>
        public Vector3? ChuteAt => chute != null ? chute.TransformPoint(new Vector3(-.76f, 1.02f, 0)) : null; float chuteA;
        Transform sprung, blade, tilt, auger, chute, fan, beacon, wipL, wipR, driver, sledge, wingR, wingL, disc, flame, lid; readonly Transform[] hub = new Transform[4], roll = new Transform[4]; readonly List<Transform> parts = new(); readonly Dictionary<string, Transform> by = new(); readonly Dictionary<string, float> fresh = new(); string bladeId = "";
        Spring heave, pitch, rollS, bladeY, bladeP, bladeR, foldR, foldL, dip; readonly float[] wh = new float[4]; float baseP, baseR, baseY, wheelSpin, backT, brakeT, throttle, boostT, boostDur = 1, boostV, met, biteCool, bumpCool, stuckT, spin, beaconA, sledgeYaw, idleT, lastSpeed, grade, chatter, wipe, dug, hornCool; bool wasBoost, placed, escaping; V2 escape, lastAt; float travelled, load01; int stepped = -1, posed = -1, lampId = -1; float beaconUp = 2.95f;
        V2[] path; float pathSpeed; int pathI; bool pathBlade; public bool Following => path != null; /// <summary>0..1 of the way along what Follow was given.</summary>
        public float FollowAt => path == null || path.Length < 2 ? 1 : pathI / (float)(path.Length - 1);
        static readonly int idBeam = Shader.PropertyToID("_TF_Beam"), idBeamCol = Shader.PropertyToID("_TF_BeamCol"), idTruck = Shader.PropertyToID("_TF_Truck"), idTime = Shader.PropertyToID("_TF_Time"); readonly Vector4[] beam = new Vector4[4], beamCol = new Vector4[2];

        public void Init()
        {
            Walls.Build(G.C); if (Body == null) { Body = new GameObject("Maureen").transform; Body.SetParent(transform, false); }
            var s = G.R.S; bool saved = s.Pos.X != 0 || s.Pos.Z != 0; Refit(); Place(saved ? s.Pos : G.C.Start, saved ? s.Yaw : G.C.StartYaw);
        }

        /// <summary>Put her somewhere. A long way off: standing still, springs quiet, camera there at once. A step away (a set piece moving her every frame): she keeps rolling.</summary>
        public void Place(V2 p, float yaw)
        {
            p = new V2(Mathf.Clamp(p.X, 12, County.Size - 12), Mathf.Clamp(p.Z, 12, County.Size - 12)); if (float.IsNaN(p.X + p.Z + yaw)) return;
            if (placed && (p - Pos).Len < 7 && Mathf.Abs(Mth.Angle(Yaw, yaw)) < .7f)
            {
                float dt = stepped == Time.frameCount ? 0 : Mathf.Clamp(Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.deltaTime, 0, .05f), turn = Mth.Angle(Yaw, yaw); if (dt > 0) { YawRate = Mth.Damp(YawRate, turn / dt, 6, dt); Steer = Mth.Damp(Steer, Mathf.Clamp(YawRate / Mathf.Max(.5f, Mathf.Abs(speed) / 6.6f), -1, 1), 5, dt); }
                Pos = p; Yaw = yaw; stuckT = 0; escaping = false; if (Body != null && G.C != null) { Pose(dt); Lights(); } return;
            }
            Pos = p; Yaw = yaw; Vel = default; speed = Steer = YawRate = Accel = Load = Charge = Surge = boostT = throttle = backT = stuckT = lastSpeed = grade = met = DepthAhead = 0; Reversing = Boosting = escaping = wasBoost = false; path = null; placed = false; Last = default; sledgeYaw = yaw; settle = .25f;
            if (Body != null && G.C != null) { Pose(0); Lights(); } if (G.Eye != null && G.Eye.Cam != null && G.Boot != null && G.Boot.Ready) G.Eye.Snap();
        }
        /// <summary>Drive along a line by herself (the way home). Null stops it. Walls do not count, the blade is up unless you say so.</summary>
        public void Follow(V2[] line, float speed, bool bladeDown = false) { path = line != null && line.Length > 1 ? line : null; pathSpeed = speed; pathI = 0; pathBlade = bladeDown; }

        // ---------------------------------------------------------------- driving
        public void Step(float dt)
        {
            if (G.C == null || G.R == null || Body == null) return; if (float.IsNaN(dt) || dt < 0) dt = 0; dt = Mathf.Min(dt, .05f); stepped = Time.frameCount; HornT += dt; biteCool -= dt; bumpCool -= dt; hornCool -= dt; Last = default;
            if (dt > 0) { Buttons(dt); Drive(dt); Feel(dt); } Pose(dt); Lights();
        }

        /// <summary>In the depot and in set pieces nobody steps her, but the engine still shakes, the beacon still turns and new parts still settle.</summary>
        void Update()
        {
            if (posed == Time.frameCount || Body == null || G.C == null || G.Boot == null || !G.Boot.Ready || G.Boot.Mode == Mode.Menu || G.Boot.Mode == Mode.Map) return; float dt = Mathf.Clamp(Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.deltaTime, 0, .05f); Load = Mth.Damp(Load, 0, 3, dt); Revs = Mth.Damp(Revs, .12f, 2, dt); Charge = Mathf.MoveTowards(Charge, 0, dt); Accel = Mth.Damp(Accel, 0, 6, dt); wasBoost = Boosting = Flaming = false; if (G.R != null) G.R.Flaming = false; Surge = boostT = 0; Pose(dt); Lights();
        }

        void Buttons(float dt)
        {
            var i = G.Inp; ref var T = ref G.R.T; bool play = G.Playing && path == null && i != null; if (play && i.Flask) G.R.UseFlask(); bool hold = play && i.Boost, let = wasBoost && !hold; wasBoost = hold; bool band = T.Boost && G.R.Level("sp_brass") > 0;
            if (T.Boost && play)
            {
                float t = Mathf.Max(.25f, T.ChargeTime); if (hold) Charge = Mathf.Min(1, Charge + dt / t); else if (let && Charge > .12f) Burst(ref T); else if (band && boostT <= 0) Charge = Mathf.Min(1, Charge + dt / (t * 2.4f)); else if (!band) Charge = Mathf.MoveTowards(Charge, 0, dt * 2.5f);
            }
            else Charge = Mathf.MoveTowards(Charge, 0, dt * 2.5f);
            if (boostT > 0) { boostT -= dt * (1 + Mathf.Min(2, DepthAhead) * .35f); Surge = Mathf.Clamp01(boostT / boostDur); } else Surge = 0; Boosting = boostT > 0;
            Flaming = play && T.Flame && i.Fire; G.R.Flaming = Flaming; if (play && i.Horn && hornCool <= 0) Honk();
        }
        void Burst(ref Stats T)
        {
            float c = Charge; Charge = 0; boostDur = boostT = .7f + .9f * c; float top = Mathf.Max(6, T.TopSpeed), f = Vel.Dot(Fwd); boostV = Mathf.Min(27, top * Mathf.Lerp(1.15f, Mathf.Max(1.6f, T.BoostPower), c)); if (f < boostV) Vel += Fwd * ((boostV - f) * .8f); G.Eye?.Kick(.4f + .6f * c); G.Eye?.Shake(.12f + .18f * c); heave.V += .5f * c; pitch.V -= .5f * c;
            G.Snd?.At("whoosh", Body.position, .6f + .4f * c, 1.05f - .15f * c); G.Fx?.Burst("exhaust", Exhaust, c);
        }
        void Honk()
        {
            HornT = 0; hornCool = .45f; bool air = G.R.T.Horn; G.Snd?.At(air ? "horn_2" : "horn_1", Body.position + Vector3.up * 2.5f, 1, 1); if (G.R.Horn(Pos, Yaw)) G.Eye?.Shake(.35f); else if (air) G.Eye?.Shake(.1f); if (air) G.Fx?.Burst("horn", Body.position + Vector3.up * 3, 1); heave.V += .12f;
        }

        void Drive(float dt)
        {
            ref var T = ref G.R.T; float top = T.TopSpeed > 1 ? T.TopSpeed : 9, turnCap = T.Turn > .1f ? T.Turn : 1.1f; BladeWidth = T.Blade.Width > .5f ? T.Blade.Width : 3; Vector2 mv = Vector2.zero; float want = 0, dYaw = Yaw; bool auto = path != null;
            if (auto) { V2 aim = Ahead(); dYaw = (aim - Pos).Yaw; want = pathI >= path.Length - 1 && (path[path.Length - 1] - Pos).Len < 3 ? 0 : 1; if (want == 0) path = null; }
            else if (G.Playing && G.Inp != null) { mv = G.Inp.Move; want = Mathf.Min(1, mv.magnitude); if (want > .05f) dYaw = (G.Eye != null ? G.Eye.Heading : Yaw) + Mathf.Atan2(mv.x, mv.y); else want = 0; }
            // backwards: ask for it for a third of a second and she stops, lifts the blade and backs up
            float err = Mth.Angle(Yaw, dYaw); bool behind = !auto && want > .1f && Mathf.Abs(err) > (Reversing ? 1.35f : 2.0f); backT = behind ? backT + dt : 0; float f = Vel.Dot(Fwd); if (Reversing ? !behind : behind && backT > .35f && f < 1.5f) Reversing = !Reversing; if (Reversing) err = Mth.Angle(Yaw, dYaw + Mathf.PI); bool brake = behind && !Reversing || !behind && f < -.5f && want > 0;

            // what is she standing on, and what is she about to hit
            Under = G.C.SurfaceAt(Pos.X, Pos.Z); OnIce = Under == Surf.Ice; float dirS = Reversing ? -1 : 1; var nose = Pos + Fwd * (Reversing ? -4.2f : Edge + .9f); var rt = Fwd.Right * (BladeWidth * .33f); float d0 = G.Snow.Depth(nose.X, nose.Z), d1 = G.Snow.Depth(nose.X + rt.X, nose.Z + rt.Z), d2 = G.Snow.Depth(nose.X - rt.X, nose.Z - rt.Z); float depth = d0 * .5f + (d1 + d2) * .25f; DepthAhead = Mth.Damp(DepthAhead, depth, depth > DepthAhead ? 9 : 6, dt);
            float h0 = G.Floor(Pos.X, Pos.Z); var fp = Pos + Fwd * (3 * dirS); grade = Mth.Damp(grade, (G.Floor(fp.X, fp.Z) - h0) / 3, 8, dt);
            float limit = G.R.SpeedLimit(DepthAhead, grade, OnIce); if (!(limit > 0)) limit = top; float cap = Mathf.Max(1.6f, Mathf.Min(top, limit)); if (Reversing) cap = Mathf.Min(cap, DepthAhead > .3f ? 3.2f : 5.5f); if (auto) cap = pathSpeed; else if (Boosting) cap = Mathf.Lerp(cap, Mathf.Max(cap, boostV / (1 + .16f * DepthAhead)), Mth.Smooth(0, .6f, Surge));
            if (Charge > 0 && !Boosting && G.Inp != null && G.Inp.Boost) cap *= 1 - .35f * Charge; cap *= 1 - .16f * Mathf.Abs(Steer) * Mathf.Clamp01(Mathf.Abs(f) / 8); if (!auto) cap *= 1 - Mth.Smooth(.75f, 1.05f, grade); if (G.R.S.Heat <= .001f) cap *= .6f;

            // steering: the nearer to where you point, the less wheel
            bool chains = T.Chains; float av = Mathf.Abs(f), fast = Mathf.Clamp01(av / 16), aim01 = want > 0 && !(behind && !Reversing) ? Mathf.Clamp(err / .6f, -1, 1) * Mathf.Clamp01(want * 1.6f) : 0; Steer = Mth.Damp(Steer, aim01, OnIce && !chains ? 4.5f : aim01 == 0 ? 9 : 6.5f, dt);
            float rate = Mathf.Clamp(av / 5.4f, want > 0 ? .72f : 0, turnCap * 1.18f) * (1 - (chains ? .1f : .3f) * fast); if (OnIce && !chains) rate *= .72f; YawRate = Mth.Damp(YawRate, Steer * rate, OnIce && !chains ? 4 : 11, dt); if (av < .15f && want == 0) YawRate *= Mathf.Exp(-12 * dt);

            // pushing and stopping, with two storeys of weight behind it
            float goal = brake ? 0 : cap * want * dirS; throttle = Mathf.MoveTowards(throttle, want > 0 && !brake ? 1 : 0, dt * (want > 0 ? 4.5f : 6)); float a; float s = f * dirS, g = goal * dirS;
            if (brake) a = -Mathf.Sign(f) * Mathf.Min(17, av / dt); else if (want <= 0) a = G.Boot != null && G.Boot.Mode == Mode.Ending ? 0 : -Mathf.Sign(f) * Mathf.Min(OnIce && !chains ? 3 : 2.2f + av * .75f, av / dt);
            else if (s < g) { float push = 6.8f + dug * 6; a = Mathf.Min((g - s) * 2.6f, push) * throttle * dirS; } else a = -Mathf.Min((s - g) * (2.4f + DepthAhead * 1.5f), 26) * dirS;
            dug = Mth.Damp(dug, Mathf.Clamp01((top - limit) / Mathf.Max(1, top)) * want, limit < top * .8f ? 5 : 1.1f, dt); // leaving a drift, she remembers how hard she was pushing
            f += a * dt; float lat = Vel.Dot(Fwd.Right), slope = 0; if (grade < -.02f && want > 0) f += -grade * 2.2f * dt * dirS;
            var side = Fwd.Right * 1.5f; slope = (G.Floor(Pos.X + side.X, Pos.Z + side.Z) - G.Floor(Pos.X - side.X, Pos.Z - side.Z)) / 3; if (Mathf.Abs(slope) > .55f) lat -= Mathf.Sign(slope) * (Mathf.Abs(slope) - .55f) * 9 * dt; if (grade * dirS > .95f && !auto) f -= dirS * 5 * dt;

            float grip = OnIce ? chains ? 5.5f : 1.7f : Mathf.Lerp(11, chains ? 8.5f : 5, fast); int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(f) * dt / .45f, Mathf.Abs(YawRate) * dt * Edge / .45f)), 1, 8); float h = dt / n; bool down = (auto ? pathBlade : !Reversing) && (G.Boot == null || G.Boot.Mode == Mode.Play); var was = Pos; float bite = T.Blade.Bite, thrown = T.Blade.Throw; if (Surge > 0) { T.Blade.Bite *= 1 + Surge * .9f; T.Blade.Throw *= 1 + Surge * .7f; }
            for (int i = 0; i < n; i++)
            {
                var a0 = Pos + Fwd * Edge; float y0 = Yaw; var v = Fwd * f + Fwd.Right * lat; Yaw += YawRate * h; if (Yaw > Mathf.PI) Yaw -= 2 * Mathf.PI; else if (Yaw < -Mathf.PI) Yaw += 2 * Mathf.PI;
                f = v.Dot(Fwd); float l0 = v.Dot(Fwd.Right); lat = l0 * Mathf.Exp(-grip * h); f += Mathf.Sign(f) * (Mathf.Abs(l0) - Mathf.Abs(lat)) * .35f * (Mathf.Abs(f) > 1 ? 1 : 0); // sliding does not cost much: it should be fun
                Pos += (Fwd * f + Fwd.Right * lat) * h; if (escaping) { var to = escape - Pos; float l = to.Len, m = 4.5f * h; if (l <= m) { Pos = escape; escaping = false; stuckT = 0; } else Pos += to * (m / l); } else if (!Ghost && !auto) Bump(ref f, ref lat, h);
                Border(ref f, ref lat); if (down) { var b0 = Pos + Fwd * Edge; var w = G.R.Plough(a0, y0, b0, Yaw, h); Last.Add(w); }
            }
            T.Blade.Bite = bite; T.Blade.Throw = thrown; Vel = Fwd * f + Fwd.Right * lat; if (float.IsNaN(Vel.X + Vel.Z + Pos.X + Pos.Z)) { Vel = default; Pos = was; f = 0; } speed = f; float moved = (Pos - was).Len; travelled += moved;
            // never stuck: if she has pushed for two seconds and got nowhere, she is quietly put where she fits
            if (want > .3f && !auto && moved < .35f * dt && !escaping && !(behind && !Reversing)) stuckT += dt; else stuckT = Mathf.Max(0, stuckT - dt * 3); if (stuckT > 1.8f) Free(dYaw);
            Nestle(dt); Accel = Mth.Damp(Accel, Mathf.Clamp((f - lastSpeed) / dt, -30, 30), 14, dt); lastSpeed = f; load01 = Mathf.Clamp01(G.R.Load01); Load = Mth.Damp(Load, down ? load01 : 0, load01 > Load ? 9 : 4.5f, dt);
        }

        float settle; static readonly float[] nest = { 2.2f, -.5f, -2.9f };
        /// <summary>Two tonnes an axle: where she backs into a drift, or is put down in one, the snow under her gives way. Otherwise only her roof would show.</summary>
        void Nestle(float dt)
        {
            bool put = settle > 0; settle -= dt; if (!put && (!Reversing || speed > -.2f) || G.Snow == null) return; float most = put ? 9 : 8 * dt;
            for (int i = put ? 0 : 1; i < 3; i++) { var p = Pos + Fwd * nest[i]; float d = G.Snow.Depth(p.X, p.Z); if (d > .95f) G.Snow.Add(p, 2.2f, -Mathf.Min(d - .7f, most)); }
        }
        static readonly float[] cz = { 3.45f, 1.5f, -.6f, -2.6f }, cr = { .95f, 1.2f, 1.2f, 1.1f };
        /// <summary>Four discs along her length slide off whatever they touch, and turn her while they do it.</summary>
        void Bump(ref float f, ref float lat, float h)
        {
            for (int k = 0; k < 4; k++)
            {
                if (!Walls.Push(Pos + Fwd * cz[k], cr[k], out var p)) continue; float l = p.Len; if (l < 1e-5f) continue; if (l > 1.2f) { p = p * (1.2f / l); l = 1.2f; } var nrm = p * (1 / l); Pos += p * .9f; float side = p.Dot(Fwd.Right); Yaw += Mathf.Clamp(side / cz[k] * .75f, -.05f, .05f);
                var v = Fwd * f + Fwd.Right * lat; float into = -v.Dot(nrm); if (into <= 0) continue; v += nrm * (into * 1.12f); f = v.Dot(Fwd); lat = v.Dot(Fwd.Right); if (into > 2.2f && bumpCool <= 0) Knock(into, Pos + Fwd * (cz[k] + (k == 0 ? .6f : 0)) - nrm * cr[k]);
            }
        }
        void Knock(float hard, V2 where)
        {
            bumpCool = .5f; float k = Mathf.Clamp01(hard / 12); k *= 1 - .12f * Mathf.Min(4, G.R.Level("ballast")); G.Eye?.Shake(.1f + .3f * k); pitch.V += .5f * k; heave.V += .35f * k; Charge *= .5f; var at = G.At(where, .8f); G.Snd?.At("clunk_" + (1 + (int)(travelled * 7) % 3), at, .35f + .6f * k, .95f + .1f * Noise.Hash((int)(travelled * 10), 3)); G.Fx?.Burst("bump", at, k);
        }
        void Border(ref float f, ref float lat)
        {
            const float m = 14; float x = Mathf.Clamp(Pos.X, m, County.Size - m), z = Mathf.Clamp(Pos.Z, m, County.Size - m); if (x == Pos.X && z == Pos.Z) return; var n = new V2(x - Pos.X, z - Pos.Z).Unit; Pos = new V2(x, z); var v = Fwd * f + Fwd.Right * lat; float into = -v.Dot(n); if (into > 0) { v += n * into; f = v.Dot(Fwd); lat = v.Dot(Fwd.Right); }
        }
        bool Fits(V2 p, V2 f) { for (int k = 0; k < 4; k++) if (Walls.Push(p + f * cz[k], cr[k] + .15f, out _)) return false; return p.X > 16 && p.Z > 16 && p.X < County.Size - 16 && p.Z < County.Size - 16; }
        void Free(float dYaw)
        {
            stuckT = 0; float h = G.Floor(Pos.X, Pos.Z); for (int r = 1; r <= 9; r++) for (int k = 0; k < 12; k++) { float a = dYaw + (k + 1) / 2 * ((k & 1) == 0 ? 1 : -1) * (Mathf.PI / 6); var p = Pos + V2.Dir(a) * (r * 1.1f); if (!Fits(p, Fwd) || Mathf.Abs(G.Floor(p.X, p.Z) - h) > .5f + r * .5f) continue; escape = p; escaping = true; return; }
            Yaw += .6f; // boxed in: at least face somewhere else
        }
        V2 Ahead() { float look = 6 + Mathf.Abs(Speed) * .45f; while (pathI < path.Length - 1 && (path[pathI] - Pos).Len < look) pathI++; return path[pathI]; }

        // ---------------------------------------------------------------- what it feels like
        void Feel(float dt)
        {
            float depth = Last.MaxDepth, v = Mathf.Abs(Speed); // the blade meets something deep
            if (depth - met > .4f && v > 3.5f && biteCool <= 0 && !Reversing)
            {
                float k = Mathf.Clamp01((depth - met) * .4f) * Mathf.Clamp01(v / 9 + (Boosting ? .4f : 0)); biteCool = .5f; dip.V -= .9f * k; pitch.V += .55f * k; heave.V -= .25f * k; bladeP.V -= 60 * k; G.Eye?.Shake(.1f + .3f * k + (Boosting ? .25f * Surge : 0)); if (Boosting && depth > .8f) G.Eye?.HitStop(.035f + .06f * Mathf.Clamp01(depth / 3) * Surge);
                G.Snd?.At("thump_" + (1 + (int)(travelled * 3) % 3), BladeAt, .35f + .65f * k, 1.08f - .2f * k); G.Fx?.Burst("bite", BladeAt, k + (Boosting ? .5f : 0));
            }
            met = Mth.Damp(met, depth, depth > met ? 5 : 2.5f, dt); Bare = !Reversing && v > .5f && Last.MaxDepth < .06f && (Under == Surf.Asphalt || Under == Surf.Cobble || Under == Surf.Paving || Under == Surf.Ice);
            bool idle = v < .4f; idleT = idle ? idleT + dt : 0; float rev = Mathf.Clamp01(.12f + v / Mathf.Max(6, G.R.T.TopSpeed) * .5f + Load * .4f * throttle + throttle * .12f + (wasBoost ? Charge * .7f : 0) + Surge * .35f); Revs = Mth.Damp(Revs, rev, rev > Revs ? 5 : 2.6f, dt); if (!(Charge > .3f && wasBoost) || G.Eye == null) return; G.Eye.Shake(dt * 1.5f * Charge * .8f);
        }

        // ---------------------------------------------------------------- putting her on the ground
        static float Bumpy(Surf s) => s switch { Surf.Cobble => .012f, Surf.Gravel => .02f, Surf.Grass => .028f, Surf.Rock => .04f, Surf.Dirt => .024f, Surf.Ice => .002f, _ => .005f };
        void Pose(float dt)
        {
            if (dt > 0) posed = Time.frameCount; float yd = Yaw * Mathf.Rad2Deg, v = Mathf.Abs(Speed); var F = Fwd; var Rt = F.Right; bool snap = !placed || dt <= 0 && !placed; placed = true; float rough = Bumpy(Under) * Mathf.Clamp01(v / 4) * (G.Set.ReducedMotion ? .4f : 1); var C = G.C;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -Track : Track, sz = i < 2 ? AxleF : AxleR; var w = Pos + F * sz + Rt * sx; float y = G.Floor(w.X, w.Z), d = G.Snow.Depth(w.X, w.Z); y += Mathf.Min(d * .3f, .45f); y += (Noise.Value(w.X * 1.7f, w.Z * 1.7f, 5) - .5f) * 2 * rough; wh[i] = snap ? y : Mth.Damp(wh[i], y, 26, dt);
            }
            float fr = (wh[0] + wh[1]) * .5f, rr = (wh[2] + wh[3]) * .5f, le = (wh[0] + wh[2]) * .5f, ri = (wh[1] + wh[3]) * .5f; float by_ = Mathf.Lerp(rr, fr, -AxleR / (AxleF - AxleR)), bp = -Mathf.Atan2(fr - rr, AxleF - AxleR) * Mathf.Rad2Deg, br = Mathf.Atan2(ri - le, Track * 2) * Mathf.Rad2Deg; br = Mathf.Clamp(br, -26, 26);
            baseY = by_; baseP = bp; baseR = br; Body.SetPositionAndRotation(new Vector3(Pos.X, baseY, Pos.Z), Quaternion.Euler(baseP, yd, baseR)); if (sprung == null) return;

            // the body on its springs: follows the axles late, leans out of corners, sits back when she pulls
            float squat = wasBoost ? Charge : 0; if (snap) { heave.Set(baseY); pitch.Set(baseP); rollS.Set(baseR); bladeY.Set(0); bladeP.Set(0); bladeR.Set(0); dip.Set(0); }
            float gp = baseP - Mathf.Clamp(Accel, -14, 14) * .24f - squat * 2.6f + Load * 1.1f, gr = baseR + Mathf.Clamp(YawRate * Speed, -9, 9) * .52f; heave.Step(baseY - squat * .05f, 1.9f, .38f, dt); pitch.Step(gp, 1.55f, .34f, dt); rollS.Step(gr, 1.35f, .32f, dt);
            float hy = Mathf.Clamp(heave.X - baseY, -.14f, .16f), hp = Mathf.Clamp(pitch.X - baseP, -6, 6), hr = Mathf.Clamp(rollS.X - baseR, -6.5f, 6.5f); if (Mathf.Abs(heave.X - baseY) > .5f) heave.X = baseY + hy;
            float t = Time.time, sh = (.0022f + .005f * squat + .0018f * Revs) * (G.Set.ReducedMotion ? .3f : 1), cough = Mathf.Sin(t * 57) * .7f + Mathf.Sin(t * 41 + 1) * .5f; sprung.localPosition = new Vector3(Mathf.Sin(t * 49) * sh * .5f, hy + cough * sh, 0); sprung.localRotation = Quaternion.Euler(hp, 0, hr + cough * sh * 26);

            // wheels
            float rolled = snap ? 0 : (Pos - lastAt).Dot(F); if (Mathf.Abs(rolled) > 4) rolled = 0; lastAt = Pos; float spinRate = (wasBoost && Charge > .5f && v < 1 ? 3 * Charge : 0) + (throttle > .5f && v < 1.2f && DepthAhead > 1 ? 2 : 0); wheelSpin = Mathf.Repeat(wheelSpin + (rolled + spinRate * dt) / Wheel * Mathf.Rad2Deg, 360);
            float along = (AxleF - AxleR); for (int i = 0; i < 4; i++) { if (hub[i] == null) continue; float sx = (i & 1) == 0 ? -Track : Track, sz = i < 2 ? AxleF : AxleR, plane = -Mathf.Tan(baseP * Mathf.Deg2Rad) * sz + Mathf.Tan(baseR * Mathf.Deg2Rad) * sx; hub[i].localPosition = new Vector3(sx, Wheel + Mathf.Clamp(wh[i] - baseY - plane, -.12f, .12f), sz); hub[i].localRotation = Quaternion.Euler(0, i < 2 ? Steer * 30 * (Reversing ? -1 : 1) : 0, 0); if (roll[i] != null) roll[i].localRotation = Quaternion.Euler((i & 1) == 0 && flip[i] ? -wheelSpin : wheelSpin, 0, 0); }

            // the blade hangs off the front and feels the ground for itself
            var e = Pos + F * Edge; var hw = Rt * (BladeWidth * .4f); float ec = G.Floor(e.X, e.Z), el = G.Floor(e.X - hw.X, e.Z - hw.Z), er = G.Floor(e.X + hw.X, e.Z + hw.Z), plY = baseY - Mathf.Tan(baseP * Mathf.Deg2Rad) * Edge; bool up = Reversing || path != null && !pathBlade || G.Boot != null && G.Boot.Mode == Mode.Depot; BladeLift = up ? .5f : 0;
            float goal = Mathf.Clamp(Mathf.Max(ec, (el + er) * .5f) - plY, -.5f, .6f) + BladeLift; bladeY.Step(goal, up ? 1.6f : 5.5f, up ? .75f : .6f, dt); dip.Step(0, 4.2f, .3f, dt); bladeR.Step(Mathf.Clamp(Mathf.Atan2(er - el, BladeWidth * .8f) * Mathf.Rad2Deg - baseR, -8, 8), 4, .6f, dt); bladeP.Step(-Load * 3.5f, 4, .3f, dt);
            chatter = Mth.Damp(chatter, Bare ? Mathf.Clamp01(v / 7) : 0, 8, dt); float ch = chatter * (G.Set.ReducedMotion ? .3f : 1); float cn = (Noise.Value(travelled * 5.3f, 1, 9) - .5f) * .035f * ch + (Noise.Value(t * 17, 2, 9) - .5f) * .02f * Load; if (blade != null) { blade.localPosition = new Vector3(0, Mathf.Clamp(bladeY.X + dip.X * .12f, -.6f, 1) + cn, Edge); blade.localRotation = Quaternion.Euler(Mathf.Clamp(bladeP.X, -9, 7), 0, bladeR.X + cn * 22); } if (tilt != null) tilt.localRotation = Quaternion.Euler(0, bladeTurn, 0);
            BladeAt = new Vector3(e.X, ec, e.Z); Exhaust = sprung.TransformPoint(exhaustAt); FlameAt = sprung.TransformPoint(new Vector3(0, .5f, 3.1f));

            // the things that turn, fold and wave
            bool on = G.Boot == null || G.Boot.Mode != Mode.Depot; float work = on ? .35f + Load * .9f + v * .05f : 0; spin = Mth.Damp(spin, on && !Reversing ? work : 0, 2, dt); spinA = Mathf.Repeat(spinA + spin * 560 * dt, 360); if (auger != null) auger.localRotation = Quaternion.Euler(spinA, 0, 0); if (fan != null) fan.localRotation = Quaternion.Euler(0, 0, spinA); if (chute != null) { chuteA = Mth.Damp(chuteA, Mathf.Clamp(YawRate * -34, -40, 40), 3, dt); chute.localRotation = Quaternion.Euler(0, 180 + chuteA, 0); } if (flame != null && flame.gameObject.activeSelf != Flaming) flame.gameObject.SetActive(Flaming); if (lid != null) lid.localRotation = Quaternion.Euler(-Mathf.Clamp01(Revs * 1.3f - .1f + cough * .12f) * 62, 0, 0); if (disc != null) disc.localRotation = Quaternion.Euler(0, Mathf.Repeat(t * 420 * Mathf.Clamp01(v * .5f), 360), 0);
            beaconA = Mathf.Repeat(beaconA + dt * 250, 360); if (beacon != null) beacon.localRotation = Quaternion.Euler(0, beaconA, 0); wipe += dt * (v > .5f || Load > .1f ? 1 : .55f); float wa = Mathf.Sin(wipe * 3.6f) * .5f + .5f; wa = wa * wa * (3 - 2 * wa) * -78; if (wipL != null) wipL.localRotation = Quaternion.AngleAxis(wa, glassN); if (wipR != null) wipR.localRotation = Quaternion.AngleAxis(wa, glassN);
            bool fold = Reversing || idleT > 2.5f || !on; if (wingR != null) wingR.localRotation = Quaternion.Euler(foldR.Step(fold ? -4 : 0, 1.2f, .7f, dt) * 1.5f, 0, 0) * Quaternion.Euler(0, foldL.Step(fold ? 60 : 0, .9f, .55f, dt), 0); if (wingL != null) wingL.localRotation = Quaternion.Euler(foldR.X * 1.5f, -foldL.X, 0); if (driver != null) driver.localRotation = Quaternion.Euler(-hp * .8f, Steer * 7, -hr * 1.1f);
            if (sledge != null) { var hitch = Pos - F * 3.55f; float da = Mth.Angle(sledgeYaw, Yaw); sledgeYaw += Mathf.Sin(da) * Mathf.Max(0, Speed) * dt / 2.6f; if (Speed < -.1f || Mathf.Abs(da) > 1.3f) sledgeYaw = Yaw - Mathf.Clamp(da, -1.3f, 1.3f) * Mathf.Exp(-dt * (Speed < -.1f ? 1 : 0)); var b = hitch - V2.Dir(sledgeYaw) * 2.6f; float y0 = Mathf.Lerp(rr, fr, 0), y1 = G.Floor(b.X, b.Z) + Mathf.Min(.4f, G.Snow.Depth(b.X, b.Z) * .3f); sledge.SetPositionAndRotation(new Vector3(hitch.X, G.Floor(hitch.X, hitch.Z), hitch.Z), Quaternion.Euler(Mathf.Atan2(y1 - y0, 2.6f) * Mathf.Rad2Deg, sledgeYaw * Mathf.Rad2Deg, 0)); }
            if (fresh.Count > 0) Pop(dt); Glint();
        }
        /// <summary>The amber light that goes round and round, thrown on the snow beside her.</summary>
        void Glint()
        {
            if (G.Look == null) return; float a = G.Set.Flashes && !G.Set.ReducedMotion ? beaconA * Mathf.Deg2Rad : 0, r = G.Set.Flashes && !G.Set.ReducedMotion ? 2.1f : 0; var at = sprung.TransformPoint(new Vector3(Mathf.Sin(a) * r, beaconUp, 1.7f + Mathf.Cos(a) * r)); if (lampId < 0) lampId = G.Look.Lamp(at, 8.5f, new Color(.62f, .40f, .03f)); else { G.Look.LampMove(lampId, at); G.Look.LampLevel(lampId, Mathf.Lerp(.16f, 1, Shader.GetGlobalVector(idTime).z)); } // orange light on blue snow comes out pink: by day she only glimmers
        }
        float spinA, bladeTurn; Vector3 exhaustAt = new(-1.15f, .7f, -1.1f); readonly bool[] flip = new bool[4]; static readonly List<string> done = new();
        void Pop(float dt) { done.Clear(); foreach (var k in by.Keys) if (fresh.TryGetValue(k, out float t)) { done.Add(k); } foreach (var k in done) { float t = fresh[k] + dt * 2.2f; if (t >= 1 || !by.TryGetValue(k, out var p) || p == null) { fresh.Remove(k); if (by.TryGetValue(k, out p) && p != null) p.localScale = Vector3.one; continue; } fresh[k] = t; float s = 1 + Mathf.Sin(t * Mathf.PI * 2.5f) * (1 - t) * .35f; p.localScale = Vector3.one * Mathf.Max(.05f, Mathf.Clamp01(t * 6) * s); } }

        void Lights()
        {
            float range = Mathf.Clamp(G.R.T.LightRange > 1 ? G.R.T.LightRange : 26, 10, 120); int lv = G.R.Level("lights"); var r = sprung != null ? sprung.rotation : Body.rotation; var o = sprung != null ? sprung : Body; var d = r * Quaternion.Euler(5.5f, 0, 0) * Vector3.forward; var dl = r * Quaternion.Euler(5.5f, -3.5f, 0) * Vector3.forward; var dr = r * Quaternion.Euler(5.5f, 3.5f, 0) * Vector3.forward; float cone = Mathf.Cos((27 + lv * 4) * Mathf.Deg2Rad);
            Vector4 V(Vector3 p, float w) => new(p.x, p.y, p.z, w); beam[0] = V(o.TransformPoint(new Vector3(-.79f, 1.3f, 3.45f)), range); beam[1] = V(dl, cone); beam[2] = V(o.TransformPoint(new Vector3(.79f, 1.3f, 3.45f)), range); beam[3] = V(dr, cone);
            float flick = 1 - .06f * Mathf.Clamp01(Charge) * Mathf.PerlinNoise(Time.time * 9, 0), k = (1 + .2f * lv) * flick * Mathf.Lerp(.12f, .32f, Mathf.SmoothStep(0, 1, (Shader.GetGlobalVector(idTime).z - .2f) / .55f)); /* they are for the dark: by day they only blow the snow out */ var c = new Vector4(1.0f * k, .86f * k, .62f * k, 1); if (lv > 1) c = Vector4.Lerp(c, new Vector4(k, .95f * k, .84f * k, 1), .5f); beamCol[0] = beamCol[1] = c; Shader.SetGlobalVectorArray(idBeam, beam); Shader.SetGlobalVectorArray(idBeamCol, beamCol); var b = Body.position; Shader.SetGlobalVector(idTruck, new Vector4(b.x, b.y, b.z, Yaw));
        }

        // ---------------------------------------------------------------- what is bolted on
        /// <summary>Owned and not taken off.</summary>
        static bool Has(string id) => G.R.Level(id) > 0 && !G.R.S.Off.Contains(id);
        /// <summary>Something bolted on, by model name ("wing_r", "light_bar"...), or null. For the depot, which likes to fly it in from the wall.</summary>
        public Transform Part(string model) => by.TryGetValue(model, out var t) ? t : null;

        Transform Node(Transform m, string n) { if (m == null) return null; var t = m.Find(n); return t; }
        /// <summary>Models are drawn about their own origin; to turn a piece about its own middle it needs an axle there.</summary>
        static Transform Axle(Transform node, Vector3 at) { if (node == null) return null; var p = new GameObject(node.name + " axle").transform; p.SetParent(node.parent, false); p.localPosition = at; node.SetParent(p, false); node.localPosition = -at; return p; }
        static Bounds MeshBounds(Transform t) => t != null && t.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null ? f.sharedMesh.bounds : new Bounds();
        static Transform Middle(Transform node) => node == null ? null : Axle(node, MeshBounds(node).center);

        Transform Add(string model, Transform on, Vector3 at, bool split = false) { if (!Models.Has(model)) return null; var g = Models.Spawn(model, on, 0, split); g.transform.localPosition = at; by[model] = g.transform; return g.transform; }

        /// <summary>Builds her again from what is owned. Call after every purchase, refund, swap, thaw or load.</summary>
        public void Refit()
        {
            if (G.R == null || Body == null) return; var had = new HashSet<string>(by.Keys); bool first = by.Count == 0; by.Clear(); parts.Clear(); for (int i = Body.childCount - 1; i >= 0; i--) { var c = Body.GetChild(i).gameObject; c.SetActive(false); Destroy(c); } if (sledge != null) { Destroy(sledge.gameObject); sledge = null; }
            auger = chute = fan = beacon = wipL = wipR = driver = wingR = wingL = disc = flame = lid = null; ref var T = ref G.R.T; Transform Make(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
            sprung = Make("sprung", Body); blade = Make("blade", Body); blade.localPosition = new Vector3(0, 0, Edge); tilt = Make("tilt", blade);
            var body = Models.Spawn("truck", sprung, 0, Models.Has("truck")).transform; by["truck"] = body; bool roof = Has("lights") || Has("heater") || Has("horn");
            beacon = Middle(Node(body, "beacon")); driver = Node(body, "driver"); if (driver != null) { var b = MeshBounds(driver); driver = Axle(driver, new Vector3(b.center.x, b.min.y, b.center.z)); }
            wipL = Wiper(Node(body, "wiper_l"), -.17f); wipR = Wiper(Node(body, "wiper_r"), .72f); var cat = Node(body, "cat"); if (cat != null) cat.gameObject.SetActive(T.Cat); var snow = Node(body, "snow"); if (snow != null) snow.gameObject.SetActive(!roof); var pane = Node(body, "glass"); if (pane != null && G.Look && G.Look.Glass && pane.TryGetComponent<MeshRenderer>(out var pr)) { pr.sharedMaterial = G.Look.Glass; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            Add("mount", sprung, Vector3.zero); if (T.Brine) Add("brine_tank", sprung, Vector3.zero); if (T.Grit) disc = Middle(Node(Add("gritter_disc", sprung, Vector3.zero, true), "disc")); if (T.Flame) flame = Node(Add("flame_bar", sprung, Vector3.zero, true), "flame"); if (Has("lights")) Add("light_bar", sprung, Vector3.zero); if (T.Horn) Add("horn", sprung, Vector3.zero); if (T.Boost) { var k = Add("stack", sprung, Vector3.zero, true); lid = Node(k, "lid"); if (lid != null) { var b = MeshBounds(lid); lid = Axle(lid, new Vector3(b.center.x, b.min.y, b.min.z)); } } if (Has("heater")) Add("heater", sprung, Vector3.zero); if (T.Aerial) Add("aerial", sprung, Vector3.zero); if (T.Tow) Add("tow_hook", sprung, Vector3.zero); if (T.Probe) Add("probe", sprung, Vector3.zero); if (Has("ballast")) Add("ballast", sprung, Vector3.zero);
            exhaustAt = T.Boost && Models.Has("stack") ? new Vector3(-.93f, 3.4f, .68f) : new Vector3(-1.15f, .6f, -1.3f);
            if (T.Sledge) { sledge = Add("sledge", transform, Vector3.zero); }
            // the blade
            bladeId = string.IsNullOrEmpty(T.BladeId) ? "blade_1" : T.BladeId; if (!Models.Has(bladeId)) bladeId = Models.Has("blade_1") ? "blade_1" : bladeId; bool head = bladeId == "blower" || bladeId == "rotary"; var bl = Models.Spawn(bladeId, tilt, 0, head).transform; by[bladeId] = bl; bladeTurn = BladeAngle(T.Blade); tilt.localPosition = new Vector3(0, 0, Mathf.Abs(bladeTurn) * .0088f); /* held at a slant, its near end swings back into the push frame: the pins sit a hand further out */ BladeTall = Models.Has(bladeId) ? Mathf.Clamp(Models.Bound(bladeId).max.y, 1, 5) : 1.3f; if (bladeId == "rotary" && by.TryGetValue("probe", out var pole)) { pole.localPosition = new Vector3(0, 2.6f, .9f); } /* the pole looks over the top of it */ if (head) { auger = Middle(Node(bl, "auger")); fan = Axle(Node(bl, "fan"), new Vector3(0, 1.7f, 0)); var ch = Node(bl, "chute"); if (ch != null) chute = Axle(ch, new Vector3(0, 1.245f, -.02f)); }
            if (T.WingR) wingR = Wing("wing_r", 1); if (T.WingL) wingL = Wing("wing_l", -1);
            for (int i = 0; i < 4; i++)
            {
                hub[i] = Make("hub" + i, Body); roll[i] = Make("roll", hub[i]); string m = i >= 2 && Models.Has("wheel_rear") ? "wheel_rear" : "wheel"; bool left = (i & 1) == 0; var w = Models.Spawn(m, roll[i]).transform; flip[i] = false; w.localRotation = Quaternion.Euler(0, left ? 180 : 0, 0); hub[i].localPosition = new Vector3(left ? -Track : Track, Wheel, i < 2 ? AxleF : AxleR);
                if (T.Chains && i >= 2 && Models.Has("chains")) { var c = Models.Spawn(m == "wheel_rear" && Models.Has("chains_rear") ? "chains_rear" : "chains", roll[i]).transform; c.localRotation = w.localRotation; by["chains"] = c; }
            }
            if (!first) foreach (var k in by.Keys) if (!had.Contains(k) && k != "chains") fresh[k] = 0; placed = false; if (G.C != null && Pos.X > 0) Pose(0);
        }
        static float BladeAngle(in Blade b) { if (b.Vee) return 0; float a = Mathf.Abs(b.Angle); if (a < 1.3f) a *= Mathf.Rad2Deg; a = Mathf.Min(a, 32); return b.Cast switch { Cast.Right => a, Cast.Left => -a, _ => 0 }; }
        /// <summary>A wing on its hinge. Whichever of the two models reaches out to this side is the right one.</summary>
        Transform Wing(string n, float side) { string m = n, o = n == "wing_r" ? "wing_l" : "wing_r"; if (Models.Has(o) && (!Models.Has(m) || Models.Bound(m).center.x * side < 0)) m = o; if (!Models.Has(m)) return null; var t = Models.Spawn(m, sprung).transform; t.localPosition = new Vector3(side * 1.32f, .02f, 2.9f); by[n] = t; return t; }
        /// <summary>A wiper swings about its spindle, in the plane of the glass (which leans back by a quarter turn's third).</summary>
        static Transform Wiper(Transform t, float x) { if (t == null) return null; var b = MeshBounds(t); return Axle(t, new Vector3(x, 1.812f, b.max.z - .03f)); }
        static readonly Vector3 glassN = new(0, .44f, .9f);
    }
}
