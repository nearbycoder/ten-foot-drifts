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
            var c = G.C; if (r < 0 || r >= c.Regions.Length) yield break; var info = c.Regions[r]; V2 from = info.ThawFrom, mid = info.Centre; bool city = r == 3; float reach = Reach(r, from) + 30, dur = city ? 9 : 6.6f; bool set = false;
            void All() { if (set) return; set = true; ThawWave(r, from, reach, 1); if (city) { G.PackLevel = 0; T.Place(T.Pos, T.Yaw); } rebuild = .1f; }
            Take(); Quiet(.12f, .7f); tidy = () => { All(); Quiet(1, 1.4f); T.Place(T.Pos, T.Yaw); GiveBack(1.8f); };
            if (city) { var p = Route.Safe(T.Pos, out float y); if ((p - T.Pos).Len2 > .01f) { T.Place(p, float.IsNaN(y) ? T.Yaw : y); Glide(.01f); } }
            var c0 = G.At(from, 1.7f); V2 away = from - mid; if (away.Len < 12) away = V2.Dir(3.5f); away = away.Unit; float yaw = away.Yaw, wide = Wide, near = 12.5f * Mathf.Lerp(1, wide, .6f);
            // quiet. a drip. another.
            int drip = 0; float steam = 0; for (float t = 0; t < 2.1f && !skip; t += Dt) { if (drip == 0 && t > .75f || drip == 1 && t > 1.35f || drip == 2 && t > 1.7f) { drip++; Sounds("drip", .8f, 1 + .12f * drip, c0); G.Fx.Burst("drip", c0 + Vector3.up * 2.2f, 1); } steam += Dt; if (steam > .16f) { steam = 0; G.Fx.Burst("steam", G.At(from + V2.Dir(R01 * 6.28f) * (2 + 2 * R01), .4f), .6f + t); } var d = V2.Dir(yaw + t * (Calm ? 0 : .04f)); Aim(c0 + Flat3(d * near, 1.5f), c0 + Vector3.up * .8f, 40); yield return null; }
            Quiet(1, 1.5f); Sounds("thaw_whoosh", 1); G.Eye.Shake(.2f); Glide(city ? 1.6f : .9f); float turn = 1.7f, spray = 0, slide = 0, hats = 0; int heard = 0; V2 park = T.Pos, ahead = V2.Dir(T.Yaw);
            for (float t = 0; t < 1 && !skip; t += Dt / dur)
            {
                float e = Mathf.Pow(t, 1.55f), radius = Mathf.Lerp(3, reach, e); ThawWave(r, from, radius, Mathf.Clamp01(e)); if (city) { G.PackLevel = 1 - Ease(Mathf.Clamp01(t * 1.08f)); T.Place(T.Pos, T.Yaw); G.Eye.Shake(Dt * .5f * (1 - t)); }
                // what the edge of it does as it goes past
                spray += Dt * Mathf.Lerp(16, 46, e); while (spray > 1) { spray--; var q = from + V2.Dir(R01 * 6.2832f) * radius; if (q.X > 4 && q.Z > 4 && q.X < 1020 && q.Z < 1020 && (int)c.RegionOf(q.X, q.Z) == r) G.Fx.Burst(R01 < .3f ? "splash" : "melt", G.At(q, .5f), 1.2f); }
                slide -= Dt; if (slide < 0) { slide = .14f; for (int k = 0; k < 6; k++) { var ids = info.Sites; if (ids == null || ids.Length == 0) break; var st = c.Sites[ids[dice.Next(ids.Length)]]; float d = (st.Pos - from).Len; if (Mathf.Abs(d - radius) > 16 || st.Kind is not (SiteKind.House or SiteKind.Shop or SiteKind.Pub or SiteKind.Church or SiteKind.School or SiteKind.Hotel or SiteKind.Cinema)) continue; G.Fx.Burst("roof", G.At(st.Pos, 5), 1.4f); if (R01 < .5f) Sounds("roof_slide", .5f, .9f + .3f * R01, G.At(st.Pos, 3)); break; } }
                if (t > .5f && (hats -= Dt) < 0) { hats = .35f; G.Fx.Burst("hats", G.At(from + V2.Dir(R01 * 6.28f) * (3 + R01 * 9), 1.7f), 1); } if (heard == 0 && t > .22f) { heard = 1; Sounds("stream_start", .8f); } if (heard == 1 && t > .5f) { heard = 2; Sounds("birds", .7f); } if (heard == 2 && t > .62f) { heard = 3; Sounds("cheer", .7f); }
                if (city && t < .5f) { float b = 11 * wide - 3 * t; var d = ahead * -b + ahead.Right * (2.6f + 1.5f * t); var at = G.At(park) + Flat3(d, 2.4f + 1.4f * t); Aim(at, G.At(park, 2.2f) + Flat3(ahead * 9), 54); }
                else { if (city && heard < 9) { heard = Mathf.Max(heard, 9); Glide(1.7f); } float u = Ease(city ? (t - .5f) * 2 : t), R = Mathf.Lerp(city ? 26 : near, Mathf.Min(reach * .8f, 128) * Mathf.Lerp(1, wide, .5f), u), H = Mathf.Lerp(city ? 12 : 3.2f, Mathf.Min(reach * .52f, 78), u); var d = V2.Dir(yaw + (Calm ? 0 : turn * u)); var look = Vector3.Lerp(city ? G.At(park, 3) : c0, G.At(mid, 0), u); Aim(look + Flat3(d * R, H), look, Mathf.Lerp(42, 52, u)); }
                yield return null;
            }
            All(); Sign(info.Name, Spring[r], 4.6f, true); Sounds("sign", .6f); for (float t = 0; t < 2.6f && !skip; t += Dt) { float R = Mathf.Min(reach * .8f, 128) * Mathf.Lerp(1, wide, .5f), H = Mathf.Min(reach * .52f, 78); var d = V2.Dir(yaw + (Calm ? 0 : turn + t * .05f)); var look = G.At(mid, 0); Aim(look + Flat3(d * R, H), look, 52); hats -= Dt; if (hats < 0) { hats = .5f; G.Fx.Burst("hats", G.At(from + V2.Dir(R01 * 6.28f) * (3 + R01 * 9), 1.7f), 1); } yield return null; }
        }
        static readonly string[] Spring = { "Spring, until further notice", "The ice has gone back to being water", "Sheep first. Caravans later.", "Mind the gap: it was nine metres", "The view is included" };
        /// <summary>How far the edge of a region is from a place in it.</summary>
        static float Reach(int r, V2 from) { float m = 40; for (int z = 8; z < 1024; z += 16) for (int x = 8; x < 1024; x += 16) if (G.C.RegionAt[z * County.Size + x] == r) { float d = (new V2(x, z) - from).Len; if (d > m) m = d; } return m; }
    }
}
