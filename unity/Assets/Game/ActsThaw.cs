using System.Collections;
using UnityEngine;

namespace TenFoot
{
    public partial class Acts
    {
        float Wide => layerH > layerW ? Mathf.Clamp(layerH / Mathf.Max(1, layerW), 1, 1.9f) : 1;
        static Vector3 Flat3(V2 d, float up = 0) => new(d.X, up, d.Z);

        // ---------------------------------------------------------------- the mountain clears its throat
        IEnumerator Slide(int id)
        {
            var c = G.C; if (c.Slopes == null || id < 0 || id >= c.Slopes.Length) yield break; var s = c.Slopes[id]; bool landed = false; void Land() { if (landed) return; landed = true; PowderFront(id, 1); G.R.AvalancheDone(id); rebuild = .3f; }
            Take(); tidy = () => { Land(); Quiet(1, 1.5f); GiveBack(1.8f); };
            // stand below and to the side, on whichever side the truck is, and look up the fall line
            V2 down = (s.Bottom - s.Top).Unit, side = down.Right; float len = (s.Bottom - s.Top).Len; if ((T.Pos - s.Bottom).Dot(side) < 0) side = side * -1; V2 stand = s.Bottom + down * (16 + len * .12f) + side * (s.Width * .5f + 16 + len * .22f); float k = Wide; stand = s.Bottom + (stand - s.Bottom) * k;
            var eye = G.At(stand, 9 + len * .1f); var top = G.At(V2.Lerp(s.Top, s.Bottom, .12f), 2); var mid = G.At(V2.Lerp(s.Top, s.Bottom, .5f), 2); var end = G.At(s.Bottom, 2); eye = Clear(eye, top); eye = Clear(eye, mid);
            // the horn comes back off the other side of the valley, then nothing does
            Sounds("horn_echo", .5f, .96f); int echo = 0; for (float t = 0; t < 1.5f && !skip; t += Dt) { if (echo == 0 && t > .42f) { echo = 1; Sounds("horn_echo", .3f, .92f); } if (echo == 1 && t > .95f) { echo = 2; Sounds("horn_echo", .14f, .88f); Quiet(0, .25f); } Aim(eye, top, 46, false); yield return null; }
            for (float t = 0; t < .5f && !skip; t += Dt) { Aim(eye, top, 46, false); yield return null; }
            // a line, and then the line is a gap
            Sounds("crack", 1, 1, top); G.Eye.Shake(.35f); for (float t = 0; t < .7f && !skip; t += Dt) { PowderFront(id, t / .7f * .12f); Aim(eye, top, 46 - 3 * t, false); yield return null; }
            Quiet(1, .1f); Sounds("avalanche", 1, 1, mid); float dur = Mathf.Clamp(2.8f + len * .016f, 3, 5.2f), dust = 0; for (float t = 0; t < 1 && !skip; t += Dt / dur)
            {
                float q = t * t * (1.6f - .6f * t), front = Mathf.Lerp(.02f, 1, q); PowderFront(id, .12f + .8f * q); G.Eye.Shake(Dt * (.7f + 1.5f * q)); dust += Dt; if (dust > .07f) { dust = 0; var p = V2.Lerp(s.Top, s.Bottom, front) + side * ((R01 - .5f) * s.Width); G.Fx.Burst("powder", G.At(p, 1.5f), 1.6f + 2 * q); }
                Aim(eye, Vector3.Lerp(top, end, Ease(front)), Mathf.Lerp(44, 50, t), false); yield return null;
            }
            Land(); Sounds("avalanche_land", .9f, 1, end); if (G.Set.Flashes) G.Eye.Shake(.5f); for (float t = 0; t < 1 && !skip; t += Dt / 2.6f) { PowderFront(id, .92f + .08f * t); if (t < .4f && R01 < Dt * 9) G.Fx.Burst("powder", G.At(s.Bottom + side * ((R01 - .5f) * s.Width * 1.3f) + down * (R01 * 14), 1), 2.4f * (1 - t)); Aim(eye, end + Vector3.up * 2, 50, false); yield return null; }
        }

        // ---------------------------------------------------------------- spring, outwards from the bandstand
        IEnumerator Thaw(int r)
        {
            var c = G.C; if (r < 0 || r >= c.Regions.Length) yield break; var info = c.Regions[r]; V2 from = info.ThawFrom, mid = info.Centre; bool city = r == 3; float reach = Reach(r, from) + 30, dur = city ? 13.5f : 7.4f; bool set = false; shown[r] = 1; signs.Clear(); if (board != null) board.For = Mathf.Min(board.For, board.T + .2f); /* its name comes at the end, with the season */
            void All() { if (set) return; set = true; ThawWave(r, from, reach, 1); if (city) { G.PackLevel = 0; T.Place(T.Pos, T.Yaw); } rebuild = .1f; }
            Take(); Quiet(.12f, .7f); tidy = () => { All(); Quiet(1, 1.4f); if (r == 1 && Lake(T.Pos) < 1.05f) { V2 dry = Dry(T.Pos, out float dy); T.Place(dry, dy); } else T.Place(T.Pos, T.Yaw); GiveBack(1.8f); };
            if (city) { var p = Route.Safe(T.Pos, out float y); if ((p - T.Pos).Len2 > .01f) { T.Place(p, float.IsNaN(y) ? T.Yaw : y); Glide(.01f); } }
            V2 stand = CityStand(from); float third = G.Floor(stand.X, stand.Z) + 3.4f;
            var c0 = G.At(from, 1.7f); V2 away = from - mid; if (away.Len < 12) away = V2.Dir(3.5f); away = away.Unit; float yaw = away.Yaw, wide = Wide, near = 12.5f * Mathf.Lerp(1, wide, .6f);
            // quiet. a drip. another.
            int drip = 0; float steam = 0, far = Mathf.Min(reach * .78f, 122) * Mathf.Lerp(1, wide, .5f), high_ = Mathf.Min(reach * .4f, city ? 58 : 52); var last = G.At(mid, 0); if (city) last.y = c.Ground(mid.X, mid.Z) + 6; for (float t = 0; t < 2.1f && !skip; t += Dt) { if (drip == 0 && t > .75f || drip == 1 && t > 1.35f || drip == 2 && t > 1.7f) { drip++; Sounds("drip", .8f, 1 + .12f * drip, c0); G.Fx.Burst("drip", c0 + Vector3.up * 2.2f, 1); } steam += Dt; if (steam > .16f) { steam = 0; G.Fx.Burst("steam", G.At(from + V2.Dir(R01 * 6.28f) * (2 + 2 * R01), .4f), .6f + t); } var d = V2.Dir(yaw + t * (Calm ? 0 : .04f)); Aim(c0 + Flat3(d * near, 1.5f), c0 + Vector3.up * .8f, 40); yield return null; }
            Quiet(1, 1.5f); Sounds("thaw_whoosh", 1); G.Eye.Shake(.2f); Glide(city ? 1.6f : .9f); float turn = 1.7f, spray = 0, slide = 0, hats = 0; int heard = 0; V2 park = T.Pos, ahead = V2.Dir(T.Yaw);
            for (float t = 0; t < 1 && !skip; t += Dt / dur)
            {
                float e = Mathf.Pow(t, 1.55f), radius = Mathf.Lerp(3, reach, e); ThawWave(r, from, radius, Mathf.Clamp01(e)); if (city) { float w = Mathf.Clamp01(t / Sunk_); G.PackLevel = 1 - Ease(w); T.Place(T.Pos, T.Yaw); if (w < 1) G.Eye.Shake(Dt * (.35f + .5f * Mathf.Sin(w * Mathf.PI))); if (w < 1 && R01 < Dt * 14) { var q = stand + V2.Dir((float)(R01 * 6.28f)) * (8 + 26 * R01); G.Fx.Burst(R01 < .5f ? "powder" : "melt", G.At(q, .4f), 1.1f); } }
                // what the edge of it does as it goes past
                spray += Dt * Mathf.Lerp(16, 46, e); while (spray > 1) { spray--; var q = from + V2.Dir(R01 * 6.2832f) * radius; if (q.X > 4 && q.Z > 4 && q.X < 1020 && q.Z < 1020 && (int)c.RegionOf(q.X, q.Z) == r) G.Fx.Burst(R01 < .3f ? "splash" : "melt", G.At(q, .5f), 1.2f); }
                slide -= Dt; if (slide < 0) { slide = .14f; for (int k = 0; k < 6; k++) { var ids = info.Sites; if (ids == null || ids.Length == 0) break; var st = c.Sites[ids[dice.Next(ids.Length)]]; float d = (st.Pos - from).Len; if (Mathf.Abs(d - radius) > 16 || st.Kind is not (SiteKind.House or SiteKind.Shop or SiteKind.Pub or SiteKind.Church or SiteKind.School or SiteKind.Hotel or SiteKind.Cinema)) continue; G.Fx.Burst("roof", G.At(st.Pos, 5), 1.4f); if (R01 < .5f) Sounds("roof_slide", .5f, .9f + .3f * R01, G.At(st.Pos, 3)); break; } }
                if (t > .5f && (hats -= Dt) < 0) { hats = .35f; G.Fx.Burst("hats", G.At(from + V2.Dir(R01 * 6.28f) * (3 + R01 * 9), 1.7f), 1); } if (heard == 0 && t > .22f) { heard = 1; Sounds("stream_start", .8f); } if (heard == 1 && t > .5f) { heard = 2; Sounds("birds", .7f); } if (heard == 2 && t > .62f) { heard = 3; Sounds("cheer", .7f); }
                if (city && t < Crane_)
                {
                    // from the third floor, which was the ground: it goes down like a lift, and the square comes up out of it. Then down into the street, and up at all of it
                    float w = Mathf.Clamp01(t / Sunk_), fall = Ease(Mathf.Clamp01((w - .5f) / .62f)), up = Ease(Mathf.Clamp01((t - Sunk_ * .72f) / (Crane_ - Sunk_ * .72f))); float street = G.C.Ground(stand.X, stand.Z); V2 into = (from - stand).Unit; V2 at2 = stand + into * (Calm ? 0 : 2.5f * t);
                    var at = new Vector3(at2.X, Mathf.Lerp(third, street + 1.9f, fall), at2.Z); var low = G.At(from + into * 4, 1.2f); var high = new Vector3(from.X - 6, street + 17, from.Z + 14); Aim(at, Vector3.Lerp(low, high, up), Mathf.Lerp(54, 62, up) * Mathf.Lerp(1, 1.12f, wide - 1), true);
                }
                else { if (city && heard < 9) { heard = Mathf.Max(heard, 9); Glide(2.6f); } float u = Ease(city ? (t - Crane_) / (1 - Crane_) : t), R = Mathf.Lerp(city ? 34 : near, far, u), H = Mathf.Lerp(city ? 16 : 3.2f, high_, u); var d = V2.Dir(yaw + (Calm ? 0 : turn * u)); var look = Vector3.Lerp(city ? G.At(from, 12) : c0, last, u); Aim(look + Flat3(d * R, H), look, Mathf.Lerp(42, 52, u)); }
                yield return null;
            }
            All(); last.y = G.At(mid).y + (city ? 6 : 0); Sign(info.Name, Spring[r], 3.7f, true); Sounds("sign", .6f); for (float t = 0; t < 4.4f && !skip; t += Dt) { var d = V2.Dir(yaw + (Calm ? 0 : turn + t * .05f)); Aim(last + Flat3(d * far, high_), last, 52); hats -= Dt; if (hats < 0) { hats = .5f; G.Fx.Burst("hats", G.At(from + V2.Dir(R01 * 6.28f) * (3 + R01 * 9), 1.7f), 1); } yield return null; }
            if (skip && board != null) board.For = Mathf.Min(board.For, board.T + 1.2f);
        }
        const float Sunk_ = .5f, Crane_ = .64f;
        /// <summary>Where the camera waits for the city: across the square from the statue, clear of walls and of the lorry.</summary>
        V2 CityStand(V2 from) { V2 best = from + new V2(-7, -27); float bs = -1e9f; for (int i = 0; i < 9; i++) { V2 p = from + V2.Dir(Mathf.PI + (i - 4) * .16f + .25f) * 26; if (Route.Blocked(p, 2.4f) || Walls_(p, from)) continue; float s = -Mathf.Abs(i - 4) - (Near_(p, from, T.Pos) < 7 ? 20 : 0); if (s > bs) { bs = s; best = p; } } return best; }
        static float Near_(V2 a, V2 b, V2 p) { V2 d = b - a; float t = Mathf.Clamp01((p - a).Dot(d) / Mathf.Max(1, d.Len2)); return (a + d * t - p).Len; }
        static readonly string[] Spring = { "Spring, until further notice", "The ice has gone back to being water", "Sheep first. Caravans later.", "Mind the gap: it was nine metres", "The view is included" };
        /// <summary>How far the edge of a region is from a place in it.</summary>
        static float Reach(int r, V2 from) { float m = 40; for (int z = 8; z < 1024; z += 16) for (int x = 8; x < 1024; x += 16) if (G.C.RegionAt[z * County.Size + x] == r) { float d = (new V2(x, z) - from).Len; if (d > m) m = d; } return m; }
    }
}
