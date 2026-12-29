using System;
using System.Collections.Generic;

namespace TenFoot
{
    public sealed partial class Rules
    {
        public IReadOnlyList<Upgrade> All => all; public Upgrade Find(string id) => id != null && byId.TryGetValue(id, out var u) ? u : null; public int Level(string id) => id != null && S.Levels.TryGetValue(id, out int l) ? l : 0;
        /// <summary>Owned and bolted on.</summary>
        public bool Active(string id) => Level(id) > 0 && !S.Off.Contains(id); int L(string id) => S.Off.Contains(id) ? 0 : Level(id);
        public double Price(string id) { var u = Find(id); if (u == null) return 0; double p = u.Cost * Math.Pow(u.Growth, Level(id)); if (u.Tune) p *= Dear(); if (u.Coin == Coin.Pounds) { if (Level("sp_spanners") > 0) p *= .67; p = Nice(p); } else p = Math.Round(p); return p; }
        /// <summary>After a thaw everybody is back at work, and they want paying.</summary>
        double Dear() => Math.Pow(Balance.Inflation, springs);
        /// <summary>Buys as many levels as the money allows. Returns how many.</summary>
        public int BuyMax(string id) { int n = 0; while (n < 20 && Buy(id)) n++; return n; }
        static double Nice(double p) { if (p < 100) return Math.Round(p); double k = Math.Pow(10, Math.Floor(Math.Log10(p)) - 1); return Math.Round(p / k) * k; }
        /// <summary>On the wall at all. Parts further along show once their region is reached; springs show once somebody has joined.</summary>
        public bool Visible(string id) { var u = Find(id); if (u == null) return false; if (Level(id) > 0) return true; if (u.Coin == Coin.Spring) return false; return (int)u.From <= S.Act && (u.Needs == null || Level(u.Needs) > 0); }
        double Purse(Coin c) => c == Coin.Pounds ? S.Pounds : c == Coin.Biscuits ? S.Biscuits : S.Spring;
        public bool CanBuy(string id) { var u = Find(id); return u != null && Visible(id) && Level(id) < u.Max && u.Coin != Coin.Spring && Purse(u.Coin) + 1e-6 >= Price(id); }
        public bool Buy(string id)
        {
            if (!CanBuy(id)) return false; var u = Find(id); double p = Price(id); if (u.Coin == Coin.Pounds) S.Pounds = Math.Max(0, S.Pounds - p); else S.Biscuits = Math.Max(0, S.Biscuits - p); int l = Level(id) + 1; S.Levels[id] = l; S.Off.Remove(id);
            if (u.Group == "blade") foreach (var o in all) if (o.Group == "blade" && o != u && Level(o.Id) > 0) S.Off.Add(o.Id);
            if (id.StartsWith("driver_") && id != "driver_fast") Hire(id); if (id == "flask") S.FlaskFull = true; Refit(); Say(Ev.Bought, l, p, id); Radio.Bought(id, l); return true;
        }
        /// <summary>Bolt-ons go back for all of their money. Not tune-ups, not people, not anything something else hangs from.</summary>
        public bool CanRefund(string id) { var u = Find(id); if (u == null || Level(id) == 0 || u.Tune || u.Coin == Coin.Spring || u.Slot == Slot.Crew) return false; foreach (var o in all) if (o.Needs == id && Level(o.Id) > 0) return false; return id != "teastall" || S.Stalls.Count == 0; }
        public bool Refund(string id)
        {
            if (!CanRefund(id)) return false; var u = Find(id); double back = 0; int l = Level(id); while (l > 0) { S.Levels[id] = --l; back += Price(id); } S.Levels.Remove(id); S.Off.Remove(id); if (u.Coin == Coin.Pounds) S.Pounds += back; else S.Biscuits += back;
            if (u.Group == "blade" && !BladeOn()) BestBlade(); Refit(); Say(Ev.Toast, text: u.Name + " went back. Every penny returned."); return true;
        }
        bool BladeOn() { foreach (var o in all) if (o.Group == "blade" && Active(o.Id)) return true; return false; }
        void BestBlade() { for (int i = all.Length - 1; i >= 0; i--) if (all[i].Group == "blade" && Level(all[i].Id) > 0) { S.Off.Remove(all[i].Id); return; } }
        /// <summary>Bolts an owned part on or off. Blades swap with each other.</summary>
        public void Toggle(string id)
        {
            var u = Find(id); if (u == null || Level(id) == 0 || u.Coin == Coin.Spring) return; if (S.Off.Contains(id)) { S.Off.Remove(id); if (u.Group != null) foreach (var o in all) if (o.Group == u.Group && o != u && Level(o.Id) > 0) S.Off.Add(o.Id); } else S.Off.Add(id); Refit();
        }

        /// <summary>Works out what the truck can do from what is bolted to her.</summary>
        public void Refit()
        {
            springs = 0; foreach (var o in all) if (o.Coin == Coin.Spring && Level(o.Id) > 0) springs++;
            var b = new Blade { Width = 2.9f, Bite = 1.05f, Throw = 2.2f, Angle = .42f, Cast = Cast.Right }; float push = 1; string bid = "blade_1";
            if (L("rotary") > 0) { b.Width = 5.2f; b.Bite = 7; b.Throw = 22; b.Angle = 0; b.Cast = Cast.Far; push = 4.6f; bid = "rotary"; }
            else if (L("blower") > 0) { b.Width = 4.2f; b.Bite = 3.4f; b.Throw = 15; b.Angle = 0; b.Cast = Cast.Far; push = 2.6f; bid = "blower"; }
            else if (L("blade_v") > 0) { b.Width = 4; b.Bite = 2.3f; b.Throw = 3.6f; b.Angle = 0; b.Cast = Cast.Both; b.Vee = true; push = 1.7f; bid = "blade_v"; }
            else if (L("blade_2") > 0) { b.Width = 3.8f; b.Bite = 1.4f; b.Throw = 2.9f; push = 1.2f; bid = "blade_2"; }
            int mb = L("mouldboard"), ed = L("edge"); b.Bite *= MathF.Pow(1.18f, mb); b.Width += .14f * mb; push *= MathF.Pow(1.08f, ed) * MathF.Pow(1.04f, mb); b.Scrape = ed > 0 || L("carbide") > 0;
            var t = new Stats { BladeId = bid }; t.Push = push * (float)Math.Pow(Balance.SpringPush, springs) * MathF.Pow(Balance.EnginePush, L("engine")) * MathF.Pow(1.12f, L("ballast")); t.TopSpeed = 8 + .8f * L("gearbox") + .1f * L("engine") + .5f * springs; t.Turn = 1 + .06f * L("gearbox") + (L("chains") > 0 ? .35f : 0) + .05f * L("ballast");
            t.HeatMax = MathF.Pow(1.27f, L("heater")); t.HeatDrain = MathF.Pow(.88f, L("rug")) * (L("cat") > 0 ? .85f : 1); t.StoveFloor = L("cat") > 0 ? .14f : 0; t.WarmReach = Level("sp_urns") > 0 ? 2 : 1;
            t.Flame = L("flame") > 0; t.MeltRadius = 2.6f + .7f * L("flame_long"); t.MeltRate = 1.6f + .8f * L("flame_long"); t.Brine = L("brine") > 0; t.BrineWidth = t.Brine ? 4.2f + 1.4f * L("brine_wide") + (L("beet") > 0 ? 1 : 0) : 0;
            t.LightRange = 30 + 16 * L("lights"); t.Boost = L("boost") > 0; t.BoostPower = t.Boost ? 2.2f + .55f * L("boost_long") : 0; t.ChargeTime = 1.5f - .2f * L("boost_long"); t.AutoBoost = Level("sp_brass") > 0; if (t.AutoBoost && !t.Boost) { t.Boost = true; t.BoostPower = 2.2f; }
            t.Horn = L("horn") > 0; t.HornRange = t.Horn ? 70 : 6; t.Tow = L("tow") > 0; t.TowRange = t.Tow ? 9.5f : 0; t.Chains = L("chains") > 0; t.Sledge = L("sledge") > 0; t.Flask = L("flask") > 0; t.Probe = L("probe") > 0; t.Aerial = L("aerial") > 0; t.Cat = L("cat") > 0; t.WingR = L("wing_r") > 0; t.WingL = L("wing_l") > 0 && t.WingR; t.WingWidth = 1.7f;
            t.Grit = L("grit") > 0; t.Dispatch = Level("dispatch") > 0; t.Rotary = bid == "rotary"; t.Bus = L("bus") > 0; t.TeaStall = Level("teastall") > 0; t.Market = L("market") > 0; t.SnowPrice = t.Market ? .28f : 0; t.IceRate = (L("carbide") > 0 ? 1.1f : .3f) * (Level("sp_skaters") > 0 ? 3 : 1); t.Skaters = Level("sp_skaters") > 0; t.Anglers = Level("sp_anglers") > 0; t.Guide = Level("sp_guide") > 0; t.Projectionist = Level("sp_cinema") > 0;
            t.Drivers = S.Drivers.Count; t.DriverSpeed = 6 * MathF.Pow(1.16f, L("driver_fast")) * (Level("sp_trams") > 0 ? 2 : 1); t.TownRate = (float)Math.Pow(Balance.FundPay, L("roadfund")); t.DigRate = 1;
            t.Blade = b; T = t; payMul = (1 + .12 * ed) * (1 + .12 * L("gritbins")) * (1 + .08 * L("lights")) * (L("beet") > 0 ? 1.15 : 1); trafficMul = t.TownRate * (t.Grit ? 1.35 : 1) * (L("bunting") > 0 ? 1.3 : 1) * (Level("sp_skaters") > 0 ? 1.5 : 1) * (L("beet") > 0 ? 1.3 : 1) * (1 + .1 * L("gritbins")) * (1 + .02 * Math.Min(60, S.Homes)); stale = true; FindWarm();
        }

        /// <summary>How much this depth holds her back: 0 nothing, 1 half speed.</summary>
        float Resist(float depth, int region) { if (!(depth > 0)) return 0; float r = 1.567f * (float)Balance.Heavy[region] * MathF.Pow(depth, 1.171f) / MathF.Max(.1f, T.Push); if (depth > T.Blade.Bite) r *= 1 + .22f * (depth - T.Blade.Bite); return r; }
        /// <summary>Metres per second on the flat in this much of a region's snow.</summary>
        public float SpeedIn(float depth, int region) => T.TopSpeed / (1 + Resist(depth, Math.Clamp(region, 0, 4)));
        /// <summary>Metres per second she can keep up. slope is rise over run in the direction of travel.</summary>
        public float SpeedLimit(float depth, float slope, bool ice)
        {
            if (float.IsNaN(depth)) depth = 0; if (float.IsNaN(slope)) slope = 0; float v = T.TopSpeed / (1 + Resist(depth, Here)); if (slope > 0 && !T.Guide) v /= 1 + slope * (T.Chains ? 1.1f : 2.6f) / MathF.Sqrt(MathF.Max(1, T.Push * .35f)); else if (slope < 0) v *= 1 + MathF.Min(.18f, -slope * .8f);
            if (ice && !T.Chains) v *= .86f; if (iced > 0) v = MathF.Min(v * .3f, 1.6f); return iced > 0 ? MathF.Max(.8f, v) : MathF.Max(1.2f, v);
        }
    }
}
