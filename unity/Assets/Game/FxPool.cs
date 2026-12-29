using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    public enum Puff : byte { Snow, Powder, Glow, Smoke, Flame, Petal, Ring, Mist, Drop }
    /// <summary>One bit of something in the air.</summary>
    public struct Mote
    {
        public Vector3 At, Vel; public float Age, Life, Size, Grow, /* how fast it takes on the wind's speed */ Drag, Fall, Turn, Spin, Seed, Stretch, Glow, Soft, /* share of the wind it follows */ Air; public Color32 Col; public Puff Kind;
    }
    /// <summary>All the motes: a packed array, moved, sorted far to near with buckets and written into one mesh. No garbage, no ParticleSystem.</summary>
    public sealed class FxPool
    {
        [StructLayout(LayoutKind.Sequential)] struct Vtx { public Vector4 P; public Color32 C; public Vector4 A, B, D; }
        static readonly VertexAttributeDescriptor[] Fmt = { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4) };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        const int Buckets = 256;
        public Mote[] M; public int N; public int Cap => M.Length; /// <summary>0 empty .. 1 full: emitters ease off as it fills.</summary>
        public float Full => N / (float)M.Length;
        Vtx[] v; int[] next, head = new int[Buckets]; readonly Mesh mesh; readonly GameObject go; int drawn = -1; uint rng = 0x9E3779B9;
        public float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; }
        public float R(float a, float b) => a + (b - a) * R();
        public Vector3 Ball(float r = 1) { float z = R(-1, 1), a = R(0, 6.2831853f), q = Mathf.Sqrt(Mathf.Max(0, 1 - z * z)), k = r * Mathf.Pow(R(), .3333f); return new Vector3(Mathf.Cos(a) * q * k, z * k, Mathf.Sin(a) * q * k); }

        public FxPool(Transform parent, Material mat, int cap)
        {
            mesh = new Mesh { name = "Fx" }; mesh.MarkDynamic(); go = new GameObject("Motes"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; Resize(cap);
        }
        public void Resize(int cap)
        {
            cap = Mathf.Clamp(cap, 64, 16000); if (M != null && M.Length == cap) return; var o = M; M = new Mote[cap]; if (o != null) { N = Mathf.Min(N, cap); System.Array.Copy(o, M, N); } v = new Vtx[cap * 4]; next = new int[cap];
            mesh.Clear(); mesh.SetVertexBufferParams(cap * 4, Fmt); var ix = new ushort[cap * 6]; for (int i = 0, q = 0; i < cap; i++) { int b = i * 4; ix[q++] = (ushort)b; ix[q++] = (ushort)(b + 1); ix[q++] = (ushort)(b + 2); ix[q++] = (ushort)b; ix[q++] = (ushort)(b + 2); ix[q++] = (ushort)(b + 3); }
            mesh.SetIndexBufferParams(ix.Length, IndexFormat.UInt16); mesh.SetIndexBufferData(ix, 0, 0, ix.Length, Quiet); mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Quiet); drawn = 0;
        }
        public void Clear() => N = 0;
        /// <summary>Room for one more. When it is full the oldest of a few goes.</summary>
        public ref Mote Add(Puff kind, Vector3 at, Vector3 vel, float size, float life)
        {
            int i; if (N < M.Length) i = N++; else { i = 0; float best = -1; for (int k = 0; k < 4; k++) { int j = (int)(R() * N); if (j >= N) j = N - 1; if (M[j].Age > best) { best = M[j].Age; i = j; } } }
            ref var m = ref M[i]; m.Kind = kind; m.At = at; m.Vel = vel; m.Size = size; m.Life = Mathf.Max(life, .05f); m.Age = 0; m.Grow = 0; m.Drag = 1; m.Fall = 0; m.Turn = R(0, 6.28f); m.Spin = R(-.6f, .6f); m.Seed = R(); m.Stretch = 0; m.Glow = 0; m.Soft = .35f; m.Air = .5f; m.Col = new Color32(236, 243, 252, 255); return ref m;
        }
        public void Step(float dt, Vector3 wind)
        {
            for (int i = N - 1; i >= 0; i--)
            {
                ref var m = ref M[i]; m.Age += dt / m.Life; if (!(m.Age < 1)) { N--; if (i < N) M[i] = M[N]; continue; }
                float k = m.Drag * dt; k = k / (1 + k); m.Vel.x += (wind.x * m.Air - m.Vel.x) * k; m.Vel.z += (wind.z * m.Air - m.Vel.z) * k; m.Vel.y += -m.Vel.y * k - m.Fall * dt; m.At.x += m.Vel.x * dt; m.At.y += m.Vel.y * dt; m.At.z += m.Vel.z * dt; m.Size += m.Grow * dt; m.Turn += m.Spin * dt;
            }
        }
        public void Draw(Camera cam)
        {
            if (N == 0) { if (drawn != 0) { mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Quiet); drawn = 0; go.SetActive(false); } return; }
            var t = cam.transform; Vector3 c = t.position, f = t.forward; for (int i = 0; i < Buckets; i++) head[i] = -1; int n = 0;
            for (int i = 0; i < N; i++) { ref var m = ref M[i]; float d = (m.At.x - c.x) * f.x + (m.At.y - c.y) * f.y + (m.At.z - c.z) * f.z; if (d < -m.Size || d > 420) continue; int b = (int)(Mathf.Sqrt(Mathf.Max(d, 0)) * (Buckets / 20.5f)); if (b >= Buckets) b = Buckets - 1; next[i] = head[b]; head[b] = i; }
            for (int b = Buckets - 1; b >= 0; b--)
                for (int i = head[b]; i >= 0; i = next[i])
                {
                    ref var m = ref M[i]; float a = m.Age, fade = m.Kind == Puff.Glow || m.Kind == Puff.Flame ? 1 - a * a : Mathf.Min(1, a * 14) * Mathf.Min(1, (1 - a) * 1.8f); var col = m.Col; col.a = (byte)(col.a * fade); Vtx q; q.P = new Vector4(m.At.x, m.At.y, m.At.z, m.Size); q.C = col; q.B = new Vector4(m.Vel.x, m.Vel.y, m.Vel.z, a); q.D = new Vector4((float)m.Kind, m.Seed, m.Glow, m.Soft);
                    int o = n * 4; q.A = new Vector4(-1, -1, m.Turn, m.Stretch); v[o] = q; q.A.y = 1; v[o + 1] = q; q.A.x = 1; v[o + 2] = q; q.A.y = -1; v[o + 3] = q; n++;
                }
            if (!go.activeSelf) go.SetActive(true); if (n > 0) mesh.SetVertexBufferData(v, 0, 0, n * 4, 0, Quiet); mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6), Quiet); mesh.bounds = new Bounds(c, new Vector3(900, 900, 900)); drawn = n;
        }
    }
}
