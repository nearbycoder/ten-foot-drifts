using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace TenFoot
{
    /// <summary>
    /// Light you can see in the air. One walk from the eye through the haze at half size: at every step it asks the shadow map whether the sun gets there, and how much of the headlights does. Pines, chimneys and the truck cut real shafts out of it.
    /// Hands its pass to the renderer of the eye by itself, so the pipeline asset needs no feature. Windows and street lamps get soft shapes: Shafts.Window, Shafts.Cone.
    /// </summary>
    public class Shafts : MonoBehaviour
    {
        public static Shafts I { get; private set; }
        static readonly int Par = Shader.PropertyToID("_TF_Shaft"), Beam = Shader.PropertyToID("_TF_Beam"), BeamCol = Shader.PropertyToID("_TF_BeamCol"), Tint = Shader.PropertyToID("_Tint"), Form = Shader.PropertyToID("_Form");
        static readonly int Lamp = Shader.PropertyToID("_TF_Lamp"), LampCol = Shader.PropertyToID("_TF_LampCol"), LampN = Shader.PropertyToID("_TF_LampN"), ConeAt = Shader.PropertyToID("_TF_Cone"), ConeCol = Shader.PropertyToID("_TF_ConeCol"), ConeN = Shader.PropertyToID("_TF_ConeN"); readonly List<Vector4> lp = new(24), lc = new(24); readonly Vector4[] ca = new Vector4[8], cc = new Vector4[8];
        Shader shade; Material m; Walk pass; float clock; bool hooked; static readonly Dictionary<Color, Material> tints = new(); static readonly Dictionary<Vector4, Mesh> shapes = new();
        /// <summary>For the graphics lab and for scenes that want a clear view.</summary>
        public bool Hidden;

        void Awake()
        {
            if (I && I != this) { Destroy(this); return; } I = this; shade = Resources.Load<Shader>("Shaders/Shafts"); if (!shade || !shade.isSupported) { Debug.LogWarning("TFD shafts: shader missing or not supported"); return; }
            m = new Material(shade) { hideFlags = HideFlags.HideAndDontSave }; pass = new Walk { requiresIntermediateTexture = true, renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, M = m }; RenderPipelineManager.beginCameraRendering += Begin; hooked = true;
        }
        void OnDestroy() { if (hooked) RenderPipelineManager.beginCameraRendering -= Begin; if (I == this) { I = null; foreach (var a in tints.Values) Destroy(a); foreach (var a in shapes.Values) Destroy(a); tints.Clear(); shapes.Clear(); } if (m) Destroy(m); }
        public void Init() { } public void Step(float dt) { }
        void LateUpdate()
        {
            clock += Mathf.Min(Time.deltaTime, .05f) * (Boot.Reduced ? .4f : 1); if (clock > 3600) clock -= 3600; int t = G.Look ? G.Look.Tier : 2; bool web = Application.platform == RuntimePlatform.WebGLPlayer || Application.isMobilePlatform;
            int sun = t switch { 0 => 0, 1 => 10, 2 => web ? 14 : 20, _ => 28 }, beam = t switch { 0 => 6, 1 => 8, 2 => 12, _ => 16 }; Shader.SetGlobalVector(Par, new Vector4(sun, beam, 120, clock)); Lamps(t == 0 ? 3 : t == 1 ? 5 : 8);
        }
        void Lamps(int most)
        {   // of the lamps that Look has picked, the ones that hang high over a road
            int n = 0; Shader.GetGlobalVectorArray(Lamp, lp); Shader.GetGlobalVectorArray(LampCol, lc); int all = Mathf.Min(Shader.GetGlobalInteger(LampN), Mathf.Min(lp.Count, lc.Count)); if (G.C != null && G.C.Heights != null && G.Boot && G.Boot.Mode != Mode.Depot)
                for (int i = 0; i < all && n < most; i++) { var a = lp[i]; if (a.w < 11 || a.x < 1 || a.z < 1 || a.x > County.Size - 1 || a.z > County.Size - 1) continue; float h = a.y - G.Floor(a.x, a.z); if (h < 2.6f || h > 14) continue; a.w = h; ca[n] = a; float k = n < most - 1 ? 1 : .5f; cc[n] = lc[i] * k; n++; }
            Shader.SetGlobalVectorArray(ConeAt, ca); Shader.SetGlobalVectorArray(ConeCol, cc); Shader.SetGlobalInteger(ConeN, n);
        }
        void Begin(ScriptableRenderContext _, Camera c)
        {
            if (Hidden || !m || !G.Eye || c != G.Eye.Cam || !Mirror.Tech(10) || !G.Boot || G.Boot.Mode == Mode.Map) return; var r = c.GetUniversalAdditionalCameraData().scriptableRenderer; if (r == null) return;
            pass.Div = G.Look && G.Look.Tier < 1 ? 4 : 2; pass.ConfigureInput(ScriptableRenderPassInput.Depth); r.EnqueuePass(pass);
        }

        class Walk : ScriptableRenderPass
        {
            public Material M; public int Div = 2; class Data { public Material M; public TextureHandle Src; public int Pass; } static readonly Vector4 whole = new(1, 1, 0, 0);
            static readonly BaseRenderFunc<Data, RasterGraphContext> draw = (q, x) => { if (q.Src.IsValid()) Blitter.BlitTexture(x.cmd, q.Src, whole, q.M, q.Pass); else Blitter.BlitTexture(x.cmd, whole, q.M, q.Pass); };
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid() || !res.activeColorTexture.IsValid()) return; int w = Mathf.Max(32, cam.cameraTargetDescriptor.width / Div), h = Mathf.Max(32, cam.cameraTargetDescriptor.height / Div);
                var d = new TextureDesc(w, h) { format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Shafts" }; var a = g.CreateTexture(d); d.name = "Shafts soft"; var b = g.CreateTexture(d);
                Step(g, "Shafts walk", TextureHandle.nullHandle, a, 0, res); Step(g, "Shafts soften", a, b, 1, res); Step(g, "Shafts lay", b, res.activeColorTexture, 2, res);
            }
            void Step(RenderGraph g, string n, TextureHandle src, TextureHandle to, int p, UniversalResourceData res)
            {
                using var b = g.AddRasterRenderPass<Data>(n, out var d, "Shafts.cs", 0); d.M = M; d.Src = src; d.Pass = p; if (src.IsValid()) b.UseTexture(src); b.UseTexture(res.cameraDepthTexture); if (p == 0 && res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to, 0, p == 2 ? AccessFlags.ReadWrite : AccessFlags.Write); b.SetRenderFunc(draw);
            }
        }

        // ---------------------------------------------------------------- shapes
        static Material Skin(Color c, bool withLife, float byDay)
        {
            c.a = Mathf.Clamp01(c.a); var key = c; key.a = c.a + (withLife ? 2 : 0) + Mathf.Round(byDay * 8) * 4; if (tints.TryGetValue(key, out var x) && x) return x; var s = I && I.shade ? I.shade : Resources.Load<Shader>("Shaders/Shafts"); if (!s) return null; x = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; x.SetColor(Tint, c); x.SetVector(Form, new Vector4(withLife ? 1 : 0, byDay, 0, 0)); tints[key] = x; return x;
        }
        static GameObject Put(string name, Transform parent, Vector3 at, Quaternion turn, Mesh mesh, Material mat)
        {
            if (!mat) return null; var g = new GameObject(name) { layer = 1 }; if (parent) g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(at, turn); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g;
        }
        /// <summary>A soft cone of light, for street lamps and torches: from at towards dir, radius r0 at the lamp and r1 at the far end. alpha = strength. withLife: only shines where people are back (the life of the region). byDay 0..1: how much of it is left in daylight. Static ones with the same sizes share a mesh and a material.</summary>
        public static GameObject Cone(Vector3 at, Vector3 dir, float r0, float r1, float length, Color colour, Transform parent = null, bool withLife = false, float byDay = 0)
        {
            var key = new Vector4(r0, r1, length, -1); if (!shapes.TryGetValue(key, out var x) || !x) shapes[key] = x = Tube(16, length, (a, k) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Lerp(r0, r1, k)); return Put("Light cone", parent, at, Turn(dir), x, Skin(colour, withLife, byDay));
        }
        /// <summary>The light that falls out of a window (or in through one): a box of size at, spreading a little along dir.</summary>
        public static GameObject Window(Vector3 at, Vector3 dir, Vector2 size, float length, Color colour, Transform parent = null, bool withLife = true, float byDay = .15f)
        {
            var key = new Vector4(size.x, size.y, length, 1); if (!shapes.TryGetValue(key, out var x) || !x) shapes[key] = x = Tube(20, length, (a, k) => { float c = Mathf.Cos(a), s = Mathf.Sin(a), e = .55f; return new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * size.x * .5f, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * size.y * .5f) * (1 + k * .7f); }); return Put("Window light", parent, at, Turn(dir), x, Skin(colour, withLife, byDay));
        }
        static Quaternion Turn(Vector3 d) => d.sqrMagnitude < 1e-6f ? Quaternion.identity : Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .95f ? Vector3.forward : Vector3.up);
        static Mesh Tube(int sides, float length, System.Func<float, float, Vector2> at)
        {
            const int R = 5; var v = new Vector3[(sides + 1) * R]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var t = new int[sides * (R - 1) * 6]; int q = 0;
            for (int i = 0; i < R; i++) for (int j = 0; j <= sides; j++) { float k = i / (R - 1f), a = j * Mathf.PI * 2 / sides; var p = at(a, k); int o = i * (sides + 1) + j; v[o] = new Vector3(p.x, p.y, k * length); var e = at(a + .05f, k) - at(a - .05f, k); n[o] = new Vector3(e.y, -e.x, 0).normalized; uv[o] = new Vector2(k, .37f); }
            for (int i = 0; i < R - 1; i++) for (int j = 0; j < sides; j++) { int a = i * (sides + 1) + j, b = a + sides + 1; t[q++] = a; t[q++] = b; t[q++] = a + 1; t[q++] = a + 1; t[q++] = b; t[q++] = b + 1; }
            var m = new Mesh { name = "Light shape", hideFlags = HideFlags.HideAndDontSave, vertices = v, normals = n, uv = uv, triangles = t }; m.RecalculateBounds(); return m;
        }
    }
}
