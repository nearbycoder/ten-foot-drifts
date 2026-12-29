using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>
    /// Everybody and everything that moves by itself: people (LifeFolk), cars, trams, the bus, the train and the hired drivers (LifeCars), animals (LifeBeasts),
    /// and the small soft things round them: breath, snow puffs, light on the road, butterflies (LifeSprites). Nothing here is an object in the scene; it is all drawn in batches.
    /// </summary>
    public sealed partial class Life : MonoBehaviour
    {
        // ---------------------------------------------------------------- batches
        /// <summary>One mesh, drawn many times. Near ones throw shadows, far ones do not.</summary>
        internal sealed class Part { public Mesh Mesh; public Matrix4x4[] Near = new Matrix4x4[8], Far = new Matrix4x4[8]; public int N, F; /// <summary>Asks the place whether it lies under snow (caps of snow). Everything else moves, and what moves does not get snowed in.</summary>
            public bool Frosty; public Vector4[] NT, FT; }
        readonly Dictionary<(string, string, uint), Part> byName = new(); readonly List<Part> parts = new();
        /// <summary>Null when that model or node has not been made.</summary>
        internal Part PartOf(string model, string node = null, uint paint = 0)
        {
            var key = (model, node, paint); if (byName.TryGetValue(key, out var p)) return p; p = null;
            if (Models.Has(model, node)) { var m = Models.Get(model, node, paint); if (m && m.vertexCount > 0) { p = new Part { Mesh = m }; parts.Add(p); } }
            if (p != null && node == "snow") p.Frosty = true; byName[key] = p; return p;
        }
        internal Part PartOf(Mesh m) { var p = new Part { Mesh = m }; parts.Add(p); return p; }
        internal static void Put(Part p, in Matrix4x4 m, bool near)
        {
            if (p == null) return; if (near) { if (p.N == p.Near.Length) Array.Resize(ref p.Near, p.N * 2); p.Near[p.N++] = m; } else { if (p.F == p.Far.Length) Array.Resize(ref p.Far, p.F * 2); p.Far[p.F++] = m; }
        }
        /// <summary>The same with a colour laid over it.</summary>
        static void Put(Part p, in Matrix4x4 m, bool near, in Vector4 tint)
        {
            if (p == null) return; Put(p, m, near); if (near) { if (p.NT == null || p.NT.Length < p.Near.Length) Array.Resize(ref p.NT, p.Near.Length); p.NT[p.N - 1] = tint; } else { if (p.FT == null || p.FT.Length < p.Far.Length) Array.Resize(ref p.FT, p.Far.Length); p.FT[p.F - 1] = tint; }
        }
        const int Lot = 250; static readonly int StateId = Shader.PropertyToID("_State"), TintId = Shader.PropertyToID("_Tint"); MaterialPropertyBlock dry, frost, dyed; readonly Vector4[] dyes = new Vector4[Lot];
        void Blocks()
        {
            var one = new Vector4[Lot]; Array.Fill(one, Vector4.one); var s = new Vector4[Lot]; Array.Fill(s, new Vector4(1, 1, 0, 0)); dry = new(); dry.SetVectorArray(TintId, one); dry.SetVectorArray(StateId, s); dyed = new(); dyed.SetVectorArray(TintId, one); dyed.SetVectorArray(StateId, s); Array.Fill(s, new Vector4(0, -1, 0, 0)); frost = new(); frost.SetVectorArray(TintId, one); frost.SetVectorArray(StateId, s);
        }
        void Draw(ref RenderParams rp, Part p, Matrix4x4[] m, Vector4[] t, int n, bool inst)
        {
            rp.matProps = t != null ? dyed : p.Frosty ? frost : dry; if (inst) { for (int k = 0; k < n; k += Lot) { int c = Mathf.Min(Lot, n - k); if (t != null) { Array.Copy(t, k, dyes, 0, c); dyed.SetVectorArray(TintId, dyes); } Graphics.RenderMeshInstanced(rp, p.Mesh, 0, m, c, k); } return; }
            var b = rp.matProps; for (int k = 0; k < n; k++) { single ??= new(); single.SetVector(TintId, t != null ? t[k] : Vector4.one); single.SetVector(StateId, p.Frosty ? new Vector4(0, -1, 0, 0) : new Vector4(1, 1, 0, 0)); rp.matProps = single; Graphics.RenderMesh(rp, p.Mesh, 0, m[k]); }
        }
        MaterialPropertyBlock single;
        void Flush()
        {
            if (dry == null) Blocks();
            var mat = G.Look ? G.Look.World : null; if (!mat) { for (int i = 0; i < parts.Count; i++) parts[i].N = parts[i].F = 0; return; }
            bool inst = SystemInfo.supportsInstancing; if (inst && !mat.enableInstancing) mat.enableInstancing = true;
            var rp = new RenderParams(mat) { receiveShadows = true, worldBounds = new Bounds(new Vector3(eye.x, eye.y, eye.z), new Vector3(700, 400, 700)), lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera };
            var near = rp; near.shadowCastingMode = tier == 0 ? ShadowCastingMode.Off : ShadowCastingMode.On; rp.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i]; if (p.N + p.F == 0) continue; if (!p.Mesh) { p.N = p.F = 0; continue; }
                if (p.N > 0) Draw(ref near, p, p.Near, p.NT, p.N, inst); if (p.F > 0) Draw(ref rp, p, p.Far, p.FT, p.F, inst);
                p.N = p.F = 0;
            }
        }

        // ---------------------------------------------------------------- where everybody can stand
        /// <summary>Things nobody can walk through, one byte per metre: 1 solid, 2 road.</summary>
        byte[] block; const int S = County.Size;
        void Obstacles()
        {
            block = new byte[S * S]; var c = G.C; if (c.RoadAcross != null && c.RoadHalf != null) for (int i = 0; i < block.Length; i++) if (Mathf.Abs(c.RoadAcross[i]) < c.RoadHalf[i] - .3f) block[i] = 2;
            if (c.Solids != null) foreach (var s in c.Solids) Box(s.Pos, s.HX, s.HZ, s.Yaw); if (c.Props != null) foreach (var p in c.Props) if (p.Blocks > .2f) Box(p.Pos, p.Blocks, p.Blocks, 0);
        }
        void Box(V2 at, float hx, float hz, float yaw)
        {
            float r = Mathf.Sqrt(hx * hx + hz * hz) + 1; V2 f = V2.Dir(yaw), t = f.Right; int x0 = Mathf.Max(0, (int)(at.X - r)), x1 = Mathf.Min(S - 1, (int)(at.X + r)), z0 = Mathf.Max(0, (int)(at.Z - r)), z1 = Mathf.Min(S - 1, (int)(at.Z + r));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { var d = new V2(x + .5f - at.X, z + .5f - at.Z); if (Mathf.Abs(d.Dot(t)) < hx + .45f && Mathf.Abs(d.Dot(f)) < hz + .45f) block[z * S + x] = 1; }
        }
        internal int BlockAt(V2 p) { int x = (int)p.X, z = (int)p.Z; return x < 1 || z < 1 || x >= S - 1 || z >= S - 1 || Wet(p) ? 1 : block[z * S + x]; }
        /// <summary>Open water: the lake after its thaw, away from the floes the huts stand on.</summary>
        internal bool Wet(V2 p)
        {
            if (Water.LakeOpen < .3f || G.C.SurfaceAt(p.X, p.Z) != Surf.Ice) return false;
            for (int i = 0; i < G.C.Sites.Length; i++) { var t = G.C.Sites[i]; if ((t.Pos - p).Len2 < 36 && G.C.SurfaceAt(t.Pos.X, t.Pos.Z) == Surf.Ice) return false; } return true;
        }
        /// <summary>Feet: on the road, or on top of the snow, a little way in.</summary>
        internal static float FeetY(V2 p) { float d = G.Snow.Depth(p.X, p.Z); return G.Floor(p.X, p.Z) + Mathf.Max(d * .15f, d - .2f); }
        internal static bool Thawed(V2 p) { var t = G.R.S.Thawed; int r = (int)G.C.RegionOf(p.X, p.Z); return r >= 0 && r < t.Length && t[r]; }

        // ---------------------------------------------------------------- the frame
        internal int tier = 2, maxFolk = 120, maxCars = 60; internal float farFolk = 130, farCars = 190, shadowFar = 48; internal Vector3 eye, eyeDir; internal float clock, night; internal V2 truck, truckDir, truckRight; internal float truckSpeed, bladeHalf = 1.7f;
        readonly Plane[] planes = new Plane[6]; bool ready, haveView; uint rng = 0x9E3779B9; Camera cam;
        internal float Rnd() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; } internal float Rnd(float a, float b) => a + (b - a) * Rnd();
        internal bool InView(Vector3 p, float r) { if (!haveView) return true; for (int i = 0; i < 6; i++) if (planes[i].GetDistanceToPoint(p) < -r) return false; return true; }
        internal bool InView(V2 p, float r) => InView(new Vector3(p.X, G.Floor(p.X, p.Z) + 1, p.Z), r);
        internal float EyeDist(V2 p) { float x = p.X - eye.x, z = p.Z - eye.z; return Mathf.Sqrt(x * x + z * z); }
        internal float TruckDist(V2 p) => (p - truck).Len;
        internal void Sound(string name, V2 at, float volume = 1, float pitch = 1, float range = 60)
        {
            if (hush > 0 || TruckDist(at) > range || G.Boot.Mode == Mode.Depot || G.Boot.Mode == Mode.Map) return; hush = .16f; if (G.Snd) G.Snd.At(name, G.At(at, 1.2f), volume, pitch);
        }
        float hush;

        public void Init()
        {
            try { Tier(); Obstacles(); InitFolk(); InitCars(); InitBeasts(); InitSprites(); G.On += Heard; ready = true; Rebuild(); }
            catch (Exception e) { Debug.LogException(e); ready = false; }
        }
        void OnDestroy() { G.On -= Heard; CloseSprites(); }
        void Tier()
        {
            tier = G.Look ? G.Look.Tier : 2; bool phone = Application.isMobilePlatform; maxFolk = phone || tier <= 0 ? 40 : tier == 1 ? 72 : 120; maxCars = phone || tier <= 0 ? 20 : tier == 1 ? 36 : 60;
            farFolk = tier <= 0 ? 75 : tier == 1 ? 100 : 140; farCars = tier <= 0 ? 120 : tier == 1 ? 160 : 230; shadowFar = tier <= 1 ? 26 : 52;
        }
        /// <summary>
        /// After a load, or when something has changed. When much has (or the lorry is suddenly somewhere else) everybody is put where the county now says they are;
        /// when it was one road or one house, nobody disappears: whoever is on their way out of the door carries on.
        /// </summary>
        public void Rebuild()
        {
            if (!ready) return; try { See(); int now = Openness(); bool all = known < 0 || Mathf.Abs(now - known) > 5 || (truck - stood).Len > 60; known = now; stood = truck; if (all) { RebuildCars(); RebuildFolk(); RebuildBeasts(); } else { OpenList(); Plan(); hideT = 0; } } catch (Exception e) { Debug.LogException(e); }
        }
        int known = -1; V2 stood;
        static int Openness() { int n = 0; var s = G.R.S; if (s.SegOpen != null) foreach (bool b in s.SegOpen) if (b) n++; if (s.SiteOpen != null) foreach (bool b in s.SiteOpen) if (b) n++; foreach (bool b in s.Thawed) if (b) n++; return n; }
        void See()
        {
            truck = G.Truck ? G.Truck.Pos : G.C.Start; float yaw = G.Truck ? G.Truck.Yaw : G.C.StartYaw; truckDir = V2.Dir(yaw); truckRight = truckDir.Right; truckSpeed = G.Truck ? G.Truck.Speed : 0; bladeHalf = Mathf.Max(1.5f, G.R.T.Blade.Width * .5f) + .55f; if (G.R.T.WingR || G.R.T.WingL) bladeHalf += 1.1f;
            cam = G.Eye && G.Eye.Cam ? G.Eye.Cam : Camera.main; haveView = cam; if (haveView) { GeometryUtility.CalculateFrustumPlanes(cam, planes); eye = cam.transform.position; eyeDir = cam.transform.forward; } else { eye = G.At(truck, 20); eyeDir = Vector3.down; }
            night = Shader.GetGlobalVector(TimeId).z;
        }
        static readonly int TimeId = Shader.PropertyToID("_TF_Time");
        int failures;
        public void Step(float dt)
        {
            if (!ready || failures > 20) return;
            try
            {
                dt = Mathf.Clamp(dt, 0, .05f); clock += dt; hush -= dt; if (G.Look && G.Look.Tier != tier) Tier(); See(); if ((truck - stood).Len > 45) { known = -1; Rebuild(); } stood = truck; bool honk = G.Inp && G.Inp.Horn && G.Playing; if (honk && !honked) Honk(); honked = honk;
                StepCars(dt); StepFolk(dt); StepBeasts(dt); StepSprites(dt); Flush();
            }
            catch (Exception e) { if (failures++ < 3) Debug.LogException(e); for (int i = 0; i < parts.Count; i++) parts[i].N = parts[i].F = 0; }
        }
        bool honked; internal float honkAt = -99;
        void Honk() { honkAt = clock; HonkFolk(); HonkBeasts(); }
        void Heard(GameEvent e)
        {
            if (!ready) return;
            try
            {
                switch (e.Kind)
                {
                    case Ev.SegmentOpen: OpenedRoad(e.A); break;
                    case Ev.SiteOpen: OpenedSite(e.A); break;
                    case Ev.ThawStart: ThawFolk(e.A); break;
                    case Ev.ThawDone: Plan(); ThawBeasts(e.A); break;
                    case Ev.Avalanche: honkAt = clock; Scare(); break;
                    case Ev.Bought: Plan(); break;
                }
            }
            catch (Exception x) { if (failures++ < 3) Debug.LogException(x); }
        }

        // ---------------------------------------------------------------- small maths
        internal static Matrix4x4 At(Vector3 p, float yaw, float scale = 1) => Matrix4x4.TRS(p, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0), new Vector3(scale, scale, scale));
        /// <summary>Turned about a joint that stays where it is.</summary>
        internal static Matrix4x4 About(in Matrix4x4 parent, Vector3 joint, Quaternion q) => parent * Matrix4x4.TRS(joint - q * joint, q, Vector3.one);
        internal static V2 Left(V2 d) => new(-d.Z, d.X);
        internal static float Hash(int a, int b = 0) => Noise.Hash(a, b, 977);
    }
}
