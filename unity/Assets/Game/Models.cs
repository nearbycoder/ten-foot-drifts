using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>Models out of the workshop: reads Resources/Models/name.bytes ("TFM1", written by tools/bake), keeps every mesh it has made, and never lets a missing file stop the game.</summary>
    public static class Models
    {
        /// <summary>One corner of anything in the game. N: normal and occlusion, C: colour and glow, U: layer, strength, smoothness, metal.</summary>
        [StructLayout(LayoutKind.Sequential)] public struct Vert { public Vector3 P; public uint N, C, U; }
        /// <summary>The corners and triangles of one node, for whoever wants to merge them into something bigger.</summary>
        public sealed class Part { public string Node; public Vert[] V; public int[] I; public Bounds B; public bool Painted; }
        public sealed class Model { public string Name; public Part[] Parts; public Bounds B; public bool Real; public string[] Nodes; }

        public static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4)
        };
        static readonly Dictionary<string, Model> models = new(); static readonly Dictionary<(string, string, uint), Mesh> meshes = new(); static Model crate; static readonly HashSet<string> missed = new();
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        // the editor can keep statics between plays; destroyed meshes must not come back
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { models.Clear(); meshes.Clear(); missed.Clear(); crate = null; }

        // ---------------------------------------------------------------- what the others use
        public static bool Has(string name, string node = null)
        {
            if (string.IsNullOrEmpty(name)) return false; var m = Find(name); if (!m.Real) return false; if (node == null) return true;
            foreach (var p in m.Parts) if (p.Node == node) return true; return false;
        }
        public static string[] Nodes(string name) => Find(name).Nodes;
        public static Bounds Bound(string name) => Find(name).B;
        /// <summary>A node, or everything except snow and leaf in one mesh. A node that is not there gives null (the model being missing altogether gives a crate).</summary>
        public static Mesh Get(string name, string node = null, uint paint = 0)
        {
            var key = (name ?? "", node, paint & 0xFFFFFF); if (meshes.TryGetValue(key, out var mesh) && mesh) return mesh;
            var m = Find(name); if (!m.Real && m.Name.Length > 0 && missed.Add(m.Name)) Debug.LogWarning($"No model called {m.Name}. A crate stands in for it."); if (paint != 0 && !AnyPaint(m, node)) { mesh = Get(name, node); meshes[key] = mesh; return mesh; }
            if (node != null && m.Real) { bool there = false; foreach (var p in m.Parts) there |= p.Node == node; if (!there) { meshes[key] = null; return null; } }
            if (node != null && !m.Real && Special(node)) return null;
            var b = new Batch(); foreach (var p in m.Parts) if (node == null ? !Special(p.Node) : p.Node == node || !m.Real) b.Add(p, Matrix4x4.identity, paint);
            mesh = b.Build(node == null ? m.Name : m.Name + "/" + node); meshes[key] = mesh; return mesh;
        }
        /// <summary>An object with the model on it. splitNodes: one child per node, named after it (leaf starts switched off).</summary>
        public static GameObject Spawn(string name, Transform parent, uint paint = 0, bool splitNodes = false)
        {
            var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false); if (!splitNodes) { Dress(g, Get(name, null, paint)); return g; }
            foreach (var n in Find(name).Nodes) { var c = new GameObject(n); c.transform.SetParent(g.transform, false); Dress(c, Get(name, n, paint)); if (n == "leaf") c.SetActive(false); }
            return g;
        }
        public static MeshRenderer Dress(GameObject g, Mesh mesh)
        {
            if (!g.TryGetComponent<MeshFilter>(out var f)) f = g.AddComponent<MeshFilter>(); if (!g.TryGetComponent<MeshRenderer>(out var r)) r = g.AddComponent<MeshRenderer>(); f.sharedMesh = mesh;
            r.sharedMaterial = G.Look ? G.Look.World : null; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; return r;
        }
        /// <summary>Snow lies on things until the thaw, leaf comes after it: neither is part of the thing itself.</summary>
        public static bool Special(string node) => node == "snow" || node == "leaf";
        /// <summary>The raw corners of a node (for merging). Null when it is not there.</summary>
        public static Part Raw(string name, string node) { foreach (var p in Find(name).Parts) if (p.Node == node) return p; return null; }
        public static Model Find(string name)
        {
            name ??= ""; if (models.TryGetValue(name, out var m)) return m;
            try { var t = name.Length > 0 ? Resources.Load<TextAsset>("Models/" + name) : null; if (t) { m = Read(name, t.bytes); Resources.UnloadAsset(t); } }
            catch (Exception e) { Debug.LogWarning($"Model {name} is damaged: {e.Message}"); m = null; }
            if (m == null) { crate ??= Crate(); m = new Model { Name = name, Parts = crate.Parts, B = crate.B, Nodes = crate.Nodes, Real = false }; }
            models[name] = m; return m;
        }
        static bool AnyPaint(Model m, string node) { foreach (var p in m.Parts) if (p.Painted && (node == null || p.Node == node)) return true; return false; }

        // ---------------------------------------------------------------- the file
        static Model Read(string name, byte[] d)
        {
            d = ModelPack.Open(d); var s = new ReadOnlySpan<byte>(d); if (d.Length < 8 || d[0] != 'T' || d[1] != 'F' || d[2] != 'M' || d[3] != '1') throw new Exception("not a TFM1 file");
            int at = 4, n = I(s, ref at); if (n < 0 || n > 512) throw new Exception("too many nodes"); var parts = new List<Part>(n);
            for (int k = 0; k < n; k++)
            {
                int l = I(s, ref at); if (l < 0 || l > 256) throw new Exception("bad node name"); string node = System.Text.Encoding.ASCII.GetString(d, at, l); at += l; int vc = I(s, ref at), ic = I(s, ref at);
                var lo = new Vector3(F(s, ref at), F(s, ref at), F(s, ref at)); var size = new Vector3(F(s, ref at), F(s, ref at), F(s, ref at)); var v = new Vert[vc]; bool painted = false;
                for (int i = 0; i < vc; i++, at += 20)
                {
                    var q = MemoryMarshal.Cast<byte, ushort>(s.Slice(at, 8)); var w = MemoryMarshal.Cast<byte, uint>(s.Slice(at + 8, 12));
                    v[i].P = new Vector3(lo.x + size.x * (q[0] / 65535f), lo.y + size.y * (q[1] / 65535f), lo.z + size.z * (q[2] / 65535f)); v[i].N = w[0]; v[i].C = w[1]; v[i].U = w[2]; painted |= IsPaint(w[1], w[2]);
                }
                var ix = new int[ic]; if (vc <= 65535) { var q = MemoryMarshal.Cast<byte, ushort>(s.Slice(at, ic * 2)); for (int i = 0; i < ic; i++) ix[i] = q[i]; at += ic * 2; } else { var q = MemoryMarshal.Cast<byte, uint>(s.Slice(at, ic * 4)); for (int i = 0; i < ic; i++) ix[i] = (int)q[i]; at += ic * 4; }
                at = at + 3 & ~3; if (vc > 0) parts.Add(new Part { Node = node, V = v, I = ix, B = new Bounds(lo + size * .5f, size), Painted = painted });
            }
            if (parts.Count == 0) throw new Exception("empty"); return Finish(name, parts, true);
        }
        static Model Finish(string name, List<Part> parts, bool real)
        {
            var m = new Model { Name = name, Parts = parts.ToArray(), Real = real }; var names = new List<string>(); m.B = parts[0].B; foreach (var p in parts) { m.B.Encapsulate(p.B); if (!names.Contains(p.Node)) names.Add(p.Node); } m.Nodes = names.ToArray(); return m;
        }
        static int I(ReadOnlySpan<byte> s, ref int at) { int v = MemoryMarshal.Read<int>(s.Slice(at, 4)); at += 4; return v; }
        static float F(ReadOnlySpan<byte> s, ref int at) { float v = MemoryMarshal.Read<float>(s.Slice(at, 4)); at += 4; return v; }

        // ---------------------------------------------------------------- paint
        /// <summary>The neutral paint is a clean mid grey enamel (C8C8C8 on layer 7, maybe darkened by wear); nothing else on that layer is grey.</summary>
        static bool IsPaint(uint c, uint u)
        {
            if ((u & 255) != 7) return false; int r = (int)(c & 255), g = (int)(c >> 8 & 255), b = (int)(c >> 16 & 255); return Math.Abs(r - g) <= 2 && Math.Abs(g - b) <= 2 && r >= 0x50 && r <= 0xDC;
        }
        static uint Repaint(uint c, uint paint) // paint is 0xRRGGBB
        {
            uint k = c & 255; uint r = Math.Min(255, (paint >> 16 & 255) * k / 200), g = Math.Min(255, (paint >> 8 & 255) * k / 200), b = Math.Min(255, (paint & 255) * k / 200); return r | g << 8 | b << 16 | c & 0xFF000000;
        }
        public static uint Pack(Vector3 n, int occlusion = 0) => (uint)(byte)(sbyte)Mathf.RoundToInt(n.x * 127) | (uint)(byte)(sbyte)Mathf.RoundToInt(n.y * 127) << 8 | (uint)(byte)(sbyte)Mathf.RoundToInt(n.z * 127) << 16 | (uint)occlusion << 24;
        public static Vector3 Normal(uint n) => new((sbyte)(n & 255) / 127f, (sbyte)(n >> 8 & 255) / 127f, (sbyte)(n >> 16 & 255) / 127f);
        /// <summary>A colour as 0xRRGGBB with a glow 0..1, the way corners store it.</summary>
        public static uint Col(uint rgb, float glow = 0) => rgb >> 16 & 255 | rgb & 0xFF00 | (rgb & 255) << 16 | (uint)(Mathf.Clamp01(glow) * 255) << 24;
        public static uint Surf(int layer, float strength = .5f, float smooth = .3f, float metal = 0) => (uint)layer | (uint)(Mathf.Clamp01(strength) * 255) << 8 | (uint)(Mathf.Clamp01(smooth) * 255) << 16 | (uint)(Mathf.Clamp01(metal) * 255) << 24;

        // ---------------------------------------------------------------- putting things together
        /// <summary>Collects parts, each somewhere else, and makes one mesh of them.</summary>
        public sealed class Batch
        {
            Vert[] v = new Vert[1024]; int[] ix = new int[3072]; public int VCount, ICount; Vector3 lo, hi;
            public void Clear() { VCount = ICount = 0; }
            void Room(int nv, int ni) { if (VCount + nv > v.Length) Array.Resize(ref v, Math.Max(v.Length * 2, VCount + nv)); if (ICount + ni > ix.Length) Array.Resize(ref ix, Math.Max(ix.Length * 2, ICount + ni)); }
            public int Point(in Vert p) { Room(1, 0); if (VCount == 0) { lo = hi = p.P; } else { lo = Vector3.Min(lo, p.P); hi = Vector3.Max(hi, p.P); } v[VCount] = p; return VCount++; }
            public void Tri(int a, int b, int c) { Room(0, 3); ix[ICount++] = a; ix[ICount++] = b; ix[ICount++] = c; }
            public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
            public void Add(Part p, in Matrix4x4 m, uint paint = 0)
            {
                Room(p.V.Length, p.I.Length); int at = VCount; bool still = m.isIdentity, dye = paint != 0 && p.Painted;
                for (int i = 0; i < p.V.Length; i++)
                {
                    var q = p.V[i]; if (!still) { q.P = m.MultiplyPoint3x4(q.P); q.N = Pack(m.MultiplyVector(Normal(q.N)).normalized) | q.N & 0xFF000000; } if (dye && IsPaint(q.C, q.U)) q.C = Repaint(q.C, paint); Point(q);
                }
                for (int i = 0; i < p.I.Length; i++) ix[ICount + i] = at + p.I[i]; ICount += p.I.Length;
            }
            /// <summary>A box with its edges taken off, so that they catch the light.</summary>
            public void Box(Vector3 c, Vector3 half, float bevel, uint col, uint surf, Quaternion? turn = null)
            {
                var t = turn ?? Quaternion.identity; bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .95f); Span<int> f = stackalloc int[24]; int at = VCount;
                // each corner has three points, one on each face that meets there; they share a softened normal with their neighbours only on the face
                for (int k = 0; k < 8; k++)
                {
                    var s = new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1);
                    for (int a = 0; a < 3; a++) { var p = new Vector3(s.x * half.x, s.y * half.y, s.z * half.z); for (int o = 0; o < 3; o++) if (o != a) p[o] -= s[o] * bevel; var n = s * .16f; n[a] = s[a]; f[k * 3 + a] = Point(new Vert { P = c + t * p, N = Pack((t * n).normalized), C = col, U = surf }); }
                }
                for (int a = 0; a < 3; a++) // the six faces
                {
                    int u = (a + 1) % 3, w = (a + 2) % 3; for (int s = 0; s < 2; s++) { int o = s << a; int A = f[o * 3 + a], B = f[(o | 1 << u) * 3 + a], C = f[(o | 1 << u | 1 << w) * 3 + a], D = f[(o | 1 << w) * 3 + a]; if (s == 1) Quad(A, B, C, D); else Quad(A, D, C, B); }
                    for (int s = 0; s < 4; s++) // the four bevels along this axis
                    {
                        int o = (s & 1) << u | (s >> 1) << w, e = o | 1 << a; int A = f[o * 3 + u], B = f[e * 3 + u], C = f[e * 3 + w], D = f[o * 3 + w]; if (s == 0 || s == 3) Quad(A, D, C, B); else Quad(A, B, C, D);
                    }
                }
                for (int k = 0; k < 8; k++) { int bits = (k & 1) + (k >> 1 & 1) + (k >> 2 & 1); if ((bits & 1) == 1) Tri(f[k * 3], f[k * 3 + 1], f[k * 3 + 2]); else Tri(f[k * 3], f[k * 3 + 2], f[k * 3 + 1]); }
            }
            /// <summary>A round stick from a to b.</summary>
            public void Rod(Vector3 a, Vector3 b, float ra, float rb, int sides, uint col, uint surf, bool caps = true)
            {
                var d = (b - a).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x); int at = VCount;
                for (int i = 0; i < sides; i++) { float q = i * Mathf.PI * 2 / sides; var n = x * Mathf.Cos(q) + y * Mathf.Sin(q); uint pn = Pack(n); Point(new Vert { P = a + n * ra, N = pn, C = col, U = surf }); Point(new Vert { P = b + n * rb, N = pn, C = col, U = surf }); }
                for (int i = 0; i < sides; i++) { int p = at + i * 2, q = at + (i + 1) % sides * 2; Quad(p, q, q + 1, p + 1); }
                if (!caps) return; int ca = Point(new Vert { P = a, N = Pack(-d), C = col, U = surf }), cb = Point(new Vert { P = b, N = Pack(d), C = col, U = surf }); for (int i = 0; i < sides; i++) { int p = at + i * 2, q = at + (i + 1) % sides * 2; Tri(ca, q, p); Tri(cb, p + 1, q + 1); }
            }
            public Mesh Build(string name)
            {
                var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; if (VCount == 0 || ICount == 0) return m; m.SetVertexBufferParams(VCount, Layout); m.SetVertexBufferData(v, 0, 0, VCount, 0, Quiet);
                if (VCount <= 65535) { var s = new ushort[ICount]; for (int i = 0; i < ICount; i++) s[i] = (ushort)ix[i]; m.SetIndexBufferParams(ICount, IndexFormat.UInt16); m.SetIndexBufferData(s, 0, 0, ICount, Quiet); } else { m.SetIndexBufferParams(ICount, IndexFormat.UInt32); m.SetIndexBufferData(ix, 0, 0, ICount, Quiet); }
                var b = new Bounds(); b.SetMinMax(lo, hi); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ICount) { bounds = b, vertexCount = VCount }, Quiet); m.bounds = b; return m;
            }
            public Part ToPart(string node) { var b = new Bounds(); b.SetMinMax(lo, hi); var p = new Part { Node = node, V = new Vert[VCount], I = new int[ICount], B = b }; Array.Copy(v, p.V, VCount); Array.Copy(ix, p.I, ICount); return p; }
        }

        /// <summary>What stands where a model should: a crate with boards, battens and a rope handle. Nobody minds a crate.</summary>
        static Model Crate()
        {
            var b = new Batch(); uint pale = Col(0xB58E5E), dark = Col(0x7A5636), wood = Surf(6, .7f, .25f), iron = Surf(11, .5f, .42f, .5f); float h = .5f;
            b.Box(new Vector3(0, h, 0), new Vector3(.44f, .44f, .44f), .02f, dark, wood);
            for (int f = 0; f < 4; f++) { var t = Quaternion.Euler(0, f * 90, 0); for (int i = 0; i < 4; i++) b.Box(t * new Vector3(0, .17f + i * .22f, .455f), new Vector3(.41f, .098f, .02f), .012f, pale, wood, t); b.Box(t * new Vector3(0, .5f, .478f), new Vector3(.05f, .52f, .014f), .01f, dark, wood, t * Quaternion.Euler(0, 0, 42)); }
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) { b.Box(new Vector3(x * .45f, h, z * .45f), new Vector3(.055f, .5f, .055f), .02f, pale, wood); b.Box(new Vector3(x * .45f, .97f, z * .45f), new Vector3(.062f, .04f, .062f), .015f, Col(0x2F3438), iron); }
            for (int s = -1; s <= 1; s += 2) for (int y = 0; y < 2; y++) { b.Box(new Vector3(0, y == 0 ? .05f : .95f, s * .45f), new Vector3(.4f, .05f, .05f), .018f, pale, wood); b.Box(new Vector3(s * .45f, y == 0 ? .05f : .95f, 0), new Vector3(.05f, .05f, .4f), .018f, pale, wood); }
            for (int i = 0; i < 4; i++) b.Box(new Vector3(-.3f + i * .2f, .955f, 0), new Vector3(.094f, .018f, .42f), .01f, pale, wood);
            return Finish("crate", new List<Part> { b.ToPart("body") }, false);
        }
    }
}
