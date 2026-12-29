using System;
using System.Runtime.InteropServices;

namespace TenFoot
{
    /// <summary>
    /// "TFM2" is a "TFM1" model turned on its side so that gzip can do its job (less than half the download): one byte of every corner after the other, each as the difference to the corner before,
    /// corners in the order they are first used, and corner numbers counted back from the next new one. tools/packmodels.py writes it. This gives the plain file back.
    /// </summary>
    public static class ModelPack
    {
        public static byte[] Open(byte[] d)
        {
            if (d == null || d.Length < 8 || d[0] != 'T' || d[1] != 'F' || d[2] != 'M' || d[3] != '2') return d;
            int at = 4, n = I(d, ref at), size = 8; if (n < 0 || n > 512) throw new Exception("too many nodes"); int back = at;
            for (int k = 0; k < n; k++) { int l = I(d, ref at); at += l; int vc = I(d, ref at), ic = I(d, ref at), w = vc <= 65535 ? 2 : 4; at += 24 + vc * 20 + ic * w; size += 4 + l + 8 + 24 + vc * 20 + ic * w; size = size + 3 & ~3; }
            var o = new byte[size]; o[0] = (byte)'T'; o[1] = (byte)'F'; o[2] = (byte)'M'; o[3] = (byte)'1'; at = 4; int to = 4; Copy(4);
            for (int k = 0; k < n; k++)
            {
                int l = BitConverter.ToInt32(d, at); Copy(4 + l); int vc = BitConverter.ToInt32(d, at), ic = BitConverter.ToInt32(d, at + 4), w = vc <= 65535 ? 2 : 4; Copy(8 + 24);
                for (int c = 0; c < 4; c++) { int lo = at, hi = at + vc, v = 0; for (int i = 0, q = to + c * 2; i < vc; i++, q += 20) { int z = d[lo + i] | d[hi + i] << 8; v = v + (z >> 1 ^ -(z & 1)) & 0xffff; o[q] = (byte)v; o[q + 1] = (byte)(v >> 8); } at += vc * 2; }
                for (int c = 8; c < 20; c++) { int v = 0; for (int i = 0, q = to + c; i < vc; i++, q += 20) { v = v + d[at + i] & 255; o[q] = (byte)v; } at += vc; }
                to += vc * 20; int next = 0;
                for (int i = 0; i < ic; i++) { int z = d[at + i] | d[at + ic + i] << 8; if (w == 4) z |= d[at + ic * 2 + i] << 16 | d[at + ic * 3 + i] << 24; int v = next - z; if (z == 0) next++; o[to] = (byte)v; o[to + 1] = (byte)(v >> 8); if (w == 4) { o[to + 2] = (byte)(v >> 16); o[to + 3] = (byte)(v >> 24); } to += w; }
                at += ic * w; to = to + 3 & ~3;
            }
            return o;
            void Copy(int bytes) { Buffer.BlockCopy(d, at, o, to, bytes); at += bytes; to += bytes; }
        }
        static int I(byte[] s, ref int at) { int v = BitConverter.ToInt32(s, at); at += 4; return v; }
    }
}
