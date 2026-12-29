using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TenFoot
{
    /// <summary>
    /// What the ice, the spring and wet streets see: an ordinary camera turned over below the surface, looking up at the same county. One surface at a time, the nearest one in the picture.
    /// It draws before the eye, at half size, then the picture is turned round once so that everybody can read _TF_Mirror at the screen position of the pixel. _TF_MirrorOn: x how much, y height of the plane, z 1 a street, w 0.
    /// Things on the layers TransparentFX (1) and Water (4) are not in it.
    /// </summary>
    public class Mirror : MonoBehaviour
    {
        public static Mirror I { get; private set; }
        /// <summary>Something is being reflected this frame.</summary>
        public bool On { get; private set; }
        public const int Skip = (1 << 1) | (1 << 4) | (1 << 5);
        static readonly int Tex = Shader.PropertyToID("_TF_Mirror"), At = Shader.PropertyToID("_TF_MirrorOn"), Lab = Shader.PropertyToID("_TF_On");
        static readonly Vector2 flip = new(-1, 1), shift = new(1, 0); static readonly Plane[] planes = new Plane[6]; static readonly List<float> on = new(16);
        Camera c; UniversalAdditionalCameraData u; RenderTexture raw, rt; float bias, level, plane, street; int kind = -1; bool ready, noFlip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ensure()
        {   // Look adds these; if it does not, they add themselves
            if (!G.Boot) return; if (!I) Make<Mirror>(); if (!Water.I) Make<Water>(); if (!Shafts.I) Make<Shafts>();
            static void Make<T>() where T : Component { var g = new GameObject(typeof(T).Name); g.transform.SetParent(G.Boot.transform, false); g.AddComponent<T>(); }
        }
        public void Init() { } public void Step(float dt) { }

        void Awake()
        {
            if (I && I != this) { Destroy(this); return; } I = this; Shader.SetGlobalVector(At, new Vector4(0, -999, 0, 0)); Shader.SetGlobalTexture(Tex, Texture2D.blackTexture);
            var g = new GameObject("Mirror eye"); g.transform.SetParent(transform, false); c = g.AddComponent<Camera>(); c.enabled = false; c.allowHDR = true; c.allowMSAA = false; c.useOcclusionCulling = false;
            u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = false; u.renderShadows = false; u.antialiasing = AntialiasingMode.None; u.requiresDepthOption = CameraOverrideOption.Off; u.requiresColorOption = CameraOverrideOption.Off; u.volumeLayerMask = 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { var l = a.rendererDataList; for (int i = 1; i < l.Length; i++) if (l[i] && l[i].name.Contains("Mirror")) { u.SetRenderer(i); break; } }
            RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; ready = true;
        }
        void OnDestroy() { if (!ready) return; RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; Drop(); Shader.SetGlobalVector(At, new Vector4(0, -999, 0, 0)); if (I == this) I = null; }
        void Drop() { if (c) c.targetTexture = null; if (raw) { raw.Release(); Destroy(raw); } if (rt) { rt.Release(); Destroy(rt); } raw = rt = null; }
        void Begin(ScriptableRenderContext _, Camera q) { if (q != c) return; bias = QualitySettings.lodBias; QualitySettings.lodBias = bias * .35f; }
        void End(ScriptableRenderContext _, Camera q) { if (q != c) return; QualitySettings.lodBias = bias; if (raw && rt) { var was = RenderTexture.active; Graphics.Blit(raw, rt, flip, shift); RenderTexture.active = was; } }

        /// <summary>Is a technique of the graphics lab switched on? True until Look has said anything.</summary>
        public static bool Tech(int k) { if (Time.frameCount != seen) { seen = Time.frameCount; Shader.GetGlobalFloatArray(Lab, on); } return on.Count <= k || on[k] > .5f; } static int seen = -1;

        void LateUpdate()
        {
            Camera eye = G.Eye && G.Eye.Cam ? G.Eye.Cam : Camera.main; On = false; if (!ready) return; if (!eye || !eye.isActiveAndEnabled || G.C == null || G.C.Heights == null) { Off(); return; }
            int tier = G.Look ? G.Look.Tier : 2; bool can = Tech(7) && G.Boot.Mode is not (Mode.Depot or Mode.Map); int want = -1; float y = 0, k = 0, wantStreet = 0;
            if (can)
            {
                var p = eye.transform.position; GeometryUtility.CalculateFrustumPlanes(eye, planes); float far = tier == 0 ? 90 : tier == 1 ? 170 : 280, best = 1e9f; var C = G.C;
                Try(0, new Bounds(new Vector3(C.LakeCentre.X, C.LakeY, C.LakeCentre.Z), new Vector3(C.LakeRX * 2, .4f, C.LakeRZ * 2)), C.LakeRX > 1);
                Try(1, new Bounds(new Vector3(C.Spring.X, C.SpringY, C.Spring.Z), new Vector3(C.SpringR * 2.2f, .4f, C.SpringR * 2.2f)), C.SpringR > .1f);
                void Try(int id, Bounds b, bool real) { if (!real || p.y < b.center.y + .05f) return; float d = Mathf.Sqrt(b.SqrDistance(p)), f = id == 1 ? far * .45f : far; if (d > f || d >= best || !GeometryUtility.TestPlanesAABB(planes, b)) return; best = d; want = id; y = b.center.y; k = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(f * .7f, f, d)); }
                // a street that has been thawed is wet: it shows the houses upside down round the truck
                if (want < 0 && tier >= 2 && G.Truck && G.R != null && G.R.S != null) { var t = G.At(G.Truck.Pos); int r = (int)C.RegionOf(t.x, t.z); if (G.R.S.Thawed != null && r < G.R.S.Thawed.Length && G.R.S.Thawed[r] && Vector3.SqrMagnitude(t - p) < 70 * 70) { if (p.y > t.y + .3f) { want = 2; y = t.y; k = .85f; wantStreet = 1; } } }
            }
            // fades between surfaces instead of jumping
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); if (want != kind) { level = Mathf.MoveTowards(level, 0, dt * 5); if (level <= 0) { kind = want; plane = y; street = wantStreet; } } else { level = Mathf.MoveTowards(level, k, dt * 2.5f); plane = kind == 2 ? Mathf.Lerp(plane, y, 1 - Mathf.Exp(-6 * dt)) : y; }
            if (Time.frameCount < 5 || Shots.Running) { kind = want; level = k; plane = y; street = wantStreet; }
            On = kind >= 0 && level > .001f; if (!On || eye.transform.position.y < plane + .04f) { Off(); return; }

            int w = eye.pixelWidth, h = eye.pixelHeight; int div = tier == 0 ? 4 : tier == 3 ? 1 : 2; if (div == 1 && w > 1920) div = 2; w = Mathf.Clamp(w / div, 64, 2048); h = Mathf.Clamp(h / div, 64, 2048);
            if (!raw || raw.width != w || raw.height != h)
            {
                Drop(); var f = SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
                raw = new RenderTexture(w, h, 24, f) { name = "Mirror raw", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; rt = new RenderTexture(w, h, 0, f) { name = "Mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; raw.Create(); rt.Create(); c.targetTexture = raw; Shader.SetGlobalTexture(Tex, rt);
            }
            Vector3 e = eye.transform.position; var tr = c.transform; tr.SetPositionAndRotation(new Vector3(e.x, 2 * plane - e.y, e.z), Quaternion.LookRotation(Down(eye.transform.forward), Down(eye.transform.up)));
            c.depth = eye.depth - 20; c.clearFlags = eye.clearFlags == CameraClearFlags.Nothing || eye.clearFlags == CameraClearFlags.Depth ? CameraClearFlags.SolidColor : eye.clearFlags; c.backgroundColor = eye.backgroundColor; c.cullingMask = eye.cullingMask & ~Skip; c.fieldOfView = eye.fieldOfView; c.aspect = eye.aspect; c.nearClipPlane = eye.nearClipPlane; c.farClipPlane = tier == 0 ? Mathf.Min(eye.farClipPlane, 400) : eye.farClipPlane; c.ResetProjectionMatrix();
            var m = c.worldToCameraMatrix; Vector3 n = m.MultiplyVector(Vector3.up).normalized, o = m.MultiplyPoint(new Vector3(e.x, plane + (kind == 2 ? .05f : -.02f), e.z)); c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n)));
            c.enabled = true; Shader.SetGlobalVector(At, new Vector4(level, plane, street, 0));
            static Vector3 Down(Vector3 v) => new(v.x, -v.y, v.z);
        }
        void Off() { On = false; if (c && c.enabled) c.enabled = false; Shader.SetGlobalVector(At, new Vector4(0, -999, 0, 0)); }
    }
}
