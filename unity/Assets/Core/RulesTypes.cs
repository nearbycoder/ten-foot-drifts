using System;
using System.Collections.Generic;

namespace TenFoot
{
    public enum Slot { Blade, Front, Back, Engine, Cab, Crew, Town, Spring }
    public enum Coin { Pounds, Biscuits, Spring }
    /// <summary>One thing on the depot wall.</summary>
    public sealed class Upgrade
    {
        public string Id, Name, Blurb; public Slot Slot; public Coin Coin = Coin.Pounds; public int Max = 1; public double Cost, Growth = 2.2; /// <summary>Changes how you play, not only how much.</summary>
        public bool Big; /// <summary>Other upgrade that has to be there first.</summary>
        public string Needs; /// <summary>Only one of a pair of these can be on at a time (blades), swapping is free.</summary>
        public string Group; public Region From; /* not shown before this region is reached */ /// <summary>Tune-ups are paid again after a thaw; bolt-ons stay.</summary>
        public bool Tune; public string Model; /* what hangs on the wall and appears on the truck */
    }
    /// <summary>Everything the truck can do right now, worked out from the upgrades.</summary>
    public struct Stats
    {
        public Blade Blade; public string BladeId; public float Push, TopSpeed, Turn, HeatMax, HeatDrain, MeltRadius, MeltRate, BrineWidth, LightRange, BoostPower, ChargeTime, HornRange, TowRange, DriverSpeed, TownRate, DigRate, IceRate, SnowPrice;
        public bool Boost, Brine, Flame, Chains, Horn, Tow, Sledge, Flask, Probe, Aerial, Cat, WingR, WingL, Grit, Dispatch, Rotary, Bus, TeaStall, Market; public int Drivers; /// <summary>The run-up winds itself (the brass band), hills do not count (the guide), ice is polished without you (the skating club), banks melt (the anglers).</summary>
        public bool AutoBoost, Guide, Skaters, Anglers, Projectionist; public float WarmReach, WingWidth, StoveFloor;
    }
    public enum Ev
    {
        SegmentOpen,   // A = segment id, V = pay
        SiteOpen,      // A = site id, V = biscuits
        Radio,         // Text = line, Who = speaker
        ActStart,      // A = region
        RegionReady,   // A = region: can be thawed
        ThawStart,     // A = region
        ThawDone,      // A = region
        Bought,        // Text = upgrade id, A = new level
        HeatLow, IcedOver, Towed, Warm,
        Avalanche,     // A = slope id
        DriverHired,   // A = driver index
        DriverRoute,   // A = driver index: a route was recorded
        Secret,        // A = site id
        Notice,        // the form has been picked up
        Ending,        // the machine has the form
        Credits, Toast, // Text
        BusRound, Milestone // Text, V
    }
    public struct GameEvent { public Ev Kind; public int A; public double V; public string Text, Who; public V2 At; }
    /// <summary>A hired driver and the round they know by heart: positions a tenth of a second apart, exactly as the player drove them.</summary>
    public sealed class Driver { public string Name, Model; public V2[] Path = Array.Empty<V2>(); public float[] Yaw = Array.Empty<float>(); public float At; public bool Back; public double Earned; /// <summary>Picks their own round until somebody shows them one. The upgrade that brought them.</summary>
        public bool Auto = true; public string Id; public float Speed; /* metres per second right now */ public V2 Pos; public float Heading; }

    /// <summary>What gets saved (besides the snow itself).</summary>
    public sealed class State
    {
        public int Version = 1; public double Pounds, Biscuits, Spring, TotalPounds, PlayTime, Bared, Volume; public Dictionary<string, int> Levels = new(); public HashSet<string> Off = new(); /* owned but unbolted */
        public bool[] SegOpen, SiteOpen, SlopeGone; public bool[] Thawed = new bool[5]; public int Act; /* furthest region reached */ public float Heat = 1; /* 0..1 of HeatMax */ public V2 Pos; public float Yaw; public List<Driver> Drivers = new();
        public HashSet<string> Flags = new(); public bool Notice, Ended, Endless; public long SavedAt; /* unix seconds */ public string Choice = ""; /* comma list of picked spring people */
        public List<V2> Stalls = new(); public float Distance; public int Tows;
        /// <summary>People on the sledge now, people taken home so far, whether the flask is full, square metres of ice polished.</summary>
        public int Riders, Homes, Horns; public bool FlaskFull = true, Homecoming; public double Polished, Pension; /* what the roads paid before it snowed again for fun */ public float Thawing = -1; /* 0..1 while a thaw rolls */ public int ThawRegion = -1;
    }
    // Rules.cs implements (signatures are the contract):
    //   sealed partial class Rules
    //     Rules(County c, SnowField snow, State s = null)
    //     County C; SnowField Snow; State S; Stats T; Queue<GameEvent> Events
    //     void Tick(float dt, V2 truck, float speed)            money per second, heat, story, drivers' earnings; call once per frame
    //     Swept Plough(V2 a, float yawA, V2 b, float yawB, float dt)   blade and wings and brine and flame for this frame's move, pays, opens segments and sites
    //     bool Flaming (set by the truck while the flame bar is held)
    //     double Income                                        pounds per second from traffic and drivers
    //     IReadOnlyList<Upgrade> All; Upgrade Find(string id); int Level(string id); double Price(string id); bool Visible(string id); bool CanBuy(string id); bool Buy(string id); bool Refund(string id)   bolt-ons refund in full; void Toggle(string id)
    //     float RegionProgress(int r)  0..1 main road open share;  float RegionDug(int r) 0..1 of everything;  bool CanThaw(int r);  void Thaw(int r, string choice);  (string a, string b) ThawChoices(int r)
    //     bool Horn(V2 at, float yaw)                          sets off slopes in range, returns true if one went
    //     bool AvalancheDone(int slope)                        called by the view when the snow has landed; does the snow and the pay
    //     float Load01                                         0..1 how hard the blade is pushing (for sound and camera)
    //     float SpeedLimit(float depth, float slope, bool ice)  metres per second the truck can keep up in this snow
    //     float WarmthAt(V2 p); bool InWarm; float ColdAt(V2 p)
    //     void StartRecording(int driver); void StopRecording(); bool Recording
    //     bool TakeNotice(); bool DeliverNotice(V2 at)          the ending
    //     Away Offline(long nowUnix)                            what happened while you were gone, credited in full up to 12 h
    //     string Hint()                                        the one most useful next thing, in plain words, and V2? HintAt()
    //     extras: bool UseFlask(); bool PlaceStall(V2 at); float ThawLevel(int r); void LearnLast(int driver); Site ProbeNear(V2 p, float range); bool Active(string id); bool Connected(int seg); void OneMoreDay(); bool NoticeReady; V2 NoticeAt; string WarmName(V2 p); V2 NearestWarm(V2 p)
    //     string SaveText(); static Rules LoadText(County c, SnowField snow, string text)     versioned JSON-like text, damage tolerant
    public sealed class Away { public double Seconds, Pounds; public string[] Lines; }
}
