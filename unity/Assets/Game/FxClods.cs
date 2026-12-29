using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>Lumps of snow: they arc, bounce, roll, lie about for a bit and sink in. Two shapes, two instanced draws.</summary>
    public sealed class FxClods
    {
        struct Clod { public Vector3 At, Vel, Axis; public float Turn, Size, Age, Life; public bool Rest; public byte Shape; }
        Clod[] c; int n; readonly Matrix4x4[][] mats = { new Matrix4x4[256], new Matrix4x4[256] }; readonly int[] count = new int[2]; readonly Mesh[] mesh = new Mesh[2]; readonly Vector3[] mid = new Vector3[2]; readonly float[] unit = new float[2]; readonly Material mat; readonly FxPool air; int marks;
        public int Count => n;
        public FxClods(Material m, FxPool pool, int cap)
        {
            mat = m; air = pool; Resize(cap); string[] names = { "snow_lump", "snow_chunk_b" };
            for (int i = 0; i < 2; i++) { Mesh q = null; try { if (Models.Has(names[i])) q = Models.Get(names[i]); } catch (System.Exception e) { Debug.LogWarning("fx: " + names[i] + " " + e.Message); } if (q == null) q = Lump(i * 7 + 3); mesh[i] = q; var b = q.bounds; mid[i] = b.center; unit[i] = 1 / Mathf.Max(.01f, Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z))); }
        }
        public void Resize(int cap) { cap = Mathf.Clamp(cap, 16, 500); if (c != null && c.Length == cap) return; var o = c; c = new Clod[cap]; if (o != null) { n = Mathf.Min(n, cap); System.Array.Copy(o, c, n); } }
        /// <summary>A lump made here, for when the workshop's is not in: a ball pushed about by noise.</summary>
        static Mesh Lump(int seed)
        {
            const int W = 12, H = 8; var p = new Vector3[(W + 1) * (H + 1)]; var t = new int[W * H * 6]; int q = 0;
            for (int y = 0; y <= H; y++) for (int x = 0; x <= W; x++) { float a = (x % W) * 6.2831853f / W, b = y * Mathf.PI / H; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); float r = .72f + .55f * (Noise.Fbm(d.x * 1.7f + 9 + seed, d.y * 1.7f + d.z * 2.3f + 5, 3, seed) - .5f) * 1.6f; p[y * (W + 1) + x] = d * r; }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * (W + 1) + x; t[q++] = i; t[q++] = i + 1; t[q++] = i + W + 1; t[q++] = i + 1; t[q++] = i + W + 2; t[q++] = i + W + 1; }
            var m = new Mesh { name = "lump", vertices = p, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        public void Add(Vector3 at, Vector3 vel, float size, float life = 5)
        {
            int i; if (n < c.Length) i = n++; else { i = (int)(air.R() * n); if (i >= n) i = n - 1; }
            c[i] = new Clod { At = at, Vel = vel, Size = size, Life = life * air.R(.7f, 1.3f), Axis = air.Ball().normalized, Turn = air.R(0, 360), Shape = (byte)(air.R() < .6f ? 0 : 1) }; if (c[i].Axis == Vector3.zero) c[i].Axis = Vector3.right;
        }
        public void Step(float dt)
        {
            marks = 0;
            for (int i = n - 1; i >= 0; i--)
            {
                ref var k = ref c[i]; k.Age += dt; if (!(k.Age < k.Life) || float.IsNaN(k.At.x)) { n--; if (i < n) c[i] = c[n]; continue; } if (k.Rest) continue;
                k.Vel.y -= 9.81f * dt; k.At += k.Vel * dt; float flat = Mathf.Sqrt(k.Vel.x * k.Vel.x + k.Vel.z * k.Vel.z); k.Turn += dt * (60 + flat * 57 / Mathf.Max(k.Size, .05f) * .6f); float top = G.Top(k.At.x, k.At.z) + k.Size * .55f;
                if (k.At.y < top)
                {
                    float deep = G.Snow.Depth(k.At.x, k.At.z), hit = -k.Vel.y; k.At.y = top; bool soft = deep > .15f;
                    if (soft && hit > 2.2f)
                    {   // thumps into it and stays, with a puff and a dent
                        if (air.Full < .8f) { ref var m = ref air.Add(Puff.Powder, k.At, new Vector3(k.Vel.x * .15f, .8f, k.Vel.z * .15f), k.Size * 1.8f, .6f); m.Grow = 1.2f; m.Col.a = 150; }
                        if (marks == 0 && k.Size > .11f && G.C.OwnerAt(k.At.x, k.At.z) == 0 && air.R() < .35f) { marks++; G.Snow.Add(new V2(k.At.x, k.At.z), Mathf.Max(.3f, k.Size * 1.6f), -Mathf.Min(.10f, deep * .3f)); k.At.y -= k.Size * .3f; }
                        k.Vel *= .12f; if (air.R() < .7f) { k.Rest = true; continue; }
                    }
                    k.Vel.y = hit * (soft ? .12f : .34f); if (k.Vel.y < .35f) k.Vel.y = 0; var a = Vector3.Cross(Vector3.up, k.Vel); if (a.sqrMagnitude > .01f) k.Axis = a.normalized; float drag = Mathf.Exp(-(soft ? 5 : 1.6f) * dt) * (hit > 1 ? .82f : 1); k.Vel.x *= drag; k.Vel.z *= drag; if (flat < .25f && k.Vel.y == 0) k.Rest = true;
                }
            }
        }
        public void Draw(Camera cam, bool shadows)
        {
            if (n == 0) return; count[0] = count[1] = 0; Vector3 e = cam.transform.position;
            for (int i = 0; i < n; i++) { ref var k = ref c[i]; int s = k.Shape; if (count[s] >= 256 || (k.At - e).sqrMagnitude > 120 * 120) continue; float left = Mathf.Clamp01((k.Life - k.Age) * 1.2f), z = k.Size * unit[s] * Mathf.Lerp(.35f, 1, left); var q = Quaternion.AngleAxis(k.Turn, k.Axis); mats[s][count[s]++] = Matrix4x4.TRS(k.At + Vector3.down * (k.Size * .8f * (1 - left)) - q * (mid[s] * z), q, new Vector3(z, z, z)); }
            var rp = new RenderParams(mat) { worldBounds = new Bounds(e, new Vector3(260, 260, 260)), shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true };
            for (int s = 0; s < 2; s++) if (count[s] > 0 && mesh[s] != null) Graphics.RenderMeshInstanced(rp, mesh[s], 0, mats[s], count[s]);
        }
    }
}
