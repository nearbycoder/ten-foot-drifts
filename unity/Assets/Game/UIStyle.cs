using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot
{
    public enum Face { Text, Bold, Sign, Display, Typed }
    public enum Skin { Enamel, Paper, Tag, Board, Slate, Wool, Bare }
    public enum Tone { Go, Plain, Quiet, Danger, Green }

    /// <summary>
    /// How everything flat in the county looks: enamel road signs, stamped forms, brown parts labels, typed logs, stitched wool. The depot uses the same things:
    /// UI.Sign, UI.Paper, UI.Tag, UI.Button, UI.PriceTag, UI.Text, UI.Icon, UI.Fmt. Sizes are in panel units (about one CSS pixel on a phone, 1/720 of the height on a desktop).
    /// </summary>
    public partial class UI
    {
        public static Color Hex(uint c, float a = 1) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, a);
        /// <summary>Cream enamel, council green, road-number yellow, Maureen's amber, stamp red, printing ink, manila card, brown label card, wool, ice, snow.</summary>
        public static readonly Color Cream = Hex(0xF5EDDA), Green = Hex(0x1B4D3E), GreenDark = Hex(0x123429), Yellow = Hex(0xFFCB3D), Amber = Hex(0xE98A24), Red = Hex(0xB23A2C), Ink = Hex(0x23272C), InkSoft = Hex(0x5B5A52), Manila = Hex(0xEADFC3), ManilaDark = Hex(0xCDBB90), Card = Hex(0xCFA873), Wool = Hex(0x8C2F33), WoolDark = Hex(0x61202A), Pine = Hex(0x2D5B49), Ice = Hex(0xCBE2F0), Snow = Hex(0xF8FBFF), Blue = Hex(0x2A5D93), Slate = Hex(0x20262D), Wood = Hex(0x6B4A2F), WoodDark = Hex(0x452E1D), Glow = Hex(0xFFB347);
        static readonly Font[] faces = new Font[5]; static readonly string[] faceNames = { "Text", "TextBold", "Sign", "Display", "Typed" };
        public static Font Get(Face f) { int i = (int)f; if (!faces[i]) faces[i] = Resources.Load<Font>("Fonts/" + faceNames[i]); return faces[i]; }
        /// <summary>The player's text size, .85 to 1.4. All sizes given to UI.Text go through it, and nothing comes out under 11 CSS pixels.</summary>
        public static float TextScale => Mathf.Clamp(G.Set?.TextSize ?? 1, .8f, 1.45f);

        // ------------------------------------------------------------------ numbers
        static readonly string[] big = { "k", "m", "bn", "tn", "qd", "qt" };
        /// <summary>1,234 then 12.3k, 4.56m.</summary>
        public static string Fmt(double v)
        {
            var c = CultureInfo.InvariantCulture; if (double.IsNaN(v)) return "0"; if (double.IsInfinity(v)) return "lots"; if (v < 0) return "-" + Fmt(-v); if (v < 9999.5) return Math.Floor(v + 1e-6).ToString("#,0", c);
            int i = -1; while (v >= 999.5 && i < big.Length - 1) { v /= 1000; i++; } return (v < 9.995 ? v.ToString("0.00", c) : v < 99.95 ? v.ToString("0.0", c) : v.ToString("#,0", c)) + big[i];
        }
        /// <summary>Small amounts keep a decimal: 0.4, 7.5, 32.</summary>
        /// <summary>A rate in words: by the minute while it is small.</summary>
        public static string RateSay(double v) => v < .004 ? "no traffic yet" : v < .995 ? "+\u00A3" + Math.Max(1, Math.Round(v * 60)).ToString("0", CultureInfo.InvariantCulture) + " a minute" : "+\u00A3" + FmtRate(v) + " a second";
        public static string FmtRate(double v) => v < 9.95 && v > 0 ? v.ToString("0.0", CultureInfo.InvariantCulture) : Fmt(v);
        public static string Pounds(double v) => "\u00A3" + Fmt(v);
        public static string Span(double s) { int m = (int)(s / 60), h = m / 60; m %= 60; return h > 0 ? m > 0 ? $"{h} h {m} min" : $"{h} h" : m > 0 ? $"{m} min" : "a moment"; }

        // ------------------------------------------------------------------ words
        public static Label Text(string s, float size, Color c, Face f = Face.Bold, TextAnchor at = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var l = new Label(s) { pickingMode = PickingMode.Ignore, enableRichText = false }; var q = l.style; var font = Get(f); if (font) q.unityFontDefinition = FontDefinition.FromFont(font); q.unityFontStyleAndWeight = FontStyle.Normal; q.fontSize = Mathf.Round(Mathf.Max(size * TextScale, 11.2f / Css) * 2) / 2; q.color = c; q.unityTextAlign = at; q.marginLeft = q.marginRight = q.marginTop = q.marginBottom = 0; q.paddingLeft = q.paddingRight = q.paddingTop = q.paddingBottom = 0; q.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap; if (wrap) q.flexShrink = 1; else q.flexShrink = 0; return l;
        }
        /// <summary>Words that must be readable on top of the snow itself.</summary>
        public static Label Over(string s, float size, Color c, Face f = Face.Bold, TextAnchor at = TextAnchor.MiddleLeft, bool wrap = false) { var l = Text(s, size, c, f, at, wrap); l.style.textShadow = new TextShadow { offset = new Vector2(0, 1.5f), blurRadius = 4, color = new Color(.05f, .07f, .12f, .9f) }; return l; }

        /// <summary>A dark slip behind a word that has to be read on white snow.</summary>
        public static T Chip<T>(T e, float x = 6, float y = 1.5f) where T : VisualElement { e.Bg(Hex(0x141A21, .66f)).Round(5).Pad(x, y); return e; }
        static Label Lined(Label l) { l.style.unityTextOutlineColor = Hex(0x1A1410, .95f); l.style.unityTextOutlineWidth = 1.1f; return l; }
        // ------------------------------------------------------------------ things to put words on
        /// <summary>An enamel road sign with a line round the edge and two screws. Add children to it.</summary>
        public static Plate Sign(Color? face = null, Color? line = null, float padX = 14, float padY = 9, float snow = 0) => new Plate(Skin.Enamel, face ?? Green, line ?? Cream) { Lying = snow }.Pad(padX, padY);
        public static Plate Sign(string text, float size = 18, Color? face = null, Color? ink = null, float snow = 0) { var p = Sign(face, ink ?? Cream, size * .9f, size * .5f, snow); p.Add(Text(text, size, ink ?? Cream, Face.Sign, TextAnchor.MiddleCenter)); p.style.alignItems = Align.Center; p.style.justifyContent = Justify.Center; return p; }
        /// <summary>A manila council form.</summary>
        public static Plate Paper(float padX = 22, float padY = 20) => new Plate(Skin.Paper, Manila, InkSoft).Pad(padX, padY);
        /// <summary>A brown card parts label with a hole and a bit of string, for things that hang on a wall.</summary>
        public static Plate Tag(float padX = 14, float padY = 10) { var p = new Plate(Skin.Tag, Card, WoodDark).Pad(padX, padY); p.style.paddingLeft = padX + 18; return p; }
        /// <summary>A dark plate for captions.</summary>
        public static Plate Dark(float padX = 14, float padY = 10) => new Plate(Skin.Slate, Hex(0x1A2027, .86f), Hex(0xF5EDDA, .22f)).Pad(padX, padY);
        /// <summary>A strip of knitting: for headings.</summary>
        public static Plate Knit(float padX = 16, float padY = 8) => new Plate(Skin.Wool, Wool, Cream).Pad(padX, padY);
        /// <summary>A rubber stamp: APPROVED, PAID, CLOSED.</summary>
        public static Label Stamp(string s, float size = 22, Color? c = null, float turn = -7) { var k = c ?? Red; var l = Text(s, size, k, Face.Sign, TextAnchor.MiddleCenter); l.Edge(k, size * .11f).Round(size * .18f).Pad(size * .45f, size * .16f); l.style.rotate = new Rotate(turn); l.style.opacity = .86f; l.style.letterSpacing = size * .06f; return l; }
        /// <summary>What it costs, on a tie-on label. Grey when it is too dear.</summary>
        public static Price PriceTag(double cost, Coin coin = Coin.Pounds, bool can = true, float size = 17) => new(cost, coin, can, size);
        /// <summary>A plate to press. Works with mouse, touch, keys and gamepad by itself, as long as it is under a layer the UI knows (UI.Layer).</summary>
        public static Btn Button(string text, Action go, Tone tone = Tone.Plain, float size = 17, string icon = null) => new(text, go, tone, size, icon);
        /// <summary>One of the drawn pictures: pound biscuit spring flame horn boost flask map menu back lock check arrow snow site warm driver radio star close plus minus stall bus wrench.</summary>
        public static Pic Icon(string name, float size, Color c) { Pic e = null; e = new Pic((p, w, h) => Draw.Icon(p, name, new Vector2(w / 2, h / 2), Mathf.Min(w, h), e.Tint), size, size) { Tint = c }; e.style.flexShrink = 0; return e; }
        public static Color CoinColour(Coin c) => c switch { Coin.Biscuits => Hex(0xC98A4B), Coin.Spring => Hex(0x7FB069), _ => Yellow }; public static string CoinIcon(Coin c) => c switch { Coin.Biscuits => "biscuit", Coin.Spring => "spring", _ => "pound" };
        /// <summary>A thin ruled line, as on a form.</summary>
        public static VisualElement Rule(Color? c = null, float h = 1.5f, float gap = 8) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.height = h; e.style.flexShrink = 0; e.style.backgroundColor = c ?? Hex(0x5B5A52, .45f); e.style.marginTop = e.style.marginBottom = gap; return e; }
    }

    /// <summary>A picture drawn with a pen instead of loaded from a file.</summary>
    public class Pic : VisualElement
    {
        public Color Tint = Color.white; readonly Action<Painter2D, float, float> draw;
        public Pic(Action<Painter2D, float, float> d, float w = 0, float h = 0) { draw = d; pickingMode = PickingMode.Ignore; if (w > 0) { style.width = w; style.minWidth = w; } if (h > 0) { style.height = h; style.minHeight = h; } generateVisualContent += c => { float a = layout.width, b = layout.height; if (a > 0 && b > 0) draw(c.painter2D, a, b); }; }
        public void Colour(Color c) { if (Tint == c) return; Tint = c; MarkDirtyRepaint(); } public void Again() => MarkDirtyRepaint();
    }

    /// <summary>A sign, a form, a label, a strip of knitting.</summary>
    public class Plate : VisualElement
    {
        public readonly Skin Kind; Color face, line; float lying; public float R = 7, Shadow = 1; public bool Screws = true; readonly int seed; static int count;
        public Color Face { get => face; set { if (face != value) { face = value; MarkDirtyRepaint(); } } }
        public Color Line { get => line; set { if (line != value) { line = value; MarkDirtyRepaint(); } } }
        /// <summary>How much snow lies along the top, 0..1.</summary>
        public float Lying { get => lying; set { value = Mathf.Clamp(value, 0, 1.3f); if (Mathf.Abs(lying - value) > .02f || value == 0 && lying != 0) { lying = value; MarkDirtyRepaint(); } } }
        public Plate(Skin k, Color f, Color l) { Kind = k; face = f; line = l; seed = ++count * 13; pickingMode = PickingMode.Ignore; style.flexShrink = 0; generateVisualContent += Paint; if (k == Skin.Paper) R = 3; if (k == Skin.Wool) R = 4; }
        void Paint(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = layout.width, h = layout.height; if (w < 4 || h < 4) return;
            switch (Kind)
            {
                case Skin.Enamel:
                    if (Shadow > 0) { Draw.Box(p, new Color(.03f, .05f, .09f, .16f * Shadow), -1, 3, w + 2, h + 3, R + 3); Draw.Box(p, new Color(.03f, .05f, .09f, .26f * Shadow), 0, 2, w, h + 1, R + 1); }
                    Draw.Box(p, Draw.Shade(face, -.34f), 0, 0, w, h, R); Draw.Box(p, face, 0, 0, w, h - 2.5f, R); Draw.Box(p, new Color(1, 1, 1, .10f), 1.5f, 1.2f, w - 3, Mathf.Min(h * .42f, 16), R - 1);
                    { float i = Mathf.Min(4, h * .1f), t = Mathf.Clamp(h * .035f, 1.6f, 2.6f); Draw.Frame(p, line, i, i, w - i * 2, h - i * 2 - 2, Mathf.Max(2, R - 2), t); }
                    if (Screws && w > 64 && h > 26) { float m = h > 60 ? 13 : h / 2 - 1; float x = h > 60 ? 13 : 10.5f; Screw(p, x, m); Screw(p, w - x, m); if (h > 60) { Screw(p, x, h - 15); Screw(p, w - x, h - 15); } }
                    if (Screws) for (int k = 0; k < 3; k++) { float a = Noise.Hash(k, 3, seed), b = Noise.Hash(k, 9, seed); float x = R + a * (w - R * 2), y = b > .5f ? h - 3.2f : 1.2f; if (b < .5f && lying > .1f) continue; Draw.Dot(p, new Color(.36f, .20f, .12f, .75f), new Vector2(x, y), .9f + b * 1.3f); }
                    if (lying > .02f) Draw.SnowTop(p, R * .5f, w - R * .5f, 1.2f, lying * Mathf.Min(10, h * .22f + 3), seed); break;
                case Skin.Paper:
                    Draw.Box(p, new Color(.03f, .05f, .09f, .14f), -2, 5, w + 4, h + 4, R + 4); Draw.Box(p, new Color(.03f, .05f, .09f, .28f), 0, 3, w, h, R + 1); Draw.Box(p, Draw.Shade(face, -.12f), 3, 4, w - 1, h - 1, R); Draw.Box(p, face, 0, 0, w, h, R);
                    if (w > 220 && h > 120) { Draw.Box(p, new Color(1, 1, 1, .18f), 0, 0, w, 3, R); for (float y = 34; y < h - 20; y += Mathf.Max(60, (h - 68) / 5)) { Draw.Dot(p, new Color(.16f, .20f, .26f, .75f), new Vector2(11, y), 3.6f); Draw.Ring(p, Draw.Shade(face, -.2f), new Vector2(11, y), 4.2f, .9f); } }
                    break;
                case Skin.Tag:
                    { float k = Mathf.Min(16, h * .3f); void Shape(Color q, float ox, float oy) => Draw.Poly(p, q, new(ox + k, oy), new(ox + w, oy), new(ox + w, oy + h), new(ox + k, oy + h), new(ox, oy + h - k), new(ox, oy + k)); Shape(new Color(.03f, .05f, .09f, .3f), 1.5f, 3.5f); Shape(Draw.Shade(face, -.25f), 0, 1.5f); Shape(face, 0, 0); Vector2 at = new(k * .5f + 5, h / 2); Draw.Dot(p, Draw.Shade(face, -.35f), at, 6.2f); Draw.Dot(p, Draw.Shade(face, .16f), at, 5.4f); Draw.Dot(p, new Color(.13f, .12f, .11f), at, 3); Draw.Curve(p, UI.Cream, 1.6f, at, at + new Vector2(-9, -6), at + new Vector2(-14, -12), at + new Vector2(-10, -20)); break; }
                case Skin.Board:
                    Draw.Box(p, new Color(.03f, .05f, .09f, .3f), 0, 4, w, h, R + 1); Draw.Box(p, face, 0, 0, w, h, R); for (float y = 22; y < h; y += 26) { Draw.Line(p, Draw.Shade(face, -.25f), 1.4f, new(3, y), new(w - 3, y)); Draw.Line(p, Draw.Shade(face, .08f), 1, new(3, y + 1.5f), new(w - 3, y + 1.5f)); } Draw.Frame(p, line, 1.5f, 1.5f, w - 3, h - 3, R, 3); break;
                case Skin.Slate: Draw.Box(p, face, 0, 0, w, h, R); Draw.Frame(p, line, 1, 1, w - 2, h - 2, R - 1, 1.2f); if (lying > .02f) Draw.SnowTop(p, R * .5f, w - R * .5f, 1.2f, lying * 7, seed); break;
                case Skin.Wool:
                    Draw.Box(p, new Color(.03f, .05f, .09f, .25f), 0, 3, w, h, R + 1); Draw.Box(p, face, 0, 0, w, h, R); { var st = Draw.Shade(face, -.16f); p.strokeColor = st; p.lineWidth = 1.5f; p.lineCap = LineCap.Round; p.BeginPath(); int rows = Mathf.Min(12, (int)(h / 7)), n = Mathf.Min(90, (int)(w / 8)); for (int y = 0; y < rows; y++) for (int x = 0; x < n; x++) { float a = 4 + x * (w - 8) / n, b = 3 + y * (h - 6) / rows, s = (w - 8) / n; p.MoveTo(new(a, b)); p.LineTo(new(a + s * .5f, b + 4.5f)); p.LineTo(new(a + s, b)); } p.Stroke(); for (float x = 7; x < w - 9; x += 12) { Draw.Line(p, line, 1.8f, new(x, 4), new(x + 6, 4)); Draw.Line(p, line, 1.8f, new(x, h - 4), new(x + 6, h - 4)); } } break;
            }
        }
        static void Screw(Painter2D p, float x, float y) { Vector2 m = new(x, y); Draw.Dot(p, new Color(0, 0, 0, .35f), m + new Vector2(.4f, .9f), 3); Draw.Dot(p, new Color(.72f, .72f, .70f), m, 2.7f); Draw.Line(p, new Color(.25f, .25f, .26f), .9f, m + new Vector2(-1.6f, -1), m + new Vector2(1.6f, 1)); }
    }

    /// <summary>Anything that can be chosen with a pointer, a finger, the keys or a gamepad.</summary>
    public class Btn : VisualElement
    {
        public Action Go; /// <summary>Left and right while it is chosen (sliders, switches).</summary>
        public Action<int> Nudge; public Action OnSelect; public readonly Plate Back; public readonly Label Word; public readonly Pic Pict; readonly Tone tone; bool able = true, over, down; public string Key; public float Hush; /// <summary>Keeps presses from whatever is underneath (a map that can be dragged).</summary>
        public bool Stop;
        public bool Able { get => able; set { if (able == value) return; able = value; Look(); } } public Tone Tone => tone;
        /// <summary>A button round any content of your own.</summary>
        public Btn(Action go, Tone t = Tone.Plain) { Go = go; tone = t; style.flexShrink = 0; Back = new Plate(Skin.Enamel, UI.Cream, UI.Ink) { Screws = false }.Fill(); Add(Back); Hook(); Look(); }
        public Btn(string text, Action go, Tone t, float size, string icon) : this(go, t)
        {
            this.Row(0, Align.Center); style.justifyContent = Justify.Center; style.minHeight = 48; style.minWidth = 48; this.Pad(size * 1.05f, 6); if (icon != null) { Pict = UI.Icon(icon, size * 1.25f, UI.Ink); Add(Pict); if (!string.IsNullOrEmpty(text)) Pict.style.marginRight = size * .5f; } if (!string.IsNullOrEmpty(text)) { Word = UI.Text(text, size, UI.Ink, Face.Sign, TextAnchor.MiddleCenter, true); Add(Word); } else this.Pad(8, 6); Look();
        }
        void Hook()
        {
            RegisterCallback<PointerEnterEvent>(_ => { over = true; Look(); }); RegisterCallback<PointerLeaveEvent>(_ => { over = false; down = false; Look(); });
            RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; down = true; Look(); UI.PointerUsed(this); if (Stop) e.StopPropagation(); }); RegisterCallback<PointerUpEvent>(e => { if (!down) return; down = false; Look(); e.StopPropagation(); Press(); }); RegisterCallback<PointerCancelEvent>(_ => { down = false; Look(); });
        }
        public void Press() { if (!able) { G.Snd?.Play("ui_no", .5f); return; } G.Snd?.Play("ui_click", .6f * (1 - Hush)); Go?.Invoke(); }
        public void Set(string s) { if (Word != null && Word.text != s) Word.text = s; }
        public void Look()
        {
            if (Back == null) return; var (f, l) = tone switch { Tone.Go => (UI.Amber, UI.Ink), Tone.Danger => (UI.Red, UI.Cream), Tone.Green => (UI.Green, UI.Cream), Tone.Quiet => (UI.Slate, UI.Cream), _ => (UI.Cream, UI.Ink) }; var ink = l; if (!able) { f = Color.Lerp(f, UI.Hex(0x8C8F8E), .62f); ink.a = .55f; } else if (over) f = Draw.Shade(f, tone == Tone.Plain ? .5f : .12f);
            Back.Face = f; Back.Line = new Color(l.r, l.g, l.b, able ? .8f : .3f); if (Word != null) Word.style.color = ink; Pict?.Colour(ink); style.translate = new Translate(0, down && able ? 2 : 0); Back.Shadow = down ? .3f : 1;
        }
    }

    /// <summary>A price on a brown tie-on label. Set(...) when the price or the purse changes.</summary>
    public class Price : Plate
    {
        readonly Pic icon; readonly Label word; double cost = double.NaN; bool can; Coin coin;
        public Price(double c, Coin k, bool ok, float size) : base(Skin.Tag, UI.Card, UI.WoodDark) { this.Row(0, Align.Center).Pad(size * .6f, size * .3f); style.paddingLeft = size * .5f + 20; style.alignSelf = Align.FlexStart; coin = k; icon = UI.Icon(UI.CoinIcon(k), size * 1.15f, UI.Ink); icon.style.marginRight = size * .3f; Add(icon); word = UI.Text("", size, UI.Ink, UI_Face, TextAnchor.MiddleLeft); Add(word); can = !ok; Set(c, ok); }
        const TenFoot.Face UI_Face = TenFoot.Face.Sign;
        public void Set(double c, bool ok) { if (c == cost && ok == can) return; if (c != cost) word.text = c <= 0 ? "Free" : UI.Fmt(c); cost = c; can = ok; Face = ok ? UI.Yellow : UI.Card; word.style.color = ok ? UI.Ink : UI.Hex(0x23272C, .86f); icon.Colour(ok ? UI.Ink : UI.Hex(0x23272C, .86f)); }
        /// <summary>Instead of a price: "On the truck", "Full", "Paid".</summary>
        public void Say(string s, Color f) { cost = double.NaN; if (word.text != s) word.text = s; icon.See(false); Face = f; word.style.color = UI.Ink; }
    }

    /// <summary>Pens.</summary>
    public static class Draw
    {
        public static Color Shade(Color c, float k) { var t = k < 0 ? Color.black : Color.white; var r = Color.Lerp(c, t, Mathf.Abs(k)); r.a = c.a; return r; }
        public static void Poly(Painter2D p, Color c, params Vector2[] v) { p.fillColor = c; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.ClosePath(); p.Fill(); }
        static void Path(Painter2D p, float x, float y, float w, float h, float r) { p.BeginPath(); r = Mathf.Min(r, w / 2, h / 2); if (r <= .2f) { p.MoveTo(new(x, y)); p.LineTo(new(x + w, y)); p.LineTo(new(x + w, y + h)); p.LineTo(new(x, y + h)); } else { p.MoveTo(new(x + r, y)); p.ArcTo(new(x + w, y), new(x + w, y + h), r); p.ArcTo(new(x + w, y + h), new(x, y + h), r); p.ArcTo(new(x, y + h), new(x, y), r); p.ArcTo(new(x, y), new(x + w, y), r); } p.ClosePath(); }
        public static void Box(Painter2D p, Color c, float x, float y, float w, float h, float r = 0) { if (w <= 0 || h <= 0) return; p.fillColor = c; Path(p, x, y, w, h, r); p.Fill(); }
        public static void Frame(Painter2D p, Color c, float x, float y, float w, float h, float r, float line) { if (w <= 0 || h <= 0) return; p.strokeColor = c; p.lineWidth = line; p.lineJoin = LineJoin.Miter; Path(p, x, y, w, h, r); p.Stroke(); }
        public static void Dot(Painter2D p, Color c, Vector2 at, float r) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.ClosePath(); p.Fill(); }
        public static void Ring(Painter2D p, Color c, Vector2 at, float r, float w, float from = 0, float to = 360) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Butt; p.BeginPath(); p.Arc(at, r, from, to); p.Stroke(); }
        public static void Line(Painter2D p, Color c, float w, Vector2 a, Vector2 b) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
        public static void Lines(Painter2D p, Color c, float w, params Vector2[] v) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.Stroke(); }
        public static void Curve(Painter2D p, Color c, float w, Vector2 a, Vector2 b, Vector2 d, Vector2 e) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.BezierCurveTo(b, d, e); p.Stroke(); }
        /// <summary>Snow lying along a flat top from x0 to x1 at height y, up to h thick.</summary>
        public static void SnowTop(Painter2D p, float x0, float x1, float y, float h, int seed)
        {
            float w = x1 - x0; if (w < 8) return; int n = Mathf.Clamp((int)(w / 7), 4, 60); float At(float t) { float e = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(t, 1 - t) * w / (h * 1.6f + 3))); return e * h * (.42f + .75f * Noise.Fbm(t * w * .035f + seed, seed * .37f, 3)); }
            for (int pass = 0; pass < 2; pass++) { p.fillColor = pass == 0 ? new Color(.62f, .74f, .88f) : UI.Snow; float dy = pass == 0 ? 1.8f : 0; p.BeginPath(); p.MoveTo(new(x0 - 1, y + dy)); for (int i = 1; i < n; i++) { float t = i / (float)n; p.LineTo(new(x0 + t * w, y - At(t) + dy * .3f)); } p.LineTo(new(x1 + 1, y + dy)); for (int i = n - 1; i > 0; i--) { float t = i / (float)n; p.LineTo(new(x0 + t * w, y + dy + 1.4f + 1.8f * Noise.Value(t * w * .09f, seed) * h * .22f)); } p.ClosePath(); p.Fill(); }
        }
        /// <summary>The drawn pictures. m is the middle, h the size.</summary>
        public static void Icon(Painter2D p, string k, Vector2 m, float h, Color c)
        {
            Vector2 V(float x, float y) => m + new Vector2(x, y) * h; float t = h * .085f;
            switch (k)
            {
                case "pound": p.strokeColor = c; p.lineWidth = h * .13f; p.lineCap = LineCap.Butt; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(V(.24f, -.20f)); p.BezierCurveTo(V(.20f, -.42f), V(-.12f, -.42f), V(-.12f, -.12f)); p.BezierCurveTo(V(-.12f, .08f), V(-.06f, .22f), V(-.22f, .34f)); p.LineTo(V(.26f, .34f)); p.Stroke(); p.BeginPath(); p.MoveTo(V(-.26f, .02f)); p.LineTo(V(.14f, .02f)); p.Stroke(); break;
                case "biscuit": Dot(p, c, m, h * .42f); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2 / 14; Dot(p, c, V(Mathf.Cos(a) * .40f, Mathf.Sin(a) * .40f), h * .075f); } { var q = c.grayscale > .45f ? new Color(.35f, .20f, .10f, c.a * .8f) : new Color(1, .93f, .8f, c.a * .85f); foreach (var v in new[] { V(-.16f, -.14f), V(.14f, -.17f), V(0, .02f), V(-.17f, .17f), V(.17f, .15f) }) Dot(p, q, v, h * .045f); } break;
                case "spring": for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * .4f - Mathf.PI / 2; Dot(p, c, V(Mathf.Cos(a) * .22f, Mathf.Sin(a) * .22f), h * .17f); } Dot(p, UI.Yellow, m, h * .11f); break;
                case "flame": p.fillColor = c; p.BeginPath(); p.MoveTo(V(.02f, -.46f)); p.BezierCurveTo(V(.10f, -.22f), V(.34f, -.10f), V(.30f, .16f)); p.BezierCurveTo(V(.28f, .36f), V(.14f, .44f), V(0, .44f)); p.BezierCurveTo(V(-.18f, .44f), V(-.32f, .32f), V(-.30f, .12f)); p.BezierCurveTo(V(-.29f, -.02f), V(-.20f, -.08f), V(-.16f, -.20f)); p.BezierCurveTo(V(-.10f, -.10f), V(-.06f, -.10f), V(-.04f, -.14f)); p.BezierCurveTo(V(0, -.24f), V(-.04f, -.34f), V(.02f, -.46f)); p.ClosePath(); p.Fill(); break;
                case "horn": Poly(p, c, V(-.36f, -.09f), V(-.14f, -.09f), V(.14f, -.28f), V(.14f, .28f), V(-.14f, .09f), V(-.36f, .09f)); foreach (float a in new[] { -.16f, 0, .16f }) Line(p, c, t * .8f, V(.24f, a), V(.40f, a * 1.7f)); break;
                case "boost": for (int i = 0; i < 2; i++) Lines(p, c, h * .13f, V(-.24f + i * .26f, -.26f), V(.02f + i * .26f, 0), V(-.24f + i * .26f, .26f)); break;
                case "flask": Box(p, c, m.x - h * .17f, m.y - h * .22f, h * .34f, h * .64f, h * .06f); Box(p, c, m.x - h * .13f, m.y - h * .44f, h * .26f, h * .17f, h * .04f); Line(p, Shade(c, c.grayscale > .5f ? -.6f : .7f), t * .7f, V(-.15f, -.02f), V(.15f, -.02f)); break;
                case "map": Frame(p, c, m.x - h * .38f, m.y - h * .30f, h * .76f, h * .60f, h * .04f, t); Line(p, c, t * .8f, V(-.13f, -.30f), V(-.13f, .30f)); Line(p, c, t * .8f, V(.13f, -.30f), V(.13f, .30f)); Lines(p, c, t * .8f, V(-.30f, .14f), V(-.05f, -.05f), V(.06f, .10f), V(.30f, -.14f)); break;
                case "menu": for (int i = -1; i < 2; i++) Line(p, c, h * .1f, V(-.28f, i * .22f), V(.28f, i * .22f)); break;
                case "back": Lines(p, c, h * .13f, V(.10f, -.28f), V(-.18f, 0), V(.10f, .28f)); break; case "arrow": Poly(p, c, V(0, -.42f), V(.34f, .30f), V(0, .14f), V(-.34f, .30f)); break;
                case "lock": Box(p, c, m.x - h * .27f, m.y - h * .06f, h * .54f, h * .44f, h * .06f); p.strokeColor = c; p.lineWidth = t; p.BeginPath(); p.Arc(V(0, -.10f), h * .17f, 180, 360); p.Stroke(); break;
                case "check": Lines(p, c, h * .13f, V(-.28f, .02f), V(-.08f, .24f), V(.30f, -.24f)); break; case "close": Line(p, c, h * .13f, V(-.24f, -.24f), V(.24f, .24f)); Line(p, c, h * .13f, V(.24f, -.24f), V(-.24f, .24f)); break;
                case "plus": Line(p, c, h * .13f, V(-.26f, 0), V(.26f, 0)); Line(p, c, h * .13f, V(0, -.26f), V(0, .26f)); break; case "minus": Line(p, c, h * .13f, V(-.26f, 0), V(.26f, 0)); break;
                case "snow": for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + Mathf.PI / 6; Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a)), n = new(-d.y, d.x); Line(p, c, t * .8f, m, m + d * h * .42f); Line(p, c, t * .7f, m + d * h * .26f, m + d * h * .36f + n * h * .12f); Line(p, c, t * .7f, m + d * h * .26f, m + d * h * .36f - n * h * .12f); } break;
                case "site": Poly(p, c, V(0, -.38f), V(.40f, -.02f), V(.28f, -.02f), V(.28f, .34f), V(-.28f, .34f), V(-.28f, -.02f), V(-.40f, -.02f)); break;
                case "warm": Box(p, c, m.x - h * .30f, m.y - h * .02f, h * .46f, h * .34f, h * .10f); Ring(p, c, V(.20f, .12f), h * .12f, t * .8f); for (int i = 0; i < 2; i++) Curve(p, c, t * .7f, V(-.17f + i * .2f, -.10f), V(-.26f + i * .2f, -.20f), V(-.08f + i * .2f, -.26f), V(-.17f + i * .2f, -.38f)); break;
                case "driver": Dot(p, c, V(0, -.16f), h * .17f); Box(p, c, m.x - h * .20f, m.y - h * .36f, h * .40f, h * .13f, h * .06f); p.fillColor = c; p.BeginPath(); p.MoveTo(V(-.34f, .40f)); p.BezierCurveTo(V(-.34f, .02f), V(.34f, .02f), V(.34f, .40f)); p.ClosePath(); p.Fill(); break;
                case "radio": Frame(p, c, m.x - h * .38f, m.y - h * .20f, h * .76f, h * .50f, h * .06f, t); Ring(p, c, V(-.14f, .05f), h * .12f, t * .8f); Line(p, c, t * .7f, V(.10f, -.04f), V(.26f, -.04f)); Line(p, c, t * .7f, V(.10f, .12f), V(.26f, .12f)); Line(p, c, t * .7f, V(.10f, -.22f), V(.30f, -.42f)); break;
                case "star": { var v = new Vector2[10]; for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5 - Mathf.PI / 2, r = i % 2 == 0 ? .44f : .19f; v[i] = V(Mathf.Cos(a) * r, Mathf.Sin(a) * r); } Poly(p, c, v); break; }
                case "stall": Poly(p, c, V(-.40f, -.10f), V(-.28f, -.36f), V(.28f, -.36f), V(.40f, -.10f)); Line(p, c, t * .8f, V(-.32f, -.08f), V(-.32f, .36f)); Line(p, c, t * .8f, V(.32f, -.08f), V(.32f, .36f)); Box(p, c, m.x - h * .32f, m.y + h * .10f, h * .64f, h * .12f); break;
                case "bus": Box(p, c, m.x - h * .40f, m.y - h * .26f, h * .80f, h * .46f, h * .08f); Dot(p, c, V(-.22f, .24f), h * .10f); Dot(p, c, V(.22f, .24f), h * .10f); { var q = Shade(c, c.grayscale > .5f ? -.6f : .7f); for (int i = 0; i < 3; i++) Box(p, q, m.x - h * .32f + i * h * .22f, m.y - h * .18f, h * .16f, h * .15f, 1); } break;
                case "wrench": Line(p, c, h * .16f, V(-.26f, .28f), V(.10f, -.08f)); p.strokeColor = c; p.lineWidth = h * .13f; p.lineCap = LineCap.Butt; p.BeginPath(); p.Arc(V(.18f, -.17f), h * .16f, -20, 290); p.Stroke(); break;
                case "speaker": Poly(p, c, V(-.36f, -.12f), V(-.20f, -.12f), V(.02f, -.32f), V(.02f, .32f), V(-.20f, .12f), V(-.36f, .12f)); Ring(p, c, V(.02f, 0), h * .20f, t * .8f, -45, 45); Ring(p, c, V(.02f, 0), h * .34f, t * .8f, -45, 45); break;
                case "truck": Box(p, c, m.x - h * .36f, m.y - h * .22f, h * .34f, h * .36f, h * .03f); Box(p, c, m.x, m.y - h * .30f, h * .30f, h * .44f, h * .08f); Dot(p, c, V(-.22f, .20f), h * .11f); Dot(p, c, V(.18f, .20f), h * .11f); Line(p, c, t, V(.42f, -.10f), V(.40f, .28f)); break;
                default: Ring(p, c, m, h * .3f, t); break;
            }
        }
    }

    /// <summary>Short ways to say where things go.</summary>
    public static class Ux
    {
        public static T At<T>(this T e, float? l = null, float? t = null, float? r = null, float? b = null, float? w = null, float? h = null) where T : VisualElement { e.style.position = Position.Absolute; if (l != null) e.style.left = l.Value; if (t != null) e.style.top = t.Value; if (r != null) e.style.right = r.Value; if (b != null) e.style.bottom = b.Value; if (w != null) e.style.width = w.Value; if (h != null) e.style.height = h.Value; return e; }
        public static T Row<T>(this T e, float gap = 0, Align a = Align.Center) where T : VisualElement { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = a; return e; }
        public static T Fill<T>(this T e) where T : VisualElement { e.style.position = Position.Absolute; e.style.left = e.style.top = e.style.right = e.style.bottom = 0; return e; }
        public static T Dead<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static T Bg<T>(this T e, Color c) where T : VisualElement { e.style.backgroundColor = c; return e; }
        public static T Round<T>(this T e, float r) where T : VisualElement { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; return e; }
        public static T Edge<T>(this T e, Color c, float w) where T : VisualElement { e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c; e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = w; return e; }
        public static T Pad<T>(this T e, float x, float y) where T : VisualElement { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; return e; }
        public static T Gap<T>(this T e, float l = 0, float t = 0, float r = 0, float b = 0) where T : VisualElement { e.style.marginLeft = l; e.style.marginTop = t; e.style.marginRight = r; e.style.marginBottom = b; return e; }
        public static T Size<T>(this T e, float w, float h) where T : VisualElement { e.style.width = w; e.style.height = h; return e; }
        public static T Grow<T>(this T e, float g = 1) where T : VisualElement { e.style.flexGrow = g; e.style.flexShrink = 1; return e; }
        public static T See<T>(this T e, bool on) where T : VisualElement { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; return e; }
        public static bool Seen(this VisualElement e) => e.style.display != DisplayStyle.None;
        public static T With<T>(this T e, params VisualElement[] k) where T : VisualElement { foreach (var q in k) if (q != null) e.Add(q); return e; }
        public static void Say(this Label l, string s) { if (l.text != s) l.text = s; }
    }
}
