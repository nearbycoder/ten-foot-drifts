using System;
using System.Collections.Generic;

namespace TenFoot
{
    // Trees, walls, poles and lamps: everything that makes it a place rather than a map.
    public sealed partial class County
    {
        sealed partial class Maker
        {
            const int KN = Size / 2; // two metre cells: 1 = taken
            bool Taken(float x, float z) => x < 2 || z < 2 || x > Size - 2 || z > Size - 2 || keep[(int)(z / 2) * KN + (int)(x / 2)] != 0;
            void Take(V2 p, float r) { int k = (int)MathF.Ceiling(r / 2), cx = (int)(p.X / 2), cz = (int)(p.Z / 2); for (int z = cz - k; z <= cz + k; z++) for (int x = cx - k; x <= cx + k; x++) if (x >= 0 && z >= 0 && x < KN && z < KN && (new V2(x * 2 + 1, z * 2 + 1) - p).Len <= r + .7f) keep[z * KN + x] = 1; }
            float RoadGap(float x, float z) { int k = Math.Clamp((int)z, 0, Size - 1) * Size + Math.Clamp((int)x, 0, Size - 1); return MathF.Abs(c.RoadAcross[k]) - c.RoadHalf[k]; }
            bool Free(float x, float z, float r)
            {
                if (x < 6 || z < 6 || x > Size - 6 || z > Size - 6 || RoadGap(x, z) < r + .9f || c.OwnerAt(x, z) != 0) return false;
                return c.OwnerAt(x + r, z) == 0 && c.OwnerAt(x - r, z) == 0 && c.OwnerAt(x, z + r) == 0 && c.OwnerAt(x, z - r) == 0 && !Taken(x, z);
            }
            void Prop(string model, V2 p, float yaw, float scale = 1, float blocks = 0, uint paint = 0, float y = 0) => props.Add(new Prop { Model = model, Pos = p, Yaw = yaw, Scale = scale, Blocks = blocks, Region = c.RegionOf(p.X, p.Z), Paint = paint, Y = y });
            void Fit(string model, float x, float z, float yawDeg, float y = 0, uint paint = 0) { var (fx, fz) = Foot(model); var p = new V2(x, z); Prop(model, p, yawDeg * D2R, 1, 0, paint, y); if (fx + fz > 1.4f) Solid(p, fx, fz, yawDeg * D2R); Take(p, MathF.Max(fx, fz)); }
            float Rise(float x, float z) { int i = Math.Clamp((int)z, 2, Size - 2) * W + Math.Clamp((int)x, 2, Size - 2); float gx = (H[i + 2] - H[i - 2]) / 4, gz = (H[i + 2 * W] - H[i - 2 * W]) / 4; return MathF.Sqrt(gx * gx + gz * gz); }

            void PlanProps()
            {
                keep = new byte[KN * KN]; foreach (var s in solids) Take(s.Pos, MathF.Max(s.HX, s.HZ) + 1); V2 m = c.LakeCentre;
                for (int z = 0; z < KN; z++) for (int x = 0; x < KN; x++) { float dx = (x * 2 + 1 - m.X) / (c.LakeRX + 3), dz = (z * 2 + 1 - m.Z) / (c.LakeRZ + 3); if (dx * dx + dz * dz < 1) keep[z * KN + x] = 1; }
                foreach (var s in sites) if (s.Kind is SiteKind.House or SiteKind.Pub or SiteKind.Shop or SiteKind.Hotel or SiteKind.Church or SiteKind.School) Take(s.Pos + V2.Dir(s.Yaw) * (s.HZ + 3), MathF.Min(9, s.HX)); // nobody plants a tree in front of a window
                Set(); Blocks(); Verges(); Lamps(); Furniture(); Crags(); Forest(); Shore();
            }
            /// <summary>The things that are where they are for a reason.</summary>
            void Set()
            {
                // the railway: down the platform, into the hill, and out over the valley below the city
                Fit("tender", 351.7f, 716.75f, 88); for (int i = -1; i < 20; i++) Prop("rail_track", new V2(309 + i * 6, 715.2f + i * .21f), 88 * D2R);
                float low = 1e9f; for (int i = 0; i < 18; i++) low = MathF.Min(low, Bi(H, 580 + i * 16, 548)); for (int i = -7; i < 18; i++) { var p = new V2(580 + i * 16, 548); Prop("viaduct_arch", p, 0, 1, 0, 0, low - Bi(H, p.X, p.Z)); Solid(p, 8, 2.7f, 0); Take(p, 9); }
                // the chair lift climbs from the hairpin towards the hotel and beyond
                for (int i = 0; i < 6; i++) { var p = new V2(196 - i * 7, 634 + i * 27); if (RoadGap(p.X, p.Z) > 3) { Prop("pylon", p, -15 * D2R, 1, 1.4f); Take(p, 3); } }
                foreach (var (x, z, yaw) in new[] { (152f, 572f, 130f), (158, 580, 130), (146, 564, 130), (322, 574, 178), (334, 574, 182), (432, 722, 190), (446, 720, 185), (470, 899, 180), (486, 899, 178) }) if (Free(x, z, 1)) { Prop("avalanche_fence", new V2(x, z), yaw * D2R); Take(new V2(x, z), 3); }
                foreach (var (x, z, sc) in new[] { (299f, 720f, 1f), (300, 709, .9f), (176, 548, 1), (404, 582, .9f), (596, 905, 1), (364, 868, 1) }) {
                    // water froze where it fell: on the steepest bit of hill hereabouts, or not at all
                    V2 b = default; float most = .78f; for (int j = -22; j <= 22; j += 2) for (int i = -22; i <= 22; i += 2) { float g = Rise(x + i, z + j); if (g > most && RoadGap(x + i, z + j) > 4 && c.OwnerAt(x + i, z + j) == 0 && !Taken(x + i, z + j)) { most = g; b = new V2(x + i, z + j); } } if (b.X > 0) { float dh = Downhill(b.X, b.Z); Prop("ice_fall", b, dh, sc, 0, 0, -2.2f); Prop("crag_b", b - V2.Dir(dh) * (1.9f * sc), dh, .86f * sc, 4.2f, 0, -2.2f - most * 2.2f * sc); /* it needs something to have fallen over */ Take(b, 4); }
                }
                foreach (var (x, z) in new[] { (312f, 172f), (607f, 316.5f), (283f, 649f), (430f, 580f), (596f, 715.5f), (742f, 795f), (392f, 857f), (463f, 958f) }) { var p = new V2(x, z); Prop("brazier", p, 0, 1, .5f); Take(p, 2); warm.Add(new WarmSpot { Pos = p, Radius = 9, SiteId = -1 }); }
                foreach (var (model, x, z, yaw, paint) in new (string, float, float, float, uint)[] {
                    ("notice_board", 326, 141, 30, 0), ("post_box", 345, 125.5f, -30, 0), ("barrel_planter", 349.5f, 125, 0, 0), ("barrel_planter", 366, 134, 0, 0), ("grit_bin", 309, 111, 0, 0), ("bench", 341, 184, 200, 0), ("bench", 322, 178, 120, 0), ("signpost", 306, 123.5f, 0, 0), ("signpost", 393, 206, 0, 0), ("signpost", 455, 285.5f, 20, 0), ("signpost", 531.5f, 473.5f, 90, 0), ("signpost", 392, 566, 60, 0), ("signpost", 285, 649.5f, 0, 0), ("signpost", 581.5f, 890, 0, 0), ("signpost", 374, 858, 0, 0),
                    ("washing_line", 260, 86, 12, 0), ("washing_line", 292, 198, 60, 0), ("bin", 307.5f, 110, 0, 0), ("bin", 279, 122, 0, 0), ("picnic_table", 622, 322.5f, 20, 0), ("picnic_table", 641, 324, -30, 0), ("picnic_table", 740, 345, 10, 0), ("crate", 494, 957, 20, 0), ("crate", 495.6f, 956, 50, 0), ("crate", 247, 104.5f, 15, 0), ("crate", 249, 105, 40, 0), ("flagpole", 466, 963, 0, 0), ("flagpole", 752, 822, 0, 0),
                    ("chimney", 838, 742, 0, 0), ("chimney", 846, 756, 0, 0), ("chimney", 832, 660, 0, 0), ("traffic_light", 673.5f, 696, 0, 0), ("traffic_light", 686.5f, 708, 180, 0), ("traffic_light", 728.2f, 748.4f, 180, 0), ("traffic_light", 741.5f, 761, 0, 0), ("billboard", 566, 716, -70, 0), ("billboard", 540, 690, 250, 0) })
                { var p = new V2(x, z); if (RoadGap(x, z) < .8f) continue; var (fx, fz) = Foot(model); Prop(model, p, yaw * D2R, 1, MathF.Max(.3f, MathF.Min(fx, fz)), paint); if (model == "chimney") Take(p, 5); else Take(p, 1.4f); }
                for (int i = 0; i < 9; i++) { var p = new V2(196 + Noise.Hash(i, 1, 5) * 13, 458 + Noise.Hash(i, 2, 5) * 16); Prop("sheep", p, Noise.Hash(i, 3, 5) * 6.28f, .9f + .2f * Noise.Hash(i, 4, 5)); }
                // the orchard: rows, because somebody cared
                for (int j = 0; j < 4; j++) for (int i = 0; i < 5; i++) { var p = new V2(240 + i * 7.5f + j * 1.2f, 198 + j * 8 + Noise.Hash(i, j, 6)); if (Free(p.X, p.Z, 2)) { Prop("apple", p, Noise.Hash(i, j, 7) * 6.28f, .9f + .25f * Noise.Hash(i, j, 8), .4f); Take(p, 3); } }
                // two old oaks on the green and a line of birches by the church
                foreach (var (x, z, sc) in new[] { (310f, 183f, 1.15f), (356, 188, 1.05f), (372, 135, .95f) }) { var p = new V2(x, z); if (RoadGap(x, z) > 1.5f) { Prop("oak", p, x, sc, .6f); Take(p, 5); } }
                foreach (var (x, z) in new[] { (396f, 168f), (404, 169), (412, 168), (420, 166), (398, 131), (408, 130), (418, 131) }) if (Free(x, z, 1)) { Prop("birch", new V2(x, z), z, .95f, .4f); Take(new V2(x, z), 2); }
            }
            /// <summary>Level ground under something that was not on the plan. The pack keeps its top.</summary>
            void Level(V2 p, float hx, float hz, float yaw)
            {
                float y = Bi(H, p.X, p.Z), R = MathF.Sqrt(hx * hx + hz * hz) + 5; Turn(yaw, out float sn, out float cs); for (int z = (int)(p.Z - R); z <= p.Z + R; z++) for (int x = (int)(p.X - R); x <= p.X + R; x++)
                { if (x < 1 || z < 1 || x >= W - 1 || z >= W - 1) continue; float dx = x - p.X, dz = z - p.Z, ex = MathF.Max(0, MathF.Abs(dx * cs - dz * sn) - hx), ez = MathF.Max(0, MathF.Abs(dx * sn + dz * cs) - hz), d = MathF.Sqrt(ex * ex + ez * ez); if (d >= 4) continue; int i = z * W + x; float h = Mth.Lerp(H[i], y, (1 - Mth.Smooth(0, 4, d)) * Mth.Smooth(-.2f, 2, near[i])); if (c.Pack[i] > 0) c.Pack[i] = MathF.Max(0, c.Pack[i] + H[i] - h); H[i] = h; }
            }
            /// <summary>Blocks of flats wherever a street still has a gap.</summary>
            void Blocks()
            {
                string[] kinds = { "block_a", "block_b", "block_c", "block_d" }; int n = 0; foreach (var r in roads) if (r.Edge == "city" || r.Main) for (int side = -1; side <= 1; side += 2) for (float s = 4; s < r.Len[r.Len.Length - 1] - 2; s += 1.5f)
                {
                    var road = c.Roads[r.Id]; V2 p = road.At(s), d = road.Dir(s); if (CityEdge(p.X, p.Z) > 14) continue; V2 o = d.Right * side; for (int k = 0; k < 4; k++) { string m = kinds[(n * 7 + 3 + k) % 4]; var (fx, fz) = Foot(m); V2 q = p + o * (r.HW + 2.8f + fz); if (CityEdge(q.X, q.Z) > 22 || !Room(q, d, o, fx + 1, fz)) continue; Stand(m, q, (o * -1).Yaw); n++; s += fx * 2; break; }
                }
                // and the suburbs, up to their necks
                for (int i = 0; i < 46; i++) { float a = i / 46f * 2 * MathF.PI, x = 707 + Mth.Clamp(MathF.Sin(a) * 210, -138, 138), z = 728 + Mth.Clamp(MathF.Cos(a) * 200, -124, 124); string m = kinds[(i * 5 + 1) % 4]; var (fx, fz) = Foot(m); V2 q = new V2(x + Noise.Hash(i, 1, 81) * 10 - 5, z + Noise.Hash(i, 2, 81) * 10 - 5), o = MathF.Abs(x - 707) / 138 > MathF.Abs(z - 728) / 124 ? new V2(MathF.Sign(x - 707), 0) : new V2(0, MathF.Sign(z - 728)); if (Noise.Hash(i, 3, 81) < .25f || CityEdge(q.X, q.Z) > 56 || !Room(q, o.Right, o, fx + 1, fz + 1)) continue; Stand(m, q, (o * -1).Yaw); }
                // rows of small houses between them, up to the gutters where the ground is low and up to the knees where it is high
                string[] small = { "terrace", "terrace", "cottage_b", "terrace", "cottage_c", "terrace", "cottage_a" }; int h = 0; for (int ring = 0; ring < 4; ring++) for (int side = 0; side < 4; side++) for (float s = -150; s < 150; s += 5)
                {
                    float far = 17 + ring * 13.5f; bool ns = side < 2; float sg = (side & 1) * 2 - 1; V2 q = ns ? new V2(707 + s, 728 + sg * (74 + far)) : new V2(707 + sg * (88 + far), 728 + s), o = ns ? new V2(0, sg) : new V2(sg, 0); if (CityEdge(q.X, q.Z) < far - 3) continue; if (Noise.Value(s * .05f + side * 40, ring * 7, 83) < .36f) continue;
                    string m = small[h % 7]; var (fx, fz) = Foot(m); if (!Room(q, o.Right, o, fx + .3f, fz + 2)) continue; Stand(m, q, (o * ((ring & 1) == 0 ? -1 : 1)).Yaw); h++; s += fx * 2 - 4;
                }
            }
            bool Room(V2 q, V2 d, V2 o, float fx, float fz) { for (float a = -fx; a <= fx + .01f; a += fx / 6) for (float b = -fz; b <= fz + .01f; b += fz / 4) { V2 t = q + d * a + o * b; if (c.OwnerAt(t.X, t.Z) != 0 || Taken(t.X, t.Z) || RoadGap(t.X, t.Z) < 1.3f) return false; } return true; }
            void Stand(string m, V2 q, float yaw) { var (fx, fz) = Foot(m); Level(q, fx + .8f, fz + .8f, yaw); Prop(m, q, yaw); Solid(q, fx, fz, yaw); V2 f = V2.Dir(yaw), d = f.Right; for (float a = -fx; a <= fx; a += 1.9f) for (float b = -fz; b <= fz; b += 1.9f) Take(q + d * a + f * b, .6f); }
            void Verges()
            {
                foreach (var r in roads)
                {
                    float L = r.Len[r.Len.Length - 1]; var road = c.Roads[r.Id]; if (r.Edge is "hedge" or "wall")
                    {
                        string model = r.Edge == "hedge" ? "hedge" : "wall_stone"; for (int side = -1; side <= 1; side += 2) for (float s = 4; s < L - 3; s += 4)
                        {
                            V2 p = road.At(s), d = road.Dir(s), q = p + d.Right * (side * (r.HW + 2.1f)); if (Noise.Hash((int)s, side, r.Id) < .08f || Noise.Value(s * .03f, side * 9, r.Id + 50) < .3f) continue; if (!Free(q.X, q.Z, .7f) || c.OwnerAt(q.X + d.X * 2.6f, q.Z + d.Z * 2.6f) != 0 || c.OwnerAt(q.X - d.X * 2.6f, q.Z - d.Z * 2.6f) != 0) continue;
                            float yaw = d.Yaw - MathF.PI / 2; Prop(model, q, yaw); Solid(q, 2, .3f, yaw); Take(q, 1);
                        }
                    }
                    if (r.Main) for (float s = 22; s < L; s += 35) { V2 p = road.At(s), d = road.Dir(s); if (CityEdge(p.X, p.Z) < 30) continue; for (int t = 0; t < 4; t++) { V2 q = road.At(s + t * 3) - road.Dir(s + t * 3).Right * (r.HW + 2.7f); if (!Free(q.X, q.Z, .3f)) continue; Prop("telegraph_pole", q, road.Dir(s + t * 3).Yaw, 1, .25f); Take(q, 1); break; } }
                    // snow poles, so the plough knows where the road was
                    if (r.Reg != Region.City || r.Main) for (float s = 9; s < L - 4; s += r.Main ? 21 : 27) { V2 p = road.At(s), d = road.Dir(s); int k = Math.Min(r.R.Length - 1, (int)(s / 2)); if (r.R[k] is Region.Village or Region.City) continue; for (int side = -1; side <= 1; side += 2) { V2 q = p + d.Right * (side * (r.HW + 1.35f)); if (c.OwnerAt(q.X, q.Z) == 0 && RoadGap(q.X, q.Z) > .7f && !OnLake(q, 1.1f)) Prop("cross_marker", q, d.Yaw + Noise.Hash((int)s, side, 9) * .3f); } }
                }
            }
            void Lamps()
            {
                foreach (var r in roads)
                {
                    float L = r.Len[r.Len.Length - 1]; var road = c.Roads[r.Id]; int side = 1; for (float s = 10; s < L - 3; s += 3)
                    {
                        int k = Math.Min(r.R.Length - 1, (int)(s / 2)); var g = r.R[k]; string model = g switch { Region.Village => r.Main || r.Name is "Green Lane" or "School Lane" ? "street_lamp" : null, Region.City => "city_lamp", Region.Lake => r.Main ? "lamp_modern" : null, _ => null }; if (model == null) continue;
                        V2 p = road.At(s), d = road.Dir(s), o = d.Right * side, q = p + o * (r.HW + (g == Region.City ? 1.15f : 1.5f)); if (g == Region.City && CityEdge(p.X, p.Z) > 40) continue; if (RoadGap(q.X, q.Z) < .85f || Taken(q.X, q.Z)) continue;
                        Prop(model, q, (o * -1).Yaw, 1, .22f); side = -side; s += g == Region.Lake ? 38 : g == Region.City ? 21 : 23;
                    }
                }
            }
            void Furniture()
            {
                // what a street collects
                string[] bits = { "bin", "bench", "kiosk", "taxi", "car_a", "car_b", "market_stall" }; int n = 0; foreach (var r in roads) if (r.Edge == "city") for (float s = 14; s < r.Len[r.Len.Length - 1] - 10; s += 17) { n++; string m = bits[Noise.Mix((uint)n * 77) % 7]; bool car = m is "taxi" or "car_a" or "car_b"; int side = (n & 1) * 2 - 1; var road = c.Roads[r.Id]; V2 d = road.Dir(s), q = road.At(s) + d.Right * (side * (r.HW + (car ? 1.75f : 1.9f))); var (fx, fz) = Foot(m); if (!Free(q.X, q.Z, MathF.Min(fx, .7f)) || Taken(q.X + d.X * 2, q.Z + d.Z * 2) || Taken(q.X - d.X * 2, q.Z - d.Z * 2)) continue; float yaw = car ? d.Yaw : (d.Right * -side).Yaw; uint[] paints = { 0xB8281C, 0x2F5C86, 0xE9E6DC, 0xE9B824, 0x2E5B46, 0x8A5A3C }; Prop(m, q, yaw, 1, m == "bin" ? .3f : .9f, paints[n % 6]); Take(q, 2.4f); }
            }
            void Crags()
            {
                for (int j = 0; j < 60; j++) for (int i = 0; i < 60; i++)
                {
                    float x = (i + .2f + .6f * Noise.Hash(i, j, 31)) * 17, z = (j + .2f + .6f * Noise.Hash(i, j, 32)) * 17, y = Bi(H, x, z), g = Rise(x, z), w = Noise.Hash(i, j, 33); if (y < 44 || CityEdge(x, z) < 82) continue; bool wild = y > 95; 
                    if (g > .62f && w < (wild ? .34f : .17f) && Free(x, z, 7) && RoadGap(x, z) > 10) { Prop(w < .16f ? "crag_a" : "crag_b", new V2(x, z), Downhill(x, z) + (Noise.Hash(i, j, 34) - .5f), .8f + .7f * Noise.Hash(i, j, 35), 4.2f, 0, -.6f - g * 2.1f * (.8f + .7f * Noise.Hash(i, j, 35))); Take(new V2(x, z), 7); }
                }
                for (int j = 0; j < 128; j++) for (int i = 0; i < 128; i++)
                {
                    float x = (i + Noise.Hash(i, j, 41)) * 8, z = (j + Noise.Hash(i, j, 42)) * 8, y = Bi(H, x, z), w = Noise.Hash(i, j, 43); float want = (y > 40 ? .02f : .005f) + Mth.Smooth(.4f, .9f, Rise(x, z)) * .07f + Mth.Smooth(110, 170, y) * .05f; if (w > want || CityEdge(x, z) < 60 || !Free(x, z, 1.4f)) continue; float s = .8f + .9f * Noise.Hash(i, j, 44); int k = (int)(Noise.Hash(i, j, 45) * 3); string m = k == 0 ? "rock_c" : k == 1 ? "rock_b" : "rock_a"; Prop(m, new V2(x, z), w * 900, s, Foot(m).x * .8f * s, 0, -.12f); Take(new V2(x, z), 2);
                }
            }
            float Downhill(float x, float z) { int i = Math.Clamp((int)z, 3, Size - 3) * W + Math.Clamp((int)x, 3, Size - 3); return new V2(H[i - 3] - H[i + 3], H[i - 3 * W] - H[i + 3 * W]).Yaw; }
            /// <summary>How far the nearest road or yard is, roughly.</summary>
            float Away(float x, float z) { int k = Math.Min((int)(z / 16 + .5f), nearN - 1) * nearN + Math.Min((int)(x / 16 + .5f), nearN - 1); float d = 1e9f; for (int i = 0; i < 5; i++) d = MathF.Min(d, near5[i][k]); return d; }
            void Forest()
            {
                const float st = 6.6f; int n = (int)(Size / st); for (int j = 1; j < n; j++) for (int i = 1; i < n; i++)
                {
                    float x = (i + .1f + .8f * Noise.Hash(i, j, 11)) * st, z = (j + .1f + .8f * Noise.Hash(i, j, 12)) * st; if (CityEdge(x, z) < 63) continue; float y = Bi(H, x, z), w = Noise.Hash(i, j, 13); var g = c.RegionOf(x, z); bool low = g == Region.Village || y < 27;
                    float clump = Noise.Fbm(x * .0135f, z * .0135f, 2, 14), edge = MathF.Min(MathF.Min(x, Size - x), z), dense = Mth.Smooth(low ? .55f : .5f, low ? .66f : .61f, clump) * (low ? .32f : .36f) + .006f; dense *= 1 - .62f * Mth.Smooth(110, 240, Away(x, z)); dense += (1 - Mth.Smooth(40, 120, edge)) * .06f; dense *= 1 - Mth.Smooth(128, 178, y) * .94f; float rise = Rise(x, z); dense *= 1 - Mth.Smooth(.8f, 1.2f, rise) * .8f; dense *= 1 + .5f * Mth.Smooth(.15f, .5f, rise);
                    if (edge < 26) dense *= .55f; float gap = RoadGap(x, z); if (gap < 8) dense *= .5f; if (w > dense || !Free(x, z, 1.8f)) continue;
                    float t = Noise.Hash(i, j, 15), s = .78f + .5f * Noise.Hash(i, j, 16), high = Mth.Smooth(90, 150, y); string m = low ? t < .2f ? "oak" : t < .52f ? "birch" : t < .62f ? "bush" : t < .84f ? "pine_a" : "pine_b" : g == Region.Lake && t < .16f ? "birch" : t < .46f - .2f * high ? "pine_a" : t < .84f - .3f * high ? "pine_b" : "pine_c"; if (high > .3f) s *= 1 - .3f * high;
                    Prop(m, new V2(x, z), t * 40, s, m == "bush" ? 0 : .42f * s); Take(new V2(x, z), 1);
                }
            }
            void Shore()
            {
                V2 m = c.LakeCentre, o = c.Isle; foreach (var (model, x, z, sc, y) in new[] { ("pine_a", -1.6f, 1.4f, 1.05f, 0f), ("pine_b", 1.5f, 2.2f, .95f, 0), ("pine_a", 2.4f, -1.2f, .78f, 0), ("birch", -2.6f, -1.8f, .8f, 0), ("rock_c", 4.6f, 1.6f, 1.1f, -.5f), ("rock_b", -4.8f, .6f, 1.2f, -.3f), ("rock_c", -1.2f, -4.7f, .9f, -.4f), ("rock_a", 3.2f, -4, 1.3f, -.1f), ("rock_b", .4f, 5, 1.1f, -.3f) }) Prop(model, o + new V2(x, z), x * 2 + z, sc, 0, 0, y);
                // spinneys along the water, with gaps where the road wants to look
                for (int i = 0; i < 230; i++) { float a = i * 2 * MathF.PI / 230, off = 9 + 15 * Noise.Hash(i, 5, 76), v = Noise.Value(i * .13f, 8, 77); if (v < (MathF.Cos(a) < -.35f ? .66f : .46f)) continue; V2 p = m + new V2(MathF.Sin(a) * (c.LakeRX + off), MathF.Cos(a) * (c.LakeRZ + off)); if (RoadGap(p.X, p.Z) < 3.4f || !Free(p.X, p.Z, 1.6f)) continue; float t = Noise.Hash(i, 6, 78); Prop(t < .34f ? "birch" : t < .7f ? "pine_a" : t < .9f ? "pine_b" : "oak", p, t * 50, .8f + .4f * Noise.Hash(i, 7, 79), .4f); Take(p, 1.5f); }
                for (int i = 0; i < 260; i++) { float a = i * 2 * MathF.PI / 260, k = 1.035f + .05f * Noise.Hash(i, 0, 71); if (Noise.Value(i * .09f, 4, 72) < .42f) continue; V2 p = m + new V2(MathF.Sin(a) * (c.LakeRX * k + 1), MathF.Cos(a) * (c.LakeRZ * k + 1)); if (RoadGap(p.X, p.Z) < 1.4f || c.OwnerAt(p.X, p.Z) != 0) continue; Prop("reeds", p, a * 7, .8f + .5f * Noise.Hash(i, 1, 73)); }
                for (int i = 0; i < 26; i++) { float a = i * 2 * MathF.PI / 26 + Noise.Hash(i, 2, 74) * .2f; V2 p = m + new V2(MathF.Sin(a) * (c.LakeRX + 7), MathF.Cos(a) * (c.LakeRZ + 7)); if (RoadGap(p.X, p.Z) > 2.5f && c.OwnerAt(p.X, p.Z) == 0) Prop(i % 3 == 0 ? "rock_c" : "rock_a", p, i, .7f + .5f * Noise.Hash(i, 3, 75), .7f, 0, -.1f); }
            }
        }
    }
}
