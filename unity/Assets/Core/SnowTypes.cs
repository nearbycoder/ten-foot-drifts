using System;

namespace TenFoot
{
    public enum Cast { Right, Left, Both, Far }
    /// <summary>The cutting edge as it is this frame. Width in metres across; Bite how deep it can shift in one pass before the rest stays; Throw how far the snow lands.</summary>
    public struct Blade { public float Width, Bite, Throw, Angle; public Cast Cast; public bool Vee, Scrape; /* takes packed crust and polishes ice */ }
    /// <summary>What one sweep of the blade did.</summary>
    public struct Swept
    {
        /// <summary>Cubic metres moved, square metres that became bare, mean and greatest depth met along the edge.</summary>
        public float Volume, Bared, Depth, MaxDepth; /// <summary>Square metres bared that belong to segments or sites (what pays), and polished ice.</summary>
        public float Paid, Polished; /// <summary>Depth met by the left, middle and right third of the blade, for the bow wave.</summary>
        public float L, C, R; public bool Crust;
        public void Add(in Swept o) { Volume += o.Volume; Bared += o.Bared; Depth = MathF.Max(Depth, o.Depth); MaxDepth = MathF.Max(MaxDepth, o.MaxDepth); Paid += o.Paid; Polished += o.Polished; L = MathF.Max(L, o.L); C = MathF.Max(C, o.C); R = MathF.Max(R, o.R); Crust |= o.Crust; }
    }
    public struct CellRect { public int X0, Y0, X1, Y1; public bool Empty => X1 <= X0 || Y1 <= Y0; public void Grow(int x, int y) { if (Empty) { X0 = x; Y0 = y; X1 = x + 1; Y1 = y + 1; } else { X0 = Math.Min(X0, x); Y0 = Math.Min(Y0, y); X1 = Math.Max(X1, x + 1); Y1 = Math.Max(Y1, y + 1); } } }

    /// <summary>
    /// The loose snow: a depth for every quarter metre of the county, kept in chunks that only exist once somebody has touched them.
    /// Units: ushort, 1/256 m. State byte per cell: 0 virgin, 1..127 churned (how much), 128+ polished ice (how much).
    /// Implementation in SnowField.cs.
    /// </summary>
    public sealed partial class SnowField
    {
        public const float Cell = .25f; public const int N = 4096; public const int Chunk = 64; public const float Unit = 1 / 256f;
        // Implemented in SnowField.cs (signatures are the contract):
        //   SnowField(County c)
        //   float Depth(float x, float z)                       bilinear loose depth in metres (0 in thawed regions)
        //   ushort Raw(int cx, int cy); byte State(int cx, int cy)
        //   Swept Sweep(in Blade b, V2 a, float yawA, V2 z, float yawZ)   the blade edge moves from a (heading yawA) to z: clears the swept quad with anti-aliased edges, piles the snow to the side(s) as a bank, relaxes it
        //   void Add(V2 at, float radius, float metres)          soft heap (negative digs)
        //   void Clear(V2 at, float radius)                       to the ground, soft edge
        //   float Melt(V2 at, float radius, float metresPerSecond, float dt)   returns square metres bared that pay
        //   float SegmentDone(int id); float SiteDone(int id)     0..1 share of owned cells that are bare
        //   void FinishSegment(int id); void FinishSite(int id)   the rest goes too
        //   void SetThaw(int region, float level)                 0 frozen .. 1 gone; scales what Depth and the view see
        //   void Dust(float metres)                               a light snowfall over touched ground in frozen regions (looks only, never undoes "open")
        //   CellRect Dirty; void TakeDirty(out CellRect r)        what changed since the view last asked (near changes)
        //   int Version                                           goes up with every change
        //   void CopyWindow(int cx, int cy, int w, int h, ushort[] depth, byte[] state)     for the near texture
        //   void CopyCoarse(int x0, int z0, int w, int h, ushort[] depth, byte[] state)     1 m averages, for the far texture
        //   byte[] Save(); void Load(byte[])                     compact, versioned, throws nothing: returns to virgin on damage
    }
}
