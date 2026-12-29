using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>
    /// The floor and the snow on it, as one surface: nested square grids round the player that the vertex shader lifts to ground + snow.
    /// Also keeps every map texture the other shaders read (Tenfoot.hlsl) in step with the rules.
    /// </summary>
    public class LandView : MonoBehaviour
    {
        const int NearN = 512, NearHalf = NearN/2, Grain = 16, Tile = 64, ClimN = 128, ClimCell = County.Size/ClimN, Levels = 8, Regions = 5;
        public const float Fold = 60; // "metres along" in _TF_Road runs 0..60..0..60: a half float cannot hold a kilometre and a dash at once
        public Material Mat; /// <summary>Where the detail is right now (metres).</summary>
        public Vector2 Centre;
        Mesh mesh; int meshN; Texture2D ground, groundN, surf, road, far, near, climate, staging; bool copy; float packN = -9; RectInt packRect; readonly float[] ao = new float[513*513]; byte[] walls;
        ushort[] half, dep; byte[] sta; int nx = -1, nz = -1; readonly CellRect[] squares = new CellRect[16]; readonly ushort[] deg = new ushort[256]; bool nearDirty, farDirty, climDirty, lifeMoving; float farWait;
        readonly float[] thaw = new float[Regions], life = new float[Regions], waveR = new float[Regions], share = new float[ClimN*ClimN*Regions], lifeGoal = new float[ClimN*ClimN], lifeNow = new float[ClimN*ClimN], wave = new float[ClimN*ClimN]; readonly V2[] waveFrom = new V2[Regions]; Camera cam; bool ready;
        readonly Vector4[] marks = new Vector4[12]; readonly Vector4[] markKinds = new Vector4[12];
        static readonly int IdGround = Shader.PropertyToID("_TF_Ground"), IdGroundN = Shader.PropertyToID("_TF_GroundN"), IdSurf = Shader.PropertyToID("_TF_Surf"), IdRoad = Shader.PropertyToID("_TF_Road"), IdFar = Shader.PropertyToID("_TF_SnowFar"), IdNear = Shader.PropertyToID("_TF_SnowNear"),
            IdRect = Shader.PropertyToID("_TF_NearRect"), IdClimate = Shader.PropertyToID("_TF_Climate"), IdPack = Shader.PropertyToID("_TF_Pack"), IdC = Shader.PropertyToID("_LandC"), IdMark = Shader.PropertyToID("_LandMark"), IdMarkK = Shader.PropertyToID("_LandMarkK"), IdMarkN = Shader.PropertyToID("_LandMarkN"), IdLake = Shader.PropertyToID("_LandLake");

        // ------------------------------------------------------------ start
        public void Init()
        {
            half = new ushort[65536]; for (int i = 0; i < 65536; i++) half[i] = Half(i*SnowField.Unit); for (int i = 0; i < 256; i++) deg[i] = Half(i/255f); dep = new ushort[NearN*NearN]; sta = new byte[NearN*NearN];
            var sh = Resources.Load<Shader>("Shaders/Land"); if (sh == null) Debug.LogError("Land.shader is missing"); else Mat = new Material(sh) { name = "Land", hideFlags = HideFlags.DontSave };
            var t = SystemInfo.graphicsDeviceType; copy = Application.platform != RuntimePlatform.WebGLPlayer && t != GraphicsDeviceType.OpenGLES3 && (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0;
            G.On += Heard; Refresh();
        }
        void OnDestroy() { G.On -= Heard; Drop(); if (mesh) Destroy(mesh); if (Mat) Destroy(Mat); }
        void Drop() { foreach (var t in new[] { ground, groundN, surf, road, far, near, climate, staging }) if (t) Destroy(t); }
        /// <summary>Makes every texture again: after a load, a lost context, or when the county itself has changed.</summary>
        public void Refresh()
        {
            Drop(); if (G.C == null) return; ready = false; var c = G.C;
            try
            {
                BakeOcclusion(c); MakeGround(c); MakeSurf(c); MakeRoad(c); MakeNormals(c); FindMarks(c);
                near = New(NearN, TextureFormat.RGHalf, TextureWrapMode.Repeat, FilterMode.Bilinear, "SnowNear"); far = New(County.Size, TextureFormat.RGHalf, TextureWrapMode.Clamp, FilterMode.Bilinear, "SnowFar"); if (copy) staging = New(Tile, TextureFormat.RGHalf, TextureWrapMode.Clamp, FilterMode.Point, "SnowTile");
                climate = New(ClimN, TextureFormat.RGBA32, TextureWrapMode.Clamp, FilterMode.Bilinear, "Climate"); Shares(c); nx = nz = -1;
                if (G.R?.S != null) { var s = G.R.S; for (int r = 0; r < Regions; r++) if (s.Thawed != null && r < s.Thawed.Length && s.Thawed[r]) { thaw[r] = 1; life[r] = Mathf.Max(life[r], 1); } Array.Clear(lifeGoal, 0, lifeGoal.Length); segSeen = siteSeen = null; Census(); Array.Copy(lifeGoal, lifeNow, lifeNow.Length); }
                AllFar(); climDirty = true; ready = true; Upload(new Vector2(c.Start.X, c.Start.Z)); Bind();
            }
            catch (Exception e) { Debug.LogException(e); }
        }
        static Texture2D New(int n, TextureFormat f, TextureWrapMode w, FilterMode m, string name, int h = 0) => new(n, h == 0 ? n : h, f, false, true) { wrapMode = w, filterMode = m, name = name, anisoLevel = 0, hideFlags = HideFlags.DontSave };
        void Bind()
        {
            Shader.SetGlobalTexture(IdGround, ground); Shader.SetGlobalTexture(IdGroundN, groundN); Shader.SetGlobalTexture(IdSurf, surf); Shader.SetGlobalTexture(IdRoad, road); Shader.SetGlobalTexture(IdFar, far); Shader.SetGlobalTexture(IdNear, near); Shader.SetGlobalTexture(IdClimate, climate); Shader.SetGlobalFloat(IdPack, G.PackLevel);
            Shader.SetGlobalVector(IdLake, new Vector4(G.C.LakeCentre.X, G.C.LakeCentre.Z, Mathf.Max(1, G.C.LakeRX), Mathf.Max(1, G.C.LakeRZ)));
        }
        static ushort Half(float f)
        {
            int b = BitConverter.SingleToInt32Bits(f), s = (b >> 16) & 0x8000; b = (b & 0x7fffffff)+0x1000; int e = (b >> 23)-112; if (e <= 0) return (ushort)s; if (e >= 31) return (ushort)(s | 0x7bff); return (ushort)(s | (e << 10) | ((b >> 13) & 0x3ff));
        }

        // ------------------------------------------------------------ what never changes
        void MakeGround(County c)
        {
            int n = County.Size+1; var f = SystemInfo.SupportsTextureFormat(TextureFormat.RGFloat) ? TextureFormat.RGFloat : SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat) ? TextureFormat.RGBAFloat : TextureFormat.RGHalf; ground = New(n, f, TextureWrapMode.Clamp, FilterMode.Point, "Ground"); bool pack = c.Pack != null;
            if (f == TextureFormat.RGHalf) { var a = ground.GetPixelData<ushort>(0); for (int i = 0; i < n*n; i++) { a[i*2] = Half(c.Heights[i]); a[i*2+1] = Half(pack ? c.Pack[i] : 0); } }
            else { int k = f == TextureFormat.RGFloat ? 2 : 4; var a = ground.GetPixelData<float>(0); for (int i = 0; i < n*n; i++) { a[i*k] = c.Heights[i]; a[i*k+1] = pack ? c.Pack[i] : 0; } }
            ground.Apply(false, true); int x0 = n, x1 = 0, z0 = n, z1 = 0; if (pack) for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) if (c.Pack[z*n+x] > .01f) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; }
            packRect = x1 < x0 ? new RectInt(0, 0, 0, 0) : new RectInt(Mathf.Max(0, x0-2), Mathf.Max(0, z0-2), Mathf.Min(County.Size, x1+2)-Mathf.Max(0, x0-2), Mathf.Min(County.Size, z1+2)-Mathf.Max(0, z0-2));
        }
        void MakeSurf(County c)
        {
            int n = County.Size; surf = New(n, TextureFormat.RGBA32, TextureWrapMode.Clamp, FilterMode.Point, "Surf"); var a = surf.GetPixelData<Color32>(0); bool rd = c.RoadAcross != null && c.RoadHalf != null;
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                int i = z*n+x; byte hw = rd ? (byte)Mathf.Clamp(c.RoadHalf[i]*(255/16f), 0, 255) : (byte)0, ok = 0;
                if (rd && x > 0 && z > 0 && x < n-1 && z < n-1 && Mathf.Abs(c.RoadAcross[i]) < c.RoadHalf[i]+1)
                {   // paint only where the distance to the middle of the road is one clean slope: not where two roads meet
                    float gx = (c.RoadAcross[i+1]-c.RoadAcross[i-1])*.5f, gz = (c.RoadAcross[i+n]-c.RoadAcross[i-n])*.5f, g = gx*gx+gz*gz, bend = Mathf.Abs(c.RoadAcross[i+1]+c.RoadAcross[i-1]-2*c.RoadAcross[i])+Mathf.Abs(c.RoadAcross[i+n]+c.RoadAcross[i-n]-2*c.RoadAcross[i]);
                    if (g > .72f && g < 1.35f && bend < .45f && Mathf.Abs(c.RoadHalf[i+1]-c.RoadHalf[i-1])+Mathf.Abs(c.RoadHalf[i+n]-c.RoadHalf[i-n]) < .5f) ok = 255;
                }
                a[i] = new Color32(c.Surface[i], c.RegionAt[i], hw, ok);
            }
            surf.Apply(false, true);
        }
        void MakeRoad(County c)
        {
            int n = County.Size; road = New(n, TextureFormat.RGHalf, TextureWrapMode.Clamp, FilterMode.Bilinear, "Road"); var a = road.GetPixelData<uint>(0); ushort none = Half(99); if (c.RoadAcross == null || c.RoadAlong == null) { for (int i = 0; i < n*n; i++) a[i] = none; }
            else for (int i = 0; i < n*n; i++) { float t = c.RoadAlong[i] % (Fold*2); if (t < 0) t += Fold*2; if (t > Fold) t = Fold*2-t; a[i] = Half(Mathf.Clamp(c.RoadAcross[i], -99, 99)) | (uint)Half(t) << 16; }
            road.Apply(false, true);
        }
        /// <summary>How much sky each place sees past hills (every 2 m), and the dark beside walls.</summary>
        void BakeOcclusion(County c)
        {
            const int m = 513; int w = County.Size+1; int[] ox = { 1, 1, 0, -1, -1, -1, 0, 1 }, oz = { 0, 1, 1, 1, 0, -1, -1, -1 }, rad = { 4, 12, 32 };
            for (int z = 0; z < m; z++) for (int x = 0; x < m; x++)
            {
                int gx = x*2, gz = z*2; float h = c.Heights[gz*w+gx], sum = 0; for (int d = 0; d < 8; d++) { float up = 0, k = (d & 1) == 0 ? 1 : .7071f; for (int q = 0; q < 3; q++) { int r = Mathf.RoundToInt(rad[q]*k), qx = Mathf.Clamp(gx+ox[d]*r, 0, w-1), qz = Mathf.Clamp(gz+oz[d]*r, 0, w-1); float s = (c.Heights[qz*w+qx]-h)/rad[q]; if (s > up) up = s; } sum += up/Mathf.Sqrt(1+up*up); }
                ao[z*m+x] = 1-sum/8*.85f;
            }
        }
        void MakeNormals(County c)
        {
            int n = County.Size; walls = new byte[n*n]; Array.Fill(walls, (byte)255); if (c.Solids != null) foreach (var s in c.Solids)
            {   // where a wall stands on the ground it is always a little dark
                float cs = Mathf.Cos(s.Yaw), sn = Mathf.Sin(s.Yaw), r = Mathf.Abs(s.HX*cs)+Mathf.Abs(s.HZ*sn)+3.5f, q = Mathf.Abs(s.HX*sn)+Mathf.Abs(s.HZ*cs)+3.5f; int x0 = Mathf.Clamp((int)(s.Pos.X-r), 0, n-1), x1 = Mathf.Clamp((int)(s.Pos.X+r), 0, n-1), z0 = Mathf.Clamp((int)(s.Pos.Z-q), 0, n-1), z1 = Mathf.Clamp((int)(s.Pos.Z+q), 0, n-1);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float dx = x+.5f-s.Pos.X, dz = z+.5f-s.Pos.Z, u = Mathf.Abs(dx*cs-dz*sn)-s.HX, v = Mathf.Abs(dx*sn+dz*cs)-s.HZ, d = u > 0 && v > 0 ? Mathf.Sqrt(u*u+v*v) : Mathf.Max(u, v); if (d < 3.4f) walls[z*n+x] = (byte)(walls[z*n+x]*(1-.5f*Mathf.Exp(-Mathf.Max(d, 0)*.9f))); }
            }
            groundN = New(n, TextureFormat.RGBA32, TextureWrapMode.Clamp, FilterMode.Bilinear, "GroundN"); Normals(c, new RectInt(0, 0, n, n)); groundN.Apply(false, false); packN = G.PackLevel;
        }
        void Normals(County c, RectInt q)
        {
            int n = County.Size, w = n+1; var a = groundN.GetPixelData<Color32>(0); float k = G.PackLevel; var H = c.Heights; var P = c.Pack; if (P == null || P.Length < w*w) { P = new float[w*w]; }
            for (int z = q.yMin; z < q.yMax; z++) for (int x = q.xMin; x < q.xMax; x++)
            {
                int i = z*w+x; float h0 = H[i]+P[i]*k, h1 = H[i+1]+P[i+1]*k, h2 = H[i+w]+P[i+w]*k, h3 = H[i+w+1]+P[i+w+1]*k, dx = (h1+h3-h0-h2)*.5f, dz = (h2+h3-h0-h1)*.5f, l = 1/Mathf.Sqrt(1+dx*dx+dz*dz), d = Noise.Hash(x, z, 5), e = Noise.Hash(x, z, 9);
                int ax = x >> 1, az = z >> 1; float fx = (x & 1)*.5f+.25f, fz = (z & 1)*.5f+.25f; int j = az*513+ax; float o = Mathf.Lerp(Mathf.Lerp(ao[j], ao[j+1], fx), Mathf.Lerp(ao[j+513], ao[j+514], fx), fz);
                a[z*n+x] = new Color32((byte)((-dx*l*.5f+.5f)*254.99f+d), (byte)((-dz*l*.5f+.5f)*254.99f+e), (byte)(o*walls[z*n+x]), (byte)(d*255));
            }
        }
        /// <summary>Words on the road: the speed limit where you come into the village, SLOW before the bends.</summary>
        void FindMarks(County c)
        {
            int n = 0; if (c.Roads != null) foreach (var r in c.Roads)
            {
                if (r == null || r.Surface != Surf.Asphalt || r.Pts == null || r.Pts.Length < 8 || r.HalfWidth < 2.4f) continue; float step = r.Region == Region.Pass ? 110 : 150;
                for (float s = 34; s < r.Length-20 && n < marks.Length; s += step)
                {
                    if (!r.Main && n > 7) break; V2 p = r.At(s), d = r.Dir(s); var reg = c.RegionOf(p.X, p.Z); if (reg == Region.City || reg == Region.Station) continue; if (c.SurfaceAt(p.X, p.Z) != Surf.Asphalt) continue; int side = (n & 1) == 0 ? 1 : -1; V2 at = p+d.Right*(-r.HalfWidth*.5f*side), dir = d*side; // they keep to the left here
                    marks[n] = new Vector4(at.X, at.Z, dir.X, dir.Z); markKinds[n] = new Vector4(reg == Region.Village ? 0 : 1, 0, 0, 0); n++;
                }
            }
            Shader.SetGlobalVectorArray(IdMark, marks); Shader.SetGlobalVectorArray(IdMarkK, markKinds); Shader.SetGlobalInteger(IdMarkN, n);
        }

        // ------------------------------------------------------------ the snow
        void AllFar() { var a = far.GetPixelData<uint>(0); while (G.Snow.TakeCoarse(out _)) { } for (int z = 0; z < County.Size; z += 128) for (int x = 0; x < County.Size; x += 128) Coarse(x, z, 128, a, County.Size, x, z); far.Apply(false, copy); farDirty = false; }
        void Coarse(int mx, int mz, int n, NativeArray<uint> to, int w, int ox, int oz) { G.Snow.CopyCoarse(mx, mz, n, n, dep, sta); for (int z = 0; z < n; z++) { int i = z*n, o = (oz+z)*w+ox; for (int x = 0; x < n; x++, i++) to[o+x] = half[dep[i]] | (uint)deg[sta[i]] << 16; } }
        void Pull(int x0, int z0, int x1, int z1)
        {
            x0 = Math.Max(x0, nx); z0 = Math.Max(z0, nz); x1 = Math.Min(x1, nx+NearN); z1 = Math.Min(z1, nz+NearN); int w = x1-x0, h = z1-z0; if (w <= 0 || h <= 0) return; G.Snow.CopyWindow(x0, z0, w, h, dep, sta); var a = near.GetPixelData<uint>(0);
            for (int z = 0; z < h; z++) { int i = z*w, row = ((z0+z) & (NearN-1))*NearN; for (int x = 0; x < w; x++, i++) a[row+((x0+x) & (NearN-1))] = half[dep[i]] | (uint)deg[sta[i]] << 16; } nearDirty = true;
        }
        void Upload(Vector2 at)
        {
            int cx = Mathf.Clamp(Mathf.RoundToInt((at.x/SnowField.Cell-NearHalf)/Grain)*Grain, 0, SnowField.N-NearN), cz = Mathf.Clamp(Mathf.RoundToInt((at.y/SnowField.Cell-NearHalf)/Grain)*Grain, 0, SnowField.N-NearN);
            if (nx >= 0) { G.Snow.TakeDirty(new CellRect { X0 = nx, Y0 = nz, X1 = nx+NearN, Y1 = nz+NearN }, out var r); if (!r.Empty) Pull(r.X0, r.Y0, r.X1, r.Y1); } // every frame: fresh dust settles from in there
            if (cx != nx || cz != nz)
            {
                int ox = nx, oz = nz; nx = cx; nz = cz; if (ox < 0 || Math.Abs(cx-ox) >= NearN || Math.Abs(cz-oz) >= NearN) Pull(cx, cz, cx+NearN, cz+NearN);
                else { if (cx > ox) Pull(ox+NearN, cz, cx+NearN, cz+NearN); else if (cx < ox) Pull(cx, cz, ox, cz+NearN); if (cz > oz) Pull(cx, oz+NearN, cx+NearN, cz+NearN); else if (cz < oz) Pull(cx, cz, cx+NearN, oz); }
                Shader.SetGlobalVector(IdRect, new Vector4(nx*SnowField.Cell, nz*SnowField.Cell, (nx+NearN)*SnowField.Cell, (nz+NearN)*SnowField.Cell));
            }
            if (nearDirty) { near.Apply(false, false); nearDirty = false; }
        }
        void FarStep(float dt)
        {
            farWait -= dt; int n = 0; CellRect q; if (copy)
            {   // up to sixteen changed squares in one small picture, then each to its place on the card
                while (n < 16 && G.Snow.TakeCoarse(out q)) { squares[n] = q; Coarse(q.X0, q.Y0, 16, staging.GetPixelData<uint>(0), 64, (n & 3)*16, (n >> 2)*16); n++; }
                if (n > 0) { staging.Apply(false, false); for (int i = 0; i < n; i++) Graphics.CopyTexture(staging, 0, 0, (i & 3)*16, (i >> 2)*16, 16, 16, far, 0, 0, squares[i].X0, squares[i].Y0); }
            }
            else { while (n < 12 && G.Snow.TakeCoarse(out q)) { Coarse(q.X0, q.Y0, 16, far.GetPixelData<uint>(0), County.Size, q.X0, q.Y0); n++; farDirty = true; } if (farDirty && farWait <= 0) { far.Apply(false, false); farDirty = false; farWait = 1.6f; } }
        }

        // ------------------------------------------------------------ the weather of each place
        /// <summary>thaw 0 winter .. 1 spring; life 0 nobody .. 1 everybody is home. For a whole region.</summary>
        public void Climate(int region, float thaw, float life) { if (region < 0 || region >= Regions) return; if (this.thaw[region] == thaw && this.life[region] == life) return; this.thaw[region] = Mathf.Clamp01(thaw); this.life[region] = Mathf.Clamp01(life); climDirty = true; }
        /// <summary>Spring has come this far (metres from its start). Call every frame while it rolls; call Climate(region, 1, life) when it is done. Radius 0 or less ends it.</summary>
        public void ThawWave(V2 from, float radius, int region) { if (region < 0 || region >= Regions) return; waveFrom[region] = from; waveR[region] = radius; climDirty = true; }
        /// <summary>How far spring is at a place, 0..1, as the shaders see it.</summary>
        public float ThawAt(float x, float z) => wave[Mathf.Clamp((int)(z/ClimCell), 0, ClimN-1)*ClimN+Mathf.Clamp((int)(x/ClimCell), 0, ClimN-1)]; public float LifeAt(float x, float z) => Mathf.Clamp01(lifeNow[Mathf.Clamp((int)(z/ClimCell), 0, ClimN-1)*ClimN+Mathf.Clamp((int)(x/ClimCell), 0, ClimN-1)]);
        void Heard(GameEvent e) { if (e.Kind == Ev.SegmentOpen || e.Kind == Ev.SiteOpen) census = 0; }
        bool[] segSeen, siteSeen; float census;
        /// <summary>Looks up what is open, whoever opened it.</summary>
        void Census()
        {
            census = 1; var s = G.R?.S; if (s?.SegOpen == null || s.SiteOpen == null) return; segSeen ??= new bool[s.SegOpen.Length]; siteSeen ??= new bool[s.SiteOpen.Length];
            for (int i = 0; i < segSeen.Length && i < s.SegOpen.Length; i++) if (s.SegOpen[i] && !segSeen[i]) { segSeen[i] = true; SegLife(i); } for (int i = 0; i < siteSeen.Length && i < s.SiteOpen.Length; i++) if (s.SiteOpen[i] && !siteSeen[i]) { siteSeen[i] = true; SiteLife(i); }
        }
        void SegLife(int i) { var s = G.C.Segments; if (s != null && i >= 0 && i < s.Length) Blob(s[i].Mid, Mathf.Clamp(s[i].Radius, 16, 60)+8); }
        void SiteLife(int i) { var s = G.C.Sites; if (s != null && i >= 0 && i < s.Length) Blob(s[i].Pos, Mathf.Max(s[i].HX, s[i].HZ)+16); }
        void Blob(V2 at, float r) { int x0 = Mathf.Clamp((int)((at.X-r)/ClimCell), 0, ClimN-1), x1 = Mathf.Clamp((int)((at.X+r)/ClimCell), 0, ClimN-1), z0 = Mathf.Clamp((int)((at.Z-r)/ClimCell), 0, ClimN-1), z1 = Mathf.Clamp((int)((at.Z+r)/ClimCell), 0, ClimN-1); for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float dx = (x+.5f)*ClimCell-at.X, dz = (z+.5f)*ClimCell-at.Z, k = 1-Mathf.SmoothStep(0, 1, (Mathf.Sqrt(dx*dx+dz*dz)-r*.55f)/(r*.45f)); int i = z*ClimN+x; if (k > lifeGoal[i]) lifeGoal[i] = k; } lifeMoving = true; }
        void Shares(County c)
        {
            Array.Clear(share, 0, share.Length); const float one = 1f/(ClimCell*ClimCell/4); for (int z = 0; z < County.Size; z += 2) for (int x = 0; x < County.Size; x += 2) share[((z/ClimCell)*ClimN+x/ClimCell)*Regions+Mathf.Clamp(c.RegionAt[z*County.Size+x], 0, Regions-1)] += one;
        }
        void ClimateStep(float dt)
        {
            if (lifeMoving) { lifeMoving = false; float k = dt*.9f; for (int i = 0; i < lifeNow.Length; i++) { float d = lifeGoal[i]-lifeNow[i]; if (d > 0) { lifeNow[i] += Mathf.Min(d, k); if (d > k) lifeMoving = true; } } climDirty = true; }
            if (!climDirty) return; climDirty = false; var a = climate.GetPixelData<Color32>(0);
            for (int z = 0; z < ClimN; z++) for (int x = 0; x < ClimN; x++)
            {
                int i = z*ClimN+x, q = i*Regions; float t = 0, l = 0; for (int r = 0; r < Regions; r++) { float w = share[q+r]; if (w <= 0) continue; float tr = thaw[r]; if (tr < 1 && waveR[r] > 0) { float dx = (x+.5f)*ClimCell-waveFrom[r].X, dz = (z+.5f)*ClimCell-waveFrom[r].Z, d = Mathf.Sqrt(dx*dx+dz*dz)+(Noise.Hash(x, z, 77)-.5f)*7+(Noise.Value(x*.21f, z*.21f, 31)-.5f)*26; float f = Mathf.Clamp01((waveR[r]-d)/22); if (f > tr) tr = f; } t += w*tr; l += w*life[r]; }
                l = Mathf.Max(l, lifeNow[i]); wave[i] = t; float wet = Mathf.Clamp01(4*t*(1-t)+.30f*t+.18f*lifeNow[i]); a[i] = new Color32((byte)(t*255), (byte)(Mathf.Clamp01(l)*255), (byte)(wet*255), 0);
            }
            climate.Apply(false, false);
        }

        // ------------------------------------------------------------ the frame
        public void Step(float dt)
        {
            if (!ready || Mat == null) return;
            try
            {
                Find(); if ((census -= dt) <= 0) Census(); Upload(Centre); FarStep(dt); ClimateStep(dt); Shader.SetGlobalFloat(IdPack, G.PackLevel);
                if (packRect.width > 0 && Mathf.Abs(G.PackLevel-packN) > (G.PackLevel <= 0 || G.PackLevel >= 1 ? 0 : .04f)) { packN = G.PackLevel; Normals(G.C, packRect); groundN.Apply(false, false); }
                Draw();
            }
            catch (Exception e) { if (Time.frameCount % 600 == 1) Debug.LogException(e); }
        }
        void Find()
        {
            if (!cam) cam = Camera.main; Vector3 t = G.Truck ? G.Truck.transform.position : Vector3.zero; Vector2 truck = new(t.x, t.z); if (truck == Vector2.zero) truck = new Vector2(G.C.Start.X, G.C.Start.Z); if (!cam) { Centre = truck; return; }
            Vector3 c = cam.transform.position, f = cam.transform.forward; float up = Mathf.Max(2, c.y-G.Floor(Mathf.Clamp(c.x, 0, 1023), Mathf.Clamp(c.z, 0, 1023))), reach = f.y < -.05f ? Mathf.Min(up/-f.y, up*2+14) : up*2+14; Vector2 eye = new(c.x, c.z), look = eye+new Vector2(f.x, f.z)*reach*.6f;
            Centre = Vector2.Lerp(look, (eye+truck)*.5f, Mathf.Clamp01((70-(eye-truck).magnitude)/25)); Centre.x = Mathf.Clamp(Centre.x, -400, 1424); Centre.y = Mathf.Clamp(Centre.y, -400, 1424);
        }
        void Draw()
        {
            int tier = G.Look ? Mathf.Clamp(G.Look.Tier, 0, 3) : 2, n = tier == 0 ? 80 : tier == 1 ? 120 : tier == 2 ? 160 : 192; if (!mesh || meshN != n) Grid(n);
            if (tier == 0) Mat.EnableKeyword("_LOW"); else Mat.DisableKeyword("_LOW");
            float end = n*.5f-1; Shader.SetGlobalVector(IdC, new Vector4(Centre.x, Centre.y, end*.72f, end)); var p = new RenderParams(Mat) { worldBounds = new Bounds(new Vector3(Centre.x, 60, Centre.y), new Vector3(9000, 1200, 9000)), receiveShadows = true, layer = 0, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera };
            float s = SnowField.Cell; Vector2 last = default; for (int l = 0; l < Levels; l++, s *= 2)
            {
                Vector2 c = new(Mathf.Floor(Centre.x/(2*s)+.5f)*2*s, Mathf.Floor(Centre.y/(2*s)+.5f)*2*s); int sub = 0; if (l > 0) { int ox = Mathf.Clamp(Mathf.RoundToInt((last.x-c.x)/s), -1, 1), oz = Mathf.Clamp(Mathf.RoundToInt((last.y-c.y)/s), -1, 1); sub = 1+(oz+1)*3+ox+1; } last = c;
                p.shadowCastingMode = s*n*.5f < 170 ? ShadowCastingMode.On : ShadowCastingMode.Off; Graphics.RenderMesh(p, mesh, sub, Matrix4x4.TRS(new Vector3(c.x+SnowField.Cell*.5f, 0, c.y+SnowField.Cell*.5f), Quaternion.identity, new Vector3(s, 1, s)));
            }
        }
        /// <summary>One square grid and ten ways to draw it: whole, or with the middle left out where the finer grid lies (which can sit one cell off either way).</summary>
        void Grid(int n)
        {
            if (mesh) Destroy(mesh); meshN = n; mesh = new Mesh { name = "Land", hideFlags = HideFlags.DontSave }; int w = n+1, h = n/2; var v = new Vector3[w*w]; for (int z = 0; z < w; z++) for (int x = 0; x < w; x++) v[z*w+x] = new Vector3(x-h, 0, z-h); mesh.indexFormat = w*w > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetVertices(v); mesh.subMeshCount = 10; var b = new Bounds(Vector3.zero, new Vector3(n, 2000, n));
            for (int k = 0; k < 10; k++)
            {
                int hx0 = 0, hx1 = 0, hz0 = 0, hz1 = 0; if (k > 0) { int ox = (k-1) % 3-1, oz = (k-1)/3-1; hx0 = n/4+ox; hx1 = hx0+n/2; hz0 = n/4+oz; hz1 = hz0+n/2; } var idx = new int[(n*n-(hx1-hx0)*(hz1-hz0))*6]; int o = 0;
                for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { if (x >= hx0 && x < hx1 && z >= hz0 && z < hz1) continue; int i = z*w+x; idx[o++] = i; idx[o++] = i+w; idx[o++] = i+w+1; idx[o++] = i; idx[o++] = i+w+1; idx[o++] = i+1; }
                mesh.SetIndices(idx, MeshTopology.Triangles, k, false);
            }
            mesh.bounds = b; mesh.UploadMeshData(true);
        }
    }
}
