using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>The parts of the scenery that move by themselves: weather vanes, signs, washing, clocks, dishes, doors. A model says what moves by the names of its nodes.</summary>
    public sealed partial class WorldView
    {
        internal enum Way { None, Vane, Cups, Mill, Dish, Swing, Cloth, Hour, Minute, Second, Door, Bell, Flame, Bob, Held }
        internal sealed class Moving { public Way Way; public Run Run; public Vector3 Pivot, Axis; public float Side = 1; public string Node; }
        float hour, minute, second, windYaw, gust, cupTurn, millTurn, dishTurn; readonly Vector4 white = Vector4.one;

        static Way WayOf(string n)
        {
            if (n == "snow" || n == "leaf" || n == "root" || n == "body" || n == "lamp" || n == "window") return Way.None;
            if (n.Contains("hour")) return Way.Hour; if (n.Contains("minute")) return Way.Minute; if (n.Contains("second")) return Way.Second;
            if (n.Contains("vane") || n == "arrow" || n.Contains("cockerel")) return Way.Vane; if (n.Contains("cups") || n == "spin" || n.Contains("rotor")) return Way.Cups; if (n.Contains("blades") || n.Contains("sails") || n.Contains("fan") || n.Contains("prop")) return Way.Mill;
            if (n.Contains("dish") || n.Contains("radar") || n == "dome") return Way.Dish; if (n.Contains("door")) return Way.Door; if (n == "bell" || n.StartsWith("bell_")) return Way.Bell; if (n.Contains("flame")) return Way.Flame;
            if (n.Contains("washing") || n.Contains("cloth") || n.Contains("flag") || n.Contains("banner") || n.Contains("awning") || n.Contains("shirt") || n.Contains("sheet") || n.Contains("bunting")) return Way.Cloth; if (n.Contains("sign") || n.Contains("swing") || n.Contains("lantern") || n.Contains("basket") || n.Contains("chair")) return Way.Swing; if (n.Contains("buoy") || n.Contains("float")) return Way.Bob;
            return Way.None;
        }
        /// <summary>Parts that only move when somebody else says so (the forecasting machine, the depot door): Acts and DepotView turn them by their transforms.</summary>
        static bool IsHeld(string model, string n) => (model.StartsWith("station_main") || model.StartsWith("machine") || model.StartsWith("depot")) && (n.Contains("dial") || n.Contains("needle") || n.Contains("gauge") || n.Contains("lever") || n.Contains("drum") || n.Contains("reel") || n.Contains("gear") || n.Contains("wheel") || n.Contains("door") || n.Contains("hand") && !n.Contains("hour") && !n.Contains("minute"));
        static Way WayIn(string model, string n) => IsHeld(model, n) ? Way.Held : WayOf(n);
        void FindMoves(Kind k)
        {
            List<Moving> l = null; bool still = false;
            foreach (var n in Models.Nodes(k.Name))
            {
                var w = WayIn(k.Name, n); if (w == Way.None || Models.Special(n)) { still |= !Models.Special(n); continue; } var p = Models.Raw(k.Name, n); if (p == null) continue; var b = p.B; bool wide = b.size.x >= b.size.z; foreach (var q in Models.Find(k.Name).Parts) if (q.Node == n) b.Encapsulate(q.B);
                var m = new Moving { Way = w, Node = n, Run = Make(Models.Get(k.Name, n, k.Paint), true), Pivot = b.center, Axis = Vector3.up };
                switch (w)
                {
                    case Way.Vane: case Way.Cups: case Way.Dish: { var c = b.center; if (c.x * c.x + c.z * c.z < .7f * .7f || b.min.x < .02f && b.max.x > -.02f && b.min.z < .02f && b.max.z > -.02f) m.Pivot = new Vector3(0, c.y, 0); break; }
                    case Way.Mill: m.Axis = wide ? Vector3.forward : Vector3.right; break;
                    case Way.Swing: case Way.Cloth: case Way.Bell: m.Pivot = new Vector3(b.center.x, b.max.y, b.center.z); m.Axis = wide ? Vector3.right : Vector3.forward; break;
                    case Way.Hour: case Way.Minute: case Way.Second: m.Axis = wide || b.size.z < b.size.x * 1.01f ? Vector3.forward : Vector3.right; if (b.size.z > b.size.x * 1.2f && b.size.z > .04f && b.size.x < .12f) { m.Axis = Vector3.right; m.Side = b.center.x < 0 ? -1 : 1; } else { m.Axis = Vector3.forward; m.Side = b.center.z < 0 ? -1 : 1; } m.Pivot = new Vector3(b.center.x, b.size.y > 3 * Mathf.Min(b.size.x, 9) ? b.min.y + b.size.y * .12f : b.center.y, b.center.z); break;
                    case Way.Door: { bool front = b.size.x >= b.size.z; m.Pivot = front ? new Vector3(b.min.x, b.center.y, b.center.z) : new Vector3(b.center.x, b.center.y, b.min.z); m.Side = front ? b.center.z >= 0 ? 1 : -1 : b.center.x >= 0 ? -1 : 1; break; }
                    case Way.Flame: m.Pivot = new Vector3(b.center.x, b.min.y, b.center.z); break;
                }
                (l ??= new()).Add(m);
            }
            if (l == null) return; k.Moves = l.ToArray(); if (!still) return; // the rest of it in one mesh
            var rest = new Models.Batch(); foreach (var p in Models.Find(k.Name).Parts) if (!Models.Special(p.Node) && WayIn(k.Name, p.Node) == Way.None) rest.Add(p, Matrix4x4.identity, k.Paint); k.Rest = Make(rest.Build(k.Name + "-moving"), true);
        }
        void StepMotion(float dt)
        {
            var now = DateTime.Now; second = now.Second + now.Millisecond * .001f; minute = now.Minute + second / 60; hour = now.Hour % 12 + minute / 60; var w = Shader.GetGlobalVector(WindId); float speed = new Vector2(w.x, w.z).magnitude; gust = Mathf.Clamp01(w.w); if (speed > .01f) windYaw = Mathf.LerpAngle(windYaw, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * .8f));
            cupTurn = Mathf.Repeat(cupTurn + dt * (90 + speed * 60 + gust * 240), 360); millTurn = Mathf.Repeat(millTurn + dt * (30 + speed * 14 + gust * 50), 360); dishTurn = Mathf.Repeat(dishTurn + dt * 14, 360);
        }
        /// <summary>The moving nodes of a thing that stands at m. Open: how far its doors are, 0..1.</summary>
        void DrawMoves(Kind k, in Matrix4x4 m, in Vector4 s, float phase, float open, Transform[] hands = null)
        {
            for (int i = 0; i < k.Moves.Length; i++)
            {
                var v = k.Moves[i]; if (v.Run == null) continue; float t = clock + phase * 40, calm = G.Set.ReducedMotion ? .3f : 1; Quaternion q; var size = Vector3.one;
                switch (v.Way)
                {
                    case Way.Vane: { float world = Mathf.Atan2(m.m02, m.m22) * Mathf.Rad2Deg; q = Quaternion.Euler(0, windYaw - world + calm * (Mathf.Sin(t * .7f) * 9 + Mathf.Sin(t * 2.3f) * 5 * (.3f + gust)), 0); break; }
                    case Way.Cups: q = Quaternion.Euler(0, cupTurn + phase * 360, 0); break;
                    case Way.Mill: q = Quaternion.AngleAxis(millTurn + phase * 360, v.Axis); break;
                    case Way.Dish: q = Quaternion.Euler(0, dishTurn + phase * 360, 0); break;
                    case Way.Swing: q = Quaternion.AngleAxis(calm * (Mathf.Sin(t * 1.9f) * (2 + 7 * gust) + Mathf.Sin(t * .53f) * 2), v.Axis); break;
                    case Way.Cloth: q = Quaternion.AngleAxis(calm * (Mathf.Sin(t * 2.4f) * (5 + 14 * gust) + Mathf.Sin(t * 1.1f) * 5 + 6 * gust), v.Axis); break;
                    case Way.Hour: q = Quaternion.AngleAxis(hour * 30 * v.Side, v.Axis); break;
                    case Way.Minute: q = Quaternion.AngleAxis(Mathf.Floor(minute) * 6 * v.Side, v.Axis); break;
                    case Way.Second: q = Quaternion.AngleAxis(Mathf.Floor(second) * 6 * v.Side, v.Axis); break;
                    case Way.Door: q = Quaternion.Euler(0, 62 * open * v.Side, 0); break;
                    case Way.Bell: q = Quaternion.AngleAxis(open > 0 ? Mathf.Sin(t * 2.6f) * 24 * open : 0, v.Axis); break;
                    case Way.Flame: q = Quaternion.identity; size = new Vector3(1 + .12f * Mathf.Sin(t * 13), 1 + .18f * Mathf.Sin(t * 17 + 1), 1 + .12f * Mathf.Sin(t * 11 + 2)); break;
                    case Way.Held: q = Quaternion.identity; break;
                    default: q = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4 * calm, 0, Mathf.Cos(t) * 4 * calm); break;
                }
                var at = v.Pivot; if (hands != null && hands[i]) { var h = hands[i]; at = h.localPosition; q = h.localRotation * q; size = Vector3.Scale(size, h.localScale); if (!h.gameObject.activeSelf) continue; } Add(v.Run, m * (Matrix4x4.TRS(at, q, size) * Matrix4x4.Translate(-v.Pivot)), s);
            }
        }
    }
}
