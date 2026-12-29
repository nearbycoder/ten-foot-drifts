using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>
    /// Sheet 97, Mithering and District. The paper is painted once from the county itself (contours, woods, water, roads, buildings), a few rows a frame; what changes is drawn on top: open roads, warm places, rounds, slopes.
    /// Lifts to warm places, and spring, start here.
    /// </summary>
    public partial class UI
    {
        const int MN = 1024; static Texture2D paper; static Color32[] ink_; static int painted = -1; static int paperFor = -1; VisualElement view, sheetIn; Pic over; float zoom = 1, minZoom = .5f; Vector2 pan; int region_ = -1; readonly List<(Btn b, V2 at, int kind, int id)> pins = new(); readonly List<(Label l, int r)> names = new(); VisualElement side, infoBox; float mapTick; readonly Dictionary<int, Vector2> fingers = new(); float pinch; bool mapMoved; Vector2 dragLast; int dragging = -1; (V2 at, string name)? lift; Texture2D shownPaper;

        // ------------------------------------------------------------------ painting the paper
        static int PaperKey() { int k = 1; for (int i = 0; i < 5; i++) if (G.R.S.Thawed[i]) k |= 2 << i; return k; }
        /// <summary>Paints some more of the map. Called every frame until it is done, so nothing ever waits for it.</summary>
        static void Survey(int rows)
        {
            if (painted >= MN) { if (paperFor == PaperKey()) return; painted = -1; } var c = G.C; if (painted < 0) { ink_ ??= new Color32[MN * MN]; painted = 0; paperFor = PaperKey(); } int end = Mathf.Min(MN, painted + rows); var th = G.R.S.Thawed; int W1 = County.Size + 1; var hs = c.Heights;
            for (int z = painted; z < end; z++) for (int x = 0; x < MN; x++)
            {
                int i = z * County.Size + x, k = z * W1 + x; float h = hs[k], dx = hs[k + 1] - h, dz = hs[k + W1] - h, g = Mathf.Sqrt(dx * dx + dz * dz); int r = c.RegionAt[i]; bool warm = r < 5 && th[r]; var s = (Surf)c.Surface[i]; float n = Noise.Hash(x, z, 5) - .5f;
                var q = warm ? new Vector3(.86f, .90f, .70f) : new Vector3(.945f, .925f, .865f); if (s == Surf.Rock || g > .8f) q = Vector3.Lerp(q, new Vector3(.80f, .78f, .74f), .6f); if (s == Surf.Ice) q = warm ? new Vector3(.60f, .80f, .92f) : new Vector3(.76f, .88f, .95f); if (s == Surf.Paving || s == Surf.Cobble) q = new Vector3(.93f, .86f, .78f);
                float lit = Mathf.Clamp((dx * .7f - dz * .7f) * -.42f, -.24f, .16f); q *= 1 + lit; if (s != Surf.Ice) { float v = h / 10, f = Mathf.Abs(v - Mathf.Round(v)) / Mathf.Max(.0016f, g / 10); bool fat = Mathf.RoundToInt(v) % 5 == 0; float a = Mathf.Clamp01((fat ? 1.15f : .75f) - f) * (fat ? .75f : .5f) * (g > .01f ? 1 : 0); q = Vector3.Lerp(q, new Vector3(.76f, .50f, .30f), a); }
                float e = r < 5 && x > 0 && z > 0 && (c.RegionAt[i - 1] != r || c.RegionAt[i - County.Size] != r) && ((x + z) / 7 % 3 != 0) ? .5f : 0; if (e > 0) q = Vector3.Lerp(q, new Vector3(.45f, .36f, .42f), e);
                float half = c.RoadHalf[i], d = Mathf.Abs(c.RoadAcross[i]); if (half > .5f && d < half + 2.2f && s != Surf.Ice) { float inn = Mathf.Clamp01(half + .4f - d), cas = Mathf.Clamp01(half + 2 - d); q = Vector3.Lerp(q, new Vector3(.32f, .29f, .30f), cas * .85f); q = Vector3.Lerp(q, new Vector3(.99f, .985f, .97f), inn); }
                q *= 1 + n * .035f; ink_[z * MN + x] = new Color32(B(q.x), B(q.y), B(q.z), 255);
            }
            painted = end; if (painted < MN) return;
            var wood = new Color32(92, 134, 92, 255); foreach (var p in c.Props) { if (p.Model == null) continue; string m = p.Model; if (m.Contains("tree") || m.Contains("pine") || m.Contains("fir") || m.Contains("oak") || m.Contains("birch")) { int x = (int)p.Pos.X, z = (int)p.Pos.Z; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) if (i * i + j * j < 5) Dab(x + i, z + j, wood, j > 0 && i < 1 ? .35f : .62f); } else if (p.Blocks > 1.8f) Block(p.Pos, p.Blocks * .8f, p.Blocks * .6f, p.Yaw, new Color32(118, 100, 90, 255)); }
            foreach (var t in c.Sites) if (t.Kind <= SiteKind.Depot || t.Kind is SiteKind.Hotel or SiteKind.Hut or SiteKind.Tower or SiteKind.Cinema) Block(t.Pos, Mathf.Max(3, t.HX * .72f), Mathf.Max(3, t.HZ * .72f), t.Yaw, new Color32(86, 66, 60, 255));
            if (!paper) paper = new Texture2D(MN, MN, TextureFormat.RGBA32, true, false) { name = "Sheet 97", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 }; paper.SetPixels32(ink_); paper.Apply(true, false); ink_ = null; G.UI.shownPaper = null;
        }
        static byte B(float v) => (byte)Mathf.Clamp(v * 255, 0, 255);
        static void Dab(int x, int z, Color32 c, float a) { if (x < 0 || z < 0 || x >= MN || z >= MN) return; ref var q = ref ink_[z * MN + x]; q = Color32.Lerp(q, c, a); }
        static void Block(V2 at, float hx, float hz, float yaw, Color32 c) { float s = Mathf.Sin(yaw), o = Mathf.Cos(yaw); int r = Mathf.CeilToInt(hx + hz); for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) { float a = i * o - j * s, b = i * s + j * o; if (Mathf.Abs(a) <= hx && Mathf.Abs(b) <= hz) Dab((int)at.X + i, (int)at.Z + j, c, Mathf.Abs(a) > hx - 1 || Mathf.Abs(b) > hz - 1 ? 1 : .72f); } }

        // ------------------------------------------------------------------ the page
        bool MapPan(Vector2Int d) => false;
        void Map(VisualElement l)
        {
            l.Bg(Hex(0x2A2119)); var R = G.R; if (region_ < 0) region_ = Mathf.Clamp(R.Here, 0, 4); pins.Clear(); names.Clear(); fingers.Clear(); dragging = -1; lift = null; var root = new VisualElement { pickingMode = PickingMode.Position }.Fill(); root.style.flexDirection = Portrait ? FlexDirection.Column : FlexDirection.Row; root.style.paddingLeft = Safe.x; root.style.paddingRight = Safe.z; root.style.paddingTop = Safe.y; root.style.paddingBottom = Safe.w; l.Add(root); sheet = root;
            view = new VisualElement { pickingMode = PickingMode.Position }.Bg(Hex(0xDCD3BC)); view.style.flexGrow = 1; view.style.flexShrink = 1; view.style.overflow = Overflow.Hidden; view.Edge(Hex(0xF5EDDA), 7); sheetIn = new VisualElement().Dead().At(0, 0, null, null, MN, MN); sheetIn.style.transformOrigin = new TransformOrigin(0, 0); view.Add(sheetIn); shownPaper = null; over = new Pic(Live).Fill(); view.Add(over); root.Add(view);
            float sw = Low ? 264 : 330; side = new Plate(Skin.Paper, Manila, InkSoft).Pad(Low ? 16 : 22, Low ? 10 : 16); side.style.flexShrink = 0; if (Portrait) { side.style.height = H * .43f; } else side.style.width = sw; root.Add(side);
            for (int r = 0; r < 5; r++) { bool known = r <= R.S.Act; int q = r; var n = Text(known ? G.C.Regions[r].Name.ToUpperInvariant() : "?", Small ? 12 : 15, Hex(0x3C2E38), Face.Sign, TextAnchor.MiddleCenter); n.style.letterSpacing = 3; n.style.textShadow = new TextShadow { offset = Vector2.zero, blurRadius = 5, color = Hex(0xFFFDF4) }; n.At(0, 0); view.Add(n); names.Add((n, r)); }
            Pins(); var tools = new VisualElement().Dead().At(null, 10, 10); void T(string ic, Action go) { var b = Button(null, go, Tone.Plain, 15, ic); b.style.marginBottom = 6; b.Hush = .5f; b.Stop = true; tools.Add(b); } T("plus", () => Zoom(1.5f, null)); T("minus", () => Zoom(1 / 1.5f, null)); T("truck", () => { Centre(G.Truck.Pos); }); view.Add(tools);
            view.RegisterCallback<GeometryChangedEvent>(_ => Fit(false)); view.RegisterCallback<WheelEvent>(e => { Zoom(e.delta.y > 0 ? 1 / 1.18f : 1.18f, view.WorldToLocal(e.mousePosition)); e.StopPropagation(); });
            view.RegisterCallback<PointerDownEvent>(e => { fingers[e.pointerId] = e.localPosition; if (dragging < 0) { dragging = e.pointerId; dragLast = e.localPosition; mapMoved = false; view.CapturePointer(e.pointerId); } pinch = 0; }); view.RegisterCallback<PointerMoveEvent>(e => { if (!fingers.ContainsKey(e.pointerId)) return; fingers[e.pointerId] = e.localPosition; if (fingers.Count >= 2) { Vector2 a = default, b = default; int i = 0; foreach (var f in fingers.Values) { if (i == 0) a = f; else if (i == 1) b = f; i++; } float d = (a - b).magnitude; if (pinch > 1 && d > 1) Zoom(d / pinch, (a + b) / 2); pinch = d; mapMoved = true; dragLast = fingers.TryGetValue(dragging, out var q) ? q : dragLast; return; } if (e.pointerId != dragging) return; var m = (Vector2)e.localPosition - dragLast; if (m.sqrMagnitude > 0) { if (m.magnitude > 2) mapMoved = true; pan += m; dragLast = e.localPosition; Settle(); } });
            void Up(int id) { fingers.Remove(id); if (id == dragging) { dragging = -1; if (view.HasPointerCapture(id)) view.ReleasePointer(id); } pinch = 0; } view.RegisterCallback<PointerUpEvent>(e => { bool tap = e.pointerId == dragging && !mapMoved; var at = (Vector2)e.localPosition; Up(e.pointerId); if (tap) TapMap(at); }); view.RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId));
            Info(); fitted = false; mapTick = 0;
        }
        bool fitted; float VW => view.contentRect.width; float VH => view.contentRect.height;
        void Fit(bool force) { if (float.IsNaN(VW) || VW < 20) return; minZoom = Mathf.Max(VW, VH) / MN; if (!fitted || force) { fitted = true; zoom = Mathf.Max(minZoom, Mathf.Min(VW, VH) / 470); Centre(G.Truck.Pos); } else Settle(); }
        void Zoom(float k, Vector2? at) { var c = at ?? new Vector2(VW / 2, VH / 2); float z = Mathf.Clamp(zoom * k, minZoom, 5); var w = (c - pan) / zoom; zoom = z; pan = c - w * z; Settle(); }
        void Centre(V2 p) { pan = new Vector2(VW / 2, VH / 2) - new Vector2(p.X, MN - p.Z) * zoom; Settle(); }
        Vector2 On(V2 p) => pan + new Vector2(p.X, MN - p.Z) * zoom;
        void Settle()
        {
            float s = MN * zoom; pan.x = s <= VW ? (VW - s) / 2 : Mathf.Clamp(pan.x, VW - s, 0); pan.y = s <= VH ? (VH - s) / 2 : Mathf.Clamp(pan.y, VH - s, 0); sheetIn.style.translate = new Translate(pan.x, pan.y); sheetIn.style.scale = new Scale(new Vector3(zoom, zoom, 1)); over.Again();
            foreach (var (n, r) in names) { var a = On(G.C.Regions[r].Centre) + new Vector2(0, 36); n.style.translate = new Translate(a.x - n.layout.width / 2, a.y - n.layout.height / 2); } float size = PinSize; for (int i = 0; i < pins.Count; i++) { var p = pins[i]; var a = On(p.at); bool on = a.x > -10 && a.y > -10 && a.x < VW + 10 && a.y < VH + 10; if (on && p.kind == 0) for (int j = 0; j < i; j++) if (pins[j].b.Seen() && (On(pins[j].at) - a).sqrMagnitude < size * size * .72f) { on = false; break; } p.b.See(on); if (on) p.b.style.translate = new Translate(a.x - size / 2, a.y - size / 2); }
        }
        static float PinSize => Small ? 48 : 42;
        /// <summary>Things on the map that can be pressed: warm places, and regions that are ready.</summary>
        void Pins()
        {
            var R = G.R; for (int r = 0; r < 4; r++) if (R.CanThaw(r)) { int q = r; Pin(G.C.Regions[r].ThawFrom, 2, r, "spring", Hex(0x3F7A56), () => { region_ = q; lift = null; Info(); ThawCard(q); }); }
            for (int i = 0; i < R.WarmSpots.Count; i++) { var w = R.WarmSpots[i]; Pin(w.Pos, i == 0 ? 1 : 0, w.SiteId, i == 0 ? "wrench" : "warm", i == 0 ? Amber : Hex(0xB23A2C), () => { lift = (w.Pos, R.WarmName(w.Pos)); region_ = Mathf.Clamp((int)G.C.RegionOf(w.Pos.X, w.Pos.Z), 0, 4); Info(); }); }
        }
        void Pin(V2 at, int kind, int id, string icon, Color face, Action go)
        {
            var b = new Btn(go, Tone.Plain) { Hush = .4f, Stop = true, Key = "pin" + kind + id }; b.Back.See(false); float s = PinSize; b.At(0, 0, null, null, s, s); b.Add(new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); float r = kind > 0 ? w * .42f : w * .33f; Draw.Dot(p, Hex(0x05080C, .3f), m + new Vector2(0, 2), r + 1); Draw.Dot(p, Cream, m, r); Draw.Dot(p, face, m, r - 2.2f); Draw.Icon(p, icon, m, r * 1.35f, Cream); }).Fill()); b.OnSelect = () => { var a = On(at); if (showRing && (a.x < 50 || a.y < 50 || a.x > VW - 50 || a.y > VH - 50)) Centre(at); }; view.Add(b); pins.Add((b, at, kind, id));
        }
        void TapMap(Vector2 at) { float x = (at.x - pan.x) / zoom, z = MN - (at.y - pan.y) / zoom; if (x < 0 || z < 0 || x >= MN || z >= MN) return; region_ = Mathf.Clamp((int)G.C.RegionOf(x, z), 0, 4); lift = null; Info(); G.Snd.Play("ui_tick", .4f); }

        // ------------------------------------------------------------------ what is drawn on top, live
        readonly Vector2[] run = new Vector2[256]; static readonly Color[] rounds = { Hex(0xC2410C), Hex(0x1D4ED8), Hex(0x7C3AED), Hex(0x0F766E) };
        void Live(Painter2D p, float w, float h)
        {
            var c = G.C; var S = G.R.S; if (c.Segments == null) return; Rect box = new(-60, -60, w + 120, h + 120); p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            foreach (var g in c.Segments) if (S.SegOpen[g.Id]) { if (g.RoadId < 0 || g.RoadId >= c.Roads.Length) { var a = On(g.Mid); if (box.Contains(a)) { p.fillColor = g.Ice ? Hex(0x2A5D93, .30f) : Hex(0xE8A33A, .42f); p.BeginPath(); p.Arc(a, Mathf.Max(4, g.Radius * .8f * zoom), 0, 360); p.Fill(); } continue; } var rd = c.Roads[g.RoadId]; var m = On(g.Mid); if (!box.Contains(m) && zoom < 3) continue; int n = Mathf.Clamp(Mathf.CeilToInt((g.S1 - g.S0) / 8), 2, 20); p.strokeColor = g.Main ? Hex(0xD9542B) : Hex(0xF0A93B); p.lineWidth = Mathf.Max(2.6f, rd.HalfWidth * 2 * zoom * .82f); p.BeginPath(); for (int i = 0; i <= n; i++) { var a = On(rd.At(Mathf.Lerp(g.S0, g.S1, i / (float)n))); if (i == 0) p.MoveTo(a); else p.LineTo(a); } p.Stroke(); }
            for (int d = 0; d < S.Drivers.Count; d++) { var v = S.Drivers[d]; if (v.Path == null || v.Path.Length < 4) continue; p.strokeColor = rounds[d % 4]; p.lineWidth = 2.4f; int step = Mathf.Max(3, v.Path.Length / 260), dash = 0, on = 2 + d; bool pen = false; p.BeginPath(); for (int i = 0; i < v.Path.Length; i += step) { var a = On(v.Path[i]) + new Vector2(d * 1.5f, -d * 1.5f); if (dash++ % (on + 2) < on) { if (!pen) p.MoveTo(a); else p.LineTo(a); pen = true; } else pen = false; } p.Stroke(); int at = Mathf.Clamp((int)v.At, 0, v.Path.Length - 1); var q = On(v.Path[at]); Draw.Dot(p, Cream, q, 8); Draw.Dot(p, rounds[d % 4], q, 6.4f); Draw.Icon(p, "driver", q, 11, Cream); }
            foreach (var t in c.Sites) { bool open = S.SiteOpen[t.Id]; if (open && t.Warmth <= 0) { var a = On(t.Pos); if (box.Contains(a)) { Draw.Box(p, Cream, a.x - 6, a.y - 6, 12, 12, 2); Draw.Icon(p, t.Kind is SiteKind.Car or SiteKind.Van or SiteKind.Bus or SiteKind.Tram ? "bus" : t.Kind == SiteKind.Secret ? "star" : "site", a, 11, Pine); } } else if (!open && G.R.T.Aerial && (int)t.Region <= S.Act && !(t.NeedsThaw && !S.Thawed[(int)t.Region])) { var a = On(t.Pos); if (box.Contains(a)) { Draw.Dot(p, Hex(0x2A5D93), a, 7); Draw.Ring(p, Cream, a, 6, 1.2f); Draw.Line(p, Cream, 1.8f, a + new Vector2(0, -3.4f), a + new Vector2(0, .6f)); Draw.Dot(p, Cream, a + new Vector2(0, 3.2f), 1.1f); } } }
            if (c.Slopes != null) foreach (var s in c.Slopes) { if (S.SlopeGone[s.Id] || (int)c.RegionOf(s.Trigger.X, s.Trigger.Z) > S.Act) continue; var a = On(s.Trigger); Draw.Poly(p, Red, a + new Vector2(0, -13), a + new Vector2(13, 10), a + new Vector2(-13, 10)); Draw.Poly(p, Snow, a + new Vector2(0, -7.5f), a + new Vector2(8.6f, 7.4f), a + new Vector2(-8.6f, 7.4f)); Draw.Line(p, Ink, 1.7f, a + new Vector2(-4, 0), a + new Vector2(3.5f, 5)); Draw.Dot(p, Ink, a + new Vector2(-2, 3.6f), 1.6f); Draw.Dot(p, Ink, a + new Vector2(2.4f, .8f), 1.3f); }
            var next = G.R.HintAt(); if (next is V2 nx) { var a = On(nx); float k = G.Set.ReducedMotion ? .5f : Mathf.Repeat(Time.unscaledTime, 1.4f) / 1.4f; Draw.Ring(p, new Color(Amber.r, Amber.g, Amber.b, 1 - k), a, 9 + 16 * k, 3); Draw.Dot(p, Amber, a, 5); Draw.Ring(p, Ink, a, 5, 1.4f); }
            { var a = On(G.Truck.Pos); var f = V2.Dir(G.Truck.Yaw); Vector2 u = new(f.X, -f.Z), v = new(-u.y, u.x); Draw.Dot(p, Hex(0x05080C, .3f), a + new Vector2(0, 2), 14); Draw.Dot(p, Cream, a, 13); Draw.Poly(p, Hex(0xD9691A), a + u * 11, a - u * 7 + v * 7.5f, a - u * 3.4f, a - u * 7 - v * 7.5f); }
            { float m = 100 * zoom, x = 14, y = h - 16; if (m > w * .4f) m *= .5f; Draw.Box(p, Hex(0xF5EDDA, .8f), x - 6, y - 12, m + 12, 20, 3); Draw.Line(p, Ink, 2, new(x, y), new(x + m, y)); Draw.Line(p, Ink, 2, new(x, y - 5), new(x, y + 3)); Draw.Line(p, Ink, 2, new(x + m, y - 5), new(x + m, y + 3)); }
        }
        void StepMap(float dt)
        {
            Survey(48); if (paper && shownPaper != paper) { shownPaper = paper; sheetIn.style.backgroundImage = new StyleBackground(paper); } var i = G.Inp; if (card == null) { if (i.Pad && i.Look.sqrMagnitude > .0001f) { pan -= new Vector2(i.Look.x, -i.Look.y) * 4.5f; Settle(); } if (i.Next) Turn(1); if (i.Prev) Turn(-1); var k = Keyboard.current; if (k != null) { if (k.equalsKey.isPressed || k.numpadPlusKey.isPressed) Zoom(1 + 1.6f * dt, null); if (k.minusKey.isPressed || k.numpadMinusKey.isPressed) Zoom(1 - 1.6f * dt, null); } var g = Gamepad.current; if (g != null) { float z = g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue(); if (Mathf.Abs(z) > .1f) Zoom(1 + z * 1.8f * dt, null); } } mapTick -= dt; if (mapTick <= 0) { mapTick = .05f; over.Again(); }
        }
        void Turn(int d) { region_ = (region_ + d + 5) % 5; lift = null; Centre(G.C.Regions[region_].Centre); Info(); }

        // ------------------------------------------------------------------ the margin of the map
        void Info()
        {
            side.Clear(); var R = G.R; var S = R.S; var g = G.C.Regions[region_]; bool known = region_ <= S.Act; var body = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped }.Grow(); body.style.flexBasis = 0; scroll = body; var c = body.contentContainer; if (!Low) c.Add(Text("SHEET 97: MITHERING AND DISTRICT", 9.5f, InkSoft, Face.Typed));
            c.Add(Text(known ? g.Name : "Under the snow", Small ? 21 : 27, Ink, Face.Display, TextAnchor.MiddleLeft, true)); c.Add(Text(known ? S.Thawed[region_] ? "Spring. For good." : g.Sub : "Nobody has been that far since October.", 13.5f, InkSoft, Face.Text, TextAnchor.UpperLeft, true)); c.Add(Rule(Ink, 1.5f, 6));
            if (known) { int found = 0, all = 0, open = 0, segs = 0; foreach (int i in g.Sites ?? Array.Empty<int>()) { if (i < 0 || i >= S.SiteOpen.Length) continue; all++; if (S.SiteOpen[i]) found++; } foreach (int i in g.Segments ?? Array.Empty<int>()) { segs++; if (S.SegOpen[i]) open++; } Line2(c, "Main road open", (int)(R.RegionProgress(region_) * 100) + " %", R.RegionProgress(region_)); if (region_ < 4) Line2(c, "Dug out", (int)(R.RegionDug(region_) * 100) + " %", R.RegionDug(region_), Rules.ThawNeed); Line2(c, "Roads and yards", open + " of " + segs, -1); Line2(c, "Things found", found + " of " + all, -1); }
            if (lift is (V2, string) q) { bool here = (q.at - G.Truck.Pos).Len < 20; var p = Sign(Green, Cream, 14, 10); p.style.marginTop = 10; p.Add(Text(Cap(q.name), 16, Cream, Face.Sign, TextAnchor.MiddleLeft, true)); p.Add(Text(here ? "You are here." : "The milkman goes that way. No charge.", 12.5f, Yellow, Face.Bold, TextAnchor.MiddleLeft, true)); if (!here) { var b = Button("Get a lift", () => Lift(q.at), Tone.Go, 16, "truck"); b.style.marginTop = 8; p.Add(b); Choose2(b); } c.Add(p); }
            else if (known && region_ < 4 && !S.Thawed[region_]) { if (R.CanThaw(region_)) { int r = region_; var b = Button("Bring on the spring", () => ThawCard(r), Tone.Go, 17, "spring"); b.style.marginTop = 10; c.Add(b); } else c.Add(Note(R.RegionProgress(region_) < .999f ? "Spring needs the whole main road open, and three fifths of the place dug out." : "The road is open. Spring needs three fifths of the place dug out.")); }
            if (!lift.HasValue && !Low) { c.Add(Head("KEY")); Key(c, Hex(0xD9542B), "Open main road"); Key(c, Hex(0xF0A93B), "Open lane or yard"); Key(c, Hex(0xFDFBF7), "Under snow"); KeyI(c, "warm", Hex(0xB23A2C), "Warm. Press for a lift"); KeyI(c, "site", Pine, "Dug out"); if (R.T.Aerial) KeyI(c, "radio", Blue, "Somebody is stuck here"); if (S.Drivers.Count > 0) KeyI(c, "driver", rounds[0], "A driver and their round"); if (S.Act >= 2) KeyI(c, "snow", Red, "A slope waiting for a horn"); }
            side.Add(body); Thumb(side, body); var foot = new VisualElement().Dead().Row(); foot.style.justifyContent = Justify.SpaceBetween; foot.style.marginTop = 6; foot.style.flexShrink = 0; if (S.Drivers.Count > 0) foot.Add(Button("Crew", () => Open("crew", true), Tone.Plain, 15, "driver")); else foot.Add(new VisualElement()); foot.Add(Button("Back", Back, lift.HasValue ? Tone.Plain : Tone.Go, 15, "back")); side.Add(foot);
        }
        void Choose2(Btn b) { if (showRing) Choose(b); } static string Cap(string s) => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);
        static Label Note(string s) { var t = Text(s, 13, InkSoft, Face.Typed, TextAnchor.UpperLeft, true); t.style.marginTop = 10; return t; }
        static void Line2(VisualElement c, string a, string b, float k, float need = 1) { var r = new VisualElement().Dead().Row(); r.style.justifyContent = Justify.SpaceBetween; r.style.marginTop = 5; r.With(Text(a, 14, Ink, Face.Bold), Text(b, 14, Ink, Face.Sign)); c.Add(r); if (k < 0) return; var bar = new Pic((p, w, h) => { Draw.Box(p, Hex(0x23272C, .18f), 0, 0, w, h, h / 2); if (k > .01f) Draw.Box(p, k >= need - .001f ? Pine : Hex(0xC8601C), 0, 0, Mathf.Max(h, w * Mathf.Clamp01(k)), h, h / 2); if (need < 1) Draw.Line(p, Ink, 2, new(w * need, -2), new(w * need, h + 2)); }, 0, 8); bar.style.marginTop = 3; c.Add(bar); }
        static void Key(VisualElement c, Color k, string s) { var r = new VisualElement().Dead().Row(); r.style.marginTop = 4; var i = new Pic((p, w, h) => { Draw.Box(p, Ink, 0, h / 2 - 5, w, 10, 2); Draw.Box(p, k, 1.5f, h / 2 - 3.5f, w - 3, 7, 1); }, 26, 16); i.style.marginRight = 9; r.With(i, Text(s, 13, Ink, Face.Text)); c.Add(r); }
        static void KeyI(VisualElement c, string icon, Color k, string s) { var r = new VisualElement().Dead().Row(); r.style.marginTop = 4; var i = Icon(icon, 18, k); i.style.marginRight = 13; i.style.marginLeft = 4; r.With(i, Text(s, 13, Ink, Face.Text)); c.Add(r); }

        // ------------------------------------------------------------------ a lift from the milkman
        VisualElement milk; float milkT = -1; V2 milkTo;
        void Lift(V2 to) { milkTo = to; milkT = 0; Go(Mode.Play); G.Snd.Play("whoosh", .8f); if (milk == null || milk.panel == null) { milk = new VisualElement().Fill().Dead().Bg(Hex(0xF8FBFF)); layers["top"].Add(milk); } milk.See(true); milk.style.opacity = 0; }
        void StepMilk(float dt)
        {
            if (milkT < 0) return; float was = milkT; milkT += dt; if (was < .45f && milkT >= .45f) { var p = Route.Safe(milkTo, out float yaw); if (float.IsNaN(yaw)) { yaw = G.Truck.Yaw; var at = G.C.Roads; float bd = 1e9f; foreach (var r in at) for (int i = 1; i + 1 < r.Pts.Length; i += 2) { float d = (r.Pts[i] - p).Len2; if (d < bd && d < 1600 && !Route.Blocked(r.Pts[i], 1.7f)) { bd = d; milkAt = r.Pts[i]; yaw = (r.Pts[i + 1] - r.Pts[i - 1]).Yaw; } } if (bd < 1e8f) p = milkAt; } G.Truck.Place(p, yaw); G.Truck.Refit(); G.Eye.Snap(); Toast("Dropped off by the milkman. Mind the bottles."); }
            milk.style.opacity = milkT < .4f ? milkT / .4f : Mathf.Clamp01(1.5f - (milkT - .4f) * 1.6f); if (milkT > 1.4f) { milkT = -1; milk.See(false); }
        }
        V2 milkAt;

        // ------------------------------------------------------------------ spring
        string pick = "";
        void ThawCard(int r)
        {
            var R = G.R; if (!R.CanThaw(r)) return; card?.RemoveFromHierarchy(); var l = new VisualElement { pickingMode = PickingMode.Position }.Fill(); layers["screen"].Add(l); card = l; var keep = scroll; var keepSheet = sheet; pick = ""; var (a, b) = R.ThawChoices(r); var c = Form(l, "Spring in " + G.C.Regions[r].Name, "For good", 760, 680, out var foot); sheet.style.opacity = 1; sheet.style.translate = new Translate(0, 0); scroll = keep; sheet = keepSheet;
            if (!Low) c.Add(Text("The snow goes from the bandstand outwards and does not come back. The sun is not free, though.".Replace("the bandstand", r == 0 ? "the bandstand" : "the middle"), 14.5f, InkSoft, Face.Typed, TextAnchor.UpperLeft, true)); int tunes = 0; foreach (var u in R.All) tunes += R.TuneLoss(u.Id); var two = new VisualElement().Dead(); two.style.flexDirection = Portrait ? FlexDirection.Column : FlexDirection.Row; two.style.marginTop = 10; c.Add(two);
            void List(string head, Color k, string icon, params string[] s) { var e = new VisualElement().Dead().Grow(); if (!Portrait) { e.style.flexBasis = 0; e.style.marginRight = 14; } e.Add(Text(head, 15, k, Face.Sign)); foreach (var t in s) { var q = new VisualElement().Dead().Row(0, Align.FlexStart); q.style.marginTop = Low ? 2 : 5; var i = Icon(icon, 14, k); i.style.marginRight = 8; i.style.marginTop = 2; q.With(i, Text(t, Low ? 13 : 14, Ink, Face.Text, TextAnchor.UpperLeft, true).Grow()); e.Add(q); } if (Portrait) e.style.marginTop = 6; two.Add(e); }
            List("Spent", Red, "minus", "All your money: " + Pounds(R.S.Pounds), tunes == 0 ? "Half your tune-ups, but you have hardly any" : tunes == 1 ? "One level of tune-up, to buy again" : "Half your tune-ups: " + tunes + " levels, to buy again"); List("Kept", Pine, "check", "Every part bolted to the truck", "Every road, driver, round and biscuit", "Roads here pay five times as much and look after themselves", "Snow pays more than double, and Maureen pushes far harder");
            c.Add(Head("AND ONE OF THESE TWO JOINS YOU. CHOOSE")); var row = new VisualElement().Dead(); row.style.flexDirection = Portrait ? FlexDirection.Column : FlexDirection.Row; c.Add(row); HoldBtn go = null; var cards = new List<(Btn b, string id, Pic t)>();
            foreach (var id in new[] { a, b }) { var u = R.Find(id); if (u == null) continue; string me = id; Btn k = null; k = new Btn(() => { pick = me; foreach (var x in cards) { x.t.Again(); x.b.Back.Face = x.id == pick ? Yellow : Cream; } go.Able = true; go.Set("Hold: let it melt"); }, Tone.Plain) { Key = id }; k.style.flexGrow = 1; k.style.flexBasis = Portrait ? StyleKeyword.Auto : 0; k.style.flexShrink = 1; k.Pad(16, Low ? 7 : 12); k.style.marginTop = Low ? 4 : 8; if (!Portrait) k.style.marginRight = 10; var head = new VisualElement().Dead().Row(); var tick = new Pic((p, w, h) => { Draw.Ring(p, Ink, new(w / 2, h / 2), w * .4f, 2.2f); if (pick == me) Draw.Dot(p, Red, new(w / 2, h / 2), w * .25f); }, 22, 22); tick.style.marginRight = 10; head.With(tick, Text(u.Name, 17, Ink, Face.Sign, TextAnchor.MiddleLeft, true).Grow()); var bl = Text(u.Blurb, 14, InkSoft, Face.Text, TextAnchor.UpperLeft, true); bl.style.marginTop = 5; k.With(head, bl); row.Add(k); cards.Add((k, id, tick)); }
            go = new HoldBtn("Choose somebody first", 1.2f, () => { string who = pick; region_ = r; Go(Mode.Play); G.R.Thaw(r, who); }); go.Able = false; go.Gate = () => pick != ""; holding = go; foot.Add(Button("Not yet", () => CloseCard(), Tone.Plain, 15)); go.style.marginLeft = 8; foot.Add(go); if (cards.Count > 0) { if (showRing) Choose(cards[0].b); }
        }
    }
}
