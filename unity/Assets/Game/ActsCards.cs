using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>The flat things that belong to scenes: enamel signs coming up out of the snow, the button to hold at the machine, credits as road signs, and curtains.</summary>
    public partial class Acts
    {
        VisualElement layer, curtain; float layerW = 1280, layerH = 720;
        VisualElement Layer
        {
            get
            {
                layerW = Mathf.Max(200, UI.W); layerH = Mathf.Max(200, UI.H); if (layer != null && layer.panel != null) return layer; var over = G.UI ? UI.Layer("screen") : null; var root = over?.parent; if (root == null) return null;
                layer = new VisualElement { name = "acts" }.Fill().Dead(); layer.style.overflow = Overflow.Hidden; root.Insert(root.IndexOf(over), layer); curtain = new VisualElement().Fill().Dead().Bg(new Color(.02f, .03f, .05f)); curtain.style.opacity = 0; curtain.See(false); layer.Add(curtain); board = null; prompt = null; posts.Clear(); return layer;
            }
        }

        // ---------------------------------------------------------------- the county sign
        sealed class Board_ { public VisualElement Box; public VisualElement Up; public float T, For, H; }
        readonly Queue<(string, string, float, bool)> signs = new(); Board_ board; /// <summary>A sign is standing there: nothing else should be written over it.</summary>
        public bool SignUp => board != null || signs.Count > 0;
        /// <summary>An enamel county sign comes up out of the snow, stands there, and goes back down.</summary>
        public void Sign(string name, string sub, float seconds, bool big) { if (signs.Count < 3) signs.Enqueue((name, sub, seconds, big)); if (board != null) board.For = Mathf.Min(board.For, board.T + .4f); }
        void Board()
        {
            Posts(); if (board == null) { if (signs.Count > 0 && Layer != null) Raise(signs.Dequeue()); return; }
            var b = board; b.T += Dt; float up = Mathf.Clamp01(b.T / .9f), down = Mathf.Clamp01((b.T - b.For) / .55f); up = 1 - Mathf.Pow(1 - up, 3) * (1 + 1.6f * up); float y = Mathf.Clamp01(1 - up + down * down); if (up > 1) y = 1 - up; if (Calm || !Cinematic) { y = 0; b.Box.style.opacity = Mathf.Clamp01(Mathf.Min(b.T / .4f, 1 - down)); }
            b.Up.style.translate = new Translate(0, y * (b.H + 24)); if (down >= 1) { b.Box.RemoveFromHierarchy(); board = null; }
        }
        void Raise((string name, string sub, float seconds, bool big) s)
        {
            var root = Layer; bool spring = Scene.StartsWith("thaw") || region >= 0 && G.R.S.Thawed[region] && !snowing; float k = Mathf.Clamp(Mathf.Min(layerW / 760f, layerH / 620f), .46f, 1.15f) * (Cinematic ? 1 : .68f), size = (s.big ? 44 : 30) * k, h = (s.big ? 150 : 118) * k; var box = new VisualElement().Dead(); box.style.position = Position.Absolute; box.style.left = box.style.right = 0; box.style.top = Length.Percent(layerH > layerW ? 17 : Cinematic ? 12 : 9.5f); box.style.alignItems = Align.Center; box.style.overflow = Overflow.Hidden; box.style.height = h + 26 * k;
            var up = new VisualElement().Dead(); up.style.alignItems = Align.Center; up.style.height = h + 26 * k; float pw = 7 * k;
            var legs = new Pic((p, w, q) => { Draw.Box(p, UI.Hex(0x6E757B), w * .22f, q * .3f, pw, q); Draw.Box(p, UI.Hex(0x9BA3A9), w * .22f, q * .3f, pw * .35f, q); Draw.Box(p, UI.Hex(0x6E757B), w * .78f - pw, q * .3f, pw, q); Draw.Box(p, UI.Hex(0x9BA3A9), w * .78f - pw, q * .3f, pw * .35f, q); }).Fill(); if (Cinematic) up.Add(legs);
            var plate = UI.Sign(UI.Green, UI.Cream, 34 * k, 13 * k, spring ? 0 : 1.15f); plate.style.alignItems = Align.Center; plate.style.marginTop = 12 * k; plate.style.maxWidth = layerW - 20; plate.Add(UI.Text(s.name, size, UI.Cream, Face.Sign, TextAnchor.MiddleCenter)); if (!string.IsNullOrEmpty(s.sub)) { var l = UI.Text(s.sub, size * .4f, UI.Yellow, Face.Text, TextAnchor.MiddleCenter, true); l.style.maxWidth = layerW - 60; plate.Add(l); } up.Add(plate); box.Add(up);
            var drift = new Pic((p, w, q) => Drift(p, w, q, spring)).Dead(); drift.style.position = Position.Absolute; drift.style.bottom = 0; drift.style.height = 34 * k; drift.style.width = Mathf.Min(layerW * .92f, 620 * k); if (Cinematic) box.Add(drift); root.Add(box); up.style.translate = new Translate(0, Cinematic ? h + 50 : 0); if (!Cinematic) box.style.opacity = 0; board = new Board_ { Box = box, Up = up, For = s.seconds, H = h };
        }
        static void Drift(Painter2D p, float w, float h, bool grass)
        {
            for (int k = 0; k < 2; k++) { p.fillColor = grass ? k == 0 ? UI.Hex(0x4C7432) : UI.Hex(0x6E9C46) : k == 0 ? UI.Hex(0xC4D4EA) : UI.Hex(0xF4F8FE); p.BeginPath(); p.MoveTo(new Vector2(0, h)); const int n = 22; for (int i = 0; i <= n; i++) { float u = i / (float)n, e = Mathf.Sin(u * Mathf.PI); p.LineTo(new Vector2(u * w, h - h * Mathf.Pow(e, .7f) * (.62f + .3f * Mathf.Sin(u * 9 + k * 1.7f) * e + (k == 0 ? .14f : 0)) + k * h * .1f)); } p.LineTo(new Vector2(w, h)); p.ClosePath(); p.Fill(); }
        }

        // ---------------------------------------------------------------- hold this
        VisualElement prompt; Label promptText; Pic promptRing; float promptAt;
        void Prompt(string text, float amount, bool on)
        {
            if (Layer == null) return; if (prompt == null)
            {
                if (!on) return; prompt = new VisualElement().Dead(); prompt.style.position = Position.Absolute; prompt.style.left = prompt.style.right = 0; prompt.style.bottom = Length.Percent(11); prompt.style.alignItems = Align.Center; var plate = UI.Sign(UI.Cream, UI.Ink, 18, 10).Row(); promptRing = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Draw.Ring(p, UI.Hex(0x23272C, .22f), m, h * .36f, h * .16f); if (promptAt > .005f) Draw.Ring(p, UI.Red, m, h * .36f, h * .16f, -90, -90 + 360 * promptAt); }, 38, 38); promptText = UI.Text(text, 22, UI.Ink, Face.Sign); promptText.style.marginLeft = 10; plate.Add(promptRing); plate.Add(promptText); prompt.Add(plate); layer.Add(prompt);
            }
            prompt.See(on); if (!on) return; promptText.Say(text); if (Mathf.Abs(amount - promptAt) > .004f || amount == 0 && promptAt != 0) { promptAt = amount; promptRing.Again(); }
        }

        // ---------------------------------------------------------------- credits, as things at the side of the road
        sealed class Post { public VisualElement Box; public Vector3 At; public bool On; public float W = 200, H = 90, Fade, Dim; }
        readonly List<Post> posts = new();
        void Plant(Vector3 at, string small, string large, bool region)
        {
            if (Layer == null) return; Post p = null; foreach (var q in posts) if (!q.On) p = q; if (p == null) { p = new Post(); posts.Add(p); } p.Box?.RemoveFromHierarchy();
            p.At = at; p.On = true; p.Fade = p.Dim = 0; p.Box = new VisualElement().Dead(); p.Box.style.position = Position.Absolute; p.Box.style.left = p.Box.style.top = 0; p.Box.style.alignItems = Align.Center; p.Box.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100)); float lying = G.R.S.Thawed[(int)G.C.RegionOf(at.x, at.z)] ? 0 : 1; var plate = region ? UI.Sign(UI.Cream, UI.Ink, 26, 13, lying) : UI.Sign(UI.Green, UI.Cream, 26, 13, lying); plate.style.alignItems = Align.Center; var ink = region ? UI.Ink : UI.Cream; if (!string.IsNullOrEmpty(small)) plate.Add(UI.Text(small, 19, region ? UI.InkSoft : UI.Yellow, Face.Text, TextAnchor.MiddleCenter)); plate.Add(UI.Text(large, 33, ink, Face.Sign, TextAnchor.MiddleCenter)); p.Box.Add(plate);
            p.Box.Add(new Pic((d, w, h) => { Draw.Box(d, UI.Hex(0x5F666C), w * .2f, 0, 7, h); Draw.Box(d, UI.Hex(0x5F666C), w * .8f - 7, 0, 7, h); }, 150, 74)); p.Box.style.opacity = 0; layer.Insert(0, p.Box);
        }
        void Posts()
        {
            var cam = G.Eye.Cam; if (posts.Count == 0 || !cam || layer == null) return; var t = cam.transform; float tan = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f), asp = layerW / Mathf.Max(1, layerH);
            foreach (var p in posts)
            {
                if (!p.On) continue; var d = p.At - t.position; float z = Vector3.Dot(d, t.forward); bool gone = Vector3.Dot(p.At - G.At(T.Pos), t.forward) < -3 && z < 6 || z < 1.5f; p.Fade = Mathf.MoveTowards(p.Fade, gone || z > 70 ? 0 : 1, Dt * (gone ? 3 : 1.6f)); if (gone && p.Fade <= 0) { p.On = false; p.Box.RemoveFromHierarchy(); p.Box = null; continue; }
                if (z < 1.5f) { p.Box.style.opacity = p.Fade; continue; } var r = p.Box.layout; if (r.width > 1) { p.W = r.width; p.H = r.height; } float x = Vector3.Dot(d, t.right) / (z * tan * asp) * .5f + .5f, y = .5f - Vector3.Dot(d, t.up) / (z * tan) * .5f; float s = Mathf.Min(Mathf.Clamp(4.2f * layerH / (2 * z * tan) / p.H, .46f * layerH / 720, 1.3f * layerH / 720), (layerW - 16) / p.W); float half = p.W * s * .5f, px = Mathf.Clamp(x * layerW, Mathf.Min(half + 6, layerW * .5f), Mathf.Max(layerW - half - 6, layerW * .5f)), py = Mathf.Clamp(y * layerH, p.H * s + 6, layerH + p.H * s * .3f);
                p.Box.style.translate = new Translate(px - p.W * .5f, py - p.H); p.Box.style.scale = new Scale(new Vector3(s, s, 1)); if (px - half < Mathf.Min(470, layerW * .4f) && py > layerH - 130) p.Dim = Mathf.MoveTowards(p.Dim, 1, Dt * 3); /* the wireless is there */ p.Box.style.opacity = p.Fade * (1 - p.Dim);
            }
        }
        void ClearPosts() { foreach (var p in posts) { p.Box?.RemoveFromHierarchy(); p.Box = null; p.On = false; } }

        // ---------------------------------------------------------------- a way out
        Label skipHint; float hintA;
        void SkipHint()
        {
            bool on = run != null && since > 1.4f && !skip && (Scene.StartsWith("thaw") || Scene.StartsWith("aval") || Scene.StartsWith("found")); hintA = Mathf.MoveTowards(hintA, on ? .62f : 0, Dt * 1.5f); if (hintA <= 0) { if (skipHint != null) skipHint.See(false); return; } if (Layer == null) return;
            if (skipHint == null || skipHint.panel == null) { skipHint = UI.Over("", 14, UI.Cream, Face.Bold, TextAnchor.MiddleRight); skipHint.Dead(); skipHint.style.position = Position.Absolute; skipHint.style.right = 20 + UI.Safe.z; skipHint.style.bottom = 16 + UI.Safe.w; layer.Add(skipHint); } skipHint.See(true); skipHint.style.opacity = hintA; skipHint.Say(G.Inp.Touch ? "Tap to skip" : G.Inp.Pad ? "A  skip" : "Space  skip");
        }

        // ---------------------------------------------------------------- curtain
        float curtainNow;
        void Curtain(float a) { if (Layer == null || Mathf.Abs(a - curtainNow) < .002f && a > 0 && a < 1) return; curtainNow = a; curtain.See(a > .002f); curtain.style.opacity = a; }

        // ---------------------------------------------------------------- the last card
        VisualElement card; float cardT, cardW;
        /// <summary>What it came to, and what next.</summary>
        void Card()
        {
            HideCard(); if (Layer == null) return; var s = G.R.S; float k = Mathf.Clamp(Mathf.Min(layerW / 560f, layerH / 640f), .55f, 1.12f); card = new VisualElement { name = "last card" }.Fill(); card.style.alignItems = Align.Center; card.style.justifyContent = Justify.Center; card.Bg(new Color(.03f, .05f, .09f, .42f)); cardT = 0; cardW = layerW + layerH;
            var paper = UI.Paper(30 * k, 24 * k); paper.style.width = Mathf.Min(520 * k, layerW - 24); paper.style.maxHeight = layerH - 16; card.Add(paper); paper.Add(UI.Text("Form 9, part two", 13 * k, UI.InkSoft, Face.Typed)); var t = UI.Text("It has stopped.", 40 * k, UI.Ink, Face.Display); paper.Add(t); paper.Add(UI.Rule(null, 2, 9 * k));
            int cars = 0, open = 0; for (int i = 0; i < s.SiteOpen.Length; i++) if (s.SiteOpen[i] && G.C.Sites[i].Kind is SiteKind.Car or SiteKind.Van or SiteKind.Bus or SiteKind.Tram or SiteKind.Boat && s.SiteOpen[i]) cars++; foreach (bool b in s.SegOpen) if (b) open++;
            void Row(string a, string b) { var r = new VisualElement().Dead().Row(); r.style.justifyContent = Justify.SpaceBetween; r.style.marginBottom = 4 * k; r.Add(UI.Text(a, 16 * k, UI.InkSoft, Face.Typed)); r.Add(UI.Text(b, 18 * k, UI.Ink, Face.Bold, TextAnchor.MiddleRight)); paper.Add(r); }
            Row("Time at the wheel", Words.Time(s.PlayTime)); Row("Ground found again", Words.Num(s.Bared) + " square metres"); Row("Snow moved", Words.Num(s.Volume) + " cubic metres"); Row("Roads open", open + " of " + s.SegOpen.Length); Row("Vehicles returned", cars.ToString()); Row("Driven", Words.Num(s.Distance / 1000) + " km"); Row("Towed home", s.Tows == 0 ? "not once" : s.Tows == 1 ? "once" : s.Tows + " times"); Row("Biscuits left", Words.Num(s.Biscuits));
            paper.Add(UI.Rule(null, 1.5f, 9 * k)); var say = UI.Text("Thank you for driving. Somebody will put the kettle on.", 15 * k, UI.Ink, Face.Typed, TextAnchor.UpperLeft, true); say.style.marginBottom = 12 * k; paper.Add(say);
            var row = new VisualElement().Dead().Row(); row.style.flexWrap = Wrap.Wrap; var more = UI.Button("One more day", OneMoreDay, Tone.Go, 19 * k); more.style.marginRight = 10 * k; more.style.marginBottom = 6 * k; var stay = UI.Button("Stay and look at it", StayOut, Tone.Plain, 16 * k); stay.style.marginBottom = 6 * k; row.Add(more); row.Add(stay); paper.Add(row); paper.Add(UI.Text(G.Inp.Touch ? "One more day: it snows again tonight, for fun." : G.Inp.Pad ? "A: it snows again tonight, for fun.   B: stay" : "Enter: it snows again tonight, for fun.   Esc: stay", 12.5f * k, UI.InkSoft, Face.Text));
            var stamp = UI.Stamp("DELIVERED", 24 * k); stamp.style.position = Position.Absolute; stamp.style.right = 22 * k; stamp.style.top = 22 * k; paper.Add(stamp); card.style.opacity = 0; UI.Layer("screen").parent.Add(card);
        }
        void HideCard() { card?.RemoveFromHierarchy(); card = null; }
        void Cards()
        {
            if (G.Boot.Mode != Mode.Credits) { if (card != null) HideCard(); return; } if (run != null) return; if (card == null || card.panel == null || Mathf.Abs(UI.W + UI.H - cardW) > 1) { float was = cardT; Card(); if (card == null) return; cardT = was; } cardT += Dt; card.style.opacity = Mathf.Clamp01(cardT / .8f);
            var d = V2.Dir(G.C.DepotYaw); if (cardT < 1.4f) return; if (G.Inp.Back || G.Inp.Pause) StayOut(); else if (G.Inp.Use || G.Inp.Pad && G.Inp.Boost) OneMoreDay();
        }
    }
}
