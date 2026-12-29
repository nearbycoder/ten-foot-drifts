using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>What you see while driving: money on a road sign, the stove, the road under the blade, where to go next, one prompt at a time.</summary>
    public partial class UI
    {
        VisualElement hud, purse, arrowBox; Plate slip, moneySign, tin, regionSign; Label money, rate, biscuits, springs, slipText, regionName, regionShare, segName, arrowText; Pic regionBar, segBar, stove, arrow; VisualElement springBox, segBox, stoveBox; Btn mapBtn, menuBtn, prompt; Label promptText; Plate promptKey; Label promptKeyText;
        double shownMoney = -1, saidMoney = -1, saidRate = -1, saidBiscuits = -1, saidSpring = -1; float moneyKick, tinKick, rateKick, moneyWait, hudAlpha, hudSet = -1; float segShown, segGoal, segFlash, segHide = 9, stoveShown = 1, stoveTick, stoveFlick; int segId = -1, siteId = -1, saidRegion = -1, saidShare = -1, arrowDist = -1; string saidPrompt = "", saidHint = null; Action promptGo; float idle, slipAge;
        static VisualElement Kids(VisualElement layer) { layer.Clear(); return layer; }

        void BuildHud()
        {
            hud = Kids(layers["hud"]); hudSet = -1; float x = Safe.x + (Small ? 10 : 18), y = Safe.y + (Small ? 10 : 18), xr = Safe.z + (Small ? 10 : 18), yb = Safe.w + (Small ? 10 : 18); saidMoney = saidRate = saidBiscuits = saidSpring = -1; saidRegion = saidShare = arrowDist = -1; saidPrompt = ""; saidHint = null;
            // ---- the purse
            purse = new VisualElement().Dead().At(x, y); purse.style.alignItems = Align.FlexStart; hud.Add(purse); moneySign = Sign(Green, Cream, Small ? 15 : 20, Small ? 7 : 9, 1); moneySign.style.minWidth = Small ? 116 : 158; moneySign.Screws = !Small; money = Text("\u00A30", Small ? 25 : 33, Cream, Face.Sign); rate = Text("", Small ? 11.5f : 13.5f, Yellow, Face.Bold); moneySign.With(money, rate); moneySign.style.transformOrigin = new TransformOrigin(0, 0); purse.Add(moneySign);
            var row = new VisualElement().Dead().Row(); row.style.marginTop = 7; purse.Add(row); tin = Sign(Cream, Hex(0x8C2F33), 10, 5); tin.Screws = false; tin.Row(); biscuits = Text("0", Small ? 15 : 18, Ink, Face.Sign); biscuits.style.marginLeft = 6; tin.With(Icon("biscuit", Small ? 19 : 23, Hex(0xB9783C)), biscuits); row.Add(tin);
            springBox = Sign(Cream, Hex(0x3F7A56), 10, 5).Row(); ((Plate)springBox).Screws = false; springs = Text("0", Small ? 15 : 18, Ink, Face.Sign); springs.style.marginLeft = 6; springBox.With(Icon("spring", Small ? 19 : 23, Hex(0xD9799B)), springs); springBox.style.marginLeft = 7; springBox.See(false); row.Add(springBox);
            // ---- the next job, on a slip of paper
            slip = Paper(12, 8); slip.style.maxWidth = Portrait ? W - x - xr : Low ? 230 : 268; slip.style.marginTop = 9; var head = Text("NEXT JOB", 9.5f, Red, Face.Sign); head.style.letterSpacing = 1.5f; slipText = Text("", Small ? 12.5f : 14, Ink, Face.Typed, TextAnchor.UpperLeft, true); if (!Portrait) slip.Add(head); slip.Add(slipText); slipWhy = Text("", Small ? 12 : 13, InkSoft, Face.Text, TextAnchor.UpperLeft, true); slipWhy.style.marginTop = 3; slipWhy.See(false); slip.Add(slipWhy); slip.See(false); slip.style.rotate = new Rotate(Portrait ? 0 : -.7f); slip.style.transformOrigin = new TransformOrigin(0, 0);
            // ---- where we are
            regionSign = Sign(Hex(0x1A2027, .82f), Hex(0xF5EDDA, .5f), 12, 7); regionSign.Screws = false; regionSign.Shadow = .4f; float rw = Portrait ? W - x - xr : Low ? 230 : 310; regionSign.style.width = rw; var top = new VisualElement().Dead().Row(); top.style.justifyContent = Justify.SpaceBetween; regionName = Text("", Small ? 12.5f : 14.5f, Cream, Face.Sign); regionShare = Text("", Small ? 11 : 12.5f, Yellow, Face.Bold, TextAnchor.MiddleRight); top.With(regionName, regionShare); regionBar = new Pic(DrawRegion, 0, 9); regionBar.style.marginTop = 5; regionSign.With(top, regionBar);
            if (Portrait) { var under = new VisualElement().Dead().At(x, y + (TextScale > 1.15f ? 118 : 104), xr); under.Add(regionSign); under.Add(slip); slip.style.alignSelf = Align.FlexStart; hud.Add(under); } else { regionSign.At((W - rw) / 2, y); hud.Add(regionSign); purse.Add(slip); }
            // ---- map and stop
            var btns = new VisualElement().Dead().Row().At(null, y, xr); mapBtn = Button(null, () => G.Inp.TouchMap = true, Tone.Quiet, 17, "map"); menuBtn = Button(null, () => G.Inp.TouchPause = true, Tone.Quiet, 17, "menu"); mapBtn.Hush = menuBtn.Hush = 1; menuBtn.style.marginLeft = 8; btns.With(mapBtn, menuBtn); hud.Add(btns);
            // ---- the stove and the road under the blade
            float sw = Portrait ? Mathf.Min(230, W - 200) : Low ? 220 : 290; var low = new VisualElement().Dead().At((W - sw) / 2, null, null, yb, sw); low.style.alignItems = Align.Center; segBox = new VisualElement().Dead(); segBox.style.alignItems = Align.Center; segBox.style.marginBottom = 6; segName = Over("", Small ? 12.5f : 14.5f, Snow, Face.Sign, TextAnchor.MiddleCenter); segPart = Over("", Small ? 12.5f : 14.5f, Yellow, Face.Sign, TextAnchor.MiddleCenter); segPart.style.marginLeft = 8; partSaid = -1; var segTop = new VisualElement().Dead().Row(); segTop.With(segName, segPart); Chip(segTop, 8); segBar = new Pic(DrawSeg, sw, Small ? 22 : 26); segBar.style.marginTop = 3; segBox.With(segTop, segBar); segBox.style.opacity = 0; low.Add(segBox); heatWord = Over("", Small ? 12 : 12.5f, Snow, Face.Sign); heatWord.style.alignSelf = Align.FlexStart; heatWord.style.marginLeft = Small ? 34 : 40; heatWord.style.marginBottom = -6; Chip(heatWord); heatWord.See(false); heatSaid = ""; low.Add(heatWord); stove = new Pic(DrawStove, sw, Small ? 38 : 44); low.Add(stove); hud.Add(low); stoveBox = low; wind = new Pic(DrawWind, 150, 20); wind.style.marginBottom = 6; wind.style.opacity = 0; low.Insert(0, wind); windSaid = -1; pole = null; if (!(Portrait && G.Inp.Touch)) { var post = new VisualElement().Dead().At(sw + 2, null, null, 0, 86); post.style.alignItems = Align.Center; poleText = Over("", Small ? 11 : 12.5f, Snow, Face.Sign, TextAnchor.MiddleCenter); Chip(poleText); poleText.style.marginBottom = 3; pole = new Pic(DrawPole, 30, Small ? 58 : 74); post.With(poleText, pole); low.Add(post); poleSaid = -1; }
            // ---- one prompt at a time
            var pb = new VisualElement().Dead().At(0, null, 0, yb + (Portrait ? 200 : Low ? 122 : 142)); pb.style.alignItems = Align.Center; if (Portrait && G.Inp.Touch) { if (G.Set.LeftHanded) pb.style.left = 90 + Safe.x; else pb.style.right = 90 + Safe.z; } /* clear of the thumb buttons */ prompt = new Btn(() => promptGo?.Invoke(), Tone.Plain) { Hush = 1 }; prompt.Row().Pad(12, 6); prompt.style.minHeight = 48; prompt.style.maxWidth = Portrait && G.Inp.Touch ? W - 104 : W - 40; promptKey = new Plate(Skin.Enamel, Ink, Hex(0xF5EDDA, .35f)) { Screws = false, Shadow = 0, R = 5 }.Pad(9, 4); promptKeyText = Text("", Small ? 13 : 15, Cream, Face.Sign, TextAnchor.MiddleCenter); promptKey.Add(promptKeyText); promptKey.style.marginRight = 10; promptText = Text("", Small ? 14 : 16, Ink, Face.Bold, TextAnchor.MiddleLeft, true); prompt.With(promptKey, promptText); prompt.See(false); pb.Add(prompt); hud.Add(pb);
            // ---- which way
            arrowBox = new VisualElement().Dead().At(0, 0, null, null, 64, 74); arrowBox.style.alignItems = Align.Center; arrow = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Draw.Dot(p, Hex(0x05080C, .35f), m + new Vector2(0, 2), 22); Draw.Dot(p, Amber, m, 21); Draw.Ring(p, Cream, m, 18.4f, 1.8f); Draw.Icon(p, "arrow", m + new Vector2(0, -1), 22, Ink); }, 48, 48); arrowText = Over("", 12.5f, Snow, Face.Sign, TextAnchor.MiddleCenter); Chip(arrowText, 5, 1); arrowBox.With(arrow, arrowText); arrowBox.See(false); hud.Add(arrowBox);
            BuildRec(); if (G.R.Income > .05) Learn("road");
        }

        // ------------------------------------------------------------------ drawings
        void DrawRegion(Painter2D p, float w, float h)
        {
            int r = Mathf.Clamp(G.R.Here, 0, 4); float k = Mathf.Clamp01(G.R.RegionShown(r)); Draw.Box(p, Hex(0x8395AB, .6f), 0, 0, w, h, h / 2); if (k > .004f) { Draw.Box(p, Amber, 0, 0, Mathf.Max(h, w * k), h, h / 2); for (float x = 7; x < w * k - 9; x += 15) Draw.Box(p, Hex(0xFFF3D6), x, h / 2 - 1, 8, 2); }
        }
        /// <summary>The road seen from above, with the snow still on the part that is not done.</summary>
        void DrawSeg(Painter2D p, float w, float h)
        {
            float k = Mathf.Clamp01(segShown), m = 3; Draw.Box(p, Hex(0x05080C, .3f), 0, 2, w, h, 6); Draw.Box(p, segFlash > 0 ? Color.Lerp(Ink, Amber, segFlash) : Ink, 0, 0, w, h - 1, 6); float iw = w - m * 2, ih = h - m * 2 - 1; Draw.Box(p, Amber, m, m, iw, ih, 4); for (float x = 9; x < iw - 4; x += 20) Draw.Box(p, segFlash > 0 ? Yellow : Hex(0xF5EDDA, .9f), m + x, h / 2 - 1.6f, 10, 2.4f);
            if (k < .995f) { float x0 = m + iw * k; p.fillColor = Hex(0x55677E); p.BeginPath(); p.MoveTo(new(x0 - 2, m)); for (int i = 1; i <= 6; i++) p.LineTo(new(x0 - 2 + (i < 6 ? 5 * Noise.Hash(i, (int)(k * 60), 3) - 3.5f : 0), m + ih * i / 6)); p.LineTo(new(m + iw, m + ih)); p.LineTo(new(m + iw, m)); p.ClosePath(); p.Fill(); Draw.Box(p, Hex(0x8A9DB3), Mathf.Min(x0 + 1.5f, m + iw - 1), m, Mathf.Max(1, m + iw - x0 - 1.5f), ih - 2, 3); for (int i = 0; i < 3; i++) Draw.Dot(p, Snow, new(x0 - 1, m + ih * (.2f + .3f * i)), 3.2f); }
            { float x = m + iw * .9f; Draw.Line(p, k >= .9f ? Yellow : Red, 2, new(x, m + 1), new(x, m + ih - 1)); }
        }
        /// <summary>The run-up, wound tight: five arrows that fill.</summary>
        void DrawWind(Painter2D p, float w, float h) { float k = G.Truck.Boosting && G.Truck.Charge < .05f ? 1 : Mathf.Clamp01(G.Truck.Charge); for (int i = 0; i < 5; i++) { float x = w * (i + .5f) / 5, u = h * .42f, a = Mathf.Clamp01(k * 5 - i); Vector2 m = new(x, h / 2); void V(Color c, float t) => Draw.Lines(p, c, t, m + new Vector2(-u * .7f, -u), m + new Vector2(u * .5f, 0), m + new Vector2(-u * .7f, u)); V(Hex(0x05080C, .55f), 8); V(Color.Lerp(Hex(0xF5EDDA, .35f), k > .98f ? Yellow : Amber, a), 4.6f); } }
        /// <summary>A roadside snow pole: how deep it is ahead, and how much of that the blade can take in one go.</summary>
        void DrawPole(Painter2D p, float w, float h)
        {
            float d = Mathf.Clamp(poleShown, 0, 4), m = w / 2, top = 2, bot = h - 4, L = bot - top; Draw.Box(p, Hex(0x05080C, .35f), m - 4.5f, top, 11, L, 3); for (int i = 0; i < 8; i++) Draw.Box(p, i % 2 == 0 ? Red : Snow, m - 4, top + L * i / 8, 8, L / 8 + .5f, i == 0 ? 2 : 0); float y = bot - L * d / 4, bite = bot - L * Mathf.Clamp(G.R.T.Blade.Bite, 0, 4) / 4;
            if (d > .03f) { p.fillColor = Hex(0xB9CCE2); p.BeginPath(); p.MoveTo(new(0, bot + 3)); p.BezierCurveTo(new(3, y + 4), new(m - 6, y + 1), new(m, y)); p.BezierCurveTo(new(m + 6, y + 1), new(w - 3, y + 6), new(w, bot + 3)); p.ClosePath(); p.Fill(); p.fillColor = Snow; p.BeginPath(); p.MoveTo(new(1, bot + 3)); p.BezierCurveTo(new(4, y + 4), new(m - 7, y), new(m - 1, y)); p.BezierCurveTo(new(m + 3, y + 1), new(m + 5, y + 8), new(w * .7f, bot + 3)); p.ClosePath(); p.Fill(); } Draw.Line(p, Ink, 4.4f, new(1.5f, bite), new(w - 1.5f, bite)); Draw.Line(p, Amber, 2.4f, new(1.5f, bite), new(w - 1.5f, bite));
        }
        Pic wind, pole; Label poleText, slipWhy, segPart, heatWord; int partSaid = -1; string heatSaid = ""; float offRoad; bool saidLost; float windSaid = -1, windAlpha, poleShown, poleSaid = -1; int poleCm = -1;
        void Gauges(float dt)
        {
            var T = G.Truck; float k = Mathf.Clamp01(T.Charge); bool on = k > .02f || T.Boosting; windAlpha = Mathf.MoveTowards(windAlpha, on ? 1 : 0, dt * 5); if (Mathf.Abs(k - windSaid) > .012f || on != windSaid > .02f) { windSaid = k; wind.Again(); if (boostBtn != null && boostBtn.panel != null && Mathf.Abs(boostBtn.Fill - k) > .012f) { boostBtn.Fill = k; boostBtn.MarkDirtyRepaint(); } } if (Mathf.Abs(wind.resolvedStyle.opacity - windAlpha) > .01f) wind.style.opacity = windAlpha;
            if (pole == null) return; float d = T.DepthAhead; if (float.IsNaN(d)) d = 0; poleShown = Mathf.Lerp(poleShown, d, 1 - Mathf.Exp(-5 * dt)); if (Mathf.Abs(poleShown - poleSaid) > .025f) { poleSaid = poleShown; pole.Again(); } int cm = Mathf.RoundToInt(poleShown * 10); if (cm != poleCm || poleText.text == "") { poleCm = cm; poleText.Say(cm < 1 ? "clear" : (cm / 10) + "." + (cm % 10) + " m deep"); poleText.style.color = poleShown > G.R.T.Blade.Bite + .08f ? Yellow : Snow; }
        }
        /// <summary>A small iron stove with a thermometer coming out of it. Frost grows over the far end when it is low.</summary>
        void DrawStove(Painter2D p, float w, float h)
        {
            float k = Mathf.Clamp01(stoveShown), s = h; var iron = Hex(0x2B2E33); var hot = Color.Lerp(Hex(0x51433A), Hex(0xFF9A2E), Mathf.Clamp01(k * 1.6f)); float fl = stoveFlick;
            float ty = h * .5f, th = h * .40f, tx = s * .74f; Draw.Box(p, Hex(0x05080C, .32f), tx, ty - th * .5f + 2, w - tx, th + 1, th / 2); Draw.Box(p, Cream, tx, ty - th * .5f, w - tx, th, th / 2); Draw.Frame(p, Ink, tx, ty - th * .5f, w - tx, th, th / 2, 1.6f); float gx = tx + s * .30f, gw = w - gx - th * .5f, gh = th * .38f; Draw.Box(p, Hex(0x23272C, .18f), gx, ty - gh / 2, gw, gh, gh / 2);
            var red = k < .25f ? Color.Lerp(Hex(0x4D86B8), Red, k * 4) : Red; if (k > .005f) Draw.Box(p, red, tx, ty - gh / 2, gx - tx + gw * k, gh, gh / 2); for (int i = 1; i < 8; i++) { float x = gx + gw * i / 8; Draw.Line(p, Hex(0x23272C, .6f), 1, new(x, ty + th * .5f - 1.5f), new(x, ty + th * .5f - (i % 2 == 0 ? 6 : 4))); }
            // the stove
            float bx = s * .06f, bw = s * .80f, by = h * .22f, bh = h * .66f; if (k > .3f) Draw.Dot(p, Hex(0xFF9A2E, .16f * k + .05f * fl), new(bx + bw / 2, by + bh * .5f), s * .56f); Draw.Box(p, iron, bx + bw * .60f, 0, s * .13f, h * .3f, 1); Draw.Box(p, Draw.Shade(iron, .18f), bx + bw * .56f, 0, s * .20f, 3, 1.5f); Draw.Box(p, iron, bx, by, bw, bh, 5); Draw.Box(p, Draw.Shade(iron, .22f), bx - 1.5f, by - 1, bw + 3, 4, 2); Draw.Line(p, iron, 3, new(bx + 5, by + bh), new(bx + 3, h - 1)); Draw.Line(p, iron, 3, new(bx + bw - 5, by + bh), new(bx + bw - 3, h - 1));
            float fx = bx + bw * .17f, fy = by + bh * .2f, fw = bw * .66f, fh = bh * .58f; Draw.Box(p, hot, fx, fy, fw, fh, 3); if (k > .03f) { float f = fh * (.35f + .6f * Mathf.Min(1, k * 1.3f)) * (.9f + .14f * fl); for (int i = 0; i < 3; i++) { float cx = fx + fw * (.22f + .28f * i), q = f * (i == 1 ? 1 : .72f + .1f * fl); p.fillColor = i == 1 ? Hex(0xFFE08A) : Hex(0xFFC04A); p.BeginPath(); p.MoveTo(new(cx - fw * .15f, fy + fh)); p.BezierCurveTo(new(cx - fw * .17f, fy + fh - q * .5f), new(cx - fw * .02f, fy + fh - q * .5f), new(cx + fl * 1.5f - .7f, fy + fh - q)); p.BezierCurveTo(new(cx + fw * .06f, fy + fh - q * .5f), new(cx + fw * .17f, fy + fh - q * .4f), new(cx + fw * .15f, fy + fh)); p.ClosePath(); p.Fill(); } } Draw.Line(p, iron, 1.6f, new(fx + fw / 3, fy), new(fx + fw / 3, fy + fh)); Draw.Line(p, iron, 1.6f, new(fx + fw * 2 / 3, fy), new(fx + fw * 2 / 3, fy + fh));
            // the frost
            float ice = Mathf.Clamp01((.42f - k) / .36f); if (ice > .02f) { for (int i = 0; i < 9; i++) { float a = Noise.Hash(i, 1, 7), b = Noise.Hash(i, 2, 7), c = Noise.Hash(i, 3, 7); float len = ice * (26 + 40 * a), y0 = ty + (b - .5f) * th; Vector2 e = new(w - 3 - c * 8, y0), t = new(w - 3 - len, y0 + (c - .5f) * 9); Draw.Line(p, new Color(.86f, .95f, 1, .92f), 1.7f, e, t); var m = Vector2.Lerp(e, t, .55f); Draw.Line(p, new Color(.93f, .98f, 1, .92f), 1.2f, m, m + new Vector2(-5, -5) * (.4f + ice)); Draw.Line(p, new Color(.93f, .98f, 1, .92f), 1.2f, m, m + new Vector2(-5, 5) * (.4f + ice)); } Draw.SnowTop(p, tx + 8, w - 6, ty - th * .5f + 1, ice * 7, 5); }
        }

        // ------------------------------------------------------------------ every frame
        void StepHud(float dt)
        {
            var R = G.R; var S = R.S; var mode = G.Boot.Mode; bool film = G.Acts && G.Acts.Cinematic; bool on = mode == Mode.Play && !film; hudAlpha = Mathf.MoveTowards(hudAlpha, on ? 1 : 0, dt * (on ? 2.5f : 4)); hud.See(hudAlpha > .01f); if (hudAlpha != hudSet) { hudSet = hudAlpha; hud.style.opacity = hudAlpha; } layers["touch"].See(on && G.Inp.Touch); StepFrost(dt, mode, film); if (hudAlpha <= .01f && mode != Mode.Play) { StepPops(dt); return; }
            // money rolls up to what it is
            moneyWait -= dt; if (shownMoney < 0 || S.Pounds < shownMoney - 1e-6 && shownMoney - S.Pounds > 1e12) shownMoney = S.Pounds; double gap = S.Pounds - shownMoney; if (moneyWait <= 0 || gap < 0) shownMoney += gap * (1 - Math.Exp(-dt * 9)); if (Math.Abs(S.Pounds - shownMoney) < .5 || G.Set.ReducedMotion) shownMoney = S.Pounds;
            double round = shownMoney < 9999.5 ? Math.Floor(shownMoney + 1e-6) : Math.Floor(shownMoney / Math.Pow(10, Math.Floor(Math.Log10(shownMoney)) - 3)); if (round != saidMoney) { saidMoney = round; money.Say(Pounds(shownMoney)); } double inc = Math.Round(R.Income * (R.Income < 10 ? 10 : 1)); if (inc != saidRate) { if (saidRate >= 0 && inc > saidRate) rateKick = 1; saidRate = inc; rate.Say(R.Income < .05 ? "+\u00A30 a second" : "+\u00A3" + FmtRate(R.Income) + " a second"); }
            if (S.Biscuits != saidBiscuits) { if (saidBiscuits >= 0 && S.Biscuits > saidBiscuits) tinKick = 1; saidBiscuits = S.Biscuits; biscuits.Say(Fmt(S.Biscuits)); } if (S.Spring != saidSpring) { saidSpring = S.Spring; springs.Say(Fmt(S.Spring)); springBox.See(S.Spring > 0); }
            Kick(moneySign, ref moneyKick, dt, .10f); Kick(tin, ref tinKick, dt, .22f); Kick(rate, ref rateKick, dt, .18f); { float lie = S.Thawed[Mathf.Clamp(R.Here, 0, 4)] ? 0 : 1; if (moneySign.Lying != lie) moneySign.Lying = Mathf.MoveTowards(moneySign.Lying, lie, dt * .5f); }
            // where we are
            int r = Mathf.Clamp(R.Here, 0, 4), share = (int)(R.RegionShown(r) * 100), said = share + (S.Thawed[r] ? 2000 : R.CanThaw(r) ? 1000 : 0); if (r != saidRegion || said != saidShare) { saidRegion = r; saidShare = said; regionName.Say(S.Thawed[r] ? G.C.Regions[r].Name + ", in spring" : G.C.Regions[r].Name); regionShare.Say(R.CanThaw(r) ? "ready to thaw" : share >= 100 ? "main road open" : "main road " + share + " %"); regionBar.Again(); }
            Road_(dt); Stove(dt); Gauges(dt); Prompts(dt); Next(dt); StepPops(dt); StepTouch(dt); StepRec();
        }
        static void Kick(VisualElement e, ref float k, float dt, float by) { if (k <= 0) return; k = Mathf.Max(0, k - dt * 3.2f); if (G.Set.ReducedMotion) k = 0; float s = 1 + by * k * k * (1 + .6f * Mathf.Sin(k * 9)); e.style.scale = new Scale(new Vector3(s, s, 1)); }
        void Road_(float dt)
        {
            var R = G.R; V2 b = G.Flat(G.Truck.BladeAt); if (b.Len2 < 1) b = G.Truck.Pos + V2.Dir(G.Truck.Yaw) * 4.1f; int o = G.C.OwnerAt(b.X, b.Z), n = G.C.Segments.Length; if (o > 0 || Mathf.Abs(G.Truck.Speed) < 1) { if (o > 0) offRoad = 0; } else offRoad += dt; int seg = o > 0 && o <= n ? o - 1 : -1, site = o > n && o - n - 1 < G.C.Sites.Length ? o - n - 1 : -1; bool live = segFlash <= 0 && (seg >= 0 && !R.S.SegOpen[seg] || site >= 0 && !R.S.SiteOpen[site]);
            if (live) { segHide = 0; if (seg != segId || site != siteId) { segId = seg; siteId = site; segShown = -1; string name; if (seg >= 0) name = string.IsNullOrEmpty(G.C.Segments[seg].Name) ? "This road" : G.C.Segments[seg].Name; else { var t = G.C.Sites[site]; name = t.NeedsThaw && !R.S.Thawed[(int)t.Region] ? "Something, a long way down" : R.T.Probe || R.Snow.SiteDone(site) > .45f ? t.Name : "Something under here"; } segName.Say(name); } if (site >= 0 && !R.T.Probe && R.Snow.SiteDone(site) > .45f) segName.Say(G.C.Sites[site].Name); segGoal = seg >= 0 ? R.Snow.SegmentDone(seg) : R.Snow.SiteDone(site) / .84f * .9f; }
            else segHide += dt; if (segFlash > 0) { segFlash -= dt * .7f; segGoal = 1; segHide = 0; if (segFlash <= 0) { segId = siteId = -1; segHide = 1.3f; } segBar.Again(); }
            if (segShown < 0) { segShown = segGoal; segBar.Again(); } int part = segFlash > 0 || segId < 0 && siteId < 0 ? -2 : Mathf.Clamp(Mathf.FloorToInt(segGoal * 100), 0, 99); if (part != partSaid) { partSaid = part; segPart.Say(part < 0 ? "" : part + " %" + (Learnt("road") ? "" : ", opens at 90")); segPart.See(part >= 0); } float was = segShown; segShown = Mathf.Lerp(segShown, segGoal, 1 - Mathf.Exp(-10 * dt)); if (Mathf.Abs(was - segShown) > .0008f) segBar.Again(); float a = segHide < 1.2f ? 1 : Mathf.Clamp01(1.7f - segHide) * 2; if (Mathf.Abs(segBox.resolvedStyle.opacity - a) > .01f) segBox.style.opacity = Mathf.MoveTowards(segBox.resolvedStyle.opacity, a, dt * 6);
        }
        /// <summary>What the stove means, in two words. Gone once it is old news and all is well.</summary>
        void HeatWord() { var R = G.R; float k = R.S.Heat; string s = R.Iced ? "Iced over" : R.InWarm && k < .97f ? "Cab heat: warming up" : k < .28f ? "Cab heat: nearly out" : k < .55f ? "Cab heat: getting chilly" : R.S.PlayTime < 420 ? "Cab heat" : ""; if (s == heatSaid) return; heatSaid = s; heatWord.Say(s); heatWord.See(s != ""); heatWord.style.color = k < .28f && !R.InWarm ? Yellow : Snow; }
        void Stove(float dt) { HeatWord(); float h = Mathf.Clamp01(G.R.S.Heat); float was = stoveShown; stoveShown = Mathf.Lerp(stoveShown, h, 1 - Mathf.Exp(-6 * dt)); stoveTick -= dt; if (stoveTick <= 0) { stoveTick = .13f; if (!G.Set.ReducedMotion) stoveFlick = UnityEngine.Random.value * 2 - 1; stove.Again(); } else if (Mathf.Abs(was - stoveShown) > .003f) stove.Again(); }

        // ------------------------------------------------------------------ the one thing to press
        static bool Learnt(string k) => G.R.S.Flags.Contains("ui_" + k); static void Learn(string k) => G.R.S.Flags.Add("ui_" + k); float sayFor;
        void Prompts(float dt)
        {
            var i = G.Inp; var R = G.R; var S = R.S; var T = G.Truck; if (Mathf.Abs(T.Speed) > 1) { idle = 0; if (S.Distance > 6) Learn("drive"); } else idle += dt; string id = "", key = "", say = ""; Action go = null; bool pad = i.Pad; if (i.Boost && R.T.Boost) sayFor += dt; else if (sayFor > .5f) { Learn("boost"); sayFor = 0; } if (i.Fire && R.T.Flame) Learn("flame"); if (i.Horn) Learn("horn");
            Slope sl = null; if (G.C.Slopes != null) foreach (var q in G.C.Slopes) if (!S.SlopeGone[q.Id] && (q.Trigger - T.Pos).Len < HornReach(q)) { sl = q; break; }
            if (G.Depot && G.Depot.Near && (S.TotalPounds > 12 || S.Levels.Count > 0)) { id = "depot"; key = pad ? "Y" : "E"; say = "Into the depot"; go = () => i.TouchUse = true; }
            else if (S.Heat < .3f && R.T.Flask && S.FlaskFull) { id = "flask"; key = pad ? "Up" : "T"; say = "Pour the tea"; go = () => i.TouchFlask = true; }
            else if (sl != null) { id = "horn"; key = pad ? "B" : "H"; say = "Sound the horn at " + sl.Name; go = () => i.TouchHorn = true; }
            else if (R.CanThaw(Mathf.Clamp(R.Here, 0, 4))) { id = "thaw" + R.Here; key = pad ? "Select" : "M"; say = G.C.Regions[R.Here].Name + " is ready to thaw"; go = () => i.TouchMap = true; }
            else if (R.StallsLeft > 0 && !R.InWarm && Mathf.Abs(T.Speed) < 3 && S.Heat < .7f) { id = "stall"; key = pad ? "RB" : "G"; say = "Put the tea stall here"; go = PutStall; }
            else if (R.T.Boost && !Learnt("boost") && T.Last.Depth > .7f) { id = "boost"; key = pad ? "Hold A" : i.Touch ? "" : "Hold Space"; say = i.Touch ? "Hold the arrows: run-up, then let go" : "Run-up, then let go"; }
            else if (R.T.Flame && !Learnt("flame")) { id = "flame"; key = pad ? "Hold X" : i.Touch ? "" : "Hold F"; say = i.Touch ? "Hold the flame: breathe fire" : "Breathe fire"; }
            else if (!Learnt("drive") || idle > 25 && S.PlayTime < 240) { id = "drive"; key = pad ? "Left stick" : i.Touch ? "" : "W A S D"; say = i.Touch ? "Drag anywhere to drive" : pad ? "Drive" : "Drive. Or hold the mouse where you want to go"; }
            if (id == "stall" && (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame || pad && i.Next)) PutStall(); promptGo = go; string all = id + key; if (all == saidPrompt) return; saidPrompt = all; prompt.See(id != ""); if (id == "") return; promptKey.See(key != "" && !i.Touch); promptKeyText.Say(key); promptText.Say(say); prompt.pickingMode = go != null ? PickingMode.Position : PickingMode.Ignore;
        }
        static float HornReach(Slope q) => G.R.T.Horn ? q.TriggerRadius + G.R.T.HornRange * .6f : Mathf.Max(8, q.TriggerRadius * .6f);
        void PutStall() { if (G.R.PlaceStall(G.Truck.Pos)) { G.Snd.Play("bolt", .8f); } else Toast("Not here. Somewhere flatter, off the ice."); }

        // ------------------------------------------------------------------ where next
        void Next(float dt)
        {
            var hint = G.R.Hint(); bool lost = offRoad > 2.5f && !Learnt("road"); if (hint != saidHint || lost != saidLost) { bool fresh = hint != saidHint; saidHint = hint; saidLost = lost; slipText.Say(!Portrait && hint != null && hint.StartsWith("Next: ") ? hint.Substring(6) : hint ?? ""); string why = hint == null || Learnt("road") ? "" : lost ? "Fields pay nothing. Follow the arrow back to the road." : hint.StartsWith("Drive.") ? "Every metre of road you clear pays." : hint.StartsWith("Next: ") || hint.StartsWith("Clear ") || hint.StartsWith("Finish off") ? "Clear it and traffic comes back. Traffic pays you every second, for ever." : ""; slipWhy.Say(why); slipWhy.See(why != ""); slip.See(!string.IsNullOrEmpty(hint)); if (fresh) slipAge = 0; slip.Face = hint != null && hint.Contains("you can afford it") ? Hex(0xFFDC7A) : Manila; } slipAge += dt; if (slipAge < .5f && !G.Set.ReducedMotion) { float k = slipAge / .5f; k = 1 - (1 - k) * (1 - k) * (1 - k); slip.style.translate = new Translate(-26 * (1 - k), 0); slip.style.opacity = k; } else if (slipAge < 1) { slip.style.translate = new Translate(0, 0); slip.style.opacity = 1; }
            var at = G.R.HintAt(); if (at is not V2 q || (q - G.Truck.Pos).Len < 14) { arrowBox.See(false); return; } bool front = ToPanel(G.At(q, 4), out var s); var c = new Vector2(W / 2, H / 2); float ml = Safe.x + 46, mr = Safe.z + 46, mt = Safe.y + (Portrait ? 190 : 100), mb = Safe.w + (Portrait ? 230 : 162); if (!front) { s = c - (s - c); s.y = Mathf.Max(s.y, H); } bool inside = front && s.x > ml && s.x < W - mr && s.y > mt && s.y < H - mb; float turn = 180; float bob = G.Set.ReducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * 4) * 4;
            if (!inside) { var d = s - c; float kx = d.x > 0 ? (W - mr - c.x) / Mathf.Max(1, d.x) : (ml - c.x) / Mathf.Min(-1, d.x), ky = d.y > 0 ? (H - mb - c.y) / Mathf.Max(1, d.y) : (mt - c.y) / Mathf.Min(-1, d.y); s = c + d * Mathf.Min(kx, ky); turn = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg; } else s.y += bob - 26;
            { var b = (Portrait ? slip.parent : purse).worldBound; if (b.width > 1 && s.x - 32 < (Portrait ? b.xMin + slip.layout.xMax : b.xMax) && s.y - 34 < b.yMax) s.y = b.yMax + 36; if (radio.Seen()) { b = radioBox.worldBound; if (s.x - 32 < b.xMax && s.y + 50 > b.yMin && s.y < b.yMax) s.y = b.yMin - 54; } if (G.Inp.Touch) { float bx = 14 + 84 + 74, by = Portrait ? 260 : 190; if ((G.Set.LeftHanded ? s.x < Safe.x + bx : s.x > W - Safe.z - bx) && s.y > H - Safe.w - by) s.y = H - Safe.w - by; } }
            arrowBox.See(true); arrowBox.style.translate = new Translate(s.x - 32, s.y - 24); arrow.style.rotate = new Rotate(turn); int m = Mathf.RoundToInt((q - G.Truck.Pos).Len / 10) * 10; if (m != arrowDist) { arrowDist = m; arrowText.Say(m + " m"); }
        }

        // ------------------------------------------------------------------ frost on the glass
        VisualElement frost, cold; float frostNow;
        void BuildFrost()
        {
            var l = Kids(layers["frost"]); var t = Resources.Load<Texture2D>("UI/frost"); frost = new VisualElement().Fill().Dead(); if (t) { frost.style.backgroundImage = new StyleBackground(t); frost.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); } frost.See(false); l.Add(frost); frostNow = -1;
        }
        void StepFrost(float dt, Mode mode, bool film)
        {
            float h = G.R.S.Heat, goal = mode == Mode.Play && !film ? Mathf.Clamp01((.45f - h) / .45f) : 0; goal = goal * goal * (3 - 2 * goal); float was = frostNow; if (frostNow < 0) frostNow = goal; frostNow = Mathf.MoveTowards(frostNow, goal, dt * .5f); if (was == frostNow) return; frost.See(frostNow > .005f); frost.style.opacity = Mathf.Min(1, frostNow * 1.25f); float s = 1.5f - .5f * Mathf.Min(1, frostNow * 1.1f); frost.style.scale = new Scale(new Vector3(s, s, 1));
        }

        // ------------------------------------------------------------------ under the thumbs
        readonly List<(TBtn b, Func<bool> show, string why)> thumbs = new(); Pic stick; bool stickWas;
        /// <summary>A round enamel button for a thumb. Holds, or fires once.</summary>
        sealed class TBtn : VisualElement
        {
            public bool Down; readonly string icon; public float Fill; readonly Color face; int id = -1;
            public TBtn(string ic, float size, Color f, Action<bool> hold) { icon = ic; face = f; style.width = style.height = size; generateVisualContent += Paint; RegisterCallback<PointerDownEvent>(e => { if (id >= 0) return; id = e.pointerId; this.CapturePointer(id); Down = true; hold(true); MarkDirtyRepaint(); e.StopPropagation(); }); RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, hold)); RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId, hold)); RegisterCallback<PointerCaptureOutEvent>(e => Up(id, hold)); }
            void Up(int p, Action<bool> hold) { if (p != id || id < 0) return; int q = id; id = -1; Down = false; if (this.HasPointerCapture(q)) this.ReleasePointer(q); hold(false); MarkDirtyRepaint(); }
            void Paint(MeshGenerationContext c) { var p = c.painter2D; float w = layout.width; var m = new Vector2(w / 2, w / 2); Draw.Dot(p, Hex(0x05080C, .28f), m + new Vector2(0, 2.5f), w * .49f); Draw.Dot(p, Down ? Draw.Shade(face, .25f) : face, m, w * .47f); Draw.Ring(p, Hex(0xF5EDDA, .9f), m, w * .415f, 2.4f); if (Fill > .01f) Draw.Ring(p, Yellow, m, w * .415f, 4.5f, -90, -90 + 360 * Fill); Draw.Icon(p, icon, m, w * .46f, Cream); }
        }
        void BuildTouch()
        {
            var l = Kids(layers["touch"]); thumbs.Clear(); var i = G.Inp; stick = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Draw.Dot(p, new Color(1, 1, 1, .08f), m, w * .5f); Draw.Ring(p, new Color(1, 1, 1, .5f), m, w * .48f, 2.2f); }, 10, 10).At(0, 0); knob = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Draw.Dot(p, Hex(0xE98A24, .9f), m, w * .46f); Draw.Ring(p, Hex(0xF5EDDA, .95f), m, w * .40f, 2); }, 52, 52).At(0, 0); stick.See(false); knob.See(false); l.With(stick, knob); if (!i.Touch) return;
            bool left = G.Set.LeftHanded; float side = 14 + (left ? Safe.x : Safe.z), b0 = Safe.w + (Portrait ? 22 : 16), big = 84, sm = 60; void Put(TBtn b, float x, float y, Func<bool> show) { if (left) b.At(side + x, null, null, b0 + y); else b.At(null, null, side + x, b0 + y); l.Add(b); b.See(false); thumbs.Add((b, show, "")); }
            Func<bool> swap = () => { int n = 0; foreach (var u in G.R.All) if (u.Group == "blade" && G.R.Level(u.Id) > 0) n++; return n > 1; }; Func<bool> honk = () => { if (G.R.T.Horn) return true; if (G.C.Slopes != null) foreach (var q in G.C.Slopes) if (!G.R.S.SlopeGone[q.Id] && (q.Trigger - G.Truck.Pos).Len < HornReach(q)) return true; return false; }; Func<bool> tea = () => G.R.T.Flask && G.R.S.FlaskFull && G.R.S.Heat < .75f;
            Put(boostBtn = new TBtn("boost", big, Hex(0xC06C14, .94f), d => i.TouchBoost = d), 0, 0, () => G.R.T.Boost); TBtn fire = new("flame", sm + 6, Hex(0xB23A2C, .94f), d => i.TouchFire = d), horn = new("horn", sm, Hex(0x1B4D3E, .94f), d => { if (d) i.TouchHorn = true; }), cup = new("flask", sm, Hex(0x2A5D93, .94f), d => { if (d) i.TouchFlask = true; }), spare = new("wrench", sm, Hex(0x3A4048, .94f), d => { if (d) i.TouchSwap = true; });
            if (Portrait) { Put(fire, 9, big + 8, () => G.R.T.Flame); Put(horn, 12, big + sm + 22, honk); Put(cup, big + 2, big + 12, tea); Put(spare, big + 2, big + sm + 22, swap); } else { Put(fire, big + 8, 0, () => G.R.T.Flame); Put(horn, 6, big + 10, honk); Put(cup, sm + 16, big - 4, tea); Put(spare, 6, big + sm + 20, swap); }
        }
        Pic knob; TBtn boostBtn; float thumbCheck, reachWas;
        void StepTouch(float dt)
        {
            var i = G.Inp; bool on = i.Touch && i.StickOn; if (on || stickWas) { stickWas = on; stick.See(on); knob.See(on); if (on) { float d = i.StickReach * 2 / Px; if (Mathf.Abs(d - reachWas) > .5f) { reachWas = d; stick.style.width = stick.style.height = stick.style.minWidth = stick.style.minHeight = d; stick.Again(); } stick.style.translate = new Translate(i.StickAt.x / Px - d / 2, H - i.StickAt.y / Px - d / 2); knob.style.translate = new Translate(i.StickKnob.x / Px - 26, H - i.StickKnob.y / Px - 26); } }
            if (!i.Touch) return; thumbCheck -= dt; if (thumbCheck > 0) return; thumbCheck = .25f; foreach (var t in thumbs) t.b.See(t.show());
        }
    }
}
