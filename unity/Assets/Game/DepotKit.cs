using System;
using System.Collections.Generic;
using UnityEngine;

namespace TenFoot
{
    /// <summary>Joinery for the depot: boards, benches and lamps, the painted shadows of tools on the wall, and the small parts that have no model of their own because they never leave the depot in one piece.</summary>
    public static class DepotKit
    {
        public struct Mat { public uint C, U; public Mat(uint rgb, int layer, float strength = .5f, float smooth = .3f, float metal = 0, float glow = 0) { C = Models.Col(rgb, glow); U = Models.Surf(layer, strength, smooth, metal); } }
        public static readonly Mat Wood = new(0x7A5636, 6, .8f, .25f), Pale = new(0xB58E5E, 6, .8f, .25f), Dark = new(0x4A3424, 6, .8f, .3f), Peg = new(0x3E5A50, 7, .7f, .3f), Cream = new(0xE9DDBE, 7, .5f, .3f), Steel = new(0x9AA2A8, 11, .6f, .6f, .85f), Iron = new(0x2F3438, 11, .6f, .42f, .5f),
            Brass = new(0xD0A64C, 16, .2f, .8f, 1), Copper = new(0xB06A3C, 11, .5f, .6f, .9f), Amber = new(0xE8871E, 7, .6f, .7f), Red = new(0xB8281C, 7, .6f, .65f), Blue = new(0x2F5C86, 7, .6f, .6f), Green = new(0x2E5B46, 7, .6f, .6f), White = new(0xE9E6DC, 7, .4f, .5f), Black = new(0x1C1D20, 7, .5f, .5f), Rubber = new(0x1B1C1E, 11, .3f, .2f),
            Paper = new(0xF2EBD8, 16, .2f, .15f), Canvas = new(0x9A8E70, 12, .8f, .1f), Tartan = new(0xB23A30, 12, .8f, .08f), Mustard = new(0xCF9A32, 12, .8f, .08f), Crust = new(0xC98B45, 8, .8f, .25f), Bulb = new(0xFFD79A, 16, 0, .5f, 0, 1), Ember = new(0xFF6A1C, 16, 0, .2f, 0, .8f), Pink = new(0xB8325E, 7, .4f, .6f), Grass = new(0x7F9A54, 8, .6f, .1f), Water = new(0x8FB9CC, 7, .3f, .7f), Snow = new(0xEEF3FA, 0, .4f, .3f);

        public sealed class Pen
        {
            public readonly Models.Batch B = new();
            public Pen Box(Mat m, float x, float y, float z, float w, float h, float d, float bevel = .012f, Quaternion? turn = null) { B.Box(new Vector3(x, y, z), new Vector3(w, h, d) * .5f, bevel, m.C, m.U, turn); return this; }
            public Pen Rod(Mat m, Vector3 a, Vector3 b, float r, float r1 = -1, int sides = 14) { B.Rod(a, b, r, r1 < 0 ? r : r1, sides, m.C, m.U); return this; }
            /// <summary>Turned on a lathe round an axis: pairs of radius and height, from the bottom up.</summary>
            public Pen Lathe(Mat m, Vector3 at, Quaternion turn, int sides, params float[] rh)
            {
                int n = rh.Length / 2; for (int k = 0; k + 1 < n; k++)
                {
                    float r0 = rh[k * 2], h0 = rh[k * 2 + 1], r1 = rh[k * 2 + 2], h1 = rh[k * 2 + 3]; var sl = new Vector2(h1 - h0, r0 - r1).normalized; if (sl.sqrMagnitude < .5f) continue; int s0 = B.VCount;
                    for (int i = 0; i <= sides; i++) { float q = i * Mathf.PI * 2 / sides, c = Mathf.Cos(q), s = Mathf.Sin(q); uint nn = Models.Pack((turn * new Vector3(c * sl.x, sl.y, s * sl.x)).normalized); B.Point(new Models.Vert { P = at + turn * new Vector3(c * r0, h0, s * r0), N = nn, C = m.C, U = m.U }); B.Point(new Models.Vert { P = at + turn * new Vector3(c * r1, h1, s * r1), N = nn, C = m.C, U = m.U }); }
                    for (int i = 0; i < sides; i++) { int p = s0 + i * 2; B.Quad(p, p + 1, p + 3, p + 2); }
                }
                return this;
            }
            /// <summary>A cog, its axle along the turn's Y.</summary>
            public Pen Cog(Mat m, Vector3 at, Quaternion turn, float r, float thick, int teeth)
            {
                Lathe(m, at, turn, 28, r * .2f, -thick * .5f, r * .8f, -thick * .5f, r * .86f, -thick * .42f, r * .86f, thick * .42f, r * .8f, thick * .5f, r * .2f, thick * .5f); Lathe(m, at, turn, 18, r * .3f, -thick * .8f, r * .34f, -thick * .74f, r * .34f, thick * .74f, r * .3f, thick * .8f, 0, thick * .8f);
                for (int i = 0; i < teeth; i++) { var q = turn * Quaternion.Euler(0, i * 360f / teeth, 0); B.Box(at + q * new Vector3(0, 0, r * .92f), new Vector3(r * Mathf.PI / teeth * .52f, thick * .46f, r * .1f), r * .02f, m.C, m.U, q); } return this;
            }
            public Pen Put(string model, Vector3 at, float yaw = 0, float scale = 1, float pitch = 0) { if (Models.Has(model)) { var x = Matrix4x4.TRS(at, Quaternion.Euler(pitch, yaw, 0), Vector3.one * scale); foreach (var p in Models.Find(model).Parts) if (!Models.Special(p.Node)) B.Add(p, x); } return this; }
            public Mesh Done(string name) => B.Build(name);
        }
        static readonly Quaternion X90 = Quaternion.Euler(90, 0, 0), Z90 = Quaternion.Euler(0, 0, 90);

        /// <summary>The parts that are nobody's model. Origin wherever it suits them: whoever hangs them up centres them.</summary>
        public static Mesh Part(string id)
        {
            var p = new Pen(); switch (id)
            {
                case "edge": // a long carbide edge with its bolts, and one spare tooth
                    p.Box(Steel, 0, 0, 0, 1.5f, .2f, .035f, .012f); p.Box(Iron, 0, -.115f, .004f, 1.5f, .05f, .03f, .012f); for (int i = 0; i < 9; i++) { float x = -.66f + i * .165f; p.Lathe(Brass, new Vector3(x, .03f, .016f), X90, 6, 0, 0, .026f, 0, .024f, .02f, 0, .02f); } for (int i = 0; i < 10; i++) p.Box(Steel, -.675f + i * .15f, -.15f, .006f, .13f, .05f, .024f, .01f); break;
                case "mouldboard": // the curl of a blade, in amber
                    for (int i = 0; i < 9; i++) { float a = -.5f + i * .15f; p.Box(i == 8 ? Black : Amber, 0, Mathf.Sin(a) * .5f, .42f - Mathf.Cos(a) * .5f, 1.5f, .082f, .03f, .008f, Quaternion.Euler(-a * Mathf.Rad2Deg, 0, 0)); } for (int i = 0; i < 4; i++) p.Box(Iron, -.6f + i * .4f, .1f, -.14f, .04f, .56f, .1f, .012f); break;
                case "carbide": // an ice shoe: a ski with opinions
                    p.Box(Steel, 0, 0, 0, 1.2f, .035f, .24f, .012f); p.Box(Steel, .66f, .06f, 0, .22f, .03f, .24f, .012f, Quaternion.Euler(0, 0, 32)); p.Box(Blue, -.02f, .07f, 0, .66f, .11f, .14f, .02f); p.Rod(Steel, new Vector3(0, .1f, 0), new Vector3(0, .42f, 0), .035f); p.Lathe(Amber, new Vector3(0, .3f, 0), Quaternion.identity, 18, .05f, 0, .075f, .02f, .075f, .16f, .05f, .18f); for (int i = 0; i < 6; i++) p.Lathe(Brass, new Vector3(-.28f + i * .11f, .12f, .04f), Quaternion.identity, 6, 0, 0, .018f, 0, .018f, .014f, 0, .014f); break;
                case "flame_long": // two bottles and a nozzle
                    for (int s = -1; s < 2; s += 2) { p.Lathe(s < 0 ? Red : Amber, new Vector3(s * .19f, 0, 0), Quaternion.identity, 24, .12f, 0, .16f, .03f, .165f, .08f, .165f, .56f, .13f, .66f, .06f, .72f, .05f, .8f); p.Lathe(Brass, new Vector3(s * .19f, .78f, 0), Quaternion.identity, 12, .035f, 0, .045f, .02f, .045f, .07f, .02f, .09f); } p.Rod(Copper, new Vector3(-.19f, .84f, 0), new Vector3(.19f, .84f, 0), .014f); p.Rod(Copper, new Vector3(.19f, .84f, 0), new Vector3(.5f, .6f, .05f), .014f); p.Lathe(Steel, new Vector3(.5f, .6f, .05f), Quaternion.Euler(0, 0, 215), 16, .02f, 0, .03f, .05f, .07f, .16f, .075f, .2f, .06f, .2f, .02f, .06f); p.Box(Iron, 0, .3f, .02f, .74f, .05f, .36f, .012f); break;
                case "beet": // beetroot in a crate, and the juice of it
                    p.Box(Wood, 0, .02f, 0, .8f, .035f, .5f, .01f); for (int i = 0; i < 3; i++) for (int s = -1; s < 2; s += 2) { p.Box(Pale, 0, .08f + i * .1f, s * .25f, .84f, .08f, .02f, .008f); p.Box(Pale, s * .41f, .08f + i * .1f, 0, .02f, .08f, .5f, .008f); } for (int i = 0; i < 8; i++) { var c = new Vector3(-.28f + i % 4 * .19f, .27f + (i % 3) * .02f, i < 4 ? -.12f : .1f); p.Lathe(Pink, c, Quaternion.Euler(i * 23 % 30 - 15, i * 60, i * 37 % 40 - 20), 14, .008f, -.13f, .02f, -.1f, .07f, -.05f, .092f, .0f, .075f, .055f, .03f, .08f, .015f, .09f); p.Rod(Grass, c + Vector3.up * .07f, c + new Vector3(.03f, .24f, .02f), .012f, .004f, 6); p.Rod(Grass, c + Vector3.up * .07f, c + new Vector3(-.05f, .2f, -.01f), .012f, .004f, 6); } break;
                case "brine_wide": // a spray bar with more nozzles than it needs
                    p.Rod(Steel, new Vector3(-.7f, 0, 0), new Vector3(.7f, 0, 0), .035f); p.Lathe(Brass, new Vector3(-.72f, 0, 0), Z90, 12, 0, -.03f, .045f, -.03f, .045f, .03f, 0, .03f); p.Lathe(Brass, new Vector3(.72f, 0, 0), Z90, 12, 0, -.03f, .045f, -.03f, .045f, .03f, 0, .03f); for (int i = 0; i < 9; i++) p.Lathe(i % 2 == 0 ? Brass : Copper, new Vector3(-.6f + i * .15f, -.03f, 0), Quaternion.Euler(180, 0, 0), 12, .022f, 0, .028f, .02f, .028f, .06f, .05f, .12f, .04f, .12f, .01f, .06f); p.Rod(Black, new Vector3(0, .03f, 0), new Vector3(.05f, .3f, -.02f), .028f, .028f); p.Lathe(Blue, new Vector3(.05f, .3f, -.02f), Quaternion.identity, 16, .03f, 0, .09f, .02f, .1f, .06f, .09f, .1f, 0, .12f); break;
                case "engine": // the bit that coughs: a block, four pots and a fan
                    p.Box(Green, 0, .25f, 0, .72f, .36f, .36f, .03f); p.Box(Iron, 0, .045f, 0, .6f, .09f, .3f, .02f); for (int i = 0; i < 4; i++) { float x = -.27f + i * .18f; p.Box(Steel, x, .48f, 0, .14f, .1f, .26f, .02f); p.Lathe(Brass, new Vector3(x, .53f, .03f), Quaternion.identity, 10, .024f, 0, .024f, .025f, .016f, .03f, 0, .03f); p.Lathe(Pale, new Vector3(x, .555f, .03f), Quaternion.identity, 10, .016f, 0, .017f, .045f, .010f, .05f, 0, .05f); p.Lathe(Black, new Vector3(x, .603f, .03f), Quaternion.identity, 10, .013f, 0, .014f, .02f, 0, .026f); p.Rod(Copper, new Vector3(x, .34f, .18f), new Vector3(x, .2f, .27f), .032f, .032f, 10); } p.Rod(Copper, new Vector3(-.34f, .19f, .28f), new Vector3(.42f, .19f, .28f), .045f); p.Lathe(Black, new Vector3(.38f, .3f, 0), Quaternion.Euler(0, 0, -90), 20, .03f, 0, .09f, .01f, .1f, .03f, .09f, .05f, .02f, .06f); for (int i = 0; i < 5; i++) { var q = Quaternion.Euler(i * 72, 0, 0); p.Box(Red, .47f, .3f, 0, .012f, .2f, .075f, .006f, q); } for (int i = 0; i < 5; i++) { var q = Quaternion.Euler(i * 72, 0, 0); var c = new Vector3(.47f, .3f, 0) + q * new Vector3(0, .12f, 0); p.Box(Red, c.x, c.y, c.z, .014f, .16f, .085f, .006f, q * Quaternion.Euler(0, 28, 0)); } break;
                case "gearbox": // third, and its friends
                    p.Cog(Steel, new Vector3(-.16f, .3f, 0), X90, .27f, .09f, 22); p.Cog(Brass, new Vector3(.2f, .19f, .02f), X90, .17f, .08f, 14); p.Cog(Iron, new Vector3(.18f, .47f, -.02f), X90, .13f, .07f, 11); p.Rod(Steel, new Vector3(-.16f, .3f, -.16f), new Vector3(-.16f, .3f, .16f), .035f); p.Rod(Steel, new Vector3(.2f, .19f, -.16f), new Vector3(.2f, .19f, .14f), .028f); p.Rod(Steel, new Vector3(.18f, .47f, -.14f), new Vector3(.18f, .47f, .14f), .024f); p.Rod(Steel, new Vector3(.36f, .06f, .02f), new Vector3(.5f, .58f, .02f), .014f); p.Lathe(Black, new Vector3(.5f, .57f, .02f), Quaternion.identity, 16, 0, 0, .035f, .01f, .05f, .045f, .035f, .085f, 0, .095f); break;
                case "boost_long": // a spring the size of a dog
                    { Vector3 At(float t) => new(Mathf.Cos(t * 40) * .15f, .06f + t * .7f, Mathf.Sin(t * 40) * .15f); for (int i = 0; i < 72; i++) p.B.Rod(At(i / 72f), At((i + 1) / 72f), .024f, .024f, 7, Red.C, Red.U, i == 0 || i == 71); p.Lathe(Iron, Vector3.zero, Quaternion.identity, 24, 0, 0, .2f, 0, .21f, .02f, .2f, .06f, 0, .06f); p.Lathe(Iron, new Vector3(0, .76f, 0), Quaternion.identity, 24, 0, 0, .2f, 0, .21f, .02f, .2f, .06f, .05f, .07f, .05f, .16f, 0, .16f); p.Rod(Steel, new Vector3(0, .05f, 0), new Vector3(0, .8f, 0), .045f); break; }
                case "cat": p.Lathe(Tartan, Vector3.zero, Quaternion.identity, 26, 0, 0, .27f, 0, .32f, .04f, .33f, .1f, .29f, .15f, .24f, .12f, .2f, .06f, 0, .05f); p.Lathe(Mustard, new Vector3(0, .045f, 0), Quaternion.identity, 20, .22f, 0, .16f, .035f, 0, .045f); p.Put("cat", new Vector3(0, .07f, -.03f), 20, .95f); break;
                case "driver_fast": // a pie, with steam holes
                    p.Lathe(Steel, Vector3.zero, Quaternion.identity, 28, 0, 0, .2f, 0, .27f, .1f, .3f, .105f, .3f, .115f, .26f, .115f); p.Lathe(Crust, new Vector3(0, .1f, 0), Quaternion.identity, 28, .265f, 0, .285f, .012f, .27f, .035f, .2f, .062f, .1f, .08f, 0, .085f); for (int i = 0; i < 22; i++) { float a = i * Mathf.PI * 2 / 22; p.Lathe(Crust, new Vector3(Mathf.Cos(a) * .268f, .11f, Mathf.Sin(a) * .268f), Quaternion.identity, 7, .03f, 0, .034f, .012f, .02f, .03f, 0, .032f); } for (int i = 0; i < 3; i++) p.Box(Dark, -.05f + i * .05f, .184f, 0, .014f, .008f, .1f, .003f, Quaternion.Euler(0, 20, 0)); p.Rod(Steel, new Vector3(.36f, .02f, -.2f), new Vector3(.36f, .02f, .12f), .011f); for (int i = -1; i < 2; i++) p.Rod(Steel, new Vector3(.36f + i * .02f, .02f, .12f), new Vector3(.36f + i * .02f, .025f, .22f), .005f, .004f, 6); break;
                case "dispatch": // a cork board with the county on it
                    p.Box(Dark, 0, .4f, 0, 1.16f, .8f, .04f, .012f); p.Box(Crust, 0, .4f, .012f, 1.06f, .7f, .03f, .004f); p.Box(Paper, -.08f, .42f, .03f, .7f, .52f, .006f, .002f, Quaternion.Euler(0, 0, -2)); p.Box(Paper, .4f, .55f, .03f, .18f, .22f, .006f, .002f, Quaternion.Euler(0, 0, 5)); p.Box(Mustard, .41f, .25f, .03f, .17f, .17f, .006f, .002f, Quaternion.Euler(0, 0, -7));
                    { Vector3 last = default; for (int i = 0; i < 7; i++) { var c = new Vector3(-.36f + i * .1f, .28f + Mathf.Sin(i * 1.7f) * .09f + i * .04f, .034f); if (i > 0) p.Rod(Tartan, last + Vector3.forward * .03f, c + Vector3.forward * .03f, .004f, .004f, 5); p.Rod(Steel, c, c + Vector3.forward * .03f, .004f, .004f, 5); p.Lathe(i % 3 == 0 ? Red : i % 3 == 1 ? Blue : Amber, c + Vector3.forward * .03f, X90, 10, 0, 0, .014f, .003f, .02f, .014f, .014f, .026f, 0, .03f); last = c; } } break;
                case "roadfund": // the biscuit tin where the council keeps it
                    p.Lathe(Green, Vector3.zero, Quaternion.identity, 30, 0, 0, .2f, 0, .21f, .015f, .21f, .22f); p.Lathe(Brass, new Vector3(0, .22f, 0), Quaternion.identity, 30, .21f, -.004f, .222f, 0, .222f, .045f, .2f, .06f, .05f, .062f); p.Lathe(Cream, new Vector3(0, .07f, 0), Quaternion.identity, 30, .2115f, 0, .2125f, .001f, .2125f, .1f, .2115f, .101f); p.Box(Black, 0, .286f, 0, .12f, .006f, .02f, .002f); for (int i = 0; i < 6; i++) { float a = i * 1.7f; p.Lathe(i % 2 == 0 ? Brass : Steel, new Vector3(.3f + Mathf.Cos(a) * .06f, i * .012f, .08f + Mathf.Sin(a) * .05f), Quaternion.Euler(i * 3, 0, 4), 18, 0, 0, .05f, 0, .053f, .004f, .05f, .012f, 0, .012f); } break;
                case "market": // a set of scales with some snow on it
                    p.Lathe(Iron, Vector3.zero, Quaternion.identity, 24, 0, 0, .2f, 0, .2f, .03f, .1f, .06f, .04f, .09f, .025f, .16f, .022f, .5f, .03f, .52f, 0, .56f); p.Rod(Brass, new Vector3(-.34f, .5f, 0), new Vector3(.34f, .44f, 0), .014f); foreach (float s in new[] { -1f, 1f }) { var top = new Vector3(s * .34f, s < 0 ? .5f : .44f, 0); var c = top - Vector3.up * .28f; for (int i = 0; i < 3; i++) { float a = i * 2.094f; p.Rod(Steel, top, c + new Vector3(Mathf.Cos(a) * .15f, .02f, Mathf.Sin(a) * .15f), .003f, .003f, 4); } p.Lathe(Brass, c, Quaternion.identity, 22, 0, -.03f, .08f, -.025f, .15f, .01f, .165f, .025f, .15f, .02f, .07f, -.012f, 0, -.015f); if (s > 0) p.Lathe(Snow, c, Quaternion.identity, 18, .13f, .01f, .13f, .03f, .1f, .09f, .05f, .14f, 0, .15f); else for (int i = 0; i < 4; i++) p.Lathe(Brass, c + new Vector3((i % 2) * .06f - .03f, -.005f + i / 2 * .014f, (i / 2) * .03f - .01f), Quaternion.identity, 14, 0, 0, .035f, 0, .036f, .005f, .035f, .012f, 0, .012f); } break;
                default: // a tin of something, clearly labelled in a hand nobody can read
                    p.Lathe(Blue, Vector3.zero, Quaternion.identity, 26, 0, 0, .15f, 0, .16f, .012f, .155f, .03f, .155f, .32f, .16f, .34f, .15f, .35f, .14f, .335f, 0, .335f); p.Lathe(Cream, new Vector3(0, .09f, 0), Quaternion.identity, 26, .1555f, 0, .157f, .001f, .157f, .15f, .1555f, .151f); break;
            }
            return p.Done("part " + id);
        }

        /// <summary>A tool board on two posts: planks, a frame, a gutter for bolts and a lamp rail. Origin on the floor in the middle, looking along +Z.</summary>
        public static Mesh Board(float w, float h, float foot)
        {
            var p = new Pen(); float y = foot + h * .5f; int n = Mathf.Max(3, Mathf.RoundToInt(h / .26f)); float ph = h / n; for (int i = 0; i < n; i++) p.Box(Peg, 0, foot + ph * (i + .5f), -.03f, w, ph - .008f, .035f, .008f);
            for (int s = -1; s < 2; s += 2) { p.Box(Wood, s * (w * .5f + .035f), (foot + h + .16f) * .5f, -.02f, .08f, foot + h + .16f, .1f, .014f); p.Box(Wood, s * (w * .5f + .035f), .04f, 0, .1f, .08f, .8f, .016f); p.Box(Iron, s * (w * .5f + .035f), .3f, -.13f, .03f, .62f, .03f, .008f, Quaternion.Euler(-32, 0, 0)); p.Box(Iron, s * (w * .5f + .035f), foot + h + .1f, .035f, .1f, .05f, .02f, .006f); }
            p.Box(Pale, 0, foot + h + .05f, -.02f, w + .16f, .09f, .09f, .014f); p.Box(Pale, 0, foot - .045f, .03f, w + .16f, .07f, .2f, .014f); p.Box(Wood, 0, foot + .0f, .125f, w + .1f, .06f, .018f, .006f);
            for (float x = -w * .5f + .12f; x < w * .5f; x += .24f) for (float yy = foot + .13f; yy < foot + h; yy += .26f) p.B.Rod(new Vector3(x, yy, -.02f), new Vector3(x, yy, -.0105f), .009f, .009f, 6, Black.C, Black.U, true);
            for (int i = 0; i < 7; i++) p.Lathe(i % 3 == 0 ? Brass : Steel, new Vector3(-w * .42f + i * w * .13f + (i * 37 % 10) * .01f, foot - .005f, .06f), Quaternion.Euler(i * 40 % 90, i * 70, 0), 6, 0, 0, .02f, 0, .02f, .016f, 0, .016f); return p.Done("board");
        }
        /// <summary>An enamel lamp on a bent arm. The bulb is at (0, 0, .55) below the shade.</summary>
        public static Mesh Lamp(bool hanging)
        {
            var p = new Pen(); var t = Quaternion.Euler(hanging ? 0 : 14, 0, 0); var c = hanging ? Vector3.zero : new Vector3(0, .32f, .52f); if (hanging) p.Rod(Black, new Vector3(0, .2f, 0), new Vector3(0, 3, 0), .008f, .008f, 6); else { p.Rod(Iron, Vector3.zero, new Vector3(0, .34f, .06f), .014f); p.Rod(Iron, new Vector3(0, .34f, .06f), new Vector3(0, .5f, .3f), .014f); p.Rod(Iron, new Vector3(0, .5f, .3f), new Vector3(0, .46f, .5f), .014f); }
            p.Lathe(Green, c, t, 28, .25f, -.02f, .255f, -.01f, .2f, .05f, .1f, .11f, .06f, .14f, .055f, .2f, 0, .21f); p.Lathe(White, c, t, 28, .06f, .13f, .1f, .1f, .195f, .045f, .245f, -.015f); p.Lathe(Bulb, c, t, 16, 0, -.05f, .035f, -.035f, .05f, 0, .04f, .05f, .02f, .09f); return p.Done("depot lamp");
        }
        /// <summary>A long bench for people with mugs.</summary>
        public static Mesh Bench(float w) { var p = new Pen(); for (int i = 0; i < 3; i++) p.Box(Pale, 0, .44f, -.15f + i * .15f, w, .045f, .135f, .012f); for (int i = 0; i < 2; i++) p.Box(Pale, 0, .72f + i * .17f, -.27f - i * .03f, w, .12f, .03f, .01f, Quaternion.Euler(-9, 0, 0)); int n = Mathf.Max(2, Mathf.RoundToInt(w / 1.1f)); for (int i = 0; i < n; i++) { float x = -w * .5f + .15f + (w - .3f) * i / (n - 1); p.Box(Iron, x, .21f, .14f, .05f, .42f, .05f, .01f); p.Box(Iron, x, .47f, -.26f, .05f, .95f, .05f, .01f, Quaternion.Euler(-6, 0, 0)); p.Box(Iron, x, .4f, -.02f, .05f, .05f, .4f, .01f); } return p.Done("bench"); }
        /// <summary>The county on a table: fields, the lake, the pass, a road through all of it.</summary>
        public static Mesh MapTable(float w, float d)
        {
            var p = new Pen(); float y = .86f; p.Box(Wood, 0, y - .06f, 0, w + .12f, .09f, d + .12f, .02f); p.Box(Snow, 0, y - .01f, 0, w, .05f, d, .01f); for (int s = -1; s < 2; s += 2) for (int q = -1; q < 2; q += 2) p.Box(Dark, s * (w * .5f - .06f), (y - .1f) * .5f, q * (d * .5f - .06f), .1f, y - .1f, .1f, .016f); p.Box(Wood, 0, .22f, 0, w - .2f, .05f, d - .2f, .012f);
            for (int i = 0; i < 26; i++) { float a = Noise.Hash(i, 3), b = Noise.Hash(i, 7), r = .05f + .09f * Noise.Hash(i, 11); if (b < .45f && i % 3 != 0) continue; p.Lathe(Snow, new Vector3((a - .5f) * w * .9f, y + .01f, (-.5f + b * .4f) * d * .92f), Quaternion.Euler(0, a * 300, 0), 7, r, 0, r * .72f, r * .5f, r * .3f, r * 1.1f, 0, r * 1.35f); }
            p.Lathe(Water, new Vector3(w * .22f, y + .012f, d * .2f), Quaternion.identity, 24, .19f, 0, .18f, .006f, 0, .006f); Vector3 last = default; for (int i = 0; i <= 26; i++) { float t = i / 26f; var c = new Vector3((t - .5f) * w * .94f, y + .018f, d * (.34f - .5f * t + .16f * Mathf.Sin(t * 9))); if (i > 0) { var m = (c + last) * .5f; var e = c - last; p.Box(Iron, m.x, m.y, m.z, .05f, .008f, e.magnitude + .02f, .002f, Quaternion.LookRotation(e)); } last = c; } return p.Done("map table");
        }
        /// <summary>Snap tin mug with steam to be imagined.</summary>
        public static Mesh Mug(int k) { var p = new Pen(); var m = (k % 4) switch { 0 => White, 1 => Blue, 2 => Red, _ => Amber }; p.Lathe(m, Vector3.zero, Quaternion.identity, 18, 0, 0, .036f, 0, .04f, .004f, .041f, .09f, .038f, .092f, .036f, .088f, .034f, .02f); p.Lathe(Dark, new Vector3(0, .075f, 0), Quaternion.identity, 16, .036f, 0, 0, .001f); for (int i = 0; i < 6; i++) { float a = -1.2f + i * .4f, b = a + .4f; p.Rod(m, new Vector3(.038f + Mathf.Cos(a) * .024f, .045f + Mathf.Sin(a) * .028f, 0), new Vector3(.038f + Mathf.Cos(b) * .024f, .045f + Mathf.Sin(b) * .028f, 0), .005f, .005f, 6); } return p.Done("mug"); }
        /// <summary>A soft glowing coil for parts that would like to be noticed: four brass hooks under an item.</summary>
        public static Mesh Hook() { var p = new Pen(); p.Rod(Steel, new Vector3(0, 0, -.02f), new Vector3(0, 0, .1f), .009f, .009f, 8); p.Rod(Steel, new Vector3(0, 0, .1f), new Vector3(0, .05f, .125f), .009f, .006f, 8); p.Lathe(Brass, new Vector3(0, 0, -.012f), X90, 14, 0, 0, .03f, 0, .028f, .008f, 0, .01f); return p.Done("hook"); }

        /// <summary>What is painted on the board behind a tool: its own outline, from the front, in cream with the middle left dark.</summary>
        public static Mesh Shadow(IEnumerable<(Models.Part part, Matrix4x4 at)> parts, float line)
        {
            var b = new Models.Batch(); uint n = Models.Pack(Vector3.forward); var lo = new Vector2(1e9f, 1e9f); var hi = -lo; var list = new List<(Models.Part, Matrix4x4)>(parts);
            foreach (var (q, x) in list) for (int i = 0; i < q.V.Length; i++) { var v = x.MultiplyPoint3x4(q.V[i].P); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            // the outline: the same flat shape a finger's width bigger, eight ways round, then the dark one on top
            for (int k = 0; k < 9; k++)
            {
                bool top = k == 8; var o = top ? Vector2.zero : new Vector2(Mathf.Cos(k * Mathf.PI / 4), Mathf.Sin(k * Mathf.PI / 4)) * line; var m = top ? new Mat(0x2A3D36, 7, .6f, .25f) : Cream; float z = top ? .004f : .002f;
                foreach (var (q, x) in list) { if (q.I.Length > 60000) continue; int at = b.VCount; for (int i = 0; i < q.V.Length; i++) { var v = x.MultiplyPoint3x4(q.V[i].P); b.Point(new Models.Vert { P = new Vector3(v.x + o.x, v.y + o.y, z), N = n, C = m.C, U = m.U }); } for (int i = 0; i + 2 < q.I.Length; i += 3) { int A = at + q.I[i], B = at + q.I[i + 1], C = at + q.I[i + 2]; var pa = x.MultiplyPoint3x4(q.V[q.I[i]].P); var pb = x.MultiplyPoint3x4(q.V[q.I[i + 1]].P); var pc = x.MultiplyPoint3x4(q.V[q.I[i + 2]].P); float w = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x); if (w > 1e-7f) b.Tri(A, B, C); } }
            }
            return b.Build("shadow");
        }
    }
}
