using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>The bow wave. Sixteen springs across the blade; Bow.shader makes the snow out of them. One of these for Maureen, and a few plain ones for the drivers.</summary>
    public sealed class FxBow
    {
        const int K = 16; readonly float[] h = new float[K], hv = new float[K], d = new float[K], goal = new float[K]; readonly Vector4[] vh = new Vector4[4], vd = new Vector4[4]; readonly Material core; readonly Material[] shell; readonly GameObject go; readonly MeshRenderer[] rs; readonly Mesh mesh;
        static readonly int At = Shader.PropertyToID("_BowAt"), A = Shader.PropertyToID("_BowA"), B = Shader.PropertyToID("_BowB"), C = Shader.PropertyToID("_BowC"), Hs = Shader.PropertyToID("_BowH"), Ds = Shader.PropertyToID("_BowD"), Os = Shader.PropertyToID("_BowO"); /// <summary>Where a chute opens, in the space of the blade: right, up, forwards.</summary>
        public Vector3 Mouth = new(.72f, 2.3f, 0);
        // where it is, for the spray
        public Vector3 Pos; public float Yaw, Half, Sweep, Vee, Side, Speed, Throw, Much, Board, Curl; public int Kind; float flow, slide, sin, cos;
        public float Crest(float s) { float t = Mathf.Clamp01(s * .5f + .5f) * 14.999f; int i = (int)t; return Mathf.Lerp(h[i], h[i + 1], t - i); }
        public float Deep(float s) { float t = Mathf.Clamp01(s * .5f + .5f) * 14.999f; int i = (int)t; return Mathf.Lerp(d[i], d[i + 1], t - i); }

        public static Mesh Grid(int blade, int air, int curl)
        {
            int w = blade + 2 * air, ht = curl; var p = new Vector3[(w + 1) * (ht + 1)]; var t = new int[w * ht * 6]; int q = 0;
            for (int y = 0; y <= ht; y++) for (int x = 0; x <= w; x++) { float u = x < air ? -2 + x / (float)air : x > air + blade ? 1 + (x - air - blade) / (float)air : -1 + 2 * (x - air) / (float)blade; p[y * (w + 1) + x] = new Vector3(u, y / (float)ht, 0); }
            for (int y = 0; y < ht; y++) for (int x = 0; x < w; x++) { int i = y * (w + 1) + x; t[q++] = i; t[q++] = i + w + 1; t[q++] = i + 1; t[q++] = i + 1; t[q++] = i + w + 1; t[q++] = i + w + 2; }
            var m = new Mesh { name = "bow", vertices = p, triangles = t }; m.bounds = new Bounds(Vector3.zero, new Vector3(80, 40, 80)); return m;
        }
        public FxBow(Transform parent, Shader sh, Mesh grid, int shells, bool shadow)
        {
            mesh = grid; go = new GameObject("Bow"); go.transform.SetParent(parent, false); core = new Material(sh) { renderQueue = 2980 }; core.SetFloat("_ZW", 1); core.SetFloat("_Shell", 0); shell = new Material[shells]; rs = new MeshRenderer[shells + 1];
            for (int i = 0; i <= shells; i++) { var m = core; if (i > 0) { m = shell[i - 1] = new Material(sh) { renderQueue = 2980 + i }; m.SetFloat("_ZW", 0); m.SetFloat("_Shell", i); } var o = new GameObject(i == 0 ? "sheet" : "haze"); o.transform.SetParent(go.transform, false); o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = rs[i] = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = i == 0 && shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            go.SetActive(false);
        }
        public void Shells(int n) { for (int i = 1; i < rs.Length; i++) rs[i].enabled = i <= n; }
        public void Hide() { Much = 0; go.SetActive(false); }
        /// <summary>From the space of the blade (right, up from the floor, forwards) to the world.</summary>
        public Vector3 World(float x, float y, float z) { float wx = Pos.x + x * cos + z * sin, wz = Pos.z + z * cos - x * sin; return new Vector3(wx, Mathf.Lerp(Pos.y, G.Floor(wx, wz), .7f) + y, wz); }
        public Vector3 Turn(float x, float y, float z) => new(x * cos + z * sin, y, z * cos - x * sin);
        /// <summary>How far back the edge is at s (-1 left .. 1 right).</summary>
        public float Back(float s) => Mathf.Lerp(Mathf.Max(s * Side, -1) * Half * Sweep, Mathf.Abs(s) * Half * .84f - .3f, Vee);
        /// <summary>The lip of the curl at s.</summary>
        public Vector3 Lip(float s, out float height) { float H = Crest(s), D = Deep(s), size = (.30f + .52f * H) * Much; height = Mathf.Max(D, D + (H - D) * .95f); return World(s * Half, height, .06f + size * Mathf.Lerp(.5f, .95f, Curl) - Back(s)); }

        /// <param name="side">-1 left, 0 both, 1 right</param>
        public void Step(float dt, Vector3 at, float yaw, float speed, float half, float sweep, float vee, float side, float cast, float bite, float board, int kind, float l, float c, float r)
        {
            Pos = at; Yaw = yaw; Half = half; Sweep = sweep; Vee = vee; Side = side; Throw = cast; Kind = kind; Board = board; sin = Mathf.Sin(yaw); cos = Mathf.Cos(yaw); Speed = speed; float go01 = Mth.Smooth(.25f, 3.2f, speed), sum = 0, any = Mathf.Max(l, Mathf.Max(c, r));
            for (int i = 0; i < K; i++)
            {
                float s = i / 15f * 2 - 1; var w = World(s * half, 0, .45f - Back(s)); float met = s < 0 ? Mathf.Lerp(c, l, -s) : Mathf.Lerp(c, r, s), deep = G.Snow.Depth(w.x, w.z); deep = Mathf.Max(Mathf.Min(deep, bite * 1.35f + .4f), met * .8f); if (!(deep >= 0)) deep = 0; d[i] = Mathf.Lerp(d[i], deep, 1 - Mathf.Exp(-14 * dt));
                float to = side == 0 ? Mathf.Abs(s) : s * side * .5f + .5f, fat = Mathf.Sqrt(Mathf.Min(deep, 4)); goal[i] = deep < .025f ? 0 : deep + (.14f + .26f * fat + (.030f + .024f * fat) * Mathf.Min(speed, 14)) * go01 * (.62f + .66f * to) + board * .12f * go01; sum += Mathf.Clamp01(deep * 6);
            }
            float want = go01 * Mathf.Clamp01(sum / K * 1.6f) * (any > .01f ? 1 : .55f); Much += (want - Much) * (1 - Mathf.Exp(-(want > Much ? 9 : 3.6f) * dt)); if (!(Much > .012f)) { Much = Mathf.Max(0, Much); if (float.IsNaN(Much)) Much = 0; if (go.activeSelf) go.SetActive(false); if (want < .01f) { for (int i = 0; i < K; i++) { h[i] *= .8f; hv[i] = 0; } return; } }
            for (float left = dt; left > 1e-5f;)
            {
                float q = Mathf.Min(left, .012f); left -= q;
                for (int i = 0; i < K; i++) { float nb = (h[Mathf.Max(i - 1, 0)] + h[Mathf.Min(i + 1, K - 1)]) * .5f; hv[i] += ((goal[i] - h[i]) * 120 + (nb - h[i]) * 70 - hv[i] * 12.5f) * q; h[i] = Mathf.Clamp(h[i] + hv[i] * q, 0, 6); if (float.IsNaN(h[i])) { h[i] = goal[i] = 0; hv[i] = 0; } }
            }
            Curl += (Mathf.Clamp01(speed / 5.5f) - Curl) * (1 - Mathf.Exp(-4 * dt)); flow = Mathf.Repeat(flow + (speed * .95f + .25f * go01) * dt, 200); slide = Mathf.Repeat(slide + speed * .55f * dt, 200);
            for (int i = 0; i < 4; i++) { vh[i] = new Vector4(h[i * 4], h[i * 4 + 1], h[i * 4 + 2], h[i * 4 + 3]); vd[i] = new Vector4(d[i * 4], d[i * 4 + 1], d[i * 4 + 2], d[i * 4 + 3]); }
            Set(core); for (int i = 0; i < shell.Length; i++) if (rs[i + 1].enabled) Set(shell[i]); go.transform.position = Pos; if (!go.activeSelf) go.SetActive(true);
        }
        void Set(Material m) { m.SetVector(At, new Vector4(Pos.x, Pos.y, Pos.z, Yaw)); m.SetVector(A, new Vector4(Half, Sweep, Vee, Side)); m.SetVector(B, new Vector4(Speed, flow, slide, Throw)); m.SetVector(C, new Vector4(Much, Board, Kind, Curl)); m.SetVector(Os, Mouth); m.SetVectorArray(Hs, vh); m.SetVectorArray(Ds, vd); }
    }
}
