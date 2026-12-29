using System;

namespace TenFoot
{
    // The heart of the game. Depth lives in 64 x 64 chunks that exist once touched; untouched ground is computed on demand by exactly the same code that fills a new chunk.
    // Cutting works by crossing: every cell remembers nothing, but the cutting line passes over its centre exactly once per pass (ahead of the old edge, not ahead of the new one), so a pass
    // gives the same snow at 15 and at 240 frames per second. Walls and banks are smooth functions of the exact distance to the blade's end, so diagonal cuts have no steps.
    public sealed partial class SnowField
    {
        const int CN = N / Chunk, CC = Chunk * Chunk, NT = 256; const float CellArea = Cell * Cell, WallTan = 2.14f; const int BareMax = 10, Packed = 127; /* units: under 4 cm; the state of what a blade left behind */
        const float Compact = .55f, BankCap = 1.7f, DegBack = 40 * MathF.PI / 180, Loose = 1.35f; /* thrown snow is easier to shift than packed */
        readonly County C; readonly float[] snow; readonly ushort[] owner; readonly byte[] surface, regionAt;
        readonly ushort[][] D = new ushort[CN * CN][]; readonly byte[][] S = new byte[CN * CN][]; readonly ulong[][] P = new ulong[CN * CN][];
        readonly float[] fine = new float[NT * NT], lump = new float[NT * NT];
        readonly int nSeg, nSite; readonly int[] total, bare; readonly CellRect[] box; /* per owner id, in quarter metre cells */

        public int Version { get; private set; }
        public int TouchedChunks { get; private set; }

        public SnowField(County c)
        {
            C = c; int w = County.Size + 1; snow = c?.Snow; if (snow == null || snow.Length < w * w) { snow = new float[w * w]; Array.Fill(snow, .8f); }
            owner = c?.Owner != null && c.Owner.Length >= County.OwnN * County.OwnN ? c.Owner : null; surface = c?.Surface; regionAt = c?.RegionAt; nSeg = c?.Segments?.Length ?? 0; nSite = c?.Sites?.Length ?? 0;
            for (int y = 0; y < NT; y++) for (int x = 0; x < NT; x++)
            {
                fine[y * NT + x] = (Tile(x, y, 37, 11) - .5f) * .034f + (Tile(x + y, y - x, 32, 13) - .5f) * .022f + (Tile(x, y, 79, 12) - .5f) * .008f;
                lump[y * NT + x] = (Tile(x, y, 29, 21) - .5f) * .9f + (Tile(x + y, y - x, 32, 24) - .5f) * .8f + (Tile(x, y, 71, 22) - .5f) * .35f;
            }
            int no = nSeg + nSite + 2; total = new int[no]; bare = new int[no]; box = new CellRect[no];
            if (owner != null) for (int j = 0, i = 0; j < County.OwnN; j++) for (int k = 0; k < County.OwnN; k++, i++)
            {
                int o = owner[i]; if (o == 0 || o >= no) continue; total[o] += 4; ref CellRect r = ref box[o]; int x = k * 2, y = j * 2; if (r.Empty) { r.X0 = x; r.Y0 = y; r.X1 = x + 2; r.Y1 = y + 2; } else { if (x < r.X0) r.X0 = x; if (y < r.Y0) r.Y0 = y; if (x + 2 > r.X1) r.X1 = x + 2; if (y + 2 > r.Y1) r.Y1 = y + 2; }
                int g = (j >> 1) * w + (k >> 1); if (snow[g] > .12f && snow[g + 1] > .12f && snow[g + w] > .12f && snow[g + w + 1] > .12f) continue;
                for (int q = 0; q < 4; q++) if (Virgin(x + (q & 1), y + (q >> 1)) <= BareMax) bare[o]++;
            }
            InitThaw();
        }

        /// <summary>Smooth value noise that repeats after NT cells: p lattice points across.</summary>
        static float Tile(int x, int y, int p, int seed)
        {
            float u = ((x + NT) % NT + .5f) * p / NT, v = ((y + NT) % NT + .5f) * p / NT; int xi = (int)u, yi = (int)v; float fx = u - xi, fy = v - yi; fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            int x1 = (xi + 1) % p, y1 = (yi + 1) % p; float a = Noise.Hash(xi, yi, seed), b = Noise.Hash(x1, yi, seed), c = Noise.Hash(xi, y1, seed), d = Noise.Hash(x1, y1, seed); return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        // ---- the virgin county
        void VirginRow(int cx, int cy, int n, Span<ushort> to)
        {
            int w = County.Size + 1; int zi = cy >> 2; float fz = ((cy & 3) + .5f) * .25f; int r = zi * w, ny = (cy & (NT - 1)) * NT; float[] s = snow;
            for (int k = 0; k < n; k++)
            {
                int x = cx + k, i = r + (x >> 2); float fx = ((x & 3) + .5f) * .25f; float p = s[i] + (s[i + 1] - s[i]) * fx, q = s[i + w] + (s[i + w + 1] - s[i + w]) * fx, d = p + (q - p) * fz;
                if (d > .02f) { float a = d * 2.5f; if (a > 1) a = 1; d += fine[ny + (x & (NT - 1))] * a; } else if (!(d > 0)) d = 0;
                d = d * 256 + .5f; to[k] = d < 0 ? (ushort)0 : d > 65000 ? (ushort)65000 : (ushort)(int)d;
            }
        }
        ushort Virgin(int cx, int cy) { Span<ushort> one = stackalloc ushort[1]; VirginRow(cx, cy, 1, one); return one[0]; }
        int Touch(int cx, int cy)
        {
            int c = (cy >> 6) * CN + (cx >> 6); if (D[c] != null) return c; var d = new ushort[CC]; int x = cx & ~63, y = cy & ~63; for (int j = 0; j < Chunk; j++) VirginRow(x, y + j, Chunk, new Span<ushort>(d, j * Chunk, Chunk));
            S[c] = new byte[CC]; P[c] = new ulong[Chunk]; D[c] = d; TouchedChunks++; return c;
        }

        /// <summary>Depth of one cell in 1/256 m, before any thaw.</summary>
        public ushort Raw(int cx, int cy) { cx = cx < 0 ? 0 : cx >= N ? N - 1 : cx; cy = cy < 0 ? 0 : cy >= N ? N - 1 : cy; var d = D[(cy >> 6) * CN + (cx >> 6)]; return d != null ? d[(cy & 63) << 6 | cx & 63] : Virgin(cx, cy); }
        public byte State(int cx, int cy) { if ((uint)cx >= N || (uint)cy >= N) return 0; var s = S[(cy >> 6) * CN + (cx >> 6)]; return s != null ? s[(cy & 63) << 6 | cx & 63] : (byte)0; }
        /// <summary>Loose snow in metres, 0 where spring has been.</summary>
        public float Depth(float x, float z)
        {
            if (!(x >= 0 && z >= 0)) { x = x >= 0 ? x : 0; z = z >= 0 ? z : 0; } if (x > County.Size) x = County.Size; if (z > County.Size) z = County.Size;
            float k = anyThaw ? Scale(x, z) : 1; if (k <= 0) return 0; float gx = x * 4 - .5f, gz = z * 4 - .5f; int xi = (int)MathF.Floor(gx), zi = (int)MathF.Floor(gz); gx -= xi; gz -= zi;
            float a = Raw(xi, zi), b = Raw(xi + 1, zi), c = Raw(xi, zi + 1), d = Raw(xi + 1, zi + 1); return (a + (b - a) * gx + (c - a) * gz + (a - b - c + d) * gx * gz) * Unit * k;
        }
        /// <summary>Wind crust in the pass and on the mountain, until something has broken it. A blade without Scrape loses a fifth of its bite there.</summary>
        public bool CrustAt(float x, float z) => Crust(x, z) > .5f;
        float Crust(float x, float z)
        {
            if (regionAt == null || !(x >= 0 && z >= 0 && x < County.Size && z < County.Size)) return 0; int r = regionAt[(int)z * County.Size + (int)x]; if (r != 2 && r != 4) return 0;
            if (State((int)(x * 4), (int)(z * 4)) != 0 || anyThaw && thaw[r] > .3f) return 0; float t = r == 4 ? .74f : .84f; return Mth.Smooth(t - .035f, t + .035f, Noise.Value(x * .075f, z * .075f, 71) + Noise.Value(x * .21f, z * .21f, 72) * .3f);
        }

        // ---- who owns what, and what is open
        int OwnerCell(int cx, int cy) { if (owner == null) return 0; int o = owner[(cy >> 1) * County.OwnN + (cx >> 1)]; return o < total.Length ? o : 0; }
        /// <summary>Changes one cell of a touched chunk and keeps the books. Returns 1 if it became bare, 3 if that pays as well.</summary>
        int Put(int c, int i, int cx, int cy, int old, int now)
        {
            D[c][i] = (ushort)now; if (old <= BareMax == now <= BareMax) return 0; int o = OwnerCell(cx, cy); if (now > BareMax) { if (o > 0) bare[o]--; return 0; }
            if (o == 0) return 1; bare[o]++; ref ulong p = ref P[c][i >> 6]; ulong m = 1ul << (i & 63); if ((p & m) != 0) return 1; p |= m; return 3;
        }
        float Share(int o) => (uint)o >= (uint)total.Length || total[o] == 0 ? 0 : (float)bare[o] / total[o];
        public float SegmentDone(int id) => (uint)id >= (uint)nSeg ? 0 : anyThaw && thaw[(int)C.Segments[id].Region] >= 1 ? 1 : Share(id + 1);
        public float SiteDone(int id) => (uint)id >= (uint)nSite ? 0 : anyThaw && thaw[(int)C.Sites[id].Region] >= 1 ? 1 : Share(nSeg + 1 + id);
        /// <summary>Square metres still to clear.</summary>
        public float SegmentLeft(int id) => (uint)id >= (uint)nSeg ? 0 : (total[id + 1] - bare[id + 1]) * CellArea;
        public float SiteLeft(int id) => (uint)id >= (uint)nSite ? 0 : (total[nSeg + 1 + id] - bare[nSeg + 1 + id]) * CellArea;
        public void FinishSegment(int id) { if ((uint)id < (uint)nSeg) Finish(id + 1); }
        public void FinishSite(int id) { if ((uint)id < (uint)nSite) Finish(nSeg + 1 + id); }
        float[] fA = Array.Empty<float>(), fB = Array.Empty<float>(), fC = Array.Empty<float>(), eF = Array.Empty<float>(), eZ = Array.Empty<float>(); ushort[] fD = Array.Empty<ushort>(); int[] fQ = Array.Empty<int>(), eV = Array.Empty<int>();
        /// <summary>Distance in cells from every place to the nearest place where f was 0, exact. In: 0 or anything big. Two sweeps down and up, then the lower envelope of the parabolas along each row.</summary>
        void Spread(float[] f, int w, int h)
        {
            const float Far = 4096; if (eV.Length < w + 2) { eV = new int[w + 2]; eF = new float[w + 2]; eZ = new float[w + 2]; }
            for (int y = 1; y < h; y++) for (int i = y * w, e = i + w; i < e; i++) if (f[i] > f[i - w] + 1) f[i] = f[i - w] + 1; for (int y = h - 2; y >= 0; y--) for (int i = y * w, e = i + w; i < e; i++) if (f[i] > f[i + w] + 1) f[i] = f[i + w] + 1;
            for (int y = 0; y < h; y++)
            {
                int o = y * w, k = -1; for (int x = 0; x < w; x++) { float v = f[o + x]; eF[x] = v >= Far ? -1 : v * v; }
                for (int x = 0; x < w; x++) { float v = eF[x]; if (v < 0) continue; float at = -1e9f; while (k >= 0) { int q = eV[k]; at = (v + x * x - eF[q] - q * q) / (2f * (x - q)); if (at > eZ[k]) break; k--; at = -1e9f; } eV[++k] = x; eZ[k] = at; }
                if (k < 0) { Array.Fill(f, Far, o, w); continue; } int n = 0; for (int x = 0; x < w; x++) { while (n < k && eZ[n + 1] < x) n++; int d = x - eV[n]; f[o + x] = MathF.Sqrt(d * d + eF[eV[n]]); }
            }
        }
        /// <summary>
        /// Everything that belongs to o goes. What nobody owns and is left beside it becomes a bank: the edge is what a ball of two metres can roll along (no corners, no stairs, and anything slimmer than the ball is gone),
        /// pushed about by a slow noise, with a slope as steep as snow lies. Islands that nobody could ever want go altogether.
        /// </summary>
        void Finish(int o)
        {
            CellRect r = box[o]; if (r.Empty) return; const int pad = 44; const float Ball = 8.6f, Big = 9000; int x0 = Math.Max(0, r.X0 - pad), y0 = Math.Max(0, r.Y0 - pad), x1 = Math.Min(N, r.X1 + pad), y1 = Math.Min(N, r.Y1 + pad), w = x1 - x0, h = y1 - y0, all = w * h;
            if (fA.Length < all) { fA = new float[all]; fB = new float[all]; fC = new float[all]; fD = new ushort[all]; fQ = new int[all]; } float[] own = fA, open = fB, core = fC; for (int y = 0; y < h; y++) { int cy = y0 + y; for (int x = 0; x < w; ) { int cx = x0 + x, n = Math.Min(w - x, Chunk - (cx & 63)), c = (cy >> 6) * CN + (cx >> 6); if (D[c] != null) Buffer.BlockCopy(D[c], ((cy & 63) << 6 | cx & 63) * 2, fD, (y * w + x) * 2, n * 2); else VirginRow(cx, cy, n, new Span<ushort>(fD, y * w + x, n)); x += n; } }
            for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i++) { bool mine = OwnerCell(x0 + x, y0 + y) == o; own[i] = mine ? 0 : Big; open[i] = mine || fD[i] <= BareMax ? 0 : Big; }
            Islands(open, x0, y0, w, h); Spread(own, w, h); Spread(open, w, h); for (int i = 0; i < all; i++) core[i] = open[i] > Ball ? 0 : Big; Spread(core, w, h);
            for (int i = 0; i < all; i++) open[i] = MathF.Min(40, core[i] == 0 ? open[i] : MathF.Max(-Ball, Ball - core[i])); Blur(open, core, w, h, 1, w); Blur(core, open, h, w, w, 1); // what is left of the stairs of the half metre map
            for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i++)
            {
                bool isle = fD[i] == 65535, mine = own[i] == 0; float far = own[i] * Cell; if (far > 6.4f && !isle || fD[i] == 0) continue; int cx = x0 + x, cy = y0 + y, old = isle ? Raw(cx, cy) : fD[i], now = 0;
                if (!mine && !isle)
                {
                    int who = OwnerCell(cx, cy); bool others = who > 0 && bare[who] < total[who] * .9f; float px = cx * Cell, pz = cy * Cell, rough = Noise.Value(px * .13f, pz * .13f, 80) * 1.1f + Noise.Value(px * .31f, pz * .31f, 81) * .7f + Noise.Value(px * .8f, pz * .8f, 82) * .25f - .3f;
                    float t = others ? far - .15f - rough * .3f : open[i] * Cell - rough + MathF.Max(0, far - 3.2f) * 1.6f; // somebody else's snow keeps its volume: it is still to be paid for
                    if (t > 0) { float d = old * Unit, cap = t * (.62f + .5f / (1 + t)) * (1 + lump[(cy & (NT - 1)) * NT + (cx & (NT - 1))] * .3f); now = Math.Min(old, (int)(Lower(d, cap, .3f + d * .8f) * 256)); }
                }
                fD[i] = (ushort)now; if (now == old) continue; int c = Touch(cx, cy), j = (cy & 63) << 6 | cx & 63; Put(c, j, cx, cy, old, now); byte st = mine ? (byte)60 : now <= BareMax ? (byte)44 : (byte)14; if (S[c][j] < st) S[c][j] = st; Mark(c);
            }
            // the melting may have cut off islands of its own
            for (int i = 0; i < all; i++) open[i] = fD[i] <= BareMax ? 0 : Big; Islands(open, x0, y0, w, h);
            for (int i = 0; i < all; i++) if (fD[i] == 65535) { int cx = x0 + i % w, cy = y0 + i / w, c = Touch(cx, cy), j = (cy & 63) << 6 | cx & 63; Put(c, j, cx, cy, D[c][j], 0); if (S[c][j] < 44) S[c][j] = 44; Mark(c); }
            Changed(x0, y0, x1, y1);
        }
        /// <summary>The mean of seven neighbours along one direction: n cells with step a, m rows with step b.</summary>
        static void Blur(float[] f, float[] to, int n, int m, int a, int b) { for (int j = 0; j < m; j++) { int o = j * b; float sum = f[o] * 4; for (int k = 1; k <= 3; k++) sum += f[o + Math.Min(k, n - 1) * a]; for (int i = 0; i < n; i++) { to[o + i * a] = sum * (1 / 7f); sum += f[o + Math.Min(i + 4, n - 1) * a] - f[o + Math.Max(i - 3, 0) * a]; } } }
        /// <summary>Snow that is cut off on every side, belongs to nobody and would fit in a garden counts as open.</summary>
        void Islands(float[] open, int x0, int y0, int w, int h)
        {
            var q = fQ; for (int s = 0; s < w * h; s++)
            {
                if (open[s] < 5000) continue; int n = 0, at = 0; bool keep = false; q[n++] = s; open[s] = 4999; while (at < n)
                {
                    int i = q[at++], x = i % w, y = i / w; if (x == 0 || y == 0 || x == w - 1 || y == h - 1) keep = true; else if (!keep) { int who = OwnerCell(x0 + x, y0 + y); if (who > 0 && bare[who] < total[who] * .9f) keep = true; }
                    if (x > 0 && open[i - 1] >= 5000) { open[i - 1] = 4999; q[n++] = i - 1; } if (x < w - 1 && open[i + 1] >= 5000) { open[i + 1] = 4999; q[n++] = i + 1; } if (y > 0 && open[i - w] >= 5000) { open[i - w] = 4999; q[n++] = i - w; } if (y < h - 1 && open[i + w] >= 5000) { open[i + w] = 4999; q[n++] = i + w; }
                }
                if (!keep && n < 3400) for (int k = 0; k < n; k++) { open[q[k]] = 0; fD[q[k]] = 65535; }
            }
        }

        // ---- the blade
        struct Track { public V2 End; public float Yaw, Width; public Cast Cast; public int Stamp; public bool On, Forward; public Side L, R; public float Tick, FarDist; public int Heap; }
        struct Side { public float Carry, Off, Lip, Area, Room; public bool Blocked, Seen, Own; }
        readonly Track[] tracks = new Track[24]; int stamp;

        /// <summary>The cutting edge goes from a to z. Turning is spread evenly over the way.</summary>
        public Swept Sweep(in Blade b, V2 a, float yawA, V2 z, float yawZ)
        {
            Swept o = default; float sum = a.X + a.Z + z.X + z.Z + yawA + yawZ + b.Width + b.Bite; if (!(sum > -1e6f && sum < 1e6f) || b.Width < .1f) return o; // not a number: not a plough
            float turn = Mth.Angle(yawA, yawZ); V2 way = z - a; float dist = way.Len; if (dist > 12) { a = z; dist = 0; way = default; }
            stamp++; int ti = -1, oldest = 0; for (int i = 0; i < tracks.Length; i++) { ref Track q = ref tracks[i]; if (q.On && (q.End - a).Len2 < .0009f && MathF.Abs(q.Width - b.Width) < .01f && q.Cast == b.Cast) { ti = i; break; } if (!q.On) { if (tracks[oldest].On) oldest = i; } else if (tracks[oldest].On && q.Stamp < tracks[oldest].Stamp) oldest = i; }
            bool fresh = ti < 0; if (fresh) { ti = oldest; tracks[ti] = new Track { On = true, Width = b.Width, Cast = b.Cast }; } ref Track t = ref tracks[ti]; t.Stamp = stamp;
            float skew = MathF.Abs(b.Angle) > 1.6f ? b.Angle * (MathF.PI / 180) : b.Angle; skew = Mth.Clamp(skew, -.9f, .9f); float half = b.Width * .5f;
            Feel(b, z, yawZ, skew, ref o);
            float move = MathF.Max(dist, MathF.Abs(turn) * half); bool forward = dist > 1e-5f ? way.Dot(V2.Dir(yawA + turn * .5f)) >= -dist * .2f : MathF.Abs(turn) > 1e-5f;
            if (move < 1e-5f) { t.End = z; t.Yaw = yawZ; return o; }
            if (!forward) { if (t.Forward) Lip(b, a, yawA, skew, 1); t.Forward = false; t.L.Carry = t.R.Carry = 0; t.End = z; t.Yaw = yawZ; return o; }
            if (fresh || !t.Forward) { Lip(b, a, yawA, skew, -1); t.Forward = true; }
            int n = Math.Clamp((int)MathF.Ceiling(move / .4f), 1, 32); V2 p = a; float yp = yawA;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n; V2 q = i == n ? z : a + way * f; float yq = i == n ? yawZ : yawA + turn * f; float ds = MathF.Max((q - p).Len, 1e-4f);
                float vl = 0, vr = 0; Measure(ref t, b, q, yq, skew, half, ds, turn / MathF.Max(dist, .02f));
                if (b.Vee) { Cut(b, ref t, p, yp + DegBack, q, yq + DegBack, -.06f, half / MathF.Cos(DegBack), ds, false, true, ref vl, ref vr, ref o); Cut(b, ref t, p, yp - DegBack, q, yq - DegBack, -half / MathF.Cos(DegBack), .06f, ds, true, false, ref vl, ref vr, ref o); }
                else Cut(b, ref t, p, yp + skew, q, yq + skew, -half, half, ds, true, true, ref vl, ref vr, ref o);
                o.Volume += vl + vr;
                // The bank is fed from the smooth cross-section, not from the cells counted this frame: those come in rows, and rows would show as ripples.
                Section(b, q, yq, skew, half, out float inL, out float inR); if (b.Vee || b.Cast == Cast.Both) { t.L.Carry += inL * ds * Compact; t.R.Carry += inR * ds * Compact; } else if (b.Cast == Cast.Left) t.L.Carry += (inL + inR) * ds * Compact; else t.R.Carry += (inL + inR) * ds * Compact;
                if (b.Cast == Cast.Far) { t.FarDist += ds; for (; t.FarDist >= .25f; t.FarDist -= .25f) Fling(b, ref t, q - way * (dist > 0 ? (t.FarDist - .25f) / dist : 0), yq); p = q; yp = yq; continue; }
                float k = 1 - MathF.Exp(-ds / 1.1f); float ol = t.L.Carry * k, or = t.R.Carry * k; t.L.Carry -= ol; t.R.Carry -= or; t.L.Area = ol / ds; t.R.Area = or / ds;
                t.Tick += ds; if (t.Tick > .5f) { t.Tick = 0; { if (t.R.Area > .01f) Slump(q, yq, b.Vee ? DegBack : skew, half, 1, t.R.Off); if (t.L.Area > .01f) Slump(q, yq, b.Vee ? -DegBack : skew, half, -1, t.L.Off); } }
                p = q; yp = yq;
            }
            t.End = z; t.Yaw = yawZ; return o;
        }

        /// <summary>What the edge meets, just ahead of it, in nine places.</summary>
        void Feel(in Blade b, V2 z, float yaw, float skew, ref Swept o)
        {
            V2 f = V2.Dir(yaw), r = V2.Dir(yaw + (b.Vee ? 0 : skew)).Right; float half = b.Width * .5f, all = 0;
            for (int i = 0; i < 9; i++)
            {
                float s = (i - 4) / 4.4f * half; V2 p = z + r * s + f * (b.Vee ? .3f - MathF.Abs(s) * .84f : .3f); float d = Depth(p.X, p.Z); all += d; if (d > o.MaxDepth) o.MaxDepth = d; if (i < 3) o.L += d; else if (i < 6) o.C += d; else o.R += d;
                if ((i == 1 || i == 4 || i == 7) && d > .1f && CrustAt(p.X, p.Z)) o.Crust = true;
            }
            o.L /= 3; o.C /= 3; o.R /= 3; o.Depth = all / 9;
        }

        /// <summary>Square metres of snow standing across the edge, left and right half, walls included.</summary>
        void Section(in Blade b, V2 q, float yaw, float skew, float half, out float l, out float r)
        {
            V2 f = V2.Dir(yaw), e = V2.Dir(yaw + (b.Vee ? 0 : skew)).Right; l = r = 0; float w = half / 5;
            for (int i = 0; i < 10; i++) { float s = (i - 4.5f) * w; V2 p = q + e * s + f * (b.Vee ? .2f - MathF.Abs(s) * .84f : .2f); float d = MathF.Min(Depth(p.X, p.Z), b.Bite), a = d * w; if (i == 0 || i == 9) a += d * d * (.5f / WallTan); if (i < 5) l += a; else r += a; }
        }

        /// <summary>0 beside ground that has been cleared and should stay so .. 1 half a metre from it. Snow that lands there thins out along a smooth line, not along the squares of the map.</summary>
        float Shy(int cx, int cy)
        {
            if (cx < 2 || cy < 2 || cx >= N - 2 || cy >= N - 2) return 1; int n = 0; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int x = cx + i, y = cy + j, k = (3 - Math.Abs(i)) * (3 - Math.Abs(j)); var d = D[(y >> 6) * CN + (x >> 6)]; if (d != null && d[(y & 63) << 6 | x & 63] <= BareMax && OwnerCell(x, y) > 0) n += k; }
            float u = 1 - n * (1 / 38f); return u <= 0 ? 0 : u * u * (3 - 2 * u); // 81 is all of it
        }
        bool Clean(V2 p) { int x = (int)(p.X * 4), y = (int)(p.Z * 4); return p.X >= 0 && p.Z >= 0 && x < N && y < N && OwnerCell(x, y) > 0 && Raw(x, y) <= BareMax; }
        /// <summary>Where the bank may go: right beside the blade, or past the lane that is already clean.</summary>
        void Measure(ref Track t, in Blade b, V2 q, float yaw, float skew, float half, float ds, float bend)
        {
            if (b.Cast == Cast.Far) return; bool both = b.Vee || b.Cast == Cast.Both; if (both || b.Cast == Cast.Right) One(ref t.R, 1, b, q, yaw, skew, half, ds, bend); if (both || b.Cast == Cast.Left) One(ref t.L, -1, b, q, yaw, skew, half, ds, -bend);
        }
        void One(ref Side s, int sign, in Blade b, V2 q, float yaw, float skew, float half, float ds, float bend)
        {
            float inside = bend > .03f ? MathF.Max(1.1f, .82f / bend - half) : 30; V2 r = (b.Vee ? V2.Dir(yaw + sign * DegBack) : V2.Dir(yaw + skew)).Right * sign; if (b.Vee) half /= MathF.Cos(DegBack); float off = 0; s.Blocked = false;
            if (Clean(q + r * (half + .45f)) && Clean(q + r * (half + .8f))) { float u = 1; for (; u < 16; u += .25f) if (!Clean(q + r * (half + u)) && !Clean(q + r * (half + u + .4f))) break; if (u >= 16) s.Blocked = true; else off = u; }
            V2 l = q + r * (half + off + .7f) + V2.Dir(yaw) * (b.Vee ? -half * .64f * .84f + .1f : .45f); float lip = (Depth(l.X, l.Z) + Depth(l.X + r.X * .8f, l.Z + r.Z * .8f)) * .5f; if (lip > 3) lip = 3; if (!s.Seen) { s.Off = off; s.Lip = lip; s.Room = inside; s.Seen = true; } else { float k = 1 - MathF.Exp(-ds / .9f); s.Off += (off - s.Off) * k; s.Lip += (lip - s.Lip) * k; s.Room = inside < s.Room ? inside : s.Room + (inside - s.Room) * k; }
            s.Own = off == 0 && OwnerNear(q + r * (half + .9f));
        }

        /// <summary>One straight edge from pose p to pose q. Cells the line has just passed are cut; those beyond its ends get the wall, and the bank on top.</summary>
        void Cut(in Blade b, ref Track t, V2 p, float yp, V2 q, float yq, float s0, float s1, float ds, bool wallL, bool wallR, ref float vl, ref float vr, ref Swept o)
        {
            V2 np = V2.Dir(yp), nq = V2.Dir(yq), rp = np.Right, rq = nq.Right; float bite = MathF.Max(.02f, b.Bite); bool both = b.Vee || b.Cast == Cast.Both, dl = wallL && b.Cast != Cast.Far && (both || b.Cast == Cast.Left), dr = wallR && b.Cast != Cast.Far && (both || b.Cast == Cast.Right);
            Bank bl = dl ? Shape(t.L, b) : default, br = dr ? Shape(t.R, b) : default; float outL = !wallL ? 0 : MathF.Max(1.8f, bl.End), outR = !wallR ? 0 : MathF.Max(1.8f, br.End), lo = s0 - outL, hi = s1 + outR;
            V2 c0 = p + rp * lo, c1 = p + rp * hi, c2 = q + rq * lo, c3 = q + rq * hi; int x0 = (int)MathF.Floor(MathF.Min(MathF.Min(c0.X, c1.X), MathF.Min(c2.X, c3.X)) * 4 - .5f), x1 = (int)MathF.Ceiling(MathF.Max(MathF.Max(c0.X, c1.X), MathF.Max(c2.X, c3.X)) * 4 + .5f);
            int y0 = (int)MathF.Floor(MathF.Min(MathF.Min(c0.Z, c1.Z), MathF.Min(c2.Z, c3.Z)) * 4 - .5f), y1 = (int)MathF.Ceiling(MathF.Max(MathF.Max(c0.Z, c1.Z), MathF.Max(c2.Z, c3.Z)) * 4 + .5f); if (x0 < 0) x0 = 0; if (y0 < 0) y0 = 0; if (x1 > N) x1 = N; if (y1 > N) y1 = N; if (x0 >= x1 || y0 >= y1) return;
            bool hit = false; float mid = (s0 + s1) * .5f; int bared = 0, paid = 0;
            for (int cy = y0; cy < y1; cy++)
            {
                float pz = (cy + .5f) * Cell; for (int cx = x0; cx < x1; cx++)
                {
                    float px = (cx + .5f) * Cell, fz = (px - q.X) * nq.X + (pz - q.Z) * nq.Z; if (fz > 0) continue; float fa = (px - p.X) * np.X + (pz - p.Z) * np.Z; if (!(fa > 0)) continue;
                    float k = fa / (fa - fz), sa = (px - p.X) * rp.X + (pz - p.Z) * rp.Z, s = sa + ((px - q.X) * rq.X + (pz - q.Z) * rq.Z - sa) * k; if (s < lo || s > hi) continue;
                    int c = (cy >> 6) * CN + (cx >> 6); if (D[c] == null) Touch(cx, cy); int i = (cy & 63) << 6 | cx & 63, old = D[c][i]; byte st = S[c][i]; float d = old * Unit;
                    if (s >= s0 && s <= s1)
                    {
                        float bt = st > 0 && st < Packed ? bite * Loose : bite; if (!b.Scrape && old > 0 && st == 0 && regionAt != null) { float cr = Crust(px, pz); if (cr > 0) { bt *= 1 - .2f * cr; if (cr > .5f && d > .1f) o.Crust = true; } }
                        int now = d <= bt ? 0 : (int)((d - bt) * 256); if (old > 0) { float v = (old - now) * (Unit * CellArea); if (s < mid && !b.Vee || b.Vee && !wallR) vl += v; else vr += v; int g = Put(c, i, cx, cy, old, now); if (g != 0) { bared++; if (g == 3) paid++; } hit = true; Mark(c); }
                        byte ns; if (now == 0 && b.Scrape && surface != null && surface[(cy >> 2) * County.Size + (cx >> 2)] == (byte)Surf.Ice) { int pol = st >= 128 ? st - 128 : 0, np2 = Math.Min(127, pol + 80); o.Polished += (np2 - pol) * (CellArea / 127); ns = (byte)(128 + np2); } else ns = st >= 128 && now == 0 ? st : now > 0 ? (byte)Packed : (byte)96;
                        if (ns != st) { S[c][i] = ns; hit = true; Mark(c); }
                        continue;
                    }
                    bool right = s > s1; if (right ? !wallR : !wallL) continue; float e = right ? s - s1 : s0 - s; float bt2 = st > 0 && st < Packed ? bite * Loose : bite, wall = (d > bt2 ? d - bt2 : 0) + Foot(e), nd = Lower(d, wall, .12f); bool cut = nd < d; float cutBy = d - nd;
                    if (right ? dr && br.Peak > 0 : dl && bl.Peak > 0)
                    {
                        ref Bank k2 = ref (right ? ref br : ref bl); float u = (e - k2.Start) / k2.Width;
                        if (u > 0 && u < 1 && !(old <= BareMax && OwnerCell(cx, cy) > 0))
                        {
                            float sh = u < Crest ? u / Crest : (1 - u) / (1 - Crest); sh = sh * sh * (3 - 2 * sh); float h = k2.Peak * sh * Shy(cx, cy) * (1 + lump[(cy & (NT - 1)) * NT + (cx & (NT - 1))] * .5f); float cap = MathF.Max(BankCap + .35f, nd + .9f), top = nd + h; top = Soft(top, cap); if (e < k2.Start + 1.5f && k2.Off <= .5f) top = Lower(top, wall, .3f); if (top > nd) { nd = top; cut = true; h *= 260; if (st < 128 || nd > .05f) { int ch = (int)MathF.Min(Packed - 1, (st < 128 ? st : 0) + h); if (ch != st) S[c][i] = (byte)Math.Max(ch, 1); } }
                        }
                    }
                    if (!cut) continue; if (cutBy > 0) { float v = cutBy * CellArea; if (right) vr += v; else vl += v; if (S[c][i] == 0) S[c][i] = 30; }
                    int nu = (int)(nd * 256 + .5f); if (nu != old) { int g = Put(c, i, cx, cy, old, nu); if (g != 0) { bared++; if (g == 3) paid++; } hit = true; Mark(c); }
                }
            }
            o.Bared += bared * CellArea; o.Paid += paid * CellArea; if (hit) Changed(x0, y0, x1, y1);
        }
        /// <summary>The cut face: 65 degrees, with a small curved foot. The foot is chosen so that the 6 cm line of the interpolated snow runs exactly along the blade's path, whatever the angle to the grid: no stairs.</summary>
        static float Foot(float e) { float w = e * WallTan; if (e < .245f) { float f = .015f / (.25f - e); if (f < w) return f; } return w; }
        /// <summary>The smaller of the two with a rounded corner.</summary>
        static float Lower(float a, float b, float k) { float d = MathF.Abs(a - b), m = a < b ? a : b; if (d >= k) return m; d = k - d; m -= d * d / (4 * k); return m > 0 ? m : 0; }
        const float Crest = .42f; struct Bank { public float Start, Width, Peak, End, Off; }
        static float Soft(float x, float cap) { const float k = .35f; float a = cap - k; return x <= a ? x : a + k * (1 - MathF.Exp(-(x - a) / k)); }
        static Bank Shape(in Side s, in Blade b)
        {
            if (s.Area < .004f || s.Blocked) return default; float area = s.Area * 1.12f, w = Mth.Clamp(MathF.Sqrt(area / .19f), .8f, 3.2f) * (1 + Mth.Clamp(b.Throw, 0, 6) * .02f), start = s.Off > .3f ? s.Off : s.Lip * .30f, peak = area / (.5f * w), most = MathF.Max((s.Own ? MathF.Min(BankCap, b.Bite * 1.2f) : BankCap) + .05f - s.Lip, .5f);
            if (peak > most) { peak = most; w = MathF.Min(3.8f, area / (.5f * peak)); } if (start + w > s.Room) { start = MathF.Min(start, s.Room * .3f); w = s.Room - start; peak = MathF.Min(area / (.5f * w), most * 1.15f); } return new Bank { Start = start, Width = w, Peak = peak, End = start + w, Off = s.Off };
        }

        /// <summary>The snow in front of (side 1) or behind (side -1) an edge that stops or starts here gets a clean sloping face.</summary>
        void Lip(in Blade b, V2 at, float yaw, float skew, int side)
        {
            float half = b.Width * .5f, reach = 1.7f; V2 n = V2.Dir(yaw + (b.Vee ? 0 : skew)), r = n.Right; float R = half + reach + (b.Vee ? half : 0); int x0 = Math.Max(0, (int)((at.X - R) * 4)), x1 = Math.Min(N, (int)((at.X + R) * 4) + 1), y0 = Math.Max(0, (int)((at.Z - R) * 4)), y1 = Math.Min(N, (int)((at.Z + R) * 4) + 1); bool hit = false;
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                float px = (cx + .5f) * Cell - at.X, pz = (cy + .5f) * Cell - at.Z, s = px * r.X + pz * r.Z, f = (px * n.X + pz * n.Z + (b.Vee ? MathF.Abs(s) * .84f : 0)) * side; if (f <= 0 || f > reach) continue; float e = MathF.Abs(s) - half, dist = e > 0 ? MathF.Sqrt(e * e + f * f) : f; if (dist > reach) continue;
                int c = Touch(cx, cy), i = (cy & 63) << 6 | cx & 63, old = D[c][i]; float d = old * Unit, wall = (d > b.Bite ? d - b.Bite : 0) + Foot(dist); if (wall >= d) continue; Put(c, i, cx, cy, old, (int)(wall * 256)); if (S[c][i] == 0) S[c][i] = 30; Mark(c); hit = true;
            }
            if (hit) Changed(x0, y0, x1, y1); if (side < 0 || b.Cast == Cast.Far || b.Vee) return;
            const float tail = 1.3f; R = half + 5; x0 = Math.Max(0, (int)((at.X - R) * 4)); x1 = Math.Min(N, (int)((at.X + R) * 4) + 1); y0 = Math.Max(0, (int)((at.Z - R) * 4)); y1 = Math.Min(N, (int)((at.Z + R) * 4) + 1);
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                float px = (cx + .5f) * Cell - at.X, pz = (cy + .5f) * Cell - at.Z, s = px * r.X + pz * r.Z, f = px * n.X + pz * n.Z; if (f > 0 || f < -tail || MathF.Abs(s) < half + .1f || MathF.Abs(s) > half + 4.6f || (s > 0 ? b.Cast == Cast.Left : b.Cast == Cast.Right)) continue; int c = (cy >> 6) * CN + (cx >> 6), i = (cy & 63) << 6 | cx & 63; if (D[c] == null || S[c][i] == 0) continue;
                int old = D[c][i], v = Virgin(cx, cy); if (old <= v) continue; float k = -f / tail; k = k * k * (3 - 2 * k); Put(c, i, cx, cy, old, v + (int)((old - v) * k)); Mark(c);
            }
            Changed(x0, y0, x1, y1);
        }

        /// <summary>Banks that are too steep slide a little. Never onto clean ground, and cut faces keep their angle.</summary>
        void Slump(V2 q, float yaw, float skew, float half, int side, float off)
        {
            V2 fw = V2.Dir(yaw + skew), r = fw.Right * side, m = q + r * (half + off + 1.4f) - fw * 1.8f; int x0 = Math.Max(1, (int)((m.X - 2) * 4)), x1 = Math.Min(N - 1, (int)((m.X + 2) * 4)), y0 = Math.Max(1, (int)((m.Z - 2) * 4)), y1 = Math.Min(N - 1, (int)((m.Z + 2) * 4)); if (x0 >= x1 || y0 >= y1) return; const int lim = 170; bool hit = false;
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                if (((cx + .5f) * Cell - q.X) * fw.X + ((cy + .5f) * Cell - q.Z) * fw.Z > -.6f) continue; /* the face still ahead of the blade is not a bank */
                int c = (cy >> 6) * CN + (cx >> 6); if (D[c] == null) continue; int i = (cy & 63) << 6 | cx & 63; int st = S[c][i]; if (st == 0 || st >= 128) continue; int d = D[c][i]; if (d < lim) continue; int was = d;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = cy + (k == 2 ? 1 : k == 3 ? -1 : 0), nc = (ny >> 6) * CN + (nx >> 6); if (D[nc] == null) Touch(nx, ny); int j = (ny & 63) << 6 | nx & 63, dn = D[nc][j], over = d - dn - lim; if (over <= 0) continue;
                    if (dn <= BareMax) { d -= over; continue; } int mv = over / 3; if (mv == 0) continue; d -= mv; Put(nc, j, nx, ny, dn, dn + mv); if (S[nc][j] < 40) S[nc][j] = 40; Mark(nc);
                }
                if (d != was) { Put(c, i, cx, cy, was, d); Mark(c); hit = true; }
            }
            if (hit) Changed(x0 - 1, y0 - 1, x1 + 1, y1 + 1);
        }

        /// <summary>The blower: small soft heaps far out, scattered over a band that wanders slowly, so that they melt together into one long rolling bank.</summary>
        void Fling(in Blade b, ref Track t, V2 q, float yaw)
        {
            float v = t.R.Carry * .2f; if (v < .004f) return; t.R.Carry -= v; t.Heap++; V2 f = V2.Dir(yaw), r = f.Right; float far = MathF.Max(3, b.Throw), w = t.Heap * .25f, g = t.Heap * .618034f; g -= MathF.Floor(g); float h = t.Heap * .754878f; h -= MathF.Floor(h);
            float d = far * (1 + (Noise.Value(w * .11f, 3, 5) - .5f) * .3f) + (g + h - 1) * 2.4f, along = far * .22f + (g - h) * 1.2f; V2 p = q + r * d + f * along; for (int i = 0; i < 32 && OwnerNear(p); i++) p = p + r * .75f; float rad = 2f + far * .05f + g * .7f; int vx = (int)(p.X * 4), vy = (int)(p.Z * 4); if ((uint)vx >= N || (uint)vy >= N) return;
            float room = Mth.Clamp01((Virgin(vx, vy) * Unit + 1.5f - Raw(vx, vy) * Unit) * 1.4f); Heap(p, rad, v * room / (rad * rad * MathF.PI * .3f), .35f, false);
        }
        bool OwnerNear(V2 p) { int x = (int)(p.X * 4), y = (int)(p.Z * 4); return p.X >= 0 && p.Z >= 0 && x < N && y < N && OwnerCell(x, y) > 0; }

        // ---- other ways to move snow
        /// <summary>A soft heap; negative metres dig one out. Snow that comes from outside (an avalanche, a night) can be paid for again.</summary>
        public void Add(V2 at, float radius, float metres) { if (metres > 0) Heap(at, radius, metres, .5f, metres > .3f); else if (metres < 0) Dig(at, radius, -metres); }
        void Heap(V2 at, float radius, float metres, float lumpy, bool anew)
        {
            if (!Area(at, radius, out int x0, out int y0, out int x1, out int y1)) return; float ir = 1 / radius;
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                float px = (cx + .5f) * Cell - at.X, pz = (cy + .5f) * Cell - at.Z, u = 1 - MathF.Sqrt(px * px + pz * pz) * ir; if (u <= 0) continue; u = u * u * (3 - 2 * u); float l = lump[(cy & (NT - 1)) * NT + (cx & (NT - 1))]; int h = (int)(metres * u * (1 + l * lumpy) * 256 + .5f); if (h <= 0) continue;
                int c = Touch(cx, cy), i = (cy & 63) << 6 | cx & 63, old = D[c][i]; if (!anew) { if (old <= BareMax && OwnerCell(cx, cy) > 0) continue; h = (int)(h * Shy(cx, cy)); } int now = Math.Min(65000, old + h); Put(c, i, cx, cy, old, now); if (anew && h > 40) P[c][i >> 6] &= ~(1ul << (i & 63)); S[c][i] = (byte)Math.Min(Packed - 1, Math.Max(S[c][i] & 127, h)); Mark(c);
            }
            Changed(x0, y0, x1, y1);
        }
        void Dig(V2 at, float radius, float metres)
        {
            if (!Area(at, radius, out int x0, out int y0, out int x1, out int y1)) return; float ir = 1 / radius;
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                float px = (cx + .5f) * Cell - at.X, pz = (cy + .5f) * Cell - at.Z, u = 1 - MathF.Sqrt(px * px + pz * pz) * ir; if (u <= 0) continue; u = Mth.Clamp01(u * 1.6f); u = u * u * (3 - 2 * u); int c = Touch(cx, cy), i = (cy & 63) << 6 | cx & 63, old = D[c][i]; if (old == 0) continue;
                Put(c, i, cx, cy, old, Math.Max(0, old - (int)(metres * u * 256 + .5f))); if (S[c][i] < 60) S[c][i] = 60; Mark(c);
            }
            Changed(x0, y0, x1, y1);
        }
        /// <summary>To the ground, with a sloping lip.</summary>
        public void Clear(V2 at, float radius)
        {
            if (!Area(at, radius + 1.8f, out int x0, out int y0, out int x1, out int y1)) return;
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                float px = (cx + .5f) * Cell - at.X, pz = (cy + .5f) * Cell - at.Z, e = MathF.Sqrt(px * px + pz * pz) - radius; if (e > 1.8f) continue; int c = Touch(cx, cy), i = (cy & 63) << 6 | cx & 63, old = D[c][i]; int now = e <= 0 ? 0 : Math.Min(old, (int)(e * WallTan * .8f * 256)); if (now == old) continue;
                Put(c, i, cx, cy, old, now); if (S[c][i] < 60) S[c][i] = 60; Mark(c);
            }
            Changed(x0, y0, x1, y1);
        }
        int rnd; struct Pot { public float Radius, Due; } readonly Pot[] pots = new Pot[6]; int potNext;
        /// <summary>Warmth: takes the snow down evenly with a soft edge and returns the square metres bared that pay. Tiny steps are saved up so nothing is lost to rounding.</summary>
        public float Melt(V2 at, float radius, float metresPerSecond, float dt)
        {
            if (!(metresPerSecond > 0) || !(dt > 0) || !(radius > 0)) return 0; int s = -1; for (int k = 0; k < pots.Length; k++) if (pots[k].Radius == radius) { s = k; break; } if (s < 0) { s = potNext; potNext = (potNext + 1) % pots.Length; pots[s] = new Pot { Radius = radius }; }
            float m = pots[s].Due + metresPerSecond * MathF.Min(dt, .1f); if (m < .016f) { pots[s].Due = m; return 0; } pots[s].Due = 0; if (!Area(at, radius, out int x0, out int y0, out int x1, out int y1)) return 0; int paid = 0; bool hit = false; float ir = 1 / radius;
            for (int cy = y0; cy < y1; cy++) for (int cx = x0; cx < x1; cx++)
            {
                float px = (cx + .5f) * Cell - at.X, pz = (cy + .5f) * Cell - at.Z, u = 1 - MathF.Sqrt(px * px + pz * pz) * ir; if (u <= 0) continue; int ch = (cy >> 6) * CN + (cx >> 6), i = (cy & 63) << 6 | cx & 63, old = D[ch] != null ? D[ch][i] : Virgin(cx, cy); if (old == 0) continue; u = Mth.Clamp01(u * 2); int h = (int)(m * u * u * (3 - 2 * u) * 256 + .5f); if (h == 0) continue; if (D[ch] == null) Touch(cx, cy);
                if (old < 220 && cx > 0 && cy > 0 && cx < N - 1 && cy < N - 1) { int hi = Math.Max(Math.Max(Raw(cx - 1, cy), Raw(cx + 1, cy)), Math.Max(Raw(cx, cy - 1), Raw(cx, cy + 1))); if (hi - old > 70) h = Math.Min(h, (h * old + rnd++ % hi) / hi); } // the foot of a wall shrinks with the wall, so its clean line stays where the blade drew it
                if (Put(ch, i, cx, cy, old, Math.Max(0, old - h)) == 3) paid++; if (S[ch][i] < 128) { if (D[ch][i] == 0 && surface != null && surface[(cy >> 2) * County.Size + (cx >> 2)] == (byte)Surf.Ice) S[ch][i] = 208; else if (S[ch][i] < 50) S[ch][i] = 50; } Mark(ch); hit = true; // warm water leaves clear ice
            }
            if (hit) Changed(x0, y0, x1, y1); return paid * CellArea;
        }
        static bool Area(V2 at, float radius, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = y0 = x1 = y1 = 0; float q = at.X + at.Z + radius; if (!(q > -1e5f && q < 1e5f) || !(radius > 0)) return false; x0 = Math.Max(0, (int)MathF.Floor((at.X - radius) * 4)); y0 = Math.Max(0, (int)MathF.Floor((at.Z - radius) * 4)); x1 = Math.Min(N, (int)MathF.Ceiling((at.X + radius) * 4) + 1); y1 = Math.Min(N, (int)MathF.Ceiling((at.Z + radius) * 4) + 1); return x0 < x1 && y0 < y1;
        }
    }
}
