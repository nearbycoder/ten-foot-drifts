using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>What is written in the depot: a price on a string under every part, one card for the part in hand, a strip of station names, and the purse. All of it follows the things it belongs to.</summary>
    public partial class DepotView
    {
        /// <summary>Something flat that can be pressed. Not a UI.Btn on purpose: here the arrows walk about the room, not about the buttons.</summary>
        sealed class Knob : VisualElement
        {
            public readonly Plate Back; bool down, over; public Action Go; public Color Rest; public bool Able = true;
            public Knob(Color face, Color line, Action go) { Go = go; Rest = face; style.flexShrink = 0; Back = new Plate(Skin.Enamel, face, line) { Screws = false }.Fill(); Add(Back); this.Row(); style.justifyContent = Justify.Center; style.minHeight = 44; style.minWidth = 44; RegisterCallback<PointerEnterEvent>(_ => { over = true; Look(); }); RegisterCallback<PointerLeaveEvent>(_ => { over = down = false; Look(); }); RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; down = true; Look(); e.StopPropagation(); }); RegisterCallback<PointerCancelEvent>(_ => { down = false; Look(); }); RegisterCallback<PointerUpEvent>(e => { if (!down) return; down = false; Look(); e.StopPropagation(); Go?.Invoke(); }); }
            public void Face(Color c) { if (Rest == c) return; Rest = c; Look(); } void Look() { Back.Face = over && Able ? Draw.Shade(Rest, .14f) : Rest; style.translate = new Translate(0, down ? 2 : 0); Back.Shadow = down ? .3f : 1; }
        }
        sealed class Label_ { public Item It; public Price P; public string Was; public float X, Y, W = 70, H = 28; public bool On; public VisualElement Bar, Fill; public float Part = -1; }
        VisualElement layer, page, dark, tagBox, cardBox, rail, purse, outBox, hintBox, banner; Plate card; Label cName, cBlurb, cWhy, cNote, cGo, cVerb, pounds, biscuits, income, hint, stationName; Knob cBuy, cBack; Label cBackWord; Pic cPips, cString, cGoIcon; Label stampLabel; readonly List<Label_> tags = new(); readonly List<Knob> tabs = new(); readonly List<Label> tabWords = new(); readonly List<Pic> tabDots = new();
        float veil, veilShown = -1, noteT, stampT, bannerT, cardK; Color veilTint = Color.black, veilWas; string note = ""; int cardFor = -2, pipsN, pipsOf; bool cardDirty = true, shown, hooked; Vector2 cardAt, stringTo, stringFrom; double shownPounds = -1, shownBiscuits = -1, shownIncome = -1; float cw = 330, ch = 190; string device = ""; int railAt = -2;

        void BuildCards()
        {
            if (!hooked) { hooked = true; UI.Restyled += Again; } layer = UI.Layer("depot"); layer.Clear(); tags.Clear(); tabs.Clear(); tabWords.Clear(); tabDots.Clear(); cardFor = -2; railAt = -2; device = ""; shownPounds = shownBiscuits = shownIncome = -1; veilShown = -1;
            page = new VisualElement().Fill().Dead(); layer.Add(page); dark = new VisualElement().Fill().Dead(); layer.Add(dark); page.style.opacity = shown ? 1 : 0; var s = UI.Safe; bool tall = UI.Portrait, low = UI.Low; float edge = tall ? 12 : 18;
            cString = new Pic(String).Fill(); page.Add(cString); tagBox = new VisualElement().Fill().Dead(); page.Add(tagBox);

            // the purse
            purse = UI.Dark(14, 8).Row().At(s.x + edge, s.y + edge); purse.Add(UI.Icon("pound", 20, UI.Yellow)); pounds = UI.Text("0", 21, UI.Cream, Face.Sign).Gap(6); purse.Add(pounds); income = UI.Text("", 13, UI.Hex(0xF5EDDA, .72f), Face.Text).Gap(8, 4); purse.Add(income); purse.Add(UI.Icon("biscuit", 20, UI.CoinColour(Coin.Biscuits)).Gap(16)); biscuits = UI.Text("0", 21, UI.Cream, Face.Sign).Gap(6); purse.Add(biscuits); page.Add(purse);

            // the way out
            var o = new Knob(UI.Cream, UI.Ink, Leave).Pad(14, 6); o.Add(UI.Icon("truck", 22, UI.Ink)); if (!tall || UI.W > 420) o.Add(UI.Text("Drive out", 16, UI.Ink, Face.Sign).Gap(8)); outBox = o.At(null, s.y + edge, s.z + edge); page.Add(o);

            // the strip of stations: along the bottom when upright, otherwise at the top between the purse and the door, so that the floor is free for the card
            rail = tall ? new VisualElement().Dead().Row().At(s.x, null, s.z, s.w + 10) : new VisualElement().Dead().Row().At(s.x, s.y + (low ? 9 : edge - 1), s.z); rail.style.justifyContent = Justify.Center; page.Add(rail);
            if (tall)
            {
                var l = new Knob(UI.Green, UI.Cream, () => Turn(-1)).Size(56, 52); l.Add(UI.Icon("back", 24, UI.Cream)); rail.Add(l); var mid = UI.Sign(UI.Green, UI.Cream, 10, 6).Gap(8, 0, 8); mid.style.width = Mathf.Min(230, UI.W - 160); mid.style.height = 52; mid.style.alignItems = Align.Center; mid.style.justifyContent = Justify.Center; stationName = UI.Text("", 17, UI.Cream, Face.Sign, TextAnchor.MiddleCenter); mid.Add(stationName); var dots = new Pic(Dots, 150, 12).Gap(0, 3); mid.Add(dots); tabDots.Add(dots); rail.Add(mid); var r = new Knob(UI.Green, UI.Cream, () => Turn(1)).Size(56, 52); var ic = UI.Icon("back", 24, UI.Cream); ic.style.rotate = new Rotate(180); r.Add(ic); rail.Add(r);
            }
            else for (int i = 0; i < Names.Length; i++)
            {
                int k = i; if (k < Names.Length - 1 && stations.Count > 0 && !Any(k)) { tabs.Add(null); tabWords.Add(null); tabDots.Add(null); continue; } var b = new Knob(UI.Green, UI.Cream, () => { if (at == k && k == Names.Length - 1) Leave(); else Go(k); }).Pad(low ? 9 : 14, 5).Gap(3, 0, 3); var w = UI.Text(Names[i], low ? 13 : 15, UI.Cream, Face.Sign); b.Add(w); var d = new Pic((p, x, y) => { if (k < stations.Count && stations[k].N > 0) { Draw.Dot(p, UI.Yellow, new Vector2(x / 2, y / 2), x * .42f); Draw.Ring(p, UI.Ink, new Vector2(x / 2, y / 2), x * .42f, 1.4f); } }, 13, 13).At(null, -5, -4); b.Add(d); rail.Add(b); tabs.Add(b); tabWords.Add(w); tabDots.Add(d);
            }
            stationName ??= UI.Text("", 17, UI.Cream, Face.Sign);

            // the card
            flat = !tall; cw = tall ? Mathf.Min(UI.W - 24, 420) : low ? 510 : 560; cardBox = new VisualElement().Dead().At(0, 0, null, null, cw); card = UI.Tag(16, low ? 9 : 13); card.style.width = cw; cardBox.Add(card); page.Add(cardBox); VisualElement words = card, hands = null; if (flat) { card.Row(0, Align.FlexStart); words = new VisualElement().Dead(); words.style.flexGrow = 1; words.style.flexShrink = 1; words.style.flexBasis = 0; card.Add(words); hands = new VisualElement().Dead().Gap(16, 2, 2); hands.style.width = low ? 124 : 142; hands.style.flexShrink = 0; card.Add(hands); }
            cName = UI.Text("", low ? 19 : 23, UI.Ink, Face.Display, TextAnchor.MiddleLeft, true); words.Add(cName);
            cBlurb = UI.Text("", low ? 13 : 14.5f, UI.Hex(0x23272C, .88f), Face.Typed, TextAnchor.UpperLeft, true).Gap(0, 2, 0, 4); words.Add(cBlurb); cWhy = UI.Text("", low ? 13 : 15, UI.Hex(0x1D4A39), Face.Bold, TextAnchor.UpperLeft, true).Gap(0, 0, 0, 3); words.Add(cWhy); for (int i = 0; i < 2; i++) words.Add(gainRow[i] = Row(low, out gWhat[i], out gWas[i], out gArrow[i], out gNow[i])); cPips = new Pic(Pips, flat ? low ? 124 : 142 : cw - 60, 16).Gap(0, 3, 0, 4); if (!flat) words.Add(cPips);
            var row = new VisualElement().Dead(); if (!flat) row.Row(); else row.style.alignItems = Align.Stretch; cBuy = new Knob(UI.Amber, UI.Ink, Press).Pad(14, 5); if (flat) cBuy.style.minHeight = low ? 46 : 54; cVerb = UI.Text("", 15, UI.Ink, Face.Sign, TextAnchor.MiddleCenter).Gap(0, 0, 10); cBuy.Add(cVerb); cGoIcon = UI.Icon("pound", 19, UI.Ink).Gap(0, 0, 6); cBuy.Add(cGoIcon); if (tall) { cBuy.style.flexGrow = 1; cBuy.style.minHeight = 50; } cGo = UI.Text("", flat ? 19 : 18, UI.Ink, Face.Sign, TextAnchor.MiddleCenter); cBuy.Add(cGo); row.Add(cBuy); cBack = new Knob(UI.Cream, UI.Ink, GiveBack).Pad(11, 5).Gap(flat ? 0 : 8, flat ? 6 : 0); cBackWord = UI.Text("Money back", 13.5f, UI.Ink, Face.Sign); cBack.Add(cBackWord); row.Add(cBack); if (flat) { hands.Add(row); hands.Add(cPips); } else card.Add(row); cNote = UI.Text("", low ? 13 : 14.5f, UI.Hex(0x8E2417), Face.Bold, TextAnchor.UpperLeft, true).Gap(0, 4); words.Add(cNote);
            stampLabel = UI.Stamp("SOLD", flat ? 23 : 27, UI.Red, -9); if (flat) stampLabel.At(null, null, low ? 148 : 172, 12); else stampLabel.At(null, 14, 14); card.Add(stampLabel); stampLabel.See(false); cardBox.RegisterCallback<GeometryChangedEvent>(e => ch = Mathf.Max(60, e.newRect.height));

            hintBox = new VisualElement().Dead().Row().At(s.x, s.y + edge + 50, s.z); hintBox.style.justifyContent = Justify.Center; hint = UI.Over("", 13, UI.Hex(0xF5EDDA), Face.Text, TextAnchor.MiddleCenter); UI.Chip(hint, 9, 3); hintBox.Add(hint); page.Add(hintBox); hintBox.See(!tall && !low);
            banner = null; BuildTags(); Veil(0);
        }
        /// <summary>A station that was empty may have something now: then its name has to be on the strip too.</summary>
        void Relist() { bool missing = false; for (int i = 0; i < tabs.Count && i < stations.Count; i++) if (tabs[i] == null && Any(i)) missing = true; if (missing) BuildCards(); else BuildTags(); }
        void BuildTags()
        {
            if (tagBox == null) return; tagBox.Clear(); tags.Clear(); cardFor = -2; bool small = UI.Small;
            foreach (var it in items) { var t = new Label_ { It = it, P = UI.PriceTag(1, it.U.Coin, false, small ? 14.5f : 17) }; t.P.At(0, 0); t.P.See(false); t.Bar = new VisualElement { pickingMode = PickingMode.Ignore }.At(22, null, 8, 3, null, 3).Bg(UI.Hex(0x23272C, .28f)); t.Fill = new VisualElement { pickingMode = PickingMode.Ignore }.At(0, 0, null, 0).Bg(UI.Pine); t.Bar.Add(t.Fill); t.P.Add(t.Bar); tagBox.Add(t.P); var q = t; t.P.RegisterCallback<GeometryChangedEvent>(e => { q.W = e.newRect.width; q.H = e.newRect.height; }); tags.Add(t); } cardDirty = true;
        }
        static readonly string[] Names = { "Front", "Back", "Engine", "Cab", "Crew", "Town", "Out" };
        void Again() { if (phase != Phase.Off) BuildCards(); }
        void ShowCards(bool on) { shown = on; if (on) BuildCards(); }

        // ---------------------------------------------------------------- dark, and the light from the door
        void Shade(Color c, float k) { veilTint = c; }
        void Veil(float dt)
        {
            if (phase == Phase.Off) veil = Mathf.MoveTowards(veil, 0, dt * 2.6f); else if (swapped && phase != Phase.Out) veil = Mathf.MoveTowards(veil, 0, dt * 4.2f); if (dark == null) return; float v = Mathf.Round(veil * 200) / 200; if (v == veilShown && veilTint == veilWas) return; veilShown = v; veilWas = veilTint; var c = veilTint; c.a = v; dark.style.backgroundColor = c; dark.See(v > .003f); if (v <= .003f && phase == Phase.Off) Wipe();
        }
        void Wipe() { layer?.Clear(); dark = page = null; veilShown = -1; }

        // ---------------------------------------------------------------- words
        string WaitText(Item it)
        {
            var u = it.U; var r = G.R; double p = r.Price(u.Id); if (u.Coin == Coin.Biscuits) { int n = (int)Math.Ceiling(p - r.S.Biscuits); return n <= 0 ? "" : n == 1 ? "One biscuit short. Dig somebody out." : $"{n} biscuits short. Dig somebody out."; } double miss = p - r.S.Pounds; if (miss <= 0) return ""; double w = it.Wait; string sh = UI.Pounds(Math.Max(1, Math.Ceiling(miss))) + " short. "; if (w >= 7200) return sh + "Clear a road, roads pay.";
            return sh + (w < 4 ? "Nearly. Hold on." : w < 90 ? $"About {Math.Max(5, Math.Round(w / 5) * 5):0} s away." : w < 3600 ? $"About {Math.Round(w / 60):0} min away. Less if you plough." : "Go and plough, it is quicker.");
        }
        static string Why(string id) => id switch
        {
            "blade_2" => "Wider cut. More road per push.", "blade_v" => "Throws both ways. Made for deep drifts.", "blower" => "Cuts deep, throws far, leaves no banks.", "rotary" => "Takes any depth there is.", "edge" => "More push, better pay, breaks crust.", "mouldboard" => "Deeper bite, a little wider.", "wing_r" => "Clears a second strip on the right.", "wing_l" => "Clears a second strip on the left.", "carbide" => "Ploughed ice gets a polish, and polish pays.", "flame" => "Melts what is ahead. Hold F, X or the flame button.", "flame_long" => "Reaches further, melts faster.", "probe" => "Hums near buried things.",
            "brine" => "Melts what the blade leaves behind.", "beet" => "Roads and traffic pay more.", "brine_wide" => "Wider stripe behind you.", "grit" => "Traffic pays a third more.", "tow" => "Pulls buried cars out in one go.", "sledge" => "More biscuits from every house.", "ballast" => "More push, steadier, bumps less.", "engine" => "Deep snow slows her down less.", "gearbox" => "Faster, and turns better.", "boost" => "Charge the drift. Hold Space, A or a second finger, let go.", "boost_long" => "Charges sooner, hits harder.", "chains" => "Grip on ice and hills. Turns tighter.", "horn" => "Brings snow off slopes and roofs. H, or B on the pad.",
            "heater" => "Stay out longer.", "rug" => "Heat drains more slowly.", "flask" => "One full warm-up, anywhere. T, or up on the pad.", "lights" => "See further. First passes pay more.", "aerial" => "Marks buried people on the map.", "cat" => "Heat never quite reaches nothing.", "driver_1" or "driver_2" or "driver_3" or "driver_4" => "Drives the round you show them, for ever.", "driver_fast" => "All drivers go faster.", "dispatch" => "Drivers find their own rounds.", "roadfund" => "All traffic pays more.", "market" => "Every cubic metre you move pays.", "teastall" => "A warm place wherever you want one.", "bus" => "Pays for every metre of joined-up road.", "bunting" => "Traffic pays a third more.", "gritbins" => "First passes and traffic pay more.", _ => ""
        };
        string State(Item it, out bool able, out bool coin, bool words = true)
        {
            var r = G.R; var u = it.U; int l = r.Level(u.Id); able = true; coin = false; if (u.Coin == Coin.Spring) { able = false; return "Joined you"; } if (l > 0 && !r.Active(u.Id)) return u.Group == "blade" ? "Swap to this" : "Bolt it on"; if (l < u.Max) { able = r.CanBuy(u.Id); coin = true; return words ? UI.Fmt(r.Price(u.Id)) : ""; } if (u.Group == "blade") { able = false; return "On the front"; } if (Bolts(u)) return "Take it off"; able = false; return it.Kind == Kind.Person ? it.Away ? "Out driving" : "Hired" : u.Max > 1 ? "All of it" : "Done";
        }
        void Note(Item it, string s) { note = s; noteT = 3.2f; cardDirty = true; }
        void Stamped(Item it)
        {
            cardDirty = true; stampT = 1.5f; if (stampLabel != null) stampLabel.text = it.Kind == Kind.Person ? "HIRED" : it.Kind == Kind.Map ? "BUILT" : it.U.Tune ? "FITTED" : "BOLTED ON"; string line = it.U.Id switch { "driver_1" => "Moira has brought her own spade. Drive a round once and it is hers for ever.", "driver_2" => "Desmond asks that the lorry be returned by the date stamped inside.", "driver_3" => "The twins start today. So far one has steered and one has shouted.", "driver_4" => "The Vicar has blessed the gearbox. The gearbox needed it.", _ => null }; if (line == null || page == null) return;
            banner?.RemoveFromHierarchy(); var p = UI.Paper(20, 14); p.style.maxWidth = Mathf.Min(430, UI.W - 40); p.Add(UI.Text("Council of Mithering. Form 2: a person.", 11.5f, UI.InkSoft, Face.Typed, TextAnchor.UpperLeft, true)); p.Add(UI.Text(it.U.Name.Replace("Hire ", ""), 27, UI.Ink, Face.Display, TextAnchor.UpperLeft, true)); p.Add(UI.Text(line, 15, UI.Ink, Face.Typed, TextAnchor.UpperLeft, true).Gap(0, 4)); p.Add(UI.Stamp("HIRED", 26).At(null, 12, 14)); banner = new VisualElement().Dead().At(0, UI.Safe.y + (UI.Portrait ? 214 : UI.Low ? 104 : 158), UI.Portrait ? 0 : UI.Safe.z + 18); banner.style.alignItems = UI.Portrait ? Align.Center : Align.FlexEnd; /* under the notice at the top, and not on their face */ banner.Add(p); page.Add(banner); bannerT = 4.2f;
        }

        // ---------------------------------------------------------------- every frame
        static Vector2 V(float x, float y) => new(x, y);
        void Cards(float dt)
        {
            if (page == null) return; page.style.opacity = shown ? Mathf.Clamp01(1.1f - veil * 1.6f) : 0; if (!shown) return; var r = G.R; double purseNow = Math.Floor(r.S.Pounds); if (purseNow != shownPounds) { if (purseNow < shownPounds) spent = 1; shownPounds = purseNow; pounds.Say(UI.Fmt(shownPounds)); } if (r.S.Biscuits != shownBiscuits) { if (r.S.Biscuits < shownBiscuits) spent = 1; shownBiscuits = r.S.Biscuits; biscuits.Say(UI.Fmt(shownBiscuits)); } if (Math.Abs(r.Income - shownIncome) > .04) { shownIncome = r.Income; income.Say(shownIncome > .04 && !UI.Low ? "+" + UI.FmtRate(shownIncome) + " a second" : ""); }
            if (device != G.Inp.Device) { device = G.Inp.Device; hintT = 9; hint.Say(device == "pad" ? "Stick: walk about, up and down for parts.  A: take it.  X: money back.  B: drive out." : device == "touch" ? "" : "A, D: walk about.  W, S: look at parts.  E: take it.  F: money back.  Esc: drive out."); }
            if (railAt != at) { railAt = at; for (int i = 0; i < tabs.Count; i++) if (tabs[i] != null) { bool on = i == at; tabs[i].Face(on ? UI.Yellow : UI.Green); tabWords[i].style.color = on ? UI.Ink : UI.Cream; } stationName.Say(at >= 0 ? Names[at] : ""); foreach (var d in tabDots) d?.Again(); }
            if (spent > 0) { spent = Mathf.Max(0, spent - dt * 3); purse.style.scale = new Scale(Vector3.one * (1 + (Calm ? 0 : .14f * spent * spent))); }
            noteT -= dt; stampT -= dt; bannerT -= dt; if (noteT <= 0 && note != "") { note = ""; cardDirty = true; } stampLabel.See(stampT > 0); if (stampT > 0) { float q = Mathf.Clamp01((1.5f - stampT) * 7); stampLabel.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.9f, 1, q * q)); stampLabel.style.opacity = Mathf.Min(q, Mathf.Clamp01(stampT * 3)) * .9f; } if (banner != null) { float a = Mathf.Clamp01((4.2f - bannerT) * 6), z = Mathf.Clamp01(bannerT * 3); banner.style.opacity = Mathf.Min(a, z); banner.style.translate = new Translate(0, (1 - a) * -26); if (bannerT <= 0) { banner.RemoveFromHierarchy(); banner = null; } }
            Card(dt); Prices(dt); hintT -= dt; float ho = Mathf.Clamp01(hintT); if (ho != hintO) { hintO = ho; hintBox.style.opacity = ho; }
        }
        /// <summary>The panel rectangle round everything at this station, so that the card can stand beside it and not on it.</summary>
        Rect bounds; bool Ahead(Vector3 local, out Vector2 p) => UI.ToPanel(root.TransformPoint(local), out p);
        void Prices(float dt)
        {
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; bool tall = UI.Portrait; float tan = Mathf.Tan(Cam.fieldOfView * .5f * Mathf.Deg2Rad); var ct = Cam.transform;
            for (int i = 0; i < tags.Count; i++)
            {
                var t = tags[i]; var it = t.It; bool on = it.St == at && glide > .55f; if (on) { float half = it.Kind == Kind.Person ? .72f : it.Reach; var c = it.Home + (it.Kind == Kind.Person ? new Vector3(0, .72f, 0) + it.Out * .3f : it.Kind == Kind.Map ? Vector3.up * it.Reach * .8f : Vector3.zero); on = Ahead(c, out var p); float z = Vector3.Dot(root.TransformPoint(c) - ct.position, ct.forward), rad = half / Mathf.Max(.2f, z * tan) * UI.H * .5f; it.Panel = p; it.PanelR = rad; x0 = Mathf.Min(x0, p.x - rad); x1 = Mathf.Max(x1, p.x + rad); y0 = Mathf.Min(y0, p.y - rad); y1 = Mathf.Max(y1, p.y + rad); float low = it.Kind == Kind.Bolt ? Mathf.Min(rad, it.B.size.y * it.Fit * .5f / Mathf.Max(.2f, z * tan) * UI.H * .5f + 3) : rad * (it.Kind == Kind.Person ? .84f : .75f); t.X = p.x - t.W * .5f; t.Y = p.y + low; }
                if (t.On != on) { t.On = on; t.P.See(on); } if (!on) continue; string s = State(it, out bool can, out bool coin, false); if (coin) { if (t.Was != null) t.Was = null; double pr = G.R.Price(it.U.Id), have = it.U.Coin == Coin.Pounds ? G.R.S.Pounds : G.R.S.Biscuits; t.P.Set(pr, can); float part = can ? -2 : Mathf.Round((float)Math.Min(1, Math.Max(0, have / Math.Max(1, pr))) * 100) / 100; if (part != t.Part) { t.Part = part; t.Bar.See(part >= 0); if (part >= 0) t.Fill.style.width = Length.Percent(part * 100); } } else if (t.Was != s) { t.Was = s; t.Part = -3; t.Bar.See(false); if (it.Away) s = "Out driving"; string q = s switch { "Swap to this" => "Yours", "Bolt it on" => "Off", "On the front" or "Take it off" => "On her", _ => s }; t.P.Say(q, s is "On the front" or "Take it off" or "Hired" or "Done" or "All of it" or "Joined you" or "Out driving" ? UI.Hex(0x9CC08A) : UI.Manila); }
            }
            bounds = x1 > x0 ? Rect.MinMaxRect(x0, y0, x1, y1) : new Rect(UI.W * .5f, UI.H * .5f, 0, 0);
            for (int pass = 0; pass < 3; pass++) for (int i = 0; i < tags.Count; i++) { var a = tags[i]; if (!a.On) continue; for (int k = i + 1; k < tags.Count; k++) { var b = tags[k]; if (!b.On) continue; float ox = Mathf.Min(a.X + a.W, b.X + b.W) - Mathf.Max(a.X, b.X) + 4, oy = Mathf.Min(a.Y + a.H, b.Y + b.H) - Mathf.Max(a.Y, b.Y) + 3; if (ox <= 0 || oy <= 0) continue; if (ox < oy * 1.6f) { float s = a.X < b.X ? -.5f : .5f; a.X += s * ox; b.X -= s * ox; } else { float s = a.Y <= b.Y ? -.5f : .5f; a.Y += s * oy; b.Y -= s * oy; } } }
            for (int i = 0; i < tags.Count; i++) { var a = tags[i]; if (!a.On) continue; float bob = a.It.Soon && a.It.Wait <= 0 && !Calm ? Mathf.Sin(clock * 3 + i) * 1.6f : 0; a.X = Mathf.Clamp(a.X, UI.Safe.x + 6, UI.W - UI.Safe.z - a.W - 6); a.Y = Mathf.Clamp(a.Y, UI.Safe.y + 62, UI.H - UI.Safe.w - a.H - (tall ? 66 : flat ? ch + 22 : 10)); bool held_ = i == focus && a.It == items[focus]; a.P.style.scale = new Scale(Vector3.one * (1 + .12f * a.It.Lift * (held_ ? 1 : 0) + (a.It.Can && !Calm ? .025f * Mathf.Sin(clock * 3.4f + i) : 0))); a.P.style.translate = new Translate(a.X, a.Y + bob); a.P.style.opacity = Mathf.Clamp01((glide - .55f) * 4) * (a.It.Flying ? 0 : 1); }
        }
        void Card(float dt)
        {
            var it = focus >= 0 && focus < items.Count ? items[focus] : null; bool on = it != null && it.St == at && glide > .4f; cardK = Mathf.MoveTowards(cardK, on ? 1 : 0, dt * 7); cardBox.See(cardK > .01f); cString.See(cardK > .01f && !UI.Portrait); if (it == null) return; if (soonAt > .39f) cardDirty = true;
            if (cardFor != focus || cardDirty)
            {
                bool fresh = cardFor != focus; cardFor = focus; cardDirty = false; var u = it.U; if (fresh) { bool other = cardOf != u.Id; cardOf = u.Id; if (other) { stampT = 0; if (note != "") { note = ""; noteT = 0; } cardK = Mathf.Min(cardK, .35f); } /* the wall is hung afresh after every sale: that is not another card */ cName.Say(u.Name); cBlurb.Say(u.Blurb); string why = Why(u.Id); cWhy.Say(why); cWhy.See(why != ""); } string s = State(it, out bool can, out bool coin); cGo.Say(s); cGoIcon.See(coin); if (coin && fresh) { cGoIcon.RemoveFromHierarchy(); cGoIcon = UI.Icon(UI.CoinIcon(u.Coin), 19, UI.Ink).Gap(0, 0, 6); cBuy.Insert(2, cGoIcon); } cVerb.See(coin); if (coin) cVerb.Say(it.Kind == Kind.Person ? "Hire" : it.Kind == Kind.Map ? "Pay" : "Fit"); cVerb.style.color = can ? UI.Ink : UI.Hex(0x7A2F1E); cBuy.Able = can; cBuy.Face(can ? coin ? UI.Amber : UI.Cream : UI.Hex(coin ? 0xB98A66 : 0xA9B89Cu)); cGo.style.color = can ? UI.Ink : coin ? UI.Hex(0x7A2F1E) : UI.Ink; Tell(u); for (int i = 0; i < 2; i++) { bool g = i < gainN; gainRow[i].See(g); if (!g) continue; gWhat[i].Say(gains[i].What); bool two = gains[i].Was != null; gWas[i].See(two); gArrow[i].See(two); if (two) gWas[i].Say(gains[i].Was); gNow[i].Say(gains[i].Now); gNow[i].style.marginLeft = two ? 0 : 9; } cBack.See(G.R.CanRefund(u.Id)); string w = note != "" ? note : coin && !can ? WaitText(it) : ""; cNote.Say(w); cNote.See(w != ""); int n = u.Max, l = G.R.Level(u.Id); if (n != pipsOf || l != pipsN) { pipsOf = n; pipsN = l; cPips.Again(); } cPips.See(n > 1);
            }
            // where: beside the board on the truck's side; at the bottom when there is no room, or upright
            float room = 14; Vector2 want; var s_ = UI.Safe; float top = s_.y + 62, bottom = UI.H - s_.w - (UI.Portrait ? 74 : 14); if (UI.Portrait) want = V((UI.W - cw) * .5f, bottom - ch + 4); else
            {
                float under = bounds.yMax + 40; if (flat) want = V(Mathf.Clamp(bounds.center.x - cw * .5f, s_.x + (UI.Talking ? UI.Low ? 318 : 464 : 18), UI.W - s_.z - cw - 18), Mathf.Max(Mathf.Min(under + 6, bottom - ch), bottom - ch - 40)); else if (under + ch < bottom) want = V(Mathf.Clamp(bounds.center.x - cw * .5f, s_.x + 14, UI.W - s_.z - cw - 14), under); // below its board, on the floor where there is nothing to hide
                else { bool right = UI.W - bounds.xMax >= bounds.xMin; float x = right ? UI.Low ? UI.W - s_.z - cw - 14 : Mathf.Max(bounds.xMax + room, UI.W * .60f) : UI.Low ? s_.x + 14 : Mathf.Min(bounds.xMin - room - cw, UI.W * .40f - cw); x = Mathf.Clamp(x, s_.x + 14, UI.W - s_.z - cw - 14); want = V(x, Mathf.Clamp(it.Panel.y - ch * .42f, top, Mathf.Max(top, bottom - ch - 8))); }
            }
            cardAt = cardK < .4f || (cardAt - want).sqrMagnitude > 90000 ? want : Vector2.Lerp(cardAt, want, 1 - Mathf.Exp(-14 * dt)); float e = 1 - (1 - cardK) * (1 - cardK), nod = refuse > 0 && !Calm ? Mathf.Sin(refuse * 44) * refuse * 5 : 0; cardBox.style.translate = new Translate(cardAt.x + nod, cardAt.y + (1 - e) * 18); cardBox.style.opacity = e; cardBox.style.rotate = new Rotate(Calm || UI.Portrait ? 0 : Mathf.Sin(clock * .8f) * .35f);
            bool left = cardAt.x + cw * .5f > it.Panel.x; var hole = flat ? V(Mathf.Clamp(it.Panel.x, cardAt.x + 40, cardAt.x + cw - 40), cardAt.y + 5) : V(cardAt.x + 13, cardAt.y + Mathf.Min(24, ch * .5f)); if ((hole - stringFrom).sqrMagnitude + (it.Panel - stringTo).sqrMagnitude > .3f) { stringFrom = hole; stringTo = flat ? it.Panel + V(0, it.PanelR * .3f) : it.Panel + V(left ? it.PanelR * .5f : -it.PanelR * .5f, -it.PanelR * .2f); cString.Again(); } cString.style.opacity = e * Mathf.Clamp01((glide - .7f) * 5);
        }
        // what it does, before and after
        readonly VisualElement[] gainRow = new VisualElement[2]; readonly Label[] gWhat = new Label[2], gWas = new Label[2], gNow = new Label[2]; readonly Pic[] gArrow = new Pic[2]; bool flat; float hintT, hintO = -1, spent; string cardOf;
        static VisualElement Row(bool low, out Label what, out Label was, out Pic arrow, out Label now)
        {
            float z = low ? 13 : 15; var e = new VisualElement().Dead().Row(); e.style.flexWrap = Wrap.Wrap; what = UI.Text("", z - 1, UI.Hex(0x3A352C), Face.Text); was = UI.Text("", z, UI.Hex(0x4A4438), Face.Sign).Gap(9); arrow = new Pic((p, w, h) => { var c = UI.Hex(0x1D4A39); Draw.Line(p, c, 2.2f, V(2, h * .5f), V(w - 3, h * .5f)); Draw.Lines(p, c, 2.2f, V(w - 7.5f, h * .5f - 4.5f), V(w - 2.5f, h * .5f), V(w - 7.5f, h * .5f + 4.5f)); }, 22, 14).Gap(7, 0, 7); now = UI.Text("", z + 1.5f, UI.Hex(0x1D4A39), Face.Sign).Gap(0); e.Add(what); e.Add(was); e.Add(arrow); e.Add(now); now.style.marginLeft = 0; return e;
        }
        void String(Painter2D p, float w, float h) { if (stringFrom == default) return; var a = stringFrom; var b = stringTo; var m = (a + b) * .5f + V(0, 12 + Mathf.Abs(a.x - b.x) * .1f); Draw.Curve(p, new Color(.05f, .04f, .03f, .5f), 3.6f, a + V(1, 2), m + V(1, 2), m + V(1, 2), b + V(1, 2)); Draw.Curve(p, UI.Hex(0xE8D9B5), 2, a, m, m, b); Draw.Dot(p, UI.Hex(0xE8D9B5), b, 3.2f); }
        void Pips(Painter2D p, float w, float h) { int n = Mathf.Max(1, pipsOf); float r = Mathf.Min(6.5f, w / n * .4f); for (int i = 0; i < n; i++) { var c = V(r + 1 + i * r * 2.7f, h * .5f); if (i < pipsN) { Draw.Dot(p, UI.Green, c, r); Draw.Line(p, UI.Cream, 1.5f, c - V(r * .5f, r * .3f), c + V(r * .5f, r * .3f)); } else Draw.Ring(p, UI.Hex(0x23272C, .55f), c, r - .8f, 1.6f); } }
        void Dots(Painter2D p, float w, float h) { int n = Names.Length; for (int i = 0; i < n; i++) { var c = V(w * .5f + (i - (n - 1) * .5f) * 15, h * .5f); bool good = i < stations.Count && stations[i].N > 0; if (i == at) Draw.Dot(p, UI.Cream, c, 4.6f); else if (good) Draw.Dot(p, UI.Yellow, c, 4); else Draw.Dot(p, UI.Hex(0xF5EDDA, .4f), c, 2.8f); } }
        static bool OverCards(Vector2 p) => G.Inp.UIHit != null ? G.Inp.UIHit(p) : G.Inp.OverUI;
    }
}
