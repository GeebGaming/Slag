using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlagBowl
{
    /// <summary>
    /// The look of every arena, brought over from Deadlock: solid colors, hard edges, real geometry instead of textures.
    /// Thousands of small boxes are collected here and baked into a few meshes per color and area.
    /// </summary>
    public partial class District
    {
        public const int Amber = 0xF9AF39, Steel = 0x344052, Glass = 0x1E3347, Chalk = 0xD4D2BD, Curb = 0x838689, Fire = 0xFF6630, Night = 0x293441;
        public static readonly int[] Walls = { 0x52627B, 0xA56548, 0x58787A, 0xA5A69E }, Trim = { 0xE59339, 0xDCD1AE, 0x49D5C9, 0xDB5F36 };
        class Batch { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector4> f = new List<Vector4>(); public List<Color32> c = new List<Color32>(); public List<int> t = new List<int>(); public int stuff; }
        readonly Dictionary<(int, int, int, int), Batch> groups = new Dictionary<(int, int, int, int), Batch>();
        /// <summary>Building outlines for the radar: centre x, z, width, depth, yaw.</summary>
        public readonly List<(Vector2 at, Vector2 size, float yaw)> plan = new List<(Vector2, Vector2, float)>();
        readonly System.Random rnd; public float glow; public int wet = -1;
        /// <summary>Rounds the edges of everything built from here on (Soft.Bevel).</summary>
        public bool soft;
        /// <summary>Where modelled pieces go; null means blocks only.</summary>
        public Transform models;

        public District(System.Random r) { rnd = r; }
        public static Color Rgb(int c) { return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
        public static int Hex(Color c) { Color32 q = c; return q.r << 16 | q.g << 8 | q.b; }
        public static int Shade(int c, float k) { return Hex(Color.Lerp(k < 1 ? Color.black : Color.white, Rgb(c), k < 1 ? k : 2 - k)); }

        static readonly Vector3[] Face = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        /// <summary>One box. level 0 casts shadows; level 1 is small trim that does not.</summary>
        public void Piece(Vector3 at, Vector3 size, Quaternion rot, int rgb, int level = 0, float light = 0)
        {
            int stuff = size.y < .07f && (rot * Vector3.up).y > .999f ? 0 : masonry && light <= 0 && rgb != Glass && Scene3D.On ? 2 : Stuff(rgb, light); /* paint and patches on the ground do not rust */
            var key = (rgb, level * 3 + stuff, Mathf.RoundToInt(light * 10), Mathf.FloorToInt((at.x + 480) / 80) * 100 + Mathf.FloorToInt((at.z + 480) / 80)); if (!groups.TryGetValue(key, out var b)) groups[key] = b = new Batch { stuff = stuff }; var h = size / 2;
            float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z)); if (soft && thin > (level > 0 ? .2f : .08f)) { float bev = Mathf.Min(thin * .3f, .28f); Soft.Bevel(b.v, b.n, b.t, at, size, rot, bev, at.y - h.y < .02f); if (b.stuff > 0) for (int a = 0; a < 3; a++) for (int s = 0; s < 8; s++) Mark(b, a, (s & 1) * 2 - 1, (s >> 1 & 1) * 2 - 1, (s >> 2) * 2 - 1, h, bev, at); return; }
            for (int f = 0; f < 6; f++)
            {
                if (f == 1 && at.y - h.y < .02f) continue; // nobody sees the underside
                if (f > 1 && h.y < .07f && at.y < .25f) continue; // paint and patches: their thin edges only sparkle in the distance
                Vector3 n = Face[f], u = f < 2 ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u); Vector3 P(float a, float c) { var q = n + u * a + w * c; return at + rot * new Vector3(q.x * h.x, q.y * h.y, q.z * h.z); } int i = b.v.Count;
                b.v.Add(P(-1, -1)); b.v.Add(P(1, -1)); b.v.Add(P(1, 1)); b.v.Add(P(-1, 1)); if (b.stuff > 0) { int ax = f < 2 ? 1 : f < 4 ? 0 : 2; for (int k = 0; k < 4; k++) { var g = n + u * (k == 1 || k == 2 ? 1 : -1) + w * (k > 1 ? 1 : -1); Mark(b, ax, g.x, g.y, g.z, h, 0, at); } } var wn = rot * n; for (int k = 0; k < 4; k++) b.n.Add(wn); b.t.Add(i); b.t.Add(i + 1); b.t.Add(i + 2); b.t.Add(i); b.t.Add(i + 2); b.t.Add(i + 3);
            }
        }
        /// <summary>Tells the shader where a point sits on its own face, so edges can chip and rain can run down from the top. Sides keep height in y.</summary>
        static void Mark(Batch b, int axis, float x, float y, float z, Vector3 h, float r, Vector3 at)
        {
            float hu = axis == 0 ? h.z : h.x, hv = axis == 1 ? h.z : h.y, su = axis == 0 ? z : x, sv = axis == 1 ? z : y; hu = Mathf.Max(hu - r, .001f); hv = Mathf.Max(hv - r, .001f); b.f.Add(new Vector4(su * hu, sv * hv, hu, hv));
            b.c.Add(new Color32(255, (byte)(axis == 1 ? 255 : 0), (byte)(b.stuff == 1 ? 0 : 128), (byte)(Mathf.Abs(Mathf.Sin(at.x * 12.99f + at.z * 78.23f + at.y * 37.7f)) * 255)));
        }
        public void Box(float x, float y, float z, float w, float h, float d, int rgb, int level = 0, float light = 0) { Piece(new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.identity, rgb, level, light); }

        public void Bake(Transform parent)
        {
            foreach (var g in groups)
            {
                var go = new GameObject("District batch"); go.transform.SetParent(parent, false); var m = new Mesh { name = "District", indexFormat = IndexFormat.UInt32 }; m.SetVertices(g.Value.v); m.SetNormals(g.Value.n); if (g.Value.stuff > 0) { m.SetUVs(1, g.Value.f); m.SetColors(g.Value.c); } m.SetTriangles(g.Value.t, 0); m.RecalculateBounds(); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<DistrictMesh>().mesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = wet >= 0 && Near(g.Key.Item1, wet) ? Assets.Flat(g.Key.Item1, 0, .3f) : Assets.Flat(g.Key.Item1, g.Key.Item3 / 10f); r.shadowCastingMode = g.Key.Item2 < 3 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            groups.Clear();
        }

        /// <summary>Road color or one of its patch shades.</summary>
        static bool Near(int a, int b) { Color x = Rgb(a), y = Rgb(b); return Mathf.Abs(x.r / Mathf.Max(.01f, y.r) - x.g / Mathf.Max(.01f, y.g)) < .05f && Mathf.Abs(x.b / Mathf.Max(.01f, y.b) - x.g / Mathf.Max(.01f, y.g)) < .05f && Mathf.Abs(x.g - y.g) < .06f; }

        // ---- parts. base is the centre of the footprint on the ground.
        /// <summary>Amber and steel divider, Deadlock's signature cover piece.</summary>
        public void Stripes(Vector3 at, Vector3 s, Quaternion q)
        {
            bool alongX = s.x >= s.z; float len = alongX ? s.x : s.z; if (Scene3D.On && models && s.y > .7f && s.y < 2 && Mathf.Min(s.x, s.z) > .6f && Mathf.Min(s.x, s.z) < 1.8f) { int k = Mathf.Max(1, Mathf.RoundToInt(len / 2.7f)); for (int i = 0; i < k; i++) { float o = (i + .5f) * len / k - len / 2; var g = Scene3D.Put("krail", Amber, models, at + q * (alongX ? new Vector3(o, -s.y / 2, 0) : new Vector3(0, -s.y / 2, o)), alongX ? q * Quaternion.Euler(0, 90, 0) : q); g.transform.localScale = new Vector3(Mathf.Min(s.x, s.z) / 1.08f, s.y / 1.33f, len / k / 2.98f); } return; } int n = Mathf.Max(3, Mathf.RoundToInt(len / 1.1f)); float w = len / n;
            for (int i = 0; i < n; i++) { float o = (i + .5f) * w - len / 2; Piece(at + q * (alongX ? new Vector3(o, 0, 0) : new Vector3(0, 0, o)), alongX ? new Vector3(w, s.y, s.z) : new Vector3(s.x, s.y, w), q, i % 2 == 0 ? Steel : Amber); }
            if (s.y > .5f) Piece(at + Vector3.up * (s.y / 2 + .04f), new Vector3(s.x + .12f, .1f, s.z + .12f), q, Chalk, 1);
        }

        /// <summary>Deck or platform: body, buttresses, kerb and a dashed warning edge.</summary>
        public void Slab(Vector3 at, Vector3 s, Quaternion q, int rgb)
        {
            Piece(at, s, q, rgb); float top = s.y / 2; Piece(at + Vector3.up * (top - .28f), new Vector3(s.x + .26f, .3f, s.z + .26f), q, Steel, 1); Piece(at - Vector3.up * (top - .2f), new Vector3(s.x + .3f, .4f, s.z + .3f), q, Shade(rgb, .62f), 1);
            for (int side = 0; side < 4; side++)
            {
                bool x = side < 2; float sg = side % 2 == 0 ? 1 : -1, len = x ? s.x : s.z, off = (x ? s.z : s.x) / 2; int n = Mathf.Max(2, Mathf.RoundToInt(len / 4));
                for (int i = 0; i <= n; i++) { float o = -len / 2 + len * i / n; o = Mathf.Clamp(o, -len / 2 + .25f, len / 2 - .25f); var p = x ? new Vector3(o, -.2f, sg * (off + .06f)) : new Vector3(sg * (off + .06f), -.2f, o); Piece(at + q * p, x ? new Vector3(.42f, s.y - .5f, .2f) : new Vector3(.2f, s.y - .5f, .42f), q, Shade(rgb, .74f), 1); }
                for (float o = -len / 2 + 1; o < len / 2 - .5f; o += 2.4f) { var p = x ? new Vector3(o, top + .012f, sg * (off - .28f)) : new Vector3(sg * (off - .28f), top + .012f, o); Piece(at + q * p, x ? new Vector3(1.3f, .03f, .26f) : new Vector3(.26f, .03f, 1.3f), q, Amber, 1); }
            }
        }

        public void Container(Vector3 p, Quaternion q, int rgb)
        {
            const float W = 3.2f, H = 3.2f, L = 12; var c = p + Vector3.up * H / 2; int dark = Shade(rgb, .68f), lite = Shade(rgb, 1.12f); Piece(c, new Vector3(W - .2f, H - .2f, L - .2f), q, rgb);
            for (int s = -1; s <= 1; s += 2)
            {
                for (float z = -5.2f; z <= 5.21f; z += .8f) Piece(c + q * new Vector3(s * (W / 2 - .06f), 0, z), new Vector3(.12f, H - .55f, .36f), q, lite, 1);
                for (int e = -1; e <= 1; e += 2) { Piece(c + q * new Vector3(s * (W / 2 - .12f), 0, e * (L / 2 - .12f)), new Vector3(.26f, H, .26f), q, dark); Piece(c + q * new Vector3(s * (W / 2 - .1f), e * (H / 2 - .12f), 0), new Vector3(.22f, .24f, L), q, dark, 1); Piece(c + q * new Vector3(0, s * (H / 2 - .12f), e * (L / 2 - .1f)), new Vector3(W, .24f, .22f), q, dark, 1); }
                Piece(c + q * new Vector3(s * .45f, 0, L / 2), new Vector3(.09f, H - .5f, .1f), q, Chalk, 1); Piece(c + q * new Vector3(s * 1.0f, 0, L / 2), new Vector3(.09f, H - .5f, .1f), q, Chalk, 1);
            }
            for (float z = -4.8f; z <= 4.9f; z += 1.6f) Piece(c + q * new Vector3(0, H / 2 - .07f, z), new Vector3(W - .5f, .1f, .5f), q, lite, 1);
        }

        /// <summary>Street tower with shopfront, awnings, window bands, pilasters, sign and rooftop plant.</summary>
        bool masonry;
        public void Building(float x, float z, float w, float d, float h, int style)
        {
            int wall = Walls[style], trim = Trim[style]; plan.Add((new Vector2(x, z), new Vector2(w, d), 0)); masonry = true;
            Box(x, h / 2, z, w, h, d, wall); Box(x, .09f, z, w + 4, .18f, d + 4, Curb); Box(x, h, z, w + .6f, .65f, d + .6f, Steel); Box(x, 3.62f, z, w + .9f, .26f, d + .9f, trim, 0, glow > 1 ? glow * .5f : 0); Box(x, h + 1.1f, z, w * .3f, 2, d * .36f, Curb);
            for (int k = 0; k < 3; k++) Box(x, h + 2.3f, z + (k - 1) * d * .11f, w * .32f, .5f, d * .06f, Steel, 1); Box(x - w * .3f, h + 2, z + d * .28f, .16f, 4.4f, .16f, Steel, 1); Box(x - w * .3f, h + 4.3f, z + d * .28f, .34f, .34f, .34f, Fire, 1, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                float sx = x + w * .5f * s, fz = z + d * .5f * s; Box(x, 1.8f, fz, w * .78f, 2.9f, .24f, Glass); Box(sx, 1.8f, z, .24f, 2.9f, d * .78f, Glass);
                for (int f = 0; f < 5; f++) { Box(x + w * .22f, .6f + f * .5f, fz + s * .16f, w * .24f, .12f, .1f, Curb, 1); Box(sx + s * .16f, .6f + f * .5f, z - d * .22f, .1f, .12f, d * .24f, Curb, 1); }
                for (int f = 0; f < 3; f++) { float o = (f - 1) * w * .27f; Piece(new Vector3(x + o, 3.2f, fz + s * .75f), new Vector3(w * .2f, .1f, 1.5f), Quaternion.Euler(s * 14, 0, 0), f % 2 == 0 ? trim : Chalk, 1); }
                for (float y = 5.6f; y < h - 1.2f; y += 3.7f)
                {
                    Box(x, y, fz, w - 1.6f, 1.8f, .16f, Glass); Box(sx, y, z, .16f, 1.8f, d - 1.6f, Glass); Box(x, y - 1.15f, fz + s * .08f, w - 1.2f, .16f, .3f, Shade(wall, .7f), 1); Box(sx + s * .08f, y - 1.15f, z, .3f, .16f, d - 1.2f, Shade(wall, .7f), 1);
                    for (float a = -w / 2 + 2.6f; a < w / 2 - 1.5f; a += 3) if (rnd.Next(100) < 34) { bool on = rnd.Next(3) > 0; Box(x + a, y, fz + s * .1f, 2.1f, 1.55f, .1f, on ? Bulb() : 0x2A3A48, 1, on ? glow * Dim() : 0); }
                    for (float a = -d / 2 + 2.6f; a < d / 2 - 1.5f; a += 3) if (rnd.Next(100) < 34) { bool on = rnd.Next(3) > 0; Box(sx + s * .1f, y, z + a, .1f, 1.55f, 2.1f, on ? Bulb() : 0x26343F, 1, on ? glow * Dim() : 0); }
                }
                for (float a = -w / 2 + 1.1f; a < w / 2; a += 3) Box(x + a, h * .5f + 2, fz, .3f, h - 4, .34f, Steel, 1); for (float a = -d / 2 + 1.1f; a < d / 2; a += 3) Box(sx, h * .5f + 2, z + a, .34f, h - 4, .3f, Steel, 1);
                if (h > 14) { Box(sx - s * 1.5f, h * .62f, fz + s * .75f, .34f, h * .42f, 1.3f, trim, 1, glow); Box(sx - s * 1.5f, h * .62f, fz + s * .75f, .42f, h * .42f + .4f, .9f, Steel, 1); }
            }
            masonry = false;
        }

        int Bulb() { int k = rnd.Next(10); return k < 6 ? 0xFFB870 : k < 8 ? 0xFFD9A8 : 0xBFD6F5; }
        float Dim() { return rnd.Next(3) == 0 ? .9f : .35f; }

        /// <summary>Cheap tower for the skyline beyond the walls.</summary>
        public void Far(Vector3 p, Vector3 s, int rgb)
        {
            bool was = soft; soft = false; // too far off to see an edge
            Box(p.x, p.y + s.y / 2, p.z, s.x, s.y, s.z, rgb, 1); Box(p.x, p.y + s.y + .6f, p.z, s.x * .5f, 1.6f, s.z * .5f, Shade(rgb, .75f), 1); float side = p.x > 0 ? -1 : 1, front = p.z > 0 ? -1 : 1;
            for (float y = 5; y < s.y - 2; y += 4.2f) { Box(p.x, p.y + y, p.z + front * s.z / 2, s.x - 2, 1.9f, .3f, Glass, 1); Box(p.x + side * s.x / 2, p.y + y, p.z, .3f, 1.9f, s.z - 2, Glass, 1); if (rnd.Next(2) == 0) Box(p.x + (rnd.Next(5) - 2) * s.x * .17f, p.y + y, p.z + front * (s.z / 2 + .1f), s.x * .15f, 1.6f, .3f, Bulb(), 1, glow * Dim()); if (rnd.Next(2) == 0) Box(p.x + side * (s.x / 2 + .1f), p.y + y, p.z + (rnd.Next(5) - 2) * s.z * .17f, .3f, 1.6f, s.z * .15f, Bulb(), 1, glow * Dim()); }
            soft = was;
        }

        public void Post(float x, float z, float h, int bulb, float light)
        {
            if (Scene3D.On && models) { bool tall = h > 11; var g = Scene3D.Put(tall ? "lamp14" : "lamp9", 0x4A535E, models, new Vector3(x, 0, z), Quaternion.Euler(0, 0, 0)); g.transform.localScale = new Vector3(1, h / (tall ? 14 : 9), 1); for (int s = -1; s <= 1; s += 2) Box(x + s * 1.1f, h - .13f, z, .9f, .06f, .55f, bulb, 1, light); return; }
            Box(x, .4f, z, .7f, .8f, .7f, Steel); Box(x, h / 2, z, .24f, h, .24f, Steel); Box(x, h, z, 2.6f, .16f, .3f, Steel, 1); for (int s = -1; s <= 1; s += 2) Box(x + s * 1.1f, h - .16f, z, .9f, .16f, .55f, bulb, 1, light);
        }

        /// <summary>Dashed lane with pale edge lines, running along x or z.</summary>
        public void Lane(float x, float z, float len, bool alongX, float half)
        {
            for (float t = -len / 2 + 3; t < len / 2 - 1; t += 7) Box(alongX ? x + t : x, .03f, alongX ? z : z + t, alongX ? 3.6f : .26f, .03f, alongX ? .26f : 3.6f, Amber, 1);
            for (int s = -1; s <= 1; s += 2) Box(alongX ? x : x + s * half, .03f, alongX ? z + s * half : z, alongX ? len : .16f, .03f, alongX ? .16f : len, Chalk, 1);
        }
        public void Crossing(float x, float z, bool alongX) { for (int k = -3; k <= 3; k++) Box(alongX ? x : x + k * 1.6f, .034f, alongX ? z + k * 1.6f : z, alongX ? 3 : .95f, .03f, alongX ? .95f : 3, Chalk, 1); }

        /// <summary>Breaks up large ground with slightly different slabs.</summary>
        public void Patches(float half, int rgb, int count)
        {
            for (int i = 0; i < count; i++) { float w = 5 + rnd.Next(16), d = 5 + rnd.Next(16); Box((float)(rnd.NextDouble() * 2 - 1) * (half - w / 2), .004f + i % 5 * .003f, (float)(rnd.NextDouble() * 2 - 1) * (half - d / 2), w, .012f, d, Shade(rgb, .9f + rnd.Next(5) * .045f), 1); }
        }
    }

    /// <summary>Frees a baked mesh with its arena, since the arena is rebuilt for every fight.</summary>
    public class DistrictMesh : MonoBehaviour { public Mesh mesh; void OnDestroy() { if (!mesh) return; if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); } }
}
