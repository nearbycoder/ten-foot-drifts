using System;
using System.Collections.Generic;

namespace TenFoot
{
    // Saving. Every touched chunk is its own little record (number, length, checksum, arithmetic-coded cells), kept until that chunk changes, so a save only packs what is new.
    // A damaged or cut-off file loses the damaged chunks and nothing else: they are simply snowed in again.
    public sealed partial class SnowField
    {
        const uint Magic = 0x4E534654; /* TFSN */ const int SaveVersion = 1; readonly byte[][] packed = new byte[CN * CN][]; Coder coder;

        public byte[] Save()
        {
            coder ??= new Coder(); int size = 12, n = 0; for (int c = 0; c < D.Length; c++) { if (D[c] == null) continue; if (packed[c] == null || saveDirty[c]) { packed[c] = Pack(c); saveDirty[c] = false; } if (packed[c].Length > 0) { size += 8 + packed[c].Length; n++; } }
            var o = new byte[size]; int at = 0; W32(o, ref at, Magic); W32(o, ref at, SaveVersion); W32(o, ref at, (uint)n);
            for (int c = 0; c < D.Length; c++) { var b = D[c] == null ? null : packed[c]; if (b == null || b.Length == 0) continue; o[at++] = (byte)c; o[at++] = (byte)(c >> 8); o[at++] = (byte)b.Length; o[at++] = (byte)(b.Length >> 8); W32(o, ref at, Sum(b, 0, b.Length, (uint)c)); Buffer.BlockCopy(b, 0, o, at, b.Length); at += b.Length; }
            return o;
        }
        /// <summary>How many chunks were lost to damage in the last Load.</summary>
        public int LoadDamage { get; private set; }
        public void Load(byte[] b)
        {
            Reset(); LoadDamage = 0; if (b == null || b.Length < 12) return; int at = 0; if (R32(b, ref at) != Magic || R32(b, ref at) != SaveVersion) { LoadDamage = 1; return; } coder ??= new Coder(); long want = R32(b, ref at); int got = 0;
            while (at + 8 <= b.Length)
            {
                int start = at, c = b[at] | b[at + 1] << 8, len = b[at + 2] | b[at + 3] << 8; at += 4; uint sum = R32(b, ref at);
                if (c >= D.Length || len == 0 || at + len > b.Length || D[c] != null || Sum(b, at, len, (uint)c) != sum) { at = start + 1; LoadDamage++; continue; } // look for the next good record
                try { Unpack(c, b, at, len); got++; var p = new byte[len]; Buffer.BlockCopy(b, at, p, 0, len); packed[c] = p; saveDirty[c] = false; } catch (Exception) { Forget(c); LoadDamage++; } at += len;
            }
            if (want < 65536) LoadDamage = (int)Math.Max(0, want - got); Changed(0, 0, N, N);
        }
        /// <summary>Snows everything in again.</summary>
        public void Reset()
        {
            for (int c = 0; c < D.Length; c++) if (D[c] != null) Forget(c); Array.Clear(tracks, 0, tracks.Length); Array.Clear(pots, 0, pots.Length); dustAt = CN * CN; Changed(0, 0, N, N);
        }
        void Forget(int c)
        {
            var d = D[c]; if (d == null) return; int x = c % CN * Chunk, y = c / CN * Chunk; Span<ushort> v = stackalloc ushort[Chunk]; for (int j = 0; j < Chunk; j++) { VirginRow(x, y + j, Chunk, v); for (int i = 0; i < Chunk; i++) Recount(x + i, y + j, d[j << 6 | i], v[i]); }
            D[c] = null; S[c] = null; P[c] = null; packed[c] = null; saveDirty[c] = false; TouchedChunks--; MarkFar(c);
        }
        void Recount(int cx, int cy, int old, int now) { if (old <= BareMax == now <= BareMax) return; int o = OwnerCell(cx, cy); if (o > 0) bare[o] += now <= BareMax ? 1 : -1; }

        static void W32(byte[] b, ref int at, uint v) { b[at++] = (byte)v; b[at++] = (byte)(v >> 8); b[at++] = (byte)(v >> 16); b[at++] = (byte)(v >> 24); }
        static uint R32(byte[] b, ref int at) { uint v = b[at] | (uint)b[at + 1] << 8 | (uint)b[at + 2] << 16 | (uint)b[at + 3] << 24; at += 4; return v; }
        static uint Sum(byte[] b, int at, int n, uint seed) { uint h = 2166136261 ^ seed * 16777619; for (int i = 0; i < n; i++) h = (h ^ b[at + i]) * 16777619; return Noise.Mix(h + (uint)n); }

        // A cell is virgin, bare, or a depth in 1/128 m guessed from its neighbours. Blocks of 8 x 8 that are all virgin or all the same bare ground cost next to nothing.
        readonly int[] qd = new int[CC]; readonly byte[] kind = new byte[CC], qs = new byte[CC]; readonly ushort[] vir = new ushort[CC];
        static int Level(int s) => s == 0 ? 0 : s >= 128 ? 4 + ((s - 128) * 3 + 63) / 127 : 1 + (Math.Min(s, 127) - 1) / 43; // 0 virgin, 1..3 churned, 4..7 ice
        static byte Unlevel(int l) => l == 0 ? (byte)0 : l >= 4 ? (byte)(128 + (l - 4) * 127 / 3) : l == 1 ? (byte)30 : l == 2 ? (byte)80 : (byte)120;
        byte[] Pack(int c)
        {
            var d = D[c]; var s = S[c]; var p = P[c]; int bx = c % CN * Chunk, by = c / CN * Chunk; bool any = false; for (int j = 0; j < Chunk; j++) VirginRow(bx, by + j, Chunk, new Span<ushort>(vir, j * Chunk, Chunk));
            for (int i = 0; i < CC; i++) { bool pd = (p[i >> 6] >> (i & 63) & 1) != 0; qs[i] = (byte)(Level(s[i]) | (pd ? 8 : 0)); int k = s[i] == 0 && d[i] == vir[i] ? 0 : d[i] <= 3 ? 1 : 2; kind[i] = (byte)k; if (k != 0 || pd) any = true; int q = (d[i] + 1) >> 1; if (d[i] > BareMax && q <= BareMax / 2) q = BareMax / 2 + 1; if (d[i] <= BareMax && q > BareMax / 2) q = BareMax / 2; qd[i] = k == 1 ? 0 : k == 0 ? vir[i] >> 1 : Math.Min(q, 8191); }
            if (!any) return Array.Empty<byte>(); coder.Begin(null, 0, 0); Cells(true); return coder.End();
        }
        void Unpack(int c, byte[] b, int at, int len)
        {
            int x = c % CN * Chunk, y = c / CN * Chunk; Touch(x, y); var d = D[c]; var s = S[c]; var p = P[c]; Buffer.BlockCopy(d, 0, vir, 0, CC * 2); coder.Begin(b, at, len); Cells(false);
            for (int i = 0; i < CC; i++) { int k = kind[i], now = k == 0 ? vir[i] : k == 1 ? 0 : qd[i] * 2; if (now > 65000) now = 65000; s[i] = k == 0 ? (byte)0 : Unlevel(qs[i] & 7); if ((qs[i] & 8) != 0) p[i >> 6] |= 1ul << (i & 63); if (now != d[i]) { Recount(x + (i & 63), y + (i >> 6), d[i], now); d[i] = (ushort)now; } }
        }
        void Cells(bool put)
        {
            var k = coder; k.Clear();
            for (int by = 0; by < 64; by += 8) for (int bx = 0; bx < 64; bx += 8)
            {
                int i0 = by << 6 | bx, same = 2; if (put) { int a = kind[i0], q = qs[i0]; if (a != 2) { same = a; for (int j = 0; j < 8 && same != 2; j++) for (int x = 0; x < 8; x++) { int i = i0 + j * 64 + x; if (kind[i] != a || qs[i] != q) { same = 2; break; } } if (same == 0 && qs[i0] != 0) same = 2; } }
                int cb = (bx > 0 ? kind[i0 - 1] : 0) * 3 + (by > 0 ? kind[i0 - 64] : 0); if (k.Bit(cb, same != 2 ? 1 : 0) == 1)
                {
                    same = k.Bit(16 + cb, same); int q = same == 0 ? 0 : k.Bits(32, 4, qs[i0]); if (!put) for (int j = 0; j < 8; j++) for (int x = 0; x < 8; x++) { int i = i0 + j * 64 + x; kind[i] = (byte)same; qs[i] = (byte)q; qd[i] = same == 0 ? vir[i] >> 1 : 0; } continue;
                }
                for (int j = 0; j < 8; j++) for (int x = 0; x < 8; x++)
                {
                    int i = i0 + j * 64 + x; bool hl = (i & 63) > 0, hu = i >= 64; int l = hl ? i - 1 : hu ? i - 64 : -1, u = hu ? i - 64 : l, kl = l < 0 ? 0 : kind[l], ku = u < 0 ? 0 : kind[u], cx = kl * 3 + ku, kd = kind[i];
                    if (k.Bit(64 + cx, kd == 2 ? 1 : 0) == 1) kd = 2; else kd = k.Bit(80 + cx, kd); kind[i] = (byte)kd; int ql = l < 0 ? 0 : qs[l]; if (kd == 0 && k.Bit(96, qs[i] != 0 ? 1 : 0) == 0) qs[i] = 0; else if (k.Bit(100 + kd * 2 + (l >= 0 && u >= 0 && qs[u] == ql ? 1 : 0), qs[i] == ql ? 1 : 0) == 1) qs[i] = (byte)ql; else qs[i] = (byte)k.Bits(128 + kd * 16, 4, qs[i]);
                    if (kd == 0) { qd[i] = vir[i] >> 1; continue; } if (kd == 1) { qd[i] = 0; continue; }
                    int dl = l < 0 ? vir[i] >> 1 : qd[l], du = u < 0 ? dl : qd[u], dd = hl && hu ? qd[i - 65] : du, mx = Math.Max(dl, du), mn = Math.Min(dl, du), g = dd >= mx ? mn : dd <= mn ? mx : dl + du - dd, act = Math.Min(3, (Math.Abs(dl - dd) + Math.Abs(du - dd)) / 6);
                    qd[i] = Math.Clamp(g + k.Signed(192 + act * 64, qd[i] - g), 0, 32500);
                }
            }
        }

        /// <summary>A small adaptive binary range coder (the well known carry-less LZMA kind). The same calls write and read.</summary>
        sealed class Coder
        {
            readonly ushort[] m = new ushort[512]; readonly List<byte> o = new(4096); byte[] src; int at, end; ulong low; uint range, code; byte cache; int pend; bool put;
            public void Clear() { for (int i = 0; i < m.Length; i++) m[i] = 1024; }
            public void Begin(byte[] b, int from, int len) { put = b == null; src = b; at = from; end = from + len; low = 0; range = 0xFFFFFFFF; code = 0; cache = 0; pend = 1; o.Clear(); if (!put) for (int i = 0; i < 5; i++) code = code << 8 | Next(); }
            uint Next() => at < end ? src[at++] : 0u;
            void Shift() { if ((uint)low < 0xFF000000u || (low >> 32) != 0) { byte carry = (byte)(low >> 32); byte t = cache; do { o.Add((byte)(t + carry)); t = 0xFF; } while (--pend != 0); cache = (byte)(low >> 24); } pend++; low = (low & 0x00FFFFFF) << 8; }
            public byte[] End() { for (int i = 0; i < 5; i++) Shift(); int n = o.Count; while (n > 5 && o[n - 1] == 0) n--; if (n < o.Count) o.RemoveRange(n, o.Count - n); return o.ToArray(); }
            public int Bit(int c, int v)
            {
                uint p = m[c], bound = (range >> 11) * p; if (put) { if (v == 0) { range = bound; m[c] = (ushort)(p + ((2048 - p) >> 4)); } else { low += bound; range -= bound; m[c] = (ushort)(p - (p >> 4)); } while (range < 1u << 24) { range <<= 8; Shift(); } return v; }
                if (code < bound) { range = bound; m[c] = (ushort)(p + ((2048 - p) >> 4)); v = 0; } else { code -= bound; range -= bound; m[c] = (ushort)(p - (p >> 4)); v = 1; } while (range < 1u << 24) { range <<= 8; code = code << 8 | Next(); } return v;
            }
            public int Bits(int c, int n, int v) { int t = 1; for (int i = n - 1; i >= 0; i--) t = t << 1 | Bit(c + t, v >> i & 1); return t - (1 << n); }
            public int Signed(int c, int v)
            {
                if (Bit(c, v != 0 ? 1 : 0) == 0) return 0; int neg = Bit(c + 1, v < 0 ? 1 : 0), a = Math.Abs(v), n = 0; if (put) while (n < 14 && a >> (n + 1) != 0) n++; int k = 0; while (k < 14 && Bit(c + 2 + k, k < n ? 1 : 0) == 1) k++; int r = 1; for (int i = k - 1; i >= 0; i--) r = r << 1 | Bit(c + 20 + Math.Min(i, 13) + (i == k - 1 ? 14 : 0), a >> i & 1); return neg == 1 ? -r : r;
            }
        }
    }
}
