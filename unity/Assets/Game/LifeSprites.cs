using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>Breath, puffs, steam, glows, light on the road and butterflies: one mesh of small squares, written every frame and drawn once.</summary>
    public sealed partial class Life
    {
        [StructLayout(LayoutKind.Sequential)] struct Sv { public Vector3 P; public Color32 C; public Vector4 U; }
        struct Bit { public Vector3 P, V; public float A, B, T, Life, Alpha, Fall, Seed; public Color32 C; public bool Bright; }
        const int MaxQuads = 1400, MaxBits = 520; NativeArray<Sv> quad; int quadN; Mesh sprites; Material spriteMat; readonly Bit[] bits = new Bit[MaxBits]; int bitAt; Vector3 camR, camU; bool spriteOk;
        static readonly VertexAttributeDescriptor[] SpriteLayout = { new(VertexAttribute.Position), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4) };
        void InitSprites()
        {
            var sh = Resources.Load<Shader>("Shaders/LifeSprites"); if (!sh) { Debug.LogWarning("LifeSprites shader is missing"); return; } spriteMat = new Material(sh) { name = "LifeSprites" }; quad = new NativeArray<Sv>(MaxQuads * 4, Allocator.Persistent); sprites = new Mesh { name = "life sprites", hideFlags = HideFlags.DontSave }; sprites.MarkDynamic();
            sprites.SetVertexBufferParams(MaxQuads * 4, SpriteLayout); sprites.SetIndexBufferParams(MaxQuads * 6, IndexFormat.UInt16); var ix = new ushort[MaxQuads * 6]; for (int i = 0; i < MaxQuads; i++) { int v = i * 4, k = i * 6; ix[k] = (ushort)v; ix[k + 1] = (ushort)(v + 1); ix[k + 2] = (ushort)(v + 2); ix[k + 3] = (ushort)v; ix[k + 4] = (ushort)(v + 2); ix[k + 5] = (ushort)(v + 3); } sprites.SetIndexBufferData(ix, 0, 0, ix.Length, Quietly); sprites.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); spriteOk = true;
        }
        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
        void CloseSprites() { if (quad.IsCreated) quad.Dispose(); if (sprites) Destroy(sprites); if (spriteMat) Destroy(spriteMat); spriteOk = false; }

        /// <summary>A soft puff that grows from a to b metres and is gone after life seconds. fall: how much it drops (negative floats up). bright: it is light, not stuff.</summary>
        internal void Puff(Vector3 at, Vector3 v, float a, float b, float life, Color c, float alpha, float fall = 0, bool bright = false)
        {
            if (!spriteOk) return; ref var p = ref bits[bitAt]; bitAt = (bitAt + 1) % (tier <= 0 ? 160 : MaxBits); p.P = at; p.V = v; p.A = a; p.B = b; p.T = 0; p.Life = Mathf.Max(.05f, life); p.C = c; p.Alpha = alpha; p.Fall = fall; p.Seed = Rnd(); p.Bright = bright;
        }
        void Corner(int i, Vector3 p, Color32 c, float x, float y, float kind, float seed) { Sv v; v.P = p; v.C = c; v.U = new Vector4(x, y, kind, seed); quad[i] = v; }
        void Square(Vector3 p, Vector3 r, Vector3 u, Color c, float alpha, float kind, float seed)
        {
            if (!spriteOk || quadN >= MaxQuads) return; c.a = Mathf.Clamp01(alpha); Color32 k = c; int i = quadN++ * 4; Corner(i, p - r - u, k, -1, -1, kind, seed); Corner(i + 1, p - r + u, k, -1, 1, kind, seed); Corner(i + 2, p + r + u, k, 1, 1, kind, seed); Corner(i + 3, p + r - u, k, 1, -1, kind, seed);
        }
        /// <summary>A round glow facing the camera, for this frame only.</summary>
        internal void Glow(Vector3 at, float r, Color c, float power) { if (EyeFar(at) > 150 * 150) return; Vector3 p = at + (eye - at).normalized * Mathf.Min(.15f, r); Square(p, camR * r, camU * r, c, power, 1, 0); }
        /// <summary>Light lying on the ground, for this frame only.</summary>
        internal void Pool(Vector3 at, float wide, float len, float yaw, Color c, float power) { if (EyeFar(at) > 110 * 110) return; float s = Mathf.Sin(yaw), k = Mathf.Cos(yaw); var f = new Vector3(s, 0, k); var r = new Vector3(k, 0, -s); float y = G.Floor(at.x + s * len * .7f, at.z + k * len * .7f) - G.Floor(at.x - s * len * .7f, at.z - k * len * .7f); f.y = y / (len * 1.4f); Square(at, r * wide, f * len, c, power, 2, 0); }
        float EyeFar(Vector3 p) => (p - eye).sqrMagnitude;
        /// <summary>One butterfly: two wings that beat. open 0..1.</summary>
        internal void Wings(Vector3 at, float yaw, float open, float size, Color c)
        {
            float s = Mathf.Sin(yaw), k = Mathf.Cos(yaw); var f = new Vector3(s, .25f, k) * size; var r = new Vector3(k, 0, -s); float up = Mathf.Sin(open * 1.4f), wide = Mathf.Cos(open * 1.4f); for (int i = -1; i <= 1; i += 2) { var w = (r * (wide * i) + Vector3.up * up) * size; Square(at + w, w, f, c, 1, 3, 0); }
        }
        void StepSprites(float dt)
        {
            if (!spriteOk) return; if (cam) { camR = cam.transform.right; camU = cam.transform.up; } else { camR = Vector3.right; camU = Vector3.forward; }
            for (int i = 0; i < bits.Length; i++)
            {
                ref var p = ref bits[i]; if (p.Life <= 0) continue; p.T += dt; if (p.T >= p.Life) { p.Life = 0; continue; } float t = p.T / p.Life; p.V *= Mathf.Exp(-1.7f * dt); p.V.y -= p.Fall * dt; p.P += p.V * dt; if (EyeFar(p.P) > 270 * 270) continue; float s = Mathf.Lerp(p.A, p.B, 1 - (1 - t) * (1 - t)), a = p.Alpha * Mathf.Min(1, t * 9) * (1 - t) * (1 - t * .35f); Color c = p.C; if (p.Bright) Square(p.P, camR * s, camU * s, c, a, 1, 0); else Square(p.P, camR * s, camU * s, c, a, 0, p.Seed);
            }
            if (quadN > 0) { sprites.SetVertexBufferData(quad, 0, 0, quadN * 4, 0, Quietly); sprites.SetSubMesh(0, new SubMeshDescriptor(0, quadN * 6) { bounds = new Bounds(eye, Vector3.one * 600), vertexCount = quadN * 4 }, Quietly); var rp = new RenderParams(spriteMat) { worldBounds = new Bounds(eye, Vector3.one * 600), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; Graphics.RenderMesh(rp, sprites, 0, Matrix4x4.identity); }
            quadN = 0;
        }
    }
}
