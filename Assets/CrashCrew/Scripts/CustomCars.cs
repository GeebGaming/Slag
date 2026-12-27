using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>
    /// The five cars that are not in the Blender pack (Skipjack, Ronin, Dozer, Furnace, Kingpin), built in code from low-poly blocks in the
    /// same flat-colour style. They use the pack's 16-colour palette, so paint jobs, weathering and the burnt-out wreck look all work,
    /// and they have the same named parts as the pack cars (Body, Wheel_n, RoofSocket, Armor_Ram, Armor_Side_n), so physics, armor
    /// plates that fall off, turrets and the headlights need no changes.
    /// Car space: +z is forward, +x is right, y = 0 is the ground.
    /// </summary>
    public static partial class PackModel
    {
        const string Rubber = "171d26", Glass = "123245", Steel = "b6c4cc", Gun = "485569", Dark = "343e51", Lamp = "ffda85", Tail = "ff3311", Cream = "fff2cc";

        /// <summary>Accumulates flat-shaded blocks, each face coloured by one palette entry.</summary>
        class Blocks
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<int> t = new List<int>(); readonly Soft.Shell soft = Soft.On ? new Soft.Shell() : null;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 centre, float uu)
            {
                var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-10f) nn = Vector3.Cross(c - a, d - a); nn.Normalize();
                if (Vector3.Dot(nn, (a + b + c + d) / 4 - centre) < 0) { var s = b; b = d; d = s; nn = -nn; } // faces always point out
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) { n.Add(nn); u.Add(new Vector2(uu, .5f)); }
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            /// <summary>A block from y0 to y1 centred on (x, z): w by l at the bottom, wt by lt at the top, the top slid forward by shift. Optionally rolled about z (deg).</summary>
            public Blocks Box(string hex, float x, float y0, float y1, float z, float w, float l, float wt = -1, float lt = -1, float shift = 0, float roll = 0)
            {
                if (wt < 0) wt = w; if (lt < 0) lt = l; float uu = (Col(hex) + .5f) / 16f; var q = Quaternion.Euler(0, 0, roll); var o = new Vector3(x, (y0 + y1) / 2, z);
                Vector3 P(float px, float py, float pz) { return o + q * new Vector3(px, py - (y0 + y1) / 2, pz); }
                Vector3[] c = { P(-w / 2, y0, -l / 2), P(w / 2, y0, -l / 2), P(w / 2, y0, l / 2), P(-w / 2, y0, l / 2), P(-wt / 2, y1, shift - lt / 2), P(wt / 2, y1, shift - lt / 2), P(wt / 2, y1, shift + lt / 2), P(-wt / 2, y1, shift + lt / 2) };
                var ctr = Vector3.zero; foreach (var p in c) ctr += p; ctr /= 8;
                Quad(c[0], c[1], c[2], c[3], ctr, uu); Quad(c[4], c[5], c[6], c[7], ctr, uu);
                Quad(c[0], c[1], c[5], c[4], ctr, uu); Quad(c[1], c[2], c[6], c[5], ctr, uu); Quad(c[2], c[3], c[7], c[6], ctr, uu); Quad(c[3], c[0], c[4], c[7], ctr, uu);
                if (soft != null) soft.Block(new[] { c[0], c[1], c[4], c[5], c[3], c[2], c[7], c[6] }, new Vector2(uu, .5f)); return this;
            }
            /// <summary>An eight-sided tube from a to b (exhausts, roll-cage bars, struts).</summary>
            public Blocks Tube(string hex, Vector3 a, Vector3 b, float r, int sides = 8)
            {
                float uu = (Col(hex) + .5f) / 16f; var d = (b - a).normalized; var s1 = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var s2 = Vector3.Cross(d, s1); var ctr = (a + b) / 2;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides; var o0 = (s1 * Mathf.Cos(a0) + s2 * Mathf.Sin(a0)) * r; var o1 = (s1 * Mathf.Cos(a1) + s2 * Mathf.Sin(a1)) * r;
                    Quad(a + o0, a + o1, b + o1, b + o0, ctr, uu);
                    int k = v.Count; v.Add(a); v.Add(a + o1); v.Add(a + o0); v.Add(b); v.Add(b + o0); v.Add(b + o1); for (int j = 0; j < 3; j++) { n.Add(-d); u.Add(new Vector2(uu, .5f)); } for (int j = 0; j < 3; j++) { n.Add(d); u.Add(new Vector2(uu, .5f)); }
                    t.AddRange(new[] { k, k + 1, k + 2, k + 3, k + 4, k + 5 });
                }
                if (soft != null) soft.Rod(a, b, r, new Vector2(uu, .5f)); return this;
            }
            public Blocks Mirror(System.Action<Blocks, float> part) { part(this, 1); part(this, -1); return this; }
            public Mesh Make(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); if (soft == null) return m; var o = soft.Make(name, m.bounds); if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); return o; }
        }

        class Design
        {
            public Blocks body = new Blocks(); public Blocks ram = new Blocks(); public Vector3 ramAt; public Blocks[] plates = new Blocks[4]; public Vector3[] plateAt = new Vector3[4];
            public List<(Vector3 at, float r, float wide)> wheels = new List<(Vector3, float, float)>(); public Vector3 socket;
            public void Wheel(float x, float z, float r, float wide = 1) { wheels.Add((new Vector3(x, r, z), r, wide)); wheels.Add((new Vector3(-x, r, z), r, wide)); }
            /// <summary>Four bolt-on side plates (they fall off as the car takes damage), each centred on its own pivot.</summary>
            public void Plates(float x, float y, float zf, float zb, float h, float l, string hex)
            {
                Vector3[] at = { new Vector3(x, y, zf), new Vector3(-x, y, zf), new Vector3(x, y, zb), new Vector3(-x, y, zb) };
                for (int i = 0; i < 4; i++) { plateAt[i] = at[i]; plates[i] = new Blocks().Box(hex, 0, -h / 2, h / 2, 0, .12f, l).Box(Steel, Mathf.Sign(at[i].x) * .07f, -.04f, .04f, l * .3f, .04f, .1f).Box(Steel, Mathf.Sign(at[i].x) * .07f, -.04f, .04f, -l * .3f, .04f, .1f); }
            }
        }

        public static bool IsCustom(string name) { return name == "SKIPJACK" || name == "RONIN" || name == "DOZER" || name == "FURNACE" || name == "KINGPIN"; }

        static Design Designs(string name, string hull)
        {
            var d = new Design(); var b = d.body; string H = hull;
            switch (name)
            {
                case "SKIPJACK": // a dune buggy: open tub, a roll cage, the engine hanging out the back, long-travel wheels
                    b.Box(H, 0, .62f, 1.02f, .1f, 1.45f, 3.1f, 1.35f, 2.9f).Box(H, 0, .78f, 1.06f, 1.7f, 1.2f, .7f, 1.0f, .55f, -.05f)                 // tub and nose
                     .Box(Rubber, 0, .5f, .66f, .2f, 1.1f, 3.3f).Box(Dark, 0, 1.0f, 1.12f, .55f, 1.15f, .9f)                                          // belly pan, dash
                     .Box(Dark, .32f, 1.02f, 1.5f, -.35f, .42f, .5f, .42f, .3f, -.12f).Box(Dark, -.32f, 1.02f, 1.5f, -.35f, .42f, .5f, .42f, .3f, -.12f) // seats
                     .Box(Steel, 0, .9f, 1.45f, -1.45f, .8f, .8f, .65f, .6f).Box(Gun, 0, 1.45f, 1.6f, -1.45f, .55f, .5f).Box(Rubber, 0, .75f, .95f, -1.95f, 1.0f, .25f) // engine, bumper
                     .Box(Tail, .38f, .8f, .92f, -2.08f, .18f, .04f).Box(Tail, -.38f, .8f, .92f, -2.08f, .18f, .04f).Box(Lamp, .3f, 1.12f, 1.26f, 2.0f, .22f, .05f).Box(Lamp, -.3f, 1.12f, 1.26f, 2.0f, .22f, .05f);
                    b.Mirror((m, s) => m.Tube(Steel, new Vector3(s * .62f, 1.0f, .55f), new Vector3(s * .5f, 1.95f, -.05f), .06f).Tube(Steel, new Vector3(s * .62f, 1.0f, -1.0f), new Vector3(s * .5f, 1.95f, -.75f), .06f)
                        .Tube(Steel, new Vector3(s * .5f, 1.95f, -.05f), new Vector3(s * .5f, 1.95f, -.75f), .06f).Tube(Steel, new Vector3(s * .5f, 1.95f, -.75f), new Vector3(s * .25f, 1.2f, -1.9f), .05f)
                        .Tube(Steel, new Vector3(s * .7f, .82f, 1.3f), new Vector3(s * 1.05f, .78f, 1.55f), .05f).Tube(Steel, new Vector3(s * .7f, .82f, -1.2f), new Vector3(s * 1.08f, .82f, -1.45f), .05f)
                        .Tube(Gun, new Vector3(s * .35f, 1.1f, -1.85f), new Vector3(s * .5f, 1.75f, -2.05f), .07f));
                    b.Tube(Steel, new Vector3(-.5f, 1.95f, -.05f), new Vector3(.5f, 1.95f, -.05f), .06f).Tube(Steel, new Vector3(-.5f, 1.95f, -.75f), new Vector3(.5f, 1.95f, -.75f), .06f).Box(H, 0, 1.96f, 2.02f, -.4f, 1.0f, .75f);
                    d.ram.Box(Gun, 0, -.2f, .2f, 0, 1.25f, .18f).Mirror((m, s) => m.Tube(Steel, new Vector3(s * .5f, -.18f, -.05f), new Vector3(s * .5f, .18f, -.05f), .05f)); d.ramAt = new Vector3(0, .88f, 2.15f);
                    d.Plates(.74f, .84f, .75f, -.65f, .3f, .9f, H); d.Wheel(1.08f, 1.48f, .48f, 1); d.Wheel(1.12f, -1.42f, .6f, 1.3f); d.socket = new Vector3(0, 2.02f, -.4f); break;

                case "RONIN": // a drift tuner: long, low and wide, a big wing, a splitter, a bubble cabin set well back
                    b.Box(H, 0, .42f, .86f, 0, 1.95f, 4.5f, 1.9f, 4.3f).Box(H, 0, .86f, .98f, 1.25f, 1.8f, 1.8f, 1.6f, 1.5f, -.08f)                 // hull and long hood
                     .Box(Glass, 0, .86f, 1.36f, -.35f, 1.62f, 2.1f, 1.3f, 1.2f, -.15f).Box(H, 0, 1.36f, 1.42f, -.5f, 1.3f, 1.2f, 1.2f, 1.05f)      // cabin, roof
                     .Box(Rubber, 0, .3f, .42f, 2.25f, 2.05f, .5f).Box(Rubber, 0, .34f, .46f, 0, 2.08f, 3.0f)                                        // splitter, side skirts
                     .Box(Rubber, 0, .6f, .78f, 2.24f, 1.0f, .06f).Box(Lamp, .7f, .72f, .82f, 2.21f, .4f, .06f, .3f).Box(Lamp, -.7f, .72f, .82f, 2.21f, .4f, .06f, .3f)
                     .Box(Tail, 0, .72f, .8f, -2.21f, 1.6f, .05f).Box(Gun, .5f, .4f, .52f, -2.2f, .14f, .2f).Box(Gun, -.5f, .4f, .52f, -2.2f, .14f, .2f)
                     .Box(H, 0, 1.38f, 1.46f, -2.0f, 2.1f, .55f, 2.1f, .45f, -.05f).Box(Rubber, 1.02f, 1.2f, 1.5f, -2.0f, .04f, .6f).Box(Rubber, -1.02f, 1.2f, 1.5f, -2.0f, .04f, .6f) // wing
                     .Box(Cream, .45f, .87f, .99f, 1.25f, .2f, 1.7f, .18f, 1.4f, -.08f).Box(Cream, -.45f, .87f, .99f, 1.25f, .2f, 1.7f, .18f, 1.4f, -.08f); // racing stripes
                    b.Mirror((m, s) => m.Tube(Dark, new Vector3(s * .55f, .86f, -2.0f), new Vector3(s * .55f, 1.38f, -2.0f), .05f).Box(H, s * .98f, .5f, .9f, 1.45f, .2f, 1.25f, .12f, 1.1f).Box(H, s * .98f, .5f, .9f, -1.45f, .2f, 1.25f, .12f, 1.1f));
                    d.ram.Box(Rubber, 0, -.12f, .12f, 0, 1.9f, .2f, 1.7f).Box(Steel, 0, -.03f, .03f, .1f, 1.6f, .04f); d.ramAt = new Vector3(0, .5f, 2.38f);
                    d.Plates(1.02f, .66f, .7f, -.75f, .3f, 1.1f, Gun); d.Wheel(1.0f, 1.45f, .44f, 1.1f); d.Wheel(1.02f, -1.45f, .46f, 1.3f); d.socket = new Vector3(0, 1.43f, -.5f); break;

                case "DOZER": // a bulldozer on six wheels: a slab chassis, a cab perched at the back, a giant blade up front
                    b.Box(H, 0, .7f, 1.6f, -.1f, 2.25f, 4.0f).Box(Dark, 0, 1.6f, 1.72f, .6f, 2.0f, 2.2f).Box(H, 0, 1.6f, 2.1f, 1.0f, 1.6f, 1.5f, 1.4f, 1.3f)     // chassis, deck, engine hood
                     .Box(H, 0, 1.6f, 2.75f, -1.05f, 1.9f, 1.7f, 1.75f, 1.55f).Box(Glass, 0, 2.05f, 2.6f, -1.05f, 1.95f, 1.5f, 1.8f, 1.35f).Box(H, 0, 2.75f, 2.88f, -1.05f, 2.0f, 1.8f) // cab, windows, roof
                     .Box(Steel, 0, 2.1f, 2.18f, 1.2f, 1.5f, .9f).Box(Rubber, 0, .6f, .9f, -2.15f, 2.3f, .35f).Box(Tail, .8f, 1.2f, 1.36f, -2.12f, .3f, .05f).Box(Tail, -.8f, 1.2f, 1.36f, -2.12f, .3f, .05f)
                     .Box(Cream, 0, 2.88f, 2.98f, -1.05f, .6f, .3f).Box(Lamp, .55f, 2.6f, 2.72f, -.18f, .3f, .06f).Box(Lamp, -.55f, 2.6f, 2.72f, -.18f, .3f, .06f)
                     .Tube(Gun, new Vector3(.55f, 2.1f, .5f), new Vector3(.55f, 3.25f, .5f), .1f).Box(Rubber, .55f, 3.2f, 3.3f, .5f, .26f, .26f);
                    b.Mirror((m, s) => m.Tube(Steel, new Vector3(s * .9f, 1.05f, 1.6f), new Vector3(s * .9f, 1.0f, 2.45f), .12f).Tube(Gun, new Vector3(s * 1.0f, 1.65f, 1.6f), new Vector3(s * .9f, 1.75f, 2.45f), .09f)
                        .Box(Cream, s * 1.13f, 1.0f, 1.4f, 0.7f, .03f, .35f).Box(Cream, s * 1.13f, 1.0f, 1.4f, -0.3f, .03f, .35f));
                    d.ram.Box(H, 0, -.75f, .75f, 0, 3.0f, .25f, 3.0f, .25f, .22f).Box(Steel, 0, -.9f, -.72f, .08f, 3.05f, .3f).Mirror((m, s) => m.Box(H, s * 1.5f, -.75f, .75f, -.18f, .12f, .6f, .12f, .4f, .2f))
                        .Box(Cream, 0, .2f, .45f, .14f, 2.0f, .03f, 2.0f, .03f, .03f); d.ramAt = new Vector3(0, 1.32f, 2.6f);
                    d.Plates(1.15f, 1.15f, .9f, -1.0f, .55f, 1.2f, Gun); d.Wheel(1.08f, 1.55f, .58f, 1.2f); d.Wheel(1.08f, 0f, .58f, 1.2f); d.Wheel(1.08f, -1.55f, .58f, 1.2f); d.socket = new Vector3(0, 2.88f, -1.05f); break;

                case "KINGPIN": // Magnus Vance's limousine: very long, very low, tinted glass end to end, gold on everything
                    const string Trim = "f9ac13";
                    b.Box(H, 0, .5f, 1.02f, 0, 2.0f, 5.7f, 1.94f, 5.6f).Box(H, 0, 1.02f, 1.12f, 2.05f, 1.75f, 1.4f, 1.6f, 1.25f, -.04f).Box(H, 0, 1.02f, 1.1f, -2.3f, 1.75f, .95f, 1.65f, .85f, .02f) // hull, hood, trunk
                     .Box(Glass, 0, 1.02f, 1.56f, -.35f, 1.8f, 3.25f, 1.45f, 2.55f, -.08f).Box(H, 0, 1.56f, 1.66f, -.43f, 1.52f, 2.65f, 1.42f, 2.45f).Box(Trim, 0, 1.54f, 1.58f, -.43f, 1.56f, 2.69f)        // cabin, roof, roof line
                     .Box(Rubber, 0, .4f, .54f, 0, 2.02f, 5.2f).Box(Trim, 0, .5f, 1.04f, 2.84f, 1.0f, .14f, .9f, .12f)                                                                       // sills, grille
                     .Box(Dark, -.3f, .56f, .98f, 2.92f, .1f, .03f).Box(Dark, 0, .56f, .98f, 2.92f, .1f, .03f).Box(Dark, .3f, .56f, .98f, 2.92f, .1f, .03f)
                     .Box(Trim, 0, 1.12f, 1.18f, 2.55f, .1f, .3f).Box(Trim, 0, 1.18f, 1.34f, 2.62f, .05f, .14f, .02f, .05f, -.06f)                                                          // hood ornament
                     .Box(Rubber, 0, .5f, .7f, -2.88f, 1.95f, .14f).Box(Trim, 0, .7f, .75f, -2.87f, 1.9f, .1f);
                    b.Mirror((m, s) => m.Box(Lamp, s * .72f, .74f, .94f, 2.83f, .34f, .07f).Box(Tail, s * .72f, .8f, .94f, -2.83f, .4f, .06f).Box(Trim, s * 1.0f, .8f, .85f, 0, .03f, 5.3f)
                        .Box(H, s * .88f, 1.0f, 1.3f, -2.4f, .1f, .95f, .06f, .35f, -.28f).Box(H, s * .77f, 1.04f, 1.56f, .25f, .13f, .16f, .06f, .16f).Box(H, s * .77f, 1.04f, 1.56f, -.85f, .13f, .16f, .06f, .16f) // fins, door posts
                        .Tube(Trim, new Vector3(s * .8f, 1.1f, 2.3f), new Vector3(s * .8f, 1.55f, 2.3f), .02f).Box(Tail, s * .8f, 1.4f, 1.55f, 2.16f, .02f, .26f));                          // little flags
                    d.ram.Box(Trim, 0, -.1f, .1f, 0, 1.95f, .16f).Mirror((m, s) => m.Box(Trim, s * .4f, -.22f, .24f, .06f, .13f, .16f)); d.ramAt = new Vector3(0, .54f, 3.0f);
                    d.Plates(1.03f, .74f, 1.0f, -.95f, .32f, 1.4f, Gun); d.Wheel(1.0f, 1.95f, .46f, 1.05f); d.Wheel(1.0f, -1.9f, .46f, 1.05f); d.socket = new Vector3(0, 1.66f, -.5f); break;

                default: // FURNACE, a hot rod: a long nose, a bare V8 with chrome stacks, a chopped cabin and fat rear tires
                    b.Box(H, 0, .55f, 1.05f, .15f, 1.55f, 4.6f, 1.45f, 4.5f).Box(H, 0, 1.05f, 1.2f, 1.25f, 1.05f, 2.0f, .95f, 1.9f)                  // hull and hood
                     .Box(Steel, 0, 1.2f, 1.55f, 1.15f, .85f, 1.0f, .7f, .85f).Box(Gun, 0, 1.55f, 1.68f, 1.15f, .55f, .55f).Box(Steel, 0, 1.68f, 1.95f, 1.15f, .32f, .32f, .25f, .25f) // V8, blower
                     .Box(Steel, 0, .58f, 1.1f, 2.42f, 1.1f, .2f, 1.0f, .2f).Box(Dark, 0, .64f, 1.04f, 2.5f, .9f, .05f)                              // grille
                     .Box(H, 0, 1.05f, 1.6f, -1.0f, 1.5f, 1.6f, 1.25f, 1.05f, -.12f).Box(Glass, 0, 1.15f, 1.52f, -.95f, 1.52f, 1.45f, 1.27f, 1.0f, -.1f).Box(H, 0, 1.6f, 1.66f, -1.1f, 1.25f, 1.05f)
                     .Box(H, 0, .7f, 1.15f, -2.0f, 1.9f, 1.0f, 1.85f, .9f).Box(Rubber, 0, .6f, .8f, -2.5f, 1.6f, .2f).Box(Tail, .6f, .9f, 1.05f, -2.51f, .25f, .04f).Box(Tail, -.6f, .9f, 1.05f, -2.51f, .25f, .04f)
                     .Box(Cream, 0, 1.06f, 1.21f, 1.25f, .2f, 2.0f, .2f, 1.9f);                                                                         // stripe down the hood (under the engine)
                    b.Mirror((m, s) => m.Tube(Steel, new Vector3(s * .5f, 1.4f, 1.55f), new Vector3(s * .6f, 1.85f, 1.5f), .07f).Tube(Steel, new Vector3(s * .5f, 1.4f, 1.15f), new Vector3(s * .6f, 1.85f, 1.1f), .07f)
                        .Tube(Steel, new Vector3(s * .5f, 1.4f, .75f), new Vector3(s * .6f, 1.85f, .7f), .07f).Tube(Steel, new Vector3(s * .82f, .62f, .8f), new Vector3(s * .82f, .62f, -1.6f), .08f)
                        .Box(Lamp, s * .6f, 1.0f, 1.2f, 2.48f, .25f, .06f).Box(H, s * .95f, .55f, 1.0f, 1.5f, .35f, 1.2f, .2f, 1.0f).Box(H, s * .95f, .5f, 1.15f, -1.75f, .45f, 1.3f, .3f, 1.1f));
                    d.ram.Box(Steel, 0, -.1f, .1f, 0, 1.7f, .16f).Mirror((m, s) => m.Box(Steel, s * .45f, -.3f, .1f, .02f, .12f, .14f)); d.ramAt = new Vector3(0, .62f, 2.6f);
                    d.Plates(.84f, .8f, .55f, -.45f, .3f, .9f, Gun); d.Wheel(.9f, 1.65f, .42f, .8f); d.Wheel(1.0f, -1.55f, .6f, 1.45f); d.socket = new Vector3(0, 1.66f, -1.1f); break;
            }
            return d;
        }

        static readonly Dictionary<string, Design> built = new Dictionary<string, Design>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh Cached(string key, System.Func<Mesh> make) { if (!meshes.TryGetValue(key, out var m) || !m) meshes[key] = m = make(); return m; }

        static VehicleRig BuildCustom(VehicleDef def, Transform parent, Material mat)
        {
            var rig = new VehicleRig { root = new GameObject("Model").transform, material = mat }; rig.root.SetParent(parent, false); rig.body = new GameObject("Chassis").transform; rig.body.SetParent(rig.root, false);
            string key = def.name + def.hullHex + Soft.On; var d = Designs(def.name, def.hullHex); // designs are cheap; only the meshes are kept
            var body = Cached(key + "body", () => d.body.Make(def.name + " body")); Make(new Part { name = "Body", mesh = body }, rig.body, mat); rig.bounds = body.bounds;
            rig.ram = Make(new Part { name = "Armor_Ram", pivot = d.ramAt, mesh = Cached(key + "ram", () => d.ram.Make(def.name + " ram")) }, rig.body, mat);
            for (int i = 0; i < 4; i++) { int k = i; rig.plates.Add(Make(new Part { name = "Armor_Side_" + i, pivot = d.plateAt[i], mesh = Cached(key + "plate" + i, () => d.plates[k].Make(def.name + " plate")) }, rig.body, mat)); }
            Mesh right = null, left = null; foreach (var p in groups["Viper"]) { if (p.name == "Wheel_0") right = Repaint(p.mesh, "e73329", def.hullHex); if (p.name == "Wheel_2") left = Repaint(p.mesh, "e73329", def.hullHex); }
            if (Soft.On) { right = Soft.Part(right, "Wheel"); left = Soft.Part(left, "Wheel"); }
            for (int i = 0; i < d.wheels.Count; i++)
            {
                var (at, r, wide) = d.wheels[i]; bool rt = at.x > 0; var w = Make(new Part { name = "Wheel_" + i, pivot = at, mesh = rt ? right : left }, rig.root, mat);
                float s = r / right.bounds.extents.y; w.localScale = new Vector3(s * wide, s, s); rig.wheels.Add(w); rig.pivots.Add(at); rig.radii.Add(r);
            }
            rig.socket = Make(new Part { name = "RoofSocket", pivot = d.socket }, rig.body, mat);
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(); return rig;
        }

        /// <summary>The palette, for checking colours (DevBridge: call CrashCrew.PackModel.Palette x).</summary>
        public static string Palette(string _) { Load(); return string.Join(",", colors); }
    }
}
