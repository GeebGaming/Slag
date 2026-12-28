using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Turns, sways or blinks a bit of distant scenery.</summary>
    public class Spinner : MonoBehaviour { public Vector3 rate; public float bob, blink; Vector3 home; Renderer r; float seed; void Start() { home = transform.localPosition; seed = Random.value * 9; r = GetComponent<Renderer>(); } void Update() { transform.Rotate(rate * Time.deltaTime, Space.Self); if (bob > 0) transform.localPosition = home + Vector3.up * Mathf.Sin(Time.time * .35f + seed) * bob; if (blink > 0 && r) r.enabled = Mathf.Repeat(Time.time + seed, blink) < blink * .35f; } }

    public partial class Arena
    {
        static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>(); Transform far; float edge;

        // ---- noise
        float P(float x, float y) { return Mathf.PerlinNoise(x + off, y + off * .7f); } float off;
        float Ridge(float x, float y) { float v = 0, a = .55f, w = 1; for (int i = 0; i < 5; i++) { float n = 1 - Mathf.Abs(P(x, y) * 2 - 1); n *= n; v += n * a * w; w = Mathf.Clamp01(n * 1.7f); x = x * 2.07f + 5.3f; y = y * 2.07f + 1.7f; a *= .5f; } return v; }
        float Hill(float x, float y) { return P(x, y) * .6f + P(x * 2.3f + 4, y * 2.3f) * .28f + P(x * 5.1f, y * 5.1f + 8) * .12f; }

        /// <summary>A ring of land around the arena. height(angle, radius, x, z) decides its shape.</summary>
        void Land(string name, float r0, float r1, int around, int deep, System.Func<float, float, float, float, float> height, Color low, Color rock, Color high, float snow, float bands, float thin, float maxHaze = .8f)
        {
            var v = new Vector3[(around + 1) * (deep + 1)]; var t = new int[around * deep * 6]; int k = 0;
            for (int d = 0; d <= deep; d++) for (int a = 0; a <= around; a++) { float an = (a % around) / (float)around * Mathf.PI * 2, r = Mathf.Lerp(r0, r1, Mathf.Pow(d / (float)deep, 1.25f)), x = Mathf.Cos(an) * r, z = Mathf.Sin(an) * r; v[d * (around + 1) + a] = new Vector3(x, height(an, r, x, z), z); }
            for (int d = 0; d < deep; d++) for (int a = 0; a < around; a++) { int i = d * (around + 1) + a; t[k++] = i; t[k++] = i + 1; t[k++] = i + around + 1; t[k++] = i + 1; t[k++] = i + around + 2; t[k++] = i + around + 1; }
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = t }; m.RecalculateNormals(); if (m.normals[around / 2].y < 0) { System.Array.Reverse(t); m.triangles = t; m.RecalculateNormals(); } var white = new Color[v.Length]; for (int i = 0; i < white.Length; i++) white[i] = Color.white; m.colors = white; m.RecalculateBounds();
            Scenery(name, m, Terrain(low, rock, high, snow, bands, thin, maxHaze), Vector3.zero, Quaternion.identity, true);
        }
        static Material Terrain(Color low, Color rock, Color high, float snow, float bands, float thin, float maxHaze) { var m = new Material(Resources.Load<Shader>("Shaders/Terrain")); m.SetColor("_Low", low); m.SetColor("_Rock", rock); m.SetColor("_High", high); m.SetFloat("_Snow", snow); m.SetFloat("_Bands", bands); m.SetFloat("_Thin", thin); m.SetFloat("_MaxHaze", maxHaze); return m; }
        GameObject Scenery(string n, Mesh mesh, Material mat, Vector3 at, Quaternion q, bool own = false) { var g = Geo.Obj(n, mesh, mat, far, at, q); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; if (own) g.AddComponent<DistrictMesh>().mesh = mesh; return g; }
        GameObject Part(Transform p, Mesh m, int rgb, Vector3 at, Vector3 size, Quaternion q, float glow = 0) { var g = Geo.Obj("Part", m, Assets.Flat(rgb, glow), p, at, q); g.transform.localScale = size; g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
        Transform Group(string n, Vector3 at, float yaw, float scale = 1) { var g = new GameObject(n).transform; g.SetParent(far, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0); g.localScale = Vector3.one * scale; return g; }
        static Mesh Cube { get { return Shape("cube", () => Geo.Box(Vector3.one)); } } static Mesh Tube { get { return Shape("tube", () => Geo.Cylinder(.5f, 1, 12)); } } static Mesh Cone { get { return Shape("cone", () => Geo.Cylinder(.5f, 1, 10, .02f)); } }
        static Mesh Shape(string k, System.Func<Mesh> f) { if (!shapes.TryGetValue(k, out var m) || !m) shapes[k] = m = f(); return m; }

        /// <summary>A ball pushed about by noise: boulders, tree crowns, the undersides of floating islands.</summary>
        static Mesh Lump(int seed, float rough, float flat = 1, bool facet = true)
        {
            return Shape("lump" + seed + "/" + rough + "/" + flat + facet, () =>
            {
                const int A = 14, B = 9; var g = new Vector3[A + 1, B + 1]; for (int a = 0; a <= A; a++) for (int b = 0; b <= B; b++) { float u = (a % A) * 6.2832f / A, w = b * Mathf.PI / B; var d = new Vector3(Mathf.Sin(w) * Mathf.Cos(u), Mathf.Cos(w), Mathf.Sin(w) * Mathf.Sin(u)); float n = Mathf.PerlinNoise(d.x * 1.6f + seed * 7.1f + 20, d.y * 1.6f + d.z * 1.3f + 20) * .65f + Mathf.PerlinNoise(d.x * 4 + 40, d.z * 4 + d.y * 3 + seed + 40) * .35f; g[a, b] = new Vector3(d.x, d.y * flat, d.z) * .5f * (1 + (n - .5f) * 2 * rough); }
                var v = new List<Vector3>(); var t = new List<int>(); void Tri(Vector3 x, Vector3 y, Vector3 z) { var n = Vector3.Cross(y - x, z - x); if (n.sqrMagnitude < 1e-9f) return; if (Vector3.Dot(n, x + y + z) < 0) { var k = y; y = z; z = k; } t.Add(v.Count); t.Add(v.Count + 1); t.Add(v.Count + 2); v.Add(x); v.Add(y); v.Add(z); }
                for (int a = 0; a < A; a++) for (int b = 0; b < B; b++) { Tri(g[a, b], g[a + 1, b], g[a + 1, b + 1]); Tri(g[a, b], g[a + 1, b + 1], g[a, b + 1]); } var m = new Mesh { name = "Lump" }; m.SetVertices(v); m.SetTriangles(t, 0); if (facet) m.RecalculateNormals(); else { var nr = new List<Vector3>(); foreach (var p in v) nr.Add(p.normalized); m.SetNormals(nr); } m.RecalculateBounds(); return m;
            });
        }
        float Rn(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        Vector3 Around(float a, float r, float y = 0) { return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }

        // ---- set pieces
        void Pylons(float a0, float r0, float a1, float r1, int n)
        {
            Vector3 prev = Vector3.zero; for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n; var at = Vector3.Lerp(Around(a0, r0), Around(a1, r1), t); if (at.magnitude < edge + 8) { prev = Vector3.zero; continue; } var dir = (Around(a1, r1) - Around(a0, r0)).normalized; var g = Group("Pylon", at, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg); for (int s = -1; s <= 1; s += 2) for (int f = -1; f <= 1; f += 2) Part(g, Cube, 0x5B6570, new Vector3(s * 1.5f, 14, f * 1.5f), new Vector3(.3f, 28.4f, .3f), Quaternion.Euler(f * -3.6f, 0, s * 3.6f)); for (int k = 0; k < 3; k++) Part(g, Cube, 0x5B6570, new Vector3(0, 19 + k * 4.5f, 0), new Vector3(13 - k * 3, .35f, .5f), Quaternion.identity); Part(g, Cube, 0xFF3B24, new Vector3(0, 30, 0), Vector3.one * .7f, Quaternion.identity, 4).AddComponent<Spinner>().blink = 2;
                if (prev != Vector3.zero) for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) { Vector3 o = Vector3.Cross(Vector3.up, dir) * s * (6 - k * 1.5f) + Vector3.up * (18.6f + k * 4.5f), last = prev + o; for (int q = 1; q <= 6; q++) { float u = q / 6f; var p = Vector3.Lerp(prev, at, u) + o - Vector3.up * 4 * u * (1 - u) * 3.2f; Part(far, Cube, 0x1B2026, (last + p) / 2, new Vector3(.12f, .12f, (p - last).magnitude), Quaternion.LookRotation(p - last)); last = p; } } prev = at;
            }
        }
        void Turbine(Vector3 at, float yaw, float h) { var g = Group("Wind turbine", at, yaw); Part(g, Geo.Cylinder(1.5f, 1, 12, .8f), 0xD8DDE0, Vector3.up * h / 2, new Vector3(1, h, 1), Quaternion.identity); Part(g, Cube, 0xD8DDE0, new Vector3(0, h, .6f), new Vector3(2.2f, 2.2f, 5), Quaternion.identity); var hub = new GameObject("Rotor").transform; hub.SetParent(g, false); hub.localPosition = new Vector3(0, h, 3.6f); Part(hub, Tube, 0xC9CED2, Vector3.zero, new Vector3(2, 1.2f, 2), Quaternion.Euler(90, 0, 0)); for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, 0, i * 120); Part(hub, Cube, 0xE4E8EA, q * new Vector3(0, h * .27f, 0), new Vector3(1.3f, h * .52f, .25f), q * Quaternion.Euler(0, 14, 0)); } hub.gameObject.AddComponent<Spinner>().rate = new Vector3(0, 0, Rn(20, 34)); Part(g, Cube, 0xFF3B24, new Vector3(0, h + 1.5f, -1), Vector3.one * .7f, Quaternion.identity, 4).AddComponent<Spinner>().blink = 2.4f; }
        void WaterTower(Vector3 at, float s) { var g = Group("Water tower", at, Rn(0, 360), s); for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward * 3.4f; Part(g, Cube, 0x5B5048, o + Vector3.up * 7, new Vector3(.5f, 14, .5f), Quaternion.identity); } Part(g, Tube, 0x9A5B42, Vector3.up * 17, new Vector3(10, 7, 10), Quaternion.identity); Part(g, Geo.Cylinder(5.4f, 2.6f, 14, .3f), 0x6E4232, Vector3.up * 21.7f, Vector3.one, Quaternion.identity); Part(g, Tube, 0x4A4038, Vector3.up * 13.3f, new Vector3(11, .4f, 11), Quaternion.identity); }
        void Silos(Vector3 at, float yaw, int n) { var g = Group("Silos", at, yaw); for (int i = 0; i < n; i++) { float h = Rn(16, 24); Part(g, Tube, 0xB5ADA0, new Vector3(i * 8.4f, h / 2, 0), new Vector3(8, h, 8), Quaternion.identity); Part(g, Geo.Cylinder(4.1f, 2.4f, 12, .4f), 0x7D766C, new Vector3(i * 8.4f, h + 1.2f, 0), Vector3.one, Quaternion.identity); } Part(g, Cube, 0x8A6A52, new Vector3(n * 4.2f, 6, 11), new Vector3(n * 8, 12, 11), Quaternion.identity); }
        void Stack(Vector3 at, float h, bool flare) { if (!flare) plumes.Add((at + Vector3.up * h, .9f)); var g = Group("Chimney", at, 0); Part(g, Geo.Cylinder(2.6f, 1, 14, 1.7f), 0xA59A90, Vector3.up * h / 2, new Vector3(1, h, 1), Quaternion.identity); for (int i = 0; i < 2; i++) Part(g, Tube, 0xA8442E, Vector3.up * h * (.82f + i * .1f), new Vector3(4.4f - i * .5f, 2.2f, 4.4f - i * .5f), Quaternion.identity); if (flare) { Part(g, Lump(3, .5f), 0xFF7A24, Vector3.up * (h + 2.4f), new Vector3(3, 6, 3), Quaternion.identity, 5).AddComponent<Spinner>().rate = new Vector3(0, 220, 0); } }
        void Cactus(Vector3 at, float s) { var g = Group("Cactus", at, Rn(0, 360), s); int c = 0x4E6B42; Part(g, Tube, c, Vector3.up * 2.4f, new Vector3(.9f, 4.8f, .9f), Quaternion.identity); Part(g, Lump(1, .1f), c, Vector3.up * 4.8f, Vector3.one * .9f, Quaternion.identity); for (int k = -1; k <= 1; k += 2) { float y = 2 + k * .4f; Part(g, Tube, c, new Vector3(k * .8f, y, 0), new Vector3(.55f, 1.3f, .55f), Quaternion.Euler(0, 0, 90)); Part(g, Tube, c, new Vector3(k * 1.4f, y + 1, 0), new Vector3(.55f, 2.1f, .55f), Quaternion.identity); } }
        /// <summary>Round-crowned tree. Solid ones get a trunk you can hit.</summary>
        void Tree(Vector3 at, float h, int leaf, bool solid = false)
        {
            var g = Group("Tree", at, Rn(0, 360)); if (Scene3D.On) { var o = Scene3D.Put("tree" + Pick3(at, 3), leaf, g, Vector3.zero, Quaternion.identity, !solid); o.transform.localScale = Vector3.one * h / 10; if (!solid) o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } else Part(g, Geo.Cylinder(h * .055f, 1, 8, h * .03f), 0x5C4632, Vector3.up * h * .3f, new Vector3(1, h * .6f, 1), Quaternion.identity); int n = 3 + rnd.Next(2); if (!Scene3D.On) for (int i = 0; i < n; i++) { float a = i * 2.2f; var p = Part(g, Lump(i + 2, .28f), District.Shade(leaf, .86f + i * .08f), new Vector3(Mathf.Cos(a) * h * .15f * (i > 0 ? 1 : 0), h * (.66f + i * .075f), Mathf.Sin(a) * h * .15f * (i > 0 ? 1 : 0)), Vector3.one * h * (.52f - i * .06f), Quaternion.identity); if (solid) p.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            if (solid) { var c = g.gameObject.AddComponent<CapsuleCollider>(); c.center = Vector3.up * h * .3f; c.radius = h * .055f; c.height = h * .6f; }
        }
        /// <summary>Chooses a model from the place it stands on, so the level's own dice stay untouched and a seed keeps its layout.</summary>
        static int Pick3(Vector3 at, int n) { return Mathf.Abs(Mathf.RoundToInt(at.x * 7.3f + at.z * 3.1f)) % n; }
        void Pine(Vector3 at, float h, int leaf) { var g = Group("Pine", at, Rn(0, 360)); if (Scene3D.On) { bool near = Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) < half + 12; var o = Scene3D.Put("pine" + Pick3(at, 2), leaf, g, Vector3.zero, Quaternion.identity, !near); o.transform.localScale = Vector3.one * h / 14; if (!near) o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return; } Part(g, Tube, 0x4E3C2C, Vector3.up * h * .1f, new Vector3(h * .06f, h * .2f, h * .06f), Quaternion.identity); for (int i = 0; i < 3; i++) Part(g, Cone, District.Shade(leaf, .85f + i * .1f), Vector3.up * h * (.32f + i * .22f), new Vector3(h * (.42f - i * .1f), h * .36f, h * (.42f - i * .1f)), Quaternion.identity); }
        void Rock(Vector3 at, float s, int rgb, bool solid)
        {
            int which = rnd.Next(5); var m = Scene3D.On ? Scene3D.Get("boulder" + which, !solid && s < 3) : Lump(which, .3f, .72f); var g = Geo.Obj("Boulder", m, Scene3D.On ? Scene3D.Paint(rgb) : Assets.Flat(rgb), transform, at + Vector3.up * s * .16f, Quaternion.Euler(Rn(-12, 12), Rn(0, 360), Rn(-12, 12))); g.transform.localScale = new Vector3(s * Rn(.85f, 1.2f), s, s * Rn(.85f, 1.2f)); if (solid) { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = Scene3D.On ? Scene3D.Get("boulder" + which, true) : m; c.convex = true; }
        }
        static Mesh tuft; static Mesh Tuft { get { return Shape("tuft", () => { var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i < 7; i++) { float a = i * .9f, l = .7f + i % 3 * .2f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = new Vector3(-d.z, 0, d.x) * .07f; int k = v.Count; v.Add(d * .08f - s); v.Add(d * .08f + s); v.Add(d * .42f * l + Vector3.up * l); t.AddRange(new[] { k, k + 2, k + 1, k, k + 1, k + 2 }); } var m = new Mesh { name = "Tuft" }; m.SetVertices(v); m.SetTriangles(t, 0); var n = new List<Vector3>(); foreach (var _ in v) n.Add(Vector3.up); m.SetNormals(n); m.RecalculateBounds(); return m; }); } }
        /// <summary>Scatters grass as a handful of merged meshes, so thousands of blades cost a few draw calls.</summary>
        void Grass(int count, int rgb, float size, System.Func<Vector3, bool> ok = null)
        {
            for (int tone = 0; tone < 3; tone++)
            {
                var cells = new Dictionary<int, List<CombineInstance>>(); for (int i = 0; i < count / 3; i++) { var p = new Vector3(Rn(-half + 1, half - 1), 0, Rn(-half + 1, half - 1)); if (OnTrack(p.x, p.z, .5f) || ok != null && !ok(p)) continue; int c = Mathf.FloorToInt((p.x + half) / 75) * 10 + Mathf.FloorToInt((p.z + half) / 75); if (!cells.TryGetValue(c, out var l)) cells[c] = l = new List<CombineInstance>(); float s = size * Rn(.6f, 1.3f); l.Add(new CombineInstance { mesh = Tuft, transform = Matrix4x4.TRS(p, Quaternion.Euler(0, Rn(0, 360), 0), new Vector3(s, s * Rn(.8f, 1.3f), s)) }); }
                foreach (var l in cells.Values) { var m = new Mesh { name = "Grass", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(l.ToArray()); var g = Geo.Obj("Grass", m, Assets.Flat(District.Shade(rgb, .82f + tone * .16f)), transform, Vector3.zero, Quaternion.identity); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.AddComponent<DistrictMesh>().mesh = m; }
            }
        }

        /// <summary>Welds everything that never moves into one mesh per material and area. Colliders stay where they are.</summary>
        void Weld()
        {
            var sets = new Dictionary<(Material, int, int, UnityEngine.Rendering.ShadowCastingMode), List<MeshFilter>>();
            foreach (var f in GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); if (!r || !r.enabled || !f.sharedMesh || r.sharedMaterial == null || r.sharedMaterial.renderQueue > 2400 || f.GetComponent<DistrictMesh>() || f.GetComponentInParent<Spinner>() || f.GetComponentInParent<Destructible>() || f.GetComponentInParent<WreckingBall>() || f.sharedMesh.subMeshCount > 1) continue;
                var p = r.bounds.center; var k = (r.sharedMaterial, Mathf.FloorToInt(p.x / 130), Mathf.FloorToInt(p.z / 130), r.shadowCastingMode); if (!sets.TryGetValue(k, out var l)) sets[k] = l = new List<MeshFilter>(); l.Add(f);
            }
            foreach (var kv in sets)
            {
                if (kv.Value.Count < 2) continue; var c = new CombineInstance[kv.Value.Count]; for (int i = 0; i < c.Length; i++) c[i] = new CombineInstance { mesh = kv.Value[i].sharedMesh, transform = transform.worldToLocalMatrix * kv.Value[i].transform.localToWorldMatrix };
                var m = new Mesh { name = "Welded", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(c); var g = Geo.Obj("Welded", m, kv.Key.Item1, transform, Vector3.zero, Quaternion.identity); g.GetComponent<MeshRenderer>().shadowCastingMode = kv.Key.Item4; g.AddComponent<DistrictMesh>().mesh = m; foreach (var f in kv.Value) { DestroyImmediate(f.GetComponent<MeshRenderer>()); DestroyImmediate(f); }
            }
        }

        // ---- the view beyond the walls
        void Backdrop()
        {
            far = new GameObject("Landscape").transform; far.SetParent(transform, false); off = rnd.Next(50) + 3.7f; edge = half * 1.42f; Color C(int c) { return District.Rgb(c); } float I(float a, float b, float v) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v)); }
            if (id == 0)
            {   // desert: layered mesas in front of a snow-capped range
                Land("Range", edge + 330, edge + 1000, 440, 34, (a, r, x, z) => I(edge + 330, edge + 640, r) * (30 + 330 * Ridge(x / 420, z / 420)) * (1 - .55f * I(edge + 760, edge + 1000, r)) - 4, C(0x7F796D), C(0x75706A), C(0x8C8A88), 215, .35f, .40f);
                Land("Mesas", edge + 105, edge + 420, 340, 16, (a, r, x, z) => { float n = Hill(x / 150, z / 150), m = I(.50f, .555f, n) * 34 + I(.60f, .64f, n) * 26; return (m + n * 9) * I(edge + 105, edge + 175, r) * (1 - .9f * I(edge + 370, edge + 420, r)) - 3; }, C(0x8A8273), C(0x8C6C5C), C(0x977C6E), 900, .9f, .5f);
                float w = Rn(0, 6.28f); for (int i = 0; i < 7; i++) Turbine(Around(w + i * .13f, edge + 60 + i % 2 * 34), Rn(-12, 12) + 90, Rn(38, 52)); Pylons(w + 1.7f, edge + 210, w + 3.6f, edge + 190, 12); for (int i = 0; i < 2; i++) WaterTower(Outside(Around(w + 2.6f + i * 1.6f, edge + 22), 14), Rn(1, 1.4f)); Silos(Around(w + 4.6f, edge + 36), Rn(0, 360), 4); for (int i = 0; i < 3; i++) Stack(Around(w + 5.1f + i * .07f, edge + 70), Rn(38, 60), i == 1);
                for (int i = 0; i < 26; i++) Cactus(Outside(Around(Rn(0, 6.28f), Rn(edge + 4, edge + 90)), 6), Rn(1.1f, 2.2f)); for (int i = 0; i < 40; i++) Rock(Outside(Around(Rn(0, 6.28f), Rn(edge + 2, edge + 110)), 12), Rn(3, 13), 0x84735F, false); Ledge(0x857A6C, 22); Grass(generated ? 2400 : 900, 0x8A7A4C, .7f);
            }
            else if (id == 1)
            {   // harbor: headlands on two sides, open water between them
                Land("Headlands", edge + 260, edge + 980, 440, 30, (a, r, x, z) => { float gap = I(-.25f, .25f, Mathf.Sin(a * 2 + off)); return I(edge + 260, edge + 520, r) * (16 + 250 * Ridge(x / 360, z / 360)) * gap - 14; }, C(0x55604C), C(0x5C5F5C), C(0x7B8084), 205, .1f, .42f);
                float w = Rn(0, 6.28f); Lighthouse(Around(w, edge + 120)); Bridge(Around(w + 1.5f, edge + 250), (w + 1.5f) * -Mathf.Rad2Deg); for (int i = 0; i < 4; i++) Ship(Around(w + 2.4f + i * .8f, Rn(edge + 70, edge + 210)), Rn(0, 360), Rn(.8f, 1.3f)); for (int i = 0; i < 9; i++) { var b = Group("Buoy", Outside(Around(Rn(0, 6.28f), Rn(edge, edge + 60), -3.4f), 4), 0); Part(b, Geo.Cylinder(1.2f, 1.2f, 10), 0xC23A2A, Vector3.up * .4f, Vector3.one, Quaternion.identity); Part(b, Cube, 0x39444F, Vector3.up * 2, new Vector3(.2f, 2.4f, .2f), Quaternion.identity); Part(b, Cube, 0xFF5030, Vector3.up * 3.3f, Vector3.one * .4f, Quaternion.identity, 5).AddComponent<Spinner>().blink = 1.6f; b.gameObject.AddComponent<Spinner>().bob = .4f; }
            }
            else if (id == 2 || id == 3)
            {   // city: wooded hills, then mountains, with a second skyline between
                Land("Mountains", edge + 380, edge + 1050, 440, 34, (a, r, x, z) => I(edge + 380, edge + 700, r) * (24 + 310 * Ridge(x / 400, z / 400)) * (1 - .5f * I(edge + 800, edge + 1050, r)) - 4, C(0x4C5640), C(0x5F5C5A), C(0x86868A), 200, .1f, .40f);
                Land("Hills", edge + 130, edge + 470, 300, 14, (a, r, x, z) => I(edge + 150, edge + 300, r) * (Hill(x / 170, z / 170) * 78 - 12) * I(-.2f, .6f, Mathf.Sin(a * 1.5f + off)) * (1 - I(edge + 400, edge + 470, r)) - 2, C(0x4A5A3C), C(0x5E5A4E), C(0x6A6658), 900, 0, .5f);
                int[] wall = { 0x4E5560, 0x5A5450, 0x454E58, 0x625C58 }; for (int i = 0; i < 46; i++) { float a = i / 46f * 6.2832f + Rn(-.05f, .05f), r = edge + Rn(95, 190), h = 40 + Mathf.Pow((float)rnd.NextDouble(), 2) * 130; var p = Around(a, r); art.Far(p, new Vector3(Rn(16, 30), h, Rn(16, 30)), wall[rnd.Next(4)]); if (h > 100) { var m = Group("Mast", p + Vector3.up * h, 0); Part(m, Cube, 0x39444F, Vector3.up * 9, new Vector3(.6f, 18, .6f), Quaternion.identity); Part(m, Cube, 0xFF3B24, Vector3.up * 18.4f, Vector3.one * 1.1f, Quaternion.identity, 5).AddComponent<Spinner>().blink = 2; } }
                float w = Rn(0, 6.28f); Bridge(Around(w, edge + 290), w * -Mathf.Rad2Deg); for (int i = 0; i < 46; i++) { float a = Rn(0, 6.28f), r = Rn(edge - 14, edge + 70); if (InShow(Around(a, r), 8)) continue; if (id == 2 && rnd.Next(2) == 0) Pine(Around(a, r), Rn(9, 17), 0x3E5238); else Tree(Around(a, r), Rn(8, 14), 0x55693F); } for (int i = 0; i < 3; i++) Billboard(Outside(Around(w + 2 + i * 1.7f, half + 16), 14) + Vector3.up * 16, i); if (id == 2) Ledge(0x66686C, 10);
            }
            else Valley();
        }
        /// <summary>Boulders along the inside of the wall, in clusters, leaving the driving line clear.</summary>
        void Ledge(int rgb, int n) { if (!generated) return; for (int i = 0; i < n; i++) { float t = Rn(-half + 16, half - 16), s = Rn(2.4f, 6); var p = Quaternion.Euler(0, rnd.Next(4) * 90, 0) * new Vector3(t, 0, half - s * .55f - .6f); if ((p - playerStart).magnitude < 22) continue; Rock(p, s, rgb, true); if (rnd.Next(2) == 0) Rock(p + Quaternion.Euler(0, Rn(0, 360), 0) * Vector3.forward * s * .7f, s * .45f, rgb, false); } }

        void Lighthouse(Vector3 at)
        {
            var g = Group("Lighthouse", at + Vector3.down * 4, 0); Part(g, Lump(2, .35f, .4f), 0x5C5F5E, Vector3.up * 1, new Vector3(34, 16, 30), Quaternion.identity); Part(g, Geo.Cylinder(4, 1, 16, 2.6f), 0xE8E4DA, Vector3.up * 22, new Vector3(1, 32, 1), Quaternion.identity); for (int i = 0; i < 2; i++) Part(g, Geo.Cylinder(3.75f - i * .55f, 4, 16, 3.55f - i * .55f), 0xA8382A, Vector3.up * (15 + i * 12), Vector3.one, Quaternion.identity); Part(g, Tube, 0x2A3038, Vector3.up * 38.4f, new Vector3(7, .7f, 7), Quaternion.identity); Part(g, Tube, 0xFFE2A8, Vector3.up * 40.6f, new Vector3(3.2f, 3.6f, 3.2f), Quaternion.identity, rig.Night || rig.headlights ? 6 : 1); Part(g, Cone, 0xA8382A, Vector3.up * 44, new Vector3(6, 3.4f, 6), Quaternion.identity);
            if (!rig.headlights) return; var s = new GameObject("Sweep").transform; s.SetParent(g, false); s.localPosition = Vector3.up * 40.6f; for (int k = 0; k < 2; k++) { var b = Beams.Sweep(s, 170, new Color(1, .93f, .74f)); b.transform.localRotation = Quaternion.Euler(0, k * 180, 0) * Quaternion.Euler(-90, 0, 0); b.transform.localPosition = Quaternion.Euler(0, k * 180, 0) * Vector3.forward * 85; } s.gameObject.AddComponent<Spinner>().rate = new Vector3(0, 26, 0);
        }
        void Ship(Vector3 at, float yaw, float s)
        {
            var g = Group("Cargo ship", at + Vector3.down * 4, yaw, s); plumes.Add((at + Vector3.down * 4 + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 26, -31) * s, .6f)); Part(g, Cube, 0x7A2E26, Vector3.up * 1.5f, new Vector3(13, 4, 74), Quaternion.identity); Part(g, Cube, 0x2A333D, Vector3.up * 5.5f, new Vector3(13.2f, 4.2f, 76), Quaternion.identity); Part(g, Cube, 0xD6D8D4, new Vector3(0, 14, -30), new Vector3(11, 13, 9), Quaternion.identity); Part(g, Cube, 0xFFD9A0, new Vector3(0, 18.6f, -25.4f), new Vector3(10, 1.2f, .2f), Quaternion.identity, rig.Night ? 2.5f : .4f); Part(g, Tube, 0xA8442E, new Vector3(0, 23, -31), new Vector3(3, 6, 3), Quaternion.identity);
            for (int z = 0; z < 4; z++) for (int x = -1; x <= 1; x++) { int n = 1 + rnd.Next(3); for (int k = 0; k < n; k++) Part(g, Cube, Cans[rnd.Next(Cans.Length)], new Vector3(x * 3.9f, 9.1f + k * 3.1f, -17 + z * 13), new Vector3(3.6f, 3, 12), Quaternion.identity); } g.gameObject.AddComponent<Spinner>().bob = .35f; Part(g, Cube, 0xFF3B24, new Vector3(0, 26.5f, -31), Vector3.one * .8f, Quaternion.identity, 5);
        }
        void Bridge(Vector3 at, float yaw)
        {
            var g = Group("Suspension bridge", at, yaw + 90); const float L = 330; int c = 0x9A4A38; Part(g, Cube, 0x4A4F55, Vector3.up * 22, new Vector3(L, 2, 11), Quaternion.identity); for (int s = -1; s <= 1; s += 2) { for (int f = -1; f <= 1; f += 2) Part(g, Cube, c, new Vector3(s * 85, 36, f * 5.6f), new Vector3(4, 84, 3), Quaternion.identity); for (int k = 0; k < 3; k++) Part(g, Cube, c, new Vector3(s * 85, 34 + k * 20, 0), new Vector3(3, 3, 10), Quaternion.identity); Part(g, Cube, 0xFF3B24, new Vector3(s * 85, 79, 0), Vector3.one * 1.4f, Quaternion.identity, 5).AddComponent<Spinner>().blink = 2.2f; }
            for (int f = -1; f <= 1; f += 2) { Vector3 prev = Vector3.zero; for (int i = 0; i <= 44; i++) { float x = (i / 44f - .5f) * L, u = Mathf.Abs(x) < 85 ? x / 85 : (Mathf.Abs(x) - 165) / 80; float y = Mathf.Abs(x) < 85 ? 30 + 46 * u * u : 24 + 52 * u * u; var p = new Vector3(x, y, f * 5.6f); if (i > 0) { Part(g, Cube, c, (p + prev) / 2, new Vector3(.8f, .8f, (p - prev).magnitude + .2f), Quaternion.LookRotation(p - prev)); if (i % 2 == 0 && y > 26) Part(g, Cube, c, new Vector3(x, (y + 22) / 2, f * 5.6f), new Vector3(.25f, y - 22, .25f), Quaternion.identity); } if (i % 4 == 0 && rig.headlights) Part(g, Cube, 0xFFD08A, new Vector3(x, 24.2f, f * 5), Vector3.one * .9f, Quaternion.identity, 4); prev = p; } }
        }
        static readonly string[] Ads = { "EAT AT\nROADKILL", "USED CARS\nBARELY BURNT", "LANDLORD\nFOR MAYOR" };
        void Billboard(Vector3 at, int i)
        {
            var g = Group("Billboard", at, Mathf.Atan2(-at.x, -at.z) * Mathf.Rad2Deg); for (int s = -1; s <= 1; s += 2) Part(g, Cube, 0x39444F, new Vector3(s * 6, 6, -.6f), new Vector3(.7f, 12, .7f), Quaternion.identity); int[] col = { 0x8E2F24, 0x2C5670, 0x6A5A2A }; Part(g, Cube, 0x2A3038, Vector3.up * 14.5f, new Vector3(20.6f, 8.6f, .7f), Quaternion.identity); Part(g, Cube, col[i % 3], new Vector3(0, 14.5f, .4f), new Vector3(20, 8, .2f), Quaternion.identity, rig.headlights ? .8f : 0);
            var t = new GameObject("Ad").AddComponent<TextMesh>(); t.transform.SetParent(g, false); t.transform.localPosition = new Vector3(0, 14.5f, .56f); t.transform.localRotation = Quaternion.Euler(0, 180, 0); t.text = Ads[i % 3]; t.font = Assets.Display; t.fontSize = 90; t.characterSize = .27f; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.lineSpacing = .8f; t.color = new Color(1, .95f, .84f); var sm = new Material(Resources.Load<Shader>("Shaders/SignText")) { mainTexture = t.font.material.mainTexture }; t.GetComponent<MeshRenderer>().sharedMaterial = sm;
        }
    }
}
