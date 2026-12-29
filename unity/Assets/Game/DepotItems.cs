using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TenFoot
{
    /// <summary>What stands in the depot: seven stations, a board or a bench or a table at each, and every part with its hook, its painted outline and its way onto the truck.</summary>
    public partial class DepotView
    {
        enum Kind { Bolt, Person, Map }
        sealed class Station { public string Name; public Slot[] Slots; public Vector3 Cam, Look, Lamp, Board; public float Wide = 62, Yaw, BW = 3.2f, BH = 1.9f, Foot = .78f; public int N; }
        sealed class Item
        {
            public Upgrade U; public int St; public Kind Kind; public Transform Pivot; public GameObject Body, Outline, Hook, Mug; public Vector3 Home, Out, TruckAt; public Quaternion Turn; public float Fit = 1, Lift, Spin, Show, Want, Shake; public Bounds B; public bool Flying, Soon, Away, Can; public double Wait; public float Reach; /* half the size on the wall, for picking and cards */
            public Transform Head, ArmL, ArmR, LegL, LegR; public float Bright = 1, Stand, StandGoal, Phase, Cheer; public Vector2 Panel; public float PanelR; public bool OnScreen;
        }
        sealed class Flight { public Item It; public Vector3 A, Z; public Quaternion Ra, Rz; public float Sa, Sz, T, For; public Action Land; public bool Back; }
        readonly List<Station> stations = new(); readonly List<Item> items = new(); readonly List<Flight> flights = new(); int at = -1, focus = -1; bool dirty; float soonAt; readonly List<UnityEngine.Object> made = new(); static readonly Vector3 StoveAt = new(-6.2f, 0, -3.0f);
        static readonly Dictionary<string, Mesh> kit = new(); static Mesh Kit(string id, Func<Mesh> make) { if (kit.TryGetValue(id, out var m) && m) return m; m = make(); m.hideFlags = HideFlags.DontSave; kit[id] = m; return m; }

        /// <summary>Where things end up on her, in her own space (front axle z 2.15, blade edge z 4.1). Models that are drawn in her space do not need it.</summary>
        static Vector3 On(string id) => id switch
        {
            "edge" => new(0, .3f, 4.05f), "mouldboard" => new(0, 1.2f, 3.9f), "wing_r" => new(1.4f, .8f, 2.6f), "wing_l" => new(-1.4f, .8f, 2.6f), "carbide" => new(0, .2f, 3.7f), "flame" => new(0, .7f, 3.4f), "flame_long" => new(.4f, .7f, 3.4f), "probe" => new(.9f, 1.2f, 3.6f), "brine" => new(0, 1.7f, -1.9f), "beet" => new(0, 2.3f, -1.9f), "brine_wide" => new(0, .7f, -3.4f), "grit" => new(0, .6f, -3.5f), "tow" => new(0, .6f, -3.6f), "sledge" => new(0, .5f, -5), "ballast" => new(0, 1.5f, -1.2f),
            "engine" => new(0, 1.35f, 2.7f), "gearbox" => new(0, .8f, 1.6f), "boost" => new(-1.05f, 2.2f, .7f), "boost_long" => new(-1.05f, 1.4f, .9f), "chains" => new(1.1f, .55f, -1.75f), "horn" => new(.5f, 2.95f, 1.5f), "heater" => new(.6f, 2.6f, .9f), "rug" => new(0, 1.9f, 1.3f), "flask" => new(-.5f, 1.8f, 1.9f), "lights" => new(0, 3, 1.9f), "aerial" => new(-.9f, 2.9f, .9f), "cat" => new(.4f, 1.9f, 2), _ => new(0, 4.1f - 2.8f, 4.1f)
        };

        void Plan()
        {
            stations.Clear(); void S(string name, Vector3 cam, Vector3 board, Vector3 look, float wide, float bw, float bh, params Slot[] slots)
            {
                var to = cam - board; stations.Add(new Station { Name = name, Slots = slots, Cam = cam, Board = board, Look = look, Wide = wide, BW = bw, BH = bh, Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Lamp = slots.Length == 0 ? Vector3.zero : new Vector3(board.x, 0, board.z) + new Vector3(to.x, 0, to.z).normalized * 1.15f + Vector3.up * 2.9f });
            }
            S("Front", new(-2.9f, 1.95f, 6.1f), new(4.6f, 0, 4.3f), new(1.5f, 1.3f, 3.2f), 79, 3.7f, 2.0f, Slot.Blade, Slot.Front);
            S("Back", new(-5.1f, 2.15f, -5.25f), new(2.2f, 0, -5.0f), new(.04f, 1.38f, -3.9f), 68, 2.6f, 1.9f, Slot.Back);
            S("Engine", new(-3.3f, 2.05f, 5.9f), new(-4.9f, 0, .6f), new(-2.95f, 1.36f, .9f), 74, 2.6f, 1.9f, Slot.Engine);
            S("Cab", new(3.9f, 2.7f, -4.0f), new(4.9f, 0, 1.2f), new(3.1f, 1.45f, .94f), 72, 2.6f, 1.9f, Slot.Cab);
            S("Crew", new(-2.6f, 1.75f, -.6f), new(-3.9f, 0, -5.6f), new(-3.1f, .85f, -5.6f), 68, 3.9f, 1.2f, Slot.Crew, Slot.Spring);
            S("Town", new(-2.4f, 2.4f, 1.9f), new(-4.7f, 0, 3.9f), new(-4.3f, .72f, 4.25f), 70, 2.3f, 1.4f, Slot.Town);
            S("Out", new(3.7f, 1.55f, -4.1f), new(0, 0, D), new(.5f, 1.5f, D), 66, 0, 0);
        }
        Pose PoseOf(int k)
        {
            var s = stations[k]; if (Tall && s.Slots.Length > 0) { var mid = new Vector3(s.Board.x, k == 5 ? 1f : k == 4 ? .95f : s.Foot + s.BH * .5f, s.Board.z); return Shot(s.Cam, Vector3.Lerp(mid, s.Look, .22f), k == 0 ? 50 : 46); } return Shot(s.Cam, s.Look, s.Wide);
        }

        // ---------------------------------------------------------------- putting it all up
        void BuildSet()
        {
            TearSet(); Plan(); set = new GameObject("Tonight").transform; set.SetParent(root, false); var r = G.R; items.Clear();
            for (int k = 0; k < stations.Count; k++)
            {
                var s = stations[k]; var list = new List<Upgrade>(); foreach (var sl in s.Slots) foreach (var u in r.All) if (u.Slot == sl && r.Visible(u.Id)) list.Add(u); s.N = list.Count; if (s.Slots.Length == 0) continue; var turn = Quaternion.Euler(0, s.Yaw, 0);
                if (k == 4) Crew(s, k, list, turn); else if (k == 5) Town(s, k, list, turn); else Board(s, k, list, turn);
            }
            Dressing(); Soon(); foreach (var it in items) { it.Show = it.Want = Hanging(it) ? 1 : 0; Settle(it, 0); }
        }
        void TearSet() { flights.Clear(); if (set) { set.gameObject.SetActive(false); Destroy(set.gameObject); } set = null; foreach (var b in bits) if (b.T) Destroy(b.T.gameObject); bits.Clear(); foreach (var o in made) if (o) Destroy(o); made.Clear(); items.Clear(); focus = -1; }
        static readonly int IState = Shader.PropertyToID("_State"), ITint = Shader.PropertyToID("_Tint"); static MaterialPropertyBlock block; static readonly List<MeshRenderer> found = new();
        /// <summary>Indoors: no snow settles on it, its lamps are lit, and it can be picked out by the light.</summary>
        static void Warm(GameObject g, float bright = 1) { block ??= new MaterialPropertyBlock(); block.SetVector(IState, new Vector4(1, 1, 0, 0)); block.SetVector(ITint, new Vector4(bright, bright, bright, 1)); g.GetComponentsInChildren(true, found); foreach (var r in found) r.SetPropertyBlock(block); found.Clear(); }
        Transform Piece(string name, Mesh m, Vector3 p, Quaternion q, Transform under = null, float scale = 1) { var g = new GameObject(name); g.transform.SetParent(under ? under : set, false); g.transform.localPosition = p; g.transform.localRotation = q; g.transform.localScale = Vector3.one * scale; if (m) { Models.Dress(g, m); Warm(g); } return g.transform; }

        void Board(Station s, int k, List<Upgrade> list, Quaternion turn)
        {
            string id = $"board {s.BW:0.0} {s.BH:0.0}"; Piece("board", Kit(id, () => DepotKit.Board(s.BW, s.BH, s.Foot)), s.Board, turn); int n = list.Count; if (n == 0) return;
            for (int l = -1; l < 2; l += 2) { var lp = s.Board + turn * new Vector3(l * s.BW * .28f, s.Foot + s.BH + .02f, 0); Piece("lamp", Kit("lamp arm", () => DepotKit.Lamp(false)), lp, turn, null, .8f); }
            int cols = 1; float best = -1; for (int c = 1; c <= n; c++) { int rw = (n + c - 1) / c; float cw = s.BW / c, ch = s.BH / rw, q = Mathf.Min(cw, ch * 1.5f); if (q > best + .001f) { best = q; cols = c; } }
            int rows = (n + cols - 1) / cols; for (int i = 0; i < n; i++)
            {
                int row = i / cols, inRow = Mathf.Min(cols, n - row * cols), col = i % cols; float cw = s.BW / inRow, ch = s.BH / rows; if (cw > s.BW / cols * 1.35f) cw = s.BW / cols * 1.35f; var c = new Vector3((inRow - 1) * .5f * cw - col * cw, s.Foot + s.BH - (row + .5f) * ch + .03f, 0); Hang(list[i], k, s.Board, turn, c, Mathf.Min(cw * .84f, 1.75f), ch * .74f);
            }
        }
        void Hang(Upgrade u, int k, Vector3 board, Quaternion turn, Vector3 c, float w, float h)
        {
            var it = Make(u, k); var size = it.B.size; bool side = size.z > size.x * 1.25f && size.z > .5f; var own = Quaternion.Euler(0, side ? 90 : 0, 0); float lx = side ? size.z : size.x, lz = side ? size.x : size.z, fit = Mathf.Min(1, w / Mathf.Max(.02f, lx), h / Mathf.Max(.02f, size.y), .95f / Mathf.Max(.02f, lz)); fit = Mathf.Max(fit, Mathf.Min(1.6f, Mathf.Min(w * .62f / Mathf.Max(.02f, lx), h * .62f / Mathf.Max(.02f, size.y)), .5f / Mathf.Max(.02f, lz)));
            it.Fit = fit; float deep = lz * fit * .5f + .05f; it.Out = turn * Vector3.forward; it.Home = board + turn * (c + new Vector3(0, 0, deep)); it.Turn = turn * own; it.Reach = Mathf.Max(lx, size.y) * fit * .5f;
            var flat = Matrix4x4.TRS(Vector3.zero, own, Vector3.one * fit) * Matrix4x4.Translate(-it.B.center); it.Outline = Piece("outline", Outline(u, flat, fit), board + turn * new Vector3(c.x, c.y, -.0105f), turn).gameObject; var rr = it.Outline.GetComponent<MeshRenderer>(); if (rr) rr.shadowCastingMode = ShadowCastingMode.Off;
            it.Hook = Piece("hook", Kit("hook", DepotKit.Hook), board + turn * new Vector3(c.x, c.y + size.y * fit * .36f, -.01f), turn, null, Mathf.Clamp(it.Reach * 1.6f, .7f, 1.4f)).gameObject;
        }
        Mesh Outline(Upgrade u, Matrix4x4 at, float fit)
        {
            var parts = new List<(Models.Part, Matrix4x4)>(); int tris = 0; if (Real(u)) foreach (var p in Models.Find(Shape(u)).Parts) if (!Models.Special(p.Node)) { parts.Add((p, at)); tris += p.I.Length / 3; }
            if (parts.Count == 0) { var m = Kit("part " + Alias(u.Id), () => DepotKit.Part(Alias(u.Id))); if (m.isReadable) parts.Add((Loose(m), at)); }
            if (tris > 14000) { return Kit("nothing", () => { var b = new Models.Batch(); b.Tri(b.Point(default), b.Point(default), b.Point(default)); return b.Build("nothing"); }); } string key = $"shadow {u.Id} {fit:0.00}"; return Kit(key, () => DepotKit.Shadow(parts, .014f));
        }
        static Models.Part Loose(Mesh m) { var p = m.vertices; var v = new Models.Vert[p.Length]; for (int i = 0; i < v.Length; i++) v[i].P = p[i]; return new Models.Part { Node = "x", V = v, I = m.triangles, B = m.bounds }; }
        static bool Real(Upgrade u) { string m = Shape(u); return m != null && Models.Has(m); } /* the ones that are not on the truck's list, but do exist as things */ static string Shape(Upgrade u) => u.Model ?? (u.Id == "market" ? "market_stall" : null); static string Alias(string id) => id;

        Item Make(Upgrade u, int k, bool person = false)
        {
            var it = new Item { U = u, St = k, Kind = person ? Kind.Person : k == 5 ? Kind.Map : Kind.Bolt, Phase = items.Count * 1.7f, Pivot = new GameObject(u.Id).transform }; it.Pivot.SetParent(set, false);
            if (Real(u)) { it.Body = Models.Spawn(Shape(u), it.Pivot, 0, person); Warm(it.Body); it.B = Models.Bound(Shape(u)); if (it.Body.transform.Find("snow") is Transform sn) sn.gameObject.SetActive(false); }
            else { var m = Kit("part " + u.Id, () => DepotKit.Part(u.Id)); it.Body = Piece("body", m, Vector3.zero, Quaternion.identity, it.Pivot).gameObject; it.B = m.bounds; }
            it.Body.transform.localPosition = person || it.Kind == Kind.Map ? Vector3.zero : -it.B.center; bool own = Real(u) && new Vector2(it.B.center.x, it.B.center.z).magnitude > .9f; it.TruckAt = u.Id == "wing_r" ? new Vector3(1.2f, .12f, 1.05f) + it.B.center : u.Id == "wing_l" ? new Vector3(-1.2f, .12f, 1.05f) + it.B.center : own ? it.B.center : On(u.Id); items.Add(it); return it;
        }

        // ---------------------------------------------------------------- people on the bench
        void Crew(Station s, int k, List<Upgrade> list, Quaternion turn)
        {
            var folk = new List<Upgrade>(); var paper = new List<Upgrade>(); foreach (var u in list) if (u.Slot == Slot.Spring || u.Id.StartsWith("driver_") && u.Id != "driver_fast") folk.Add(u); else paper.Add(u);
            float w = Mathf.Max(2.4f, Mathf.Min(4.6f, folk.Count * .82f + .3f)); s.Board = new Vector3(-5.0f + w * .5f, 0, -5.6f); Piece("bench", Kit($"bench {w:0.0}", () => DepotKit.Bench(w)), s.Board, turn); int n = folk.Count; float gap = n > 0 ? (w - .3f) / n : 1;
            for (int i = 0; i < n; i++)
            {
                var it = Make(folk[i], k, true); it.Fit = 1; it.Turn = turn; it.Out = turn * Vector3.forward; it.Home = s.Board + turn * new Vector3((n - 1) * .5f * gap - i * gap, 0, .02f); it.Reach = .42f; var b = it.Body.transform; it.Head = b.Find("head"); it.ArmL = b.Find("arm_l"); it.ArmR = b.Find("arm_r"); it.LegL = b.Find("leg_l"); it.LegR = b.Find("leg_r");
                int m = i; it.Mug = Piece("mug", Kit("mug " + m % 4, () => DepotKit.Mug(m)), new Vector3(-.13f, .98f, .36f), Quaternion.Euler(0, 120, 0), b).gameObject; bool hired = G.R.Level(folk[i].Id) > 0 && folk[i].Slot == Slot.Crew; it.Away = hired && !startedToday.Contains(folk[i].Id); it.StandGoal = it.Stand = hired && !it.Away ? 1 : 0; if (it.Away) { it.Mug.transform.SetParent(it.Pivot, false); it.Mug.transform.localPosition = new Vector3(.02f, .465f, -.05f); it.Body.SetActive(false); }
            }
            // paper things: on a small board beside the bench
            for (int i = 0; i < paper.Count; i++) { var at0 = s.Board + turn * new Vector3(-w * .5f - .75f - i * .0f, 0, .25f); if (i == 0) Piece("easel", Kit("board 1.2 1.5", () => DepotKit.Board(1.25f, 1.5f, .7f)), at0, turn * Quaternion.Euler(0, 24, 0)); float ch = 1.5f / paper.Count; Hang(paper[i], k, at0, turn * Quaternion.Euler(0, 24, 0), new Vector3(0, .7f + 1.5f - (i + .5f) * ch, 0), 1.05f, ch * .74f); }
        }
        readonly HashSet<string> startedToday = new();
        static void Swing(Transform t, Vector3 pivot, Quaternion q) { if (!t) return; t.localRotation = q; t.localPosition = pivot - q * pivot; }
        /// <summary>Sitting, standing, drinking, cheering: turned at hips, shoulders and neck.</summary>
        void Person(Item it, float dt)
        {
            if (it.Away) return;             it.Stand = Mth.Damp(it.Stand, it.StandGoal, 9, dt); it.Cheer = Mathf.Max(0, it.Cheer - dt); float s = it.Stand, c = clock + it.Phase, live = Calm ? 0 : 1; bool look = focus >= 0 && items[focus] == it; float sip = Mathf.Clamp01(Mathf.Sin(c * .55f) * 6 - 5) * (1 - s) * live, up = Mathf.Clamp01(it.Cheer * 3);
            Swing(it.LegL, new Vector3(.1f, .62f, 0), Quaternion.Euler(-80 * (1 - s), 0, 0)); Swing(it.LegR, new Vector3(-.1f, .62f, 0), Quaternion.Euler(-80 * (1 - s), 0, 0)); Swing(it.Head, new Vector3(0, 1.28f, 0), Quaternion.Euler(-6 * sip * 3 + (look ? -7 : 3 + 2 * Mathf.Sin(c * .9f) * live), (look ? 0 : Mathf.Sin(c * .43f) * 24 * live), Mathf.Sin(c * .7f) * 3 * live));
            float wave = Mathf.Sin(clock * 11) * 16; Swing(it.ArmL, new Vector3(.19f, 1.17f, 0), Quaternion.Euler(Mathf.Lerp(-34 * (1 - s), 0, up), 0, up * (158 + wave * live))); Swing(it.ArmR, new Vector3(-.19f, 1.17f, 0), Quaternion.Euler(Mathf.Lerp(-62 - 34 * sip, -10, s), 14 * (1 - s), 0));
            var b = it.Body.transform; float hop = it.Cheer > 0 ? Mathf.Abs(Mathf.Sin(it.Cheer * 9)) * .12f * live : 0; b.localPosition = new Vector3(0, Mathf.Lerp(-.15f, 0, s) + hop + Mathf.Sin(c * 1.6f) * .004f * live, Mathf.Lerp(-.03f, .62f, s)); if (it.Mug) { it.Mug.SetActive(s < .5f); it.Mug.transform.localPosition = new Vector3(-.15f, 1.02f + .26f * sip, .40f - .12f * sip); it.Mug.transform.localRotation = Quaternion.Euler(-40 * sip, 100, 0); }
        }

        // ---------------------------------------------------------------- the county on a table
        void Town(Station s, int k, List<Upgrade> list, Quaternion turn)
        {
            Piece("table", Kit("map table", () => DepotKit.MapTable(2.3f, 1.4f)), s.Board, turn); int n = list.Count; for (int i = 0; i < n; i++)
            {
                var it = Make(list[i], k); var sz = it.B.size; int row = n > 3 ? i / 3 : 0, inRow = n > 3 ? Mathf.Min(3, n - row * 3) : n, col = n > 3 ? i % 3 : i; float fit = Mathf.Min(.46f / Mathf.Max(.02f, Mathf.Max(sz.x, sz.z)), .36f / Mathf.Max(.02f, sz.y)); it.Fit = Mathf.Min(fit, 1.5f); it.Turn = turn * Quaternion.Euler(0, sz.z > sz.x * 1.5f ? 62 : -14 + 14 * col, 0); it.Out = turn * new Vector3(0, 0, .3f); it.Body.transform.localPosition = new Vector3(-it.B.center.x, -it.B.min.y, -it.B.center.z); it.Home = s.Board + turn * new Vector3((inRow - 1) * .37f - col * .74f, .875f, n > 3 ? (row == 0 ? -.32f : .34f) : .1f); it.Reach = Mathf.Max(.16f, Mathf.Max(sz.x, sz.y) * it.Fit * .5f);
            }
        }

        /// <summary>The rest of the room: a stove, hanging lamps, and the odd crate. The big things are the building's own.</summary>
        void Dressing()
        {
            void P(string model, Vector3 p, float yaw, float scale = 1) { if (Models.Has(model)) { var g = Models.Spawn(model, set); Warm(g); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * scale; } }
            if (!Models.Has("depot")) { for (int x = -1; x < 2; x += 2) for (int z = -1; z < 2; z += 2) Piece("hanging", Kit("lamp hang", () => DepotKit.Lamp(true)), new Vector3(x * 3.6f, 3.9f, z * 3), Quaternion.identity, null, 1.2f); Piece("stove", Kit("stove", Stove), StoveAt, Quaternion.Euler(0, -60, 0)); }
            Vector3 w(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z)); for (int x = -1; x < 2; x += 2) for (int z = 0; z < 2; z++) Shafts.Cone(w(x * 3.6f, 4.0f, z == 0 ? -2.9f : 3.1f), Vector3.down, .16f, 1.7f, 3.6f, new Color(1, .68f, .34f, .16f), set, false, 1); foreach (var s in stations) if (s.Lamp != Vector3.zero) Shafts.Cone(w(s.Lamp.x, s.Lamp.y - .1f, s.Lamp.z), Vector3.down, .08f, .9f, 2.2f, new Color(1, .74f, .42f, .10f), set, false, 1);
            Shafts.Window(w(0, 2.3f, D + 1.2f), root.TransformDirection(new Vector3(.12f, -.13f, -1)), new Vector2(6.6f, 4.2f), 9.5f, new Color(.46f, .66f, 1, .20f), set, false, 1);
            for (int i = 0; i < 3; i++) { int k = i; motes[i] = Piece("dust", Kit("dust " + i, () => Dust(k)), new Vector3(i == 2 ? 2.6f : -.6f, 1.9f, i == 0 ? 4.4f : i == 1 ? 1.2f : -2.6f), Quaternion.identity); motes[i].GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            P("dog", new Vector3(-4.75f, .05f, -3.75f), -62 + 180); if (G.R.Level("cat") == 0) P("cat", new Vector3(4.35f, .05f, .55f), 192); // she has not decided about the lorry yet
            P("crate", new Vector3(6.75f, .05f, 2.75f), 12); P("lantern", new Vector3(6.85f, .96f, 1.55f), 30);
        }
        readonly Transform[] motes = new Transform[3];
        /// <summary>Specks that hang about in the beam.</summary>
        static Mesh Dust(int k) { var b = new Models.Batch(); uint c = Models.Col(k == 0 ? 0xA8BCD8u : 0xE8C88Cu, .10f), u = Models.Surf(16, 0, .1f); for (int i = 0; i < 70; i++) { var p = new Vector3(Noise.Hash(i, 1, k) - .5f, Noise.Hash(i, 2, k) - .5f, Noise.Hash(i, 3, k) - .5f); p = Vector3.Scale(p, new Vector3(5.6f, 3.2f, 5)); float r = .0009f + .0012f * Noise.Hash(i, 4, k); b.Rod(p - Vector3.up * r, p + Vector3.up * r, r, r * .6f, 4, c, u); } return b.Build("dust"); }
        void Drift() { if (Calm) return; for (int i = 0; i < 3; i++) if (motes[i]) { motes[i].localRotation = Quaternion.Euler(Mathf.Sin(clock * .11f + i) * 7, clock * (i == 1 ? -1.7f : 1.4f), Mathf.Cos(clock * .09f + i) * 6); var p = motes[i].localPosition; p.y = 1.9f + Mathf.Sin(clock * .17f + i * 2) * .22f; motes[i].localPosition = p; } }
        static Mesh Stove()
        {
            var p = new DepotKit.Pen(); var i = DepotKit.Iron; var up = Quaternion.identity; p.Lathe(i, new Vector3(0, .16f, 0), up, 26, 0, 0, .27f, 0, .3f, .03f, .3f, .1f, .26f, .14f, .27f, .6f, .31f, .64f, .31f, .69f, .26f, .72f, .1f, .73f, .1f, .8f); for (int k = 0; k < 3; k++) { float a = k * 2.094f; p.Rod(i, new Vector3(Mathf.Cos(a) * .2f, .18f, Mathf.Sin(a) * .2f), new Vector3(Mathf.Cos(a) * .28f, 0, Mathf.Sin(a) * .28f), .03f, .02f, 8); }
            p.Rod(i, new Vector3(0, .9f, 0), new Vector3(0, 3.4f, 0), .075f, .075f, 16); p.Rod(i, new Vector3(0, 3.4f, 0), new Vector3(0, 3.9f, -.8f), .075f, .075f, 16); p.Box(DepotKit.Ember, 0, .43f, .262f, .2f, .15f, .02f, .01f); for (int k = 0; k < 4; k++) p.Box(i, -.075f + k * .05f, .43f, .276f, .012f, .16f, .014f, .004f); p.Box(i, 0, .52f, .27f, .26f, .025f, .04f, .008f); p.Box(i, 0, .34f, .27f, .26f, .025f, .04f, .008f); p.Lathe(DepotKit.Brass, new Vector3(.15f, .43f, .27f), Quaternion.Euler(90, 0, 0), 10, 0, 0, .014f, 0, .018f, .02f, 0, .03f);
            p.Lathe(DepotKit.Blue, new Vector3(.02f, .89f, .05f), up, 20, 0, 0, .1f, 0, .115f, .03f, .11f, .09f, .07f, .13f, .03f, .145f, .018f, .16f, 0, .17f); p.Rod(DepotKit.Blue, new Vector3(.11f, .95f, .05f), new Vector3(.2f, 1.03f, .05f), .022f, .012f, 8); return p.Done("stove");
        }

        // ---------------------------------------------------------------- what is where
        bool Hanging(Item it)
        {
            var r = G.R; string id = it.U.Id; if (it.Kind == Kind.Person) return true; if (it.Kind == Kind.Map) return true; int l = r.Level(id); if (l == 0) return true; if (!r.Active(id)) return true; return it.U.Max > 1 && l < it.U.Max;
        }
        bool Bolts(Upgrade u) => u.Slot is Slot.Blade or Slot.Front or Slot.Back or Slot.Engine or Slot.Cab && !u.Tune; bool Owned(Item it) => G.R.Level(it.U.Id) >= it.U.Max;
        bool Any(int k) { foreach (var it in items) if (it.St == k) return true; return false; }
        /// <summary>The three things worth looking at first: what can be had soonest.</summary>
        void Soon()
        {
            var r = G.R; double inc = Math.Max(0, r.Income) + .35 * Math.Max(0, r.DrivePay); foreach (var it in items) { it.Soon = false; it.Wait = double.MaxValue; var u = it.U; if (u.Coin == Coin.Spring || r.Level(u.Id) >= u.Max) continue; double p = r.Price(u.Id), have = u.Coin == Coin.Pounds ? r.S.Pounds : r.S.Biscuits, miss = p - have; it.Wait = miss <= 0 ? 0 : u.Coin == Coin.Pounds ? inc > .01 ? miss / inc : 1e7 + miss : 90 * miss; }
            for (int n = 0; n < 3; n++) { Item b = null; double s = double.MaxValue; foreach (var it in items) { if (it.Soon || it.Wait == double.MaxValue) continue; double v = it.Wait + (it.U.Big ? 0 : 4) + (it.Wait <= 0 ? -G.R.Price(it.U.Id) * 1e-6 : 0); if (v < s) { s = v; b = it; } } if (b != null) b.Soon = true; } foreach (var s in stations) s.N = 0; foreach (var it in items) if (it.Soon && it.Wait <= 0) stations[it.St].N++;
        }
        int Best() { Item b = null; foreach (var it in items) if (it.Soon && (b == null || it.Wait < b.Wait || it.Wait == b.Wait && it.U.Big && !b.U.Big)) b = it; return b?.St ?? 0; }
        int First(int k) { int b = -1; for (int i = 0; i < items.Count; i++) if (items[i].St == k && (b < 0 || items[i].Wait < items[b].Wait || items[i].Wait == items[b].Wait && items[i].U.Big && !items[b].U.Big)) b = i; return b; }
        int Under(Vector2 p)
        {
            int b = -1; float s = 1e9f; if (!Cam) return -1; for (int i = 0; i < items.Count; i++)
            {
                var it = items[i]; if (it.St != at) continue; var c = it.Kind == Kind.Bolt ? it.Home : it.Home + Vector3.up * (it.Kind == Kind.Person ? .8f : it.Reach); var v = Cam.WorldToScreenPoint(root.TransformPoint(c)); if (v.z < .1f) continue; float px = it.Reach * (it.Kind == Kind.Person ? 1.1f : 1.05f) / (v.z * Mathf.Tan(Cam.fieldOfView * .5f * Mathf.Deg2Rad)) * Cam.pixelHeight * .5f + (G.Inp.Touch ? 18 : 6); var o = new Vector2(v.x - p.x, v.y - p.y); if (it.Kind == Kind.Person) o.y *= .5f; float d = o.magnitude / Mathf.Max(8, px); if (d < 1 && d < s) { s = d; b = i; }
            }
            return b;
        }

        // ---------------------------------------------------------------- every frame
        bool restock; float restockAt;
        /// <summary>Something on the truck made room for something new on the wall: hang that up too.</summary>
        void Restock()
        {
            restock = false; int n = 0; foreach (var u in G.R.All) if (G.R.Visible(u.Id)) n++; if (n == items.Count) return; string id = Focus; var known = new HashSet<string>(); foreach (var it in items) known.Add(it.U.Id); lit = null; BuildSet(); focus = -1; Item news = null;
            for (int i = 0; i < items.Count; i++) { var it = items[i]; if (it.U.Id == id) focus = i; if (!known.Contains(it.U.Id)) { it.Show = 0; news ??= it; } } if (focus < 0) focus = First(at); Relist(); if (news != null) { Play("clunk", .35f, 1.5f); note = news.St == at ? "Something new on the wall: " + news.U.Name + "." : "New under " + stations[news.St].Name + ": " + news.U.Name + "."; noteT = 4; cardDirty = true; }
        }
        Item lit; void Items(float dt)
        {
            if (restock && flights.Count == 0 && (restockAt -= dt) <= 0) Restock();
            Drift(); Bolts_(dt); soonAt -= dt; if (dirty || soonAt <= 0) { dirty = false; soonAt = .4f; Soon(); } var f = focus >= 0 && focus < items.Count ? items[focus] : null; if (f != lit) { lit = f; Spot(f); }
            for (int i = 0; i < items.Count; i++) { var it = items[i]; it.Want = Hanging(it) ? 1 : 0; Settle(it, dt); }
        }
        // one bolt after another, each a little tighter
        int bolts; float boltAt; Vector3 boltP;
        void Bolts_(float dt) { if (bolts <= 0 || (boltAt -= dt) > 0) return; bolts--; boltAt = .13f; Play("bolt", .6f, 1.18f - .06f * bolts); shake += .08f; if (G.Fx) G.Fx.Burst("sparks", boltP + root.TransformVector(new Vector3((bolts - 1) * .28f, .12f * (bolts & 1), .1f)), .45f); }
        void Settle(Item it, float dt)
        {
            bool look = focus >= 0 && focus < items.Count && items[focus] == it; it.Lift = Mth.Damp(it.Lift, look ? 1 : 0, 10, dt); it.Shake = Mathf.Max(0, it.Shake - dt * 2.5f); it.Can = it.Wait <= 0 && G.R.Level(it.U.Id) < it.U.Max; float br = it.Kind == Kind.Person ? 1 + .15f * it.Lift : (it.Can ? 1.4f + (Calm ? 0 : .16f * Mathf.Sin(clock * 3.4f + it.Phase)) : 1.0f) + .35f * it.Lift; if (Mathf.Abs(br - it.Bright) > .015f) { it.Bright = br; Warm(it.Body, br); } if (it.Kind == Kind.Person) { it.Pivot.localPosition = it.Home; it.Pivot.localRotation = it.Turn; Person(it, dt); return; }
            if (it.Outline) { bool bare = it.Show < .98f || it.Lift > .02f || it.Flying; if (it.Outline.activeSelf != bare) it.Outline.SetActive(bare); } if (it.Flying) return; it.Show = Mathf.MoveTowards(it.Show, it.Want, dt * (it.Want > it.Show ? 4 : 9)); bool on = it.Show > .01f; if (it.Body.activeSelf != on) it.Body.SetActive(on); if (!on) return;
            float live = Calm ? 0 : 1, e = it.Lift, pop = it.Show < 1 ? Back(it.Show) : 1; it.Spin = look ? it.Spin + dt * live : Mth.Damp(it.Spin, 0, 6, dt); float no = Mathf.Sin(it.Shake * 40) * it.Shake * 9; bool bought = it.Kind == Kind.Map && G.R.Level(it.U.Id) > 0;
            if (it.Kind == Kind.Map) { it.Pivot.localPosition = it.Home + Vector3.up * (.10f * e + (bought ? 0 : .012f)); it.Pivot.localRotation = it.Turn * Quaternion.Euler(0, it.Spin * 34 + no, 0); it.Pivot.localScale = Vector3.one * (it.Fit * pop * (1 + .12f * e)); return; }
            float bob = it.Soon && !look && it.Wait <= 0 ? Mathf.Sin(clock * 2.6f + it.Phase) * 2.2f * live : 0; it.Pivot.localPosition = it.Home + it.Out * ((.12f + it.Reach * .34f) * e) + Vector3.up * (.035f * e); it.Pivot.localRotation = it.Turn * Quaternion.Euler(-5 * e, Mathf.Sin(it.Spin * 1.05f) * 38 * e, bob + no); it.Pivot.localScale = Vector3.one * (it.Fit * pop * (1 + .07f * e));
        }
        static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + 2.7f * t * t * t + 1.7f * t * t; }

        // ---------------------------------------------------------------- buying
        void Act(Item it)
        {
            Land(false); var r = G.R; var u = it.U; int l = r.Level(u.Id); if (u.Coin == Coin.Spring) { it.Cheer = .8f; Play("biscuit", .5f); Note(it, "One of us now."); return; }
            if (l < u.Max && (l == 0 || r.Active(u.Id)))
            {
                if (!r.CanBuy(u.Id)) { it.Shake = 1; refuse = 1; Play("deny", .8f); Note(it, WaitText(it)); return; }
                if (it.Kind == Kind.Person) { Hire(it); return; } if (it.Kind == Kind.Map) { Plant(it); return; } var old = u.Group == "blade" ? OnTruck() : null; Fly(it, false, () => { if (!r.Buy(u.Id)) return; Bolted(it); if (old != null && old != it) Fly(old, true, null); }); Play("whoosh", .5f, 1.35f); return;
            }
            if (Bolts(u)) { if (u.Group == "blade") { if (r.Active(u.Id)) { it.Shake = .6f; Note(it, "Already on the front."); Play("deny", .6f); return; } var old = OnTruck(); Fly(it, false, () => { if (!r.Active(u.Id)) r.Toggle(u.Id); Bolted(it); if (old != null && old != it) Fly(old, true, null); }); Play("whoosh", .5f, 1.35f); return; } if (r.Active(u.Id)) { r.Toggle(u.Id); G.Truck.Refit(); Play("bolt", .8f, 1.12f); Fly(it, true, null); Note(it, "Off, and back on its hook. Still yours."); } else { Fly(it, false, () => { if (!r.Active(u.Id)) r.Toggle(u.Id); Bolted(it); }); Play("whoosh", .5f, 1.35f); } return; }
            it.Shake = .5f; if (it.Kind == Kind.Person) it.Cheer = .8f; Play("deny", .5f); Note(it, it.Kind == Kind.Person ? "Already on the books." : u.Max > 1 ? "That is as far as it goes." : "Done. The town says thank you.");
        }
        Item OnTruck() { foreach (var o in items) if (o.U.Group == "blade" && G.R.Active(o.U.Id)) return o; return null; }
        /// <summary>Takes a bolt-on back to the counter for all of its money.</summary>
        void GiveBack() { if (focus < 0) return; Land(false); var it = items[focus]; var r = G.R; if (!r.CanRefund(it.U.Id)) { Play("deny", .6f); return; } bool on = r.Active(it.U.Id); double had = it.U.Coin == Coin.Pounds ? r.S.Pounds : r.S.Biscuits; if (!r.Refund(it.U.Id)) return; double got = (it.U.Coin == Coin.Pounds ? r.S.Pounds : r.S.Biscuits) - had; G.Truck.Refit(); Play("coin", 1); if (on && it.Kind == Kind.Bolt) Fly(it, true, null); dirty = restock = true; restockAt = .5f; Note(it, it.U.Coin == Coin.Pounds ? UI.Pounds(got) + " back. No hard feelings." : $"{got:0} biscuits back. One is missing a corner."); }

        Vector3 Truck_(Vector3 p) => new Vector3(p.x, p.y, p.z + truckZ + Mark);
        void Fly(Item it, bool back, Action land)
        {
            it.Flying = true; it.Body.SetActive(true); var f = new Flight { It = it, Back = back, Land = land, For = Calm ? .12f : back ? .42f : .46f }; var tr = Truck_(it.TruckAt); if (back) { f.A = tr; f.Z = it.Home; f.Ra = Quaternion.identity; f.Rz = it.Turn; f.Sa = 1; f.Sz = it.Fit; it.Lift = 0; } else { f.A = it.Pivot.localPosition; f.Z = tr; f.Ra = it.Pivot.localRotation; f.Rz = Quaternion.identity; f.Sa = it.Pivot.localScale.x; f.Sz = 1; } flights.Add(f); if (!back) { if (Tall) { peek = .95f; peekAt = tr; Hold(cam, .28f); } else if (!Calm) { leanT = f.For + .75f; leanAt = tr; } }
        }
        void Flights(float dt)
        {
            Bits(dt);
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                if (i >= flights.Count) continue; var f = flights[i]; f.T += dt / f.For; if (f.T >= 1) { flights.RemoveAt(i); Touch(f); continue; } float k = f.T, e = f.Back ? 1 - (1 - k) * (1 - k) : k * k * (2.2f - 1.2f * k), up = Mathf.Sin(k * Mathf.PI); var mid = (f.A.y + f.Z.y) * .5f; f.It.Pivot.localPosition = Vector3.LerpUnclamped(f.A, f.Z, e) + Vector3.up * (up * Mathf.Max(.5f, 2.3f - mid)); f.It.Pivot.localRotation = Quaternion.Slerp(f.Ra, f.Rz, e) * Quaternion.Euler(0, (1 - e) * e * 120, up * 14); f.It.Pivot.localScale = Vector3.one * Mathf.Lerp(f.Sa, f.Sz, e);
            }
        }
        // biscuits, one after another, from the player's side of the room
        struct Bit { public Transform T; public Vector3 A, Z; public float At; } readonly List<Bit> bits = new();
        static Mesh Biscuit() { var p = new DepotKit.Pen(); p.Lathe(DepotKit.Crust, Vector3.zero, Quaternion.identity, 20, 0, 0, .05f, 0, .058f, .004f, .058f, .012f, .05f, .017f, 0, .018f); for (int i = 0; i < 5; i++) { float a = i * 1.257f; p.Lathe(DepotKit.Dark, new Vector3(Mathf.Cos(a) * .026f, .0175f, Mathf.Sin(a) * .026f), Quaternion.identity, 6, .005f, 0, 0, .001f); } return p.Done("biscuit"); }
        void Toss(Vector3 to, int n) { var a = root.InverseTransformPoint(cam.P + cam.R * new Vector3(.3f, -.5f, .7f)); for (int i = 0; i < n; i++) bits.Add(new Bit { T = Piece("biscuit", Kit("biscuit", Biscuit), a, Quaternion.identity), A = a + new Vector3(Noise.Hash(i, 1) - .5f, 0, Noise.Hash(i, 2) - .5f) * .3f, Z = to, At = -i * .16f }); }
        void Bits(float dt) { for (int i = bits.Count - 1; i >= 0; i--) { var b = bits[i]; b.At += dt * 2.3f; if (!b.T || b.At >= 1) { if (b.T) Destroy(b.T.gameObject); bits.RemoveAt(i); continue; } bits[i] = b; float k = Mathf.Clamp01(b.At); b.T.localPosition = Vector3.Lerp(b.A, b.Z, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .55f); b.T.localRotation = Quaternion.Euler(k * 500 + i * 40, i * 70, 20); } }
        void Touch(Flight f) { f.It.Flying = false; f.It.Pivot.localRotation = f.Rz; if (f.Back) { f.It.Show = 1; f.It.Lift = 0; Play("clunk", .28f, 1.6f); } else { f.It.Show = 0; f.It.Body.SetActive(false); } try { f.Land?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        /// <summary>Whatever is in the air is there now.</summary>
        void Land(bool all) { int guard = 0; while (flights.Count > 0 && guard++ < 12) { int i = 0; if (!all) { i = -1; for (int k = 0; k < flights.Count; k++) if (!flights[k].Back) i = k; if (i < 0) return; } var f = flights[i]; flights.RemoveAt(i); Touch(f); } }
        /// <summary>It has reached her: bolts, sparks, and she sits down a little on her springs.</summary>
        void Bolted(Item it)
        {
            G.Truck.Refit(); dirty = restock = true; restockAt = .55f; var p = root.TransformPoint(Truck_(it.TruckAt)); Play("buy", 1, UnityEngine.Random.Range(.97f, 1.04f)); Play("bolt", .7f); if (G.Fx) { G.Fx.Burst("sparks", p, it.U.Big ? 1.2f : .6f); if (it.U.Big) G.Fx.Burst("puff", root.TransformPoint(Truck_(new Vector3(it.TruckAt.x, .1f, it.TruckAt.z))), .5f); } shake += it.U.Big ? .42f : .24f; bolts = it.U.Big ? 3 : 1; boltAt = .17f; boltP = p; Stamped(it);
        }
        void Plant(Item it) { if (!G.R.Buy(it.U.Id)) return; it.Lift = 2.6f; it.Spin = 0; it.Show = .6f; dirty = restock = true; restockAt = .7f; G.Truck.Refit(); Play("stamp", .8f); Play("coin", .6f); if (G.Fx) G.Fx.Burst("puff", root.TransformPoint(it.Home), .25f); shake += .14f; Stamped(it); }
        /// <summary>Up off the bench, biscuits in the tin, one hand in the air.</summary>
        void Hire(Item it) { if (!G.R.Buy(it.U.Id)) return; dirty = true; startedToday.Add(it.U.Id); restock = true; restockAt = 2.6f; Toss(it.Home + it.Out * 1.02f + Vector3.up * .98f, 6); it.StandGoal = 1; it.Cheer = 1.7f; Play("biscuit", 1); Play("stamp", .9f); Play("town_cheer", .35f, 1.15f); if (G.Fx) G.Fx.Burst("crumbs", root.TransformPoint(it.Home + it.Out * .7f + Vector3.up * 1.1f), .7f); foreach (var o in items) if (o != it && o.Kind == Kind.Person && !o.Away) o.Cheer = .5f + .3f * Noise.Hash(items.IndexOf(o), 5); shake += .1f; Stamped(it); }
    }
}
