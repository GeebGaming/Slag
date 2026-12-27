using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>Builds rounded models: lathed barrels, bent pipes, soft shells and curved plates. Every shape is a stack of rings with a skin over it.
    /// Pieces that share a finish are welded into one mesh, so a detailed gun costs only a few draw calls.</summary>
    public class Sculpt
    {
        class Pile { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<int> t = new List<int>(); }
        readonly Dictionary<string, Pile> piles = new Dictionary<string, Pile>(); readonly List<string> order = new List<string>();
        /// <summary>Applied to everything added while it is set.</summary>
        public Matrix4x4 at = Matrix4x4.identity;

        /// <summary>Covers a stack of rings. Each ring runs counterclockwise around the direction of the stack. Neighboring faces blend unless they meet at more than <paramref name="crease"/> degrees.</summary>
        public void Skin(string finish, IList<Vector3[]> rings, float crease = 40, bool loop = false)
        {
            if (!piles.TryGetValue(finish, out var o)) { piles[finish] = o = new Pile(); order.Add(finish); }
            int S = loop ? rings.Count : rings.Count - 1, N = rings[0].Length; var fn = new Vector3[S, N]; float min = Mathf.Cos(crease * Mathf.Deg2Rad);
            Vector3 P(int s, int j) { return rings[s % rings.Count][(j + N) % N]; }
            for (int s = 0; s < S; s++) for (int j = 0; j < N; j++) fn[s, j] = Vector3.Cross((P(s + 1, j + 1) - P(s, j)) * 1000, (P(s + 1, j) - P(s, j + 1)) * 1000).normalized;
            Vector3 Blend(int s, int j, int ds, int dj)
            {
                var f = fn[s, j]; var sum = Vector3.zero;
                for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { int q = s + a * ds, k = (j + b * dj + N) % N; if (loop) q = (q + S) % S; else if (q < 0 || q >= S) continue; if (Vector3.Dot(fn[q, k], f) >= min) sum += fn[q, k]; }
                return sum.sqrMagnitude > 1e-6f ? sum.normalized : f;
            }
            for (int s = 0; s < S; s++) for (int j = 0; j < N; j++)
            {
                if (fn[s, j] == Vector3.zero) continue; int i = o.v.Count;
                void Add(int ds, int dj) { o.v.Add(at.MultiplyPoint3x4(P(s + ds, j + dj))); o.n.Add(at.MultiplyVector(Blend(s, j, ds == 0 ? -1 : 1, dj == 0 ? -1 : 1)).normalized); }
                Add(0, 0); Add(0, 1); Add(1, 1); Add(1, 0);
                if ((P(s, j) - P(s, j + 1)).sqrMagnitude > 1e-10f) { o.t.Add(i); o.t.Add(i + 1); o.t.Add(i + 2); }
                if ((P(s + 1, j) - P(s + 1, j + 1)).sqrMagnitude > 1e-10f) { o.t.Add(i); o.t.Add(i + 2); o.t.Add(i + 3); }
            }
        }

        /// <summary>Turned on a lathe around +Z. The profile is pairs of (z, radius) from back to front.</summary>
        public void Lathe(string finish, Vector3 pos, Quaternion rot, int seg, params float[] zr)
        {
            var rings = new List<Vector3[]>(); for (int i = 0; i < zr.Length; i += 2) { var r = new Vector3[seg]; for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg; r[j] = pos + rot * new Vector3(Mathf.Cos(a) * zr[i + 1], Mathf.Sin(a) * zr[i + 1], zr[i]); } rings.Add(r); }
            Skin(finish, rings);
        }
        public void Ball(string finish, Vector3 pos, Vector3 size, int seg = 16)
        {
            var rings = new List<Vector3[]>(); int n = seg / 2; for (int i = 0; i <= n; i++) { float q = i * Mathf.PI / n; var r = new Vector3[seg]; for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg; r[j] = pos + Vector3.Scale(size * .5f, new Vector3(Mathf.Sin(q) * Mathf.Cos(a), Mathf.Sin(q) * Mathf.Sin(a), -Mathf.Cos(q))); } rings.Add(r); }
            Skin(finish, rings, 80);
        }
        /// <summary>A capsule-shaped bottle between two points.</summary>
        public void Bottle(string finish, Vector3 a, Vector3 b, float r, int seg = 14)
        {
            float l = (b - a).magnitude, c = r * .29f; Lathe(finish, a, Quaternion.LookRotation(b - a), seg, 0, 0, c * .35f, r * .5f, c * 1.3f, r * .8f, r, r, l - r, r, l - c * 1.3f, r * .8f, l - c * .35f, r * .5f, l, 0);
        }
        /// <summary>A smooth curve through the given points.</summary>
        public static Vector3[] Curve(int steps, params Vector3[] p)
        {
            var o = new List<Vector3>(); for (int i = 0; i < p.Length - 1; i++) { Vector3 a = i > 0 ? p[i - 1] : p[0] * 2 - p[1], b = p[i], c = p[i + 1], d = i + 2 < p.Length ? p[i + 2] : c * 2 - b; for (int k = 0; k < steps; k++) { float t = k / (float)steps, t2 = t * t, t3 = t2 * t; o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3)); } }
            o.Add(p[p.Length - 1]); return o.ToArray();
        }
        /// <summary>A pipe, horn or cable along a path, with rounded ends. The radius comes from <paramref name="r"/> (0 at the start, 1 at the end); flat squashes it sideways to <paramref name="up"/>.</summary>
        public void Tube(string finish, Vector3[] path, System.Func<float, float> r, int seg = 10, float flat = 1, Vector3? up = null)
        {
            var rings = new List<Vector3[]>(); int n = path.Length; var x = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var t = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized; if (i == 0) x = up ?? (Mathf.Abs(t.y) < .9f ? Vector3.up : Vector3.right); x = Vector3.ProjectOnPlane(up ?? x, t).normalized; var y = Vector3.Cross(t, x); float q = Mathf.Max(.002f, r(i / (n - 1f)));
                Vector3[] Ring(float push, float k) { var o = new Vector3[seg]; for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg; o[j] = path[i] + t * push * q + (x * Mathf.Cos(a) + y * Mathf.Sin(a) * flat) * q * k; } return o; }
                if (i == 0) { rings.Add(Ring(-.5f, 0)); rings.Add(Ring(-.4f, .6f)); } rings.Add(Ring(0, 1)); if (i == n - 1) { rings.Add(Ring(.4f, .6f)); rings.Add(Ring(.5f, 0)); }
            }
            Skin(finish, rings, 70);
        }
        public void Tube(string finish, Vector3[] path, float r, int seg = 10) { Tube(finish, path, _ => r, seg); }
        /// <summary>A ring around +Z of <paramref name="rot"/>.</summary>
        public void Hoop(string finish, Vector3 pos, Quaternion rot, float R, float r, int around = 22, int seg = 6, float flat = 1)
        {
            var rings = new List<Vector3[]>(); for (int i = 0; i < around; i++) { float u = i * Mathf.PI * 2 / around; var d = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0); var o = new Vector3[seg]; for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg; o[j] = pos + rot * (d * (R + Mathf.Cos(a) * r) - Vector3.forward * Mathf.Sin(a) * r * flat); } rings.Add(o); }
            Skin(finish, rings, 70, true);
        }
        /// <summary>A soft shell along +Z. Each section is (z, middle height, half width, half height). Power 2 is an oval, higher is squarer with round corners.</summary>
        public void Shell(string finish, Vector3 pos, Quaternion rot, float power, int seg, int steps, params Vector4[] s)
        {
            var rings = new List<Vector3[]>();
            void Ring(Vector4 q) { var o = new Vector3[seg]; for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg, c = Mathf.Cos(a), d = Mathf.Sin(a), e = 2 / power; o[j] = pos + rot * new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * q.z, q.y + Mathf.Sign(d) * Mathf.Pow(Mathf.Abs(d), e) * q.w, q.x); } rings.Add(o); }
            var first = s[0]; Ring(new Vector4(first.x, first.y, 0, 0));
            for (int i = 0; i < s.Length - 1; i++) for (int k = 0; k < steps; k++)
            {   // the same curve as Curve, on all four numbers
                Vector4 a = i > 0 ? s[i - 1] : s[0], b = s[i], c = s[i + 1], d = i + 2 < s.Length ? s[i + 2] : c; float t = k / (float)steps, t2 = t * t, t3 = t2 * t; var q = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3); q.z = Mathf.Max(.004f, q.z); q.w = Mathf.Max(.004f, q.w); Ring(q);
            }
            var last = s[s.Length - 1]; Ring(last); Ring(new Vector4(last.x, last.y, 0, 0)); Skin(finish, rings, 50);
        }
        /// <summary>A plate cut from an outline (seen from the front, any direction around), centered on z = 0, with beveled edges. The outline must be visible from its middle.</summary>
        public void Plate(string finish, Vector3 pos, Quaternion rot, IList<Vector2> line, float thick, float bevel, float inset = .94f, float crease = 32)
        {
            int n = line.Count; float area = 0; var mid = Vector2.zero; for (int i = 0; i < n; i++) { var a = line[i]; var b = line[(i + 1) % n]; area += a.x * b.y - a.y * b.x; mid += a / n; }
            Vector3[] Ring(float z, float k) { var o = new Vector3[n]; for (int i = 0; i < n; i++) { var p = mid + (line[area > 0 ? i : n - 1 - i] - mid) * k; o[i] = pos + rot * new Vector3(p.x, p.y, z); } return o; }
            float h = thick / 2; Skin(finish, new[] { Ring(-h, 0), Ring(-h, inset), Ring(-h + bevel, 1), Ring(h - bevel, 1), Ring(h, inset), Ring(h, 0) }, crease);
        }

        /// <summary>One mesh per finish, ready to be reused.</summary>
        public List<KeyValuePair<string, Mesh>> Weld(string name)
        {
            var l = new List<KeyValuePair<string, Mesh>>();
            foreach (var k in order)
            {   // corners that ended up the same are shared, which roughly quarters the vertex count
                var p = piles[k]; var seen = new Dictionary<(Vector3Int, Vector3Int), int>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(p.t.Count);
                foreach (int i in p.t) { var key = (Vector3Int.RoundToInt(p.v[i] * 20000), Vector3Int.RoundToInt(p.n[i] * 200)); if (!seen.TryGetValue(key, out int id)) { seen[key] = id = v.Count; v.Add(p.v[i]); n.Add(p.n[i]); } t.Add(id); }
                var m = new Mesh { name = name + " " + k }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, new List<Vector2>(new Vector2[v.Count])); m.SetTriangles(t, 0); m.RecalculateBounds(); l.Add(new KeyValuePair<string, Mesh>(k, m));
            }
            return l;
        }
    }

    /// <summary>The rounded gun models. Muzzles stay where the older, blockier guns had them, because the mech and the aiming rely on them.</summary>
    public static class GunShapes
    {
        const string Iron = "iron", Gun = "gun", Chrome = "chrome", Copper = "copper", Rubber = "rubber", Ivory = "ivory", Amber = "amber", Crimson = "crimson", Edge = "edge", Teal = "teal", Ember = "ember", Hot = "hot", Volt = "volt", Violet = "violet", Moss = "moss", Cobalt = "cobalt", Nothing = "void", Paint = "paint";
        public static Material Finish(string f)
        {
            switch (f)
            {
                case Iron: return Assets.Surface("", District.Rgb(0x59626C), .5f, .55f);
                case Gun: return Assets.Surface("", District.Rgb(0x2C343D), .55f, .45f);
                case Chrome: return Assets.Surface("", District.Rgb(0xC9D0D6), .78f, .8f);
                case Copper: return Assets.Surface("", District.Rgb(0xD9824A), .68f, .7f);
                case Rubber: return Assets.Surface("", District.Rgb(0x191C20), .3f, 0);
                case Ivory: return Assets.Surface("", District.Rgb(0xD5D8D4), .6f, .05f);
                case Amber: return Assets.Surface("", District.Rgb(0xF09A22), .62f, .1f);
                case Crimson: return Assets.Surface("", District.Rgb(0xB52A22), .68f, .15f);
                case Edge: return Assets.Surface("", District.Rgb(0xE4E8EA), .82f, .75f);
                case Teal: return Assets.Flat(0x10D8B4, 1.9f, .5f);
                case Ember: return Assets.Flat(0xFF2A00, 1.6f, .5f);
                case Hot: return Assets.Flat(0xFF1408, 1.9f, .5f);
                case Volt: return Assets.Flat(0x0A54FF, 1.8f, .5f);
                case Violet: return Assets.Flat(0x5A0CFF, 1.7f, .5f);
                case Moss: return Assets.Surface("", District.Rgb(0x6E9444), .6f, .1f);
                case Cobalt: return Assets.Surface("", District.Rgb(0x2C6FA8), .65f, .15f);
                case Nothing: return Guns.Void;
                default: return hull ? hull : PackModel.GunMat(0);
            }
        }
        /// <summary>The railgun's coils: resting, and charged.</summary>
        public static Material CoilDim { get { return Assets.Surface("", District.Rgb(0xD9824A), .68f, .7f); } }
        public static Material CoilLit { get { return Assets.Flat(0x06C8A4, 1.3f, .5f); } }

        static readonly Dictionary<string, List<KeyValuePair<string, Mesh>>> made = new Dictionary<string, List<KeyValuePair<string, Mesh>>>();
        static Transform Put(string name, Transform parent, Vector3 at, System.Action<Sculpt> shape)
        {
            if (!made.TryGetValue(name, out var l) || l.Count == 0 || !l[0].Value) { var s = new Sculpt(); shape(s); made[name] = l = s.Weld(name); foreach (var k in l) if (k.Key == Paint) { var uv = new Vector2[k.Value.vertexCount]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(hullU, .5f); k.Value.uv = uv; } }
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = at; foreach (var k in l) Geo.Obj(k.Key, k.Value, Finish(k.Key), g, Vector3.zero, Quaternion.identity); return g;
        }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static readonly Quaternion Fwd = Quaternion.identity, Up = Quaternion.Euler(-90, 0, 0), Side = Quaternion.Euler(0, 90, 0);

        /// <summary>The turning base: a flared, bolted foot with two curved arms that hold the gun.</summary>
        static void Base(Sculpt s, float arm, float top, float z)
        {
            s.Lathe(Gun, Vector3.zero, Up, 32, 0, 0, 0, .5f, .03f, .54f, .07f, .54f, .1f, .5f, .13f, .42f, .17f, .33f, .23f, .27f, .3f, .25f, .33f, .22f, .34f, 0); s.Hoop(Chrome, V(0, .15f, 0), Up, .385f, .022f, 32, 6);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + .39f; s.Ball(Chrome, V(Mathf.Cos(a) * .47f, .105f, Mathf.Sin(a) * .47f), Vector3.one * .06f, 8); }
            for (int q = -1; q <= 1; q += 2) { s.Tube(Iron, Sculpt.Curve(5, V(q * .12f, .2f, z * .3f), V(q * (arm + .03f), .3f, z * .6f), V(q * (arm + .04f), top - .1f, z), V(q * arm, top, z)), t => Mathf.Lerp(.085f, .06f, t), 10); s.Lathe(Chrome, V(q * (arm - .03f), top, z), Quaternion.Euler(0, q * 90, 0), 14, 0, 0, 0, .085f, .07f, .085f, .1f, .06f, .1f, 0); }
        }

        /// <summary>Two curved tusks around a glowing core, wound with copper coils that light up one after another while it charges.</summary>
        public static WeaponRig Railgun(WeaponRig w)
        {
            var r = w.root; const float Y = .56f;
            Put("Railgun", r, Vector3.zero, s =>
            {
                Base(s, .27f, Y, -.18f);
                // power cell at the back: a glowing drop inside a cage of curved ribs
                s.Ball(Teal, V(0, Y, -.62f), V(.3f, .3f, .56f), 16); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + .52f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); s.Tube(Iron, Sculpt.Curve(4, V(0, Y, -1) + d * .05f, V(0, Y, -.88f) + d * .16f, V(0, Y, -.62f) + d * .205f, V(0, Y, -.32f) + d * .19f), .026f, 8); }
                s.Lathe(Gun, V(0, Y, 0), Fwd, 24, -1.1f, 0, -1.1f, .05f, -1.07f, .08f, -1.02f, .1f, -.96f, .09f, -.93f, .06f, -.93f, 0);
                // body: a smooth ivory shell over a dark breech
                s.Lathe(Gun, V(0, Y, 0), Fwd, 28, -.4f, 0, -.4f, .17f, -.37f, .215f, -.3f, .235f, -.05f, .24f, .15f, .22f, .32f, .17f, .4f, .13f, .4f, 0);
                s.Shell(Ivory, V(0, Y, 0), Fwd, 2.3f, 24, 4, new Vector4(-.42f, .13f, .1f, .05f), new Vector4(-.3f, .14f, .2f, .13f), new Vector4(0, .13f, .235f, .15f), new Vector4(.3f, .1f, .17f, .12f), new Vector4(.58f, .06f, .05f, .05f));
                s.Hoop(Chrome, V(0, Y, -.39f), Fwd, .2f, .03f); s.Hoop(Copper, V(0, Y, .37f), Fwd, .165f, .03f);
                // the two rails: swept tusks that bow out and close in again at the muzzle
                for (int q = -1; q <= 1; q += 2)
                {
                    s.Tube(Iron, Sculpt.Curve(6, V(q * .13f, Y, .2f), V(q * .17f, Y, .6f), V(q * .18f, Y, 1.1f), V(q * .15f, Y, 1.7f), V(q * .13f, Y, 2.1f), V(q * .165f, Y, 2.38f)), t => Mathf.Lerp(.115f, .055f, t * t), 12, .5f, Vector3.up);
                    s.Tube(Chrome, Sculpt.Curve(6, V(q * .11f, Y, .3f), V(q * .13f, Y, .6f), V(q * .14f, Y, 1.1f), V(q * .115f, Y, 1.7f), V(q * .1f, Y, 2.1f)), .025f, 6);
                    // capacitors along the flanks, and the cables that feed the rails
                    s.Bottle(Gun, V(q * .3f, Y - .1f, -.5f), V(q * .3f, Y - .1f, .12f), .085f); s.Hoop(Copper, V(q * .3f, Y - .1f, -.33f), Fwd, .086f, .016f, 18, 6); s.Hoop(Copper, V(q * .3f, Y - .1f, -.05f), Fwd, .086f, .016f, 18, 6);
                    s.Tube(Rubber, Sculpt.Curve(5, V(q * .3f, Y - .1f, .1f), V(q * .32f, Y - .13f, .32f), V(q * .27f, Y - .1f, .56f), V(q * .19f, Y - .02f, .72f)), .03f, 8);
                    s.Tube(Rubber, Sculpt.Curve(5, V(q * .3f, Y - .1f, -.48f), V(q * .3f, Y - .07f, -.72f), V(q * .18f, Y, -.95f), V(q * .06f, Y, -1)), .026f, 8);
                }
                s.Tube(Teal, new[] { V(0, Y, .35f), V(0, Y, 1.2f), V(0, Y, 2.12f) }, t => Mathf.Lerp(.05f, .022f, t), 10);
            });
            w.cells = new MeshRenderer[6]; for (int i = 0; i < 6; i++) { int n = i; float z = .62f + i * .28f; w.cells[i] = Put("Coil " + i, r, V(0, Y, z), s => { float R = .235f - n * .014f; s.Hoop(Copper, V(0, 0, -.028f), Fwd, R, .026f); s.Hoop(Copper, V(0, 0, .028f), Fwd, R, .026f); }).GetComponentInChildren<MeshRenderer>(); }
            w.muzzles = new[] { V(0, Y, 2.4f) }; return w;
        }

        /// <summary>A heavy saw launcher: a bare toothed blade held between two mandibles, driven by a finned motor with bent exhausts.</summary>
        public static WeaponRig Ripsaw(WeaponRig w)
        {
            var r = w.root; const float Y = .6f;
            Put("Ripsaw", r, Vector3.zero, s =>
            {
                Base(s, .3f, Y - .06f, -.3f);
                // finned motor across the back
                var fins = new List<float> { -.34f, 0, -.34f, .1f, -.31f, .15f }; for (int i = 0; i < 6; i++) { float z = -.27f + i * .1f; fins.AddRange(new[] { z, .15f, z + .01f, .215f, z + .035f, .215f, z + .045f, .15f }); } fins.AddRange(new[] { .31f, .15f, .34f, .1f, .34f, 0 }); s.Lathe(Iron, V(0, Y + .03f, -.62f), Side, 26, fins.ToArray());
                for (int q = -1; q <= 1; q += 2) s.Lathe(Chrome, V(q * .33f, Y + .03f, -.62f), Quaternion.Euler(0, q * 90, 0), 18, 0, 0, 0, .11f, .04f, .1f, .07f, .06f, .08f, 0);
                // painted cowl flowing from the motor out over the back of the blade
                s.Shell(Amber, V(0, Y, 0), Fwd, 2.6f, 28, 5, new Vector4(-.88f, .06f, .14f, .07f), new Vector4(-.74f, .11f, .27f, .17f), new Vector4(-.5f, .15f, .33f, .16f), new Vector4(-.2f, .14f, .4f, .11f), new Vector4(.1f, .115f, .36f, .06f), new Vector4(.36f, .1f, .19f, .035f));
                s.Tube(Gun, Sculpt.Curve(6, V(0, Y + .2f, -.84f), V(0, Y + .3f, -.6f), V(0, Y + .275f, -.25f), V(0, Y + .17f, .1f), V(0, Y + .13f, .34f)), t => .02f + .055f * Mathf.Sin(t * Mathf.PI), 10);
                for (int q = -1; q <= 1; q += 2) for (int i = 0; i < 4; i++) { float z = -.6f + i * .14f; s.Tube(Gun, Sculpt.Curve(3, V(q * .13f, Y + .295f - i * .012f, z), V(q * .24f, Y + .255f - i * .008f, z + .05f), V(q * .335f, Y + .16f, z + .02f)), t => .008f + .02f * Mathf.Sin(t * Mathf.PI), 6); }
                s.Shell(Gun, V(0, Y, 0), Fwd, 2.4f, 24, 4, new Vector4(-.5f, -.1f, .16f, .06f), new Vector4(-.2f, -.13f, .25f, .07f), new Vector4(.3f, -.12f, .22f, .05f), new Vector4(.72f, -.1f, .1f, .035f));
                // spindle through the blade
                s.Lathe(Chrome, V(0, Y - .1f, .62f), Up, 20, 0, 0, 0, .1f, .19f, .1f, .22f, .13f, .26f, .13f, .29f, .09f, .3f, 0);
                for (int q = -1; q <= 1; q += 2)
                {
                    // mandibles: they sweep around the blade and hook inward at the front
                    s.Tube(Iron, Sculpt.Curve(7, V(q * .26f, Y - .06f, -.45f), V(q * .62f, Y - .07f, -.12f), V(q * .9f, Y - .06f, .42f), V(q * .86f, Y - .05f, 1.04f), V(q * .56f, Y - .04f, 1.46f), V(q * .3f, Y - .02f, 1.62f)), t => Mathf.Lerp(.11f, .016f, t * t * t) + .035f * Mathf.Sin(t * Mathf.PI), 12, .62f, Vector3.up);
                    for (int i = 0; i < 3; i++) { var c = V(q * (.8f - i * .13f), Y - .045f, 1.12f + i * .17f); var d = V(q * -.75f, .02f, -.55f + i * .1f).normalized; s.Tube(Edge, Sculpt.Curve(3, c, c + d * .1f, c + d * .17f + V(0, 0, .05f)), t => Mathf.Lerp(.045f, .006f, t), 8); } /* fangs */
                    s.Tube(Ember, Sculpt.Curve(6, V(q * .84f, Y + .045f, .1f), V(q * .9f, Y + .075f, .5f), V(q * .86f, Y + .07f, .98f)), .022f, 6);
                    for (int i = 0; i < 3; i++) { float a = (.12f + i * .3f); s.Ball(Chrome, V(q * (.55f + i * .07f), Y + .03f, -.24f + a * .4f), Vector3.one * .055f, 8); }
                    // bent exhausts and fuel lines
                    s.Tube(Chrome, Sculpt.Curve(6, V(q * .2f, Y + .14f, -.68f), V(q * .3f, Y + .3f, -.72f), V(q * .36f, Y + .36f, -.9f), V(q * .38f, Y + .37f, -1.12f)), .045f, 12); s.Lathe(Rubber, V(q * .38f, Y + .37f, -1.145f), Quaternion.LookRotation(V(q * -.05f, 0, 1)), 12, 0, 0, .004f, .036f, .01f, .036f, .01f, 0);
                    s.Tube(Rubber, Sculpt.Curve(5, V(q * .3f, Y - .02f, -.68f), V(q * .47f, Y - .1f, -.52f), V(q * .45f, Y - .12f, -.2f), V(q * .24f, Y - .12f, .02f)), .028f, 8);
                }
            });
            w.blade = Blade(r, .74f); w.blade.localPosition = V(0, Y + .02f, .62f); w.muzzles = new[] { V(0, .55f, 1.6f) }; return w;
        }

        /// <summary>The saw blade, one meter in radius before scaling: hooked teeth, curved vents, a heavy hub and a hot rim.</summary>
        public static Transform Blade(Transform parent, float radius)
        {
            var d = new GameObject("Blade").transform; d.SetParent(parent, false); var g = Put("Saw", d, Vector3.zero, s =>
            {
                const int T = 14; var line = new List<Vector2>(); Vector2 P(float a, float r) { return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
                for (int i = 0; i < T; i++) { float a = i * Mathf.PI * 2 / T, q = Mathf.PI * 2 / T; for (int k = 0; k < 6; k++) { float t = k / 5f; line.Add(P(a + q * t * .8f, .8f + .2f * t * t)); } line.Add(P(a + q * .84f, .9f)); line.Add(P(a + q * .9f, .82f)); }
                s.Plate(Edge, Vector3.zero, Up, line, .07f, .022f, .955f);
                for (int f = -1; f <= 1; f += 2) { s.Hoop(Ember, V(0, f * .034f, 0), Up, .7f, .018f, 32, 5); for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2 / 7; s.Tube(Gun, Sculpt.Curve(3, V(Mathf.Cos(a) * .34f, f * .032f, Mathf.Sin(a) * .34f), V(Mathf.Cos(a + .22f) * .47f, f * .032f, Mathf.Sin(a + .22f) * .47f), V(Mathf.Cos(a + .55f) * .59f, f * .032f, Mathf.Sin(a + .55f) * .59f)), t => .012f + .035f * Mathf.Sin(t * Mathf.PI), 6); } }
                s.Lathe(Gun, Vector3.zero, Up, 24, -.09f, 0, -.09f, .15f, -.06f, .24f, -.035f, .27f, .035f, .27f, .06f, .24f, .09f, .15f, .09f, 0); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * .4f; s.Ball(Chrome, V(Mathf.Cos(a) * .2f, .065f, Mathf.Sin(a) * .2f), Vector3.one * .06f, 8); }
            }); g.localScale = Vector3.one * radius; return d;
        }

        /// <summary>A sleek emitter: a drop-shaped body, a barrel wound in glowing tubing, and three curved prongs that spin around the lens while it burns.</summary>
        public static WeaponRig Laser(WeaponRig w)
        {
            var r = w.root; const float Y = .56f; /* Vehicle aims the laser from this height */
            Put("Laser", r, Vector3.zero, s =>
            {
                Base(s, .25f, Y - .02f, -.2f);
                s.Shell(Crimson, V(0, Y, 0), Fwd, 2.2f, 28, 5, new Vector4(-.95f, .06f, .03f, .03f), new Vector4(-.78f, .06f, .13f, .12f), new Vector4(-.42f, .03f, .235f, .215f), new Vector4(-.05f, .01f, .22f, .2f), new Vector4(.25f, 0, .14f, .14f), new Vector4(.36f, 0, .115f, .115f));
                // dark spine and belly
                s.Tube(Gun, Sculpt.Curve(6, V(0, Y + .13f, -.88f), V(0, Y + .23f, -.5f), V(0, Y + .22f, -.1f), V(0, Y + .13f, .26f)), t => .02f + .05f * Mathf.Sin(t * Mathf.PI), 10); s.Shell(Gun, V(0, Y, 0), Fwd, 2.2f, 20, 4, new Vector4(-.7f, -.06f, .06f, .06f), new Vector4(-.4f, -.12f, .17f, .12f), new Vector4(0, -.11f, .15f, .1f), new Vector4(.3f, -.05f, .06f, .06f));
                // rounded cooling fins, then the barrel
                var p = new List<float> { .3f, 0, .3f, .1f }; for (int i = 0; i < 5; i++) { float z = .36f + i * .062f, R = .17f - i * .008f; p.AddRange(new[] { z, .095f, z + .006f, R - .012f, z + .016f, R, z + .026f, R - .012f, z + .032f, .095f }); } p.AddRange(new[] { .7f, .08f, 1.16f, .07f, 1.2f, .1f, 1.26f, .125f, 1.34f, .13f, 1.4f, .115f, 1.42f, .095f, 1.42f, 0 }); s.Lathe(Iron, V(0, Y, 0), Fwd, 24, p.ToArray());
                for (int h = 0; h < 2; h++) { var c = new Vector3[44]; for (int i = 0; i < 44; i++) { float t = i / 43f, a = t * Mathf.PI * 5 + h * Mathf.PI; c[i] = V(Mathf.Cos(a) * (.098f - .008f * t), Y + Mathf.Sin(a) * (.098f - .008f * t), Mathf.Lerp(.7f, 1.18f, t)); } s.Tube(h == 0 ? Hot : Chrome, c, .016f, 6); }
                s.Ball(Hot, V(0, Y, 1.42f), V(.15f, .15f, .09f), 16); s.Hoop(Chrome, V(0, Y, 1.42f), Fwd, .095f, .018f, 24, 8);
                for (int q = -1; q <= 1; q += 2)
                {
                    s.Bottle(Chrome, V(q * .2f, Y + .1f, -.8f), V(q * .27f, Y + .06f, -.3f), .07f); s.Hoop(Hot, V(q * .235f, Y + .08f, -.55f), Quaternion.LookRotation(V(q * .07f, -.04f, .5f)), .07f, .013f, 18, 6);
                    s.Tube(Rubber, Sculpt.Curve(5, V(q * .27f, Y + .06f, -.32f), V(q * .32f, Y + .02f, -.02f), V(q * .24f, Y - .03f, .28f), V(q * .1f, Y - .02f, .5f)), .026f, 8); s.Tube(Rubber, Sculpt.Curve(5, V(q * .1f, .28f, -.12f), V(q * .2f, .3f, -.46f), V(q * .15f, Y - .08f, -.72f)), .028f, 8);
                }
            });
            w.spinner = Put("Laser crown", r, V(0, Y, 0), s =>
            {
                s.Hoop(Gun, V(0, 0, 1.3f), Fwd, .15f, .03f, 28, 8, 1.5f);
                for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3 + Mathf.PI / 2; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); s.Tube(Iron, Sculpt.Curve(6, d * .15f + V(0, 0, 1.26f), d * .215f + V(0, 0, 1.4f), d * .195f + V(0, 0, 1.56f), d * .115f + V(0, 0, 1.7f)), t => Mathf.Lerp(.042f, .012f, t * t), 10); s.Ball(Hot, d * .11f + V(0, 0, 1.705f), Vector3.one * .035f, 8); }
            });
            w.spinRate = 700; w.muzzles = new[] { V(0, Y, 1.6f) }; return w;
        }

        // ---------------------------------------------------------------- the other eleven, in the same style
        /// <summary>The dark mouth of a barrel: a black disc inside a rounded lip.</summary>
        static void Mouth(Sculpt s, string lip, Vector3 at, Quaternion rot, float r, float w, int seg = 22) { s.Hoop(lip, at, rot, r, w, seg, 8); s.Lathe(Rubber, at, rot, seg, -.02f, 0, -.02f, r, .004f, r * .96f, .004f, 0); }
        /// <summary>A low rounded turret for the guns that sit close to the roof.</summary>
        static void Dome(Sculpt s, float wide)
        {
            s.Lathe(Gun, Vector3.zero, Up, 30, 0, 0, 0, .43f, .03f, .46f, .07f, .46f, .1f, .42f, .14f, .36f, .18f, .34f, .18f, 0); s.Hoop(Chrome, V(0, .1f, 0), Up, .425f, .018f, 30, 6);
            s.Shell(Iron, V(0, .3f, 0), Fwd, 2.5f, 26, 4, new Vector4(-.56f, 0, .12f, .07f), new Vector4(-.46f, 0, wide * .75f, .14f), new Vector4(-.2f, .01f, wide, .19f), new Vector4(.1f, .01f, wide * .95f, .18f), new Vector4(.32f, 0, wide * .7f, .14f), new Vector4(.4f, 0, wide * .45f, .09f));
            s.Shell(Paint, V(0, .3f, 0), Fwd, 2.4f, 22, 4, new Vector4(-.5f, .08f, .06f, .03f), new Vector4(-.34f, .1f, wide * .56f, .1f), new Vector4(-.08f, .115f, wide * .68f, .11f), new Vector4(.16f, .1f, wide * .5f, .09f), new Vector4(.33f, .07f, .05f, .03f));
            for (int q = -1; q <= 1; q += 2) for (int i = 0; i < 3; i++) s.Ball(Chrome, V(q * (wide * .97f - i * i * .008f), .27f, -.26f + i * .17f), Vector3.one * .045f, 8);
        }

        static WeaponRig TwinGuns(WeaponRig w)
        {
            Put("Twin guns", w.root, Vector3.zero, s =>
            {
                Dome(s, .42f);
                for (int q = -1; q <= 1; q += 2)
                {
                    var p = V(q * .29f, .33f, 0); s.Lathe(Paint, p, Fwd, 20, .08f, 0, .08f, .09f, .13f, .125f, .3f, .13f, .5f, .12f, .56f, .095f, .56f, 0); var z = new List<float> { .5f, 0, .5f, .075f }; for (int i = 0; i < 5; i++) { float a = .62f + i * .1f; z.AddRange(new[] { a, .07f, a + .012f, .092f, a + .05f, .092f, a + .062f, .07f }); }
                    z.AddRange(new[] { 1.2f, .062f, 1.38f, .06f, 1.42f, .085f, 1.47f, .1f, 1.58f, .1f, 1.63f, .088f, 1.63f, 0 }); s.Lathe(Iron, p, Fwd, 20, z.ToArray()); Mouth(s, Chrome, p + V(0, 0, 1.632f), Fwd, .066f, .02f, 18); s.Hoop(Chrome, p + V(0, 0, .57f), Fwd, .092f, .018f);
                    s.Tube(Copper, Sculpt.Curve(6, V(q * .2f, .47f, -.3f), V(q * .4f, .55f, -.14f), V(q * .46f, .47f, .12f), V(q * .36f, .37f, .28f)), .045f, 8); // ammunition feed
                }
                s.Bottle(Gun, V(0, .3f, .3f), V(0, .3f, .72f), .06f);
            });
            w.muzzles = new[] { V(.29f, .33f, 1.67f), V(-.29f, .33f, 1.67f) }; return w;
        }
        static WeaponRig Cannon(WeaponRig w)
        {
            Put("Cannon", w.root, Vector3.zero, s =>
            {
                Dome(s, .44f); var p = V(0, .33f, 0);
                s.Lathe(Paint, p, Fwd, 28, .1f, 0, .1f, .17f, .16f, .22f, .3f, .235f, .5f, .215f, .66f, .17f, .7f, .14f, .7f, 0); s.Hoop(Chrome, p + V(0, 0, .7f), Fwd, .15f, .026f, 26, 8);
                s.Lathe(Iron, p, Fwd, 26, .65f, 0, .65f, .135f, 1.05f, .12f, 1.14f, .14f, 1.24f, .162f, 1.4f, .162f, 1.5f, .14f, 1.58f, .115f, 1.86f, .11f, 1.9f, .15f, 1.95f, .185f, 2.02f, .195f, 2.14f, .195f, 2.2f, .18f, 2.22f, .15f, 2.22f, 0);
                Mouth(s, Chrome, p + V(0, 0, 2.225f), Fwd, .128f, .034f, 24); s.Hoop(Copper, p + V(0, 0, 1.2f), Fwd, .155f, .016f, 24); s.Hoop(Copper, p + V(0, 0, 1.44f), Fwd, .155f, .016f, 24);
                for (int q = -1; q <= 1; q += 2) { s.Bottle(Chrome, V(q * .24f, .25f, .1f), V(q * .2f, .27f, .95f), .06f); s.Hoop(Gun, V(q * .215f, .262f, .62f), Fwd, .06f, .018f, 16); s.Tube(Rubber, Sculpt.Curve(5, V(q * .24f, .24f, .16f), V(q * .42f, .2f, .06f), V(q * .46f, .26f, -.2f), V(q * .32f, .34f, -.42f)), .028f, 8); }
            });
            w.muzzles = new[] { V(0, .33f, 2.27f) }; return w;
        }
        static WeaponRig Mortar(WeaponRig w)
        {
            Put("Mortar", w.root, Vector3.zero, s =>
            {
                Dome(s, .42f); var p = V(0, .33f, .22f); var r = Quaternion.LookRotation(V(0, .95f, .9f));
                s.Lathe(Gun, p, r, 28, -.3f, 0, -.29f, .08f, -.24f, .17f, -.12f, .25f, .04f, .285f, .2f, .27f, .2f, 0); s.Lathe(Paint, p, r, 28, .1f, 0, .1f, .285f, .16f, .31f, .34f, .315f, .54f, .285f, .66f, .24f, .7f, .2f, .7f, 0);
                s.Lathe(Iron, p, r, 28, .66f, 0, .66f, .205f, .98f, .205f, 1.06f, .24f, 1.14f, .29f, 1.22f, .3f, 1.27f, .28f, 1.27f, 0); Mouth(s, Chrome, p + r * V(0, 0, 1.275f), r, .235f, .04f, 28); s.Lathe(Ember, p, r, 20, 1.27f, 0, 1.27f, .13f, 1.284f, .11f, 1.286f, 0);
                s.Hoop(Copper, p + r * V(0, 0, .2f), r, .31f, .022f, 28); s.Hoop(Copper, p + r * V(0, 0, .58f), r, .28f, .022f, 28); s.Hoop(Chrome, p + r * V(0, 0, .82f), r, .21f, .022f, 26);
                for (int q = -1; q <= 1; q += 2) { s.Tube(Iron, Sculpt.Curve(6, V(q * .34f, .2f, -.3f), V(q * .42f, .42f, -.1f), V(q * .4f, .62f, .2f), V(q * .3f, .68f, .52f)), t => Mathf.Lerp(.08f, .055f, t), 10); s.Lathe(Chrome, V(q * .29f, .67f, .52f), Quaternion.Euler(0, q * 90, 0), 14, 0, 0, 0, .09f, .06f, .09f, .1f, .06f, .1f, 0); s.Bottle(Chrome, V(q * .2f, .36f, .5f), p + r * V(q * .22f, -.12f, .75f), .045f); }
            });
            w.muzzles = new[] { V(0, 1.28f, 1.12f) }; return w;
        }
        static WeaponRig Rotary(WeaponRig w)
        {
            Put("Rotary", w.root, Vector3.zero, s =>
            {
                Dome(s, .42f); s.Lathe(Gun, V(0, .34f, 0), Fwd, 26, .1f, 0, .1f, .17f, .16f, .225f, .3f, .235f, .38f, .2f, .4f, .16f, .4f, 0); s.Hoop(Chrome, V(0, .34f, .37f), Fwd, .205f, .022f, 26);
                // ribbed drum and its feed chute
                var z = new List<float> { -.2f, 0, -.2f, .14f, -.17f, .2f }; for (int i = 0; i < 5; i++) { float a = -.15f + i * .062f; z.AddRange(new[] { a, .2f, a + .012f, .22f, a + .034f, .22f, a + .046f, .2f }); } z.AddRange(new[] { .17f, .2f, .2f, .14f, .2f, 0 }); s.Lathe(Paint, V(.52f, .34f, -.12f), Side, 22, z.ToArray()); s.Lathe(Chrome, V(.7f, .34f, -.12f), Side, 14, 0, 0, 0, .07f, .05f, .06f, .06f, 0);
                s.Tube(Copper, Sculpt.Curve(6, V(.48f, .5f, -.04f), V(.42f, .62f, .1f), V(.24f, .6f, .24f), V(.1f, .5f, .3f)), .06f, 10); s.Bottle(Iron, V(-.36f, .32f, -.3f), V(-.36f, .32f, .22f), .1f);
            });
            w.spinner = Put("Rotary barrels", w.root, V(0, .34f, 0), s =>
            {
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var p = V(Mathf.Cos(a) * .13f, Mathf.Sin(a) * .13f, 0); s.Lathe(Iron, p, Fwd, 12, .3f, 0, .3f, .05f, 1.4f, .044f, 1.44f, .056f, 1.58f, .056f, 1.61f, .046f, 1.61f, 0); s.Lathe(Rubber, p, Fwd, 12, 1.6f, 0, 1.6f, .034f, 1.614f, .032f, 1.614f, 0); }
                s.Lathe(Gun, Vector3.zero, Fwd, 14, .3f, 0, .3f, .07f, 1.3f, .055f, 1.42f, .05f, 1.5f, .02f, 1.51f, 0); foreach (float z in new[] { .62f, 1.02f, 1.36f }) s.Lathe(Gun, Vector3.zero, Fwd, 24, z - .04f, 0, z - .04f, .17f, z - .025f, .195f, z + .025f, .195f, z + .04f, .17f, z + .04f, 0);
            });
            w.muzzles = new[] { V(0, .34f, 1.7f) }; return w;
        }
        /// <summary>The stand between a pair of launchers.</summary>
        static void Stand(Sculpt s)
        {
            s.Lathe(Gun, Vector3.zero, Up, 28, 0, 0, 0, .43f, .03f, .46f, .07f, .46f, .1f, .42f, .15f, .3f, .24f, .2f, .4f, .16f, .52f, .15f, .57f, .1f, .58f, 0); s.Hoop(Chrome, V(0, .1f, 0), Up, .425f, .018f, 30, 6); s.Lathe(Iron, V(0, .36f, 0), Side, 16, -.4f, 0, -.4f, .1f, .4f, .1f, .4f, 0);
            for (int q = -1; q <= 1; q += 2) s.Tube(Rubber, Sculpt.Curve(5, V(q * .1f, .52f, -.06f), V(q * .16f, .66f, -.16f), V(q * .32f, .64f, -.26f), V(q * .42f, .5f, -.32f)), .026f, 8);
        }
        static readonly float[] TubeX = { .36f, .53f, .7f }, TubeY = { .28f, .48f }; // where WeaponRig.Muzzle fires from
        static WeaponRig RocketPods(WeaponRig w)
        {
            Put("Rocket pods", w.root, Vector3.zero, s =>
            {
                Stand(s);
                for (int q = -1; q <= 1; q += 2)
                {
                    s.Shell(Paint, V(q * .53f, .38f, 0), Fwd, 3.2f, 28, 4, new Vector4(-.64f, 0, .14f, .1f), new Vector4(-.58f, 0, .235f, .18f), new Vector4(-.44f, 0, .285f, .225f), new Vector4(0, 0, .295f, .235f), new Vector4(.42f, 0, .29f, .23f), new Vector4(.54f, 0, .265f, .205f)); s.Shell(Gun, V(q * .53f, .38f, 0), Fwd, 3, 28, 2, new Vector4(.36f, 0, .3f, .24f), new Vector4(.4f, 0, .31f, .25f), new Vector4(.44f, 0, .3f, .24f)); s.Shell(Gun, V(q * .53f, .38f, 0), Fwd, 3.2f, 28, 2, new Vector4(-.34f, 0, .295f, .235f), new Vector4(-.24f, 0, .306f, .246f), new Vector4(-.14f, 0, .3f, .24f)); for (int i = 0; i < 3; i++) s.Bottle(Iron, V(q * .53f + (i - 1) * .12f, .615f, -.06f), V(q * .53f + (i - 1) * .12f, .615f, .3f), .03f, 8);
                    s.Lathe(Gun, V(q * .53f, .38f, 0), Fwd, 16, -.76f, 0, -.76f, .12f, -.7f, .1f, -.62f, .12f, -.62f, 0);
                    foreach (float x in TubeX) foreach (float y in TubeY) { var p = V(q * x, y, 0); s.Lathe(Gun, p, Fwd, 14, .5f, 0, .5f, .074f, .6f, .074f, .6f, 0); Mouth(s, Iron, p + V(0, 0, .6f), Fwd, .064f, .013f, 14); s.Lathe(Chrome, p, Fwd, 12, .59f, 0, .59f, .044f, .62f, .036f, .65f, .018f, .66f, 0); }
                }
            });
            return w;
        }
        static WeaponRig MissileRack(WeaponRig w)
        {
            Put("Missile rack", w.root, Vector3.zero, s =>
            {
                Stand(s);
                for (int q = -1; q <= 1; q += 2)
                {
                    foreach (float x in TubeX) foreach (float y in TubeY) { var p = V(q * x, y, 0); s.Lathe(Paint, p, Fwd, 16, -.56f, 0, -.55f, .04f, -.5f, .075f, -.42f, .088f, .5f, .088f, .54f, .08f, .54f, 0); s.Hoop(Gun, p + V(0, 0, .54f), Fwd, .076f, .014f, 16); s.Lathe(Ivory, p, Fwd, 12, .5f, 0, .5f, .055f, .6f, .055f, .6f, 0); s.Lathe(Crimson, p, Fwd, 12, .59f, 0, .59f, .056f, .64f, .05f, .7f, .032f, .74f, .01f, .745f, 0); }
                    foreach (float z in new[] { -.3f, .28f }) s.Shell(Gun, V(q * .53f, .38f, z), Fwd, 3.2f, 28, 2, new Vector4(-.05f, 0, .275f, .205f), new Vector4(-.03f, 0, .295f, .225f), new Vector4(.03f, 0, .295f, .225f), new Vector4(.05f, 0, .275f, .205f)); s.Tube(Iron, Sculpt.Curve(6, V(q * .3f, .62f, -.3f), V(q * .53f, .7f, -.12f), V(q * .53f, .7f, .1f), V(q * .3f, .62f, .28f)), .024f, 8);
                }
            });
            return w;
        }

        static WeaponRig Flamer(WeaponRig w)
        {
            const float Y = .52f; Put("Flamethrower", w.root, Vector3.zero, s =>
            {
                Base(s, .2f, Y, -.02f);
                for (int q = -1; q <= 1; q += 2)
                {
                    s.Lathe(Crimson, V(q * .25f, Y, -.95f), Fwd, 24, 0, 0, .01f, .07f, .05f, .14f, .12f, .19f, .2f, .205f, .66f, .205f, .74f, .19f, .8f, .14f, .84f, .07f, .85f, 0); s.Hoop(Chrome, V(q * .25f, Y, -.7f), Fwd, .207f, .014f, 24); s.Hoop(Chrome, V(q * .25f, Y, -.34f), Fwd, .207f, .014f, 24); s.Lathe(Copper, V(q * .25f, Y, -.12f), Fwd, 14, 0, 0, 0, .05f, .06f, .05f, .08f, .07f, .11f, .07f, .13f, .03f, .13f, 0);
                    s.Tube(Copper, Sculpt.Curve(6, V(q * .25f, Y, 0), V(q * .27f, Y + .06f, .16f), V(q * .2f, Y + .09f, .34f), V(q * .06f, Y + .03f, .5f)), .032f, 9); s.Tube(Chrome, Sculpt.Curve(5, V(q * .25f, Y + .19f, -.75f), V(q * .25f, Y + .29f, -.6f), V(q * .25f, Y + .29f, -.42f), V(q * .25f, Y + .19f, -.28f)), .02f, 7);
                }
                s.Lathe(Iron, V(0, Y, 0), Fwd, 24, -.05f, 0, -.05f, .09f, 0, .15f, .1f, .175f, .25f, .165f, .4f, .11f, .44f, .09f, .8f, .085f, 1.12f, .085f, 1.2f, .1f, 1.3f, .145f, 1.42f, .175f, 1.52f, .18f, 1.55f, .165f, 1.55f, 0); Mouth(s, Chrome, V(0, Y, 1.552f), Fwd, .15f, .022f, 24); s.Lathe(Ember, V(0, Y, 1.55f), Fwd, 18, 0, 0, 0, .08f, .012f, .06f, .014f, 0);
                for (int i = 0; i < 5; i++) s.Hoop(Gun, V(0, Y, .52f + i * .13f), Fwd, .1f, .022f, 20); s.Tube(Gun, Sculpt.Curve(6, V(0, Y - .15f, .1f), V(0, Y - .22f, .5f), V(0, Y - .22f, 1.1f), V(0, Y - .19f, 1.44f)), .024f, 8); s.Ball(Volt, V(0, Y - .185f, 1.47f), Vector3.one * .06f, 10);
            });
            w.muzzles = new[] { V(0, Y, 1.6f) }; return w;
        }
        static WeaponRig Tesla(WeaponRig w)
        {
            Put("Tesla coil", w.root, Vector3.zero, s =>
            {
                Base(s, .26f, .4f, 0); var z = new List<float> { .28f, 0, .28f, .26f }; for (int i = 0; i < 4; i++) { float a = .3f + i * .055f; z.AddRange(new[] { a, .2f, a + .014f, .265f - i * .012f, a + .034f, .265f - i * .012f, a + .046f, .2f }); } z.AddRange(new[] { .53f, .17f, 1.16f, .13f, 1.24f, .16f, 1.27f, .16f, 1.27f, 0 }); s.Lathe(Ivory, Vector3.zero, Up, 24, z.ToArray());
                var c = new Vector3[110]; for (int i = 0; i < 110; i++) { float t = i / 109f, a = t * Mathf.PI * 18; c[i] = V(Mathf.Cos(a) * Mathf.Lerp(.195f, .155f, t), Mathf.Lerp(.55f, 1.14f, t), Mathf.Sin(a) * Mathf.Lerp(.195f, .155f, t)); } s.Tube(Copper, c, .024f, 5);
                s.Hoop(Chrome, V(0, 1.33f, 0), Up, .27f, .085f, 32, 12); s.Lathe(Chrome, V(0, 1.33f, 0), Up, 24, -.03f, 0, -.03f, .24f, .03f, .24f, .03f, 0); s.Ball(Volt, V(0, 1.43f, 0), Vector3.one * .26f, 16);
                for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3 + Mathf.PI / 2; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); s.Tube(Iron, Sculpt.Curve(6, d * .36f + V(0, .12f, 0), d * .48f + V(0, .42f, 0), d * .47f + V(0, .8f, 0), d * .36f + V(0, 1.08f, 0)), t => Mathf.Lerp(.06f, .022f, t), 9); s.Ball(Volt, d * .345f + V(0, 1.11f, 0), Vector3.one * .08f, 10); s.Hoop(Ivory, d * .485f + V(0, .5f, 0), Up, .05f, .02f, 14); }
            });
            w.muzzles = new[] { V(0, 1.45f, 0) }; return w;
        }
        static WeaponRig Singularity(WeaponRig w)
        {
            var o = V(0, .52f, 0); var r = Quaternion.LookRotation(V(0, .616f, .788f)); Put("Singularity", w.root, Vector3.zero, s =>
            {
                Base(s, .33f, .56f, .02f);
                s.Lathe(Iron, o, r, 28, -.34f, 0, -.33f, .1f, -.27f, .2f, -.14f, .28f, .02f, .305f, .16f, .28f, .28f, .22f, .34f, .2f, .42f, .24f, .5f, .33f, .53f, .35f, .55f, .33f, .5f, .22f, .46f, 0);
                s.Hoop(Chrome, o + r * V(0, 0, .31f), r, .21f, .028f, 28); s.Hoop(Violet, o + r * V(0, 0, .54f), r, .325f, .022f, 32); s.Hoop(Violet, o + r * V(0, 0, .02f), r, .3f, .018f, 30); s.Ball(Nothing, o + r * V(0, 0, .78f), Vector3.one * .42f, 20);
                for (int q = -1; q <= 1; q += 2) { s.Bottle(Iron, o + r * V(q * .27f, -.06f, -.24f), o + r * V(q * .33f, -.06f, .3f), .07f); s.Tube(Rubber, Sculpt.Curve(5, V(q * .2f, .2f, -.24f), V(q * .32f, .34f, -.42f), V(q * .24f, .44f, -.42f), o + r * V(q * .12f, 0, -.28f)), .03f, 8); }
            });
            w.spinner = Put("Singularity claws", w.root, o, s =>
            {
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + Mathf.PI / 4; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); s.Tube(Iron, Sculpt.Curve(6, d * .3f + V(0, 0, .44f), d * .37f + V(0, 0, .64f), d * .33f + V(0, 0, .86f), d * .19f + V(0, 0, 1.02f)), t => Mathf.Lerp(.05f, .014f, t * t), 9); s.Ball(Violet, d * .18f + V(0, 0, 1.03f), Vector3.one * .045f, 8); }
                s.Hoop(Violet, V(0, 0, .78f), Quaternion.Euler(62, 0, 0), .27f, .012f, 32); s.Hoop(Violet, V(0, 0, .78f), Quaternion.Euler(0, 62, 0), .255f, .01f, 32);
            });
            w.spinner.localRotation = r; w.spinRate = 500; w.muzzles = new[] { V(0, 1.15f, .85f) }; return w;
        }
        static WeaponRig NailGun(WeaponRig w)
        {
            const float Y = .54f; Put("Nail gun", w.root, Vector3.zero, s =>
            {
                Base(s, .27f, Y - .04f, -.12f);
                s.Shell(Moss, V(0, Y, 0), Fwd, 2.5f, 26, 5, new Vector4(-.62f, .02f, .07f, .06f), new Vector4(-.52f, .03f, .18f, .16f), new Vector4(-.25f, .02f, .24f, .2f), new Vector4(.08f, .01f, .22f, .185f), new Vector4(.36f, 0, .14f, .13f), new Vector4(.44f, 0, .1f, .1f));
                s.Lathe(Iron, V(0, Y, 0), Fwd, 22, .4f, 0, .4f, .12f, .46f, .13f, .52f, .12f, .54f, .09f, .82f, .085f, .86f, .11f, .96f, .115f, 1.02f, .1f, 1.1f, .06f, 1.18f, .048f, 1.18f, 0); Mouth(s, Chrome, V(0, Y, 1.182f), Fwd, .034f, .014f, 14); for (int i = 0; i < 3; i++) s.Hoop(Copper, V(0, Y, .6f + i * .08f), Fwd, .092f, .016f, 20);
                // drum of nails hanging below, points outward
                var c = V(0, Y - .06f, .2f); s.Lathe(Gun, c, Side, 26, -.13f, 0, -.13f, .2f, -.1f, .24f, -.05f, .25f, .05f, .25f, .1f, .24f, .13f, .2f, .13f, 0); for (int q = -1; q <= 1; q += 2) { s.Lathe(Chrome, c + V(q * .12f, 0, 0), Quaternion.Euler(0, q * 90, 0), 16, 0, 0, 0, .08f, .03f, .07f, .05f, 0); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; s.Ball(Chrome, c + V(q * .13f, Mathf.Cos(a) * .15f, Mathf.Sin(a) * .15f), V(.03f, .05f, .05f), 8); } }
                // air tank with its hose and gauge
                s.Bottle(Chrome, V(0, Y + .27f, -.52f), V(0, Y + .27f, .12f), .1f, 18); s.Hoop(Moss, V(0, Y + .27f, -.36f), Fwd, .1f, .02f, 18); s.Hoop(Moss, V(0, Y + .27f, -.04f), Fwd, .1f, .02f, 18); s.Tube(Rubber, Sculpt.Curve(6, V(0, Y + .27f, .1f), V(0, Y + .28f, .3f), V(0, Y + .22f, .5f), V(0, Y + .08f, .56f)), .03f, 9); s.Lathe(Ivory, V(0, Y + .05f, -.59f), Quaternion.Euler(0, 180, 0), 16, 0, 0, 0, .06f, .03f, .06f, .036f, .05f, .036f, 0);
                for (int q = -1; q <= 1; q += 2) s.Tube(Iron, Sculpt.Curve(6, V(q * .22f, Y + .02f, .1f), V(q * .2f, Y + .06f, .5f), V(q * .15f, Y + .05f, .84f), V(q * .08f, Y + .02f, 1)), t => Mathf.Lerp(.035f, .02f, t), 8);
            });
            w.muzzles = new[] { V(0, Y, 1.2f) }; return w;
        }
        static WeaponRig TowHookGun(WeaponRig w)
        {
            const float Y = .62f; Put("Tow hook", w.root, Vector3.zero, s =>
            {
                Base(s, .25f, Y - .12f, 0);
                s.Shell(Cobalt, V(0, Y - .05f, 0), Fwd, 2.5f, 26, 5, new Vector4(-.36f, 0, .1f, .08f), new Vector4(-.24f, 0, .19f, .16f), new Vector4(.02f, .01f, .215f, .175f), new Vector4(.3f, .03f, .16f, .13f), new Vector4(.44f, .05f, .11f, .1f));
                // winch: a cable wound between two rounded flanges
                var d = V(0, Y - .1f, -.6f); s.Lathe(Gun, d, Side, 24, -.17f, 0, -.17f, .1f, .17f, .1f, .17f, 0); for (int i = 0; i < 6; i++) s.Hoop(Chrome, d + V(-.125f + i * .05f, 0, 0), Side, .2f - (i % 2) * .01f, .028f, 24); for (int q = -1; q <= 1; q += 2) { s.Lathe(Gun, d + V(q * .16f, 0, 0), Quaternion.Euler(0, q * 90, 0), 26, 0, 0, 0, .28f, .025f, .3f, .05f, .29f, .07f, .24f, .08f, .1f, .13f, .08f, .14f, 0); s.Tube(Iron, Sculpt.Curve(5, d + V(q * .27f, 0, 0), d + V(q * .29f, .02f, .22f), V(q * .24f, Y - .08f, -.2f), V(q * .17f, Y - .06f, .02f)), .045f, 9); }
                s.Tube(Chrome, Sculpt.Curve(6, d + V(0, .2f, .02f), d + V(0, .28f, .2f), V(0, Y + .12f, -.1f), V(0, Y + .05f, .25f)), .024f, 7);
                // launch tube and the harpoon in it
                s.Lathe(Iron, V(0, Y, 0), Fwd, 22, .3f, 0, .3f, .1f, .36f, .12f, .5f, .115f, .8f, .105f, .86f, .13f, .94f, .135f, .98f, .12f, .98f, 0); Mouth(s, Chrome, V(0, Y, .982f), Fwd, .1f, .02f, 22); s.Hoop(Copper, V(0, Y, .56f), Fwd, .115f, .02f, 22); s.Hoop(Copper, V(0, Y, .72f), Fwd, .112f, .02f, 22);
                s.Lathe(Chrome, V(0, Y, 0), Fwd, 16, .9f, 0, .9f, .045f, 1.3f, .042f, 1.34f, .07f, 1.4f, .075f, 1.46f, .055f, 1.54f, .028f, 1.6f, 0); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + Mathf.PI / 4; var q = V(Mathf.Cos(a), Mathf.Sin(a), 0); s.Tube(Edge, Sculpt.Curve(5, q * .05f + V(0, Y, 1.44f), q * .15f + V(0, Y, 1.42f), q * .21f + V(0, Y, 1.31f), q * .215f + V(0, Y, 1.18f)), t => Mathf.Lerp(.036f, .008f, t), 8); }
            });
            w.muzzles = new[] { V(0, Y, 1.6f) }; return w;
        }

        /// <summary>Builds any gun. The first six carry the car's own paint.</summary>
        public static WeaponRig Build(WeaponId id, Transform parent, Material paint = null)
        {
            var w = new WeaponRig { id = id, root = new GameObject("Weapon_" + id).transform }; w.root.SetParent(parent, false); hull = paint; hullU = (int)id < GameTuning.Base ? PackModel.PaintU(GameTuning.I.vehicles[(int)id].hullHex) : 0;
            switch (id)
            {
                case WeaponId.TwinGuns: return TwinGuns(w);
                case WeaponId.RocketPods: return RocketPods(w);
                case WeaponId.Cannon: return Cannon(w);
                case WeaponId.Mortar: return Mortar(w);
                case WeaponId.Rotary: return Rotary(w);
                case WeaponId.MissileRack: return MissileRack(w);
                case WeaponId.Flamer: return Flamer(w);
                case WeaponId.Ripsaw: return Ripsaw(w);
                case WeaponId.Tesla: return Tesla(w);
                case WeaponId.Railgun: return Railgun(w);
                case WeaponId.Laser: return Laser(w);
                case WeaponId.NailGun: return NailGun(w);
                case WeaponId.TowHook: return TowHookGun(w);
                default: return Singularity(w);
            }
        }
        static Material hull; static float hullU;
    }
}
