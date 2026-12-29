using System;

namespace TenFoot
{
    // What the pictures need: windows of depth and state, what changed, and how far spring has got.
    public sealed partial class SnowField
    {
        // ---- spring
        const int TN = 257; /* a node every 4 m */ readonly float[] thaw = new float[5]; byte[] share; /* TN x TN x 5: how much each region counts here, 0..255 */ float[] scale; bool anyThaw; const float SW = 1 / 4f;
        void InitThaw()
        {
            if (regionAt == null || regionAt.Length < County.Size * County.Size) return; share = new byte[TN * TN * 5]; scale = new float[TN * TN]; Array.Fill(scale, 1f); Span<int> n = stackalloc int[5];
            for (int j = 0; j < TN; j++) for (int i = 0; i < TN; i++)
            {
                n.Clear(); for (int v = -2; v <= 2; v++) for (int u = -2; u <= 2; u++) { int x = Math.Clamp((i + u) * 4, 0, County.Size - 1), z = Math.Clamp((j + v) * 4, 0, County.Size - 1), r = regionAt[z * County.Size + x]; n[r < 5 ? r : 4] += (3 - Math.Abs(u)) * (3 - Math.Abs(v)); }
                for (int r = 0; r < 5; r++) share[(j * TN + i) * 5 + r] = (byte)(n[r] * 255 / 81);
            }
        }
        /// <summary>Off: CopyWindow and CopyCoarse give the snow as it lies, because the shader (SnowAt in Tenfoot.hlsl) takes the thaw off itself, smoothly and for nothing. On: they take it off here. Depth() always does.</summary>
        public bool ViewThaw;
        /// <summary>0 frozen .. 1 spring for good. The border to the next region is about sixteen metres soft.</summary>
        public void SetThaw(int region, float level)
        {
            if ((uint)region >= 5 || share == null) return; level = Mth.Clamp01(level); if (thaw[region] == level) return; thaw[region] = level; anyThaw = false; for (int r = 0; r < 5; r++) anyThaw |= thaw[r] > 0; int x0 = TN, y0 = TN, x1 = 0, y1 = 0; float a = 1 - thaw[0], b = 1 - thaw[1], c = 1 - thaw[2], d = 1 - thaw[3], e = 1 - thaw[4];
            for (int j = 0, i = 0; j < TN; j++) for (int k = 0; k < TN; k++, i++)
            {
                int q = i * 5; if (share[q + region] == 0) continue; float s = (share[q] * a + share[q + 1] * b + share[q + 2] * c + share[q + 3] * d + share[q + 4] * e) / Math.Max(1, share[q] + share[q + 1] + share[q + 2] + share[q + 3] + share[q + 4]); s = 1 - (1 - s) * 1.02f; /* as in Tenfoot.hlsl */ scale[i] = s < .004f ? 0 : s > .999f ? 1 : s;
                if (k < x0) x0 = k; if (k > x1) x1 = k; if (j < y0) y0 = j; if (j > y1) y1 = j;
            }
            if (x1 < x0) return; Version++; if (!ViewThaw) return; Changed(Math.Max(0, x0 - 1) * 16, Math.Max(0, y0 - 1) * 16, Math.Min(N, (x1 + 1) * 16), Math.Min(N, (y1 + 1) * 16)); for (int y = Math.Max(0, y0 - 1) / 4; y <= Math.Min(CN - 1, (y1 + 1) / 4); y++) for (int x = Math.Max(0, x0 - 1) / 4; x <= Math.Min(CN - 1, (x1 + 1) / 4); x++) MarkFar(y * CN + x);
        }
        public float Thaw(int region) => (uint)region < 5 ? thaw[region] : 0;
        float Scale(float x, float z)
        {
            float u = Mth.Clamp(x * SW, 0, TN - 1.001f), v = Mth.Clamp(z * SW, 0, TN - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * TN + i; float a = scale[k] + (scale[k + 1] - scale[k]) * u, b = scale[k + TN] + (scale[k + TN + 1] - scale[k + TN]) * u; return a + (b - a) * v;
        }
        /// <summary>1 when all of this square of cells is frozen, 0 when all of it is spring, -1 when it has to be worked out.</summary>
        int Uniform(int x0, int y0, int x1, int y1)
        {
            if (!anyThaw) return 1; int i0 = Math.Clamp(x0 >> 4, 0, TN - 1), i1 = Math.Clamp((x1 >> 4) + 1, 0, TN - 1), j0 = Math.Clamp(y0 >> 4, 0, TN - 1), j1 = Math.Clamp((y1 >> 4) + 1, 0, TN - 1); float s = scale[j0 * TN + i0]; if (s != 0 && s != 1) return -1;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) if (scale[j * TN + i] != s) return -1; return (int)s;
        }

        // ---- what changed
        readonly CellRect[] rects = new CellRect[8]; int nRects; readonly bool[] farDirty = new bool[CN * CN]; readonly int[] farQueue = new int[CN * CN]; int farHead, farCount; readonly bool[] saveDirty = new bool[CN * CN];
        void Mark(int c) { if (!saveDirty[c]) saveDirty[c] = true; if (!farDirty[c]) MarkFar(c); }
        void MarkFar(int c) { if (farDirty[c]) return; farDirty[c] = true; farQueue[(farHead + farCount) % farQueue.Length] = c; farCount++; }
        static CellRect Union(in CellRect a, in CellRect b) => a.Empty ? b : b.Empty ? a : new CellRect { X0 = Math.Min(a.X0, b.X0), Y0 = Math.Min(a.Y0, b.Y0), X1 = Math.Max(a.X1, b.X1), Y1 = Math.Max(a.Y1, b.Y1) };
        static long Size(in CellRect r) => r.Empty ? 0 : (long)(r.X1 - r.X0) * (r.Y1 - r.Y0);
        void Changed(int x0, int y0, int x1, int y1)
        {
            x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(N, x1); y1 = Math.Min(N, y1); if (x0 >= x1 || y0 >= y1) return; Version++; var r = new CellRect { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1 }; int best = -1; long cost = long.MaxValue;
            for (int i = 0; i < nRects; i++) { long w = Size(Union(rects[i], r)) - Size(rects[i]) - Size(r); if (w < cost) { cost = w; best = i; } }
            if (best >= 0 && (cost < 8192 || nRects == rects.Length)) rects[best] = Union(rects[best], r); else rects[nRects++] = r;
        }
        /// <summary>Everything that changed since the last TakeDirty, in cells, as one box.</summary>
        public CellRect Dirty { get { CellRect r = default; for (int i = 0; i < nRects; i++) r = Union(r, rects[i]); return r; } }
        public void TakeDirty(out CellRect r) { r = Dirty; nRects = 0; Settle(); }
        /// <summary>The same, but only what lies inside the window you show. Drivers working far away then cost the near texture nothing.</summary>
        public void TakeDirty(in CellRect window, out CellRect r)
        {
            r = default; for (int i = 0; i < nRects; i++) { CellRect q = rects[i]; q.X0 = Math.Max(q.X0, window.X0); q.Y0 = Math.Max(q.Y0, window.Y0); q.X1 = Math.Min(q.X1, window.X1); q.Y1 = Math.Min(q.Y1, window.Y1); if (!q.Empty) r = Union(r, q); } nRects = 0; Settle();
        }
        /// <summary>For the far texture: one changed square of 16 m at a time, in metres. False when there is nothing left. Take as many per frame as you can afford.</summary>
        public bool TakeCoarse(out CellRect metres)
        {
            metres = default; if (farCount == 0) return false; int c = farQueue[farHead]; farHead = (farHead + 1) % farQueue.Length; farCount--; farDirty[c] = false; int x = c % CN * 16, y = c / CN * 16; metres = new CellRect { X0 = x, Y0 = y, X1 = x + 16, Y1 = y + 16 }; return true;
        }
        public int CoarseWaiting => farCount;

        // ---- windows
        /// <summary>Depth (1/256 m, spring taken off) and state of w x h cells from cx, cy, row by row. Outside the county the edge goes on. Either array may be null.</summary>
        public void CopyWindow(int cx, int cy, int w, int h, ushort[] depth, byte[] state)
        {
            for (int y = 0; y < h; y++)
            {
                int ry = Math.Clamp(cy + y, 0, N - 1), x = 0; while (x < w)
                {
                    int rx = cx + x, n, o = y * w + x; if (rx < 0 || rx >= N) { n = rx < 0 ? Math.Min(w - x, -rx) : w - x; int e = rx < 0 ? 0 : N - 1; if (depth != null) { float k = ViewThaw && anyThaw ? Scale((e + .5f) * Cell, (ry + .5f) * Cell) : 1; Array.Fill(depth, (ushort)(Raw(e, ry) * k), o, n); } if (state != null) Array.Fill(state, State(e, ry), o, n); x += n; continue; }
                    n = Math.Min(w - x, Chunk - (rx & 63)); int c = (ry >> 6) * CN + (rx >> 6), i = (ry & 63) << 6 | rx & 63; var d = D[c];
                    if (state != null) { if (d != null) Buffer.BlockCopy(S[c], i, state, o, n); else Array.Clear(state, o, n); }
                    if (depth != null)
                    {
                        int u = ViewThaw ? Uniform(rx, ry, rx + n - 1, ry) : 1; if (u == 0) Array.Clear(depth, o, n); else { if (d != null) Buffer.BlockCopy(d, i * 2, depth, o * 2, n * 2); else VirginRow(rx, ry, n, new Span<ushort>(depth, o, n)); if (u < 0) for (int q = 0; q < n; q++) depth[o + q] = (ushort)(depth[o + q] * Scale((rx + q + .5f) * Cell, (ry + .5f) * Cell)); }
                    }
                    x += n;
                }
            }
        }
        /// <summary>The same in cells of one metre (mean depth, strongest state) from x0, z0 metres.</summary>
        public void CopyCoarse(int x0, int z0, int w, int h, ushort[] depth, byte[] state)
        {
            int sw = County.Size + 1;
            for (int y = 0; y < h; y++)
            {
                int z = Math.Clamp(z0 + y, 0, County.Size - 1), last = -2; float k = 1; bool even = true; for (int q = 0; q < w; q++)
                {
                    int x = Math.Clamp(x0 + q, 0, County.Size - 1), c = (z >> 4) * CN + (x >> 4), o = y * w + q; if (ViewThaw && anyThaw) { if (x >> 4 != last) { last = x >> 4; int u = Uniform(last << 6, z << 2, (last << 6) + 63, (z << 2) + 3); even = u >= 0; k = u; } if (!even) k = Scale(x + .5f, z + .5f); }
                    var d = D[c]; float v; int st = 0; if (d == null) { int i = z * sw + x; v = (snow[i] + snow[i + 1] + snow[i + sw] + snow[i + sw + 1]) * 64; }
                    else
                    {
                        int i = (z & 15) << 8 | (x & 15) << 2, sum = 0; for (int r = 0; r < 4; r++) { int j = i + r * 64; sum += d[j] + d[j + 1] + d[j + 2] + d[j + 3]; } v = sum * .0625f;
                        if (state != null) { var s = S[c]; int ice = 0, ni = 0, ch = 0; for (int r = 0; r < 4; r++) for (int m = 0; m < 4; m++) { int t = s[i + r * 64 + m]; if (t >= 128) { ice += t; ni++; } else ch += t; } st = ni >= 8 ? ice / ni : ch / Math.Max(1, 16 - ni); }
                    }
                    if (depth != null) depth[o] = (ushort)Math.Min(65535f, v * k + .5f); if (state != null) state[o] = (byte)st;
                }
            }
        }

        // ---- a light snowfall
        float dustDue; int dustAt = CN * CN;
        /// <summary>A light snowfall over everything that has been touched and is still frozen. For the looks: what is open stays open. It settles over the next few seconds (from TakeDirty), so it never costs a hitch.</summary>
        public void Dust(float metres) { if (!(metres > 0)) return; if (dustAt < CN * CN) { dustDue += metres; dustAt = 0; return; } dustDue = metres; dustAt = 0; }
        void Settle()
        {
            if (dustAt >= CN * CN) return; Span<ushort> v = stackalloc ushort[Chunk];
            for (int budget = 3; budget > 0 && dustAt < CN * CN; dustAt++)
            {
                var d = D[dustAt]; if (d == null) continue; int cx = dustAt % CN * Chunk, cy = dustAt / CN * Chunk; if (anyThaw && Uniform(cx, cy, cx + 63, cy + 63) != 1) continue; budget--; var s = S[dustAt]; int add = Math.Max(1, (int)(dustDue * 256)); 
                for (int y = 0; y < Chunk; y++)
                {
                    VirginRow(cx, cy + y, Chunk, v); for (int x = 0; x < Chunk; x++)
                    {
                        int i = y << 6 | x, o = d[i], n; if (s[i] == 0) continue; if (o <= BareMax) n = Math.Min(Math.Min(BareMax - 2, (int)v[x]), o + add * 2 / 5); else n = o >= v[x] ? o : Math.Min(v[x], o + add); if (n > o) d[i] = (ushort)n; int c = s[i]; if (c > 40 && c < 128) s[i] = (byte)Math.Max(40, c - add * 2); else if (c > 160) s[i] = (byte)Math.Max(160, c - add);
                    }
                }
                Mark(dustAt); Changed(cx, cy, cx + Chunk, cy + Chunk);
            }
        }
    }
}
