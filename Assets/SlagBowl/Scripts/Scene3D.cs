using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// Modelled props and arena pieces: Resources/Scenery/(name).bytes, written by Tools/Cars/make.sh from scenery.py. Each file holds a full copy and a light one.
    /// Only looks come from here: colliders, weights and everything that breaks stay with the code that builds the prop. Scene3D.On = false shows the old block shapes (for before and after pictures).
    /// </summary>
    public static class Scene3D
    {
        public static bool On = true;
        public static Mesh Get(string name, bool light = false) { return light || Perf.Low ? PackModel.SceneMesh(name, true) : Both(name); }
        /// <summary>A prop smaller than this many pixels is drawn from its light copy, where nobody can tell them apart.</summary>
        const float FarPixels = 90;
        static readonly Dictionary<string, Mesh> both = new Dictionary<string, Mesh>();
        /// <summary>The full and the light copy in one mesh. Unity picks one by its size on screen, so a far prop costs a third.</summary>
        static Mesh Both(string name)
        {
            if (both.TryGetValue(name, out var m) && m) return m; var a = PackModel.SceneMesh(name, false); var b = PackModel.SceneMesh(name, true); if (!a || !b || b.GetIndexCount(0) > a.GetIndexCount(0) * .75f) return a;
            var v = new List<Vector3>(a.vertices); int n = v.Count; v.AddRange(b.vertices); var no = new List<Vector3>(a.normals); no.AddRange(b.normals); var uv = new List<Vector2>(a.uv); uv.AddRange(b.uv); var c = new List<Color32>(a.colors32); c.AddRange(b.colors32); var t = new List<int>(a.triangles); int full = t.Count; foreach (int i in b.triangles) t.Add(i + n);
            m = new Mesh { name = a.name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(no); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.lodCount = 2; m.SetLod(0, 0, new MeshLodRange((uint)0, (uint)full)); m.SetLod(0, 1, new MeshLodRange((uint)full, (uint)(t.Count - full)));
            m.lodSelectionCurve = new Mesh.LodSelectionCurve { lodSlope = 4, lodBias = 1 + 4 * Mathf.Log(FarPixels * 2, 2) }; m.bounds = a.bounds; return both[name] = m; /* the 2 is this project's LOD bias */
        }
        /// <summary>One material per paint colour. Everything else a model is made of (steel, wood, rubber) sits in the same small palette, so a whole prop is one draw.</summary>
        public static Material Paint(int rgb)
        {
            if (paints.TryGetValue(rgb, out var m) && m) return m; m = new Material(PackModel.Mat("e73329", Assets.Weather(District.Rgb(rgb)))) { name = "Scenery " + rgb.ToString("X6") };
            var t = Object.Instantiate((Texture2D)m.GetTexture("_BaseMap")); for (int i = 0; i < 16; i++) { var c = t.GetPixel(i, 1); c.a = .2f; t.SetPixel(i, 1, c); } t.Apply(); m.SetTexture("_BaseMap", t); return paints[rgb] = m; /* stone, leaves and old steel are dull; cars are not */
        }
        static readonly Dictionary<int, Material> paints = new Dictionary<int, Material>();
        public static GameObject Put(string name, int rgb, Transform parent, Vector3 at, Quaternion q, bool light = false)
        {
            var g = new GameObject("Model " + name); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = q; g.AddComponent<MeshFilter>().sharedMesh = Get(name, light); g.AddComponent<MeshRenderer>().sharedMaterial = Paint(rgb); return g;
        }
        /// <summary>Gives a barrel or box from a hand-made set piece the modelled look, sized to its own collider.</summary>
        public static void Reskin(Destructible d)
        {
            if (!On || d.target || d.depot) return; var c = d.GetComponentInChildren<Collider>(); if (!c) return; var t = d.transform; Bounds b = default; bool any = false;
            foreach (var f in d.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh) continue; var m = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = t.InverseTransformPoint(f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1)))); if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); } }
            if (!any) return; foreach (var r in d.GetComponentsInChildren<MeshRenderer>()) r.enabled = false; string name = d.explosive ? "barrel" : "crate"; var k = Get(name).bounds.size; var g = Put(name, 0xD8392A, t, new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.identity); g.transform.localScale = new Vector3(b.size.x / k.x, b.size.y / k.y, b.size.z / k.z);
        }
    }

    public partial class District
    {
        /// <summary>What a colour is made of, for wear: 0 nothing, 1 painted steel that rusts, 2 concrete that chips and stains.</summary>
        static int Stuff(int rgb, float light) { if (!Scene3D.On || light > 0 || rgb == Glass || rgb == Amber && light > 0) return 0; Color.RGBToHSV(Rgb(rgb), out _, out float s, out float v); return s < .24f && v > .36f ? 2 : 1; }

        /// <summary>A lattice mast or girder filling the given box: four corner angles, cross braces and gusset plates.</summary>
        public void Lattice(Vector3 at, Vector3 s, Quaternion q, int rgb)
        {
            int ax = s.y >= s.x && s.y >= s.z ? 1 : s.x > s.z ? 0 : 2, b = (ax + 1) % 3, c = (ax + 2) % 3; float len = s[ax], w = s[b], d = s[c], leg = Mathf.Clamp(Mathf.Min(w, d) * .13f, .1f, .3f), br = leg * .55f; int n = Mathf.Max(2, Mathf.RoundToInt(len / Mathf.Max(1.1f, (w + d) * .5f))); float step = len / n; int dark = Shade(rgb, .72f);
            Vector3 V(float x, float y, float z) { var r = Vector3.zero; r[ax] = x; r[b] = y; r[c] = z; return r; }
            for (int i = -1; i <= 1; i += 2) for (int k = -1; k <= 1; k += 2) Piece(at + q * V(0, i * (w - leg) / 2, k * (d - leg) / 2), V(len, leg, leg), q, rgb);
            for (int side = 0; side < 4; side++)
            {
                bool f = side < 2; float sg = side % 2 == 0 ? 1 : -1, span = (f ? w : d) - leg, off = sg * ((f ? d : w) - leg) / 2; Vector3 U(float x, float y) { return f ? V(x, y, off) : V(x, off, y); }
                for (int i = 0; i < n; i++)
                {
                    float x0 = -len / 2 + i * step; Vector3 p0 = U(x0 + leg / 2, (i & 1) == 0 ? -span / 2 : span / 2), p1 = U(x0 + step - leg / 2, (i & 1) == 0 ? span / 2 : -span / 2), dir = p1 - p0; var outw = f ? V(0, 0, 1) : V(0, 1, 0);
                    Piece(at + q * ((p0 + p1) / 2), new Vector3(br, br, dir.magnitude), q * Quaternion.LookRotation(dir, outw), rgb, w > 1.2f ? 0 : 1);
                    if (i > 0) { var bar = U(x0, 0); Piece(at + q * bar, f ? V(br, span, br) : V(br, br, span), q, rgb, 1); for (int e = -1; e <= 1; e += 2) Piece(at + q * (U(x0, e * (span / 2 - leg * .4f)) + (f ? V(0, 0, sg * leg * .35f) : V(0, sg * leg * .35f, 0))), f ? V(leg * 2.4f, leg * 1.6f, .05f) : V(leg * 2.4f, .05f, leg * 1.6f), q, dark, 1); }
                }
            }
            for (int e = -1; e <= 1; e += 2) Piece(at + q * V(e * (len / 2 - leg * .3f), 0, 0), V(leg * .6f, w + .12f, d + .12f), q, dark); if (ax == 1 && at.y - len / 2 < .3f) Piece(at + q * V(-len / 2 + .22f, 0, 0), V(.5f, w + .7f, d + .7f), q, Curb);
        }

        /// <summary>Kerbs, chevrons and the lip painted on a jump ramp. Origin as in RampFrame.</summary>
        public void RampPaint(Vector3 at, Vector3 s, Quaternion q)
        {
            float w = s.x, h = s.y, len = s.z, sl = Mathf.Sqrt(h * h + len * len); var slope = q * Quaternion.Euler(-Mathf.Atan2(h, len) * Mathf.Rad2Deg, 0, 0); Vector3 On(float x, float t) { return at + q * new Vector3(x, h * t, (t - .5f) * len) + slope * Vector3.up * .025f; }
            for (int e = -1; e <= 1; e += 2) { Piece(On(e * (w / 2 - .14f), .5f), new Vector3(.28f, .12f, sl), slope, Chalk, 1); for (float t = .2f; t < .92f; t += 2.6f / sl) Piece(On(e * w * .14f, t), new Vector3(w * .36f, .03f, .42f), slope * Quaternion.Euler(0, e * 32, 0), Amber, 1); } Piece(On(0, 1 - .22f / sl), new Vector3(w, .05f, .4f), slope, Fire, 1);
        }
        /// <summary>A ramp of a set piece you can drive under: plate, side beams and cross ribs, nothing standing on the ground.</summary>
        public void RampPlate(Vector3 at, Vector3 s, Quaternion q, int rgb)
        {
            float w = s.x, h = s.y, len = s.z, sl = Mathf.Sqrt(h * h + len * len); var slope = q * Quaternion.Euler(-Mathf.Atan2(h, len) * Mathf.Rad2Deg, 0, 0); var mid = at + q * new Vector3(0, h / 2, 0); Vector3 P(float x, float y, float z) { return mid + slope * new Vector3(x, y, z); }
            Piece(P(0, -.08f, 0), new Vector3(w, .16f, sl), slope, rgb); for (int e = -1; e <= 1; e += 2) Piece(P(e * (w / 2 - .1f), -.36f, 0), new Vector3(.2f, .44f, sl), slope, 0x4B5058); int n = Mathf.Max(2, Mathf.RoundToInt(sl / 2.2f)); for (int i = 0; i <= n; i++) Piece(P(0, -.32f, (i / (float)n - .5f) * (sl - .3f)), new Vector3(w - .3f, .32f, .14f), slope, 0x6E4A38, 1); for (int i = 1; i < n; i++) Piece(P(0, .004f, (i / (float)n - .5f) * sl), new Vector3(w - .3f, .02f, .07f), slope, 0x1B2027, 1);
        }
        /// <summary>A wall of ribbed sheet steel in a frame.</summary>
        public void SheetWall(Vector3 at, Vector3 s, Quaternion q, int rgb)
        {
            bool x = s.x >= s.z; float len = x ? s.x : s.z, th = x ? s.z : s.x; Vector3 V(float a, float y, float b) { return x ? new Vector3(a, y, b) : new Vector3(b, y, a); } Piece(at, V(len - .1f, s.y - .1f, th - .16f), q, rgb); int n = Mathf.RoundToInt(len / .55f), dark = Shade(rgb, .7f);
            for (int e = -1; e <= 1; e += 2) { for (int i = 0; i < n; i++) Piece(at + q * V(((i + .5f) / n - .5f) * (len - .4f), 0, e * (th / 2 - .06f)), V(.27f, s.y - .5f, .12f), q, Shade(rgb, 1.08f), 1); Piece(at + q * V(e * (len / 2 - .11f), 0, 0), V(.22f, s.y, th), q, dark); Piece(at + q * V(0, e * (s.y / 2 - .11f), 0), V(len, .22f, th), q, dark); }
        }
        /// <summary>The open steel frame under a jump ramp. Origin: bottom centre, rising toward +z.</summary>
        public void RampFrame(Vector3 at, Vector3 s, Quaternion q, int rgb)
        {
            float w = s.x, h = s.y, len = s.z, sl = Mathf.Sqrt(h * h + len * len), ang = Mathf.Atan2(h, len) * Mathf.Rad2Deg; var slope = q * Quaternion.Euler(-ang, 0, 0); Vector3 P(float x, float y, float z) { return at + q * new Vector3(x, y, z); } int frame = 0x4B5058, rust = 0x6E4A38; var up = slope * Vector3.up;
            Piece(P(0, h / 2, 0) - up * .085f, new Vector3(w, .16f, sl), slope, rgb); int seams = Mathf.Max(2, Mathf.RoundToInt(sl / 2.2f)); for (int i = 1; i < seams; i++) { float t = i / (float)seams; Piece(P(0, h * t, (t - .5f) * len) + up * .004f, new Vector3(w - .3f, .02f, .07f), slope, 0x1B2027, 1); }
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (w / 2 - .1f); Piece(P(x, .1f, .05f), new Vector3(.18f, .2f, len - .5f), q, frame, 1); Piece(P(x, h / 2, 0) - up * .26f, new Vector3(.16f, .2f, sl - 1), slope, frame, 1); int n = Mathf.Max(2, Mathf.RoundToInt(len / 2.3f)); float px = 0, ph = 0;
                for (int i = 1; i <= n; i++) { float t = i / (float)n, z = (t - .5f) * len - (i == n ? .1f : 0), y = h * t - .3f; if (y > .25f) { Piece(P(x, y / 2, z), new Vector3(.17f, y, .17f), q, frame, 1); if (ph > 0) { Vector3 a = new Vector3(x, .15f, px), b = new Vector3(x, y - .1f, z), d = b - a; Piece(at + q * ((a + b) / 2), new Vector3(.09f, .09f, d.magnitude), q * Quaternion.LookRotation(d), rust, 1); } ph = y; } px = z; }
            }
            for (int e = -1; e <= 1; e += 2) { Vector3 a = new Vector3(-e * (w / 2 - .2f), .2f, len / 2 - .12f), b = new Vector3(e * (w / 2 - .2f), h - .4f, len / 2 - .12f), d = b - a; Piece(at + q * ((a + b) / 2), new Vector3(.12f, .12f, d.magnitude), q * Quaternion.LookRotation(d, Vector3.forward), rust, 1); } Piece(P(0, .1f, len / 2 - .1f), new Vector3(w - .3f, .2f, .18f), q, frame, 1); Piece(P(0, h - .32f, len / 2 - .1f), new Vector3(w - .3f, .24f, .18f), q, frame, 1);
        }
    }
}

namespace SlagBowl
{
    public partial class Arena
    {
        /// <summary>Hand-made set pieces are plain cubes in their prefab. Here every cube that does not break hands its place to a proper built piece. Colliders are not touched.</summary>
        void Redress(Transform piece)
        {
            foreach (var r in piece.GetComponentsInChildren<MeshRenderer>())
            {
                var f = r.GetComponent<MeshFilter>(); if (!r.enabled || !f || !f.sharedMesh || f.sharedMesh.name != "Cube" || r.GetComponentInParent<Destructible>()) continue; var t = r.transform; string m = r.sharedMaterial.name; int rgb = District.Hex(r.sharedMaterial.GetColor("_BaseColor"));
                var at = transform.InverseTransformPoint(t.position); var q = Quaternion.Inverse(transform.rotation) * t.rotation; var s = t.lossyScale; float pitch = -Mathf.DeltaAngle(0, q.eulerAngles.x), big = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); r.enabled = false;
                if (pitch > 4 && s.y < 1)
                {   // a tilted slab is a ramp: its top face runs from the foot to the lip
                    var up = q * Vector3.up * s.y / 2; Vector3 foot = at + up - q * Vector3.forward * s.z / 2, lip = at + up + q * Vector3.forward * s.z / 2; var flat = Vector3.ProjectOnPlane(lip - foot, Vector3.up); var o = (foot + lip) / 2; o.y = foot.y; var size = new Vector3(s.x, lip.y - foot.y, flat.magnitude); var yaw = Quaternion.LookRotation(flat); art.RampPlate(o, size, yaw, 0x52627A); art.RampPaint(o, size, yaw);
                }
                else if (t.name == "Container") { bool x = s.x > s.z; var g = Scene3D.Put("container", rgb, transform, at + Vector3.down * s.y / 2, q * Quaternion.Euler(0, x ? 90 : 0, 0)); g.transform.localScale = new Vector3((x ? s.z : s.x) / 3.2f, s.y / 3.2f, (x ? s.x : s.z) / 12); }
                else if (m == "Hazard" && s.y > .3f) art.Stripes(at, s, q);
                else if ((m == "Rust" || m == "Container") && s.y > 2 && Mathf.Min(s.x, s.z) < 3) art.SheetWall(at, s, q, rgb);
                else if (m != "Dark" && s.y > .5f && Mathf.Min(s.x, s.z) > .7f) art.Slab(at, s, q, m == "Concrete" ? Tint(concrete) : rgb);
                else art.Piece(at, s, q, rgb);
            }
        }
    }
}
