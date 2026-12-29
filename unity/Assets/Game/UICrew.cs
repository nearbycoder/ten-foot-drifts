using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TenFoot
{
    /// <summary>The rota: who drives for you, which round they know, what it earns, and teaching them another by driving it.</summary>
    public partial class UI
    {
        static readonly string[] faces_ = { "Shows up with her own spade.", "Used to drive the mobile library.", "One steers, one shouts.", "Says he feels called." };
        void Crew_(VisualElement l)
        {
            var R = G.R; var S = R.S; var c = Form(l, "The rota", S.Drivers.Count == 0 ? "Vacant" : "On the road", 760, 660, out var foot); c.Add(Text(S.Drivers.Count == 0 ? "Nobody yet. Moira would do it for biscuits: ask at the depot, by the kettle." : "Drive a round once and they drive it for ever, exactly your way. They are paid by the metre of open road.", 14, InkSoft, Face.Typed, TextAnchor.UpperLeft, true)); Btn first = null;
            for (int i = 0; i < 4; i++)
            {
                bool have = i < S.Drivers.Count; var row = new VisualElement().Dead().Row(0, Align.FlexStart); row.style.marginTop = 12; row.style.paddingBottom = 12; row.style.borderBottomWidth = 1; row.style.borderBottomColor = Hex(0x5B5A52, .3f); c.Add(row); var k = have ? rounds[i] : Hex(0x5B5A52, .35f); int n = i; var pic = new Pic((p, w, h) => { var m = new Vector2(w / 2, h / 2); Draw.Box(p, Hex(0xFBF6E8), 0, 0, w, h, 2); Draw.Frame(p, Hex(0x5B5A52, .6f), 0, 0, w, h, 2, 1.2f); Draw.Dot(p, Draw.Shade(k, .75f), m, w * .4f); Draw.Icon(p, "driver", m + new Vector2(0, 2), w * .74f, k); }, 54, 60); pic.style.flexShrink = 0; pic.style.marginRight = 14; row.Add(pic); var mid = new VisualElement().Dead().Grow(); row.Add(mid);
                if (!have) { mid.Add(Text(i == S.Drivers.Count ? "A space on the rota" : "Another space", 17, InkSoft, Face.Sign)); mid.Add(Text("Hired at the depot, in biscuits.", 13.5f, InkSoft, Face.Text, TextAnchor.UpperLeft, true)); continue; }
                var d = S.Drivers[i]; bool round = d.Path != null && d.Path.Length > 3; float len = 0; if (round) for (int j = 1; j < d.Path.Length; j++) len += (d.Path[j] - d.Path[j - 1]).Len; var top = new VisualElement().Dead().Row(); top.style.justifyContent = Justify.SpaceBetween; top.With(Text(d.Name, 20, Ink, Face.Display), Text(round ? "\u00A3" + FmtRate(R.DriverRate(i)) + " a second" : "waiting", 15, round ? Pine : Red, Face.Sign)); mid.Add(top);
                mid.Add(Text(round ? (d.Auto ? "Found a round alone: " : "Your round: ") + (len >= 1000 ? (len / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km" : Mathf.RoundToInt(len / 10) * 10 + " m") + ". Earned " + Pounds(d.Earned) + " so far." : faces_[i % 4] + " Does not know a round yet.", 13.5f, InkSoft, Face.Text, TextAnchor.UpperLeft, true)); var b = new VisualElement().Dead().Row(); b.style.flexWrap = Wrap.Wrap; b.style.marginTop = 8; mid.Add(b);
                var teach = Button("Teach a round", () => { R.StartRecording(n); Go(Mode.Play); Toast(d.Name + " is watching. Drive the round you want."); }, Tone.Go, 14, "truck"); teach.style.marginRight = 8; teach.style.marginBottom = 6; teach.Key = "teach" + i; var last = Button("Use the last bit I drove", () => { R.LearnLast(n); Reopen(); }, Tone.Plain, 14); last.style.marginBottom = 6; last.Key = "last" + i; b.With(teach, last); first ??= teach;
            }
            if (S.Drivers.Count > 0 || S.Homes > 0) { c.Add(Head("BESIDES")); if (R.T.Bus) Tot(c, "The Number 9", Mathf.RoundToInt(R.BusRoute / 10) * 10 + " m of route"); Tot(c, "Traffic, bus and crew together", "\u00A3" + FmtRate(R.Income) + " a second"); if (S.Homes > 0) Tot(c, "People taken home on the sledge", S.Homes.ToString()); Tot(c, "Driven", (S.Distance / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km"); if (S.Tows > 0) Tot(c, "Times towed", S.Tows.ToString()); }
            foot.Add(BackBtn()); if (showRing) Choose(first);
        }
        static void Tot(VisualElement c, string a, string b) { var r = new VisualElement().Dead().Row(); r.style.justifyContent = Justify.SpaceBetween; r.style.marginTop = 5; r.With(Text(a, 14.5f, Ink, Face.Text, TextAnchor.MiddleLeft, true), Text(b, 14.5f, Ink, Face.Sign)); c.Add(r); }

        // ------------------------------------------------------------------ while somebody is watching you drive
        VisualElement recBox; Label recText; Pic recDot; int recSaid = -1; Btn recBtn;
        void BuildRec() { recBox = new VisualElement().Dead().At(0, Safe.y + (Portrait ? 176 : Low ? 58 : 82), 0); recBox.style.alignItems = Align.Center; var p = Dark(12, 7).Row(); recDot = new Pic((d, w, h) => Draw.Dot(d, Red, new(w / 2, h / 2), w * .38f), 18, 18); recDot.style.marginRight = 8; recText = Text("", Small ? 13 : 15, Cream, Face.Bold); recBtn = Button("That is the round", () => G.R.StopRecording(), Tone.Go, 14); recBtn.Hush = .5f; recBtn.style.marginLeft = 12; p.With(recDot, recText, recBtn); recBox.Add(p); recBox.See(false); hud.Add(recBox); recSaid = -1; }
        void StepRec() { bool on = G.R.Recording; recBox.See(on); if (!on) return; int s = (int)G.R.RecordingSeconds; if (s != recSaid) { recSaid = s; recText.Say(DriverName(G.R.RecordingDriver) + " is watching: " + s + " s"); recDot.style.opacity = s % 2 == 0 || G.Set.ReducedMotion ? 1 : .35f; } }
    }
}
