using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>
    /// Everything loose in the air. The bow wave (FxBow), a pool of soft lit puffs (FxPool), tumbling lumps (FxClods) and the weather (Flakes.shader).
    /// Others call Burst, Smoke / Embers / Steam (standing sources, by id), SweepSegment, Avalanche and Breath.
    /// </summary>
    public partial class Fx : MonoBehaviour
    {
        FxPool air; FxClods clods; FxBow bow; Material mAir, mFlakes, mClod; GameObject flakes; Mesh mFlakeMesh; Texture2D noise; Transform root; int tier = -1, drifters; Vector4 drift; Vector3 wind, eye, ahead; float now, step; bool ok; static readonly int idDrift = Shader.PropertyToID("_FxDrift"), idNoise = Shader.PropertyToID("_FxNoise"), idWind = Shader.PropertyToID("_TF_Wind"), idTime = Shader.PropertyToID("_TF_Time");
        static readonly int[] Caps = { 520, 1100, 2400, 4200 }, Lumps = { 40, 90, 220, 400 }, Falling = { 2600, 6000, 12000, 20000 };
        /// <summary>What there is to see, for the performance page.</summary>
        public int Motes => air?.N ?? 0; public int Clods => clods?.Count ?? 0;
        /// <summary>How big the wave is right now, 0..1, and how high its crest stands in metres (for sound and camera).</summary>
        public float Wave => bow?.Much ?? 0; public float WaveHeight => bow == null ? 0 : bow.Crest(bow.Side) * bow.Much;

        public void Init()
        {
            try
            {
                root = new GameObject("Air").transform; root.SetParent(transform, false); root.SetPositionAndRotation(Vector3.zero, Quaternion.identity); noise = MakeNoise(); Shader.SetGlobalTexture(idNoise, noise);
                Shader s0 = Resources.Load<Shader>("Shaders/Fx"), s1 = Resources.Load<Shader>("Shaders/Bow"), s2 = Resources.Load<Shader>("Shaders/Flakes"), s3 = Resources.Load<Shader>("Shaders/FxClod"); if (s0 == null || s1 == null || s2 == null || s3 == null) { Debug.LogWarning("fx: a shader is missing"); return; }
                bowShader = s1; mAir = new Material(s0); mFlakes = new Material(s2); mClod = new Material(s3) { enableInstancing = true }; int t = Tier; air = new FxPool(root, mAir, Caps[t]); clods = new FxClods(mClod, air, Lumps[t]); bow = new FxBow(root, s1, FxBow.Grid(t < 1 ? 24 : 40, t < 1 ? 14 : 26, t < 1 ? 20 : 32), t < 1 ? 1 : t < 3 ? 2 : 3, t > 0); ok = true; Fit(); G.On += Heard;
            }
            catch (Exception e) { Debug.LogException(e); ok = false; }
        }
        void OnDestroy() { G.On -= Heard; }
        int Tier => G.Look != null ? Mathf.Clamp(G.Look.Tier, 0, 3) : 2;
        void Fit()
        {
            int t = Tier; if (t == tier) return; tier = t; air.Resize(Caps[t]); clods.Resize(Lumps[t]); bow.Shells(t < 1 ? 1 : t < 3 ? 2 : 3); if (mFlakeMesh != null) Destroy(mFlakeMesh); mFlakeMesh = Weather(Falling[t]);
            if (flakes == null) { flakes = new GameObject("Weather"); flakes.transform.SetParent(root, false); flakes.AddComponent<MeshFilter>(); var r = flakes.AddComponent<MeshRenderer>(); r.sharedMaterial = mFlakes; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
            flakes.GetComponent<MeshFilter>().sharedMesh = mFlakeMesh;
        }

        // ---------------------------------------------------------------- things made here
        /// <summary>Soft lumps (R), little balls of two sizes (G) and which way the soft lumps lean (BA). Tiles.</summary>
        static Texture2D MakeNoise()
        {
            const int N = 128; var a = new float[N * N]; var b = new float[N * N]; float F(float t) => t * t * t * (t * (t * 6 - 15) + 10); float lo = 9, hi = -9, lo2 = 9, hi2 = -9;
            float Slope(int cx, int cy, int c, int seed, float x, float y) { float h = Noise.Hash(cx % c, cy % c, seed) * 6.2832f; return Mathf.Cos(h) * x + Mathf.Sin(h) * y; }
            float Perlin(int x, int y, int c, int seed) { float u = (x + .5f) * c / N, v = (y + .5f) * c / N; int i = (int)u, j = (int)v; float fx = u - i, fy = v - j, w = F(fx); return Mathf.Lerp(Mathf.Lerp(Slope(i, j, c, seed, fx, fy), Slope(i + 1, j, c, seed, fx - 1, fy), w), Mathf.Lerp(Slope(i, j + 1, c, seed, fx, fy - 1), Slope(i + 1, j + 1, c, seed, fx - 1, fy - 1), w), F(fy)); }
            float Balls(int x, int y, int c, int seed) { float u = (x + .5f) * c / N, v = (y + .5f) * c / N, m = 0; int i = (int)u, j = (int)v; for (int dj = -1; dj < 2; dj++) for (int di = -1; di < 2; di++) { int ci = (i + di + c) % c, cj = (j + dj + c) % c; float r = Noise.Hash(ci, cj, seed + 2), dx = i + di + .15f + .7f * Noise.Hash(ci, cj, seed) - u, dy = j + dj + .15f + .7f * Noise.Hash(ci, cj, seed + 1) - v; m = Mathf.Max(m, (.55f + .45f * r) * Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) / (.55f + .4f * r))); } return m; }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float p = 0, k = 1; for (int o = 0; o < 4; o++) { p += k * Perlin(x, y, 4 << o, 11 + o); k *= .5f; } float q = Balls(x, y, 9, 40) * .6f + Balls(x, y, 18, 50) * .4f; a[y * N + x] = p; b[y * N + x] = q; lo = Mathf.Min(lo, p); hi = Mathf.Max(hi, p); lo2 = Mathf.Min(lo2, q); hi2 = Mathf.Max(hi2, q); }
            var c = new Color32[N * N]; for (int i = 0; i < N * N; i++) { a[i] = (a[i] - lo) / (hi - lo); b[i] = (b[i] - lo2) / (hi2 - lo2); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float S(int i, int j) => a[(j & 127) * N + (i & 127)]; float dx = (S(x + 1, y) - S(x - 1, y)) * 2.6f, dy = (S(x, y + 1) - S(x, y - 1)) * 2.6f; c[y * N + x] = new Color(a[y * N + x], b[y * N + x], Mathf.Clamp01(.5f - dx), Mathf.Clamp01(.5f - dy)); }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "fx noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 }; t.SetPixels32(c); t.Apply(true, true); return t;
        }
        /// <summary>The static mesh the weather shader moves: flakes in four boxes, spindrift sheets, petals and pollen.</summary>
        static Mesh Weather(int n)
        {
            var rnd = new System.Random(973); float R() => (float)rnd.NextDouble(); int sheets = Mathf.Clamp(n / 90, 24, 130), spring = n / 8, seg = 10; int total = (n + spring) * 4 + sheets * (seg + 1) * 2; var p = new Vector3[total]; var a = new Vector4[total]; var b = new Vector4[total]; var ix = new int[(n + spring) * 6 + sheets * seg * 6]; int v = 0, q = 0;
            // sheets first: they lie behind most of what falls
            for (int i = 0; i < sheets; i++) { var at = new Vector3(R(), R(), R()); var k = new Vector4(R(), R(), 90, 0); float rank = (i + .5f) / sheets; for (int s = 0; s <= seg; s++) for (int e = 0; e < 2; e++) { p[v] = at; a[v] = new Vector4(s * 2f / seg - 1, e * 2 - 1, 1, rank); b[v++] = k; if (s < seg && e == 1) { int o = v - 2; ix[q++] = o; ix[q++] = o + 1; ix[q++] = o + 2; ix[q++] = o + 1; ix[q++] = o + 3; ix[q++] = o + 2; } } }
            for (int i = 0; i < n + spring; i++)
            {
                bool sp = i >= n; float kind = !sp ? 0 : (i & 3) == 0 ? 2 : 3, box, size, fall; if (!sp) { float w = R(); box = w < .16f ? 9 : w < .48f ? 22 : w < .80f ? 48 : 96; size = (box < 10 ? .0085f : box < 30 ? .014f : box < 60 ? .022f : .034f) * (.65f + .8f * R()); fall = 1.0f + 1.1f * R() + box * .008f; } else { box = kind == 2 ? 26 : 20; size = kind == 2 ? .034f + .02f * R() : .012f + .012f * R(); fall = kind == 2 ? 1.6f + R() : .1f; }
                var at = new Vector3(R(), R(), R()); var k = new Vector4(size, R(), box, fall); float rank = R(); for (int c = 0; c < 4; c++) { p[v] = at; a[v] = new Vector4(c == 1 || c == 2 ? 1 : -1, c > 1 ? 1 : -1, kind, rank); b[v++] = k; } int o = v - 4; ix[q++] = o; ix[q++] = o + 1; ix[q++] = o + 2; ix[q++] = o; ix[q++] = o + 2; ix[q++] = o + 3;
            }
            var m = new Mesh { name = "weather", indexFormat = total > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(p); m.SetUVs(0, a); m.SetUVs(1, b); m.SetTriangles(ix, 0, false); m.bounds = new Bounds(Vector3.zero, new Vector3(300, 300, 300)); m.UploadMeshData(true); return m;
        }

        // ---------------------------------------------------------------- every frame
        public void Step(float dt)
        {
            if (!ok) return; var cam = G.Eye != null ? G.Eye.Cam : null; if (cam == null) return; if (!(dt >= 0)) dt = 0; dt = Mathf.Min(dt, .05f); step = dt; now += dt; Fit();
            try
            {
                Vector4 w = Shader.GetGlobalVector(idWind); if (float.IsNaN(w.x + w.z)) w = default; wind = new Vector3(w.x, 0, w.z); eye = cam.transform.position; ahead = cam.transform.forward; float blow = Mathf.Clamp01((wind.magnitude - 1.5f) / 9 + w.w * .25f);
                drift.x = Mathf.Repeat(drift.x + wind.x * dt, 7200); drift.z = Mathf.Repeat(drift.z + wind.z * dt, 7200); drift.y = Mathf.Repeat(drift.y + dt * (1 + blow), 7200); drift.w = blow; Shader.SetGlobalVector(idDrift, drift); flakes.transform.position = eye;
                if (dt > 0) { Bow(dt); Others(dt); Rig(dt); Standing(dt); Sweeps(dt); Later(dt); Around(dt); air.Step(dt, wind); clods.Step(dt); }
                air.Draw(cam); clods.Draw(cam, tier > 0);
            }
            catch (Exception e) { if (!moaned) { moaned = true; Debug.LogException(e); } }
        }
        bool moaned;
        /// <summary>How many of something happen this frame, at so many a second, less when the pool is filling up.</summary>
        int Few(float perSecond) { float k = perSecond * step * (G.Set.ReducedMotion ? .55f : 1) * Scale[tier] * Mathf.Clamp01(1.6f - air.Full * 1.6f); int n = (int)k; if (air.R() < k - n) n++; return n; }
        static readonly float[] Scale = { .34f, .55f, 1, 1.45f }; static readonly Color32 White = new(238, 244, 253, 255), Blue = new(218, 232, 250, 255);
        static Color32 Tint(Color32 c, int a) { c.a = (byte)Mathf.Clamp(a, 0, 255); return c; }
        bool Near(Vector3 p, float r) => (p - eye).sqrMagnitude < r * r; bool Seen(Vector3 p, float r) { var d = p - eye; float l = d.sqrMagnitude; return l < r * r && (l < 400 || Vector3.Dot(d, ahead) > 0); }

        // ---------------------------------------------------------------- the blade
        void Bow(float dt)
        {
            var t = G.Truck; if (t == null || G.R == null) return; ref var T = ref G.R.T; var b = T.Blade; bool show = G.Boot.Mode != Mode.Depot && !t.Reversing && t.BladeLift < .25f; float speed = Mathf.Max(0, t.Speed); if (!show) { if (bow.Much > .02f) bow.Step(dt, bow.Pos, bow.Yaw, 0, bow.Half, bow.Sweep, bow.Vee, bow.Side, bow.Throw, 1, 0, bow.Kind, 0, 0, 0); return; }
            int kind = T.BladeId == "rotary" ? 2 : T.BladeId == "blower" || b.Cast == Cast.Far ? 1 : 0; float side = kind == 2 || b.Vee || b.Cast == Cast.Both ? 0 : b.Cast == Cast.Left ? -1 : 1, ang = Mathf.Abs(b.Angle); if (ang > 1.3f) ang *= Mathf.Deg2Rad; float half = Mathf.Max(1, b.Width * .5f), cast = Mathf.Max(1.6f, b.Throw) * (kind > 0 ? 1 : .8f + .06f * speed); var at = t.BladeAt; if (at == Vector3.zero) at = G.At(t.Pos + V2.Dir(t.Yaw) * 4.1f);
            if (kind == 1 && t.ChuteAt is Vector3 mouth) { var q = mouth - at; float sn = Mathf.Sin(t.Yaw), cs = Mathf.Cos(t.Yaw); bow.Mouth = new Vector3(q.x * cs - q.z * sn, q.y, q.x * sn + q.z * cs); }
            bow.Step(dt, at, t.Yaw, speed, half, b.Vee ? 0 : Mathf.Tan(Mathf.Min(ang, .8f)), b.Vee ? 1 : 0, side, cast, Mathf.Max(.5f, b.Bite), .3f + .1f * G.R.Level("mouldboard"), kind, t.Last.L, t.Last.C, t.Last.R); float much = bow.Much; if (much < .05f || speed < .4f) return;
            float deep = Mathf.Clamp(t.Last.MaxDepth > 0 ? t.Last.MaxDepth : bow.Deep(side), 0, 3.5f);
            if (kind == 0) Spray(bow, speed, deep, cast, 1);
            else
            {
                var run = bow.Turn(0, 0, speed); float push = much * Mathf.Clamp01(speed / 8), big = Mathf.Sqrt(deep + .05f), T0 = kind == 2 ? 1.5f : 1.35f; // the same flight as in the shader
                for (int k = kind == 2 ? -1 : 1; k <= 1; k += 2)
                {
                    var o = kind == 2 ? new Vector3(k * .8f, 1.9f, .5f) : new Vector3(k * Mathf.Abs(bow.Mouth.x), bow.Mouth.y, bow.Mouth.z); var v0 = new Vector3(k * cast / T0, 4.905f * T0 - (o.y - .2f) / T0, -speed * .28f);
                    for (int n = Few((kind == 2 ? 220 : 330) * push * (.5f + big * .5f)); n > 0; n--) { float e = air.R(); e *= e; float q = e * T0; var p = bow.World(o.x + v0.x * q, o.y + v0.y * q - 4.905f * q * q, o.z + v0.z * q) + air.Ball(.15f + 1.0f * e); var v = bow.Turn(v0.x, v0.y - 9.81f * q, v0.z) * air.R(.72f, 1) + run * .3f + air.Ball(.8f + 1.5f * e); ref var m = ref air.Add(air.R() < .5f ? Puff.Powder : Puff.Snow, p, v, air.R(.18f, .42f) * (1 + 1.4f * e), Mathf.Max(.35f, (T0 - q) * air.R(.9f, 1.4f))); m.Grow = air.R(.9f, 2.0f); m.Drag = .55f; m.Fall = 7.2f; m.Col = Tint(White, 150); m.Air = .7f; }
                    for (int n = Few(34 * push * big); n > 0; n--) { var p = bow.World(k * cast * air.R(.86f, 1.12f), .3f, o.z + v0.z * T0 + air.R(-1.2f, 1.2f)); ref var m = ref air.Add(Puff.Snow, p, new Vector3(0, air.R(.8f, 2.6f), 0) + air.Ball(1.6f), air.R(.5f, 1.1f), air.R(1, 2.4f)); m.Grow = air.R(.8f, 1.6f); m.Drag = 1.8f; m.Fall = .6f; m.Col = Tint(White, 130); m.Air = .8f; m.Soft = .7f; }
                    for (int n = Few(20 * push * big); n > 0; n--) clods.Add(bow.World(o.x, o.y, o.z), bow.Turn(v0.x, v0.y, v0.z) * air.R(.75f, 1.05f) + run * .3f + air.Ball(1), air.R(.05f, .14f), 3);
                }
                for (int n = Few(60 * push * big); n > 0; n--) { float s = air.R(-1, 1); ref var m = ref air.Add(Puff.Powder, bow.World(s * bow.Half, bow.Deep(s) + .1f, .5f), run * .8f + bow.Turn(air.R(-.8f, .8f), air.R(.8f, 2.6f), air.R(.5f, 2)), air.R(.2f, .5f), air.R(.4f, .9f)); m.Grow = 1; m.Fall = 4; m.Col = Tint(White, 150); }
            }
        }

        /// <summary>What a curl loses while it runs: powder off the lip, a cloud off the end, lumps.</summary>
        void Spray(FxBow b, float speed, float deep, float cast, float share)
        {
            float side = b.Side; var run = b.Turn(0, 0, speed); float push = b.Much * Mathf.Clamp01(speed / 8) * share, big = Mathf.Sqrt(deep + .05f);
            {   // torn off the lip, more of it towards the end it leaves by
                for (int n = Few(190 * push * (.35f + big)); n > 0; n--)
                {
                    float s = side == 0 ? (air.R() < .5f ? -1 : 1) * Mathf.Sqrt(air.R()) : side * (Mathf.Sqrt(air.R()) * 2 - 1), o = side == 0 ? Mathf.Sign(s) : side; var p = b.Lip(s, out float h) + air.Ball(.12f + .1f * h); if (h < .08f) continue; var v = run * air.R(.55f, 1.0f) + b.Turn(o * air.R(.3f, 2.6f), air.R(.2f, 1.5f) + .10f * speed, air.R(0, 2.2f)); bool fine = air.R() < .7f;
                    ref var m = ref air.Add(fine ? Puff.Powder : Puff.Snow, p, v, fine ? air.R(.14f, .34f) * (.7f + .4f * big) : air.R(.10f, .22f) * (.8f + .4f * big), air.R(.45f, 1.0f)); m.Grow = air.R(.4f, 1.1f); m.Drag = fine ? 1.9f : 1.2f; m.Fall = fine ? 3.2f : 6; m.Col = Tint(White, fine ? 170 : 215); m.Air = .8f;
                }
                // the cloud that rolls off the end and hangs over the bank
                for (int k = side == 0 ? -1 : (int)side; k <= (side == 0 ? 1 : (int)side); k += 2)
                    for (int n = Few(120 * push * big * (side == 0 ? .6f : 1)); n > 0; n--)
                    {
                        float H = b.Crest(k), e = air.R(); var p = b.World(k * (b.Half + e * cast * .75f), H * (.35f + .5f * air.R()) + e * (1 - e) * 1.4f, -b.Back(k) + .2f - e * speed * .25f) + air.Ball(.25f); var v = run * (.42f * (1 - e)) + b.Turn(k * cast * (1.3f - .8f * e), air.R(.3f, 1.7f), 0);
                        ref var m = ref air.Add(air.R() < .55f ? Puff.Snow : Puff.Powder, p, v, air.R(.22f, .5f) * (.6f + .5f * big), air.R(.8f, 1.9f)); m.Grow = air.R(.5f, 1.2f); m.Drag = 2.1f; m.Fall = .9f; m.Col = Tint(White, (int)(105 + 60 * air.R())); m.Air = .9f; m.Soft = .5f;
                    }
                for (int n = Few(46 * push * big); n > 0; n--)
                {
                    float o = side == 0 ? (air.R() < .5f ? -1 : 1) : side, s = side == 0 ? o * Mathf.Sqrt(air.R()) : o * (Mathf.Sqrt(air.R()) * 2 - 1); var p = b.Lip(s, out float h); if (h < .15f) continue; clods.Add(p, run * air.R(.6f, 1.05f) + b.Turn(o * air.R(.8f, 1.2f + cast * .8f), air.R(1.2f, 3.4f), air.R(0, 2.5f)), Mathf.Pow(air.R(), 2.6f) * (.05f + .05f * big) + .026f + .012f * big, 3.4f);
                }
            }
        }

        // ---------------------------------------------------------------- the rest of the truck
        void Rig(float dt)
        {
            var t = G.Truck; if (t == null || G.R == null || t.Body == null || G.Boot.Mode == Mode.Depot || !Near(t.Body.position, 120)) return; ref var T = ref G.R.T; float v = Mathf.Abs(t.Speed); var f = new Vector3(Mathf.Sin(t.Yaw), 0, Mathf.Cos(t.Yaw)); var r = new Vector3(f.z, 0, -f.x); var run = f * t.Speed; var on = t.Body.position; float left = G.Snow.Depth(t.Pos.X, t.Pos.Z);
            // wheels throw up what the blade left
            if (v > 1.5f && !G.R.S.Thawed[(int)G.C.RegionOf(t.Pos.X, t.Pos.Z)]) for (int n = Few(Mathf.Min(v, 14) * (2.2f + 9 * Mathf.Min(left, .5f) + (t.Boosting ? 5 : 0))); n > 0; n--) { float s = air.R() < .5f ? -1 : 1; var p = on + r * (s * (Truck.Track + air.R(-.2f, .2f))) + f * (Truck.AxleR - .45f) + Vector3.up * .12f; ref var m = ref air.Add(air.R() < .7f ? Puff.Powder : Puff.Snow, p, run * .45f + r * (s * air.R(0, .9f)) + Vector3.up * air.R(.5f, 1.9f) - f * air.R(0, 1.5f), air.R(.12f, .3f), air.R(.5f, 1.2f)); m.Grow = air.R(.6f, 1.3f); m.Drag = 1.8f; m.Fall = 1.6f; m.Col = Tint(White, 95 + (int)(60 * Mathf.Min(left * 3, 1))); m.Air = .8f; }
            // exhaust: warm grey, soon gone; when she is wound up it comes in lumps
            Vector3 pipe = t.Exhaust == Vector3.zero ? on - f * 2.6f - r * 1.1f + Vector3.up * .5f : t.Exhaust; for (int n = Few(7 + 16 * t.Revs + 26 * t.Charge); n > 0; n--) { ref var m = ref air.Add(Puff.Smoke, pipe + air.Ball(.05f), run * .55f + new Vector3(0, 1.1f + 1.5f * t.Revs, 0) - (T.Boost ? Vector3.zero : f * .8f) + air.Ball(.25f), .09f + .06f * t.Charge, air.R(.7f, 1.6f)); m.Grow = .55f + .5f * t.Charge; m.Drag = 2.2f; m.Fall = -.35f; float g = 1 - .35f * t.Charge; m.Col = new Color32((byte)(205 * g), (byte)(204 * g), (byte)(210 * g), (byte)(62 + 70 * t.Charge)); m.Air = .9f; }
            if (t.Surge > .02f && T.Boost) for (int n = Few(90 * t.Surge); n > 0; n--) { ref var m = ref air.Add(Puff.Flame, pipe + air.Ball(.05f), run + Vector3.up * air.R(2, 4) + air.Ball(.3f), air.R(.08f, .16f), air.R(.12f, .25f)); m.Drag = 1; m.Stretch = .05f; }
            // steel on tarmac
            if (t.Bare && v > 3.5f && night > .25f) for (int n = Few(26 * v * night * (t.Under == Surf.Ice ? .2f : 1)); n > 0; n--) { float s = air.R(-1, 1); var p = bow.World(s * bow.Half, .04f, -bow.Back(s)); ref var m = ref air.Add(Puff.Glow, p, run * air.R(.2f, .8f) + r * air.R(-1.5f, 4) + Vector3.up * air.R(.4f, 3), .022f, air.R(.18f, .5f)); m.Col = new Color32(255, (byte)air.R(150, 215), 90, 255); m.Glow = 7; m.Stretch = .028f; m.Fall = 9; m.Drag = .4f; m.Air = 0; m.Spin = 0; }
            // salt water, pink if it is the beetroot kind
            if (T.Brine && v > .8f && t.Speed > 0) { bool beet = G.R.Level("beet") > 0; float wide = Mathf.Max(2.4f, T.BrineWidth) * .5f; for (int n = Few(10 + 9 * v); n > 0; n--) { float s = air.R(-1, 1); var p = on - f * 3.6f + r * (s * .9f) + Vector3.up * .75f; bool drop = air.R() < .35f; ref var m = ref air.Add(drop ? Puff.Drop : Puff.Mist, p, run * .25f + r * (s * wide * 1.6f) - f * air.R(1, 2.4f) + Vector3.up * air.R(-.4f, .5f), drop ? .018f : air.R(.14f, .28f), drop ? .45f : air.R(.5f, 1.1f)); m.Grow = drop ? 0 : .8f; m.Fall = drop ? 9.8f : 1.4f; m.Drag = drop ? .2f : 2.4f; m.Stretch = drop ? .05f : 0; m.Col = beet ? new Color32(255, 118, 176, (byte)(drop ? 200 : 88)) : new Color32(214, 236, 250, (byte)(drop ? 170 : 70)); m.Glow = beet ? .25f : 0; } }
            // the bank it has just built lets go here and there
            if (v > 1 && t.Speed > 0 && bow.Kind == 0 && bow.Much > .1f) for (int k = bow.Side == 0 ? -1 : (int)bow.Side; k <= (bow.Side == 0 ? 1 : (int)bow.Side); k += 2) for (int n = Few(5 + 7 * bow.Much); n > 0; n--)
            {
                float back = air.R(1.5f, 11), outw = bow.Half + air.R(.5f, 2.4f); var p = on + f * (Truck.Edge - back) + r * (k * outw); if (p.x < 2 || p.z < 2 || p.x > 1022 || p.z > 1022) continue; float d = G.Snow.Depth(p.x, p.z); if (d < .35f) continue; float inn = G.Snow.Depth(p.x - r.x * k * .8f, p.z - r.z * k * .8f), ou = G.Snow.Depth(p.x + r.x * k * .8f, p.z + r.z * k * .8f), way = inn < ou ? -k : k; if (Mathf.Min(inn, ou) > d - .12f) continue; p.y = G.Floor(p.x, p.z) + d + .06f;
                clods.Add(p, r * (way * air.R(.7f, 1.8f)) + f * air.R(-.3f, .5f) + Vector3.up * .3f, air.R(.035f, .11f), 3.5f); if (air.R() < .5f) { ref var m = ref air.Add(Puff.Powder, p, r * (way * .8f) + Vector3.up * .3f, air.R(.15f, .35f), air.R(.6f, 1.2f)); m.Grow = .5f; m.Fall = .6f; m.Drag = 1.5f; m.Col = Tint(White, 120); }
            }
            // the flame bar
            fire = Mathf.MoveTowards(fire, t.Flaming ? 1 : 0, dt * (t.Flaming ? 8 : 4)); if (fire > 0 && fireLamp < 0 && G.Look != null) fireLamp = G.Look.Lamp(on, 17, new Color(1.0f, .40f, .10f)); if (fireLamp >= 0 && G.Look != null) { G.Look.LampLevel(fireLamp, fire * (.42f + .18f * air.R())); if (fire > 0) G.Look.LampMove(fireLamp, (t.FlameAt == Vector3.zero ? on + f * 4 : t.FlameAt) + f * 3.2f + Vector3.up * .8f); else { G.Look.LampOff(fireLamp); fireLamp = -1; } }
            if (t.Flaming) { var o = t.FlameAt == Vector3.zero ? bow.World(0, .5f, -.3f) : t.FlameAt; float reach = 1 + .35f * G.R.Level("flame_long"), half = Mathf.Max(1, T.Blade.Width * .42f); var fwd = f; for (int n = Few(130); n > 0; n--) { float s = (int)(air.R() * 7) / 3f - 1; ref var m = ref air.Add(Puff.Flame, o + r * (s * half) + air.Ball(.05f), run + fwd * air.R(8, 12) * reach + r * air.R(-.7f, .7f) + Vector3.up * air.R(-.8f, .5f), air.R(.10f, .2f), air.R(.28f, .5f)); m.Grow = 1.5f; m.Drag = 1.6f; m.Fall = -5; m.Stretch = .045f; m.Air = .1f; }
                for (int n = Few(60); n > 0; n--) { var p = o + fwd * air.R(2.5f, 5.5f) * reach + r * air.R(-half, half); ref var m = ref air.Add(Puff.Smoke, G.At(G.Flat(p), .3f), new Vector3(0, air.R(1.2f, 3.2f), 0) + run * .3f + air.Ball(.5f), air.R(.3f, .7f), air.R(.9f, 2)); m.Grow = 1.3f; m.Drag = 1.2f; m.Fall = -.6f; m.Col = Tint(White, 60); m.Air = .8f; } for (int n = Few(24); n > 0; n--) Ember(o + fwd * air.R(1, 4) + r * air.R(-half, half), run * .6f + Vector3.up * air.R(1, 3), 1); }
        }
        readonly FxBow[] wings = new FxBow[2], crew = new FxBow[3]; Shader bowShader; Mesh small;
        FxBow Make(FxBow[] a, int i) { if (a[i] == null) { if (small == null) small = FxBow.Grid(18, 12, 20); a[i] = new FxBow(root, bowShader, small, 1, tier > 1); } return a[i]; }
        /// <summary>The wing ploughs, and the hired drivers: the same curl, smaller.</summary>
        void Others(float dt)
        {
            var t = G.Truck; ref var T = ref G.R.T; float speed = t != null && G.Boot.Mode != Mode.Depot && !t.Reversing && t.BladeLift < .25f ? Mathf.Max(0, t.Speed) : 0;
            for (int k = 0; k < 2; k++) { bool has = k == 0 ? T.WingR : T.WingL; if (!has || t == null) { if (wings[k] != null && wings[k].Much > 0) wings[k].Hide(); continue; } var w = Make(wings, k); float s = k == 0 ? 1 : -1, off = (T.Blade.Width + T.WingWidth) * .5f - .1f, met = s > 0 ? t.Last.R : t.Last.L; var f = V2.Dir(t.Yaw); var p = G.Flat(t.BladeAt) + f.Right * (s * off) - f * 1.2f; w.Step(dt, G.At(p), t.Yaw, speed, T.WingWidth * .5f, .45f, 0, s, 2.4f + .1f * speed, Mathf.Max(.5f, T.Blade.Bite), .2f, 0, met * .7f, met * .7f, met * .7f); if (w.Much > .05f && speed > .4f) Spray(w, speed, Mathf.Clamp(w.Deep(s), 0, 3), w.Throw, .55f); }
            var ds = G.R.S.Drivers; int used = 0; if (ds != null && G.Boot.Mode != Mode.Depot) for (int i = 0; i < ds.Count && used < crew.Length; i++) { var d = ds[i]; if (d.Speed < .5f || d.Path == null || d.Path.Length < 2) continue; var p = d.Pos + V2.Dir(d.Heading) * 3.6f; if (!(p.X > 5 && p.Z > 5 && p.X < 1019 && p.Z < 1019)) continue; var at = G.At(p); if (!Near(at, 90)) continue; var w = Make(crew, used++); w.Step(dt, at, d.Heading, Mathf.Min(d.Speed, 9), 1.3f, .4f, 0, 1, 1.9f, .5f, .1f, 0, .12f, .14f, .16f); Spray(w, Mathf.Min(d.Speed, 9), .12f, 1.9f, .4f); }
            for (int i = used; i < crew.Length; i++) if (crew[i] != null && crew[i].Much > 0) crew[i].Hide();
        }
        float night, fire; int fireLamp = -1;
        void Ember(Vector3 p, Vector3 v, float k) { ref var m = ref air.Add(Puff.Glow, p, v + air.Ball(.5f), air.R(.014f, .03f) * k, air.R(.8f, 2.2f)); m.Col = new Color32(255, (byte)air.R(110, 170), 40, 255); m.Glow = 5; m.Stretch = .02f; m.Fall = -.7f; m.Drag = 1.4f; m.Air = .7f; }

        // ---------------------------------------------------------------- things that stand still and smoke
        struct Source { public int Id; public Vector3 At; public byte Kind; public float Power; }
        readonly List<Source> standing = new(256); int ids;
        int Stand(Vector3 at, byte kind, float power) { standing.Add(new Source { Id = ++ids, At = at, Kind = kind, Power = power }); return ids; }
        /// <summary>A chimney starts to smoke. Give the top of the pot. Returns an id for Stop.</summary>
        public int Smoke(Vector3 at) => Stand(at, 0, 1);
        /// <summary>A brazier: embers and a lick of flame.</summary>
        public int Embers(Vector3 at) => Stand(at, 1, 1);
        /// <summary>Warm water: steam over a disc of this radius.</summary>
        public int Steam(Vector3 at, float radius = 2) => Stand(at, 2, Mathf.Max(.3f, radius));
        public void Stop(int id) { for (int i = 0; i < standing.Count; i++) if (standing[i].Id == id) { standing[i] = standing[standing.Count - 1]; standing.RemoveAt(standing.Count - 1); return; } }
        void Standing(float dt)
        {
            for (int i = 0; i < standing.Count; i++)
            {
                var s = standing[i]; float far = s.Kind == 0 ? (tier < 1 ? 70 : 150) : s.Kind == 1 ? 60 : 110; if (!Seen(s.At, far)) continue;
                if (s.Kind == 0) for (int n = Few(2.2f); n > 0; n--) { ref var m = ref air.Add(Puff.Smoke, s.At + air.Ball(.08f), new Vector3(0, air.R(.8f, 1.3f), 0) + air.Ball(.12f), .16f, air.R(4, 7.5f)); m.Grow = air.R(.22f, .34f); m.Drag = .45f; m.Fall = -.10f; m.Col = new Color32(214, 212, 218, 96); m.Air = .55f; m.Soft = .1f; }
                else if (s.Kind == 1) { for (int n = Few(9); n > 0; n--) Ember(s.At + air.Ball(.18f), Vector3.up * air.R(.6f, 1.6f), .8f); for (int n = Few(16); n > 0; n--) { ref var m = ref air.Add(Puff.Flame, s.At + air.Ball(.16f), Vector3.up * air.R(.7f, 1.5f), air.R(.10f, .2f), air.R(.3f, .55f)); m.Col = new Color32(255, 235, 215, 190); m.Fall = -1.2f; m.Turn = air.R(-.3f, .3f); m.Spin = 0; m.Soft = .02f; m.Air = .3f; } }
                else for (int n = Few(1.1f * s.Power * s.Power); n > 0; n--) { float a = air.R(0, 6.283f), q = Mathf.Sqrt(air.R()) * s.Power; ref var m = ref air.Add(Puff.Smoke, s.At + new Vector3(Mathf.Cos(a) * q, .1f, Mathf.Sin(a) * q), new Vector3(0, air.R(.3f, .8f), 0), air.R(.4f, .9f), air.R(2.5f, 5)); m.Grow = .45f; m.Drag = .5f; m.Fall = -.08f; m.Col = Tint(White, 62); m.Air = .5f; m.Soft = .5f; }
            }
        }

        // ---------------------------------------------------------------- the place you are in
        float springs;
        void Around(float dt)
        {
            night = Mathf.Clamp01(Shader.GetGlobalVector(idTime).z); var c = G.C; if (c == null) return; if (c.SpringR > 0) { var s = new Vector3(c.Spring.X, c.SpringY + .1f, c.Spring.Z); if (Seen(s, 130)) for (int n = Few(3 + 1.3f * c.SpringR); n > 0; n--) { float a = air.R(0, 6.283f), q = Mathf.Sqrt(air.R()) * c.SpringR; ref var m = ref air.Add(Puff.Smoke, s + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q), new Vector3(0, air.R(.35f, .9f), 0), air.R(.5f, 1.1f), air.R(2.5f, 5.5f)); m.Grow = .5f; m.Drag = .5f; m.Fall = -.08f; m.Col = Tint(White, 70); m.Air = .5f; m.Soft = .6f; } }
        }

        // ---------------------------------------------------------------- a little later
        struct Late { public float T; public byte Kind; public Vector3 At, V; public float P; }
        readonly Late[] late = new Late[64]; int nLate;
        void Soon(float t, byte kind, Vector3 at, Vector3 v, float p) { if (nLate < late.Length) late[nLate++] = new Late { T = t, Kind = kind, At = at, V = v, P = p }; }
        void Later(float dt) { for (int i = nLate - 1; i >= 0; i--) { late[i].T -= dt; if (late[i].T > 0) continue; var l = late[i]; late[i] = late[--nLate]; if (l.Kind == 0) Cloud(l.At, l.V, 14, .5f * l.P, 1.4f, 2.2f * l.P, 1); else if (l.Kind == 1) Ding(l.At, l.P); } }

        // ---------------------------------------------------------------- bursts
        /// <summary>A round cloud: n puffs thrown outwards from a spot.</summary>
        void Cloud(Vector3 at, Vector3 v, int n, float size, float life, float speed, float up)
        {
            n = Mathf.Max(1, (int)(n * Mathf.Lerp(Scale[tier], 1, .3f))); for (int i = 0; i < n; i++) { var d = air.Ball(); d.y = Mathf.Abs(d.y); ref var m = ref air.Add(air.R() < .62f ? Puff.Snow : Puff.Powder, at + d * size * .5f, v + new Vector3(d.x * speed, d.y * speed * up + .3f, d.z * speed), size * air.R(.5f, 1.15f), life * air.R(.6f, 1.3f)); m.Grow = size * air.R(.6f, 1.3f); m.Drag = 2.4f; m.Fall = .9f; m.Col = Tint(White, (int)air.R(120, 205)); m.Air = .8f; m.Soft = size * .7f + .1f; }
        }
        void Lump(Vector3 at, int n, float size, float speed, Vector3 v) { n = Mathf.Max(1, (int)(n * Mathf.Lerp(Scale[tier], 1, .4f))); for (int i = 0; i < n; i++) { var d = air.Ball(); d.y = Mathf.Abs(d.y) + .5f; clods.Add(at + d * .2f, v + d * (speed * air.R(.5f, 1.1f)), size * air.R(.4f, 1.2f), 4); } }
        void Glitter(Vector3 at, int n, float r, float speed) { for (int i = 0; i < n; i++) { var d = air.Ball(); d.y = Mathf.Abs(d.y); ref var m = ref air.Add(Puff.Glow, at + d * r, d * speed + Vector3.up * air.R(.4f, 1.6f), air.R(.02f, .05f), air.R(.5f, 1.6f)); m.Col = air.R() < .5f ? new Color32(255, 226, 170, 255) : new Color32(214, 236, 255, 255); m.Glow = 3.5f; m.Drag = 2; m.Fall = .5f; } }
        void Ding(Vector3 at, float p) { at.y = Mathf.Max(at.y, G.Top(at.x, at.z) + .12f); for (int i = 0; i < 2; i++) { ref var m = ref air.Add(Puff.Ring, at + Vector3.up * (.05f + i * .1f), Vector3.zero, .4f + i * .3f, .7f + .25f * i); m.Grow = (5.5f - i * 1.8f) * p; m.Drag = 0; m.Spin = .3f; m.Glow = 1.1f; m.Col = i == 0 ? new Color32(255, 222, 168, 200) : new Color32(222, 238, 255, 170); } for (int i = 0, n = (int)(16 * Scale[tier]) + 6; i < n; i++) { float a = i * 6.2832f / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); ref var m = ref air.Add(Puff.Powder, at + d * .4f, d * (4.6f * p) + Vector3.up * .9f, .22f * p, air.R(.6f, 1)); m.Grow = .8f; m.Drag = 2; m.Fall = 1; m.Col = Tint(White, 150); m.Glow = .15f; } }

        /// <summary>puff clods spray roof sparkle steam embers petals ding, and what the others asked for: open powder drip melt splash hats exhaust bite horn bump bank. Anything else is a puff.</summary>
        public void Burst(string kind, Vector3 at, float power = 1)
        {
            if (!ok || float.IsNaN(at.x + at.y + at.z) || !(power > 0)) return; power = Mathf.Min(power, 5); float p = Mathf.Sqrt(power); if (!Near(at, 260)) return;
            switch (kind)
            {
                case "clods": Lump(at, (int)(9 * p), .13f * p, 4, default); Cloud(at, default, 5, .35f * p, .8f, 1.6f, 1); break;
                case "spray": Cloud(at, wind * .3f, (int)(16 * p), .32f * p, .9f, 4.2f * p, 1.2f); break;
                case "powder": Cloud(at, wind * .2f, (int)(9 * p), 1.5f * power, 2.6f, 3.2f * p, 1); break;
                case "bank": Cloud(at, default, (int)(8 * p), .5f * p, 1.2f, 1.6f * p, .7f); Lump(at, (int)(5 * p), .16f, 2, default); break;
                case "bite": { var f = G.Truck != null ? new Vector3(Mathf.Sin(G.Truck.Yaw), 0, Mathf.Cos(G.Truck.Yaw)) * Mathf.Max(0, G.Truck.Speed) * .7f : default; at.y = G.Top(at.x, at.z); Cloud(at, f + Vector3.up * 1.5f * p, (int)(20 * p), .55f * p, 1.1f, 3.8f * p, 1.4f); Lump(at, (int)(12 * p), .17f * p, 3.8f, f); break; }
                case "roof": Roof(at, power); break;
                case "sparkle": Glitter(at, (int)(18 * p * Mathf.Max(.5f, Scale[tier])), .5f * p, 1.6f); break;
                case "steam": for (int i = 0; i < 6 * p; i++) { ref var m = ref air.Add(Puff.Smoke, at + air.Ball(.5f * p), Vector3.up * air.R(.5f, 1.6f) + air.Ball(.3f), air.R(.3f, .7f) * p, air.R(1.4f, 3)); m.Grow = .7f; m.Drag = .9f; m.Fall = -.2f; m.Col = Tint(White, 84); } break;
                case "embers": for (int i = 0; i < 18 * p; i++) Ember(at + air.Ball(.2f), Vector3.up * air.R(1, 3.5f), 1); break;
                case "petals": for (int i = 0; i < 26 * p * Mathf.Max(.5f, Scale[tier]); i++) { ref var m = ref air.Add(Puff.Petal, at + air.Ball(.8f * p), air.Ball(2.4f) + Vector3.up * air.R(.5f, 2.4f), air.R(.035f, .06f), air.R(2, 4.5f)); m.Col = Color32.Lerp(new Color32(248, 190, 208, 255), new Color32(255, 246, 240, 255), air.R()); m.Fall = .9f; m.Drag = 1.5f; m.Spin = air.R(-4, 4); m.Air = .8f; } break;
                case "hats": for (int i = 0, n = 2 + (int)(2 * p); i < n; i++) { ref var m = ref air.Add(Puff.Petal, at + air.Ball(1.2f), new Vector3(air.R(-.8f, .8f), air.R(5, 7.5f), air.R(-.8f, .8f)), air.R(.13f, .17f), air.R(1.2f, 1.6f)); m.Col = Hats[(int)(air.R() * 5) % 5]; m.Fall = 9.8f; m.Drag = .15f; m.Spin = air.R(-7, 7); m.Air = 0; } break;
                case "ding": Ding(at, p); break;
                case "sparks": for (int i = 0; i < 26 * p; i++) { ref var m = ref air.Add(Puff.Glow, at + air.Ball(.06f), air.Ball(3.6f) + Vector3.up * air.R(.4f, 2.6f), .016f, air.R(.25f, .7f)); m.Col = new Color32(255, (byte)air.R(160, 225), 110, 255); m.Glow = 6; m.Stretch = .03f; m.Fall = 9; m.Drag = .5f; m.Air = 0; } break;
                case "crumbs": for (int i = 0; i < 16 * p; i++) { ref var m = ref air.Add(Puff.Petal, at + air.Ball(.12f), air.Ball(1.1f) + Vector3.up * air.R(.3f, 1.4f), air.R(.012f, .026f), air.R(.5f, .9f)); m.Col = Color32.Lerp(new Color32(196, 140, 78, 255), new Color32(120, 76, 40, 255), air.R()); m.Fall = 8; m.Drag = .4f; m.Spin = air.R(-9, 9); m.Air = 0; } break;
                case "drip": for (int i = 0; i < 3 * p; i++) Drip(at + air.Ball(.12f)); break;
                case "splash": case "melt": { bool wet = kind == "splash"; for (int i = 0; i < (wet ? 12 : 5) * p; i++) { ref var m = ref air.Add(Puff.Drop, at + air.Ball(.3f), air.Ball(1.8f) + Vector3.up * air.R(1.4f, 3.6f), .02f, air.R(.4f, .8f)); m.Fall = 9.8f; m.Drag = .1f; m.Stretch = .05f; m.Col = new Color32(206, 232, 250, 220); m.Glow = .3f; } Cloud(at, Vector3.up * .5f, wet ? 3 : 5, .5f * p, 1.1f, 1.4f, 1); break; }
                case "exhaust": for (int i = 0; i < 10 + 10 * p; i++) { ref var m = ref air.Add(i % 3 == 0 ? Puff.Flame : Puff.Smoke, at + air.Ball(.08f), Vector3.up * air.R(1.5f, 5) * p + air.Ball(.9f), air.R(.12f, .25f), i % 3 == 0 ? .3f : air.R(.8f, 1.7f)); m.Grow = 1.1f; m.Drag = 2.4f; if (i % 3 != 0) m.Col = new Color32(150, 148, 156, 130); } break;
                case "horn": for (int i = 0, n = 14; i < n; i++) { float a = i * 6.2832f / n; ref var m = ref air.Add(Puff.Powder, at, new Vector3(Mathf.Cos(a) * 9, .4f, Mathf.Sin(a) * 9), .25f, .5f); m.Grow = 2; m.Drag = 3; m.Col = Tint(White, 90); } break;
                case "bump": Cloud(at, default, (int)(6 * p), .3f * p, .7f, 2.2f, 1); if (night > .3f) for (int i = 0; i < 8 * p; i++) Ember(at, Vector3.up * 2 + air.Ball(2), .8f); break;
                case "open": { float r = 2.4f * p; at.y = Mathf.Min(at.y, G.Top(at.x, at.z) + .6f); for (int i = 0, n = (int)(26 * p * Mathf.Lerp(Scale[tier], 1, .3f)); i < n; i++) { float a = air.R(0, 6.2832f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); ref var m = ref air.Add(air.R() < .6f ? Puff.Snow : Puff.Powder, at + d * r * air.R(.6f, 1.2f), d * air.R(1.5f, 5) + Vector3.up * air.R(1.5f, 5.2f), air.R(.35f, .9f) * p, air.R(1, 2.2f)); m.Grow = 1.1f; m.Drag = 2.1f; m.Fall = 2; m.Col = Tint(White, 175); m.Glow = .12f; m.Soft = .5f; } Lump(at, (int)(14 * p), .16f, 5, default); Glitter(at + Vector3.up, (int)(22 * p), r, 2.4f); Soon(.12f, 1, at, default, 1.2f * p);
                    for (int i = 0, n = 7 + (int)(7 * p); i < n; i++) { bool coin = i % 3 == 0; ref var m = ref air.Add(Puff.Petal, at + air.Ball(.7f * p) + Vector3.up * .6f, air.Ball(2.6f * p) + Vector3.up * air.R(4.6f, 7.6f), coin ? .085f : .125f, air.R(1.3f, 1.8f)); m.Col = coin ? new Color32(255, 206, 92, 255) : Color32.Lerp(new Color32(214, 158, 92, 255), new Color32(166, 104, 54, 255), air.R()); m.Glow = coin ? .7f : 0; m.Fall = 9; m.Drag = .12f; m.Spin = air.R(-7, 7); m.Air = 0; m.Soft = .02f; } break; } // the tin, and what was down the back of the sofa
                default: Cloud(at, default, (int)(9 * p), .42f * p, 1.1f, 1.8f * p, 1); break;
            }
        }
        static readonly Color32[] Hats = { new(178, 58, 48, 255), new(52, 89, 126, 255), new(75, 107, 70, 255), new(207, 154, 50, 255), new(106, 63, 92, 255) };
        void Drip(Vector3 at) { ref var m = ref air.Add(Puff.Drop, at, Vector3.down * air.R(0, .6f), .016f, .85f); m.Fall = 9.8f; m.Drag = .02f; m.Stretch = .05f; m.Col = new Color32(210, 234, 250, 230); m.Glow = .4f; m.Air = 0; m.Soft = .02f; }
        /// <summary>A roof lets go: it slides over the edge in slabs, and a moment later it arrives.</summary>
        void Roof(Vector3 at, float power)
        {
            float p = Mathf.Sqrt(power), yaw = air.R(0, 6.2832f); var o = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)); var side = new Vector3(-o.z, 0, o.x); float fall = Mathf.Sqrt(Mathf.Max(.2f, (at.y - G.Top(at.x, at.z)) * 2 / 9.81f));
            for (int i = 0, n = (int)(22 * p * Mathf.Lerp(Scale[tier], 1, .3f)); i < n; i++) { var q = at + side * air.R(-2.6f, 2.6f) * p + o * air.R(1, 2) + Vector3.up * air.R(-.3f, .3f); ref var m = ref air.Add(i % 3 == 0 ? Puff.Powder : Puff.Snow, q, o * air.R(.8f, 2.2f) + Vector3.down * air.R(0, 1), air.R(.25f, .6f), fall * air.R(.9f, 1.3f)); m.Fall = 8.5f; m.Drag = .25f; m.Grow = .7f; m.Stretch = .03f; m.Col = Tint(White, 200); }
            for (int i = 0; i < 6 * p; i++) clods.Add(at + side * air.R(-2.4f, 2.4f) + o * 1.4f, o * air.R(1, 2.4f), air.R(.1f, .28f), 5); for (int i = -1; i <= 1; i++) { var q = at + side * (i * 1.7f * p) + o * (1.5f + 1.6f * fall); q.y = G.Top(q.x, q.z) + .2f; Soon(fall + .05f * (i + 1), 0, q, default, 1.3f * p); }
        }
        /// <summary>Somebody breathes out in the cold.</summary>
        public void Breath(Vector3 mouth, Vector3 way) { if (!ok || !Near(mouth, 28) || air.Full > .8f) return; for (int i = 0; i < 2; i++) { ref var m = ref air.Add(Puff.Smoke, mouth + way * .06f, way * air.R(.35f, .6f) + Vector3.up * .12f + air.Ball(.05f), .045f, air.R(.8f, 1.4f)); m.Grow = .16f; m.Drag = 1.4f; m.Fall = -.05f; m.Col = Tint(White, 80); m.Soft = .01f; m.Air = .4f; } }
        public void Clear() { if (!ok) return; air.Clear(); nLate = 0; bow.Hide(); foreach (var w in wings) w?.Hide(); foreach (var w in crew) w?.Hide(); }

        // ---------------------------------------------------------------- the big ones
        struct Sweep { public int Seg; public float At, End, Dir, T; public bool On; }
        readonly Sweep[] sweeps = new Sweep[8];
        /// <summary>The rest of a finished road leaps off it in a wave, from the end you are at to the other.</summary>
        public void SweepSegment(int seg)
        {
            if (!ok || G.C?.Segments == null || seg < 0 || seg >= G.C.Segments.Length) return; int f = -1; for (int i = 0; i < sweeps.Length; i++) { if (sweeps[i].On && sweeps[i].Seg == seg) return; if (!sweeps[i].On) f = i; } if (f < 0) return; var s = G.C.Segments[seg]; if (!Near(G.At(s.Mid), 240)) return; var me = G.Truck != null ? G.Truck.Pos : s.Mid;
            if (s.RoadId < 0 || s.RoadId >= G.C.Roads.Length) sweeps[f] = new Sweep { Seg = seg, At = 0, End = Mathf.Max(6, s.Radius) * 1.7f, Dir = 0, On = true }; else { var r = G.C.Roads[s.RoadId]; bool fwd = (r.At(s.S0) - me).Len < (r.At(s.S1) - me).Len; sweeps[f] = new Sweep { Seg = seg, At = fwd ? s.S0 : s.S1, End = fwd ? s.S1 : s.S0, Dir = fwd ? 1 : -1, On = true }; }
            Soon(.05f, 1, G.At(me, .3f), default, 1.3f);
        }
        void Sweeps(float dt)
        {
            for (int i = 0; i < sweeps.Length; i++)
            {
                ref var w = ref sweeps[i]; if (!w.On) continue; w.T += dt; var s = G.C.Segments[w.Seg]; float go = (24 + 40 * w.T) * dt, dens = 9 * Mathf.Lerp(Scale[tier], 1, .15f) * Mathf.Clamp01(1.5f - air.Full * 1.3f);
                if (w.Dir == 0)
                {   // a square, a yard or the ice: a ring runs out from where you are
                    float r0 = w.At; w.At += go * .8f; int n = Mathf.Min(70, (int)(go * dens * .9f * Mathf.Clamp(r0 * .22f, 1, 5))); for (int k = 0; k < n; k++) { float a = air.R(0, 6.2832f), r = Mathf.Lerp(r0, w.At, air.R()); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var c = G.Truck != null && (G.Truck.Pos - s.Mid).Len < s.Radius ? G.Truck.Pos : s.Mid; var p = new V2(c.X + d.x * r, c.Z + d.z * r); if ((p - s.Mid).Len > s.Radius * 1.15f) continue; Leap(G.At(p, .1f), d); } if (w.At > w.End) w.On = false; continue;
                }
                var road = G.C.Roads[s.RoadId]; float was = w.At; w.At += go * w.Dir; bool done = (w.End - w.At) * w.Dir <= 0; if (done) w.At = w.End; int m = Mathf.Min(90, (int)(Mathf.Abs(w.At - was) * dens + air.R())); for (int k = 0; k < m; k++) { float at = Mathf.Lerp(was, w.At, air.R()); var c = road.At(at); var dir = road.Dir(at); var rt = dir.Right; float x = air.R(-1, 1); var p = c + rt * (x * road.HalfWidth); var o = new Vector3(rt.X, 0, rt.Z) * Mathf.Sign(x) * (.4f + Mathf.Abs(x)) + new Vector3(dir.X, 0, dir.Z) * (w.Dir * .5f); Leap(G.At(p, .1f), o); } if (done) w.On = false;
            }
        }
        void Leap(Vector3 at, Vector3 way)
        {
            bool big = air.R() < .5f; ref var m = ref air.Add(big ? Puff.Snow : Puff.Powder, at, way * air.R(2, 6.5f) + Vector3.up * air.R(2.5f, 6.8f), air.R(.3f, .75f), air.R(.9f, 1.8f)); m.Grow = air.R(.7f, 1.5f); m.Drag = 1.5f; m.Fall = 5.5f; m.Col = Tint(White, big ? 190 : 170); m.Glow = .14f; m.Soft = .4f; float r = air.R(); if (r < .14f) clods.Add(at, way * air.R(3, 7) + Vector3.up * air.R(3, 6), air.R(.06f, .2f), 3); else if (r < .30f) Glitter(at + Vector3.up * .6f, 1, .5f, 2.5f);
        }
        /// <summary>The front of an avalanche, t 0 at the top .. 1 at the bottom. Call it every frame while it runs.</summary>
        public void Avalanche(Slope s, float t)
        {
            if (!ok || s == null || !(t >= 0)) return; t = Mathf.Min(t, 1.2f); var down = s.Bottom - s.Top; float len = Mathf.Max(1, down.Len); var d = down * (1 / len); var side = d.Right; float grow = Mathf.Clamp01(t * 3 + .25f), roar = t > 1 ? Mathf.Clamp01(1 - (t - 1) * 5) : 1; float v = 14 + 26 * Mathf.Clamp01(t); var run = new Vector3(d.X, 0, d.Z);
            float room = Mathf.Clamp01(1.5f - air.Full * 1.3f), k = step * Mathf.Lerp(Scale[tier], 1, .2f) * room * roar; void Many(float rate, int kind)
            {
                float q = rate * k; int n = (int)q; if (air.R() < q - n) n++; for (int i = 0; i < n; i++)
                {
                    float back = kind == 2 ? air.R(0, .3f) : Mathf.Pow(air.R(), 2) * .16f, at = Mathf.Clamp(t - back, 0, 1.05f), x = air.R(-.5f, .5f) * s.Width * (.6f + .4f * Mathf.Clamp01(t * 2)) * (1 - .25f * back); var p = s.Top + d * (len * at) + side * x; if (p.X < 1 || p.Z < 1 || p.X > 1022 || p.Z > 1022) continue; float y = G.Top(p.X, p.Z), y2 = G.Top(p.X + d.X * 2, p.Z + d.Z * 2); var vel = run * v + Vector3.up * ((y2 - y) * .5f * v); float edge = 1 - Mathf.Abs(x) / (s.Width * .5f + .1f);
                    if (kind == 0) { ref var m = ref air.Add(Puff.Snow, new Vector3(p.X, y + air.R(.5f, 3.5f) * grow, p.Z), vel * air.R(.45f, .95f) + Vector3.up * air.R(1, 7) * grow + air.Ball(3), air.R(1.8f, 4.6f) * grow * (.6f + .5f * edge), air.R(1.8f, 4.2f)); m.Grow = air.R(1.4f, 3.4f); m.Drag = .95f; m.Fall = .5f; m.Col = Tint(White, 205); m.Glow = .16f; m.Soft = 1.6f; m.Spin = air.R(-.5f, .5f); m.Air = .6f; }
                    else if (kind == 1) { ref var m = ref air.Add(Puff.Powder, new Vector3(p.X, y + air.R(0, 2), p.Z), vel * air.R(.8f, 1.25f) + Vector3.up * air.R(1, 6) + air.Ball(4), air.R(.6f, 1.6f), air.R(.7f, 1.6f)); m.Grow = 1.8f; m.Drag = .8f; m.Fall = 5; m.Col = Tint(White, 210); m.Soft = .6f; }
                    else clods.Add(new Vector3(p.X, y + .6f, p.Z), vel * air.R(.6f, 1) + Vector3.up * air.R(1, 5) + air.Ball(2), Mathf.Pow(air.R(), 2) * .9f + .2f, 7);
                }
            }
            Many(190, 0); Many(150, 1); Many(46, 2);
        }
        void Heard(GameEvent e)
        {
            if (!ok) return; if (e.Kind == Ev.SegmentOpen) SweepSegment(e.A); else if (e.Kind == Ev.Bought && G.Boot.Mode == Mode.Depot && G.Truck != null) { }
        }
    }
}
