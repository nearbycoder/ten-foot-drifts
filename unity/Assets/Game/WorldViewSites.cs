using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>Dig sites: each is its own thing, so that it can shake the snow off, settle, and turn its lights on. Drawn in the same batches as everything else.</summary>
    public sealed partial class WorldView
    {
        internal sealed class Place
        {
            public Site Site; public Kind Kind; public GameObject Go; public Transform T; public Vector3 Home; public bool Street, Building, Open, Done, Glow; /// <summary>Seconds since it was dug out, or below zero for not yet.</summary>
            public float Since = -1, Shed, Lit, Phase, R; public int[] Lamps; public Vector3[] Smoke; public float PackWas = -1; public Transform[] Hands; public int[] Fires; public V2 Away;
        }
        Place[] places = Array.Empty<Place>(); readonly List<Place> stirring = new();

        static bool IsBuilding(SiteKind k) => k is SiteKind.House or SiteKind.Shop or SiteKind.Pub or SiteKind.Church or SiteKind.School or SiteKind.Depot or SiteKind.Hotel or SiteKind.Hut or SiteKind.Tower or SiteKind.Cinema or SiteKind.Bandstand or SiteKind.Statue or SiteKind.Fountain or SiteKind.Spring or SiteKind.Playground or SiteKind.Machine;
        static bool HasFire(SiteKind k) => k is SiteKind.House or SiteKind.Shop or SiteKind.Pub or SiteKind.School or SiteKind.Hotel or SiteKind.Hut or SiteKind.IceHut or SiteKind.Depot;
        static bool HasRoom(SiteKind k) => HasFire(k) || k is SiteKind.Church or SiteKind.Cinema or SiteKind.Tower or SiteKind.Bandstand or SiteKind.Kiosk or SiteKind.PhoneBox or SiteKind.Train or SiteKind.Machine or SiteKind.Bus or SiteKind.Tram;

        void InitSites()
        {
            var sites = G.C.Sites ?? Array.Empty<Site>(); places = new Place[sites.Length]; var root = new GameObject("Sites").transform; root.SetParent(transform, false);
            for (int i = 0; i < sites.Length; i++)
            {
                var s = sites[i]; if (s == null) continue; var k = KindOf(string.IsNullOrEmpty(s.Model) ? "crate" : s.Model, s.Paint); float scale = s.Scale <= 0 ? 1 : s.Scale; var go = new GameObject(string.IsNullOrEmpty(s.Key) ? "site " + i : s.Key); go.transform.SetParent(root, false);
                var p = places[i] = new Place { Site = s, Kind = k, Go = go, T = go.transform, Building = IsBuilding(s.Kind), Phase = Noise.Hash(i, 3, 9), R = k.R * scale }; p.Street = s.NeedsThaw || s.Key == null || !s.Key.StartsWith("pack_"); float y = p.Street ? G.C.Ground(s.Pos.X, s.Pos.Z) : G.Floor(s.Pos.X, s.Pos.Z); if (k.B.max.y < .3f && k.B.min.y < -1) y -= k.B.min.y * scale; /* a chair off the lift: made hanging, found standing */ p.Home = new Vector3(s.Pos.X, y, s.Pos.Z); p.PackWas = G.PackLevel; p.T.localScale = Vector3.one * scale;
                p.T.SetPositionAndRotation(p.Home, Quaternion.Euler(0, s.Yaw * Mathf.Rad2Deg, 0)); if (!p.Building && p.Street && s.Kind != SiteKind.Kiosk && s.Kind != SiteKind.IceHut && s.Kind != SiteKind.PhoneBox && k.H * scale < 4.5f) p.T.rotation = Quaternion.FromToRotation(Vector3.up, Slant(s.Pos.X, s.Pos.Z, Mathf.Min(2.5f, k.B.extents.z * scale))) * p.T.rotation;
                if (HasFire(s.Kind)) p.Smoke = Chimneys(k); if (s.Key == "depot" || s.Kind == SiteKind.Depot) { p.Glow = true; p.Lit = 1; }
                if (k.Moves.Length > 0) { p.Hands = new Transform[k.Moves.Length]; for (int h = 0; h < p.Hands.Length; h++) { var o = new GameObject(k.Moves[h].Node).transform; o.SetParent(p.T, false); o.localPosition = k.Moves[h].Pivot; p.Hands[h] = o; } }
            }
        }
        /// <summary>Where the smoke comes out: the highest bits of the house, or a node called chimney or smoke.</summary>
        static Vector3[] Chimneys(Kind k)
        {
            if (k.Chimneys != null) return k.Chimneys; var l = new List<Vector3>(); if (!k.Real) return k.Chimneys = l.ToArray(); float top = -1; foreach (var p in Models.Find(k.Name).Parts) if (p.Node.Contains("smoke") || p.Node.Contains("chimney") || p.Node.Contains("stove")) { var at = Vector3.zero; int n = 0; foreach (var v in p.V) if (v.P.y > p.B.max.y - .12f) { at += v.P; n++; } l.Add(new Vector3(at.x / Mathf.Max(1, n), p.B.max.y + .1f, at.z / Mathf.Max(1, n))); } if (l.Count > 0) return k.Chimneys = l.ToArray();
            foreach (var p in Models.Find(k.Name).Parts) if (!Models.Special(p.Node)) top = Mathf.Max(top, p.B.max.y);
            var sum = new List<Vector4>(); foreach (var p in Models.Find(k.Name).Parts) { if (Models.Special(p.Node) || p.B.max.y < top - .5f) continue; foreach (var v in p.V) { if (v.P.y < top - .5f) continue; bool put = false; for (int i = 0; i < sum.Count && !put; i++) { var c = (Vector3)sum[i] / sum[i].w; if ((new Vector2(c.x, c.z) - new Vector2(v.P.x, v.P.z)).sqrMagnitude < 1.2f) { sum[i] += new Vector4(v.P.x, v.P.y, v.P.z, 1); put = true; } } if (!put && sum.Count < 24) sum.Add(new Vector4(v.P.x, v.P.y, v.P.z, 1)); } }
            if (sum.Count <= 6) for (int i = 0; i < sum.Count && l.Count < 3; i++) l.Add(new Vector3(sum[i].x / sum[i].w, top + .1f, sum[i].z / sum[i].w)); return k.Chimneys = l.ToArray();
        }

        // ---------------------------------------------------------------- what the others call
        /// <summary>The object that stands for a site. It has no renderer, but wherever it goes the picture goes too: move, turn or switch it off as you like.</summary>
        public GameObject SiteObject(int site) => site >= 0 && site < places.Length && places[site] != null ? places[site].Go : null;
        /// <summary>It is out: the snow slides off, it settles, its lights warm up, the chimney starts.</summary>
        public void Open(int site, bool instant = false)
        {
            if (site < 0 || site >= places.Length || places[site] == null) return; var p = places[site]; if (p.Open) { if (instant && p.Since >= 0) p.Since = 9; return; } p.Open = true; p.Since = instant ? 9 : 0; if (instant) { p.Shed = p.Kind.HasSnow ? 1 : 0; p.Lit = 1; Lamps(p); p.Done = true; return; }
            if (!stirring.Contains(p)) stirring.Add(p); if (p.Site.Kind == SiteKind.Animal && G.Truck) p.Away = (p.Site.Pos - G.Truck.Pos).Unit; if (p.Kind.HasSnow && p.Shed < 1) Burst("roof", p.T.TransformPoint(new Vector3(0, p.Kind.H * .75f, p.Kind.B.extents.z * .3f)), Mathf.Clamp(p.R * .2f, .4f, 2)); else Burst("bank", p.T.position + Vector3.up * .5f, Mathf.Clamp(p.R * .3f, .4f, 1.5f));
        }
        void ShakeSites(V2 at, float radius) { foreach (var p in places) { if (p == null || p.Shed != 0 || !p.Kind.HasSnow) continue; float d = (new V2(p.Home.x, p.Home.z) - at).Len; if (d > radius) continue; p.Shed = Mathf.Min(-.001f, -d / 90); if (!stirring.Contains(p)) stirring.Add(p); } }

        // ---------------------------------------------------------------- the frame
        void StepSites(float dt)
        {
            for (int i = stirring.Count - 1; i >= 0; i--)
            {
                var p = stirring[i]; bool busy = false; if (p.Since >= 0) { p.Since += dt; busy = p.Since < 5; if (p.Kind.HasSnow && p.Shed < 1) p.Shed = Mathf.Clamp01(Mathf.Max(0, p.Shed) + dt * 1.15f); p.Lit = Mathf.Clamp01((p.Since - .5f) / 2.4f); if (p.Since > .9f && p.Lamps == null) Lamps(p); }
                else if (p.Shed != 0 && p.Shed < 1) { bool was = p.Shed < 0; p.Shed = Mathf.Min(1, p.Shed + dt * (was ? 1 : 1.2f)); if (was && p.Shed >= 0) { p.Shed = Mathf.Max(.001f, p.Shed); Burst("roof", p.T.position + Vector3.up * (p.Kind.H * .75f), Mathf.Clamp(p.R * .2f, .3f, 1.6f)); } busy = p.Shed < 1; }
                if (!busy) { if (p.Open) { p.Done = true; p.Lit = 1; } stirring.RemoveAt(i); }
            }
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i]; if (p == null) continue;
                if (!p.Street && p.PackWas != G.PackLevel) { p.PackWas = G.PackLevel; var q = p.T.position; if (Mathf.Abs(q.x - p.Home.x) + Mathf.Abs(q.z - p.Home.z) < .05f) p.T.position = new Vector3(q.x, G.Floor(q.x, q.z), q.z); }
                if (p.Fires == null && (p.Glow || p.Open && (p.Since < 0 || p.Since > 1.6f)) && G.Fx && i % 8 == Time.frameCount % 8) Fires(p);
                if (p.Site.Kind == SiteKind.Animal && p.Open && p.Go.activeSelf) Leave(p, dt);
            }
        }
        /// <summary>Smoke from the chimneys, steam from the spring.</summary>
        void Fires(Place p)
        {
            if (p.Site.Kind == SiteKind.Spring || p.Smoke == null || p.Smoke.Length == 0) { p.Fires = Array.Empty<int>(); return; } p.Fires = new int[p.Smoke.Length]; for (int i = 0; i < p.Fires.Length; i++) p.Fires[i] = G.Fx.Smoke(p.T.TransformPoint(p.Smoke[i]));
        }
        /// <summary>A deer has a look at you, and then goes about its business over the hill. After that the animals belong to Life.</summary>
        void Leave(Place p, float dt)
        {
            float t = p.Since; if (t < 2.4f && !p.Done) return; float gone = (p.T.position - p.Home).magnitude; if (p.Done && t > 8 && gone < .1f || gone > 46) { p.Go.SetActive(false); return; } var d = new Vector3(p.Away.X, 0, p.Away.Z); if (d.sqrMagnitude < .1f) d = p.T.forward; var q = p.T.position + d * (Mathf.Min(5, 1.5f + gone * .5f) * dt); float hop = Mathf.Abs(Mathf.Sin(clock * 7)) * .28f; q.y = G.Top(q.x, q.z) + hop; p.T.position = q; p.T.rotation = Quaternion.Slerp(p.T.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-5 * dt)) ;
        }
        /// <summary>Real light out of its windows and lamps.</summary>
        void Lamps(Place p)
        {
            if (p.Lamps != null || !G.Look) return; var at = p.T.position; var s = p.T.localScale.x; var warm = new Color(1, .66f, .32f); if (!HasRoom(p.Site.Kind)) { p.Lamps = Array.Empty<int>(); return; } var b = p.Kind.B; var lamp = Models.Raw(p.Kind.Name, "lamp");
            var front = lamp != null ? p.T.TransformPoint(lamp.B.center) : p.T.TransformPoint(new Vector3(0, Mathf.Min(2.3f, b.max.y * .7f), b.max.z + .7f)); float range = Mathf.Clamp(p.R * 1.5f, 6, 16); if (p.R > 7 && p.Building) { var side = p.T.TransformPoint(new Vector3(b.extents.x * .6f, 2.4f, b.max.z + .8f)); p.Lamps = new[] { G.Look.Lamp(front, range, warm), G.Look.Lamp(side, range * .8f, warm * .8f) }; } else p.Lamps = new[] { G.Look.Lamp(front, range, warm) };
        }
        void GatherSites()
        {
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i]; if (p == null || !p.Go.activeSelf) continue; var k = p.Kind; var at = p.T.position; float d = (at - eye).magnitude, scale = p.T.localScale.x, far = Mathf.Min(view, Mathf.Max(110, p.R * 130)); if (d > far || !Seen(at + Vector3.up * (k.B.center.y * scale), p.R + (d < shadowFar ? 9 : 1))) continue;
                float top = at.y + k.H * scale; if (p.Site.Region == Region.City && G.PackLevel > .02f && top < G.Floor(at.x, at.z) - .1f) continue; if (!p.Open && p.R < 4 && top < Mathf.Min(G.Top(at.x, at.z), Mathf.Min(G.Top(at.x + p.R * .7f, at.z), G.Top(at.x - p.R * .7f, at.z))) - .5f) continue; // buried deeper than anybody can see
                Things++; float th = ThawAt(at, (int)p.Site.Region); var m = p.T.localToWorldMatrix; float t = p.Since, melt = p.Open ? t > 6 ? 1 : Mathf.Clamp01((t - .4f) / 4) : -1; if (th >= 1) melt = 1;
                if (t >= 0 && t < 1.6f) { float a = p.Building ? .018f : .13f, q = a * Mathf.Exp(-4.2f * t) * Mathf.Sin(t * 15); m *= Matrix4x4.Scale(new Vector3(1 - q * .6f, 1 + q, 1 - q * .6f)); } float grow = Mathf.Clamp01((far - d) / (far * .1f)); if (grow < 1) Size(ref m, grow * grow * (3 - 2 * grow));
                // lights stutter as they come on; the shader lights each window at its own moment
                float lit = p.Glow ? 1 : p.Lit; if (lit > 0 && lit < 1) lit *= .82f + .18f * Mathf.Sin(t * 31) * (1 - lit); var s = new Vector4(lit, melt > 0 && melt < 1 && th <= 0 ? melt * .97f : melt >= 1 ? 1 : -1, p.Phase, 0); var snow = new Vector4(lit, -1, p.Phase, 0); int lod = d < Mathf.Clamp(p.R * 17, 50, 150) * nearK * k.NearTo ? 0 : 1; bool lying = k.HasSnow && th < 1 && p.Shed <= 0;
                if (lod > 0) { Add(k.Runs[3 + (lying ? 0 : th > .7f && k.HasLeaf ? 1 : 2)], m, s); continue; }
                float door = !p.Glow && p.Open && t > 1.1f ? Mathf.SmoothStep(0, 1, (t - 1.1f) * .8f) * (p.Building ? .5f : .25f) : 0; int coat = lying && !p.Open ? 0 : 2; if (k.Moves.Length == 0) { if (d > 45 && k.Shade[coat] != null) { Add(k.Plain[coat], m, s); if (d < shadowFar) Add(k.Shade[coat], m, s); } else Add(k.Runs[coat], m, s); } else { Add(k.Rest, m, s); DrawMoves(k, m, s, p.Phase, door, p.Hands); if (lying) Add(k.Snow, m, snow); }
                if (k.HasSnow && p.Shed > 0 && p.Shed < 1) Add(k.Snow, m * Slide(k, p.Shed), snow); else if (lying && p.Open && k.Moves.Length == 0) Add(k.Snow, m, snow); if (th > 0 && k.Leaf != null) Add(k.Leaf, th >= 1 ? m : m * Sprout(k, th), s);
            }
        }
    }
}
