using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TenFoot
{
    /// <summary>The camera: behind her and above, looking over the blade at what is about to be uncovered. Position and heading are smoothed apart, so she swings out in front of it and it comes round after.</summary>
    public class Eye : MonoBehaviour
    {
        public Camera Cam;
        /// <summary>How fast time goes: 1, or nearly 0 for the few frames in which something heavy lands. Boot multiplies dt by it.</summary>
        public float TimeK = 1;
        /// <summary>The way "forwards" on the stick goes, in radians like V2.Yaw.</summary>
        public float Heading;
        /// <summary>1 on the title shot, 0 behind the truck.</summary>
        public float TitleK = 1;
        /// <summary>A set piece has the camera.</summary>
        public bool Held => holding || holdK > .001f;
        /// <summary>For tools/shot and the graphics lab: when set, the camera simply is there. Yaw and pitch in degrees (pitch down is positive, as in Unity), fov 0 keeps 52.</summary>
        public struct Shot { public Vector3 At; public float Yaw, Pitch, Fov; public Shot(Vector3 at, float yaw, float pitch, float fov = 0) { At = at; Yaw = yaw; Pitch = pitch; Fov = fov; } }
        public static Shot? Pose;
        /// <summary>Title shot, relative to the truck: degrees round from behind, metres away, degrees up. Acts or the UI may change it.</summary>
        public static Vector3 TitlePose = new(148, 9.6f, 11);

        Vector3 piv, pivV; float yaw, yawV, dist = 15, elev = 33, orbYaw, orbPitch, orbT = 9, near = 1, lift, fov = 52, fovKick, trauma, stop, kick, slow; bool ready, holding; float holdK, holdDur = 1, holdT; Vector3 hAt, hLook, fAt; Quaternion fRot = Quaternion.identity; float hFov, fFov; int holdFrame = -9; float driftT, seed, side; Vector3 nudge;

        void Awake() { Make(); }
        void Make()
        {
            if (Cam != null) return; Cam = gameObject.AddComponent<Camera>(); gameObject.tag = "MainCamera"; Cam.nearClipPlane = .2f; Cam.farClipPlane = 1800; Cam.fieldOfView = 52; Cam.allowHDR = true; Cam.clearFlags = CameraClearFlags.Skybox; Cam.depth = 0;
            var u = Cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.renderShadows = true; if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }
        public void Init() { Make(); Snap(); }

        /// <summary>Trauma, 0..1: .15 a bump, .35 a good hit, .8 a mountain. Adds up, never past 1.</summary>
        public void Shake(float t) { if (t > 0) trauma = Mathf.Min(1, trauma + t); }
        /// <summary>Time all but stops for this long (real seconds, at most an eighth).</summary>
        public void HitStop(float seconds) { if (!G.Set.ReducedMotion) stop = Mathf.Max(stop, Mathf.Min(seconds, .125f)); }
        /// <summary>A shove from behind when the run-up lets go: the view widens and falls back for a moment.</summary>
        public void Kick(float power) { if (!G.Set.ReducedMotion) kick = Mathf.Max(kick, Mathf.Clamp01(power)); }
        /// <summary>Take the camera for a set piece: go to a place looking at a point, over so many seconds (0 cuts). Call it once, or every frame with a moving place. Stays until Release.</summary>
        public void Hold(Vector3 at, Vector3 look, float fovTo, float seconds)
        {
            bool follow = holding && Time.frameCount - holdFrame <= 1; holdFrame = Time.frameCount; hAt = at; hLook = look; hFov = fovTo > 1 ? fovTo : 52; if (follow) return;
            fAt = transform.position; fRot = transform.rotation; fFov = Cam.fieldOfView; holding = true; holdDur = Mathf.Max(0, seconds); holdT = 0; if (holdDur <= 0) { holdT = 1; holdK = 1; }
        }
        /// <summary>Give it back, over so many seconds.</summary>
        public void Release(float seconds = 1) { if (!holding) return; holding = false; fAt = transform.position; fRot = transform.rotation; fFov = Cam.fieldOfView; holdDur = Mathf.Max(0, seconds); holdT = 0; holdK = holdDur <= 0 ? 0 : 1; }
        /// <summary>Straight to where it belongs, no gliding: after a load or a jump.</summary>
        public void Snap() { ready = false; nudge = Vector3.zero; side = -14; orbYaw = orbPitch = 0; near = 1; lift = 0; trauma = kick = 0; TitleK = G.Boot != null && G.Boot.Mode == Mode.Title ? 1 : 0; Step(1 / 60f); }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }
        static float D(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);

        public void Step(float dt)
        {
            if (Cam == null) Make(); var tr = G.Truck; if (tr == null || G.C == null) return; float ud = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Clamp(Time.unscaledDeltaTime, 0, .05f); if (dt < 0 || float.IsNaN(dt)) dt = 0; dt = Mathf.Min(dt, .05f); bool calm = G.Set.ReducedMotion;
            // heavy things landing
            if (stop > 0) { stop -= ud; TimeK = .04f; } else TimeK = Mathf.MoveTowards(TimeK, 1, ud * 9);
            if (Pose is Shot s) { transform.SetPositionAndRotation(s.At, Quaternion.Euler(s.Pitch, s.Yaw, 0)); Cam.fieldOfView = s.Fov > 1 ? s.Fov : 52; Heading = tr.Yaw; return; }

            bool title = G.Boot != null && G.Boot.Mode == Mode.Title; TitleK = Mathf.MoveTowards(TitleK, title ? 1 : 0, ud / (title ? .01f : 2.1f)); float tk = Ease(TitleK); driftT += calm ? 0 : ud;
            float v = tr.Speed, av = Mathf.Abs(v), fast = Mathf.Clamp01(av / 17f), deep = Mathf.Clamp01(tr.Load), wide = Mathf.Clamp(tr.BladeWidth - 3, 0, 3.5f); float aspect = Mathf.Clamp(Cam.aspect, .35f, 3.6f), tallK = Mathf.Clamp01((1.15f - aspect) / .65f);
            // where she is, heard about a moment late
            var p = tr.Body != null ? tr.Body.position : G.At(tr.Pos); var f = V2.Dir(tr.Yaw); if (!ready || (p - piv).sqrMagnitude > 1600) { ready = true; piv = p; pivV = Vector3.zero; yaw = tr.Yaw; yawV = 0; slow = 0; near = 1; }
            // position: a spring that keeps up with a steady speed, so it only gives when the speed changes
            var vel = new Vector3(tr.Vel.X, 0, tr.Vel.Z); if (dt > 0) { var e = piv - p; float w = 7.5f; var lag = Vector3.ClampMagnitude(vel * .06f, 1); e += lag; e *= Mathf.Exp(-w * dt); piv = new Vector3(p.x - lag.x + e.x, Mathf.Lerp(piv.y, p.y, D(5, dt)), p.z - lag.z + e.z); }
            // heading: critically damped, lazier when she is barely moving
            float turn = Mth.Angle(yaw, tr.Yaw); if (dt > 0) { float w = Mathf.Lerp(2.3f, 4.1f, Mathf.Clamp01(av / 7)); yawV += (turn * w * w - 2 * w * yawV) * dt; yawV = Mathf.Clamp(yawV, -4, 4); yaw += yawV * dt; if (yaw > Mathf.PI) yaw -= 2 * Mathf.PI; if (yaw < -Mathf.PI) yaw += 2 * Mathf.PI; }
            // the player looks about
            var lk = G.Inp != null ? G.Inp.Look : Vector2.zero; if (lk.sqrMagnitude > 1e-5f && !title) { orbYaw = Mathf.Repeat(orbYaw + lk.x + 180, 360) - 180; orbPitch = Mathf.Clamp(orbPitch - lk.y, -24, 42); orbT = 0; } else orbT += ud;
            if (orbT > (av > 1.5f ? 1.3f : 6)) { float k = D(av > 1.5f ? 1.9f : .8f, dt); orbYaw -= orbYaw * k; orbPitch -= orbPitch * k; }
            // how far and how high
            slow = Mathf.Lerp(slow, Mathf.Clamp01(deep * .8f + (1 - Mathf.Clamp01(av / 5)) * .45f), D(1.3f, dt)); float hi = Mathf.Clamp(tr.BladeTall - 1.7f, 0, 2.6f), back = 12.8f + fast * 2.2f + wide * .75f + hi * .6f - slow * .9f, up = 8.6f + fast * .8f + wide * .55f + hi * 1.2f - slow * .4f; back += tallK * .6f; up += tallK * 5.5f; back += kick * 1.6f;
            float wantD = Mathf.Sqrt(back * back + up * up), wantE = Mathf.Atan2(up, back) * Mathf.Rad2Deg; dist = Mathf.Lerp(dist, wantD, D(2.4f, dt)); elev = Mathf.Lerp(elev, wantE, D(2.4f, dt)); kick = Mathf.MoveTowards(kick, 0, dt * 1.5f);
            // a little to the side the snow is not thrown to: the bank grows in the picture, and the clean strip runs out of the corner of it
            var bl = G.R.T.Blade; float wantS = -14 * (bl.Cast == Cast.Left ? -1 : 1) * (1 - tallK * .45f); side = Mathf.Lerp(side, wantS, D(1.1f, dt));
            float ye = yaw * Mathf.Rad2Deg + orbYaw, el = Mathf.Clamp(elev + orbPitch, 6, 76), di = dist, aheadM = 5 + fast * 2.5f - tallK * .8f; ye += side;
            // the title: round the front, low, drifting
            float sway = Mathf.Sin(driftT * .09f) * 13, tYaw = tr.Yaw * Mathf.Rad2Deg + TitlePose.x + sway; float dy = Mathf.DeltaAngle(ye, tYaw); if (dy < 0) dy += 360; ye += dy * tk; el = Mathf.Lerp(el, TitlePose.z + Mathf.Sin(driftT * .13f + 1) * 1.5f + tallK * 6, tk); di = Mathf.Lerp(di, TitlePose.y * (1 + tallK * .55f), tk); aheadM = Mathf.Lerp(aheadM, 1.2f, tk);
            Heading = (yaw + orbYaw * Mathf.Deg2Rad); if (tk > .02f) Heading = Mathf.LerpAngle(Heading * Mathf.Rad2Deg, tr.Yaw * Mathf.Rad2Deg, Mathf.Clamp01(tk * 4)) * Mathf.Deg2Rad;

            // stand there, and look over the blade
            float yr = ye * Mathf.Deg2Rad, er = el * Mathf.Deg2Rad; var dir = new Vector3(-Mathf.Sin(yr) * Mathf.Cos(er), Mathf.Sin(er), -Mathf.Cos(yr) * Mathf.Cos(er)); var hub = piv + Vector3.up * Mathf.Lerp(.3f, 1.1f, tk);
            float clear = Clear(hub, dir, di); near = clear < near ? Mathf.Lerp(near, clear, D(10, ud)) : Mathf.Lerp(near, clear, D(1.3f, ud)); float r = di; // a wall behind her: do not creep up on her, climb. As far out as there is room, and the rest of the way up
            if (near < .99f) { float room = di * Mathf.Cos(er) * near; er = Mathf.Max(er, Mathf.Min(Mathf.Acos(Mathf.Clamp01(room / di)), 79 * Mathf.Deg2Rad)); r = Mathf.Clamp(room / Mathf.Cos(er), Mathf.Min(9, di), di); dir = new Vector3(-Mathf.Sin(yr) * Mathf.Cos(er), Mathf.Sin(er), -Mathf.Cos(yr) * Mathf.Cos(er)); }
            var at = hub + dir * r; var shy = tk > .5f ? default : Walls.Shy(new V2(at.x, at.z), 2.4f); nudge = Vector3.Lerp(nudge, new Vector3(shy.X, 0, shy.Z), D(3.5f, ud)); at += nudge * (1 - tk); float need = Lift(hub, at); lift = need > lift ? Mathf.Lerp(lift, need, D(9, ud)) : Mathf.Lerp(lift, need, D(1.8f, ud)); at.y += lift; float floor = Top(at.x, at.z) + .7f; if (at.y < floor) at.y = floor;
            float ahead = Mathf.Cos(orbYaw * Mathf.Deg2Rad) * aheadM; var look = piv + new Vector3(f.X, 0, f.Z) * 0 + Quaternion.Euler(0, ye * (1 - tk) + tr.Yaw * Mathf.Rad2Deg * tk, 0) * Vector3.forward * Mathf.Lerp(Mathf.Max(ahead, 1.5f), aheadM, tk) + Vector3.up * Mathf.Lerp(.7f, 1.75f, tk);
            var rot = Quaternion.LookRotation((look - at).sqrMagnitude > .01f ? look - at : Vector3.forward);

            // width of view
            fovKick = Mathf.Lerp(fovKick, calm ? 0 : kick * 7, D(9, dt)); float wantF = Mathf.Lerp(52, 59, fast * fast) + tallK * 11; wantF = Mathf.Lerp(wantF, 40 + tallK * 12, tk); fov = Mathf.Lerp(fov, wantF, D(3, dt)); float fv = Mathf.Clamp(fov + fovKick, 20, 80);
            // set pieces
            if (holding || holdK > 0)
            {
                holdT = holdDur <= 0 ? 1 : Mathf.Min(1, holdT + ud / holdDur); float e = Ease(holdT); if (holding) { holdK = Mathf.Max(holdK, .01f); at = Vector3.Lerp(fAt, hAt, e); rot = Quaternion.Slerp(fRot, Quaternion.LookRotation((hLook - hAt).sqrMagnitude > .001f ? hLook - hAt : Vector3.forward), e); fv = Mathf.Lerp(fFov, hFov, e); if (e >= 1) holdK = 1; }
                else { at = Vector3.Lerp(fAt, at, e); rot = Quaternion.Slerp(fRot, rot, e); fv = Mathf.Lerp(fFov, fv, e); if (holdT >= 1) holdK = 0; }
            }
            // shaking: noise, squared, always coming back to where it was
            trauma = Mathf.MoveTowards(trauma, 0, ud * (1.1f + trauma)); float sh = calm ? 0 : trauma * trauma * Mathf.Clamp(G.Set.Shake, 0, 1.5f); if (sh > .0005f) { seed += ud * 21; float N(float o) => Mathf.PerlinNoise(seed, o) * 2 - 1; at += rot * new Vector3(N(1.3f), N(7.1f), 0) * (sh * .32f); rot *= Quaternion.Euler(N(13.7f) * sh * 1.9f, N(19.3f) * sh * 1.9f, N(29.9f) * sh * 1.4f); }
            if (float.IsNaN(at.x + at.y + at.z)) { ready = false; return; } transform.SetPositionAndRotation(at, rot); Cam.fieldOfView = fv;
        }

        static float Top(float x, float z) => G.Top(Mathf.Clamp(x, 1, County.Size - 1), Mathf.Clamp(z, 1, County.Size - 1));
        /// <summary>How much higher the camera has to stand so that no ground or snow is between it and her.</summary>
        static float Lift(Vector3 hub, Vector3 at) { float need = 0; for (int i = 3; i <= 10; i++) { float t = i / 10f; var q = Vector3.Lerp(hub, at, t); float over = Top(q.x, q.z) + (i == 10 ? 1.3f : .45f) - q.y; if (over > 0) need = Mathf.Max(need, over / t); } return Mathf.Min(need, 14); }
        /// <summary>How much of the way back is free of walls, 0..1. Trees and posts do not count: one of those in the picture for a moment is better than a camera that jumps.</summary>
        static float Clear(Vector3 hub, Vector3 dir, float far) { var a = new V2(hub.x, hub.z); var d = new V2(dir.x, dir.z) * far; float t = Walls.Ray(a, a + d, .7f, 5); float len = d.Len; return t >= 1 || len < .1f ? 1 : Mathf.Clamp((t * len - .5f) / len, .1f, 1); }
    }
}
