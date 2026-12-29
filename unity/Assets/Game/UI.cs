using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>
    /// Everything flat. This file: the panel, its size, its layers, what is chosen, and who gets the buttons. The rest: UIStyle (looks), UIHud (while driving), UIRadio (voices, toasts, money), UIScreens (title, stop, settings, away), UIMap, UICrew.
    /// Layers from the back: frost, hud, touch, depot, screen, top. DepotView builds into UI.Layer("depot") with UI.Button and friends; choosing with keys and gamepad works there by itself.
    /// </summary>
    public partial class UI : MonoBehaviour
    {
        UIDocument doc; PanelSettings panel; readonly Dictionary<string, VisualElement> layers = new(); static readonly string[] order = { "frost", "hud", "touch", "depot", "screen", "top" }; bool up;
        /// <summary>Size of the picture in panel units, and how many pixels one unit is.</summary>
        public static float W = 1280, H = 720, Px = 1, Css = 1; /// <summary>Taller than wide; short and wide (a phone on its side); small either way.</summary>
        public static bool Portrait, Low, Small; /// <summary>What to keep clear of at the edges (notches, home bars), in panel units: left, top, right, bottom.</summary>
        public static Vector4 Safe; /// <summary>The picture or the text changed size: build your screen again.</summary>
        public static event Action Restyled; float builtText; Vector2Int builtFor; bool builtTouch, builtHand;

        /// <summary>A layer that covers the whole picture. Makes the panel if it is not there yet, so it can be called from any Init.</summary>
        public static VisualElement Layer(string name) { if (!G.UI) return new VisualElement(); G.UI.Ensure(); return G.UI.layers.TryGetValue(name, out var e) ? e : G.UI.layers["screen"]; }
        void Ensure()
        {
            if (up) return; up = true; var asset = Resources.Load<PanelSettings>("UI/Panel"); panel = asset ? Instantiate(asset) : ScriptableObject.CreateInstance<PanelSettings>(); if (!asset) { var t = Resources.Load<ThemeStyleSheet>("UI/Theme"); if (t) panel.themeStyleSheet = t; }
            panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.sortingOrder = 10; doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = panel; var root = doc.rootVisualElement; root.Fill().Dead(); root.style.overflow = Overflow.Hidden;
            foreach (var n in order) { var e = new VisualElement { name = n }.Fill().Dead(); layers[n] = e; root.Add(e); } ring = new Pic(DrawRing).At(0, 0, null, null, 10, 10); ring.See(false); root.Add(ring); Measure(); root.RegisterCallback<NavigationMoveEvent>(Eat, TrickleDown.TrickleDown); root.RegisterCallback<NavigationSubmitEvent>(Eat, TrickleDown.TrickleDown);
        }
        static void Eat(EventBase e) { if (!Typing) { e.StopImmediatePropagation(); G.UI?.doc.rootVisualElement.focusController?.IgnoreEvent(e); } }

        // ------------------------------------------------------------------ size
        Vector2Int Picture { get { var t = panel ? panel.targetTexture : null; return t ? new Vector2Int(t.width, t.height) : new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height)); } }
        bool Measure()
        {
            var s = Picture; float dpi = Screen.dpi; if (dpi < 40 || float.IsNaN(dpi)) dpi = 96; float unit = Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer ? dpi / 160 : Application.platform == RuntimePlatform.WebGLPlayer ? dpi / 96 : 1; if (panel.targetTexture) { unit = TestDpr > 0 ? TestDpr : 1; if (TestDpr <= 0 && Boot.Arg("dpr") is string d && float.TryParse(d, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float q)) unit = q; }
            unit = Mathf.Clamp(unit, .5f, 5); float w = s.x / unit, h = s.y / unit; Portrait = h > w * 1.05f; float k = Portrait ? Mathf.Clamp(Mathf.Min(w / 390, h / 690), .8f, 2.6f) : Mathf.Clamp(Mathf.Min(h / 720, w / 1060), .92f, 4); if (!Portrait && h < 330) k = Mathf.Max(.6f, h / 360);
            Css = k; Px = k * unit; W = s.x / Px; H = s.y / Px; Low = !Portrait && H < 520; Small = Portrait || Low; if (Mathf.Abs(panel.scale - Px) > .001f) panel.scale = Px; var a = panel.targetTexture ? new Rect(0, 0, s.x, s.y) : Screen.safeArea; if (a.width < 10 || a.height < 10) a = new Rect(0, 0, s.x, s.y);
            Safe = new Vector4(Mathf.Max(0, a.xMin), Mathf.Max(0, s.y - a.yMax), Mathf.Max(0, s.x - a.xMax), Mathf.Max(0, a.yMin)) / Px; bool fresh = s != builtFor || builtText != TextScale; builtFor = s; builtText = TextScale; return fresh;
        }

        /// <summary>For tools/shot.sh: how many pixels of the picture are one CSS pixel (0: as asked with -dpr), and what is in the player's hands.</summary>
        public static float TestDpr; static string testHand;
        /// <summary>"ui settings", "ui touch", "ui pad", "ui keys", "ui text 1.36", "ui scroll 300", "ui go down 3" (moves the choice), "ui press", "ui back", "ui thaw 0", "ui away", "ui hire". Says how long to wait.</summary>
        public float Test(string[] a)
        {
            string b = a.Length > 2 ? a[2] : ""; float N(float d) => float.TryParse(b, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : d;
            switch (a[1])
            {
                case "touch": case "pad": case "keys": testHand = G.Inp.Device = a[1]; break; case "text": G.Set.TextSize = N(1); break; case "scroll": if (scroll != null) scroll.scrollOffset = new Vector2(0, N(200)); break; case "back": Back(); break; case "toast": Toast(string.Join(" ", a, 2, a.Length - 2)); break; case "left": G.Set.LeftHanded = b == "on"; break;
                case "go": { int n = a.Length > 3 ? int.Parse(a[3]) : 1; var d = b switch { "up" => new Vector2Int(0, -1), "down" => new Vector2Int(0, 1), "left" => new Vector2Int(-1, 0), _ => new Vector2Int(1, 0) }; showRing = true; var top = Top; if (top == null) break; if (!Alive(Sel, top)) First(top); for (int i = 0; i < n; i++) if (d.x != 0 && Sel?.Nudge != null) Sel.Nudge(d.x); else if (Sel != null) Shift(top, d); Debug.Log("SHOT ui chosen " + (Sel?.Key ?? Sel?.Word?.text)); break; }
                case "press": Sel?.Press(); break; case "thaw": G.Boot.Mode = Mode.Map; Open("map"); ThawCard((int)N(0)); break; case "pins": foreach (var p in pins) if (p.kind == 0) { p.b.Press(); break; } break;
                case "away": awayNow = new Away { Seconds = 27000, Pounds = 48210, Lines = new[] { "The traffic paid " + Pounds(41300) + " in tolls and good will.", "Moira did her round 31 times.", "It snowed twice. Nobody was surprised.", "The cat had your seat." } }; G.Boot.Mode = Mode.Menu; Close(); Open("away"); break;
                case "hire": for (int i = 0; i < (int)N(1); i++) { G.R.S.Biscuits += 999; foreach (var u in G.R.All) if (u.Name.StartsWith("Hire") && G.R.Level(u.Id) == 0) { G.R.Buy(u.Id); break; } } break;
                default: if (G.Boot.Mode == Mode.Play) G.Boot.Mode = Mode.Menu; Open(a[1]); break;
            }
            return .7f;
        }

        // ------------------------------------------------------------------ start and frame
        public void Init()
        {
            Ensure(); G.On -= Hear; G.On += Hear; G.Inp.UIHit = Hit; Page = ""; trail.Clear(); Sel = null; Typing = false; showRing = false; if (G.R.S.PlayTime < 1) log.Clear(); BuildAll(); if (G.Boot.Mode == Mode.Title) Open("title");
        }
        void OnDestroy() { G.On -= Hear; Restyled = null; Sel = null; Typing = false; }
        void BuildAll() { Measure(); BuildFrost(); BuildHud(); BuildRadio(); BuildTouch(); }
        bool Hit(Vector2 p) { var e = Under(p); return e != null; }
        VisualElement Under(Vector2 p) { var pan = doc && doc.rootVisualElement != null ? doc.rootVisualElement.panel : null; if (pan == null) return null; var e = pan.Pick(new Vector2(p.x / Px, H - p.y / Px)); return e == doc.rootVisualElement || e == pan.visualTree ? null : e; }
        Vector2 seenPoint;
        /// <summary>From the world to the panel. False when it is behind the camera.</summary>
        public static bool ToPanel(Vector3 at, out Vector2 p) { var c = G.Eye ? G.Eye.Cam : null; p = default; if (!c) return false; var v = c.WorldToViewportPoint(at); p = new Vector2(v.x * W, (1 - v.y) * H); return v.z > .1f; }

        public void Step(float dt)
        {
            if (!up || G.R == null) return; bool fresh = Measure(); if (fresh || builtTouch != G.Inp.Touch || builtHand != G.Set.LeftHanded) { builtTouch = G.Inp.Touch; builtHand = G.Set.LeftHanded; BuildAll(); if (startLine != null) startLine.Say(HowToStart); if (fresh) { Restyled?.Invoke(); if (Page != "") Reopen(); } }
            if (testHand != null) { G.Inp.Device = testHand; G.Inp.Touch = testHand == "touch"; G.Inp.Pad = testHand == "pad"; } var m = G.Inp.Point; if (m != seenPoint) { seenPoint = m; G.Inp.OverUI = !G.Inp.Touch && Hit(m); } Modes(); Navigate(dt); StepHud(dt); StepRadio(dt); StepScreen(dt); StepRing(dt);
        }

        /// <summary>Who has the buttons: the title starts on anything, Esc stops and goes back, M opens the map.</summary>
        void Modes()
        {
            var i = G.Inp; var b = G.Boot; if (Typing) { var kb = Keyboard.current; var gp = Gamepad.current; if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) || gp != null && (gp.buttonEast.wasPressedThisFrame || gp.buttonSouth.wasPressedThisFrame || gp.dpad.ReadValue() != Vector2.zero)) { (doc.rootVisualElement.focusController?.focusedElement as VisualElement)?.Blur(); Typing = false; } return; }
            if (Page == "" && b.Mode == Mode.Title) Open("title"); if (Page == "" && b.Mode == Mode.Menu) Open("pause"); if (Page == "" && b.Mode == Mode.Map) Open("map"); if (Page != "" && b.Mode is Mode.Play or Mode.Depot or Mode.Thaw or Mode.Ending or Mode.Credits || Page is "title" && b.Mode != Mode.Title) if (Page != "") Close();
            switch (b.Mode)
            {
                case Mode.Title: if (Page == "title") { if (i.Pause && !i.TouchPause) { Open("pause", true); return; } if (i.Any && !i.Pause && Time.unscaledTime - pageAt > .35f) StartPlay(); } else if (Page != "" && (i.Back || i.Pause) && !Typing) Back(); break;
                case Mode.Play: if (G.Acts && G.Acts.Cinematic) break; if (i.Pause) { b.Mode = Mode.Menu; Open("pause"); } else if (i.MapKey) { b.Mode = Mode.Map; Open("map"); } break;
                case Mode.Map: if (i.MapKey || i.Back || i.Pause) { if (!CloseCard()) Back(); } break;
                case Mode.Menu: if ((i.Back || i.Pause) && !Typing) Back(); break;
            }
        }
        /// <summary>Another part answered the use button this frame.</summary>
        public static bool busyUse; public static bool NearDepot => G.C != null && G.Truck && (G.Truck.Pos - G.C.Depot).Len < 17;

        // ------------------------------------------------------------------ choosing without a pointer
        /// <summary>What is chosen now.</summary>
        public static Btn Sel { get; private set; } public static bool Typing; static bool showRing; Pic ring; Rect ringAt; float held, ringT; Vector2Int lastDir; readonly List<Btn> found = new();
        public static void PointerUsed(Btn b) { Sel = b; showRing = false; b.OnSelect?.Invoke(); }
        /// <summary>Chooses this one now (a screen's first choice).</summary>
        public static void Choose(Btn b) { Sel = b; b?.OnSelect?.Invoke(); }
        /// <summary>The page being chosen from. The depot and the end card have keys of their own.</summary>
        VisualElement Top => Page != "" ? card != null ? card : layers["screen"] : null;
        static bool Alive(Btn b, VisualElement under) { if (b == null || b.panel == null) return false; for (VisualElement e = b; e != null; e = e.hierarchy.parent) { if (e.resolvedStyle.display == DisplayStyle.None || !e.visible) return false; if (e == under) return true; } return false; }
        static void Gather(VisualElement e, List<Btn> to) { if (e.resolvedStyle.display == DisplayStyle.None || !e.visible) return; if (e is Btn b) { to.Add(b); return; } int n = e.hierarchy.childCount; for (int i = 0; i < n; i++) Gather(e.hierarchy[i], to); }
        void Navigate(float dt)
        {
            var top = Top; if (top == null || Page == "title") { showRing = false; return; } if (Typing) return; var k = Keyboard.current; var p = Gamepad.current; int x = 0, y = 0; bool ok = false;
            if (k != null) { if (k.leftArrowKey.isPressed || k.aKey.isPressed) x--; if (k.rightArrowKey.isPressed || k.dKey.isPressed) x++; if (k.upArrowKey.isPressed || k.wKey.isPressed) y--; if (k.downArrowKey.isPressed || k.sKey.isPressed) y++; ok = k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame; holdOk = k.enterKey.isPressed || k.spaceKey.isPressed; }
            if (p != null) { var s = p.leftStick.ReadValue(); var d = p.dpad.ReadValue(); if (s.x < -.55f || d.x < -.5f) x--; if (s.x > .55f || d.x > .5f) x++; if (s.y > .55f || d.y > .5f) y--; if (s.y < -.55f || d.y < -.5f) y++; ok |= p.buttonSouth.wasPressedThisFrame; holdOk |= p.buttonSouth.isPressed; }
            if (G.Inp.Device == "pad" && !Alive(Sel, top) && pageT > .05f) { First(top); showRing = true; } if (p != null && scroll != null && Page != "map" && Mathf.Abs(p.rightStick.y.ReadValue()) > .2f) scroll.scrollOffset -= new Vector2(0, p.rightStick.y.ReadValue() * 900 * dt); var dir = new Vector2Int(Math.Sign(x), Math.Sign(y)); bool go = false; if (dir != lastDir) { lastDir = dir; held = -.38f; go = dir != Vector2Int.zero; } else if (dir != Vector2Int.zero) { held += dt; if (held > .11f) { held = 0; go = true; } }
            if (go) { showRing = true; if (!Alive(Sel, top)) First(top); else if (dir.x != 0 && dir.y == 0 && Sel.Nudge != null) { Sel.Nudge(dir.x); G.Snd.Play("ui_tick", .4f); } else if (Page == "map" && card == null && MapPan(dir)) { } else Shift(top, dir); }
            if (ok && Time.unscaledTime - pageAt > .12f) { if (!showRing && G.Inp.Device == "pad") showRing = true; if (Alive(Sel, top)) { showRing = true; Sel.Press(); } else { First(top); showRing = true; } }
        }
        static bool holdOk; void First(VisualElement top) { found.Clear(); Gather(top, found); Btn b = null; foreach (var f in found) if (b == null || f.Tone == Tone.Go && b.Tone != Tone.Go && f.Able) b = f; Choose(b); }
        void Shift(VisualElement top, Vector2Int d)
        {
            found.Clear(); Gather(top, found); var a = Sel.worldBound; Btn best = null; float score = 1e9f; foreach (var f in found)
            {
                if (f == Sel) continue; var b = f.worldBound; if (b.width < 1) continue; float along = d.x != 0 ? (d.x > 0 ? b.xMin - a.xMax : a.xMin - b.xMax) : d.y > 0 ? b.yMin - a.yMax : a.yMin - b.yMax; var c = b.center - a.center; float fwd = d.x != 0 ? c.x * d.x : c.y * d.y; if (fwd < 4) continue;
                float side = d.x != 0 ? Mathf.Max(0, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax)) : Mathf.Max(0, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax)); float off = d.x != 0 ? Mathf.Abs(c.y) : Mathf.Abs(c.x); float s = Mathf.Max(0, along) + side * 3.2f + off * .22f + (along < -8 ? 200 : 0); if (s < score) { score = s; best = f; }
            }
            if (best == null) { if (d.y != 0 && scroll != null) scroll.scrollOffset += new Vector2(0, d.y * 90); return; } Choose(best); G.Snd.Play("ui_tick", .4f); for (var e = best.hierarchy.parent; e != null; e = e.hierarchy.parent) if (e is ScrollView v) { var o = v.contentContainer.WorldToLocal(best.worldBound); float vh = v.contentViewport.layout.height, y = v.scrollOffset.y; if (o.yMin - 44 < y) y = o.yMin - 44; if (o.yMax + 44 > y + vh) y = o.yMax + 44 - vh; v.scrollOffset = new Vector2(0, Mathf.Max(0, y)); break; }
        }
        void StepRing(float dt)
        {
            var top = Top; bool on = showRing && top != null && Alive(Sel, top) && Page != "title"; ring.See(on); if (!on) return; var g = doc.rootVisualElement.WorldToLocal(Sel.worldBound); g = new Rect(g.x - 6, g.y - 6, g.width + 12, g.height + 12); float k = G.Set.ReducedMotion ? 1 : 1 - Mathf.Exp(-26 * dt); if ((ringAt.center - g.center).sqrMagnitude > 640000) k = 1;
            ringAt = new Rect(Vector2.Lerp(ringAt.position, g.position, k), Vector2.Lerp(ringAt.size, g.size, k)); ring.style.left = ringAt.x; ring.style.top = ringAt.y; if (Mathf.Abs(ring.layout.width - ringAt.width) > .3f || Mathf.Abs(ring.layout.height - ringAt.height) > .3f) { ring.style.width = ring.style.minWidth = ringAt.width; ring.style.height = ring.style.minHeight = ringAt.height; ring.Again(); }
        }
        static void DrawRing(Painter2D p, float w, float h) { Draw.Frame(p, new Color(.05f, .07f, .1f, .9f), 2.5f, 2.5f, w - 5, h - 5, 11, 5); Draw.Frame(p, Yellow, 2.5f, 2.5f, w - 5, h - 5, 11, 2.8f); }
    }
}
