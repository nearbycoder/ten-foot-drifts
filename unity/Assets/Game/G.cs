using System;
using UnityEngine;

namespace TenFoot
{
    /// <summary>Where the parts of the game find each other. Boot.cs makes them all, in this order, and calls Init on each; nobody else calls new on them.</summary>
    public static class G
    {
        public static County C; public static SnowField Snow; public static Rules R;
        public static Boot Boot; public static Truck Truck; public static Eye Eye; public static LandView Land; public static Look Look; public static WorldView World; public static Fx Fx; public static Life Life; public static DepotView Depot; public static UI UI; public static Snd Snd; public static Inp Inp; public static Acts Acts;
        /// <summary>The game is running (not title, not menus, not the depot).</summary>
        public static bool Playing => Boot.Mode == Mode.Play; public static Settings Set = new();
        /// <summary>Every rules event of this frame goes through here once, after Rules.Tick.</summary>
        public static event Action<GameEvent> On; public static void Raise(in GameEvent e) => On?.Invoke(e);
        /// <summary>The floor under the wheels or feet: ground plus the packed snow that is still there.</summary>
        public static float Floor(float x, float z) => C.Ground(x, z) + C.PackAt(x, z) * PackLevel; public static float Top(float x, float z) => Floor(x, z) + Snow.Depth(x, z);
        /// <summary>1 while the city is buried, 0 when it has been thawed. Animated by Acts.</summary>
        public static float PackLevel = 1;
        public static Vector3 At(V2 p, float up = 0) => new(p.X, Floor(p.X, p.Z) + up, p.Z); public static V2 Flat(Vector3 p) => new(p.x, p.z);
    }
    public enum Mode { Title, Play, Depot, Map, Menu, Thaw, Ending, Credits }
    /// <summary>What the player can change about the game itself. Saved apart from the game.</summary>
    [Serializable] public class Settings { public float Master = .8f, Music = .7f, Sfx = .9f, Radio = .8f, TextSize = 1, Shake = 1; public int Quality = -1; /* -1 auto, 0 low .. 3 ultra */ public bool ReducedMotion, Flashes = true, Subtitles = true, LeftHanded, ColourSafe = true, InvertDrag; public int LabOff; /* graphics lab: one bit per technique that is switched off */ }
    /// <summary>Models out of the workshop. Implemented in Models.cs.</summary>
    // static class Models
    //   Mesh Get(string name, string node = null, uint paint = 0)      a node, or everything except the special nodes snow/leaf merged when null; paint recolours material "paint"
    //   bool Has(string name, string node = null); string[] Nodes(string name); Bounds Bound(string name)
    //   GameObject Spawn(string name, Transform parent, uint paint = 0, bool splitNodes = false)     with renderer(s) using Look.World material; splitNodes gives one child per node, named after it
}
