using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>The title and everything on paper: stopping, settings, the graphics lab, saves, starting again, credits, what happened while you were out.</summary>
    public partial class UI
    {
        /// <summary>The screen that is open, "" while driving.</summary>
        public static string Page { get; private set; } = ""; readonly Stack<string> trail = new(); float pageAt, pageT; VisualElement card, sheet; ScrollView scroll; Label startLine; HoldBtn holding; Action<float> pageStep;

        public void Open(string page, bool deeper = false)
        {
            if (deeper && Page != "") trail.Push(Page); else if (!deeper) trail.Clear(); Page = page; pageAt = Time.unscaledTime; pageT = 0; if (page != "title") G.Snd.Play("paper", .4f); Make(0);
        }
        void Reopen() { float y = scroll != null ? scroll.scrollOffset.y : 0; string key = Sel?.Key; Make(y); if (key != null) { found.Clear(); Gather(layers["screen"], found); foreach (var b in found) if (b.Key == key) Choose(b); } }
        void Close() { layers["screen"].style.backgroundColor = Color.clear; Page = ""; scroll = null; trail.Clear(); card = null; pageStep = null; holding = null; Typing = false; Kids(layers["screen"]).pickingMode = PickingMode.Ignore; Sel = null; showRing = false; }
        bool CloseCard() { if (card == null) return false; card.RemoveFromHierarchy(); card = null; Sel = null; G.Snd.Play("ui_close", .4f); return true; }
        /// <summary>One step back, from anywhere.</summary>
        public void Back()
        {
            if (CloseCard()) return; Typing = false; if (Page == "away") { Go(Mode.Play); return; } if (trail.Count > 0) { var p = trail.Pop(); if (p == "title") { Open("title"); return; } Page = p; pageAt = Time.unscaledTime; G.Snd.Play("ui_close", .4f); Make(0); return; } Go(Mode.Play);
        }
        void Go(Mode m) { Close(); G.Boot.Mode = m; if (G.Inp) G.Inp.Drop(); Store.SaveSettings(); }
        void StartPlay() { var a = G.Boot.Away; G.Boot.Away = null; G.Snd.Play("heater_on", .8f); if (a != null && a.Seconds > 240 && a.Lines != null && a.Lines.Length > 0) { awayNow = a; G.Boot.Mode = Mode.Menu; Close(); Open("away"); return; } Close(); G.Boot.Mode = Mode.Play; }

        void Make(float y)
        {
            var l = Kids(layers["screen"]); l.style.backgroundColor = Color.clear; card = null; scroll = null; pageStep = null; holding = null; Typing = false; Sel = null; startLine = null; l.pickingMode = Page == "title" ? PickingMode.Ignore : PickingMode.Position;
            switch (Page) { case "title": Title(l); return; case "map": Map(l); break; case "pause": Pause_(l); break; case "settings": Settings_(l); break; case "controls": Controls_(l); break; case "lab": Lab_(l); break; case "credits": Credits_(l); break; case "save": Save_(l); break; case "reset": Reset_(l); break; case "log": Log_(l); break; case "crew": Crew_(l); break; case "away": Away_(l); break; }
            if (scroll != null && y > 0) { var s = scroll; s.schedule.Execute(() => s.scrollOffset = new Vector2(0, y)).ExecuteLater(30); }
        }
        void StepScreen(float dt)
        {
            StepMilk(dt); if (Page == "") { if (G.Playing) Survey(6); return; } pageT += dt; if (sheet != null && Page != "title" && Page != "map") { float k = G.Set.ReducedMotion ? 1 : Mathf.Clamp01(pageT / .26f); if (k < 1 || pageT < .4f) { float e = 1 - Mathf.Pow(1 - k, 3); sheet.style.translate = new Translate(0, (1 - e) * 46); sheet.style.opacity = Mathf.Min(1, k * 2.4f); } }
            if (startLine != null) { float a = G.Set.ReducedMotion ? 1 : .72f + .28f * Mathf.Sin(pageT * 2.6f); startLine.style.opacity = a; } holding?.Step(dt, holdOk && Sel == holding); if (Page == "map") StepMap(dt); pageStep?.Invoke(dt);
        }

        // ------------------------------------------------------------------ the title, over the live scene
        void Title(VisualElement l)
        {
            var S = G.R.S; bool on = S.PlayTime > 20; var col = new VisualElement().Dead().At(0, Safe.y + (Portrait ? H * .055f : Low ? 8 : H * .05f), 0); col.style.alignItems = Align.Center; l.Add(col); var t = Resources.Load<Texture2D>("UI/wordmark"); float w = Mathf.Min(W * (Portrait ? .96f : Low ? .52f : .60f), Portrait ? 560 : 860);
            if (t) { var i = new VisualElement().Dead().Size(w, w * t.height / t.width); i.style.backgroundImage = new StyleBackground(t); i.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); col.Add(i); sheet = i; } else { var n = Over("Ten Foot Drifts", w / 8.2f, Snow, Face.Display, TextAnchor.MiddleCenter); col.Add(n); sheet = n; }
            var foot = new VisualElement().Dead().At(0, null, 0, Safe.w + (Portrait ? H * .10f : Low ? 16 : H * .075f)); foot.style.alignItems = Align.Center; l.Add(foot); string how = HowToStart;
            if (on) { int r = Mathf.Clamp((int)G.C.RegionOf(S.Pos.X, S.Pos.Z), 0, 4); var p = Sign(Green, Cream, 24, Low ? 7 : 11, 1); p.style.alignItems = Align.Center; p.With(Text("Carry on from " + G.C.Regions[r].Name, Small ? 17 : 21, Cream, Face.Sign, TextAnchor.MiddleCenter), Text(Span(S.PlayTime) + " on the road, " + Pounds(S.Pounds) + " in the tin", Small ? 12.5f : 14, Yellow, Face.Bold, TextAnchor.MiddleCenter)); foot.Add(p); }
            startLine = Over(how, Small ? 15 : 19, Snow, Face.Sign, TextAnchor.MiddleCenter, true); startLine.style.marginTop = 12; Chip(startLine, 14, 6); startLine.style.maxWidth = W - 40; foot.Add(startLine);
            var corner = new VisualElement().Dead().Row().At(null, Safe.y + 14, Safe.z + 14); if (Portrait || Low) { corner.style.top = StyleKeyword.Auto; corner.style.bottom = Safe.w + 12; } corner.Add(Button(Portrait ? null : G.Inp.Touch || Application.isMobilePlatform ? "Settings" : G.Inp.Pad ? "Settings: Start" : "Settings: Esc", () => Open("pause", true), Tone.Quiet, 14, "menu")); l.Add(corner);
        }

        static string HowToStart => G.Inp.Touch || Application.isMobilePlatform ? "Drag anywhere: drive to start" : G.Inp.Pad ? "Push the stick: drive to start" : "W A S D, or hold the mouse: drive to start";

        // ------------------------------------------------------------------ paper
        /// <summary>A form on the desk: a heading, a body that scrolls, and buttons along the bottom.</summary>
        VisualElement Form(VisualElement l, string head, string sub, float width, float height, out VisualElement foot, bool shade = true, int side = 0)
        {
            l.Bg(shade ? Hex(0x0A1018, .55f) : Color.clear); float w = Mathf.Min(width, W - Safe.x - Safe.z - 16), h = Mathf.Min(height, H - Safe.y - Safe.w - 16); var p = Paper(Small ? 20 : 34, Small ? 14 : 22); p.pickingMode = PickingMode.Position; sheet = p; p.style.width = w; p.style.maxHeight = h; p.style.flexShrink = 1;
            var desk = new VisualElement().Dead().At(Safe.x + 8, Safe.y + 8, Safe.z + 8, Safe.w + 8); desk.style.justifyContent = side == 2 ? Justify.FlexEnd : Justify.Center; desk.style.alignItems = side < 0 ? Align.FlexStart : Align.Center; desk.Add(p); l.Add(desk); // as tall as what is on it, up to the height asked for
            var top = new VisualElement().Dead().Row(0, Align.FlexEnd); top.style.justifyContent = Justify.SpaceBetween; top.style.flexShrink = 0; var names = new VisualElement().Dead().Grow(); names.With(Text("COUNTY OF MITHERING   WINTER SERVICE", Small ? 8.5f : 10.5f, InkSoft, Face.Typed), Text(head, Small ? 22 : 30, Ink, Face.Display, TextAnchor.MiddleLeft, true)); top.Add(names); if (sub != null && w > 360) { var st = Stamp(sub, Small ? 11 : 15); st.style.marginBottom = 6; st.style.marginRight = 6; top.Add(st); } p.Add(top); p.Add(Rule(Ink, 2, 6));
            scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 60 }; scroll.style.flexGrow = 1; scroll.style.flexShrink = 1; scroll.contentContainer.style.paddingBottom = 14; scroll.contentContainer.style.paddingTop = 4; scroll.contentContainer.style.paddingRight = 6; p.Add(scroll); Thumb(p, scroll);
            foot = new VisualElement().Dead().Row(); foot.style.flexShrink = 0; foot.style.flexWrap = Wrap.Wrap; foot.style.justifyContent = Justify.FlexEnd; foot.style.marginTop = 6; p.Add(foot); return scroll.contentContainer;
        }
        /// <summary>A pencil line that shows how far down the page you are.</summary>
        static void Thumb(VisualElement p, ScrollView s)
        {
            if (!fadeTex) { fadeTex = new Texture2D(1, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 16; i++) fadeTex.SetPixel(0, i, new Color(Manila.r, Manila.g, Manila.b, 1 - i / 15f)); fadeTex.Apply(); } var f = new VisualElement().Dead().At(16, 0, 16, null, null, 26); f.style.backgroundImage = new StyleBackground(fadeTex); f.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); f.See(false); p.Add(f);
            var t = new VisualElement().Dead().Bg(Hex(0x23272C, .5f)).Round(2).At(null, 0, 9, null, 4, 40); p.Add(t); void Put() { float view = s.contentViewport.layout.height, all = s.contentContainer.layout.height; if (float.IsNaN(view) || all <= view + 2) { t.See(false); f.See(false); return; } t.See(true); f.See(s.scrollOffset.y < all - view - 6); f.style.top = s.layout.yMax - 25; float top = s.layout.y, len = Mathf.Max(24, view * view / all); t.style.height = len; t.style.top = top + (view - len) * Mathf.Clamp01(s.scrollOffset.y / Mathf.Max(1, all - view)); }
            s.verticalScroller.valueChanged += _ => Put(); s.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Put()); s.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Put());
        }
        static Texture2D fadeTex; static Label Head(string s) { var l = Text(s, 13, Red, Face.Sign, TextAnchor.MiddleLeft, true); l.style.letterSpacing = 1.5f; l.style.marginTop = 14; l.style.marginBottom = 2; return l; }
        static VisualElement Row_(string name, string note, VisualElement ctl) { var r = new VisualElement().Dead().Row(); r.style.justifyContent = Justify.SpaceBetween; r.style.minHeight = 50; r.style.paddingTop = r.style.paddingBottom = 4; r.style.borderBottomWidth = 1; r.style.borderBottomColor = Hex(0x5B5A52, .28f); var t = new VisualElement().Dead().Grow(); t.style.marginRight = 12; t.Add(Text(name, Small ? 15 : 16.5f, Ink, Face.Bold, TextAnchor.MiddleLeft, true)); if (note != null) t.Add(Text(note, Small ? 11.5f : 12.5f, InkSoft, Face.Text, TextAnchor.MiddleLeft, true)); r.With(t, ctl); return r; }
        VisualElement Bar(string name, Func<float> get, Action<float> set, string key) { var s = new Slide(get, v => { set(v); Store.SaveSettings(); }) { Key = key }; s.Size(Portrait ? 170 : 240, 48); return Row_(name, null, s); }
        VisualElement Flag(string name, string note, Func<bool> get, Action<bool> set) { Tick t = null; t = new Tick(get, () => { set(!get()); Store.SaveSettings(); }) { Key = name }; return Row_(name, note, t); }
        VisualElement Pick(string name, string note, string[] names, Func<int> get, Action<int> set)
        {
            Btn b = null; b = new Btn(() => { set((get() + 1) % names.Length); Store.SaveSettings(); b.Set(names[Mathf.Clamp(get(), 0, names.Length - 1)]); }, Tone.Plain) { Key = name }; b.style.minHeight = 48; b.style.minWidth = Portrait ? 116 : 150; b.style.justifyContent = Justify.Center; b.Pad(12, 6); var word = Text(names[Mathf.Clamp(get(), 0, names.Length - 1)], 15, Ink, Face.Sign, TextAnchor.MiddleCenter); b.Add(word); b.Go = () => { set((get() + 1) % names.Length); Store.SaveSettings(); word.Say(names[Mathf.Clamp(get(), 0, names.Length - 1)]); }; b.Nudge = d => { set((get() + d + names.Length) % names.Length); Store.SaveSettings(); word.Say(names[Mathf.Clamp(get(), 0, names.Length - 1)]); }; return Row_(name, note, b);
        }
        Btn BackBtn(string s = "Back") { var b = Button(s, Back, Tone.Go, 16, "back"); b.style.marginLeft = 8; return b; }

        // ------------------------------------------------------------------ stopping
        void Pause_(VisualElement l)
        {
            bool title = G.Boot.Mode == Mode.Title; l.Bg(Hex(0x0A1018, .5f)); float w = Mathf.Min(Low ? 560 : 420, W - 24); var box = new VisualElement().Dead().At((W - w) / 2, 0, null, 0, w); box.style.justifyContent = Justify.Center; sheet = box; l.Add(box); var p = Sign(Green, Cream, Low ? 20 : 26, Low ? 12 : 20, 1); p.style.alignItems = Align.Stretch; box.Add(p); p.Add(Text(title ? "Before you set off" : "Stopped for a bit", Low ? 20 : 28, Cream, Face.Display, TextAnchor.MiddleCenter, true)); if (!title) { var t = Text(Span(G.R.S.PlayTime) + " on the road", 13, Yellow, Face.Bold, TextAnchor.MiddleCenter); t.style.marginBottom = 6; p.Add(t); }
            var grid = new VisualElement().Dead().Row(); grid.style.flexWrap = Wrap.Wrap; grid.style.marginTop = 6; p.Add(grid); void Add(string s, string icon, Action go, Tone t = Tone.Plain) { var b = Button(s, go, t, 17, icon); b.style.width = Length.Percent(Low ? 48 : 100); b.style.marginTop = 7; if (Low) b.style.marginRight = Length.Percent(1); b.style.minHeight = Low ? 48 : 50; b.Key = s; grid.Add(b); }
            Add(title ? "Set off" : "Back to it", "truck", () => { if (title) StartPlay(); else Go(Mode.Play); }, Tone.Go); if (!title) { Add("Map", "map", () => { Go(Mode.Map); Open("map"); }); Add("Crew and rounds", "driver", () => Open("crew", true)); Add("What was said", "radio", () => Open("log", true)); if (!G.Acts.Cinematic) Add("Radio for a tow", "truck", () => { Go(Mode.Play); G.R.CallTow(); }); } Add("Settings", "wrench", () => Open("settings", true)); Add("Controls", "arrow", () => Open("controls", true)); if (!title) Add("Save and stop", "check", () => { Store.Now(); Go(Mode.Title); }); if (Application.platform != RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform) Add("Quit", "close", () => { Store.Now(); Application.Quit(); });
            Choose(grid[0] as Btn);
        }

        // ------------------------------------------------------------------ settings
        static readonly string[] tiers = { "Automatic", "Low", "Medium", "High", "Ultra" }, sizes = { "Small", "Normal", "Large", "Largest" }; static readonly float[] sizeOf = { .88f, 1, 1.18f, 1.36f };
        static int SizeNow { get { int b = 0; for (int i = 1; i < 4; i++) if (Mathf.Abs(sizeOf[i] - G.Set.TextSize) < Mathf.Abs(sizeOf[b] - G.Set.TextSize)) b = i; return b; } }
        void Settings_(VisualElement l)
        {
            var S = G.Set; var c = Form(l, "How you like it", "Form 12", 700, 640, out var foot);
            c.Add(Head("SOUND")); c.Add(Bar("Everything", () => S.Master, v => S.Master = v, "a")); c.Add(Bar("Music", () => S.Music, v => S.Music = v, "b")); c.Add(Bar("Engine, snow and bells", () => S.Sfx, v => S.Sfx = v, "c")); c.Add(Bar("Radio", () => S.Radio, v => S.Radio = v, "d"));
            c.Add(Head("PICTURE")); c.Add(Pick("Quality", S.Quality < 0 ? "Automatic picks what this machine can keep up with" : null, tiers, () => S.Quality + 1, v => S.Quality = v - 1)); c.Add(Pick("Text size", null, sizes, () => SizeNow, v => S.TextSize = sizeOf[v])); c.Add(Bar("Camera shake", () => S.Shake, v => S.Shake = v, "e")); c.Add(Flag("Bright flashes", "Lamps coming on, lightning over the pass", () => S.Flashes, v => S.Flashes = v)); c.Add(Flag("Less movement", "Still cameras, no bouncing signs", () => S.ReducedMotion, v => S.ReducedMotion = v)); c.Add(Flag("Shapes as well as colours", "Marks on the map and lamps never differ by colour alone", () => S.ColourSafe, v => S.ColourSafe = v)); c.Add(Flag("Radio captions", null, () => S.Subtitles, v => S.Subtitles = v));
            c.Add(Head("HANDS")); c.Add(Flag("Buttons on the left", "For steering with the right thumb", () => S.LeftHanded, v => S.LeftHanded = v)); c.Add(Flag("Turn the camera the other way", null, () => S.InvertDrag, v => S.InvertDrag = v));
            c.Add(Head("PAPERWORK")); var g = new VisualElement().Dead().Row(); g.style.flexWrap = Wrap.Wrap; g.style.marginTop = 6; c.Add(g); void Add(string s, string p, Tone t = Tone.Plain) { var b = Button(s, () => Open(p, true), t, 15); b.Key = p; b.style.marginRight = 8; b.style.marginBottom = 8; g.Add(b); } Add("Controls", "controls"); Add("Graphics lab", "lab"); Add("Save as text", "save"); Add("Credits", "credits"); Add("Start again", "reset", Tone.Danger); foot.Add(BackBtn());
        }
        void Controls_(VisualElement l)
        {
            var c = Form(l, "What does what", "Form 3", 700, 600, out var foot); foreach (var (a, b) in Inp.Controls) { var r = new VisualElement().Dead().Row(0, Align.FlexStart); r.Pad(0, 8); r.style.borderBottomWidth = 1; r.style.borderBottomColor = Hex(0x5B5A52, .28f); var n = Text(a, Small ? 14 : 16, Ink, Face.Sign, TextAnchor.UpperLeft, true); n.style.width = Portrait ? 108 : 170; n.style.flexShrink = 0; var t = Text(b, Small ? 13 : 15, InkSoft, Face.Text, TextAnchor.UpperLeft, true).Grow(); r.With(n, t); c.Add(r); } var x = Text("On a phone or tablet: drag anywhere to drive, and the round buttons do the rest. In menus: arrows or stick to choose, Enter or A to press, Esc or B to go back.", 13.5f, InkSoft, Face.Typed, TextAnchor.UpperLeft, true); x.style.marginTop = 12; c.Add(x); foot.Add(BackBtn());
        }
        static readonly (string n, string t)[] lab =
        {
            ("Procedural noise", "No two square metres of snow, stone or paint are the same"), ("Normal maps", "Crust, planks and brick you could run a thumb along"), ("Roughness", "Wet, worn and polished places on the same surface"), ("Ambient occlusion", "Dark under eaves, wheels and the lip of the blade"), ("Soft sun shadows", "Long and blue, softer the further they fall"), ("Light through snow", "Banks and ice glow from inside when the sun is behind them"), ("The mirror", "The lake really reflects the county once it is polished"), ("Caustics", "Moving light under the hot spring and the meltwater"), ("Rim light", "A cold edge that lifts Maureen off the snow"), ("Fog and light shafts", "Weather with depth, and beams from every lamp"), ("Glow", "Only windows, lamps, flames and stars"), ("Film colours", "ACES, so bright snow stays snow and dusk stays dusk")
        };
        void Lab_(VisualElement l)
        {
            var c = Form(l, "Graphics lab", null, Portrait ? 600 : 420, Portrait ? H * .56f : H - 20, out var foot, false, Portrait ? 2 : -1); c.Add(Text("Switch one off and look at the county behind this page.", 13, InkSoft, Face.Typed, TextAnchor.UpperLeft, true)); for (int i = 0; i < 12; i++) { int k = i; var t = new Tick(() => (G.Set.LabOff & 2 << k) == 0, () => { G.Look.Lab(k + 1, (G.Set.LabOff & 2 << k) != 0); Store.SaveSettings(); }, "On", "Off") { Key = "lab" + k }; c.Add(Row_((k + 1).ToString("00") + "  " + lab[k].n, lab[k].t, t)); }
            var all = Button("All on", () => { G.Set.LabOff = 0; for (int i = 1; i <= 12; i++) G.Look.Lab(i, true); Store.SaveSettings(); Reopen(); }, Tone.Plain, 15); foot.With(all, BackBtn());
        }
        void Log_(VisualElement l)
        {
            var c = Form(l, "What was said", "Overheard", 680, 620, out var foot); if (log.Count == 0) c.Add(Text("Nothing yet. Pauline is finding her glasses.", 15, InkSoft, Face.Typed, TextAnchor.UpperLeft, true)); for (int i = log.Count - 1; i >= 0; i--) { var w = Text(log[i].who, 12.5f, Red, Face.Sign); w.style.marginTop = 10; c.With(w, Text(log[i].text, 14.5f, Ink, Face.Typed, TextAnchor.UpperLeft, true)); } foot.Add(BackBtn());
        }
        void Credits_(VisualElement l)
        {
            var c = Form(l, "Ten Foot Drifts", "Version " + Application.version, 640, 600, out var foot); void P(string h, string t) { c.Add(Head(h)); c.Add(Text(t, 15, Ink, Face.Text, TextAnchor.UpperLeft, true)); }
            P("MADE BY", "Nearby, with Claude. The code, the models and the sound were made with Claude and bloodshot."); P("MODELS AND PICTURES", "Modelled, baked and rendered in bloodshot from source kept with the game."); P("MUSIC AND SOUND", "Written and synthesised for this game."); P("LETTERS", "Overpass by Delve Withrington and Dave Bailey. Caprasimo by Phaedra Charles and Flavia Zimbardi. Courier Prime by Alan Dague-Greene for Quote-Unquote Apps. All under the SIL Open Font License."); P("ENGINE", "Unity."); P("THANKS", "To everybody who has ever driven a gritter at four in the morning so that somebody else could get to work."); foot.Add(BackBtn());
        }

        // ------------------------------------------------------------------ saves as text
        void Save_(VisualElement l)
        {
            var c = Form(l, "Save as text", "In triplicate", 700, 560, out var foot); c.Add(Text("This is your whole county. Copy it somewhere safe, or paste another one over it and press Load.", 14, InkSoft, Face.Typed, TextAnchor.UpperLeft, true)); var f = new TextField { multiline = true, value = Store.Export() }; f.style.height = Small ? 150 : 240; f.style.marginTop = 10; f.style.marginLeft = f.style.marginRight = 0; var inp = f.Q(TextField.textInputUssName); if (inp != null) { inp.Bg(Hex(0xFBF6E8)).Edge(InkSoft, 1.5f).Round(2).Pad(8, 8); inp.style.color = Ink; inp.style.fontSize = 11 * TextScale; inp.style.whiteSpace = WhiteSpace.Normal; inp.style.unityTextAlign = TextAnchor.UpperLeft; inp.style.overflow = Overflow.Hidden; } var ff = Get(Face.Typed); if (ff) f.style.unityFontDefinition = FontDefinition.FromFont(ff); f.RegisterCallback<FocusInEvent>(_ => Typing = true); f.RegisterCallback<FocusOutEvent>(_ => Typing = false); c.Add(f);
            var say = Text("", 14, Red, Face.Bold, TextAnchor.UpperLeft, true); say.style.marginTop = 8; c.Add(say); var row = new VisualElement().Dead().Row(); row.style.flexWrap = Wrap.Wrap; row.style.marginTop = 8; c.Add(row); void Add(string s, Action go, Tone t = Tone.Plain) { var b = Button(s, go, t, 15); b.style.marginRight = 8; b.style.marginBottom = 8; row.Add(b); }
            Add("Copy it", () => { f.value = Store.Export(); GUIUtility.systemCopyBuffer = f.value; f.Focus(); f.SelectAll(); say.style.color = Green; say.Say("Copied. If your browser is strict about that: it is selected, press Ctrl and C."); }); Add("Paste", () => { var s = GUIUtility.systemCopyBuffer; if (!string.IsNullOrEmpty(s)) f.value = s; else { f.value = ""; f.Focus(); say.Say("Press Ctrl and V in the box."); } }); Add("Load what is in the box", () => { if (Store.Import(f.value.Trim(), out var why)) { say.style.color = Green; say.Say("Loading that county."); } else { say.style.color = Red; say.Say(string.IsNullOrEmpty(why) ? "That is not a county." : why); } }, Tone.Green); foot.Add(BackBtn());
        }
        void Reset_(VisualElement l)
        {
            var c = Form(l, "Start again", "No carbon copy", 600, 400, out var foot); c.Add(Text("This puts the snow back. All of it: every road, every part, every biscuit. Settings stay as they are.", 16, Ink, Face.Text, TextAnchor.UpperLeft, true)); var t = Text("Save as text first if you might want it back.", 14, InkSoft, Face.Typed, TextAnchor.UpperLeft, true); t.style.marginTop = 8; c.Add(t); holding = new HoldBtn("Hold to bury everything", 1.6f, () => { Close(); G.Boot.NewGame(); }); holding.style.marginTop = 18; holding.style.alignSelf = Align.FlexStart; c.Add(holding); foot.Add(BackBtn("Leave it as it is"));
        }

        // ------------------------------------------------------------------ while you were out
        Away awayNow;
        void Away_(VisualElement l)
        {
            var a = awayNow; if (a == null) { Go(Mode.Play); return; } var c = Form(l, "While you were out", Span(a.Seconds), 600, 520, out var foot); foreach (var s in a.Lines) { if (string.IsNullOrEmpty(s)) continue; var r = new VisualElement().Dead().Row(0, Align.FlexStart); r.style.marginTop = 9; var i = Icon("check", 17, Pine); i.style.marginRight = 10; i.style.marginTop = 2; r.With(i, Text(s, 15.5f, Ink, Face.Typed, TextAnchor.UpperLeft, true).Grow()); c.Add(r); }
            if (a.Pounds >= 1) { var m = Sign("+" + Pounds(a.Pounds), 24, Green, Cream); m.style.alignSelf = Align.FlexStart; m.style.marginTop = 16; c.Add(m); } var q = Text("The kettle has just boiled. Before you set off:", 14.5f, InkSoft, Face.Text, TextAnchor.UpperLeft, true); q.style.marginTop = 16; c.Add(q);
            var one = Button("A cup now: set off warm", () => { G.R.S.Heat = 1; G.R.S.FlaskFull = true; Go(Mode.Play); Toast("Warm to the socks."); }, Tone.Go, 15, "warm"); var two = Button("Leave it: take two biscuits", () => { G.R.S.Biscuits += 2; Go(Mode.Play); Toast("Two biscuits, for the road."); }, Tone.Plain, 15, "biscuit"); foreach (var b in new[] { one, two }) { b.style.marginTop = 8; b.style.width = Length.Percent(Low ? 49 : 100); foot.Add(b); } foot.style.justifyContent = Justify.SpaceBetween; awayNow = a; Choose(one);
        }
    }

    /// <summary>A length of road with a lorry on it. Drag it, or left and right.</summary>
    public class Slide : Btn
    {
        readonly Func<float> get; readonly Action<float> set; readonly Pic pic; bool drag; int id;
        public Slide(Func<float> g, Action<float> s) : base(null, Tone.Plain)
        {
            get = g; set = s; Hush = 1; Back.See(false); pic = new Pic(Paint).Fill(); Add(pic); Nudge = d => Put(Mathf.Round(get() * 20 + d) / 20); RegisterCallback<PointerDownEvent>(e => { id = e.pointerId; drag = true; this.CapturePointer(id); To(e.localPosition.x); e.StopPropagation(); }); RegisterCallback<PointerMoveEvent>(e => { if (drag && e.pointerId == id) { To(e.localPosition.x); e.StopPropagation(); } }); RegisterCallback<PointerUpEvent>(_ => End()); RegisterCallback<PointerCaptureOutEvent>(_ => drag = false);
        }
        void End() { if (drag && this.HasPointerCapture(id)) this.ReleasePointer(id); drag = false; } void To(float x) { float w = layout.width; if (w > 60) Put(Mathf.Round(Mathf.Clamp01((x - 20) / (w - 40)) * 20) / 20); } void Put(float v) { v = Mathf.Clamp01(v); if (Mathf.Abs(v - get()) < .001f) return; set(v); pic.Again(); }
        void Paint(Painter2D p, float w, float h)
        {
            float k = Mathf.Clamp01(get()), y = h / 2 + 5, x = 20 + (w - 40) * k; Draw.Box(p, UI.Hex(0x3A4048), 4, y - 6, w - 8, 12, 6); Draw.Box(p, UI.Snow, x + 10, y - 6, w - 14 - x, 12, 6); Draw.Frame(p, UI.Hex(0x23272C, .4f), 4, y - 6, w - 8, 12, 6, 1); for (float d = 12; d < x - 14; d += 14) Draw.Box(p, UI.Yellow, d, y - 1, 7, 2);
            Vector2 V(float a, float b) => new(x + a, y + b); Draw.Box(p, UI.Hex(0x05080C, .25f), x - 17, y + 5, 36, 4, 2); Draw.Box(p, UI.Hex(0x8C4F14), x - 17, y - 14, 17, 15, 2); Draw.Box(p, UI.Amber, x - 17, y - 14, 17, 13, 2); Draw.Box(p, UI.Amber, x, y - 19, 14, 20, 4); Draw.Box(p, UI.Cream, x, y - 20, 14, 5, 3); Draw.Box(p, UI.Hex(0xBFE0EE), x + 7, y - 14, 6, 6, 1); Draw.Dot(p, UI.Ink, V(-9, 2), 5); Draw.Dot(p, UI.Ink, V(8, 2), 5); Draw.Dot(p, UI.Hex(0xB9BEC2), V(-9, 2), 2); Draw.Dot(p, UI.Hex(0xB9BEC2), V(8, 2), 2); Draw.Lines(p, UI.Hex(0x8C949A), 3, V(18, -7), V(16.5f, 0), V(19, 6));
        }
    }
    /// <summary>A box on a form that somebody has ticked, or not.</summary>
    public class Tick : Btn
    {
        readonly Func<bool> get; readonly Pic pic; readonly Label word;
        readonly string yes, no; public Tick(Func<bool> g, Action flip, string y = "Yes", string n = "No") : base(null, Tone.Plain) { get = g; yes = y; no = n; Back.See(false); this.Row(); style.minHeight = 48; style.minWidth = 84; style.justifyContent = Justify.FlexEnd; word = UI.Text("", 14, UI.InkSoft, Face.Sign, TextAnchor.MiddleRight); word.style.marginRight = 8; pic = new Pic((p, w, h) => { Draw.Box(p, UI.Hex(0xFBF6E8), 2, 2, w - 4, h - 4, 2); Draw.Frame(p, UI.Ink, 2, 2, w - 4, h - 4, 2, 2.2f); if (get()) Draw.Lines(p, UI.Blue, 4, new(w * .2f, h * .52f), new(w * .42f, h * .78f), new(w * .95f, h * .02f)); }, 30, 30); Add(word); Add(pic); Go = () => { flip(); Show(); }; Nudge = _ => { flip(); Show(); }; Show(); }
        void Show() { word.Say(get() ? yes : no); pic.Again(); }
    }
    /// <summary>A button that wants to be sure: hold it down until it is full.</summary>
    public class HoldBtn : Btn
    {
        public Func<bool> Gate; readonly float need; readonly Action done; float t; bool down, fired; readonly VisualElement fill;
        public HoldBtn(string text, float seconds, Action go) : base(text, null, Tone.Danger, 17, null) { need = seconds; done = go; Hush = 1; fill = new VisualElement().Dead().Bg(UI.Hex(0xFFCB3D, .55f)).Round(4).At(5, 5, null, 7, 0); Insert(1, fill); style.minWidth = 210; RegisterCallback<PointerDownEvent>(_ => down = true); RegisterCallback<PointerUpEvent>(_ => down = false); RegisterCallback<PointerLeaveEvent>(_ => down = false); RegisterCallback<PointerCancelEvent>(_ => down = false); }
        public void Step(float dt, bool keys) { if (fired) return; float was = t; t = (down || keys) && (Gate == null || Gate()) ? t + dt : Mathf.Max(0, t - dt * 3); if (t != was) fill.style.width = (layout.width - 10) * Mathf.Clamp01(t / need); if (t >= need) { fired = true; done(); } }
    }
}
