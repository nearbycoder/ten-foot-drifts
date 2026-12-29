using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TenFoot
{
    /// <summary>The hot spring, the lake once spring has been to it, the streams that run off the hills while they thaw, puddles, steam, and the light all of them throw about. Builds itself from the county and follows the thaw through _TF_Climate.</summary>
    public class Water : MonoBehaviour
    {
        public static Water I { get; private set; }
        const int Layer = 4; static readonly int Wet = Shader.PropertyToID("_TF_Wet"), WetN = Shader.PropertyToID("_TF_WetN"), Rip = Shader.PropertyToID("_TF_Rip"), Clear = Shader.PropertyToID("_Clear"), Kind = Shader.PropertyToID("_Kind"), Shape = Shader.PropertyToID("_Shape"), Amount = Shader.PropertyToID("_Amount");
        readonly Vector4[] wet = new Vector4[8]; readonly List<Material> mats = new(); readonly List<Vector3> run = new(); /* stream points, w region below */ readonly List<int> runRegion = new(); readonly float[] thaw = new float[5]; readonly GameObject[] streams = new GameObject[5], puddles = new GameObject[5]; readonly Transform[] light = new Transform[8]; readonly float[] far = new float[8];
        GameObject spring, lake, steam; Material caustic; Mesh box; Texture2D rip; Camera eye; bool built, through; float clock, lakeThaw; int tier = -1;

        void Awake() { if (I && I != this) { Destroy(this); return; } I = this; Shader.SetGlobalVectorArray(Wet, wet); Shader.SetGlobalVector(WetN, Vector4.zero); MakeRip(); }
        void OnDestroy() { if (I != this) return; I = null; foreach (var m in mats) Destroy(m); if (rip) Destroy(rip); if (box) Destroy(box); Shader.SetGlobalVector(WetN, Vector4.zero); }
        public void Init() { } public void Step(float dt) { }

        /// <summary>How far a region has thawed as the water sees it: 0 frozen, 1 spring. Eases towards the rules by itself; Acts may set it while it rolls the thaw across.</summary>
        public void Thaw(int region, float level) { if (region >= 0 && region < 5) thaw[region] = Mathf.Clamp01(level); }
        /// <summary>0 while the lake is ice, 1 when it is open water.</summary>
        public static float LakeOpen => I ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .75f, I.lakeThaw)) : 0;
        /// <summary>Height of the water at a place on the lake, waves included, for things that float.</summary>
        public static float Level(float x, float z) { float y = G.C.LakeY + .10f; return I ? y + Swell(x, z, I.clock) * .045f * LakeOpen : y; }
        /// <summary>Which way a floating thing leans there.</summary>
        public static Quaternion Lean(float x, float z) { float a = Level(x + 1.2f, z) - Level(x - 1.2f, z), b = Level(x, z + 1.2f) - Level(x, z - 1.2f); return Quaternion.Euler(-b * 28, 0, a * 28); }
        static float Swell(float x, float z, float t) => Mathf.Sin(x * .23f + z * .11f + t * .8f) * .4f + Mathf.Sin(z * .31f - x * .14f - t * .95f) * .35f + Mathf.Sin(x * .71f + z * .53f + t * 1.7f) * .15f + Mathf.Sin(z * .93f - x * .6f + t * 2.1f) * .1f;

        void MakeRip()
        {   // forty small waves that fit the square exactly, and wisps
            const int N = 256; var px = new Color32[N * N]; var gx = new float[N * N]; var gy = new float[N * N]; var ht = new float[N * N]; var wi = new float[N * N]; var tab = new float[N]; for (int i = 0; i < N; i++) tab[i] = Mathf.Sin(i * Mathf.PI * 2 / N); var r = new System.Random(4711);
            for (int k = 0; k < 34; k++)
            {
                float f = 2 + 22 * Mathf.Pow((k + .5f) / 34, 1.5f), a = (float)r.NextDouble() * Mathf.PI * 2; int fx = Mathf.RoundToInt(Mathf.Cos(a) * f), fy = Mathf.RoundToInt(Mathf.Sin(a) * f), ph = r.Next(N); if (fx == 0 && fy == 0) fx = 2; float len = Mathf.Sqrt(fx * fx + fy * fy), amp = 1 / Mathf.Pow(len, 1.25f);
                for (int y = 0, i = 0; y < N; y++) for (int x = 0; x < N; x++, i++) { int p = (x * fx + y * fy + ph) & (N - 1); ht[i] += tab[p] * amp; float c = tab[(p + N / 4) & (N - 1)] * amp; gx[i] += c * fx; gy[i] += c * fy; }
            }
            for (int y = 0, i = 0; y < N; y++) for (int x = 0; x < N; x++, i++) { float s = 0, a = .5f; int per = 4; for (int o = 0; o < 5; o++) { s += a * Tile(x * per / (float)N, y * per / (float)N, per, o * 13 + 5); a *= .55f; per *= 2; } wi[i] = s / 1.1f; }
            float mg = 1e-4f, mh = 1e-4f; for (int i = 0; i < N * N; i++) { mg = Mathf.Max(mg, Mathf.Max(Mathf.Abs(gx[i]), Mathf.Abs(gy[i]))); mh = Mathf.Max(mh, Mathf.Abs(ht[i])); }
            for (int i = 0; i < N * N; i++) px[i] = new Color32(B(gx[i] / mg * .5f + .5f), B(gy[i] / mg * .5f + .5f), B(ht[i] / mh * .5f + .5f), B((wi[i] - .5f) * 1.7f + .5f));
            rip = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Ripples", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave }; rip.SetPixels32(px); rip.Apply(true, true); Shader.SetGlobalTexture(Rip, rip);
            static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255), 0, 255);
            static float Tile(float x, float y, int per, int seed) { int xi = (int)x, yi = (int)y; float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); int x1 = (xi + 1) % per, y1 = (yi + 1) % per; return Mathf.Lerp(Mathf.Lerp(Noise.Hash(xi, yi, seed), Noise.Hash(x1, yi, seed), fx), Mathf.Lerp(Noise.Hash(xi, y1, seed), Noise.Hash(x1, y1, seed), fx), fy); }
        }

        Material Mat(string shader, float kind, Vector4 shape, float amount = 1) { var s = Resources.Load<Shader>("Shaders/" + shader); if (!s) { Debug.LogWarning("TFD water: no shader " + shader); return null; } var m = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; if (m.HasProperty(Kind)) { m.SetFloat(Kind, kind); m.SetVector(Shape, shape); m.SetFloat(Amount, amount); } mats.Add(m); return m; }
        GameObject Show(string name, Mesh mesh, Material m) { if (!m || mesh.vertexCount == 0) { Destroy(mesh); return null; } var g = new GameObject(name) { layer = Layer }; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g; }

        void Build()
        {
            built = true; var C = G.C; transform.position = Vector3.zero;
            if (C.SpringR > .1f)
            {
                spring = Show("Spring", Disc(C.Spring, C.SpringR * 1.25f, C.SpringR * 1.25f, C.SpringY, 14, 48, (x, z) => Mathf.Clamp01((C.SpringY - C.Ground(x, z)) / .8f)), Mat("Water", 0, new Vector4(C.Spring.X, C.Spring.Z, C.SpringR, C.SpringY)));
                steam = Show("Steam", Puffs(new Vector3(C.Spring.X, C.SpringY, C.Spring.Z), C.SpringR, 16), Mat("Steam", 0, Vector4.zero)); if (steam) steam.layer = 1;
            }
            if (C.LakeRX > 1) { lake = Show("Lake", Disc(C.LakeCentre, C.LakeRX * 1.06f, C.LakeRZ * 1.06f, C.LakeY + .10f, 40, 120, (x, z) => { float a = (x - C.LakeCentre.X) / C.LakeRX, b = (z - C.LakeCentre.Z) / C.LakeRZ; return Mathf.Clamp01(1.03f - Mathf.Sqrt(a * a + b * b)); }), Mat("Water", 1, new Vector4(C.LakeCentre.X, C.LakeCentre.Z, C.LakeRX, C.LakeRZ))); if (lake) lake.SetActive(false); }
            Fleet(); var sm = Mat("Water", 2, Vector4.zero); var pm = Mat("Water", 3, Vector4.zero);
            for (int r = 0; r < 5; r++) { streams[r] = Show("Streams " + r, Ribbons(r), sm); puddles[r] = Show("Puddles " + r, Puddles(r), pm); if (streams[r]) streams[r].SetActive(false); if (puddles[r]) puddles[r].SetActive(false); }
            if (Shots.Running) { string at = ""; foreach (var w in C.Streams) at += w[w.Length / 2] + " "; Debug.Log($"TFD water: spring {C.Spring} y {C.SpringY:0.0}, lake y {C.LakeY:0.0}, {C.Streams.Count} streams {at}, {run.Count} spots"); }
            caustic = Mat("Caustics", 0, Vector4.zero); box = Cube(); if (caustic) for (int i = 0; i < light.Length; i++) { var g = Show("Light " + i, box, caustic); g.SetActive(false); light[i] = g.transform; }
        }
        delegate float DepthAt(float x, float z);
        static Mesh Disc(V2 at, float rx, float rz, float y, int rings, int spokes, DepthAt depth)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>(); v.Add(new Vector3(at.X, y, at.Z)); c.Add(new Color(depth(at.X, at.Z), 0, 0, 0)); uv.Add(Vector2.zero);
            for (int i = 1; i <= rings; i++) for (int j = 0; j < spokes; j++) { float k = i / (float)rings, a = j * Mathf.PI * 2 / spokes, x = at.X + Mathf.Cos(a) * rx * k, z = at.Z + Mathf.Sin(a) * rz * k; v.Add(new Vector3(x, y, z)); c.Add(new Color(depth(x, z), 0, 0, 0)); uv.Add(new Vector2(k, a)); }
            for (int j = 0; j < spokes; j++) { int n = (j + 1) % spokes; t.Add(0); t.Add(1 + n); t.Add(1 + j); for (int i = 0; i < rings - 1; i++) { int a = 1 + i * spokes + j, b = 1 + i * spokes + n, d = a + spokes, e = b + spokes; t.Add(a); t.Add(b); t.Add(d); t.Add(b); t.Add(e); t.Add(d); } }
            return Finish("Pool", v, c, uv, t, .3f);
        }
        static Mesh Finish(string name, List<Vector3> v, List<Color> c, List<Vector2> uv, List<int> t, float tall) { var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(new Vector3(0, tall, 0)); m.bounds = b; m.UploadMeshData(true); return m; }
        static float High(float x, float z, float r) { var C = G.C; return Mathf.Max(C.Ground(x, z), Mathf.Max(Mathf.Max(C.Ground(x + r, z), C.Ground(x - r, z)), Mathf.Max(C.Ground(x, z + r), C.Ground(x, z - r))) - r * .25f); }
        Mesh Ribbons(int region)
        {   // follows the ground downhill, a row of five every metre
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>(); var C = G.C; int id = 0;
            foreach (var s in C.Streams)
            {
                id++; if (s == null || s.Length < 2) continue; var mid = s[s.Length / 2]; if ((int)C.RegionOf(mid.X, mid.Z) != region) continue; float len = 0, seed = Noise.Hash(id, 3); for (int i = 1; i < s.Length; i++) len += (s[i] - s[i - 1]).Len; if (len < 3) continue; int n = Mathf.Min((int)len, 900), row = 0; int seg = 1; float before = 0, segLen = (s[1] - s[0]).Len, prevY = 1e9f;
                for (int k = 0; k <= n; k++)
                {
                    float at = len * k / n; while (seg < s.Length - 1 && at > before + segLen) { before += segLen; seg++; segLen = (s[seg] - s[seg - 1]).Len; } var p = V2.Lerp(s[seg - 1], s[seg], segLen < 1e-4f ? 0 : Mathf.Clamp01((at - before) / segLen)); var d = (s[Mathf.Min(seg + (at - before > segLen * .5f ? 1 : 0), s.Length - 1)] - s[Mathf.Max(seg - 1 - (at - before < segLen * .5f ? 1 : 0), 0)]).Unit; var side = d.Right;
                    p += side * ((Noise.Value(at * .13f, id * 7.7f, 5) - .5f) * 1.6f); float half = Mathf.Lerp(.55f, 1.55f, Mathf.Sqrt(at / len)) * (.8f + .5f * Noise.Value(at * .21f, id * 3.1f, 9)); float cy = C.Ground(p.X, p.Z), drop = prevY > 1e8f ? 0 : Mathf.Max(0, prevY - cy); prevY = cy; float steep = Mathf.Clamp01(drop * 2.2f), ends = Mathf.Clamp01(at * .25f) * Mathf.Clamp01((len - at) * .25f);
                    for (int j = 0; j < 5; j++) { float a = (j - 2) * .5f; var q = p + side * (a * half); float y = Mathf.Lerp(C.Ground(q.X, q.Z), cy, .35f); y = Mathf.Max(y, C.Ground(q.X, q.Z) - .04f) + .07f - Mathf.Abs(a) * .045f; v.Add(new Vector3(q.X, y, q.Z)); c.Add(new Color(1, steep, seed, ends)); uv.Add(new Vector2(a / Mathf.Max(.05f, ends), at)); }
                    if (row > 0) { int b = v.Count - 10; for (int j = 0; j < 4; j++) { t.Add(b + j); t.Add(b + 5 + j); t.Add(b + j + 1); t.Add(b + j + 1); t.Add(b + 5 + j); t.Add(b + 6 + j); } } row++;
                    if (k % 7 == 3) { run.Add(new Vector3(p.X, cy + .05f, p.Z)); runRegion.Add(region); }
                }
            }
            return Finish("Streams", v, c, uv, t, .5f);
        }
        Mesh Puddles(int region)
        {   // in the dips along the kerbs, where the water stands after the snow
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>(); var C = G.C; if (C.Roads != null) foreach (var r in C.Roads)
            {
                if (r == null || r.Pts == null || r.Pts.Length < 2 || r.Surface is Surf.Ice or Surf.Grass) continue;
                for (float s = 5; s < r.Length - 5; s += 6 + 13 * Noise.Hash((int)s, r.Id, 71))
                {
                    var p = r.At(s); if ((int)C.RegionOf(p.X, p.Z) != region) continue; var d = r.Dir(s); float h = Noise.Hash((int)(s * 3), r.Id, 5), side = h < .5f ? -1 : 1, seed = Noise.Hash((int)(s * 7), r.Id, 9); p += d.Right * (side * r.HalfWidth * Mathf.Lerp(.35f, .92f, Noise.Hash((int)s, r.Id, 33))); float rx = .5f + 1.1f * seed, rz = rx * (1.3f + h * 1.4f); float y = C.Ground(p.X, p.Z), rough = 0; int b0 = v.Count; const int S = 14;
                    for (int j = 0; j < 4; j++) { var q = p + V2.Dir(j * 1.5708f) * rx; rough = Mathf.Max(rough, Mathf.Abs(C.Ground(q.X, q.Z) - y)); } if (rough > .22f || v.Count > 60000) continue;
                    v.Add(new Vector3(p.X, y + .03f, p.Z)); c.Add(new Color(1, 0, seed, 0)); uv.Add(new Vector2(0, seed));
                    for (int ring = 1; ring <= 2; ring++) for (int j = 0; j < S; j++) { float a = j * Mathf.PI * 2 / S, k = ring * .5f; var q = p + d.Right * (Mathf.Cos(a) * rx * k) + d * (Mathf.Sin(a) * rz * k); v.Add(new Vector3(q.X, C.Ground(q.X, q.Z) + .03f, q.Z)); c.Add(new Color(1 - k, 0, seed, 0)); uv.Add(new Vector2(k, seed)); }
                    for (int j = 0; j < S; j++) { int n = (j + 1) % S, a = b0 + 1 + j, b = b0 + 1 + n; t.Add(b0); t.Add(a); t.Add(b); t.Add(a); t.Add(a + S); t.Add(b); t.Add(b); t.Add(a + S); t.Add(b + S); }
                }
            }
            // d.Right x d turns the other way round from a disc: make sure they look up
            for (int i = 0; i + 2 < t.Count; i += 3) { Vector3 a = v[t[i]], n = Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a); if (n.y < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); }
            return Finish("Puddles", v, c, uv, t, .3f);
        }
        static Mesh Puffs(Vector3 at, float r, int n)
        {   // each puff is a card that Steam.shader turns to the eye and lets rise: position = where it starts, colour = its own numbers
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < n; i++) { float a = i * 2.39996f, k = Mathf.Sqrt((i + .5f) / n) * r * .85f; var p = at + new Vector3(Mathf.Cos(a) * k, .15f, Mathf.Sin(a) * k); var q = new Color(i / (float)n, Noise.Hash(i, 1), Noise.Hash(i, 2), Noise.Hash(i, 3)); int b = v.Count; for (int j = 0; j < 4; j++) { v.Add(p); c.Add(q); uv.Add(new Vector2(j & 1, j >> 1)); } t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b + 1); t.Add(b + 2); t.Add(b + 3); }
            var m = Finish("Steam", v, c, uv, t, 0); m.bounds = new Bounds(at + Vector3.up * 4, new Vector3(r * 2 + 8, 12, r * 2 + 8)); return m;
        }
        static Mesh Cube()
        {
            var v = new Vector3[8]; for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) - .5f, ((i >> 1) & 1) - .5f, ((i >> 2) & 1) - .5f); var m = new Mesh { name = "Box", hideFlags = HideFlags.HideAndDontSave }; m.vertices = v;
            var t = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }; for (int i = 0; i < t.Length; i += 3) if (Vector3.Dot(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); m.triangles = t; m.RecalculateBounds(); return m;
        }

        struct Afloat { public Transform T; public int Site; public Vector3 At; public Quaternion Turn; public bool Boat, Held; }
        Afloat[] afloat = System.Array.Empty<Afloat>(); static readonly int Isle = Shader.PropertyToID("_TF_Isle"), IsleN = Shader.PropertyToID("_TF_IsleN");
        void Fleet()
        {   // the boats of Spoon Mere, and the ice huts, each of which keeps a floe of its own
            var C = G.C; var l = new List<Afloat>(); var isle = new Vector4[6]; int n = 0; if (C.Sites != null && C.LakeRX > 1) foreach (var s in C.Sites)
            {
                float a = (s.Pos.X - C.LakeCentre.X) / C.LakeRX, b = (s.Pos.Z - C.LakeCentre.Z) / C.LakeRZ; if (a * a + b * b > .98f) continue; bool boat = s.Kind == SiteKind.Boat; if (!boat && s.Kind != SiteKind.IceHut && s.Kind != SiteKind.Kiosk) continue; l.Add(new Afloat { Site = s.Id, Boat = boat }); if (!boat && n < 6) isle[n++] = new Vector4(s.Pos.X, s.Pos.Z, 4.4f, 0);
            }
            afloat = l.ToArray(); Shader.SetGlobalVectorArray(Isle, isle); Shader.SetGlobalInteger(IsleN, n);
        }
        void Bob()
        {
            if (!G.World) return; float open = LakeOpen; for (int i = 0; i < afloat.Length; i++)
            {
                ref var f = ref afloat[i]; if (!f.Held) { if (open <= 0) continue; var g = G.World.SiteObject(f.Site); if (!g) continue; f.T = g.transform; f.At = f.T.position; f.Turn = f.T.rotation; f.Held = true; } if (!f.T) { f.Held = false; continue; }
                float up = f.Boat ? Level(f.At.x, f.At.z) - .16f - f.At.y : (Level(f.At.x, f.At.z) - f.At.y) * .9f; f.T.SetPositionAndRotation(f.At + Vector3.up * (up * open), Quaternion.Slerp(Quaternion.identity, Lean(f.At.x, f.At.z), open * (f.Boat ? 1 : .35f)) * f.Turn); if (open <= 0) f.Held = false;
            }
        }
        void LateUpdate()
        {
            if (!G.Boot || G.C == null || G.C.Heights == null) return; if (!built) Build(); float dt = Mathf.Min(Time.deltaTime, .05f); clock += dt * (Boot.Reduced ? .5f : 1); if (clock > 3600) clock -= 3600;
            // which regions run with water: what the rules say, eased, unless somebody sets it by hand
            var s = G.R != null ? G.R.S : null; for (int r = 0; r < 5; r++) { bool done = s != null && s.Thawed != null && r < s.Thawed.Length && s.Thawed[r]; thaw[r] = Mathf.MoveTowards(thaw[r], done ? 1 : 0, dt * (Shots.Running || Time.frameCount < 10 ? 99 : done ? .12f : 1)); On(streams[r], thaw[r] > .01f); On(puddles[r], thaw[r] > .01f); } lakeThaw = Here(G.C.LakeCentre.X, G.C.LakeCentre.Z, 1); On(lake, lakeThaw > .02f);
            var cam = G.Eye && G.Eye.Cam ? G.Eye.Cam : Camera.main; if (!cam) return; int q = G.Look ? G.Look.Tier : 2; if (cam != eye || q != tier) { eye = cam; tier = q; through = q > 0; var u = cam.GetUniversalAdditionalCameraData(); u.requiresDepthOption = CameraOverrideOption.On; u.requiresColorOption = through ? CameraOverrideOption.On : CameraOverrideOption.Off; foreach (var m in mats) if (m && m.HasProperty(Clear)) m.SetFloat(Clear, through ? 1 : 0); }
            Spots(cam.transform.position); Bob();
        }
        /// <summary>Spring at one spot, the way the shaders see it.</summary>
        float Here(float x, float z, int region) => G.Land ? Mathf.Min(G.Land.ThawAt(x, z), thaw[region] > 0 ? 1 : 0) : thaw[region];
        static void On(GameObject g, bool on) { if (g && g.activeSelf != on) g.SetActive(on); }
        void Spots(Vector3 p)
        {   // the nearest wet places, for the light they throw
            int n = 0; var C = G.C; bool lit = Mirror.Tech(8); if (C.SpringR > .1f && Sq(p, C.Spring.X, C.Spring.Z) < 140 * 140) wet[n++] = new Vector4(C.Spring.X, C.SpringY, C.Spring.Z, C.SpringR);
            if (LakeOpen > .3f)
            {   // the bit of shore nearest the truck
                var t = G.Truck ? G.Truck.Pos : new V2(p.x, p.z); float a = (t.X - C.LakeCentre.X) / C.LakeRX, b = (t.Z - C.LakeCentre.Z) / C.LakeRZ, l = Mathf.Sqrt(a * a + b * b); if (l > .01f && l < 1.7f) { float k = .97f / l; float x = C.LakeCentre.X + a * k * C.LakeRX, z = C.LakeCentre.Z + b * k * C.LakeRZ; if (Sq(p, x, z) < 90 * 90) wet[n++] = new Vector4(x, C.LakeY + .1f, z, 5); }
            }
            int first = n; for (int i = 0; i < run.Count; i++)
            {   // keep the nearest, sorted
                if (thaw[runRegion[i]] <= 0) continue; var w = run[i]; float d = Sq(p, w.x, w.z); if (d > 45 * 45 || (n == 8 && d >= far[7]) || Here(w.x, w.z, runRegion[i]) < .5f) continue; int at = n < 8 ? n++ : 7; while (at > first && far[at - 1] > d) { wet[at] = wet[at - 1]; far[at] = far[at - 1]; at--; } wet[at] = new Vector4(w.x, w.y, w.z, 1.1f); far[at] = d;
            }
            if (!lit) n = 0; bool lay = caustic && lit; Shader.SetGlobalVectorArray(Wet, wet); Shader.SetGlobalVector(WetN, new Vector4(n, lay ? 1 : 0, 1.15f, clock * 1.15f));
            for (int i = 0; i < light.Length; i++) { var g = light[i]; if (!g) continue; bool on = lay && i < n; if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on); if (on) { var w = wet[i]; float r = (w.w + 3.5f) * 2; g.SetPositionAndRotation(new Vector3(w.x, w.y + .2f, w.z), Quaternion.identity); g.localScale = new Vector3(r, 7, r); } }
        }
        static float Sq(Vector3 p, float x, float z) { x -= p.x; z -= p.z; return x * x + z * z; }
    }
}
