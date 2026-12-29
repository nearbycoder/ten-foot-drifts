using System;
using System.Collections.Generic;

namespace TenFoot
{
    public enum Region { Village = 0, Lake = 1, Pass = 2, City = 3, Station = 4 }
    public enum Surf : byte { Grass = 0, Asphalt = 1, Gravel = 2, Ice = 3, Cobble = 4, Paving = 5, Rock = 6, Dirt = 7 }
    /// <summary>What a dig site is, for sounds, pay and what happens when it is out.</summary>
    public enum SiteKind { House, Shop, Pub, Church, School, Depot, Car, Van, Bus, Tram, Train, PhoneBox, PostBox, Bandstand, Bench, Statue, Fountain, Boat, IceHut, Spring, Hotel, Hut, Tower, Cinema, Kiosk, Playground, Machine, Animal, Secret }

    /// <summary>A road down the middle of which somebody once painted a line.</summary>
    public sealed class Road
    {
        public int Id; public string Name; public Region Region; public float HalfWidth; public Surf Surface; public bool Main;
        /// <summary>Centre line, a point every 2 m or so.</summary>
        public V2[] Pts; /// <summary>Distance along the road at each point.</summary>
        public float[] Len;
        public float Length => Len[Len.Length - 1];
        public V2 At(float s) { int i = Array.BinarySearch(Len, s); if (i < 0) i = ~i; if (i <= 0) return Pts[0]; if (i >= Pts.Length) return Pts[Pts.Length - 1]; float t = (s - Len[i - 1]) / MathF.Max(1e-5f, Len[i] - Len[i - 1]); return V2.Lerp(Pts[i - 1], Pts[i], t); }
        public V2 Dir(float s) => (At(s + 1) - At(s - 1)).Unit;
    }
    /// <summary>Forty to sixty metres of road: the unit in which roads get opened. Yards, squares and the lake ice are segments too (RoadId -1).</summary>
    public sealed class Segment
    {
        public int Id, RoadId; public float S0, S1; public Region Region; public string Name; public V2 Mid; public float Radius; /// <summary>Square metres to clear.</summary>
        public float Area; public int[] Next = Array.Empty<int>(); public bool Main, Ice; /// <summary>0..1 along the whole main route, for ordering.</summary>
        public float Order; /// <summary>The name with its number, when several pieces share one: "Depot Lane, 2 of 4".</summary>
        public string Full;
    }
    /// <summary>Something under the snow that somebody would like back.</summary>
    public sealed class Site
    {
        public int Id; /// <summary>Stable text id, used by story and saves: "bandstand", "car_moira".</summary>
        public string Key; public string Name; public SiteKind Kind; public Region Region; public V2 Pos; public float Yaw;
        /// <summary>Footprint to clear round it: half extents, turned by Yaw. The model itself may stand inside it; blocked cells do not count.</summary>
        public float HX, HZ; public string Model; public uint Paint; public float Scale = 1; public float Area;
        /// <summary>What they say when they are out. One or two dry lines.</summary>
        public string Line; public int Biscuits = 1; /// <summary>Gives warmth once it is open (radius in metres, 0 none).</summary>
        public float Warmth; /// <summary>How far under the finished surface it can sit and still count (city street level things only come out after the thaw).</summary>
        public bool NeedsThaw;
    }
    /// <summary>Scenery that is not a dig site. Blocks > 0 is the radius of what the truck cannot drive through.</summary>
    public struct Prop { public string Model; public V2 Pos; public float Yaw, Scale, Blocks; public Region Region; public uint Paint; public float Y; /* above the ground */ }
    /// <summary>A solid the truck bumps into: a box turned by Yaw.</summary>
    public struct Solid { public V2 Pos; public float HX, HZ, Yaw; }
    public struct WarmSpot { public V2 Pos; public float Radius; public int SiteId; /* -1: always warm */ }
    /// <summary>A slope waiting for somebody with a horn. Snow above slides from Top to Bottom and buries (or frees) what is below.</summary>
    public sealed class Slope { public int Id; public string Name; public V2 Top, Bottom; public float Width; public V2 Trigger; public float TriggerRadius; public int[] Blocks; /* segments that cannot open before it has gone */ public float Bounty; }
    public sealed class RegionInfo { public Region Id; public string Name, Sub; public V2 Centre; public float Radius; public V2 ThawFrom; public float Cold; /* heat drain factor */ public float Pay; /* pay factor */ public int[] Segments, Sites; }

    /// <summary>Everything about the map that never changes. Built from code, the same every time. The generator is in County.cs.</summary>
    public sealed partial class County
    {
        public const int Size = 1024; public const int OwnN = Size * 2; /* ownership cells of half a metre */
        /// <summary>Street level, (Size+1) squared, one per metre, [z*(Size+1)+x].</summary>
        public float[] Heights; /// <summary>Old packed snow over the city, in metres, same grid. The floor you drive on is Heights + Pack * packLevel.</summary>
        public float[] Pack; /// <summary>Loose snow on day one, metres, same grid.</summary>
        public float[] Snow; /// <summary>Surface kind, Size squared cells of 1 m.</summary>
        public byte[] Surface; /// <summary>Which region a cell belongs to, Size squared.</summary>
        public byte[] RegionAt; /// <summary>Half metre cells: 0 nobody's, 1..Segments.Length a segment, above that a site (Segments.Length + 1 + site id).</summary>
        public ushort[] Owner; /// <summary>Signed distance from the nearest road's centre line (metres, right positive, 99 = far) and distance along it, Size squared cells: the shader paints markings from this.</summary>
        public float[] RoadAcross, RoadAlong; /// <summary>Half width of the nearest road.</summary>
        public float[] RoadHalf;
        public Road[] Roads; public Segment[] Segments; public Site[] Sites; public Prop[] Props; public Solid[] Solids; public WarmSpot[] Warm; public Slope[] Slopes; public RegionInfo[] Regions;
        public V2 Start; public float StartYaw; /// <summary>The middle of the depot floor and the way its door faces.</summary>
        public V2 Depot; public float DepotYaw; public V2 LakeCentre; public float LakeRX, LakeRZ, LakeY; /// <summary>The hot spring and its water level.</summary>
        public V2 Spring; public float SpringR, SpringY; /// <summary>Where the last form has to go.</summary>
        public V2 Machine; public float MachineYaw; /// <summary>Meltwater streams that appear with the thaw: points downhill.</summary>
        public List<V2[]> Streams = new();

        static float Bi(float[] a, float x, float z)
        {
            x = Mth.Clamp(x, 0, Size - .001f); z = Mth.Clamp(z, 0, Size - .001f); int xi = (int)x, zi = (int)z; float fx = x - xi, fz = z - zi; int w = Size + 1, i = zi * w + xi;
            float p = a[i] + (a[i + 1] - a[i]) * fx, q = a[i + w] + (a[i + w + 1] - a[i + w]) * fx; return p + (q - p) * fz;
        }
        public float Ground(float x, float z) => Bi(Heights, x, z);
        public float PackAt(float x, float z) => Bi(Pack, x, z);
        public float BaseSnow(float x, float z) => Bi(Snow, x, z);
        public Surf SurfaceAt(float x, float z) => (Surf)Surface[Math.Clamp((int)z, 0, Size - 1) * Size + Math.Clamp((int)x, 0, Size - 1)];
        public Region RegionOf(float x, float z) => (Region)RegionAt[Math.Clamp((int)z, 0, Size - 1) * Size + Math.Clamp((int)x, 0, Size - 1)];
        public int OwnerAt(float x, float z) => Owner[Math.Clamp((int)(z * 2), 0, OwnN - 1) * OwnN + Math.Clamp((int)(x * 2), 0, OwnN - 1)];
    }
}
