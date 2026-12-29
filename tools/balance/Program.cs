using System; using System.Collections.Generic; using System.Linq; using System.Diagnostics; using TenFoot;

/// <summary>How somebody plays.</summary>
sealed class Style { public string Name; public float Dig, WarmAt, Turn, Think, Waste, Wander; public float Main = 110, Look; public double Rest, RestEvery; public int Seed; }

/// <summary>Plays the real Rules on the real County with the real snow. Drives like a truck, not like a cursor.</summary>
sealed class Bot
{
    readonly County c; readonly SnowField f; public Rules R; readonly Style st; readonly bool loud; readonly Random rnd; V2 pos; float yaw, v; public double T; readonly List<V2>[] cells; public readonly List<string> Log = new(); double lastNew; public double Gap, GapAt; string gapWhat = ""; readonly HashSet<string> seen = new(); double lastShop, moved, restAt; public double Ended = -1, FirstMoney = -1, FirstBuy = -1, FirstCan = -1, Act1 = -1; public string Bad; readonly double[] actAt = { 0, -1, -1, -1, -1 }, thawAt = { -1, -1, -1, -1, -1 }; public int Tows, Shops, Bought; public double PloughT, WarmT, RoadT, ShopT; bool hot; double afterThaw = -1, rateBefore; string mode = "p"; readonly List<string> marks = new();
    public Bot(County c, Style s, bool loud) { this.c = c; st = s; this.loud = loud; rnd = new Random(s.Seed); f = new SnowField(c); R = new Rules(c, f); pos = c.Start; yaw = c.StartYaw; cells = new List<V2>[c.Segments.Length + c.Sites.Length + 1]; for (int i = 0; i < cells.Length; i++) cells[i] = new(); for (int z = 0; z < 1024; z++) for (int x = 0; x < 1024; x++) { int o = c.Owner[(z * 2 + 1) * County.OwnN + x * 2 + 1]; if (o > 0 && o < cells.Length) cells[o].Add(new V2(x + .75f, z + .75f)); } }
    static string Clock(double t) => $"{(int)t / 3600}:{(int)t / 60 % 60:00}:{(int)t % 60:00}"; void Say(string s) { string l = $"{Clock(T)}  {s}"; Log.Add(l); if (loud) Console.WriteLine(l); }
    void New(string what) { double g = T - lastNew; if (g > Gap) { Gap = g; GapAt = lastNew; gapWhat = what; } if (g > 150) marks.Add($"{Clock(lastNew)}+{g:0}s"); lastNew = T; }
    public string GapText => $"{Gap:0} s from {Clock(GapAt)} until {gapWhat}"; public string Long => string.Join(" ", marks);
    void Tick(float dt)
    {
        T += dt; double w0 = R.S.TotalPounds; int h0 = R.S.Act; idle[h0] += R.Income * dt; R.Tick(dt, pos, v); act[h0] += R.S.TotalPounds - lastTotal; lastTotal = R.S.TotalPounds; if (double.IsNaN(R.S.Pounds) || double.IsInfinity(R.S.Pounds) || R.S.Pounds < 0 || R.S.Biscuits < 0 || float.IsNaN(R.S.Heat) || R.S.Heat < 0 || R.S.Heat > 1 || double.IsNaN(R.Income) || double.IsInfinity(R.Income) || R.Income < 0) Bad ??= $"bad number at {Clock(T)}: {R.S.Pounds} {R.S.Biscuits} {R.S.Heat} {R.Income}";
        if (mode == "p") PloughT += dt; else if (mode == "w") WarmT += dt; else if (mode == "r") RoadT += dt; else ShopT += dt;
        if (FirstMoney < 0 && R.S.TotalPounds >= 1) FirstMoney = T; bool can = false; foreach (var u in R.All) if (R.CanBuy(u.Id)) { can = true; if (seen.Add("can " + u.Id + R.Level(u.Id) + (u.Tune ? "t" + R.S.Thawed.Count(x => x) : ""))) New("can afford " + u.Name); } if (can && FirstCan < 0) FirstCan = T; if (can) { New("something affordable"); } if (R.S.Pounds < 0) Bad = "debt";
        while (R.Events.Count > 0) { var e = R.Events.Dequeue(); switch (e.Kind) { case Ev.ActStart: actAt[e.A] = T; if (Act1 < 0) Act1 = T; Say($"ACT {e.A} {c.Regions[e.A].Name}   {Words.Money(R.S.Pounds)}, {Words.Money(R.Income)}/s"); New("act"); break; case Ev.ThawStart: thawAt[e.A] = T; if (Act1 < 0) Act1 = T; New("thaw"); break; case Ev.ThawDone: New("thaw done"); break; case Ev.Towed: Tows++; pos = e.At; v = 0; break; case Ev.Avalanche: R.AvalancheDone(e.A); New("avalanche"); break; case Ev.SiteOpen: if (seen.Add("kind" + c.Sites[e.A].Kind)) New("first " + c.Sites[e.A].Kind); break; case Ev.Notice: Say("the Notice"); New("notice"); break; case Ev.Ending: Ended = T; Say("ENDING"); New("ending"); break; case Ev.Radio: if (e.Text.Length > 150) Bad ??= "long line: " + e.Text; break; } }
    }
    void Wait(double s, string m) { string was = mode; mode = m; v = 0; for (; s > 0; s -= .2) Tick(.2f); mode = was; }
    float FloorAt(V2 p) => c.Ground(p.X, p.Z) + (R.S.Thawed[3] ? 0 : c.PackAt(p.X, p.Z));
    /// <summary>One step towards a place. Returns true when it is under the blade.</summary>
    bool Step(V2 goal, bool plough, float dt = .1f)
    {
        V2 to = goal - pos; float want = to.Yaw, off = Mth.Angle(yaw, want), rate = R.T.Turn * st.Turn; float turn = Mth.Clamp(off, -rate * dt, rate * dt); float y0 = yaw; yaw += turn; V2 d = V2.Dir(yaw); V2 e0 = pos + V2.Dir(y0) * 4.1f, e1 = pos + d * 4.1f; float depth = plough ? f.Depth(e1.X + d.X * .4f, e1.Z + d.Z * .4f) : 0; float slope = (FloorAt(e1) - FloorAt(pos)) / 4.1f; bool ice = c.SurfaceAt(pos.X, pos.Z) == Surf.Ice && !R.S.Thawed[1];
        float max = R.SpeedLimit(depth, slope, ice) * st.Waste; if (MathF.Abs(off) > .5f) max = MathF.Min(max, MathF.Max(1.6f, to.Len * .5f)); max = MathF.Min(max, 3 + to.Len * 1.2f); v = v < max ? MathF.Min(max, v + 3.2f * dt) : MathF.Max(max, v - 9 * dt); V2 np = pos + d * (v * dt); V2 b1 = np + d * 4.1f; if (plough) R.Plough(e0, y0, b1, yaw, dt); pos = np; Tick(dt); return (goal - pos).Len < 1.6f || (goal - b1).Len < 1.3f;
    }
    int NearOpen(V2 p, bool linked) { int b = -1; float bd = 1e9f; foreach (var g in c.Segments) if (R.S.SegOpen[g.Id] && (!linked || R.Connected(g.Id))) { float d = (g.Mid - p).Len; if (d < bd) { bd = d; b = g.Id; } } return b; }
    /// <summary>Along open roads if it is any distance, otherwise straight there.</summary>
    void Go(V2 to, string m, float stop = 4)
    {
        string was = mode; mode = m; double t0 = T; if ((to - pos).Len > 80) { int a = NearOpen(pos, false), b = NearOpen(to, false); if (a >= 0 && b >= 0) { var prev = new int[c.Segments.Length]; Array.Fill(prev, -2); var q = new Queue<int>(); q.Enqueue(a); prev[a] = -1; while (q.Count > 0) { int i = q.Dequeue(); if (i == b) break; foreach (int j in c.Segments[i].Next) if (prev[j] == -2 && R.S.SegOpen[j]) { prev[j] = i; q.Enqueue(j); } } if (prev[b] != -2) { var way = new List<int>(); for (int i = b; i >= 0; i = prev[i]) way.Add(i); way.Reverse(); foreach (int i in way) { V2 g = c.Segments[i].Mid; if ((g - pos).Len < 8) continue; double lim = T + 60; while ((g - pos).Len > 7 && T < lim) { Step(g, false); if (m == "r" && hot == false && R.S.Heat < st.WarmAt && !R.InWarm) { Warm(); } } } } } }
        double end = T + 90; while ((to - pos).Len > stop && T < end) Step(to, false); mode = was;
    }
    void Warm() { if (hot) return; hot = true; V2 w = R.NearestWarm(pos); Go(w, "w", 5); double end = T + 12; while (R.S.Heat < .96f && T < end) { v = 0; mode = "w"; Tick(.1f); } mode = "p"; hot = false; }
    void Heat() { if (R.S.Heat < st.WarmAt && !R.InWarm) { V2 back = pos; Warm(); if ((back - pos).Len > 90) Go(back, "r"); } }
    float Done(int o) => o < c.Segments.Length ? R.S.SegOpen[o] ? 1 : 0 : R.S.SiteOpen[o - c.Segments.Length] ? 1 : 0;
    void Dig(int o)
    {
        mode = "p"; double end = T + (o < c.Segments.Length ? 420 : 200); if (o < c.Segments.Length && c.Segments[o].RoadId >= 0)
        {
            var g = c.Segments[o]; var rd = c.Roads[g.RoadId]; float w = R.T.Blade.Width + (R.T.WingR ? 1.5f : 0) + (R.T.WingL ? 1.5f : 0); int n = Math.Max(1, (int)MathF.Ceiling((rd.HalfWidth * 2 - .3f) / (w * .88f))); bool fwd = (rd.At(g.S0) - pos).Len < (rd.At(g.S1) - pos).Len;
            for (int k = 0; k < n && Done(o) < 1; k++) { float off = n == 1 ? 0 : Mth.Lerp(-rd.HalfWidth + w * .45f, rd.HalfWidth - w * .45f, (float)k / (n - 1)); if (st.Wander > 0) off += ((float)rnd.NextDouble() - .5f) * st.Wander; for (float s = 0; s <= g.S1 - g.S0 + .1f; s += 6) { float q = fwd ? g.S0 + s : g.S1 - s; V2 p = rd.At(q) + rd.Dir(q).Right * off; double lim = T + 40; while (!Step(p, true) && T < lim) { } Heat(); if (Done(o) >= 1) break; } fwd = !fwd; }
        }
        while (Done(o) < 1 && T < end)
        {
            V2 best = default; float bs = 1e9f; V2 d = V2.Dir(yaw); foreach (var p in cells[o + 1]) { if (f.Depth(p.X, p.Z) < .05f) continue; V2 q = p - pos; float l = q.Len, s = l + MathF.Abs(Mth.Angle(yaw, q.Yaw)) * 5; if (l < 4) s += 12; if (s < bs) { bs = s; best = p; } } if (bs > 1e8f) { Tick(.1f); if (Done(o) < 1 && T > end - 100) break; continue; }
            V2 past = best + (best - pos).Unit * 2.5f; double lim = T + 25; while (!Step(past, true) && T < lim) if (f.Depth(best.X, best.Z) < .04f && (best - pos).Len < 4.5f) break; Heat();
        }
        if (Done(o) < 1) { seen.Add("skip" + o + "@" + (int)(T / 600)); if (loud) Say($"  gave up on {(o < c.Segments.Length ? c.Segments[o].Name + " #" + o : c.Sites[o - c.Segments.Length].Name)} at {(o < c.Segments.Length ? f.SegmentDone(o) : f.SiteDone(o - c.Segments.Length)):0.00}"); } else if (o >= c.Segments.Length) Wait(st.Think, "p");
    }
    bool ShopWorth() { int n = 0; bool big = false; foreach (var u in R.All) if (R.CanBuy(u.Id)) { n++; if (u.Big) big = true; } if (n == 0) return false; float d = (pos - c.Depot).Len; double since = T - lastShop; if (d < 140) return big || n >= 2 || since > 60; if (d < 400) return big && since > 100 || n >= 4 && since > 120 || since > 200; return big && since > 150 || n >= 5 && since > 200 || since > 300; }
    /// <summary>The milkman: from the map to any warm place, for nothing. About eight seconds with the menus.</summary>
    void Lift(V2 to) { if ((to - pos).Len < 150) { Go(to, "r"); return; } Wait(8, "r"); pos = to; v = 0; Lifts++; }
    public int Lifts;
    void Shop()
    {
        V2 from = pos; Lift(c.Depot); lastShop = T; Shops++; Wait(4 + st.Think, "s"); var got = new List<string>();
        for (int k = 0; k < 60; k++) { Upgrade best = null; double bs = 1e300; foreach (var u in R.All) if (R.CanBuy(u.Id)) { double s = R.Price(u.Id) * (u.Big ? .15 : 1) * (u.Slot is Slot.Engine or Slot.Blade ? .6 : 1) * (u.Coin == Coin.Biscuits ? .01 : 1); if (u.Id.StartsWith("sp_")) continue; if (s < bs) { bs = s; best = u; } } if (best == null) break; if (!R.Buy(best.Id)) break; Bought++; if (FirstBuy < 0) FirstBuy = T; got.Add(best.Name + (best.Max > 1 ? " " + R.Level(best.Id) : "")); New("bought " + best.Name); Wait(1.2 + st.Think * .2, "s"); }
        if (R.T.TeaStall && R.StallsLeft > 0) { } Say($"shop: {string.Join(", ", got)}   left {Words.Money(R.S.Pounds)} + {R.S.Biscuits:0} b, {Words.Money(R.Income)}/s"); if ((from - pos).Len > 150) { V2 w = R.NearestWarm(from); Lift(w); }
    }
    public void Play(double limit)
    {
        Wait(2, "p"); while (T < limit && Ended < 0 && Bad == null)
        {
            if (st.Rest > 0 && T > restAt) { restAt = T + st.RestEvery; V2 w = R.NearestWarm(pos); Go(w, "r"); Wait(st.Rest, "w"); }
            if (ShopWorth()) { Shop(); continue; } if (R.T.TeaStall && R.StallsLeft > 0 && (R.NearestWarm(pos) - pos).Len > 60 && R.S.Act > 0) R.PlaceStall(pos);
            int reg = 0; while (reg < 4 && R.S.Thawed[reg]) reg++; if (reg < 4 && R.CanThaw(reg) && (R.RegionDug(reg) >= st.Dig || Pick(reg) < 0)) { var ch = R.ThawChoices(reg); string pick = rnd.NextDouble() < .5 ? ch.a : ch.b; Far(c.Regions[reg].ThawFrom); Say($"THAW {c.Regions[reg].Name} with {R.Find(pick).Name}   dug {R.RegionDug(reg):0.00}, {Words.Money(R.S.Pounds)}, {Words.Money(R.Income)}/s, total {Words.Money(R.S.TotalPounds)}, tows {Tows}"); R.Thaw(reg, pick); Wait(20, "s"); lastShop = T; continue; }
            if (R.NoticeReady && !R.S.Notice) { Far(R.NoticeAt); Wait(2, "s"); continue; }
            if (reg == 4 && R.S.Notice && R.RegionProgress(4) > .999f && (R.RegionDug(4) >= st.Dig || Pick(4) < 0)) { Go(c.Machine, "r", 6); if (!R.DeliverNotice(pos)) { Bad = "the machine refused"; } Wait(1, "s"); continue; }
            int o = Pick(reg); if (o < 0) { if (reg < 4 && !R.CanThaw(reg)) { seen.RemoveWhere(x => x.StartsWith("skip")); if (++stuck > 5) { Bad = $"stuck in region {reg}: main {R.RegionProgress(reg):0.00} dug {R.RegionDug(reg):0.00}"; } } Wait(1, "p"); continue; }
            if (o == -5) continue; V2 at = o < c.Segments.Length ? Near(o) : c.Sites[o - c.Segments.Length].Pos; if ((at - pos).Len > 75) Far(at); Heat(); if (T > 20) Wait(st.Look, "p"); Dig(o); if (afterThaw >= 0) { }
        }
    }
    void Far(V2 to) { V2 w = R.NearestWarm(to); if ((to - pos).Len > 220 && (w - to).Len < (to - pos).Len - 160) Lift(w); Go(to, "r", 10); }
    int stuck; double lastTotal; readonly double[] idle = new double[5], act = new double[5]; V2 Near(int o) { var g = c.Segments[o]; if (g.RoadId < 0) return g.Mid; var r = c.Roads[g.RoadId]; V2 a = r.At(g.S0), b = r.At(g.S1); return (a - pos).Len < (b - pos).Len ? a : b; }
    int Pick(int reg)
    {
        for (int i = 0; i < c.Slopes.Length; i++) if (!R.S.SlopeGone[i] && c.Slopes[i].Blocks.All(b => (int)c.Segments[b].Region == reg)) { int b = c.Slopes[i].Blocks.Min(); if (b > 0 && R.S.SegOpen[b - 1]) { Go(c.Slopes[i].Trigger, "r", 5); Wait(3, "p"); if (R.Horn(pos, yaw)) { Wait(8, "p"); return -5; } } }
        int best = -1; float bs = 1e9f; bool main = R.RegionProgress(reg) > .999f; int next = c.Segments.Where(g => g.Main && !R.S.SegOpen[g.Id]).OrderBy(g => g.Order).Select(g => g.Id).DefaultIfEmpty(-1).First(); string sk = "@" + (int)(T / 600); if (next >= 0 && main && reg < 4 && (int)c.Segments[next].Region == reg + 1 && R.RegionProgress(reg + 1) < .28f && !R.SegBlocked(next) && R.RegionDug(reg) < Rules.ThawNeed && !seen.Contains("skip" + next + sk)) return next;
        foreach (var g in c.Segments) { if ((int)g.Region != reg || R.S.SegOpen[g.Id] || R.SegBlocked(g.Id) || seen.Contains("skip" + g.Id + sk)) continue; if (g.Main && g.Id != next) continue; bool touch = g.Main || g.Next.Any(j => R.S.SegOpen[j]) || g.Next.Length == 0; if (!touch) continue; float d = (Near(g.Id) - pos).Len - (g.Main ? st.Main : 0); if (st.Dig < .7f && !g.Main && !main) d += 60; if (d < bs) { bs = d; best = g.Id; } }
        foreach (var t in c.Sites) { if ((int)t.Region != reg || R.S.SiteOpen[t.Id] || t.NeedsThaw && !R.S.Thawed[reg] || seen.Contains("skip" + (c.Segments.Length + t.Id) + sk)) continue; float d = (t.Pos - pos).Len + 8; if (st.Dig < .7f && !main) d += 40; int ns = NearOpen(t.Pos, false); if (ns < 0 || (c.Segments[ns].Mid - t.Pos).Len > 70) continue; if (d < bs) { bs = d; best = c.Segments.Length + t.Id; } } return best;
    }
    public string Report() { var s = new List<string> { $"money after {FirstMoney:0.0} s, first thing affordable {FirstCan:0} s, first bought {FirstBuy:0} s", $"acts at {string.Join(" ", actAt.Select(x => x < 0 ? "-" : Clock(x)))}, thaws at {string.Join(" ", thawAt.Select(x => x < 0 ? "-" : Clock(x)))}, ending {(Ended < 0 ? "never" : Clock(Ended))}", $"longest wait with nothing new: {GapText}; over 150 s: {Long}", $"{Bought} bought in {Shops} visits, {Tows} tows, {Lifts} lifts, {R.S.SegOpen.Count(x => x)} of {c.Segments.Length} roads, {R.S.SiteOpen.Count(x => x)} of {c.Sites.Length} sites, earned {Words.Money(R.S.TotalPounds)}, ploughing {PloughT / 60:0} min, warming {WarmT / 60:0}, driving {RoadT / 60:0}, shop {ShopT / 60:0}", $"earned per act (share that came by itself): {string.Join(", ", act.Select((x, i) => $"{Words.Money(x)} ({(x > 0 ? idle[i] / x * 100 : 0):0} %)"))}", $"not bought: {string.Join(", ", R.All.Where(u => R.Level(u.Id) < u.Max && u.Coin != Coin.Spring).Select(u => u.Id + (u.Max > 1 ? " " + R.Level(u.Id) + "/" + u.Max : "")))}" }; if (Bad != null) s.Add("BAD: " + Bad); return string.Join("\n", s); }
}
static class Program
{
    static readonly Style[] Styles = { new() { Name = "careful", Dig = .97f, WarmAt = .32f, Turn = 1.25f, Think = 2.6f, Look = 3, Waste = .88f, Wander = .3f, Seed = 11 }, new() { Name = "sloppy", Dig = .6f, WarmAt = .12f, Turn = .9f, Think = 1, Look = 1.5f, Waste = .78f, Wander = 1.6f, Seed = 23 }, new() { Name = "idle", Dig = .6f, WarmAt = .3f, Turn = 1.05f, Think = 4, Look = 4, Waste = .8f, Wander = .8f, Rest = 75, RestEvery = 200, Seed = 5 } };
    static int Main(string[] a)
    {
        var sw = Stopwatch.StartNew(); var c = County.Build(); bool loud = a.Contains("-v"); string who = a.FirstOrDefault(x => !x.StartsWith("-") && !x.Contains('=')) ?? "all"; int fails = 0;
        foreach (var kv in a.Where(x => x.Contains('='))) { var q = kv.Split('='); double val = double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); var fi = typeof(Balance).GetField(q[0].Split('.')[0]); if (fi != null) { if (fi.FieldType == typeof(double)) fi.SetValue(null, val); else if (fi.FieldType == typeof(float)) fi.SetValue(null, (float)val); else ((double[])fi.GetValue(null))[int.Parse(q[0].Split('.')[1])] = val; } else { var u = Upgrades.All.First(x => x.Id == q[0].Split('.')[0]); if (q[0].EndsWith(".g")) u.Growth = val; else if (q[0].EndsWith(".m")) u.Max = (int)val; else u.Cost = val; } }
        if (who == "map") { Map(c); return 0; }
        if (who is "all" or "test") { fails += Test(c); if (who == "test") return fails > 0 ? 1 : 0; }
        foreach (var s in Styles) { if (who != "all" && who != s.Name) continue; sw.Restart(); var b = new Bot(c, s, loud); using var pulse = loud ? new System.Threading.Timer(_ => Console.WriteLine($"    [{sw.Elapsed.TotalSeconds:0} s real, {b.T:0} s played]"), null, 5000, 5000) : null; b.Play(8 * 3600); Console.WriteLine($"== {s.Name} ({sw.Elapsed.TotalSeconds:0.0} s)\n{b.Report()}"); bool ok = b.Bad == null && b.Ended > 0 && b.Gap <= 240; if (s.Name == "careful" && (b.Ended < 2.5 * 3600 || b.Ended > 4 * 3600)) ok = false; if (s.Name != "idle" && (b.FirstCan > 45 || b.FirstMoney > (s.Name == "sloppy" ? 12 : 6) || b.Act1 > 900)) ok = false; Console.WriteLine(ok ? "PASS" : "FAIL"); if (!ok) fails++; }
        return fails > 0 ? 1 : 0;
    }
    /// <summary>Saves, damaged saves, clocks, the shop and the end.</summary>
    static int Test(County c)
    {
        int bad = 0; void Is(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("test failed: " + what); } }
        var f = new SnowField(c); var r = new Rules(c, f); for (int i = 0; i < 400; i++) { V2 a = c.Start + new V2(i * .15f, 0), b = a + new V2(.15f, 0); r.Plough(a + new V2(4.1f, 0), MathF.PI / 2, b + new V2(4.1f, 0), MathF.PI / 2, .033f); r.Tick(.033f, b, 4.5f); r.Events.Clear(); } Is(r.S.Pounds > 10, "ploughing pays");
        r.S.Pounds = 1e7; r.S.Biscuits = 500; r.S.Act = 4; foreach (var u in r.All) if (u.Coin != Coin.Spring) while (r.Level(u.Id) < u.Max) { if (!r.Buy(u.Id)) { r.S.Pounds += 1e9; if (!r.Buy(u.Id)) { Is(false, "cannot buy " + u.Id); break; } } } Is(r.T.Blade.Width > 5 && r.S.Drivers.Count == 4, "everything bolted on"); double was = r.S.Pounds; double cost = 0; r.Toggle("blade_v"); Is(r.T.BladeId == "blade_v", "blades swap"); r.Toggle("rotary"); Is(r.T.BladeId == "rotary", "blades swap back"); Is(r.Refund("rotary") && r.S.Pounds > was + 1000 && r.T.BladeId != "rotary", "refund"); cost = r.S.Pounds - was; Is(r.Buy("rotary") && Math.Abs(r.S.Pounds - was) < 1, "refund is in full: " + cost);
        r.PlaceStall(new V2(300, 300)); r.StartRecording(0); for (int i = 0; i < 200; i++) r.Tick(.1f, new V2(250 + i * .5f, 112), 5); r.StopRecording(); Is(!r.S.Drivers[0].Auto && r.S.Drivers[0].Path.Length > 100, "a round is learned"); r.S.SegOpen[0] = r.S.SegOpen[1] = true; r.S.SavedAt = 1000000; r.S.Yaw = 1.234f;
        string t = r.SaveText(); var g = Rules.LoadText(c, new SnowField(c), t); Is(Math.Abs(g.S.Pounds - r.S.Pounds) < 1 && g.S.Biscuits == r.S.Biscuits && g.S.Levels.Count == r.S.Levels.Count && g.S.SegOpen[1] && g.S.Drivers.Count == 4 && !g.S.Drivers[0].Auto && (g.S.Drivers[0].Path[50] - r.S.Drivers[0].Path[50]).Len < .06f && g.S.Stalls.Count == 1 && g.T.BladeId == r.T.BladeId && Math.Abs(g.T.Push - r.T.Push) < .01f, "save and load"); Is(g.Snow.SegmentDone(1) > .95f, "open roads are clear after loading without snow");
        foreach (long now in new[] { 0L, 999000L, -5L, 1000010L, long.MaxValue, long.MinValue }) { var h = Rules.LoadText(c, new SnowField(c), t); double p = h.S.Pounds; var w = h.Offline(now); Is(w.Pounds == 0 && h.S.Pounds == p, "odd clock " + now); } { var h = Rules.LoadText(c, new SnowField(c), t); var w = h.Offline(1000000 + 3600); Is(w.Pounds > 0 && Math.Abs(w.Pounds - 3600 * h.Income) < 1 + w.Pounds * .01 && w.Lines.Length > 1, "an hour away"); var k = Rules.LoadText(c, new SnowField(c), t).Offline(1000000 + 86400 * 9); Is(Math.Abs(k.Pounds - w.Pounds * 12) < 1 + k.Pounds * .01, "twelve hours at most"); }
        var rnd = new Random(1); for (int n = 0; n < 60; n++) { var ch = t.ToCharArray(); for (int k = 0; k < 40; k++) ch[rnd.Next(ch.Length)] = (char)rnd.Next(32, 127); try { var h = Rules.LoadText(c, f, n % 3 == 0 ? new string(ch).Substring(0, rnd.Next(ch.Length)) : new string(ch)); h.Tick(.1f, h.S.Pos, 0); Is(h.S.Pounds >= 0 && !double.IsNaN(h.Income) && !double.IsInfinity(h.Income) && h.S.Heat is >= 0 and <= 1, "damaged save gives sense"); } catch (Exception e) { Is(false, "damaged save throws: " + e.Message); } } foreach (string junk in new[] { null, "", "{}", "tenfoot=1", "tenfoot=1\npounds=-5\nlevels=engine:99,nonsense:3\nend=1" }) { var h = Rules.LoadText(c, f, junk); Is(h.S.Pounds == 0 && h.Level("engine") <= 8, "junk save"); }
        foreach (var l in StoryLines.All) Is(l.Text.Length is > 3 and <= 150 && !l.Text.Contains('!'), "line: " + l.Text); r.Tick(float.NaN, c.Start, 0); r.Tick(.1f, new V2(float.NaN, 0), float.NaN); Is(!float.IsNaN(r.S.Pos.X), "not a number"); for (float d = 0; d < 12; d += .25f) Is(r.SpeedLimit(d, 0, false) >= .8f, "never stuck"); Is(!string.IsNullOrEmpty(r.Hint()), "always a hint"); Console.WriteLine($"{StoryLines.All.Count} lines on the radio, tests {(bad == 0 ? "PASS" : "FAIL")}"); return bad;
    }
    static void Map(County c)
    {
        Console.WriteLine($"{c.Roads.Length} roads, {c.Segments.Length} segments, {c.Sites.Length} sites"); for (int r = 0; r < 5; r++) { var g = c.Segments.Where(x => (int)x.Region == r).ToArray(); var s = c.Sites.Where(x => (int)x.Region == r).ToArray(); Console.WriteLine($"{c.Regions[r].Name,-16} seg {g.Length,3} area {g.Sum(x => x.Area),7:0}  main {g.Count(x => x.Main),3} area {g.Where(x => x.Main).Sum(x => x.Area),6:0}  sites {s.Length,3} area {s.Sum(x => x.Area),6:0} biscuits {s.Sum(x => x.Biscuits),3}  snow on main {g.Where(x => x.Main).Average(x => c.BaseSnow(x.Mid.X, x.Mid.Z)):0.00} pay {c.Regions[r].Pay} cold {c.Regions[r].Cold}"); }
    }
}
