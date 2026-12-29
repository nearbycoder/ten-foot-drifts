using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>What people say, what just happened, and money on its way to the purse.</summary>
    public partial class UI
    {
        // ------------------------------------------------------------------ the radio
        sealed class Line_ { public string Who, Text; public float For; }
        readonly Queue<Line_> queue = new(); static readonly List<(string who, string text)> log = new(); Line_ now; float lineT, typed, shutT; int shownChars = -1; Btn radio; Label radioWho, radioText; Pic dial; float dialAt = .3f, dialGoal = .3f, dialGlow, dialTick; VisualElement radioBox; Plate toast; Label toastText; readonly Queue<string> toasts = new(); float toastT = -1, toastHold; string lastToast = ""; float lastToastAt = -99;
        /// <summary>Everything said so far, newest last.</summary>
        public static IReadOnlyList<(string who, string text)> Log => log;

        /// <summary>Somebody says something on the radio or in the street. Queued; a tap skips it. seconds 0: as long as it takes to read.</summary>
        public void Say(string who, string text, float seconds = 0)
        {
            if (string.IsNullOrEmpty(text)) return; who = string.IsNullOrEmpty(who) ? "Radio Mither" : who; if (now != null && now.Text == text || log.Count > 0 && log[log.Count - 1].text == text && now == null && Time.unscaledTime - shutT < 2) return; foreach (var q in queue) if (q.Text == text) return; log.Add((who, text)); if (log.Count > 80) log.RemoveAt(0); if (!G.Set.Subtitles) return; while (queue.Count > 5) queue.Dequeue(); queue.Enqueue(new Line_ { Who = who, Text = text, For = seconds });
        }
        /// <summary>A short notice on a sign at the top.</summary>
        public void Toast(string text) { if (string.IsNullOrEmpty(text) || text == lastToast && Time.unscaledTime - lastToastAt < 3) return; lastToast = text; lastToastAt = Time.unscaledTime; if (toasts.Count < 4) toasts.Enqueue(text); }

        void BuildRadio()
        {
            var l = Kids(layers["top"]); float x = Safe.x + (Small ? 10 : 18), xr = Safe.z + (Small ? 10 : 18), yb = Safe.w + (Small ? 10 : 18); radioBox = new VisualElement().Dead(); radioIn = (Mode)(-1); l.Add(radioBox);
            radio = new Btn(Skip, Tone.Quiet) { Hush = 1 }; radio.Back.See(false); radio.style.flexDirection = FlexDirection.Row; radio.style.alignItems = Align.FlexEnd; radioBox.Add(radio); float s = Small ? 54 : 72; dial = new Pic(DrawSet, s, s * .78f); dial.style.flexShrink = 0; radio.Add(dial);
            var talk = Dark(13, 9).Grow(); talk.style.marginLeft = -4; talk.style.marginBottom = 3; radioWho = Text("", Small ? 12 : 13.5f, Glow, Face.Sign); radioText = Text("", Small ? 13 : 14.5f, Cream, Face.Typed, TextAnchor.UpperLeft, true); radioText.enableRichText = true; radioText.style.marginTop = 3; talk.With(radioWho, radioText); radio.Add(talk); radio.See(false); shownChars = -1; if (now != null) { radio.See(true); radioWho.Say(now.Who); }
            var tb = toastBox = new VisualElement().Dead().At(x, 0, xr); tb.style.alignItems = Align.Center; toast = Sign(Cream, Ink, 18, 9, .8f); toast.style.maxWidth = Mathf.Min(W - x - xr, 560); toastText = Text("", Small ? 14 : 16, Ink, Face.Bold, TextAnchor.MiddleCenter, true); toast.Add(toastText); toast.See(toastT >= 0); tb.Add(toast); l.Add(tb); PlaceRadio(); l.Add(popLayer = new VisualElement().Fill().Dead()); RebuildPops();
        }
        VisualElement toastBox; Mode radioIn = (Mode)(-1); bool radioTouch;
        /// <summary>Lower left while driving. In the depot that is where the stations are, so it stands between the purse and the way out. A thumb goes straight through it.</summary>
        void PlaceRadio()
        {
            var m = G.Boot.Mode; bool dep = m == Mode.Depot; radioIn = m; radioTouch = G.Inp.Touch; float x = Safe.x + (Small ? 10 : 18), xr = Safe.z + (Small ? 10 : 18), yb = Safe.w + (Small ? 10 : 18); var q = radioBox.style; q.left = x; q.right = q.top = q.bottom = q.width = StyleKeyword.Auto;
            if (dep) { q.top = Safe.y + (Portrait ? 70 : 10); if (Portrait) q.right = xr; else { float a = Safe.x + (Low ? 318 : 336), b = W - Safe.z - (Low ? 160 : 176); float w = Mathf.Min(Low ? 440 : 520, b - a); q.left = (a + b - w) / 2; q.width = w; } }
            else if (Portrait) { q.right = xr; q.bottom = yb + (G.Inp.Touch ? 262 : 146); } else { q.bottom = yb; q.width = Low ? Mathf.Min(300, (W - 240) / 2 - x - 4) : Mathf.Min(430, (W - 300) / 2 - x - 14); }
            toastBox.style.top = Safe.y + (dep ? Portrait ? 160 : 112 : Portrait ? 244 : Low ? 58 : 76); radio.pickingMode = m == Mode.Play && G.Inp.Touch ? PickingMode.Ignore : PickingMode.Position;
        }
        /// <summary>A little set with a glowing dial. The needle moves when somebody else comes on.</summary>
        void DrawSet(Painter2D p, float w, float h)
        {
            float u = h / 56; Draw.Line(p, Hex(0x9AA0A3), 2 * u, new(w * .78f, 9 * u), new(w * .94f, -20 * u)); Draw.Dot(p, Hex(0xC9CDCE), new(w * .94f, -20 * u), 2.4f * u); Draw.Box(p, Hex(0x05080C, .35f), 0, 10 * u, w, h - 7 * u, 8 * u); Draw.Box(p, Hex(0x5A2C24), 0, 7 * u, w, h - 8 * u, 8 * u); Draw.Box(p, Hex(0x8A4433), 0, 7 * u, w, h - 11 * u, 8 * u); Draw.Box(p, Cream, 4 * u, 11 * u, w - 8 * u, h - 19 * u, 5 * u);
            float gx = 8 * u, gy = 15 * u, gw = w - 16 * u, gh = 13 * u; Draw.Box(p, Color.Lerp(Hex(0x4A3A22), Hex(0xFFB84A), .35f + .65f * dialGlow), gx, gy, gw, gh, 2.5f * u); for (int i = 1; i < 12; i++) Draw.Line(p, Hex(0x3A2512, .8f), 1 * u, new(gx + gw * i / 12, gy + gh - 1.5f * u), new(gx + gw * i / 12, gy + gh - (i % 3 == 0 ? 7 : 4) * u)); Draw.Line(p, Red, 1.8f * u, new(gx + gw * dialAt, gy + 1.5f * u), new(gx + gw * dialAt, gy + gh - 1.5f * u));
            for (int i = 0; i < 4; i++) Draw.Line(p, Hex(0x6B5A44), 1.6f * u, new(9 * u, (33 + i * 3.6f) * u), new(w * .56f, (33 + i * 3.6f) * u)); Draw.Dot(p, Hex(0x5A2C24), new(w * .70f, 38 * u), 5 * u); Draw.Dot(p, Hex(0x8A4433), new(w * .70f, 37.4f * u), 4 * u); Draw.Dot(p, Hex(0x5A2C24), new(w * .86f, 38 * u), 5 * u); Draw.Dot(p, Hex(0x8A4433), new(w * .86f, 37.4f * u), 4 * u);
        }
        void Skip() { if (now == null) return; if (typed < now.Text.Length) typed = now.Text.Length; else { lineT = 999; } }
        void StepRadio(float dt)
        {
            if (radioIn != G.Boot.Mode || radioTouch != G.Inp.Touch) PlaceRadio(); StepToast(dt); bool wait = G.Boot.Mode is Mode.Menu or Mode.Map or Mode.Title; radioBox.See(!wait); if (wait) return; SeatRadio(); if (now == null)
            {
                if (queue.Count == 0) { if (radio.Seen()) { shutT += dt; if (shutT > 0) radio.See(false); } return; }
                now = queue.Dequeue(); lineT = typed = 0; shownChars = -1; radio.See(true); radioWho.Say(now.Who); dialGoal = .12f + .76f * Noise.Hash(now.Who.Length * 7 + now.Who[0], now.Who[now.Who.Length - 1]);
            }
            float speed = G.Set.ReducedMotion ? 9999 : 46; int n = now.Text.Length; if (typed < n) { typed = Mathf.Min(n, typed + dt * speed); int c = (int)typed; if (c / 2 != shownChars / 2 || c == n) { shownChars = c; radioText.text = c >= n ? now.Text : now.Text.Substring(0, c) + "<alpha=#00>" + now.Text.Substring(c); } } else lineT += dt;
            float a = Mathf.Min(1, dialAt == dialGoal ? 1 : dt * 5); dialAt = Mathf.Lerp(dialAt, dialGoal, a); dialTick -= dt; if (dialTick <= 0) { dialTick = .09f; dialGlow = typed < n && !G.Set.ReducedMotion ? .72f + .28f * UnityEngine.Random.value : .85f; dial.Again(); }
            float stay = now.For > 0 ? Mathf.Max(1.2f, now.For - n / 46f) : 1.5f + n * .034f; if (queue.Count > 2) stay *= .7f; if (lineT > stay) { now = null; shutT = -.12f; }
        }
        /// <summary>Somebody is on the air. In the depot, upright, the card is at the bottom: then the set stands at the top.</summary>
        public static bool Talking => G.UI && G.UI.now != null; bool radioUp; VisualElement radioSeat;
        void SeatRadio() { bool up = Portrait && G.Boot.Mode == Mode.Depot; if (up == radioUp && radioSeat == radioBox) return; bool was = radioUp && radioSeat == radioBox; radioUp = up; radioSeat = radioBox; if (up) { radioBox.style.bottom = StyleKeyword.Auto; radioBox.style.top = Safe.y + 66; } else if (was) { radioBox.style.top = StyleKeyword.Auto; radioBox.style.bottom = Safe.w + 10 + (G.Inp.Touch ? 268 : 132); } }
        void StepToast(float dt)
        {
            bool aside = G.Boot.Mode is Mode.Menu or Mode.Map or Mode.Title; toast.See(toastT >= 0 && !aside); if (aside) return; if (toastT < 0) { if (toastHold > 0) { toastHold -= dt; return; } if (toasts.Count == 0 || G.Boot.Mode is Mode.Menu or Mode.Map or Mode.Title || G.Acts && (G.Acts.Cinematic || G.Acts.SignUp)) return; toastText.Say(toasts.Dequeue()); toastT = 0; toast.See(true); }
            toastT += dt; float stay = 1.6f + toastText.text.Length * .045f, i = Mathf.Clamp01(toastT / .28f), o = Mathf.Clamp01((toastT - stay) / .25f); float y = (1 - (1 - i) * (1 - i)) - 1; toast.style.translate = new Translate(0, G.Set.ReducedMotion ? 0 : y * 30 - o * 14); toast.style.opacity = i * (1 - o); if (o >= 1) { toastT = -1; toast.See(false); }
        }

        // ------------------------------------------------------------------ money on its way
        sealed class Bit { public Label L; public Vector3 At; public double V; public float T, Life, Size; public Color C; public bool On, Fly, Bis; public Vector2 From; public string Text; }
        readonly List<Bit> bits = new(); VisualElement popLayer; double lastTotal = -1, tally; float tallyQuiet, tallyT, tallySaid; Label tallyLabel; double tallyShown = -1;
        void BuildPops() { }
        void RebuildPops() { foreach (var b in bits) { b.L = null; b.On = false; } tallyLabel = Over("", Small ? 17 : 20, Yellow, Face.Sign, TextAnchor.MiddleLeft); tallyLabel.At(0, 0); tallyLabel.See(false); popLayer.Add(tallyLabel); tallyShown = -1; }
        /// <summary>Words that jump up at a place in the world. Money flies to the purse, biscuits to the tin; money close together adds up.</summary>
        public void Pop(Vector3 at, string text, Color c, float size = 1)
        {
            if (!up || string.IsNullOrEmpty(text) || popLayer == null) return; Bit b = null; foreach (var q in bits) if (!q.On) { b = q; break; } if (b == null) { if (bits.Count >= 18) { b = bits[0]; foreach (var q in bits) if (q.T > b.T) b = q; } else bits.Add(b = new Bit()); }
            if (b.L == null) { b.L = Over("", 20, c, Face.Sign, TextAnchor.MiddleCenter).At(0, 0); popLayer.Add(b.L); } b.On = true; b.T = 0; b.At = at; b.C = c; b.Size = size; b.Text = text; b.Bis = text.Contains("biscuit"); b.Fly = b.Bis || text.StartsWith("+\u00A3"); b.Life = b.Fly ? .75f : 1.2f + text.Length * .03f; b.L.Say(text); b.L.style.color = c; b.L.style.fontSize = (Small ? 17 : 21) * size * TextScale; b.L.See(true); b.L.style.opacity = 1; b.From = Vector2.zero; b.L.style.translate = new Translate(-900, 0);
        }
        /// <summary>The same for an amount.</summary>
        public void Earn(Vector3 at, double pounds, float size = 1) => Pop(at, "+" + Pounds(pounds), Yellow, size);
        void StepPops(float dt)
        {
            bool calm = G.Set.ReducedMotion; Vector2 purseAt = new(moneySign.worldBound.xMin + 60, moneySign.worldBound.center.y), tinAt = tin.worldBound.center; if (float.IsNaN(purseAt.x)) purseAt = new Vector2(80, 40);
            foreach (var b in bits)
            {
                if (!b.On || b.L == null) continue; b.T += dt; float k = b.T / b.Life; if (k < 1) { bool ok = ToPanel(b.At + Vector3.up * (calm ? 0 : 1.6f * (1 - (1 - k) * (1 - k))), out var s); if (!ok) { s = new Vector2(W / 2, H * .4f); } s.x = Mathf.Clamp(s.x, 60, W - 60); s.y = Mathf.Clamp(s.y, 60, H - 60); b.From = s; float z = calm ? 1 : k < .18f ? Mathf.Lerp(.3f, 1.22f, k / .18f) : Mathf.Lerp(1.22f, 1, Mathf.Clamp01((k - .18f) / .15f)); Put(b.L, s, z); if (!b.Fly) b.L.style.opacity = Mathf.Clamp01((1 - k) * 4); }
                else if (b.Fly && !calm) { float f = (b.T - b.Life) / .5f; if (f >= 1) { b.On = false; b.L.See(false); if (b.Bis) { tinKick = 1; G.Snd.Play("biscuit", .5f); } else { moneyKick = 1; G.Snd.Play("coin", .3f); } continue; } float e = f * f * (3 - 2 * f); var to = b.Bis ? tinAt : purseAt; var mid = Vector2.Lerp(b.From, to, .5f) + new Vector2(0, -70); var p = Vector2.Lerp(Vector2.Lerp(b.From, mid, e), Vector2.Lerp(mid, to, e), e); Put(b.L, p, Mathf.Lerp(1, .55f, e)); b.L.style.opacity = 1 - .5f * f * f; }
                else { b.On = false; b.L.See(false); }
            }
            Tally(dt);
        }
        static void Put(Label l, Vector2 at, float scale) { float w = l.resolvedStyle.width, h = l.resolvedStyle.height; if (float.IsNaN(w)) w = h = 0; l.style.translate = new Translate(at.x - w / 2, at.y - h / 2); l.style.scale = new Scale(new Vector3(scale, scale, 1)); }
        /// <summary>What the blade is earning, counted up beside the truck and sent home when you stop for breath.</summary>
        void Tally(float dt)
        {
            var S = G.R.S; if (lastTotal < 0) lastTotal = S.TotalPounds; double d = S.TotalPounds - lastTotal - G.R.Income * dt * 1.02; lastTotal = S.TotalPounds; if (G.Boot.Mode != Mode.Play) { tally = 0; tallyLabel.See(false); return; } double one = Math.Max(.02, G.R.S.TotalPounds * 1e-6); if (d > one * dt) { tally += d; tallyQuiet = 0; } else tallyQuiet += dt;
            if (tally < 1) { tallyLabel.See(false); if (tallyQuiet > 2) tally = 0; tallyT = 0; return; } tallyT += dt; if (!ToPanel(G.At(G.Truck.Pos, 2.8f), out var s)) return; double sh = Math.Floor(tally); if (sh != tallyShown && Time.unscaledTime - tallySaid > .06f) { tallyShown = sh; tallySaid = Time.unscaledTime; tallyLabel.Say("+" + Pounds(tally)); } tallyLabel.See(true); float grow = 1 + Mathf.Min(.5f, tallyT * .04f); s += new Vector2(Portrait ? 62 : 92, -34); s.x = Mathf.Min(s.x, W - 110); Put2(tallyLabel, s, grow * (tallyQuiet > .1f ? 1 : 1 + .03f * Mathf.Sin(Time.unscaledTime * 22)));
            if (tallyQuiet > .55f || tallyT > 7) { var v = tally; tally = 0; tallyT = 0; tallyLabel.See(false); var c = G.Eye.Cam; Pop(c ? c.ViewportToWorldPoint(new Vector3(s.x / W, 1 - s.y / H, 12)) : G.At(G.Truck.Pos, 3), "+" + Pounds(v), Yellow, .95f * grow); foreach (var b in bits) if (b.On && b.T == 0) b.T = b.Life * .7f; }
        }
        static void Put2(Label l, Vector2 at, float scale) { l.style.transformOrigin = new TransformOrigin(0, Length.Percent(50)); l.style.translate = new Translate(at.x, at.y); l.style.scale = new Scale(new Vector3(scale, scale, 1)); }

        // ------------------------------------------------------------------ what the rules say
        void Hear(GameEvent e)
        {
            switch (e.Kind)
            {
                case Ev.Radio: Say(e.Who, e.Text); break; case Ev.ActStart: toastHold = 5.5f; break; case Ev.Toast: Toast(e.Text); break; case Ev.Milestone: Toast(e.Text); break;
                case Ev.SegmentOpen: Learn("road"); if (e.A == segId) segFlash = 1; else if (segHide > 1) { segId = e.A; siteId = -1; segFlash = 1; segShown = .9f; } segName.Say((e.A >= 0 && e.A < G.C.Segments.Length && !string.IsNullOrEmpty(G.C.Segments[e.A].Name) ? G.C.Segments[e.A].Name : "The road") + " is open"); moneyWait = 1.1f; break;
                case Ev.SiteOpen: if (e.A == siteId) segFlash = 1; break;
                case Ev.RegionReady: Toast(G.C.Regions[e.A].Name + " is ready for spring. It is on the map."); break;
                case Ev.HeatLow: Toast(G.R.T.Flask && G.R.S.FlaskFull ? "The stove is nearly out. There is tea in the flask." : "The stove is nearly out. Somewhere warm, soon."); break;
                case Ev.IcedOver: Toast("The cab has iced over. Somebody is coming with a flask."); break; case Ev.Towed: Toast("Towed in. Nothing lost but dignity."); break;
                case Ev.DriverHired: Toast(DriverName(e.A) + " has joined. Teach them a round from the crew page."); break; case Ev.DriverRoute: Toast(DriverName(e.A) + " knows the round by heart."); break;
                case Ev.ThawDone: Toast(G.C.Regions[e.A].Name + ": spring. For good."); break;
                case Ev.BusRound: if (e.V > 0) Toast("The 42 got all the way round. " + Pounds(e.V) + "."); break;
            }
        }
        static string DriverName(int i) => i >= 0 && i < G.R.S.Drivers.Count ? G.R.S.Drivers[i].Name : "Somebody";
    }
}
