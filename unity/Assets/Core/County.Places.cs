using System;
using System.Collections.Generic;

namespace TenFoot
{
    // The map as somebody would draw it on the back of an envelope: roads, places, and what people say when you dig them out.
    public sealed partial class County
    {
        /// <summary>True for city sites that stand on top of the packed snow (their floor is Ground + Pack, and they ride down with it), by site id. All other models stand on Ground.</summary>
        public bool[] OnPack = Array.Empty<bool>(); /// <summary>The island in the lake.</summary>
        public V2 Isle; public float IsleR;
        /// <summary>Half width and half depth of a model on the ground, metres.</summary>
        public static (float x, float z) Foot(string model) => model switch
        {
            "cottage_a" => (5.2f, 4.5f), "cottage_b" => (5f, 4.5f), "cottage_c" => (5.8f, 4.1f), "terrace" => (8.3f, 4.2f), "pub" => (7.5f, 5.2f), "church" => (4.9f, 9.5f), "shop" => (5f, 4.5f), "school" => (6.9f, 4.8f), "depot" => (8.4f, 7.3f), "bandstand" => (3.6f, 3.6f), "phone_box" => (.5f, .5f), "post_box" => (.3f, .3f), "bus_shelter" => (2f, 1.2f), "bench" => (.9f, .35f),
            "car_a" => (.85f, 1.95f), "car_b" => (.9f, 2.1f), "van" => (1f, 2.5f), "tractor" => (1.1f, 1.9f), "caravan" => (1.3f, 2.6f), "snowman" => (.6f, .6f), "tea_stall" => (1.8f, 1.3f), "well" => (.9f, .9f), "swing" => (1.8f, 1f), "brazier" => (.4f, .4f), "bin" => (.3f, .3f), "washing_line" => (2.4f, .3f), "notice_board" => (.9f, .35f), "telegraph_pole" => (.15f, .15f),
            "hotel_grand" => (11.5f, 7f), "store" => (11.5f, 7f), "cinema" => (9.4f, 7f), "clock_tower" => (6f, 6f), "library" => (11.4f, 7.5f), "station_hall" => (12.1f, 10f), "block_a" => (9.5f, 6.5f), "block_b" => (8.2f, 6.3f), "block_c" => (11.3f, 6.5f), "block_d" => (9.6f, 6.6f), "tram" => (1.3f, 5.5f), "bus" => (1.25f, 4.6f), "taxi" => (.9f, 2.2f), "statue" => (1.5f, 1.5f), "fountain" => (3.2f, 3.2f), "kiosk" => (2f, 1.6f), "market_stall" => (1.8f, 1.1f), "billboard" => (4.2f, 1.2f), "viaduct_arch" => (8f, 2.7f), "chimney" => (2.9f, 2.9f), "roof_shed" => (1.6f, 1.4f), "skylight" => (1.8f, 1.2f), "roof_tank" => (1.4f, 1.4f),
            "alpine_hotel" => (12.6f, 8.5f), "hut" => (3.7f, 3.3f), "loco" => (1.5f, 5.4f), "tender" => (1.45f, 3.2f), "coach" => (1.55f, 9.05f), "tunnel_portal" => (12.7f, 5f), "ice_hut" => (1.4f, 1.6f), "rowing_boat" => (.7f, 1.8f), "jetty" => (1.2f, 6f), "skate_sign" => (.6f, .15f), "picnic_table" => (.9f, .8f), "cairn" => (.9f, .9f), "pylon" => (.8f, .8f), "chair" => (.8f, .5f), "sheep" => (.3f, .6f), "deer" => (.3f, .8f), "rock_a" => (0.75f, 0.6f), "rock_b" => (1.4f, 1f), "rock_c" => (2.3f, 1.5f), "crag_a" => (8.7f, 4f), "crag_b" => (6.9f, 4f),
            "station_main" => (10.5f, 8f), "machine" => (2f, 1.6f), "mast" => (1.2f, 1.2f), "radar_dish" => (2f, 2f), "station_gate" => (4.2f, .4f), "stevenson_screen" => (.5f, .5f), "anemometer" => (.3f, .3f), "crate" => (.6f, .6f), _ => (.5f, .5f)
        };

        sealed partial class Maker
        {
            const float Auto = float.NaN, Halt = 92.6f;
            void PlanRoads()
            {
                // x, z, level, region. The only road there is.
                var m = Road("Mither Road", Region.Village, 3.5f, Surf.Asphalt, "poles",
                    240, 112, 20, 0, 264, 112, 20, 0, 290, 114, 20, 0, 318, 119, 20, 0, 344, 131, 20, 0, 366, 150, 20.3f, 0, 380, 174, 20.8f, 0, 388, 200, 21.2f, 0, 400, 226, 21, 0, 420, 252, 19.8f, 0,
                    448, 276, 18.4f, 1, 486, 294, 17.2f, 1, 530, 301, 16.8f, 1, 580, 303, 16.4f, 1, 630, 304, 16.4f, 1, 676, 314, 16.6f, 1, 710, 340, 17, 1, 722, 378, 17.2f, 1, 712, 418, 17.2f, 1, 684, 446, 17, 1, 640, 460, 16.8f, 1, 590, 464, 16.8f, 1, 540, 468, 17.6f, 1, 490, 480, 20.2f, 1, 444, 492, 24.4f, 1,
                    400, 490, 29, 2, 350, 488, 34, 2, 300, 494, 39.5f, 2, 250, 503, 45, 2, 212, 511, 49.2f, 2, 190, 525, 51.8f, 2, 194, 543, 53.6f, 2, 220, 551, 56.4f, 2, 262, 549, 60.8f, 2, 312, 549, 66.4f, 2, 356, 553, 71.4f, 2, 382, 563, 74.4f, 2, 386, 580, 76.2f, 2, 366, 592, 78.6f, 2, 326, 594, 82.8f, 2, 280, 593, 87.8f, 2, 238, 597, 92.4f, 2, 216, 611, 95, 2, 222, 630, 97, 2, 248, 640, 99, 2, 290, 643, 100, 2, 334, 648, 95.4f, 2, 380, 660, 89.6f, 2, 424, 675, 84, 2, 466, 690, 78.7f, 2, 500, 699, 74.6f, 2,
                    532, 702, 70.8f, 3, 556, 702, 68, 3, 616, 702, 60.4f, 3, 640, 702, 60, 3, 680, 702, 60, 3, 718, 702, 60, 3, 732, 708, 60, 3, 735, 724, 60, 3, 735, 755, 60, 3, 734, 784, 60, 3, 724, 804, 60.4f, 3, 704, 822, 62.4f, 3, 676, 834, 65.6f, 3, 640, 840, 69.8f, 3,
                    600, 842, 74.4f, 4, 550, 842, 80.4f, 4, 500, 840, 86.6f, 4, 450, 838, 92.8f, 4, 410, 838, 97.6f, 4, 384, 846, 100.8f, 4, 378, 862, 102.6f, 4, 396, 874, 105, 4, 436, 877, 109.8f, 4, 490, 877, 116.4f, 4, 540, 877, 122.4f, 4, 570, 884, 126.2f, 4, 576, 899, 128, 4, 560, 911, 130.4f, 4, 520, 914, 135, 4, 480, 914, 139.6f, 4, 450, 920, 143.2f, 4, 440, 934, 145, 4, 452, 946, 146.8f, 4, 474, 950, 148, 4);
                m.Stride = 4; m.Main = true;
                // Little Mither
                Road("Green Lane", Region.Village, 2.6f, Surf.Asphalt, "wall", 304, 116, 296, 134, 292, 158, 300, 184, 322, 200, 350, 202, 372, 192, 386, 190);
                Road("Back Lane", Region.Village, 2.5f, Surf.Asphalt, "hedge", 276, 112, 278, 92, 290, 76, 318, 68, 352, 70, 384, 82, 410, 102, 428, 128, 434, 156, 430, 178);
                Road("School Lane", Region.Village, 2.6f, Surf.Asphalt, "wall", 380, 173, 402, 172, 430, 178, 456, 190, 468, 214, 462, 240, 446, 260, 434, 265);
                Road("Orchard Lane", Region.Village, 2.3f, Surf.Gravel, "hedge", 293, 162, 272, 170, 248, 176, 228, 190, 222, 212, 232, 230);
                Road("Mill Track", Region.Village, 2.3f, Surf.Gravel, "hedge", 400, 226, 376, 238, 346, 240, 318, 250, 300, 268);
                Road("Ford Lane", Region.Village, 2.4f, Surf.Gravel, "hedge", 300, 184, 280, 206, 278, 232, 300, 268, 334, 292, 376, 298, 416, 288, 446, 275);
                // Spoon Mere
                Road("Heron Lane", Region.Lake, 2.6f, Surf.Gravel, "", 476, 290, 482, 318, 484, 350, 484, 384, 490, 418, 504, 446, 526, 469);
                Road("The Slipway", Region.Lake, 3f, Surf.Gravel, "slip", 604, 303, 603, 316, 602, 334);
                Road("North Slip", Region.Lake, 2.8f, Surf.Gravel, "slip", 588, 464, 588, 452, 589, 429);
                Road("Happy Bay", Region.Lake, 2.4f, Surf.Gravel, "", 699, 330, 722, 318, 750, 318, 772, 334, 778, 360, 768, 384, 746, 396, 719, 398);
                Road("Spring Path", Region.Lake, 2.4f, Surf.Gravel, "", 690, 442, 712, 456, 736, 460, 758, 452);
                // The Elbow
                Road("Lookout", Region.Pass, 2.5f, Surf.Gravel, "", 385, 572, 410, 570, 434, 576, 452, 590);
                Road("Sheep Track", Region.Pass, 2.3f, Surf.Gravel, "wall", 300, 494, 286, 474, 262, 460, 234, 456, 208, 464);
                Road("Hotel Drive", Region.Pass, 2.7f, Surf.Gravel, "", 222, 630, 208, 646, 200, 668, 208, 688, 226, 698);
                Road("Halt Road", Region.Pass, 2.7f, Surf.Gravel, "", 290, 643, 100, 2, 296, 664, 97.4f, 2, 312, 682, 94.2f, 2, 344, 690, 92.4f, 2, 376, 694, 90.6f, 2, 406, 692, 87.2f, 2, 434, 679, 82.8f, 2).Stride = 4;
                Road("Refuge Track", Region.Pass, 2.3f, Surf.Gravel, "", 194, 520, 176, 516, 156, 522, 142, 540);
                // Great Mither
                Road("Fore Street", Region.City, 4.4f, Surf.Cobble, "city", 625, 655, 625, 702, 625, 755, 625, 802);
                Road("Market Street", Region.City, 4.4f, Surf.Cobble, "city", 680, 655, 680, 702, 680, 755, 680, 802);
                Road("Cinema Row", Region.City, 4.4f, Surf.Cobble, "city", 735, 655, 735, 680, 734, 712);
                Road("East Street", Region.City, 4.4f, Surf.Cobble, "city", 790, 655, 790, 702, 790, 755, 790, 802);
                Road("Low Street", Region.City, 4.4f, Surf.Cobble, "city", 625, 655, 680, 655, 735, 655, 790, 655);
                Road("Tram Street", Region.City, 4.8f, Surf.Cobble, "city", 733, 706, 760, 702, 790, 702);
                Road("Bishop Street", Region.City, 4.6f, Surf.Cobble, "city", 625, 755, 680, 755, 735, 755, 790, 755);
                Road("North Parade", Region.City, 4.4f, Surf.Cobble, "city", 625, 802, 680, 802, 724, 804);
                Road("Platform Road", Region.City, 4.4f, Surf.Cobble, "city", 724, 804, 756, 802, 790, 802);
                // Mount Dither
                Road("Cairn Track", Region.Station, 2.4f, Surf.Gravel, "", 574, 892, 596, 890, 620, 896, 640, 910);
                Road("Hermit Way", Region.Station, 2.3f, Surf.Gravel, "", 380, 854, 358, 850, 334, 856, 312, 870);
                Road("Radar Road", Region.Station, 2.5f, Surf.Gravel, "", 452, 946, 436, 958, 414, 962, 392, 956);
            }
            static string MainName(Region r, float s) => r switch { Region.Village => s < 175 ? "Depot Lane" : "Church Street", Region.Lake => "Mere Road", Region.Pass => "The Elbow", Region.City => "Great Street", _ => "Dither Hill" };
            void PlanAnchors()
            {
                foreach (var (x, z, y) in new[] {
                    (330f, 160f, 20.5f), (300, 80, 20), (230, 110, 21), (250, 200, 24), (220, 250, 32), (300, 240, 23), (340, 270, 24), (400, 90, 21), (440, 150, 22), (480, 220, 22), (430, 200, 21), (190, 160, 30), (190, 100, 28), (350, 40, 24), (480, 100, 28),
                    (600, 380, 13), (560, 250, 24), (640, 240, 30), (720, 260, 32), (500, 380, 16), (780, 340, 20), (800, 420, 30), (760, 470, 26), (820, 300, 34), (620, 180, 46), (540, 160, 42), (520, 230, 27), (760, 180, 66), (860, 380, 62), (650, 110, 74), (740, 90, 88), (850, 110, 100), (860, 250, 84), (560, 90, 56), (470, 60, 40), (900, 330, 80), (700, 160, 52), (420, 40, 30), (420, 400, 26), (450, 440, 22), (380, 360, 38), (320, 380, 52), (280, 320, 48),
                    (150, 440, 84), (160, 600, 112), (120, 520, 104), (250, 440, 46), (330, 440, 42), (400, 440, 32), (170, 690, 130), (240, 710, 104), (290, 700, 104), (360, 712, 100), (300, 760, 128), (400, 760, 118), (240, 790, 140), (440, 620, 78), (470, 640, 74), (440, 540, 62), (500, 560, 54), (520, 620, 62), (160, 470, 72), (420, 735, 122), (370, 742, 130), (320, 738, 126), (480, 740, 112), (540, 760, 88), (560, 790, 86), (470, 790, 100),
                    (600, 600, 66), (700, 590, 68), (800, 600, 67), (640, 530, 44), (720, 520, 42), (600, 510, 34), (800, 530, 46), (860, 560, 66), (900, 700, 82), (880, 820, 88), (760, 890, 92), (840, 900, 104), (940, 600, 90), (700, 880, 86), (900, 480, 70),
                    (660, 910, 118), (640, 950, 140), (560, 960, 158), (490, 985, 163), (440, 990, 164), (390, 985, 166), (330, 930, 136), (300, 870, 112), (250, 900, 142), (330, 820, 112), (400, 800, 104), (500, 805, 94), (600, 805, 80), (370, 900, 118), (610, 905, 130), (420, 905, 126), (160, 860, 150) }) Anchor(x, z, y);
            }
            AreaPlan Area(string name, Region r, float x, float z, float hx, float hz, float yawDeg, Surf s, bool oval = false, float y = Auto) { var a = new AreaPlan { Name = name, Reg = r, X = x, Z = z, HX = hx, HZ = hz, Yaw = yawDeg * D2R, S = s, Oval = oval, Y = y }; areas.Add(a); return a; }
            void PlanAreas()
            {
                const Region V = Region.Village, L = Region.Lake, P = Region.Pass, C = Region.City, M = Region.Station;
                Area("Depot Yard", V, 246, 116, 10, 9, 0, Surf.Asphalt); Area("Village Green, west", V, 316, 160, 18, 26, 0, Surf.Grass).Gate = (299, 160, 6, 12, 0); Area("Village Green, east", V, 347, 176, 13, 20, 0, Surf.Grass).Gate = (362, 176, 9, 9, 0);
                Area("The Late Lamb car park", V, 338, 100, 13, 9, 12, Surf.Gravel).Gate = (324, 113, 4, 9, 0); Area("Church Path", V, 382, 149, 15, 7, 0, Surf.Gravel); Area("School Yard", V, 450, 207, 15, 11, 0, Surf.Asphalt); Area("Orchard End", V, 232, 238, 10, 9, 0, Surf.Dirt); Area("Ford Corner", V, 293, 275, 9, 9, 0, Surf.Gravel);
                Area("Anglers' Car Park", L, 634, 318, 14, 7, 6, Surf.Gravel).Gate = (634, 311, 6, 4, 0); Area("Happy Bay, front pitches", L, 749, 338, 21, 13, 0, Surf.Grass).Gate = (746, 324, 6, 5, 0); Area("Happy Bay, back pitches", L, 751, 367, 24, 13, 0, Surf.Grass); Area("Pie Lay-by", L, 469.7f, 276.8f, 5.4f, 13, 65, Surf.Gravel); Area("Spring Hollow", L, 768, 446, 14, 12, 0, Surf.Gravel, true);
                Area("Lookout Point", P, 458, 596, 11, 9, 40, Surf.Gravel, true); Area("Fold", P, 202, 466, 10, 9, 0, Surf.Grass, true); Area("Hotel Forecourt", P, 238, 702, 13, 10, 0, Surf.Gravel); Area("Mither Halt, up end", P, 334, 708, 15, 17, 0, Surf.Gravel, false, Halt); Area("Mither Halt, platform", P, 366, 709, 16, 17, 0, Surf.Gravel, false, Halt); Area("Mither Halt, down end", P, 402, 710, 20, 17, 0, Surf.Gravel, false, Halt); Area("Refuge Corner", P, 138, 546, 9, 8, 0, Surf.Gravel);
                Area("Great Square, west", C, 696, 728, 11.5f, 22.5f, 0, Surf.Paving, false, 60); Area("Great Square, east", C, 719.5f, 728, 12, 22.5f, 0, Surf.Paving, false, 60); Area("Station Forecourt", C, 762, 812, 22, 7, 0, Surf.Paving, false, 60); Area("Bishop's Yard", C, 652, 778, 7, 19, 0, Surf.Cobble, false, 60); Area("Theatre Yard", C, 762, 678, 7, 18, 0, Surf.Cobble, false, 60); Area("Fish Yard", C, 652, 667, 12, 8, 0, Surf.Cobble, false, 60); Area("Tram Yard", C, 804, 702, 10, 9, 0, Surf.Cobble, false, 60); Area("West Gate", C, 608, 709, 13, 7, 0, Surf.Cobble, false, 60);
                Area("Weather Station Yard", M, 478, 952, 16, 11, 0, Surf.Gravel, false, 148); Area("Cairn Top", M, 648, 916, 10, 9, 0, Surf.Rock, true); Area("Hermit's Garden", M, 306, 876, 9, 8, 0, Surf.Grass, true); Area("Radar Flat", M, 384, 954, 10, 9, 0, Surf.Gravel, true);
                for (int i = 0; i < 18; i++) { var a = Area(i == 0 ? "Spoon Mere, the middle" : i < 7 ? "Spoon Mere, the deep end" : "Spoon Mere, the edge", L, 600, 380, 40, 30, 0, Surf.Ice); a.Ice = true; a.Y = i; }
            }

            /// <summary>A dig site. With no yaw it lines up with the nearest road on the side the point is on, with its front that far from the kerb.</summary>
            Site S(string key, string name, SiteKind kind, string model, float x, float z, string line, int bis = 1, float warmth = 0, float set = 4.5f, float yaw = Auto, bool thaw = false, uint paint = 0, float hx = 0, float hz = 0, float scale = 1, bool side = false)
            {
                var (fx, fz) = Foot(model); fx *= scale; fz *= scale; var p = new V2(x, z); float turn = yaw * D2R; float mx = kind is SiteKind.House or SiteKind.Shop or SiteKind.Pub or SiteKind.Hotel or SiteKind.School ? 3.2f : 2.4f;
                if (float.IsNaN(yaw))
                {
                    RoadPlan road = null; int at = 0; float best = 1e9f; foreach (var r in roads) for (int i = 0; i < r.Pts.Length; i++) { float d = (r.Pts[i] - p).Len - r.HW; if (d < best) { best = d; road = r; at = i; } }
                    V2 a = road.Pts[Math.Max(0, at - 2)], b = road.Pts[Math.Min(road.Pts.Length - 1, at + 2)], dir = (b - a).Unit, right = dir.Right; float sg = (p - road.Pts[at]).Dot(right) >= 0 ? 1 : -1, deep = side ? fx : fz; V2 n = right * sg; p = road.Pts[at] + n * (road.HW + .6f + set + deep); turn = side ? dir.Yaw : (n * -1).Yaw;
                    // an exact fit up to the kerb, with room behind for the blade
                    if (hx == 0) hx = side ? fx + MathF.Min(set, 2.8f) : fx + mx; if (hz == 0) hz = side ? fz + 2.6f : fz + MathF.Min(set, 5.5f);
                }
                var s = new Site { Key = key, Name = name, Kind = kind, Region = reg, Pos = p, Yaw = turn, HX = hx > 0 ? hx : fx + mx, HZ = hz > 0 ? hz : fz + 2.8f, Model = model, Paint = paint, Scale = scale, Line = line, Biscuits = bis, Warmth = warmth, NeedsThaw = thaw }; sites.Add(s); return s;
            }
            Region reg;
            void PlanSites()
            {
                reg = Region.Village;
                var d = S("depot", "The Depot", SiteKind.Depot, "depot", 227, 112, "Kettle's on. Kettle's been on since October.", 0, 16, yaw: 90, hx: 10.6f, hz: 9.6f); c.Depot = d.Pos; c.DepotYaw = d.Yaw; c.Start = new V2(241.5f, 112); c.StartYaw = MathF.PI / 2;
                S("cottage_ada", "Ada's cottage", SiteKind.House, "cottage_a", 268, 126, "\"I wasn't trapped. I was reading.\"", 1, 10);
                S("cottage_bell", "The Bells", SiteKind.House, "cottage_b", 286, 128, "Four children, one jigsaw. They'd like you to know it had a piece missing.", 1, 10);
                S("cottage_colin", "Colin's", SiteKind.House, "cottage_c", 262, 99, "Colin says he was about to do the path himself.", 1, 10);
                S("cottage_dot", "Dot and Len's", SiteKind.House, "cottage_a", 294, 101, "\"Is it still Tuesday?\" It has been several.", 1, 10);
                S("cottage_eve", "Number Five", SiteKind.House, "cottage_c", 312, 105, "The cat came out first and looked at you as if you were late.", 1, 10);
                S("cottage_fern", "Fern Cottage", SiteKind.House, "cottage_b", 284, 146, "They'd burned the piano. It was not a good piano.", 1, 10);
                S("cottage_gil", "Gil's", SiteKind.House, "cottage_a", 283, 184, "Gil has written a novel. He is going to tell you about it.", 1, 10, set: 4);
                S("pub", "The Late Lamb", SiteKind.Pub, "pub", 359, 122, "Last orders were ninety days ago. They'd like to go again.", 3, 15, set: 6);
                S("church", "St Agnes in the Drift", SiteKind.Church, "church", 408, 150, "The bell still works. The vicar has been ringing it for the exercise.", 3, 12, yaw: -90, hx: 8.4f, hz: 12.8f);
                S("shop", "Pym's Stores", SiteKind.Shop, "shop", 398, 196, "Milk, bread, stamps, gossip. The milk is a biscuit now.", 2, 10, set: 4);
                S("school", "Little Mither School", SiteKind.School, "school", 446, 226, "Nobody told the teachers it was a snow day. They're on fractions.", 3, 12, yaw: 180, hx: 10.2f, hz: 7.6f);
                S("terrace_mill", "Mill Terrace", SiteKind.House, "terrace", 414, 190, "Three front doors, one long argument about whose shovel it was.", 2, 11, set: 4);
                S("terrace_green", "Green Terrace", SiteKind.House, "terrace", 336, 212, "They'd knocked through. It's one big house now. Nobody minds.", 2, 11, set: 4);
                S("bandstand", "The Bandstand", SiteKind.Bandstand, "bandstand", 335, 163, "The brass band was inside. They have been working on something.", 4, 8, yaw: 180, hx: 7, hz: 7);
                S("phone_box", "The phone box", SiteKind.PhoneBox, "phone_box", 331, 137, "It was ringing. It was for you. They'll call back.", 1, set: 1.6f);
                S("bench_len", "Len's bench", SiteKind.Bench, "bench", 318, 144, "In memory of Len, who is fine, and hates this bench.", 1, yaw: 200, hx: 2.8f, hz: 2.4f);
                S("car_moira", "Moira's car", SiteKind.Car, "car_a", 300, 126, "There it is. The indicator has been on for ninety days.", 2, set: 1.4f, paint: 0xC7B34A, side: true);
                S("van_post", "The post van", SiteKind.Van, "van", 372, 204, "Forty sacks of post. Most of it is about winter tyres.", 2, set: 1.4f, paint: 0xB8281C, side: true);
                S("bus_shelter", "The bus shelter", SiteKind.Bench, "bus_shelter", 397, 214, "One man, waiting. \"Is this the 42?\" It is now.", 1, set: 1.8f);
                S("snowman", "A snowman", SiteKind.Secret, "snowman", 234, 240, "He has seen things. He would rather not say.", 2, yaw: 160, hx: 3.4f, hz: 3.4f);
                S("cottage_hilda", "Orchard House", SiteKind.House, "cottage_b", 252, 186, "Eighty jars of chutney. You are leaving with two.", 1, 10, set: 4);
                S("cottage_ivo", "The Old Mill House", SiteKind.House, "cottage_c", 352, 250, "The wheel has frozen mid-turn. He has been timing it.", 1, 10, set: 4);
                S("cottage_jun", "Back Lane, first on the left", SiteKind.House, "cottage_a", 318, 56, "\"We thought you were the news.\"", 1, 10, set: 4);
                S("cottage_kit", "Vicarage", SiteKind.House, "cottage_b", 424, 96, "The vicar's wife would like the vicar back. Eventually.", 1, 10, set: 4);
                S("tractor", "Tom's tractor", SiteKind.Van, "tractor", 382, 286, "Started first time. Tom is trying not to look surprised.", 2, set: 1.6f, side: true);
                S("well", "The wishing well", SiteKind.Secret, "well", 290, 278, "Full of coins. Every one of them wished for less snow. Bit late.", 2, yaw: 0, hx: 3.4f, hz: 3.4f);
                S("swing", "The swings", SiteKind.Playground, "swing", 353, 182, "They're queueing. Two of them are the teachers.", 1, yaw: 100, hx: 4.2f, hz: 3.6f);

                reg = Region.Lake;
                S("van_pies", "A van full of pies", SiteKind.Van, "van", 470.6f, 275.8f, "Eleven hundred pies, perfectly chilled. He has not eaten one. He wants that noted.", 4, 8, yaw: 65, paint: 0xE9E6DC, hx: 4, hz: 5);
                S("boathouse", "The boathouse", SiteKind.House, "cottage_c", 552, 290, "The boats are fine. The boats have been indoors.", 2, 12, set: 5);
                S("tea_mere", "Mere Teas", SiteKind.Kiosk, "tea_stall", 640, 318, "Tea, two sugars, no questions.", 2, 12, yaw: 186, hx: 4, hz: 3.6f);
                S("skate_hire", "Skate hire", SiteKind.Kiosk, "skate_sign", 616, 317, "All sizes. All left feet, but all sizes.", 2, set: 2, yaw: 180, hx: 3, hz: 2.4f);
                S("boat_doris", "Doris", SiteKind.Boat, "rowing_boat", 560, 352, "\"Doris\", it says. There's a man in Doris. He's caught nothing.", 1, yaw: 40, hx: 3.4f, hz: 4.2f);
                S("boat_margaret", "Margaret", SiteKind.Boat, "rowing_boat", 648, 396, "\"Margaret\". Doris's sister. They don't speak.", 1, yaw: -60, hx: 3.4f, hz: 4.2f);
                S("ice_hut_red", "A red ice hut", SiteKind.IceHut, "ice_hut", 575, 398, "He's been fishing. He's got a sofa in there.", 1, 9, yaw: 120, paint: 0xB8281C, hx: 4, hz: 4);
                S("ice_hut_blue", "A blue ice hut", SiteKind.IceHut, "ice_hut", 626, 360, "She says the fish are laughing at him. She would know.", 1, 9, yaw: -40, paint: 0x2F5C86, hx: 4, hz: 4);
                S("ice_hut_green", "A green ice hut", SiteKind.IceHut, "ice_hut", 544, 384, "The Society for Silence. They were having a lovely time.", 1, 9, yaw: 70, paint: 0x2E5B46, hx: 4, hz: 4);
                S("jetty", "The long jetty", SiteKind.Bench, "jetty", 515, 357, "Good jetty. Goes out, stops. What you want in a jetty.", 1, yaw: 68, hx: 3.6f, hz: 8);
                S("caravan_joy", "Joy and Ray's pitch", SiteKind.House, "caravan", 740, 306, "\"We came for the weekend.\"", 1, 9, set: 3, side: true);
                S("caravan_kev", "Kev's pitch", SiteKind.House, "caravan", 764, 340, "Kev has the awning up. Kev has principles.", 1, 9, yaw: 20, hx: 3.8f, hz: 5);
                S("caravan_nan", "Nan's pitch", SiteKind.House, "caravan", 748, 368, "She's won every hand since November. There are only two of them.", 1, 9, yaw: -70, hx: 3.8f, hz: 5);
                S("caravan_office", "Happy Bay, office", SiteKind.House, "cottage_a", 790, 352, "\"Checkout was at ten.\"", 2, 11, set: 4);
                S("hot_spring", "The hot spring", SiteKind.Spring, "spring_pool", 772, 448, "Thirty-nine degrees and full of the parish council. Mind where you look.", 4, 16, yaw: -120, hx: 8.5f, hz: 8.5f); c.Spring = new V2(772, 448); c.SpringR = 5.5f;
                S("heron_house", "Heron House", SiteKind.House, "cottage_b", 470, 372, "The heron is inside. It's his house now. They get on.", 2, 11, set: 4.5f);
                S("car_wet", "An optimist's car", SiteKind.Car, "car_b", 664, 326, "Summer tyres. A roof box. A canoe.", 1, set: 1.5f, paint: 0x4C8C7A, side: true);
                S("bench_mere", "The good bench", SiteKind.Bench, "bench", 500, 306, "Best view in the county. It's mostly white.", 1, set: 2);
                S("house_north", "Northshore", SiteKind.House, "cottage_c", 640, 474, "They'd been signalling with a torch since week two. Lovely to be noticed.", 2, 11, set: 4.5f);

                reg = Region.Pass;
                S("loco", "The 8.14 to Great Mither", SiteKind.Train, "loco", 343, 716.4f, "\"We apologise for the delay\", says the driver, and means it.", 5, 10, yaw: 88, hx: 4, hz: 7.2f);
                S("coach_a", "Coach A", SiteKind.Train, "coach", 364, 717.2f, "The passengers have formed a committee. There are minutes.", 3, 8, yaw: 88, hx: 4, hz: 9.6f);
                S("coach_b", "Coach B", SiteKind.Train, "coach", 383.4f, 717.9f, "The Quiet Coach. Two divorces and a wedding, all in whispers.", 3, 8, yaw: 88, hx: 4, hz: 9.6f);
                S("coach_c", "The buffet car", SiteKind.Train, "coach", 402.8f, 718.6f, "Down to one sandwich. It has become a sort of mascot.", 3, 9, yaw: 88, hx: 4, hz: 9.6f);
                S("alpine_hotel", "The Hotel Elbow", SiteKind.Hotel, "alpine_hotel", 236, 722, "Half board, full since September. The yodelling is not optional.", 5, 16, yaw: 180, hx: 15.4f, hz: 11.4f);
                S("tunnel", "Elbow Tunnel", SiteKind.Tower, "tunnel_portal", 306, 714.5f, "Light at the end of it. It's a man with a torch, asking if there's light at the end of it.", 3, yaw: 88, hx: 7.5f, hz: 6.4f);
                S("refuge", "The refuge", SiteKind.Hut, "hut", 134, 552, "Six climbers and one pan. They have opinions about soup.", 3, 13, yaw: 120, hx: 6, hz: 5.6f);
                S("bothy", "Halfway hut", SiteKind.Hut, "hut", 296, 562, "\"Halfway to where?\" Nobody has ever got that far.", 2, 13, set: 4);
                S("sheep_fold", "Forty-one sheep", SiteKind.Animal, "sheep", 200, 468, "There were forty. Nobody is saying anything.", 2, 6, yaw: 60, hx: 6, hz: 6);
                S("car_wedding", "A wedding car", SiteKind.Car, "car_b", 340, 500, "They got married anyway. The bonnet did the readings.", 2, set: 1.6f, paint: 0xE9E6DC, side: true);
                S("van_ices", "An ice cream van", SiteKind.Van, "van", 268, 540, "Trade has been slow.", 3, set: 1.5f, paint: 0xE7A7B4, side: true);
                S("lookout_bench", "The lookout", SiteKind.Bench, "bench", 462, 600, "You can see the whole lake. And a small figure in Doris, waving.", 2, yaw: 130, hx: 3.2f, hz: 2.8f);
                S("chair_lift", "Chair seven", SiteKind.Secret, "chair", 238, 616, "He'd paid for the whole day.", 2, set: 3);
                S("cairn_elbow", "The cairn", SiteKind.Secret, "cairn", 178, 527, "Add a stone, it's lucky. Someone has added a scone.", 1, set: 2);
                S("halt_house", "Mither Halt", SiteKind.House, "cottage_c", 318, 668, "The stationmaster saluted. His arm had frozen like that, but still.", 2, 12, set: 4);
                S("tea_elbow", "Top Teas", SiteKind.Kiosk, "tea_stall", 268, 653, "Highest tea in the county. Coldest, too.", 2, 13, set: 3);
                S("bus_elbow", "The 42", SiteKind.Bus, "bus", 316, 582, "Running about eleven weeks late. The driver would like that kept quiet.", 4, 9, set: 2, side: true);
                S("deer", "A deer", SiteKind.Animal, "deer", 424, 562, "Looked at you. Looked at the truck. Decided you'd do.", 1, set: 3);
                S("caravan_pass", "A caravan, on the pass", SiteKind.House, "caravan", 430, 660, "Everybody behind him has forgiven him now. There were only thirty.", 2, 9, set: 1.8f, side: true);

                reg = Region.City;
                S("clock_tower", "The clock tower", SiteKind.Tower, "clock_tower", 693.6f, 740.6f, "Ten past eight. It has been ten past eight since the clouds came in.", 5, 12, yaw: 180, hx: 8.7f, hz: 9);
                S("hotel_grand", "The Grand Mither", SiteKind.Hotel, "hotel_grand", 707, 767, "Reception is now on the third floor. Breakfast is where it always was, under it.", 5, 15, set: 4);
                S("cinema", "The Regal", SiteKind.Cinema, "cinema", 715, 686, "They've seen it two hundred and six times. They'd like to stay for the end.", 4, 13, set: 3);
                S("store", "Pettifer & Daughters", SiteKind.Shop, "store", 654, 690, "Four floors, one lift, everybody in Bedding.", 4, 13, set: 3);
                S("library", "The Central Library", SiteKind.School, "library", 706, 641, "No fines. She's thought about it, and no fines.", 4, 13, set: 3);
                S("station_hall", "Great Mither station", SiteKind.Train, "station_hall", 762, 826, "The 8.14 is expected. The 8.14 is always expected.", 5, 14, yaw: 180, hx: 15.4f, hz: 12.4f);
                S("flats_a", "Assurance House", SiteKind.House, "block_a", 607, 728, "They knocked on the window from the inside. The fourth-floor window.", 3, 12, set: 3);
                S("flats_b", "Fore Street Mansions", SiteKind.House, "block_b", 641, 731, "Everybody moved up a floor every week. They've run out of floors.", 3, 12, set: 3);
                S("flats_c", "Paragon Buildings", SiteKind.House, "block_c", 664, 774, "A string quartet on five, a drummer on six. They've come to an arrangement.", 3, 12, set: 3);
                S("flats_d", "Temperance House", SiteKind.House, "block_d", 752, 766, "It was the only dry building in the city.", 3, 12, set: 3);
                S("flats_e", "Ransome's", SiteKind.House, "block_b", 774, 728, "The post still comes. They don't know how. They don't like to ask.", 3, 12, set: 3);
                S("flats_f", "East Street Chambers", SiteKind.House, "block_a", 806, 730, "Eleven solicitors. They have billed the snow.", 3, 12, set: 3);
                S("flats_g", "Observatory Flats", SiteKind.House, "block_c", 806, 778, "Telescope on the roof. \"Clouds, mostly.\"", 3, 12, set: 3);
                S("flats_h", "Lamplighter House", SiteKind.House, "block_d", 641, 641, "One bulb between eight flats. They take it in turns to have an evening.", 3, 12, set: 3);
                S("pack_igloo", "The Third Floor Arms", SiteKind.Pub, "tea_stall", 695, 718, "A pop-up. It popped up through nine metres of snow.", 3, 14, yaw: 200, hx: 4.2f, hz: 3.8f);
                S("pack_market", "The upper market", SiteKind.Kiosk, "market_stall", 756, 684, "Fresh veg. Fresh from a freezer the size of a city.", 2, 10, yaw: 90, hx: 4, hz: 4);
                S("pack_snowman", "A snowman in a bowler", SiteKind.Secret, "snowman", 652, 791, "Works in the City. Won't take it home with him.", 2, yaw: 150, hx: 3.4f, hz: 3.4f);
                S("pack_shed", "The rooftop garden", SiteKind.Hut, "roof_shed", 766, 668, "It used to be on a roof. Then it was at street level. Leeks did well.", 3, 11, yaw: 15, hx: 4.6f, hz: 4.4f);
                S("pack_skylight", "A skylight", SiteKind.Secret, "skylight", 652, 664, "Forty ballet dancers looked up at you, on the beat.", 3, 8, yaw: 0, hx: 4, hz: 4);
                S("pack_taxi", "A taxi, on top", SiteKind.Car, "taxi", 800, 708, "The meter's running. It's been running. Don't look at the meter.", 3, yaw: 70, hx: 3.6f, hz: 5);
                S("pack_deckchairs", "Rooftop viewing gallery", SiteKind.Bench, "bench", 722, 738, "Best seats in the city, about where the pigeons used to be.", 1, yaw: 220, hx: 3.2f, hz: 2.8f);
                S("pack_kiosk", "The upper news", SiteKind.Kiosk, "kiosk", 604, 711, "Today's paper. It's from October, but nothing has happened.", 2, 9, yaw: 60, hx: 3.8f, hz: 3.8f);
                S("tram_12", "The number 12 tram", SiteKind.Tram, "tram", 757, 710, "Doors closing, they'd announced. Doors have been closing for ninety days.", 5, 9, set: 1.6f, thaw: true, side: true);
                S("tram_7", "The number 7 tram", SiteKind.Tram, "tram", 652, 747, "Standing room only, and they've been very good about it.", 5, 9, set: 1.4f, thaw: true, side: true);
                S("bus_city", "The night bus", SiteKind.Bus, "bus", 782, 680, "It's still going home. In a sense they're all still going home.", 4, 9, set: 1.4f, thaw: true, side: true);
                S("taxi_rank", "The taxi rank", SiteKind.Car, "taxi", 748, 795, "\"Where to?\" He's been practising.", 3, set: 1.4f, thaw: true, side: true);
                S("statue", "Sir Ambrose Mither", SiteKind.Statue, "statue", 707, 732, "Founder of the city, pointing at where the snow would come from. Nobody asked him.", 4, yaw: 180, thaw: true, hx: 4.6f, hz: 4.6f);
                S("fountain", "The Jubilee Fountain", SiteKind.Fountain, "fountain", 720, 718, "Frozen mid-splash. It carried straight on as if you'd interrupted.", 4, yaw: 0, thaw: true, hx: 6, hz: 6);
                S("kiosk_flowers", "Flower stall", SiteKind.Kiosk, "market_stall", 706, 711, "Snowdrops. She did see the funny side, around week six.", 3, yaw: 120, thaw: true, hx: 3.6f, hz: 3.6f);
                S("phone_city", "A phone box, off the hook", SiteKind.PhoneBox, "phone_box", 689, 688, "\"Hello? Yes, still holding.\"", 2, set: 1.4f, thaw: true);
                S("car_mayor", "The mayor's car", SiteKind.Car, "car_b", 633, 676, "Parked for a short meeting, with trailers. The mayor is still in it.", 4, set: 1.4f, thaw: true, paint: 0x1C1D20, side: true);
                S("van_piano", "A piano, being delivered", SiteKind.Van, "van", 672, 723, "Third floor, they'd said. For a while there it was easy.", 3, set: 1.4f, thaw: true, paint: 0x2F5C86, side: true);
                S("bench_city", "Bishop's bench", SiteKind.Bench, "bench", 652, 765, "Two people met here on the first of October. They've met again.", 2, yaw: 180, thaw: true, hx: 3, hz: 2.6f);
                S("post_city", "The central post box", SiteKind.PostBox, "post_box", 617, 684, "One letter. It says \"How's the weather?\"", 2, set: 1.4f, thaw: true);

                reg = Region.Station;
                int gate = 0; for (int i = 1; i < main.Pts.Length - 1; i++) if ((main.Pts[i] - new V2(443, 926)).Len2 < (main.Pts[gate] - new V2(443, 926)).Len2) gate = i;
                S("station_main", "The weather station", SiteKind.Machine, "station_main", 480, 971, "\"Do you have an appointment?\"", 6, 16, yaw: 180, hx: 13.6f, hz: 10.8f); c.Machine = new V2(480, 962.5f); c.MachineYaw = MathF.PI;
                S("station_gate", "The front gate", SiteKind.Tower, "station_gate", main.Pts[gate].X, main.Pts[gate].Z, "\"Closed due to weather.\" There's a long queue of weather.", 3, yaw: (main.Pts[gate + 1] - main.Pts[gate - 1]).Yaw / D2R + 180, hx: 5.4f, hz: 2.6f);
                S("mast", "The mast", SiteKind.Tower, "mast", 500, 959, "97.3. You're standing on Pauline.", 4, 6, yaw: 0, hx: 5, hz: 5);
                S("screens", "The Stevenson screens", SiteKind.Hut, "stevenson_screen", 464, 956, "Louvred, white, and very sure of themselves. Minus nineteen.", 3, yaw: 170, hx: 3.4f, hz: 3.2f);
                S("keeper", "The keeper's hut", SiteKind.Hut, "hut", 505, 932, "The keeper has kept everything. It's what it says on the badge.", 4, 14, set: 4);
                S("radar", "The radar dish", SiteKind.Tower, "radar_dish", 380, 953, "It says there's something orange coming. It says it's friendly.", 4, yaw: 120, hx: 5.4f, hz: 5.4f);
                S("cairn_dither", "The top cairn", SiteKind.Secret, "cairn", 652, 919, "A tin with a visitors' book in it. Last entry: \"Bit nippy.\"", 3, yaw: 0, hx: 3.6f, hz: 3.6f);
                S("hermit", "The hermit", SiteKind.Hut, "hut", 300, 880, "\"Ninety days? I'd have said a fortnight. Close the door.\"", 4, 14, yaw: 125, hx: 6, hz: 5.6f);
                S("anemometer", "The anemometer", SiteKind.Tower, "anemometer", 540, 886, "It measures wind. It would like the wind to know that.", 2, set: 2.2f);
                S("van_form", "A courier's van", SiteKind.Van, "van", 450, 829, "Parcel for the weather station. \"Sorry we missed you\", it says, on the inside.", 4, 9, set: 1.6f, paint: 0x6E5A8A, side: true);
                S("hut_dither", "Shift hut", SiteKind.Hut, "hut", 512, 890, "Two forecasters, playing cards. One of them always knows what's coming.", 3, 14, set: 4);
                c.OnPack = new bool[sites.Count]; for (int i = 0; i < sites.Count; i++) c.OnPack[i] = sites[i].Key.StartsWith("pack_", StringComparison.Ordinal);
            }

            void Solid(V2 p, float hx, float hz, float yaw) => solids.Add(new Solid { Pos = p, HX = hx, HZ = hz, Yaw = yaw });
            void PlaceSolids()
            {
                Solid(c.Isle, c.IsleR - .8f, c.IsleR * .7f, 0); Solid(c.Isle, c.IsleR * .7f, c.IsleR - .8f, 0);
                foreach (var s in sites)
                {
                    var (fx, fz) = Foot(s.Model); fx *= s.Scale; fz *= s.Scale; if (s.Kind is SiteKind.Animal || s.Model == "jetty") continue; if (s.Model == "tunnel_portal") { V2 f = V2.Dir(s.Yaw), r = f.Right; Solid(s.Pos + r * 8.4f, 4.2f, 3, s.Yaw); Solid(s.Pos - r * 8.4f, 4.2f, 3, s.Yaw); Solid(s.Pos - f * 4.4f, 4.4f, 2.6f, s.Yaw); continue; }
                    if (s.Model == "station_gate") { V2 r = V2.Dir(s.Yaw).Right; Solid(s.Pos + r * 5.3f, .4f, .4f, s.Yaw); Solid(s.Pos - r * 5.3f, .4f, .4f, s.Yaw); continue; }
                    if (s.Kind == SiteKind.Spring) { Solid(s.Pos, 4.2f, 2.4f, 0); Solid(s.Pos, 2.4f, 4.2f, 0); Solid(s.Pos, 3.5f, 3.5f, 0); continue; } // a ring of stones, and it is hot
                    Solid(s.Pos, fx, fz, s.Yaw);
                }
            }
            RegionInfo RegionCard(Region r) => r switch
            {
                Region.Village => new RegionInfo { Id = r, Name = "Little Mither", Sub = "Population 212, all indoors", Centre = new V2(335, 163), Radius = 150, ThawFrom = Find("bandstand").Pos, Cold = .6f, Pay = 1 },
                Region.Lake => new RegionInfo { Id = r, Name = "Spoon Mere", Sub = "Closed for swimming", Centre = new V2(600, 380), Radius = 190, ThawFrom = c.LakeCentre, Cold = .9f, Pay = 2.6f },
                Region.Pass => new RegionInfo { Id = r, Name = "The Elbow", Sub = "Single track with passing remarks", Centre = new V2(300, 600), Radius = 200, ThawFrom = Find("loco").Pos, Cold = 1.3f, Pay = 7 },
                Region.City => new RegionInfo { Id = r, Name = "Great Mither", Sub = "Mind the third floor", Centre = new V2(707, 728), Radius = 150, ThawFrom = Find("statue").Pos, Cold = 1.15f, Pay = 19 },
                _ => new RegionInfo { Id = r, Name = "Mount Dither", Sub = "Where the weather is from", Centre = new V2(480, 905), Radius = 190, ThawFrom = c.Machine, Cold = 1.8f, Pay = 50 }
            };
            /// <summary>The ten foot drifts: middle, half length across the road, half width along it, how high, which way.</summary>
            List<(float x, float z, float len, float wide, float high, float yaw)> Monsters()
            {
                var l = new List<(float, float, float, float, float, float)>(); void M(float s, float high, float wide = 11, float len = 17, float slew = 14) { V2 p = c.Roads[0].At(s), d = c.Roads[0].Dir(s); l.Add((p.X, p.Z, len, wide, high, d.Yaw / D2R + slew)); }
                float L = c.Roads[0].Length; float At(float x, float z) { int b = 0; float best = 1e9f; for (int i = 0; i < main.Pts.Length; i++) { float d = (main.Pts[i] - new V2(x, z)).Len2; if (d < best) { best = d; b = i; } } return main.Len[b]; }
                M(At(384, 188), 2.6f, 9, 15); M(At(440, 270), 2.9f, 11); M(At(690, 322), 3.05f); M(At(560, 466), 3); M(At(330, 490), 3.1f, 12); M(At(250, 550), 3.3f, 12); M(At(300, 594), 3.3f, 12); M(At(400, 667), 3.4f, 13); M(At(650, 702), 3.1f, 10, 13); M(At(735, 770), 3.1f, 10, 13); M(At(560, 842), 3.6f, 13); M(At(470, 877), 3.8f, 14); M(At(500, 914), 3.9f, 13);
                l.Add((625, 775, 13, 10, 3.2f, 8)); l.Add((790, 680, 13, 10, 3, -8)); l.Add((350, 70, 14, 9, 2.4f, 90)); l.Add((760, 392, 14, 9, 2.8f, 60)); l.Add((340, 689, 14, 10, 3.1f, 80)); return l;
            }
            int[] SegsNear(V2 p, float r, bool mainOnly = true) { var l = new List<int>(); foreach (var s in c.Segments) if ((s.Main || !mainOnly) && s.RoadId >= 0) { var road = c.Roads[s.RoadId]; for (float d = s.S0; d <= s.S1; d += 4) if ((road.At(d) - p).Len < r) { l.Add(s.Id); break; } } return l.ToArray(); }
            void PlanSlopes()
            {
                var l = new List<Slope>(); void A(string name, float tx, float tz, float bx, float bz, float w, float gx, float gz, float bounty) => l.Add(new Slope { Id = l.Count, Name = name, Top = new V2(tx, tz), Bottom = new V2(bx, bz), Width = w, Trigger = new V2(gx, gz), TriggerRadius = 26, Bounty = bounty, Blocks = SegsNear(new V2(bx, bz), w * .42f) });
                A("The Shoulder", 150, 566, 192, 534, 38, 238, 505.5f, 400); A("Lower Elbow", 330, 578, 322, 549, 40, 280, 550, 600); A("The Eyebrow", 440, 716, 432, 678, 38, 388, 662, 900); A("Dither's Lip", 480, 905, 478, 877, 44, 430, 877, 4000); c.Slopes = l.ToArray();
            }
            void PlanStreams() { Stream(210, 578); Stream(330, 528); Stream(430, 640); Stream(262, 672); Stream(640, 570); Stream(770, 560); Stream(420, 350); Stream(700, 240); Stream(300, 330); Stream(500, 820); Stream(560, 935); Stream(350, 890); }
        }
    }
}
