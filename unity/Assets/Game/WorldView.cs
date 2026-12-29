using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>
    /// Turns the county into a picture: trees, walls, houses, lamps, everything that stands somewhere. Nothing is an object with a renderer; it is all sorted into
    /// 64 m cells, culled by hand and drawn in batches, one per kind of thing and level of detail. Dig sites are in WorldViewSites.cs, lamps, wires and bunting in WorldViewLines.cs,
    /// the parts that move by themselves in WorldViewMotion.cs.
    /// </summary>
    public sealed partial class WorldView : MonoBehaviour
    {
        const int CellM = 64, CN = County.Size / CellM, Batch = 500;
        /// <summary>A mesh and everywhere it stands in this picture.</summary>
        internal sealed class Run { public Mesh Mesh; public byte Shadow; /* 0 throws none, 1 does, 2 is nothing but a shadow */ public int N; public Matrix4x4[] M = new Matrix4x4[4]; public Vector4[] S = new Vector4[4]; }
        /// <summary>One kind of thing: a model in one colour, with its winter and summer clothes.</summary>
        internal sealed class Kind
        {
            public string Name; public uint Paint; public Bounds B; public float R, H, NearTo; public bool Real, Tree, Lamp, HasSnow, HasLeaf, Melts; public Vector3 LampAt; public Moving[] Moves = Array.Empty<Moving>(); public Vector3[] Chimneys;
            /// <summary>[lod, coat]: coat 0 whole with snow on it, 1 whole with leaves, 2 bare. Lod 0 near, 1 far, 2 a shape on the horizon.</summary>
            public readonly Run[] Runs = new Run[9], Plain = new Run[3], Shade = new Run[3]; public Run Snow, Leaf, Rest;
        }
        internal struct Item { public Kind K; public Vector3 P; public Matrix4x4 M; public float S, R, Phase, Lit, Shed, Grow; public byte Reg; public bool Awake, OnPack; /* Awake: something about it is changing. OnPack: stands on the packed snow and goes down with it */ }

        readonly Dictionary<(string, uint), Kind> kinds = new(); readonly List<Run> runs = new(); Item[] items = Array.Empty<Item>(); int itemN; readonly int[][] cells = new int[CN * CN][]; readonly Bounds[] cellBox = new Bounds[CN * CN]; bool ready; int failures; MaterialPropertyBlock block;
        readonly Vector4[] states = new Vector4[Batch], tints = new Vector4[Batch]; static readonly int StateId = Shader.PropertyToID("_State"), TintId = Shader.PropertyToID("_Tint"), FogId = Shader.PropertyToID("_TF_Fog"), TimeId = Shader.PropertyToID("_TF_Time"), WindId = Shader.PropertyToID("_TF_Wind");
        readonly Plane[] planes = new Plane[6]; Vector3 eye; Camera cam; float clock, reach = 600, nearK = 1, dotFrom = 350, shadowFar = 60; int tier = -1; /// <summary>What was drawn last time, for tests: batches, things, triangles.</summary>
        public int Batches, Things, Triangles;

        // ---------------------------------------------------------------- setting up
        public void Init()
        {
            try
            {
                block = new MaterialPropertyBlock(); for (int i = 0; i < Batch; i++) tints[i] = Vector4.one; Tier(); Places(); Boot.Do("sites", InitSites); Boot.Do("lamps", InitLamps); Boot.Do("wires", InitWires); Sort(); G.On += Heard; ready = true;
            }
            catch (Exception e) { Debug.LogError("TFD world: " + e); }
        }
        void OnDestroy() { G.On -= Heard; CloseLines(); }
        void Tier()
        {
            int t = G.Look ? G.Look.Tier : 2; if (t == tier) return; tier = t; bool phone = Application.isMobilePlatform; reach = phone ? 330 : tier <= 0 ? 340 : tier == 1 ? 480 : tier == 2 ? 720 : 900; nearK = phone || tier <= 0 ? .5f : tier == 1 ? .72f : tier == 2 ? 1 : 1.35f; dotFrom = phone || tier <= 0 ? 150 : tier == 1 ? 230 : tier == 2 ? 350 : 460; shadowFar = tier <= 0 ? 0 : tier == 1 ? 45 : 80;
        }
        /// <summary>Who stands in when a model has not come out of the workshop: something like it is better than a crate.</summary>
        static readonly string[,] Doubles = { { "block_b", "block_a" }, { "block_c", "block_a" }, { "block_d", "block_a" }, { "hotel_grand", "block_a" }, { "library", "block_a" }, { "store", "block_a" }, { "cinema", "block_a" }, { "station_hall", "terrace" }, { "pub", "cottage_b" }, { "shop", "cottage_c" }, { "school", "terrace" }, { "caravan", "ice_hut" }, { "roof_shed", "hut" }, { "hut", "ice_hut" }, { "taxi", "car_a" }, { "car_b", "car_a" }, { "car_a", "car_b" }, { "tractor", "van" }, { "tram", "bus" }, { "bus", "coach" }, { "kiosk", "tea_stall" }, { "market_stall", "tea_stall" }, { "tea_stall", "ice_hut" }, { "lamp_modern", "street_lamp" }, { "city_lamp", "street_lamp" }, { "street_lamp", "city_lamp" }, { "snowman", "cairn" }, { "bench", "picnic_table" }, { "bus_shelter", "ice_hut" } };
        internal static string Cast(string model) { for (int hop = 0; hop < 3 && !Models.Has(model); hop++) { string to = null; for (int i = 0; i < Doubles.GetLength(0) && to == null; i++) if (Doubles[i, 0] == model) to = Doubles[i, 1]; if (to == null) break; model = to; } return model; }
        internal Kind KindOf(string model, uint paint = 0)
        {
            model = Cast(model); var key = (model ?? "", paint); if (kinds.TryGetValue(key, out var k)) return k; k = new Kind { Name = key.Item1, Paint = paint, Real = Models.Has(model), B = Models.Bound(model) }; kinds[key] = k;
            var b = k.B; k.R = Mathf.Max(b.extents.magnitude, .1f); k.H = b.max.y; string n = k.Name; k.Tree = n.StartsWith("pine") || n.StartsWith("oak") || n.StartsWith("birch") || n.StartsWith("apple") || n.StartsWith("tree"); k.Lamp = n.Contains("lamp") && !n.Contains("roof") || n.Contains("streetlight") || n.StartsWith("lantern"); k.HasSnow = Models.Has(model, "snow"); k.Melts = n == "ice_fall" || n == "snowman" || n.StartsWith("icicle"); k.HasLeaf = Models.Has(model, "leaf");
            var lp = Models.Raw(n, "lamp"); k.LampAt = lp != null ? lp.B.center : new Vector3(b.center.x, b.max.y - .35f, b.center.z);
            string far = n + "_far"; bool hasFar = Models.Has(far); for (int c = 0; c < 3; c++) { k.Runs[c] = Make(Coat(n, paint, c, k), true); k.Runs[3 + c] = hasFar ? Make(Coat(far, paint, c, k), false) : Share(k.Runs[c]); k.Runs[6 + c] = k.Tree ? Make(Dot(k, c), false) : k.Runs[3 + c]; }
            int tris = 0; foreach (var q in Models.Find(n).Parts) tris += q.I.Length / 3; k.NearTo = tris > 25000 ? .55f : tris > 14000 ? .7f : tris > 7000 ? .85f : 1;
            if ((k.Tree || tris > 14000 && k.H > 12) && hasFar) for (int c = 0; c < 3; c++) { k.Plain[c] = Share(k.Runs[c]); k.Shade[c] = Make(k.Runs[3 + c]?.Mesh, 2); } // from thirty metres on a tree or a block of flats throws the shadow of its simple cousin
            if (k.HasSnow) k.Snow = Make(Models.Get(n, "snow", paint), true); if (k.HasLeaf) k.Leaf = Make(Models.Get(n, "leaf", paint), true); if (k.Real) FindMoves(k); return k;
        }
        internal Run Make(Mesh m, bool shadow) => Make(m, (byte)(shadow ? 1 : 0));
        Run Make(Mesh m, byte shadow) { if (!m || m.vertexCount == 0) return null; foreach (var o in runs) if (o.Mesh == m && o.Shadow == shadow) return o; var r = new Run { Mesh = m, Shadow = shadow }; runs.Add(r); return r; }
        Run Share(Run r) => r == null ? null : Make(r.Mesh, false);
        /// <summary>The whole model in its winter coat (0), its summer coat (1) or bare (2), in one mesh.</summary>
        static Mesh Coat(string model, uint paint, int coat, Kind k)
        {
            if (coat == 0 && !Models.Has(model, "snow") || coat == 1 && !Models.Has(model, "leaf") || coat == 2) return Models.Get(model, null, paint);
            var b = new Models.Batch(); string extra = coat == 0 ? "snow" : "leaf"; foreach (var p in Models.Find(model).Parts) if (!Models.Special(p.Node) || p.Node == extra) b.Add(p, Matrix4x4.identity, paint); return b.Build(model + (coat == 0 ? "+snow" : "+leaf"));
        }
        /// <summary>A tree on the horizon: a few dozen triangles with the colours of the real one.</summary>
        static Mesh Dot(Kind k, int coat)
        {
            var b = new Models.Batch(); float h = Mathf.Max(k.B.max.y, 1), r = Mathf.Max(k.B.extents.x, k.B.extents.z) * .82f; bool pine = k.Name.StartsWith("pine"); uint bark = Models.Col(0x4A3A2E), green = Models.Col(pine ? coat == 1 ? 0x35603Fu : 0x2A4A3Au : k.Name.StartsWith("apple") ? 0xE9BECBu : 0x79A03Bu), white = Models.Col(0xE6EDF6), leaf = Models.Surf(17, .5f, .2f), snow = Models.Surf(0, .4f, .3f), wood = Models.Surf(13, .5f, .1f);
            b.Rod(new Vector3(0, -.3f, 0), new Vector3(0, pine ? h * .3f : h * .62f, 0), r * .1f, r * .05f, 4, bark, wood, false);
            if (pine) for (int i = 0; i < 3; i++) { float y0 = h * (.12f + i * .26f), y1 = i == 2 ? h : h * (.55f + i * .22f), w = r * (1 - i * .27f); b.Rod(new Vector3(0, y0, 0), new Vector3(0, y1, 0), w, .02f, 6, green, leaf, false); if (coat == 0) b.Rod(new Vector3(0, y0 + (y1 - y0) * .32f, 0), new Vector3(0, y1 + h * .012f, 0), w * .7f, .03f, 6, white, snow, false); }
            else if (coat == 1) { for (int i = 0; i < 4; i++) { float a = i * 1.7f; var c = i == 3 ? new Vector3(0, h * .78f, 0) : new Vector3(Mathf.Sin(a) * r * .42f, h * (.55f + i * .05f), Mathf.Cos(a) * r * .42f); Blob(b, c, new Vector3(r * .62f, h * .24f, r * .62f), green, leaf); } }
            else for (int i = 0; i < 6; i++) { float a = i * 1.05f, l = r * .85f; var o = new Vector3(0, h * (.38f + i * .05f), 0); var e = o + new Vector3(Mathf.Sin(a) * l, h * (.3f - i * .01f), Mathf.Cos(a) * l); b.Rod(o, e, r * .035f, r * .01f, 3, bark, wood, false); if (coat == 0) b.Rod(o + Vector3.up * r * .05f, e + Vector3.up * r * .04f, r * .035f, r * .012f, 3, white, snow, false); }
            return b.Build(k.Name + "_dot" + coat);
        }
        static void Blob(Models.Batch b, Vector3 c, Vector3 s, uint col, uint surf)
        {
            int V(Vector3 n) => b.Point(new Models.Vert { P = c + Vector3.Scale(n, s), N = Models.Pack(n.normalized), C = col, U = surf }); int top = V(Vector3.up), bot = V(Vector3.down), a0 = 0, b0 = 0;
            for (int i = 0; i < 5; i++) { float q = i * Mathf.PI * .4f; int v = V(new Vector3(Mathf.Sin(q) * .86f, .5f, Mathf.Cos(q) * .86f)); if (i == 0) a0 = v; } for (int i = 0; i < 5; i++) { float q = (i + .5f) * Mathf.PI * .4f; int v = V(new Vector3(Mathf.Sin(q) * .86f, -.5f, Mathf.Cos(q) * .86f)); if (i == 0) b0 = v; }
            for (int i = 0; i < 5; i++) { int j = (i + 1) % 5; b.Tri(top, a0 + i, a0 + j); b.Tri(a0 + i, b0 + i, a0 + j); b.Tri(a0 + j, b0 + i, b0 + j); b.Tri(bot, b0 + j, b0 + i); }
        }
        void Places()
        {
            var props = G.C.Props ?? Array.Empty<Prop>(); items = new Item[props.Length + 512]; itemN = 0; for (int i = 0; i < props.Length; i++) { var p = props[i]; if (string.IsNullOrEmpty(p.Model) || p.Model == "tender" /* Life draws it: it leaves with the train */ || !Models.Has(Cast(p.Model))) continue; Put(p.Model, p.Pos, p.Yaw, p.Scale <= 0 ? 1 : p.Scale, p.Paint, (int)p.Region, p.Y); }
        }
        /// <summary>Puts one more thing in the county. Call Sort afterwards.</summary>
        int Put(string model, V2 at, float yaw, float scale, uint paint, int region, float up)
        {
            if (itemN == items.Length) Array.Resize(ref items, itemN * 2); var k = KindOf(model, paint); var pos = new Vector3(at.X, G.C.Ground(at.X, at.Z) + up, at.Z); var turn = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            if (k.R * scale > .9f && k.H * scale < 2.2f && !k.Lamp && G.C.PackAt(at.X, at.Z) < .01f && up == 0) { var n = Slant(at.X, at.Z, k.R * .5f); turn = Quaternion.FromToRotation(Vector3.up, n) * turn; } // low wide things lie along the slope: hedges, walls, fences
            items[itemN] = new Item { K = k, P = pos, S = scale, R = k.R * scale, M = Matrix4x4.TRS(pos, turn, Vector3.one * scale), Reg = (byte)Mathf.Clamp(region, 0, 4), Phase = Noise.Hash((int)(at.X * 8), (int)(at.Z * 8), 5), Grow = 1 }; return itemN++;
        }
        static Vector3 Slant(float x, float z, float r) { r = Mathf.Max(r, .5f); float a = G.C.Ground(x - r, z), b = G.C.Ground(x + r, z), c = G.C.Ground(x, z - r), d = G.C.Ground(x, z + r); return new Vector3((a - b) / (2 * r), 1, (c - d) / (2 * r)).normalized; }
        void Sort()
        {
            var n = new int[CN * CN]; for (int i = 0; i < itemN; i++) n[CellOf(items[i].P)]++; for (int c = 0; c < n.Length; c++) { cells[c] = new int[n[c]]; n[c] = 0; }
            for (int i = 0; i < itemN; i++) { ref var t = ref items[i]; int c = CellOf(t.P); var b = new Bounds(t.P + Vector3.up * t.K.B.center.y * t.S, Vector3.one * t.R * 2.1f); if (n[c] == 0) cellBox[c] = b; else cellBox[c].Encapsulate(b); cells[c][n[c]++] = i; }
        }
        static int CellOf(Vector3 p) => Mathf.Clamp((int)(p.z / CellM), 0, CN - 1) * CN + Mathf.Clamp((int)(p.x / CellM), 0, CN - 1);

        // ---------------------------------------------------------------- the thaw
        readonly float[] thaw = new float[5], spread = new float[5];
        /// <summary>How far the wave has to go: the same sum as in Acts.</summary>
        static float Spread(int r, V2 from) { float far = 40; for (int z = 8; z < County.Size; z += 16) for (int x = 8; x < County.Size; x += 16) if (G.C.RegionAt[z * County.Size + x] == r) far = Mathf.Max(far, (new V2(x, z) - from).Len); return far + 30; }
        void StepThaw() { for (int r = 0; r < 5; r++) { float t = G.Snow != null ? G.Snow.Thaw(r) : 0; var done = G.R.S.Thawed; if (done != null && r < done.Length && done[r] && t <= 0) t = 1; thaw[r] = t; } }
        /// <summary>Spring at a place: it rolls outwards from the bandstand of that region. The snow on things melts in the shader, from the climate map; this is for the leaves.</summary>
        internal float ThawAt(Vector3 p, int r)
        {
            float t = thaw[r]; if (t <= 0 || t >= 1) return t; if (r >= G.C.Regions.Length) return t; var from = G.C.Regions[r].ThawFrom; if (spread[r] <= 0) spread[r] = Spread(r, from); float d = (new V2(p.x, p.z) - from).Len, k = Mathf.Clamp01((Mathf.Lerp(3, spread[r], t) - d) / 24); return k * k * (3 - 2 * k);
        }

        // ---------------------------------------------------------------- the frame
        public void Step(float dt)
        {
            if (!ready || failures > 20) return;
            try { dt = Mathf.Clamp(dt, 0, .05f); clock += dt; Tier(); See(); StepThaw(); Honked(); StepMotion(dt); StepLines(dt); StepSites(dt); Gather(dt); GatherSites(); Flush(); DrawLines(); }
            catch (Exception e) { if (failures++ < 3) Debug.LogException(e); for (int i = 0; i < runs.Count; i++) runs[i].N = 0; }
        }
        void See()
        {
            cam = G.Eye && G.Eye.Cam ? G.Eye.Cam : Camera.main; if (cam) { GeometryUtility.CalculateFrustumPlanes(cam, planes); eye = cam.transform.position; } var fog = Shader.GetGlobalVector(FogId); view = reach; if (fog.x > 1e-5f) view = Mathf.Min(reach, Mathf.Max(110, fog.w + 5.2f / fog.x));
        }
        float view = 600;
        /// <summary>In the picture, or near enough to throw a shadow into it. The top edge does not count: the lake may be looking up.</summary>
        bool Seen(Vector3 p, float r) { if (!cam) return true; for (int i = 0; i < 5; i++) if (i != 3 && planes[i].GetDistanceToPoint(p) < -r) return false; return true; }
        bool SeenBox(in Bounds b, float more)
        {
            if (!cam) return true; var c = b.center; var e = b.extents; for (int i = 0; i < 5; i++) { if (i == 3) continue; var n = planes[i].normal; if (planes[i].GetDistanceToPoint(c) + Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z < -more) return false; } return true;
        }
        internal static void Add(Run r, in Matrix4x4 m, in Vector4 s) { if (r == null) return; if (r.N == r.M.Length) { Array.Resize(ref r.M, r.N * 2); Array.Resize(ref r.S, r.N * 2); } r.M[r.N] = m; r.S[r.N++] = s; }
        void Gather(float dt)
        {
            Things = 0;
            for (int c = 0; c < cells.Length; c++)
            {
                var list = cells[c]; if (list == null || list.Length == 0) continue; float cd = Mathf.Sqrt(cellBox[c].SqrDistance(eye)); if (cd > view || !SeenBox(cellBox[c], cd < 60 ? 12 : 2)) continue;
                for (int j = 0; j < list.Length; j++)
                {
                    ref var t = ref items[list[j]]; if (t.Grow <= 0) continue; var k = t.K; float x = t.P.x - eye.x, y = t.P.y - eye.y, z = t.P.z - eye.z, d = Mathf.Sqrt(x * x + y * y + z * z), far = Mathf.Min(view, Mathf.Max(48, t.R * 150)); if (d > far) continue;
                    if (!Seen(new Vector3(t.P.x, t.P.y + k.B.center.y * t.S, t.P.z), t.R + (d < shadowFar ? 9 : .5f))) continue;
                    if (t.OnPack) { if (t.P.y != t.M.m13 || G.PackLevel < 1) { t.P.y = G.Floor(t.P.x, t.P.z); t.M.m13 = t.P.y; } } else if (t.Reg == 3 && G.PackLevel > .02f && t.P.y + k.H * t.S < G.Floor(t.P.x, t.P.z) - .1f) continue; // under the pack: nobody will see it before the thaw
                    Things++; if (t.Awake) Wake(ref t, dt); float th = ThawAt(t.P, t.Reg); int lod = d < Mathf.Clamp(t.R * 16, 34, 130) * nearK * k.NearTo ? 0 : k.Tree && d > dotFrom ? 2 : 1; var s = new Vector4(t.Lit, -1, t.Phase, 0);
                    float grow = Mathf.Clamp01((far - d) / (far * .1f)); if (k.Melts && th > 0) { if (th >= 1) continue; grow *= 1 - th; } if (grow < 1 || t.Grow != 1) { var m = t.M; Size(ref m, grow * grow * (3 - 2 * grow) * t.Grow); Dress(k, ref t, m, s, th, lod, d); } else Dress(k, ref t, t.M, s, th, lod, d);
                }
            }
        }
        static void Size(ref Matrix4x4 m, float k) { k = Mathf.Max(k, .001f); m.m00 *= k; m.m10 *= k; m.m20 *= k; m.m01 *= k; m.m11 *= k; m.m21 *= k; m.m02 *= k; m.m12 *= k; m.m22 *= k; }
        /// <summary>Puts a thing on the right heap: all of it in one mesh when nothing is going on, in pieces while its snow slides off or its leaves come out.</summary>
        void Dress(Kind k, ref Item t, in Matrix4x4 m, in Vector4 s, float th, int lod, float d)
        {
            bool shed = k.HasSnow && t.Shed > 0, whole = lod > 0 || k.Moves.Length == 0; int coat = th >= 1 ? k.HasLeaf ? 1 : 2 : k.HasSnow && !shed ? 0 : 2;
            if (lod == 0 && whole && d > 30 && k.Shade[coat] != null) { Add(k.Plain[coat], m, s); if (d < shadowFar) Add(k.Shade[coat], m, s); }
            else if (whole) Add(k.Runs[lod * 3 + (lod > 0 && th > .75f && k.HasLeaf ? 1 : coat)], m, s); else { Add(k.Rest, m, s); DrawMoves(k, m, s, t.Phase, 0); if (coat == 0) Add(k.Snow, m, s); if (coat == 1) Add(k.Leaf, m, s); }
            if (lod > 0) return; if (shed && t.Shed < 1 && th < 1) Add(k.Snow, m * Slide(k, t.Shed), s); if (th > 0 && th < 1 && k.Leaf != null) Add(k.Leaf, m * Sprout(k, th), s);
        }
        /// <summary>Snow that has been told to leave: off the front and down when it is a roof, straight down through the branches when it is a tree.</summary>
        static Matrix4x4 Slide(Kind k, float shed)
        {
            float a = shed * shed; if (k.H > 14 || k.Tree) return Matrix4x4.TRS(new Vector3(0, -a * k.H * .4f, 0), Quaternion.identity, new Vector3(1 - .25f * a, 1 - .3f * a, 1 - .25f * a));
            return Matrix4x4.TRS(new Vector3(0, -a * k.H * .95f, Mathf.Sin(shed * 1.571f) * (k.B.extents.z * .75f + .6f)), Quaternion.Euler(shed * 16, 0, 0), new Vector3(1 - .12f * a, 1 - .6f * a, 1 - .35f * a));
        }
        static Matrix4x4 Sprout(Kind k, float th) { float e = 1 - Mathf.Pow(1 - th, 3) * Mathf.Cos(th * 4.7f), s = Mathf.Lerp(.5f, 1, e); var o = k.H < 1.2f ? Vector3.zero : new Vector3(0, k.B.center.y, 0); return Matrix4x4.TRS(o * (1 - s), Quaternion.identity, Vector3.one * s); }

        void Flush()
        {
            Batches = 0; Triangles = 0; var mat = G.Look ? G.Look.World : null; if (!mat) { for (int i = 0; i < runs.Count; i++) runs[i].N = 0; return; } bool inst = SystemInfo.supportsInstancing; if (inst && !mat.enableInstancing) mat.enableInstancing = true;
            var rp = new RenderParams(mat) { receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera, worldBounds = new Bounds(new Vector3(512, 100, 512), new Vector3(1400, 700, 1400)), matProps = block };
            for (int i = 0; i < runs.Count; i++)
            {
                var r = runs[i]; if (r.N == 0) continue; if (!r.Mesh) { r.N = 0; continue; } rp.shadowCastingMode = r.Shadow == 0 || tier <= 0 ? ShadowCastingMode.Off : r.Shadow == 1 ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly; if (r.Shadow == 2 && tier <= 0) { r.N = 0; continue; }
                for (int k = 0; k < r.N; k += Batch)
                {
                    int n = Mathf.Min(Batch, r.N - k); if (inst) { Array.Copy(r.S, k, states, 0, n); block.SetVectorArray(StateId, states); block.SetVectorArray(TintId, tints); Graphics.RenderMeshInstanced(rp, r.Mesh, 0, r.M, n, k); Batches++; }
                    else for (int j = 0; j < n; j++) { block.SetVector(StateId, r.S[k + j]); block.SetVector(TintId, Vector4.one); Graphics.RenderMesh(rp, r.Mesh, 0, r.M[k + j]); Batches++; }
                }
                Triangles += (int)(r.Mesh.GetIndexCount(0) / 3) * r.N; r.N = 0;
            }
        }

        // ---------------------------------------------------------------- what happens
        void Heard(GameEvent e)
        {
            switch (e.Kind)
            {
                case Ev.SegmentOpen: Light(e.A); break;
                case Ev.SiteOpen: Open(e.A); break;
                case Ev.Avalanche: if (G.C.Slopes != null && e.A >= 0 && e.A < G.C.Slopes.Length) Shake(G.C.Slopes[e.A].Bottom, 40); break;
                case Ev.Bought: if (e.Text == "bunting") Bunting(false); if (e.Text == "gritbins") Bins(false); break;
            }
        }
        float honk = 99; /// <summary>Somebody leaned on the horn. With the air horns every roof in earshot lets go; with the old one, whatever is right beside her.</summary>
        void Honked() { if (!G.Truck) return; float t = G.Truck.HornT; if (t < honk && t < .3f) Shake(G.Truck.Pos, G.R.T.Horn ? 48 : 9); honk = t; }
        /// <summary>The horn: snow falls off every roof, branch and post within so many metres.</summary>
        public void Shake(V2 at, float radius)
        {
            for (int c = 0; c < cells.Length; c++) { var l = cells[c]; if (l == null || l.Length == 0 || cellBox[c].SqrDistance(new Vector3(at.X, cellBox[c].center.y, at.Z)) > radius * radius) continue; for (int j = 0; j < l.Length; j++) { ref var t = ref items[l[j]]; if (!t.K.HasSnow || t.Shed > 0) continue; float d = (new V2(t.P.x, t.P.z) - at).Len; if (d > radius) continue; t.Shed = Mathf.Min(-.001f, -d / 90); t.Awake = true; } }
            ShakeSites(at, radius);
        }
        /// <summary>Something about this one is changing: snow on its way down.</summary>
        void Wake(ref Item t, float dt)
        {
            if (t.Shed != 0 && t.Shed < 1) { float was = t.Shed; t.Shed = Mathf.Min(1, t.Shed + dt * (t.Shed < 0 ? 1 : 1.25f)); if (was < 0 && t.Shed >= 0) { t.Shed = Mathf.Max(t.Shed, .001f); if (t.R > 1 && (t.P - eye).sqrMagnitude < 90 * 90) Burst(t.K.Tree ? "powder" : "roof", t.P + Vector3.up * (t.K.H * t.S * .7f), Mathf.Clamp(t.R * .16f, .2f, 1)); } } else t.Awake = false;
        }
        internal static void Burst(string kind, Vector3 at, float power) { if (G.Fx) G.Fx.Burst(kind, at, power); }
    }
}
