using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>What a part does, in numbers a driver would use: the truck as she is, and the truck with it on. Worked out by the rules themselves, so it is always true.</summary>
    public partial class DepotView
    {
        struct Gain { public string What, Was, Now; }
        readonly Gain[] gains = new Gain[2]; int gainN; static readonly List<string> offWas = new();
        static readonly System.Globalization.CultureInfo Plain = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>The truck with this part at this level, bolted on. Everything is put back before anybody can see it.</summary>
        static Stats With(Upgrade u, int level, out double pay)
        {
            var r = G.R; var s = r.S; bool had = s.Levels.TryGetValue(u.Id, out int was); offWas.Clear(); foreach (var o in s.Off) offWas.Add(o); Stats t;
            try { if (level > 0) { s.Levels[u.Id] = level; s.Off.Remove(u.Id); if (u.Group == "blade") foreach (var o in r.All) if (o.Group == "blade" && o != u && r.Level(o.Id) > 0) s.Off.Add(o.Id); } r.Refit(); t = r.T; pay = r.PayRate(r.Here); }
            finally { if (had) s.Levels[u.Id] = was; else s.Levels.Remove(u.Id); s.Off.Clear(); foreach (var o in offWas) s.Off.Add(o); offWas.Clear(); r.Refit(); }
            return t;
        }
        static string M(float v) => v.ToString(v < 20 ? "0.0" : "0", Plain) + " m"; static string Mph(float v) => (v * 2.237f).ToString("0", Plain) + " mph"; static string Pc(double v) => (v * 100).ToString("0", Plain) + "%"; static string Hp(float v) => UI.Fmt(Math.Round(v * 90)) + " hp"; static string Sec(float v) => v < 120 ? v.ToString("0", Plain) + " s" : (v / 60).ToString("0.0", Plain) + " min"; static string Times(float v) => v.ToString("0.0", Plain) + " times";
        static string Pence(double v) => v < .995 ? Math.Round(v * 100).ToString("0", Plain) + "p" : v < 10 ? "\u00A3" + v.ToString("0.00", Plain) : UI.Pounds(v);
        static float Wide(in Stats t) => t.Blade.Width + ((t.WingR ? 1 : 0) + (t.WingL ? 1 : 0)) * (t.WingWidth - .15f); static float Out(in Stats t) => Balance.FirstTank * t.HeatMax / Mathf.Max(.05f, t.HeatDrain);

        string toldId; double toldSum;
        /// <summary>Only worked out again when something about her has changed.</summary>
        void Tell(Upgrade u)
        {
            var r = G.R; if (r == null) { gainN = 0; return; } double sum = r.Level(u.Id) * 1000 + (r.Active(u.Id) ? 500 : 0) + r.T.Push * 7 + Wide(r.T) * 3 + r.T.Blade.Bite + r.T.TopSpeed + r.T.Turn * 5 + r.T.HeatMax / Mathf.Max(.05f, r.T.HeatDrain) + r.PayRate(r.Here) * 11 + r.T.BrineWidth + r.T.TownRate + r.S.Drivers.Count; if (toldId == u.Id && toldSum == sum) return; toldId = u.Id; toldSum = sum; gainN = 0; if (u.Coin == Coin.Spring) return; int l = r.Level(u.Id); bool on = r.Active(u.Id), more = l < u.Max && (l == 0 || on), swap = l > 0 && !on; int next = more ? l + 1 : Math.Max(1, l); var a = r.T; double pa = r.PayRate(r.Here), pb; Stats b; try { b = With(u, next, out pb); } catch (Exception e) { Debug.LogException(e); return; } bool both = more || swap;
            void G_(string what, string was, string now) { if (gainN < 2 && now != null) gains[gainN++] = new Gain { What = what, Was = both && was != now ? was : null, Now = now }; }
            switch (u.Id)
            {
                case "blade_2": case "blade_v": case "blower": case "rotary": G_("Clears", M(Wide(a)), M(Wide(b))); G_("Bites", M(a.Blade.Bite), M(b.Blade.Bite)); break;
                case "mouldboard": G_("Bites", M(a.Blade.Bite), M(b.Blade.Bite)); G_("Clears", M(Wide(a)), M(Wide(b))); break;
                case "wing_r": case "wing_l": G_("Clears", M(Wide(a)), M(Wide(b))); break;
                case "edge": G_("Push", Hp(a.Push), Hp(b.Push)); G_("A square metre", Pence(pa), Pence(pb)); break;
                case "carbide": G_("Ice, a square metre", Pence(pa * a.IceRate), Pence(pb * b.IceRate)); break;
                case "flame": G_("Fire reaches", "nowhere", M(1.2f + 2 * b.MeltRadius)); break; case "flame_long": G_("Fire reaches", M(1.2f + 2 * a.MeltRadius), M(1.2f + 2 * b.MeltRadius)); break;
                case "brine": G_("Salted strip", "none", M(b.BrineWidth)); break; case "brine_wide": G_("Salted strip", M(a.BrineWidth), M(b.BrineWidth)); break; case "beet": G_("Salted strip", M(a.BrineWidth), M(b.BrineWidth)); G_("A square metre", Pence(pa), Pence(pb)); break;
                case "ballast": G_("Push", Hp(a.Push), Hp(b.Push)); G_("Turning", Pc(a.Turn), Pc(b.Turn)); break;
                case "engine": G_("Push", Hp(a.Push), Hp(b.Push)); break;
                case "gearbox": G_("Top speed", Mph(a.TopSpeed), Mph(b.TopSpeed)); G_("Turning", Pc(a.Turn), Pc(b.Turn)); break; case "chains": G_("Turning", Pc(a.Turn), Pc(b.Turn)); break;
                case "boost": G_("Hits the drift", "as she is", Times(b.BoostPower) + " as hard"); break; case "boost_long": G_("Hits", Times(a.BoostPower), Times(b.BoostPower)); G_("Winds up in", a.ChargeTime.ToString("0.0", Plain) + " s", b.ChargeTime.ToString("0.0", Plain) + " s"); break;
                case "horn": G_("Heard for", M(a.HornRange), M(b.HornRange)); break;
                case "heater": case "rug": case "cat": G_("Out in the cold", Sec(Out(a)), Sec(Out(b))); break;
                case "lights": G_("Lamps reach", M(a.LightRange), M(b.LightRange)); G_("A square metre", Pence(pa), Pence(pb)); break;
                case "driver_1": case "driver_2": case "driver_3": case "driver_4": if (more) G_("Drivers", a.Drivers.ToString(Plain), (a.Drivers + 1).ToString(Plain)); break;
                case "driver_fast": G_("Drivers do", Mph(a.DriverSpeed), Mph(b.DriverSpeed)); break;
                case "roadfund": G_("Traffic pays", Pc(a.TownRate), Pc(b.TownRate)); break; case "grit": G_("Traffic pays", "100%", "135%"); break; case "bunting": G_("Traffic pays", "100%", "130%"); break;
                case "gritbins": G_("Traffic pays", Pc(1 + .1 * l), Pc(1 + .1 * next)); G_("A square metre", Pence(pa), Pence(pb)); break;
                case "market": G_("A cubic metre", "nothing", Pence(pb * b.SnowPrice)); break; case "teastall": G_("Stalls", l.ToString(Plain), next.ToString(Plain)); break;
            }
        }
    }
}
