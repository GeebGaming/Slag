using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>The off-road tire on every car: a rounded casing with four staggered rows of worn, chamfered tread blocks.
    /// The blocks are small, sit close to the outline and are unevenly spaced like on a real tire, so no turn of the wheel ever looks like another one
    /// and the tread cannot seem to stand still or roll backwards. As the wheel speeds up the gaps fill in step by step, until only the ribs around the tire are left.</summary>
    public static partial class Soft
    {
        public const int TreadSteps = 5, TreadBlocks = 26; static readonly float[] Fill = { 0, .4f, .68f, .88f, 1 };
        /// <summary>Block lengths around the tire: short, middle and long in an order that never repeats.</summary>
        static readonly int[] Pitch = { 1, 0, 2, 2, 1, 0, 0, 2, 1, 2, 0, 1, 1, 2, 0, 2, 2, 0, 1, 0, 2, 1, 1, 0, 2, 0 };
        static readonly Dictionary<Mesh, Mesh[]> treads = new Dictionary<Mesh, Mesh[]>(); static readonly Dictionary<Mesh, Mesh> pack = new Dictionary<Mesh, Mesh>();
        static readonly Dictionary<Mesh, (Mesh rim, bool right)> rims = new Dictionary<Mesh, (Mesh, bool)>(); static readonly Dictionary<(Mesh, Mesh, bool), Mesh> rimmed = new Dictionary<(Mesh, Mesh, bool), Mesh>();

        /// <summary>The same tire around a modelled wheel (VehicleRig.rim) in place of the plain hub.</summary>
        public static Mesh Rimmed(Mesh wheel, Mesh rim, bool right)
        {
            if (!pack.TryGetValue(wheel, out var src) || !src) return wheel; if (rimmed.TryGetValue((src, rim, right), out var m) && m) return m; m = Wheel(src, 0, rim, right); rims[m] = (rim, right); return rimmed[(src, rim, right)] = m;
        }

        /// <summary>The same wheel from full tread (0) to ribs only (last), for showing it at speed. Null for a wheel without this tire.</summary>
        public static Mesh[] Treads(Mesh wheel)
        {
            if (treads.TryGetValue(wheel, out var all)) return all; if (!pack.TryGetValue(wheel, out var src) || !src) return treads[wheel] = null;
            all = new Mesh[TreadSteps]; all[0] = wheel; for (int i = 1; i < TreadSteps; i++) { rims.TryGetValue(wheel, out var k); all[i] = Wheel(src, Fill[i], k.rim, k.right); } return treads[wheel] = all;
        }

        /// <summary>A pack wheel with its hub kept and rounded, and its tire replaced. fill: how far the gaps between the blocks are closed, 0 to 1.</summary>
        static Mesh Wheel(Mesh src, float fill, Mesh rim = null, bool right = true)
        {
            var m = new MB(); float R = src.bounds.extents.y, half = 0; var uv = Vector2.zero;
            foreach (var p in Pieces(src))
            {
                float far = 0; foreach (var q in p.pts) far = Mathf.Max(far, new Vector2(q.y, q.z).magnitude);
                if (far > R * .8f) { uv = p.uv; half = Mathf.Max(half, Mathf.Min(p.hi.x, -p.lo.x)); } else if (rim) continue; else if (p.c == null) Turn(m, p, true); else Nip(m, p.c, Mathf.Min(p.Size.x, Mathf.Min(p.Size.y, p.Size.z)) * .35f, p.uv);
            }
            Tire(m, R, half, fill, uv, rim ? (right ? 1 : -1) : 0); int tire = m.v.Count; if (rim)
            {
                var v = rim.vertices; var n = rim.normals; var u = rim.uv; var t = rim.triangles; var s = new Vector3((right ? -1 : 1) * half / .24f, R * 2, R * 2); for (int i = 0; i < v.Length; i++) m.Add(Vector3.Scale(v[i], s), new Vector3(n[i].x / s.x, n[i].y / s.y, n[i].z / s.z).normalized, u[i]);
                for (int i = 0; i < t.Length; i += 3) m.Tri(tire + t[i], tire + t[i + 1], tire + t[i + 2]);
            }
            var o = m.Make(src.name + " tire " + fill.ToString("0.0")); if (rim) { var c = new Color32[m.v.Count]; var rc = rim.colors32; for (int i = 0; i < c.Length; i++) c[i] = i < tire ? new Color32(255, 255, 255, 255) : rc[i - tire]; o.colors32 = c; } o.bounds = src.bounds; if (fill <= 0) pack[o] = src; return o;
        }

        /// <summary>Height of the tread's outer surface: a gentle crown that rolls over into the sidewall.</summary>
        static float Crown(float x, float R, float half) { float k = Mathf.Abs(x) / half; return R * (1 - .012f * k * k - .05f * Mathf.Pow(k, 7)); }

        /// <summary>open: which side (1 right, -1 left) has a hole for a modelled wheel; 0 for none.</summary>
        static void Tire(MB m, float R, float half, float fill, Vector2 uv, int open = 0)
        {
            float depth = R * .048f, w = half;
            var c = new List<Vector2>(); (float x, float r)[] side = { (.83f, 0), (.83f, .6f), (.88f, .64f), (.95f, .69f), (.985f, .76f), (.98f, .83f), (.93f, .885f), (.84f, .92f) };
            for (int i = 0; i < side.Length; i++) c.Add(i == 0 && open < 0 ? new Vector2(-.3f * w, .6f * R) : new Vector2(-side[i].x * w, side[i].r * R)); for (int i = -3; i <= 3; i++) { float x = i / 3f * .7f * w; c.Add(new Vector2(x, Crown(x, R, w) - depth)); } for (int i = side.Length - 1; i >= 0; i--) c.Add(i == 0 && open > 0 ? new Vector2(.3f * w, .6f * R) : new Vector2(side[i].x * w, side[i].r * R));
            Lathe(m, Vector3.zero, Vector3.right, c, 56, uv);

            float total = 0; float Len(int i) { return .8f + .2f * Pitch[i % TreadBlocks]; } for (int i = 0; i < TreadBlocks; i++) total += Len(i);
            /* rows: inner edge, outer edge, share of the pitch left open, lean across the row, and where in the order of lengths the row starts */
            var rows = new (float a, float b, float gap, float lean, int from)[] { (.05f, .42f, .2f, .5f, 0), (.5f, .97f, .28f, .22f, 7) };
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < rows.Length; k++)
            {
                var (a, b, gap, lean, from) = rows[k]; if (s < 0) from += 13; float turn = (k * .5f + (s < 0 ? .25f : 0)) * Mathf.PI * 2 / TreadBlocks;
                if (fill > 0) Rib(m, s, a * w, b * w, R, w, depth, fill * .94f, uv); if (fill >= 1) continue;
                float at = 0; for (int i = 0; i < TreadBlocks; i++) { float len = Len(i + from) / total * Mathf.PI * 2, g = len * gap; Block(m, s, a * w, b * w, turn + at + g / 2, turn + at + len - g / 2, lean * len, R, w, depth, k == 1, uv); at += len; }
            }
        }

        /// <summary>The filled-in row: a smooth band as wide as the blocks.</summary>
        static void Rib(MB m, int s, float a, float b, float R, float half, float depth, float up, Vector2 uv)
        {
            var p = new List<Vector2>(); float e = half * .03f; float Top(float x) { return Crown(x, R, half) - depth * (1 - up); } float lo = R * .82f;
            p.Add(new Vector2(a, lo)); p.Add(new Vector2(a, Top(a) - e * .6f)); for (int i = 0; i <= 3; i++) { float x = Mathf.Lerp(a + e * .6f, b - e * .6f, i / 3f); p.Add(new Vector2(x, Top(x))); } p.Add(new Vector2(b, Top(b) - e * .6f)); p.Add(new Vector2(b, lo));
            if (s < 0) { for (int i = 0; i < p.Count; i++) p[i] = new Vector2(-p[i].x, p[i].y); p.Reverse(); } Lathe(m, Vector3.zero, Vector3.right, p, 56, uv);
        }

        /// <summary>One tread block with rolled edges, between two angles and two distances from the middle of the tire.</summary>
        static void Block(MB m, int s, float a, float b, float t0, float t1, float lean, float R, float half, float depth, bool shoulder, Vector2 uv)
        {
            float mid = Mathf.Lerp(a, b, .55f); var loop = new[] { (a, t0), (mid, t0), (b, t0), (b, t1), (mid, t1), (a, t1) }; float cx = (a + b) / 2, ct = (t0 + t1) / 2, bevel = Mathf.Min(depth * .45f, (t1 - t0) * R * .16f); int o = m.v.Count;
            Vector3 Dir(float t) { return new Vector3(0, Mathf.Cos(t), Mathf.Sin(t)); }
            for (int ring = 0; ring < 4; ring++) foreach (var (x0, tt) in loop)
            {   // the flat top, the rolled edge, the wall, and the foot inside the casing
                float ix = ring == 0 ? bevel : ring == 1 ? bevel * .3f : 0, x = x0 + Mathf.Clamp(cx - x0, -ix, ix), t = tt + Mathf.Sign(ct - tt) * ix / R, h = Crown(x, R, half) - (ring == 0 ? 0 : ring == 1 ? bevel * .3f : ring == 2 ? bevel : depth * (shoulder && x0 > cx ? 2.4f : 1.4f));
                float skew = lean * ((x - a) / (b - a) - .5f); var d = Dir(t + skew); var along = new Vector3(0, -d.z, d.y); var wall = (along * Mathf.Sign(tt - ct) + Vector3.right * s * (x0 == mid ? 0 : Mathf.Sign(x0 - cx))).normalized;
                float slope = (Crown(x + .001f, R, half) - Crown(x - .001f, R, half)) / .002f; var up = (d - Vector3.right * s * slope).normalized; m.Add(new Vector3(x * s, d.y * h, d.z * h), Vector3.Slerp(up, wall, ring == 0 ? .08f : ring == 1 ? .5f : .95f).normalized, uv);
            }
            m.Tri(o, o + 1, o + 4); m.Tri(o, o + 4, o + 5); m.Tri(o + 1, o + 2, o + 3); m.Tri(o + 1, o + 3, o + 4);
            for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 6; i++) { int p = o + ring * 6 + i, q = o + ring * 6 + (i + 1) % 6; m.Tri(p, q, q + 6); m.Tri(p, q + 6, p + 6); }
        }
    }

    /// <summary>Picks how filled-in a wheel's tread is drawn from how far it turned since the last frame. The turning itself always matches the road.</summary>
    public struct WheelLook
    {
        const float From = .4f, To = 2; /* turn per frame, in blocks, where the gaps start to fill and where only the ribs are left */
        MeshFilter f; Mesh[] steps; float avg; public int Step { get; private set; }
        /// <summary>turn: degrees since the last frame.</summary>
        public void Set(Transform wheel, float turn)
        {
            if (!f) { f = wheel.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) return; steps = Soft.Treads(f.sharedMesh); } if (steps == null) return;
            avg = Mathf.Lerp(avg, Mathf.Abs(turn), .15f); float want = Mathf.InverseLerp(From, To, avg * Soft.TreadBlocks / 360) * (steps.Length - 1); if (Mathf.Abs(want - Step) < .65f) return;
            Step = Mathf.RoundToInt(want); f.sharedMesh = steps[Step];
        }
    }
}
