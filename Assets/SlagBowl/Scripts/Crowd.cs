using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlagBowl
{
    /// <summary>Keeps the fans' clock: they bounce gently, and go wild for a few seconds after something big blows up.
    /// The bouncing itself is done by the Crowd shader, so this costs next to nothing.</summary>
    public class Crowd : MonoBehaviour
    {
        static float wild, clock; static int frame = -1; static readonly int WildId = Shader.PropertyToID("_CrowdWild"), TimeId = Shader.PropertyToID("_CrowdTime");
        /// <summary>0 to 1: how excited the stands are.</summary>
        public static float Wild { get { return wild; } }
        public static void Cheer(float amount) { wild = Mathf.Clamp01(Mathf.Max(wild, amount)); }
        void OnEnable() { wild = 0; Shader.SetGlobalFloat(WildId, 0); }
        void Update()
        {
            if (frame == Time.frameCount) return; frame = Time.frameCount; float dt = Time.deltaTime; wild = Mathf.MoveTowards(wild, 0, dt * .22f); clock = Mathf.Repeat(clock + dt * (1 + wild * .8f), 3600);
            Shader.SetGlobalFloat(WildId, wild); Shader.SetGlobalFloat(TimeId, clock);
        }

        // ---- the fans
        static Mesh bean, cone, board;
        class Part { public Vector3[] v, n; public int[] t; }
        static Part Read(Mesh m) { return new Part { v = m.vertices, n = m.normals, t = m.triangles }; }
        /// <summary>A smooth bean about 1.9 m tall standing on the origin: the whole body of a fan.</summary>
        static Mesh Bean()
        {
            if (bean) return bean; const int A = 7; float[] y = { 0, .45f, 1.05f, 1.6f, 1.9f }, r = { .42f, .62f, .56f, .36f, 0 }; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int b = 0; b < y.Length; b++) for (int a = 0; a < A; a++) { float u = a * 6.2832f / A; var d = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u)); v.Add(d * r[b] + Vector3.up * y[b]); n.Add((d * (b == 4 ? 0 : 1) + Vector3.up * (b - 1) * .45f).normalized); }
            for (int b = 0; b < y.Length - 1; b++) for (int a = 0; a < A; a++) { int i = b * A + a, j = b * A + (a + 1) % A; t.Add(i); t.Add(i + A); t.Add(j); if (b < y.Length - 2) { t.Add(j); t.Add(i + A); t.Add(j + A); } }
            bean = new Mesh { name = "Fan" }; bean.SetVertices(v); bean.SetNormals(n); bean.SetTriangles(t, 0); return bean;
        }
        static readonly int[] Shirts = { 0xE8503A, 0xF2B233, 0x3E8FD6, 0x46B98A, 0xEDE6D6, 0x9A62C9, 0xF07F3C, 0x58C7D9, 0xD94C7C, 0x7C8894 };

        /// <summary>Gathers one block of fans and turns them into a single mesh.</summary>
        public class Block
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<Vector4> k = new List<Vector4>(); readonly List<Vector2> side = new List<Vector2>(); readonly List<int> t = new List<int>(); public int Fans;
            void Add(Part p, Vector3 at, Quaternion q, Vector3 size, float lift, Color32 col, Vector4 beat, Vector2 s)
            {
                int o = v.Count; for (int i = 0; i < p.v.Length; i++) { var l = Vector3.Scale(p.v[i], size) + Vector3.up * lift; v.Add(at + q * l); n.Add(q * p.n[i]); c.Add(col); beat.x = l.y; k.Add(beat); side.Add(s); }
                foreach (int i in p.t) t.Add(o + i);
            }
            Part body, hat, sign;
            /// <summary>One fan at a seat, facing along q. Some wear a traffic cone, a few hold up a board.</summary>
            public void Fan(Vector3 at, Quaternion q, System.Random r)
            {
                if (body == null) { body = Read(Bean()); if (!cone) cone = Geo.Cylinder(.4f, .8f, 6, .06f); hat = Read(cone); if (!board) board = Geo.Box(new Vector3(1.7f, 1, .1f)); sign = Read(board); }
                float R() { return (float)r.NextDouble(); } float s = .9f + R() * .35f; Vector3 across = q * Vector3.right; var sd = new Vector2(across.x, across.z); var beat = new Vector4(0, R(), .75f + R() * .5f, .25f + R() * .35f); q *= Quaternion.Euler(0, R() * 30 - 15, 0);
                var shirt = District.Rgb(District.Shade(Shirts[r.Next(Shirts.Length)], .8f + R() * .3f)); Add(body, at, q, new Vector3(s, s * (.9f + R() * .25f), s), 0, shirt, beat, sd); Fans++; double x = r.NextDouble();
                if (x < .16) Add(hat, at, q, Vector3.one * s, 2.05f * s, District.Rgb(0xF2702A), beat, sd); else if (x < .23) Add(sign, at, q, Vector3.one, 2.9f * s, District.Rgb(r.Next(2) == 0 ? 0xF4EFE2 : 0xFFD23F), beat, sd);
            }
            public GameObject Make(Transform parent, Material m)
            {
                var mesh = new Mesh { name = "Crowd", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, k); mesh.SetUVs(1, side); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); var b = mesh.bounds; b.Expand(4); mesh.bounds = b;
                var g = Geo.Obj("Crowd", mesh, m, parent, Vector3.zero, Quaternion.identity); var mr = g.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; g.AddComponent<DistrictMesh>().mesh = mesh; return g;
            }
        }
    }

    public partial class Arena
    {
        /// <summary>How far the stands and screens reach out from the wall. Scenery keeps clear of this ring.</summary>
        public const float StandDepth = 40;
        /// <summary>Where a big screen hangs on each side: the middle of its lower edge, facing the arena.</summary>
        public readonly List<(Vector3 at, Quaternion rot, float width)> screenSpots = new List<(Vector3, Quaternion, float)>(); public int Fans;
        /// <summary>True for anything standing where cars drive or where the stands go.</summary>
        bool InShow(Vector3 p, float margin = 0) { return Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < half + StandDepth + margin; }
        /// <summary>Slides a spot straight out from the middle until it is clear of the stands.</summary>
        Vector3 Outside(Vector3 p, float margin) { float m = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), want = half + StandDepth + margin; if (m >= want || m < .01f) return p; float y = p.y; p *= want / m; p.y = y; return p; }

        /// <summary>Grandstands along all four sides, behind and above the wall, so nothing here can be driven into. A gap in the middle of each side carries a big screen.</summary>
        void Stands()
        {
            screenSpots.Clear(); Fans = 0; bool vale = id == 4; float wall = vale ? 3 : BankR + 8.5f, flat = half - (vale ? 14 : CornerR - 8), W = Mathf.Clamp(half * .22f, 22, 46);
            int rows = Perf.Low ? 5 : 8; float rise = Perf.Low ? 2 : 1.5f, run = Perf.Low ? 3 : 2.3f, seat = Perf.Low ? 3.4f : 2.3f, z0 = half + 4.5f; flagpoles.Clear(); wallTop = wall; int deck = vale ? 0x8E8A78 : 0x59626D, trim = vale ? 0x7A5C3C : District.Amber, under = vale ? 0x6B5A44 : District.Steel;
            var r = new System.Random(seed * 31 + id + 5); var mat = new Material(Resources.Load<Shader>("Shaders/Crowd")) { name = "Crowd" }; mat.SetColor("_Boost", rig.Night ? new Color(.5f, .46f, .4f) : rig.headlights ? new Color(.2f, .19f, .17f) : new Color(.05f, .05f, .05f));
            var root = new GameObject("Stands"); root.transform.SetParent(transform, false); root.AddComponent<Crowd>();
            for (int side = 0; side < 4; side++)
            {
                var q = Quaternion.Euler(0, side * 90, 0); var face = q * Quaternion.Euler(0, 180, 0); float gap = W * .5f + 5; float top = wall + rows * rise, back = z0 + rows * run;
                for (int s = -1; s <= 1; s += 2)
                {   // one long stand either side of the screen
                    float a = gap, b = vale ? Mathf.Min(flat, gap + half * .32f) : flat, len = b - a, mid = s * (a + b) / 2; if (len < 8) continue; var fans = new Crowd.Block();
                    for (int row = 0; row < rows; row++)
                    {
                        float y = wall + .4f + row * rise, z = z0 + (row + .5f) * run; art.Piece(q * new Vector3(mid, y - 2, z), new Vector3(len, 4, run), q, row % 2 == 0 ? deck : District.Shade(deck, .86f), 1);
                        for (float x = a + 1.4f; x < b - 1; x += seat) if (r.NextDouble() < .86) fans.Fan(q * new Vector3(s * (x + (float)r.NextDouble() * .7f), y, z + .1f), face, r);
                    }
                    art.Piece(q * new Vector3(mid, wall + 1.1f, z0 - .15f), new Vector3(len, .3f, .3f), q, trim, 1, rig.glow * .6f); /* front rail */ art.Piece(q * new Vector3(mid, (wall + top) / 2 + 1, back + .4f), new Vector3(len + 1, top - wall + 6, .8f), q, under, 1); /* back wall */
                    for (int e = -1; e <= 1; e += 2) art.Piece(q * new Vector3(mid + e * (len / 2 + .3f), wall - .2f, (z0 + back) / 2), new Vector3(.6f, 4, back - z0), q, trim, 1);
                    for (float x = a + 2; x < b; x += 17) { art.Piece(q * new Vector3(s * x, wall / 2 - 2, back - 1), new Vector3(1.2f, wall + 4, 1.2f), q, under, 1); art.Piece(q * new Vector3(s * x, wall / 2 - 2, z0 + 2), new Vector3(1.2f, wall + 2, 1.2f), q, under, 1); }
                    // floodlights on the back wall, so the fans can be seen at night
                    for (float x = a + 9; x < b - 4; x += 26) { art.Piece(q * new Vector3(s * x, top + 7, back + .4f), new Vector3(.5f, 7, .5f), q, under, 1); art.Piece(q * new Vector3(s * x, top + 10.6f, back - .2f), new Vector3(6, 1.7f, .7f), q, under, 1); art.Piece(q * new Vector3(s * x, top + 10.6f, back - .6f), new Vector3(5.4f, 1.1f, .2f), q, 0xFFF0D2, 1, rig.headlights ? 4 : .8f); if (x + 13 < b - 2) { var pole = q * new Vector3(s * (x + 13), top + 8.5f, back + .4f); art.Piece(pole, new Vector3(.32f, 11, .32f), q, District.Steel, 1); flagpoles.Add(pole + Vector3.up * 5.3f); } /* Atmosphere flies the flags */ }
                    fans.Make(root.transform, mat); Fans += fans.Fans;
                }
                float lift = wall + (vale ? 5 : 6.5f), zs = half + 7; float h = W * 9 / 16; screenSpots.Add((q * new Vector3(0, lift, zs), face, W));
                for (int s = -1; s <= 1; s += 2) art.Piece(q * new Vector3(s * W * .36f, (lift + h) / 2 - 2, zs + 1.6f), new Vector3(1.6f, lift + h + 4, 1.6f), q, under, 1); /* the screen's legs stand behind the wall */
            }
        }

        /// <summary>The hand-built arenas keep their original middle; the new ground around it gets a ring of cover, ramps, lamps and pickups.</summary>
        void Outskirts(float core)
        {
            float mid = (core + half - BankR) / 2; int n = Mathf.Max(3, Mathf.RoundToInt(mid * 2 / 38)); float s = mid * 2 / n; int last = -1, k = 0;
            for (int side = 0; side < 4; side++) for (int i = 0; i < n; i++)
                {   // walk round the square, one spot at a time
                    var p = Quaternion.Euler(0, side * 90, 0) * new Vector3(-mid + i * s, 0, mid); bool corner = i == 0; k++; if (corner) { p *= .93f; Lamp(p.x, p.z, side % 2 == 0 ? new Color(1, .78f, .48f) : new Color(.45f, .85f, 1), 13, 1300, 48); continue; }
                    if (k % 4 == 3) { P(k % 8 == 3 ? PickupKind.Weapon : PickupKind.Health, p.x, p.z, (WeaponId)rnd.Next(6)); continue; }
                    int m; do m = Pick(); while (m == last || m == 10 || m == 8); last = m; Module(m, p.x, p.z, side * 90 + (rnd.Next(2) == 0 ? 90 : -90)); /* ramps run along the wall, never into it */
                }
        }
    }
}
