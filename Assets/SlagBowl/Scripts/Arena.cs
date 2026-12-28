using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlagBowl
{
    public partial class Arena : MonoBehaviour
    {
        public static readonly string[] Names = { "SALVAGE YARD", "PIER 13", "DOWNTOWN", "DEADLOCK CITY", "THE GREEN VALE" };
        public static Color DustColor = new Color(.7f, .58f, .45f);
        public NavGrid nav; public float half; public int id, seed; public Vector3 stage;
        System.Random rnd;
        static readonly int[] Cans = { 0xD9492F, 0x3A6EA5, 0xE59339, 0x3FA796, 0xC9C6B4, 0x52627B };
        Material concrete, asphalt, ground, metal, hazard, dark, steel; public District art; public LightRig rig;

        public static Arena Build(int id)
        {
            var a = new GameObject("Arena " + Names[id]).AddComponent<Arena>(); a.id = id; a.rnd = new System.Random(40 + id); a.Mats();
            if (id == 0) a.Salvage(); else if (id == 1) a.Pier(); else if (id == 2) a.Downtown(); else if (id == 4) a.Vale(); else a.City(); return a.Done();
        }
        Arena Done()
        {
            var a = this; Backdrop(); Stands(); Physics.SyncTransforms(); if (id != 4) PlaceCrane(); Weld(); art.Bake(transform); Physics.SyncTransforms(); a.nav = new NavGrid(a.half); if (crane) crane.gameObject.SetActive(false); var eye = crane ? -crane.transform.position.normalized * 30 : Vector3.zero; rig.Capture(nav.Nearest(eye) + Vector3.up * 9); if (crane) crane.gameObject.SetActive(true); DynamicGI.UpdateEnvironment(); return a;
        }

        void Mats()
        {
            var rigs = LightRig.All[id]; int ri = generated ? rnd.Next(rigs.Length) : 0; if (Cheats.Rig >= 0) ri = Cheats.Rig % rigs.Length; rig = rigs[ri]; art = new District(new System.Random(rnd.Next())) { glow = rig.glow, soft = Soft.On, models = transform }; int[] slab = { 0x9A958A, 0x64758A, 0x7C7F8C, 0x6E6A86, 0x9A9C90 }, road = { 0x857D70, 0x2C3744, 0x383E4B, 0x2B3040, Moss };
            concrete = Assets.Flat(slab[id]); asphalt = Assets.Flat(road[id]); art.wet = rig.wet ? road[id] : -1; ground = Assets.Flat(road[id]); metal = Assets.Flat(id == 0 ? 0x5E6F84 : 0x4A5B70); hazard = Assets.Flat(0xF9AE39); dark = Assets.Flat(0x232D3A); steel = Assets.Flat(0xE59338);
        }
        static int Tint(Material m) { return District.Hex(m.GetColor("_BaseColor")); }

        // ---- building blocks. Positions are the centre of the piece's base.
        GameObject B(float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0, bool solid = true)
        {
            var go = new GameObject("Box"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(x, y + sy / 2, z); go.transform.localRotation = Quaternion.Euler(0, yaw, 0); if (solid) go.AddComponent<BoxCollider>().size = new Vector3(sx, sy, sz);
            Vector3 at = go.transform.localPosition, size = new Vector3(sx, sy, sz); var q = go.transform.localRotation; int rgb = Tint(m);
            if (Scene3D.On && m == steel && Mathf.Max(sy, Mathf.Max(sx, sz)) > 6 && Mathf.Max(sy, Mathf.Max(sx, sz)) > 3 * (sx + sy + sz - Mathf.Max(sy, Mathf.Max(sx, sz)) - Mathf.Min(sy, Mathf.Min(sx, sz)))) art.Lattice(at, size, q, rgb); else if (m.name == "facade") art.Far(new Vector3(x, y, z), size, rgb); else if (m == hazard && sy < 3 && Mathf.Max(sx, sz) < 30) art.Stripes(at, size, q);
            else if (solid && sy > 1.2f && sy < 9 && Mathf.Min(sx, sz) > 1 && Mathf.Max(sx, sz) < 130 && m != steel && m != dark) { art.Slab(at, size, q, rgb); art.plan.Add((new Vector2(x, z), new Vector2(sx, sz), yaw)); }
            else art.Piece(at, size, q, rgb, sy < .1f || y < 0 ? 1 : 0, m.name.StartsWith("glow") ? 3 : 0); return go;
        }
        GameObject R(float x, float y, float z, float w, float h, float len, float yaw, Material m)
        {
            var mesh = Geo.Ramp(new Vector3(w, h, len)); var q = Quaternion.Euler(0, yaw, 0); bool frame = Scene3D.On && m == metal; var go = Geo.Obj("Ramp", frame ? Geo.Ramp(new Vector3(w - .7f, h - .2f, len - .5f)) : mesh, frame ? Assets.Flat(0x23211F) : m == metal ? Assets.Flat(0x52627A) : m, transform, new Vector3(x, y, z), q); if (frame) art.RampFrame(new Vector3(x, y, z), new Vector3(w, h, len), q, 0x52627A); var c = go.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true;
             
            art.RampPaint(new Vector3(x, y, z), new Vector3(w, h, len), q);
            return go;
        }
        GameObject C(float x, float y, float z, float r, float h, Material m, float top = -1, bool solid = true, int seg = 20)
        {
            var mesh = Geo.Cylinder(r, h, seg, top); var go = Geo.Obj("Cyl", mesh, m, transform, new Vector3(x, y + h / 2, z), Quaternion.identity); if (solid) { var c = go.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true; }
            return go;
        }
        void Can(float x, float y, float z, float yaw, int color = -1)
        {
            var q = Quaternion.Euler(0, yaw, 0); var go = new GameObject("Container"); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(new Vector3(x, y + 1.6f, z), q); go.AddComponent<BoxCollider>().size = new Vector3(3.2f, 3.2f, 12); int paint = Cans[color < 0 ? rnd.Next(Cans.Length) : color]; if (Scene3D.On) { int k = Mathf.Abs(Mathf.RoundToInt(x * 7 + z * 13 + y * 5)); Scene3D.Put(k % 3 == 0 ? "container2" : "container", paint, go.transform, Vector3.down * 1.6f, Quaternion.Euler(0, k % 2 * 180, 0)); } else art.Container(new Vector3(x, y, z), q, paint); if (y < 1) art.plan.Add((new Vector2(x, z), new Vector2(3.2f, 12), yaw));
        }
        void Barrel(float x, float z, float y = 0)
        {
            var go = C(x, y, z, .55f, 1.4f, Assets.Flat(0xE0432C), -1, true, 10); go.name = "Barrel"; if (Scene3D.On) { go.GetComponent<MeshFilter>().sharedMesh = null; Scene3D.Put("barrel", 0xD8392A, go.transform, Vector3.down * .7f, Quaternion.Euler(0, x * 97 + z * 41, 0)); } else { if (Soft.On) go.GetComponent<MeshFilter>().sharedMesh = Soft.Can(.55f, 1.4f, 10, -1, .1f); for (int i = 0; i < 3; i++) Geo.Obj("Band", Soft.Can(i == 1 ? .57f : .6f, i == 1 ? .34f : .1f, 10, -1, i == 1 ? .012f : .05f), Assets.Flat(i == 1 ? District.Amber : 0x8E2418), go.transform, Vector3.up * (i - 1) * .5f, Quaternion.identity); Geo.Obj("Cap", Soft.Can(.14f, .1f, 8), Assets.Flat(District.Steel), go.transform, new Vector3(.25f, .74f, 0), Quaternion.identity); }
            var d = go.AddComponent<Destructible>(); d.explosive = true; d.hp = 8; Loose(go, 60, PropKind.Can);
        }
        void Barrels(float x, float z, int n, float y = 0) { for (int i = 0; i < n; i++) { float a = i * 2.2f; Barrel(x + Mathf.Cos(a) * (i == 0 ? 0 : 1.25f), z + Mathf.Sin(a) * (i == 0 ? 0 : 1.25f), y); } }
        void Crate(float x, float z, float y = 0, float s = 1.7f)
        {
            var go = Geo.Obj("Crate", Soft.Box(Vector3.one * (s - .16f)), Assets.Flat(0xC79A5E), transform, new Vector3(x, y + s / 2, z), Quaternion.Euler(0, rnd.Next(90), 0)); go.AddComponent<BoxCollider>().size = Vector3.one * s; if (Scene3D.On) { go.GetComponent<MeshFilter>().sharedMesh = null; Scene3D.Put("crate", 0xD8392A, go.transform, Vector3.down * s / 2, Quaternion.identity, true).transform.localScale = Vector3.one * s / 1.7f; } var rim = Assets.Flat(0x8A6238);
            if (!Scene3D.On) for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) { float e = s / 2 - .12f; Geo.Obj("Rim", Soft.Box(new Vector3(s, .24f, .24f), .1f), rim, go.transform, new Vector3(0, a * e, b * e), Quaternion.identity); Geo.Obj("Rim", Soft.Box(new Vector3(.24f, .24f, s), .1f), rim, go.transform, new Vector3(b * e, a * e, 0), Quaternion.identity); Geo.Obj("Rim", Soft.Box(new Vector3(.24f, s, .24f), .1f), rim, go.transform, new Vector3(a * e, 0, b * e), Quaternion.identity); }
            go.AddComponent<Destructible>().hp = 3; Loose(go, 25 * s * s, PropKind.Box);
        }
        void Junk(int car, float x, float y, float z, Vector3 euler)
        {
            var d = GameTuning.I.vehicles[car]; var go = new GameObject("Abandoned car"); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(euler)); int[] dull = { 0x7D8894, 0x9C5A45, 0x4F6C74, 0xA39A80, 0x5A6076 };
            var rig = PackModel.BuildVehicle(d, go.transform, PackModel.Mat(d.hullHex, District.Rgb(dull[rnd.Next(5)]), y > 1 && y < 6), car % 5, true); if (rnd.Next(3) == 0) foreach (var w in rig.wheels) w.gameObject.SetActive(false); rig.ram.gameObject.SetActive(false); foreach (var pl in rig.plates) pl.gameObject.SetActive(false); var c = go.AddComponent<BoxCollider>(); c.center = rig.bounds.center; c.size = rig.bounds.size;
        }
        void Lamp(float x, float z, Color c, float h = 9, float power = 900, float range = 34)
        {
            float on = rig.lamps; c = c.b > c.r ? new Color(.80f, .91f, 1) : c.g < .6f ? new Color(1, .64f, .34f) : new Color(1, .80f, .56f); art.Post(x, z, h, District.Hex(Color.Lerp(c, Color.white, .25f)), on * 4.5f); var post = new GameObject("Post"); post.transform.SetParent(transform, false); post.transform.localPosition = new Vector3(x, h / 2, z); post.AddComponent<BoxCollider>().size = new Vector3(.4f, h, .4f);
            if (on > 0) Beams.Lamp(transform, new Vector3(x, h - .25f, z), c, power * on * 1.5f, range * 1.15f);
        }
        void Walls(float h, Material m, Material trim)
        {
            h = Mathf.Max(h, BankR + 8.5f); Bank(); // tall enough to sit above the curved bank
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0); Vector3 p = q * new Vector3(0, 0, half + 1); var w = new GameObject("Wall"); w.transform.SetParent(transform, false); w.transform.localPosition = p + Vector3.up * h / 2; w.transform.localRotation = q; w.AddComponent<BoxCollider>().size = new Vector3(half * 2 + 4, h, 2);
                art.Piece(p + Vector3.up * h / 2, new Vector3(half * 2 + 4, h, 2), q, id == 0 ? 0x5B4E44 : District.Night); art.Piece(p + Vector3.up * h, new Vector3(half * 2 + 4, .35f, 2.5f), q, District.Steel, 1);
                for (float t = -half + 5; t < half; t += 11) { art.Piece(q * new Vector3(t, h * .55f, half - .08f), new Vector3(6.5f, .55f, .18f), q, District.Amber, 1, rig.glow * .7f); art.Piece(q * new Vector3(t + 5.5f, h / 2, half - .15f), new Vector3(.8f, h, .5f), q, District.Steel, 1); art.Piece(q * new Vector3(t, .35f, half - .25f), new Vector3(9.4f, .7f, .5f), q, 0x232D3A, 1); }
                // a catch fence above the wall, so the barrier up there can be seen
                for (float t = -half + 5; t < half; t += 11) art.Piece(q * new Vector3(t + 5.5f, h + 3.6f, half + .3f), new Vector3(.3f, 7.2f, .3f), q, District.Steel, 1);
                foreach (float y in new[] { 2.4f, 4.8f, 7.2f }) art.Piece(q * new Vector3(0, h + y, half + .3f), new Vector3(half * 2 + 4, .14f, .14f), q, District.Steel, 1);
                for (float t = -half; t < half; t += 1.4f) art.Piece(q * new Vector3(t, h + 3.6f, half + .32f), new Vector3(.05f, 7.2f, .05f), q, 0x3A4048, 1);
                var b = new GameObject("Blocker") { layer = Layers.Blocker }; b.transform.SetParent(transform, false); b.transform.position = q * new Vector3(0, 30, half + 1.5f); b.transform.rotation = q; b.AddComponent<BoxCollider>().size = new Vector3(half * 2 + 10, 60, 3);
            }
        }
        /// <summary>A wide curved bank all the way round the arena, like a gentle skate-park quarter pipe with rounded corners: cars ride up and roll back down.</summary>
        public const float BankR = 10, BankMax = 90, CornerR = 42;
        void Bank()
        {
            const int K = 16, Up = 3; const float Lift = 7; float sm = Mathf.Sin(BankMax * Mathf.Deg2Rad), top = BankR * (1 - Mathf.Cos(BankMax * Mathf.Deg2Rad)) + Lift, e = half - .05f; var mat = Assets.Surface("concrete", new Color(.5f, .5f, .49f), .25f);
            // the top edge runs round a rounded square; each point carries its inward direction
            var path = new List<(Vector3 p, Vector3 n)>(); float c = e - CornerR;
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0); path.Add((q * new Vector3(-c, 0, e), q * Vector3.back));
                for (int j = 0; j <= 10; j++) { float a = j / 10f * 90 * Mathf.Deg2Rad; var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); path.Add((q * (new Vector3(c, 0, c) + o * CornerR), q * -o)); }
            }
            path.Add(path[0]); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float run = 0;
            for (int s = 0; s < path.Count; s++)
            {
                if (s > 0) run += Vector3.Distance(path[s].p, path[s - 1].p); float arc = 0;
                for (int k = 0; k <= K + Up; k++)
                {   // the curve, then a straight vertical face above it, so nothing catches a car that goes all the way up
                    float t = BankMax * Mathf.Deg2Rad * Mathf.Min(k, K) / K, si = Mathf.Sin(t), co = Mathf.Cos(t), rise = k > K ? Lift * (k - K) / Up : 0; arc += k == 0 ? 0 : k <= K ? BankR * BankMax * Mathf.Deg2Rad / K : Lift / Up;
                    v.Add(path[s].p + path[s].n * BankR * (sm - si) + Vector3.up * (BankR * (1 - co) + rise + .01f)); n.Add((Vector3.up * co + path[s].n * si).normalized); uv.Add(new Vector2(run / 4, arc / 4));
                    if (s > 0 && k > 0) { int o = s * (K + Up + 1) + k, p = o - (K + Up + 1); tri.AddRange(new[] { p - 1, o - 1, p, p, o - 1, o }); }
                }
            }
            // flat decks fill each corner behind the rounded edge
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90, 0); int hub = v.Count; v.Add(q * new Vector3(e + 2, top, e + 2)); n.Add(Vector3.up); uv.Add(Vector2.zero);
                for (int j = 0; j <= 10; j++) { float a = j / 10f * 90 * Mathf.Deg2Rad; var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v.Add(q * (new Vector3(c, 0, c) + o * CornerR) + Vector3.up * (top + .01f)); n.Add(Vector3.up); uv.Add(new Vector2(j, 1)); if (j > 0) tri.AddRange(new[] { hub, v.Count - 2, v.Count - 1 }); }
            }
            var mesh = new Mesh { name = "Bank", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
            // check the winding once: the surface must face up and inward
            int t0 = 0; var fn = Vector3.Cross(v[tri[t0 + 1]] - v[tri[t0]], v[tri[t0 + 2]] - v[tri[t0]]); if (Vector3.Dot(fn, n[tri[t0]]) < 0) { for (int i = 0; i < tri.Count; i += 3) { int x = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = x; } mesh.SetTriangles(tri, 0); }
            var deck0 = tri.Count - 4 * 10 * 3; var dn = Vector3.Cross(v[tri[deck0 + 1]] - v[tri[deck0]], v[tri[deck0 + 2]] - v[tri[deck0]]); if (dn.y < 0) { for (int i = deck0; i < tri.Count; i += 3) { int x = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = x; } mesh.SetTriangles(tri, 0); }
            var g = Geo.Obj("Bank", mesh, mat, transform, Vector3.zero, Quaternion.identity); g.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
        void P(PickupKind k, float x, float z, WeaponId w = 0) { picks.Add((k, w, new Vector3(x, 0, z))); }
        readonly List<(PickupKind, WeaponId, Vector3)> picks = new List<(PickupKind, WeaponId, Vector3)>();
        public void SpawnPickups() { var x = Net.On ? Net.Exotics : Career.Exotics(); bool dm = GameManager.I && GameManager.I.match; foreach (var (k, w, p) in picks) Pickup.Create(k, dm && x.Count > 0 && Random.value < .35f ? (WeaponId)x[Random.Range(0, x.Count)] : w, p).transform.SetParent(transform, true); }

        /// <summary>Every arena picks one of its times of day from the fight's seed.</summary>
        void Sky() { rig.Apply(transform); }

        // ---- arenas
        /// <summary>Hand-built arenas are this much wider than the layout they were drawn for.</summary>
        static float Classic(float drawn) { return drawn * Mathf.Max(1, GameTuning.I.classicGrow); }
        void SalvageEnv()
        {
            if (half == 0) half = Classic(72); DustColor = new Color(.68f, .64f, .57f); Sky();
            B(0, -2, 0, 2400, 2, 2400, ground); Walls(5, Assets.Surface("corrugated", new Color(.62f, .42f, .3f), .2f, .1f), hazard);
            for (int i = 0; i < 34; i++)
            {
                float a = i / 34f * 6.283f, d = Mathf.Max(half * 1.42f + 24, half + StandDepth + 24) + rnd.Next(60), px = Mathf.Cos(a) * d, pz = Mathf.Sin(a) * d; int k = rnd.Next(5);
                if (k < 3) art.Far(new Vector3(px, 0, pz), new Vector3(16 + rnd.Next(12), 12 + rnd.Next(44), 16 + rnd.Next(10)), new[] { 0x8A5A48, 0x5F7183, 0x94886F }[rnd.Next(3)]);
                else if (k == 3) { float h = 30 + rnd.Next(16); var q = Quaternion.Euler(0, rnd.Next(360), 0); art.Piece(new Vector3(px, h / 2, pz), new Vector3(2.4f, h, 2.4f), q, District.Amber, 1); art.Piece(new Vector3(px, h, pz) + q * new Vector3(0, 0, 9), new Vector3(1.8f, 1.8f, 42), q, District.Amber, 1); art.Piece(new Vector3(px, h - 1.5f, pz) + q * new Vector3(0, 0, -10), new Vector3(3.4f, 3.6f, 4), q, District.Steel, 1); art.Piece(new Vector3(px, h - 7, pz) + q * new Vector3(0, 0, 25), new Vector3(.3f, 13, .3f), q, District.Steel, 1); }
                else for (int c = 0; c < 1 + rnd.Next(4); c++) art.Container(new Vector3(px, c * 3.2f, pz), Quaternion.Euler(0, rnd.Next(4) * 45, 0), Cans[rnd.Next(Cans.Length)]);
            }
        }
        void Salvage()
        {
            SalvageEnv();
            // centre: crane platform with four ramps
            B(0, 0, 0, 24, 4, 24, concrete); for (int i = 0; i < 4; i++) { var p = Quaternion.Euler(0, i * 90, 0) * new Vector3(0, 0, -19); R(p.x, 0, p.z, 10, 4, 14, i * 90, metal); }
            B(0, 4, 0, 3.4f, 22, 3.4f, steel); B(0, 23, 8, 2.2f, 2.2f, 44, steel); B(0, 25.2f, 0, 4.4f, 3, 4.4f, dark); B(0, 12, 26, .25f, 11, .25f, dark, 0, false); Junk(2, 0, 9.4f, 26, new Vector3(0, 35, 8)); B(0, 22, -12, 4.5f, 3.4f, 4.5f, concrete);
            // container jump lines, east and west
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 2; k++) { Can(s * (44 + k * 3.2f), 0, -14, 0); Can(s * (44 + k * 3.2f), 0, 14, 0); }
                R(s * 45.6f, 0, -27, 6.4f, 3.2f, 14, 0, metal); R(s * 45.6f, 0, 27, 6.4f, 3.2f, 14, 180, metal);
                // stacked alleys
                Can(s * 26, 0, -46, 90); Can(s * 26, 0, -53, 90); Can(s * 26, 3.2f, -53, 90); Can(s * 40, 0, -53, 90); Can(s * 26, 0, 46, 90); Can(s * 26, 0, 53, 90); Can(s * 40, 0, 53, 90); Can(s * 40, 3.2f, 53, 90); Can(s * 62, 0, 48, 20 * s); Can(s * 62, 0, -44, -15 * s);
                R(0, 0, s * 66.5f, 34, 5, 11, s > 0 ? 0 : 180, ground);
                Barrels(s * 20, 22, 4); Barrels(s * 33, -34, 4); Barrels(s * 60, 0, 3); Barrels(s * 12, -52, 3); Barrels(s * 34, 36, 3); Barrels(s * 9, 9, 2, 4); for (int k = 0; k < 4; k++) Crate(s * (30 + k * 2), 2 + k % 2 * 2);
            }
            Junk(3, -60, 0, 24, new Vector3(0, 40, 0)); Junk(0, -59, 2.2f, 24, new Vector3(6, 120, 5)); Junk(5, 60, 0, 25, new Vector3(0, -30, 0)); Junk(4, 60, 2.2f, 26, new Vector3(-5, 60, 4)); Junk(1, 30, 1.9f, -24, new Vector3(0, 20, 180)); Junk(4, -30, 0, 24, new Vector3(0, 75, 0)); Junk(2, 62, 0, -24, new Vector3(0, 15, 0)); Junk(5, -62, 0, -22, new Vector3(0, 100, 0));
            P(PickupKind.Health, 8, -8); P(PickupKind.Health, -58, 58); P(PickupKind.Health, 58, -58); P(PickupKind.Turbo, 0, 46); P(PickupKind.Turbo, 0, -46); P(PickupKind.Mines, -8, 8); P(PickupKind.Mines, 54, 36);
            P(PickupKind.Weapon, 45.6f, 14, WeaponId.Cannon); P(PickupKind.Weapon, -45.6f, -14, WeaponId.MissileRack); P(PickupKind.Weapon, 33, -44, WeaponId.Mortar); P(PickupKind.Weapon, -33, 44, WeaponId.RocketPods); P(PickupKind.Weapon, 33, 44, WeaponId.TwinGuns); P(PickupKind.Weapon, -33, -44, WeaponId.Rotary); P(PickupKind.Weapon, 24, 0, WeaponId.RocketPods); P(PickupKind.Weapon, -24, 0, WeaponId.TwinGuns);
            Outskirts(72); stage = new Vector3(0, 0, -50);
        }

        void PierEnv()
        {
            if (half == 0) half = Classic(76); DustColor = new Color(.42f, .46f, .55f); Sky();
            B(0, -3, 0, half * 2 + 6, 3, half * 2 + 6, asphalt); B(0, -4, 0, 3000, .5f, 3000, Assets.Surface("", new Color(.02f, .05f, .09f), .93f, .1f), 0, false); Walls(3.5f, concrete, hazard);
            for (int i = 0; i < 9; i++) { float x = -160 + i * 40; float h = 20 + rnd.Next(45); B(x, -4, half + StandDepth + 45 + rnd.Next(40), 26, h, 22, Assets.Surface("facade", new Color(.2f, .23f, .3f), .2f, 0, 2.2f), 0, false); }
        }
        void Pier()
        {
            PierEnv();
            var lampW = new Color(1, .8f, .5f); var lampC = new Color(.45f, .85f, 1);
            for (int s = -1; s <= 1; s += 2)
            {   // raised decks joined by a drivable bridge
                B(s * 46, 0, 0, 26, 5, 84, concrete); R(s * 46, 0, -51, 12, 5, 18, 0, metal); R(s * 46, 0, 51, 12, 5, 18, 180, metal); R(s * 25, 0, 24, 10, 5, 16, s > 0 ? 90 : -90, metal); R(s * 25, 0, -24, 10, 5, 16, s > 0 ? 90 : -90, metal);
                B(s * 33.4f, 5, 11, .6f, 1, 12, steel); B(s * 33.4f, 5, -11, .6f, 1, 12, steel); Can(s * 52, 5, 14, 0); Can(s * 52, 8.2f, 14, 0); Can(s * 52, 5, -16, 0); Can(s * 42, 5, 32, 90); Can(s * 42, 5, -32, 90);
                for (int k = 0; k < 3; k++) { Can(s * 9, 0, 34 + k * 3.2f, 90); Can(s * 9, 0, -34 - k * 3.2f, 90); } Can(s * 9, 3.2f, 37.2f, 90); Can(s * 9, 3.2f, -37.2f, 90);
                Lamp(s * 34.5f, 41, lampW, 14); Lamp(s * 34.5f, -41, lampC, 14); Lamp(s * 16, 12, lampC, 9, 600); Lamp(s * 16, -12, lampW, 9, 600); Lamp(s * 58, 0, s > 0 ? lampW : lampC, 14);
                Barrels(s * 14, 2, 3); Barrels(s * 20, 60, 4); Barrels(s * 20, -60, 4); Barrels(s * 64, 30, 3); Barrels(s * 64, -30, 3); Barrels(s * 55, 2, 3, 5); Barrels(s * 28, 8, 3); for (int k = 0; k < 4; k++) Crate(s * 24 + k * 1.9f, 46 * s + k % 2);
                // gantry crane
                for (int z = -1; z <= 1; z += 2) { B(s * 68, 0, z * 9, 1.6f, 26, 1.6f, steel); B(s * 68, 24, z * 9, 2, 2, 2, dark); } B(s * 68, 26, 0, 2, 2.4f, 24, steel); B(s * 52, 28, 0, 46, 2.2f, 2.2f, steel, 0, false); B(s * 46, 16, 0, .2f, 12, .2f, dark, 0, false);
            }
            B(0, 4, 0, 66, 1, 11, metal); for (int s = -1; s <= 1; s += 2) { B(0, 5, s * 5.2f, 62, .9f, .5f, steel); B(s * 11, 0, 4.2f, 1.2f, 4, 1.2f, concrete); B(s * 11, 0, -4.2f, 1.2f, 4, 1.2f, concrete); }
            R(0, 0, 66, 26, 4, 12, 0, concrete); R(0, 0, -66, 26, 4, 12, 180, concrete);
            P(PickupKind.Health, 0, 0); P(PickupKind.Health, 68, 62); P(PickupKind.Health, -68, -62); P(PickupKind.Turbo, 0, 22); P(PickupKind.Turbo, 0, -22); P(PickupKind.Mines, 68, -55); P(PickupKind.Mines, -68, 55);
            P(PickupKind.Weapon, 40, 0, WeaponId.Cannon); P(PickupKind.Weapon, -40, 0, WeaponId.MissileRack); P(PickupKind.Weapon, 0, 52, WeaponId.Rotary); P(PickupKind.Weapon, 0, -52, WeaponId.Mortar); P(PickupKind.Weapon, 24, 0 + 14, WeaponId.TwinGuns); P(PickupKind.Weapon, -24, -14, WeaponId.RocketPods); P(PickupKind.Weapon, 46, 24, WeaponId.RocketPods); P(PickupKind.Weapon, -46, -24, WeaponId.Mortar);
            Outskirts(76); stage = new Vector3(0, 0, -54);
        }

        void Block(float x, float z, float w, float d, float h, Color tint)
        {
            var go = new GameObject("Tower"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(x, h / 2, z); go.AddComponent<BoxCollider>().size = new Vector3(w, h, d); art.Building(x, z, w, d, h, rnd.Next(4));
        }
        void DowntownEnv()
        {
            if (half == 0) half = Classic(78); DustColor = new Color(.6f, .58f, .58f); Sky();
            B(0, -2, 0, 2400, 2, 2400, asphalt); Walls(4, concrete, hazard);
            for (int i = 0; i < 30; i++) { float a = i / 30f * 6.283f, d = half * 1.42f + 34 + rnd.Next(40), v = .45f + (float)rnd.NextDouble() * .3f; B(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d, 22, 18 + rnd.Next(48), 22, Assets.Surface("facade", new Color(v, v * .9f, v), .2f, 0, 1.3f), 0, false); }
        }
        void Downtown()
        {
            DowntownEnv(); var line = Assets.Surface("", new Color(.9f, .82f, .55f)); var white = Assets.Surface("", new Color(.85f, .85f, .85f));
            for (int i = -9; i <= 9; i++) { if (Mathf.Abs(i) < 2) continue; B(0, 0, i * 8, .3f, .02f, 4, line, 0, false); B(i * 8, 0, 0, 4, .02f, .3f, line, 0, false); B(64, 0, i * 8, .3f, .02f, 4, line, 0, false); B(-64, 0, i * 8, .3f, .02f, 4, line, 0, false); }
            for (int s = -1; s <= 1; s += 2) for (int k = -3; k <= 3; k++) { B(k * 1.9f, 0, s * 18, 1, .02f, 4, white, 0, false); B(s * 18, 0, k * 1.9f, 4, .02f, 1, white, 0, false); }
            Block(40, 40, 22, 22, 28, new Color(.75f, .55f, .48f)); Block(-40, 40, 22, 22, 38, new Color(.55f, .62f, .72f)); Block(-40, -40, 22, 22, 24, new Color(.8f, .72f, .58f)); Block(40, -40, 22, 22, 33, new Color(.6f, .58f, .66f));
            for (int s = -1; s <= 1; s += 2)
            {   // low roofs you can drive onto and jump between
                B(s * 40, 0, 12, 20, 5, 11, Assets.Surface("concrete", new Color(.8f, .62f, .5f))); R(s * 40, 0, 12 * 0 - 1.5f, 8, 5, 16, 0, metal); B(s * 13.5f, 0, s * 48, 9, 5, 26, Assets.Surface("concrete", new Color(.62f, .68f, .72f))); R(s * 13.5f, 0, s * 28, 8, 5, 14, s > 0 ? 0 : 180, metal); R(s * 13.5f, 0, s * 68, 8, 5, 14, s > 0 ? 180 : 0, metal);
                Lamp(s * 18, 18, new Color(1, .75f, .45f), 9, 420); Lamp(s * 18, -18, new Color(1, .75f, .45f), 9, 420); Lamp(s * 57, 30, new Color(1, .45f, .65f), 9, 420); Lamp(s * 57, -30, new Color(.45f, .8f, 1), 9, 420);
                Barrels(s * 25, 25, 3); Barrels(s * 25, -25, 3); Barrels(s * 72, 0, 3); Barrels(s * 47, 14, 3, 5); Barrels(-s * 10, s * 60, 4); Junk(s > 0 ? 0 : 4, s * 71, 0, 24, new Vector3(0, 8, 0)); Junk(s > 0 ? 2 : 1, s * 22, 0, -56, new Vector3(0, 95, 0)); Junk(3, -s * 24, 0, s * 60, new Vector3(0, 40, 0)); for (int k = 0; k < 5; k++) Crate(s * 71 + k % 2 * 1.9f - 1, -50 + k * 1.8f);
            }
            C(0, 0, 0, 7, 1.6f, concrete); C(0, 1.6f, 0, 3, 5, metal, 2.2f); Junk(5, 0, 6.7f, 0, new Vector3(-24, 30, 0)); C(0, 0, 0, 7.4f, .5f, hazard, -1, false);
            P(PickupKind.Health, 0, 13); P(PickupKind.Health, 68, 68); P(PickupKind.Health, -68, -68); P(PickupKind.Turbo, 26, 0); P(PickupKind.Turbo, -26, 0); P(PickupKind.Mines, 68, -66); P(PickupKind.Mines, -68, 66);
            P(PickupKind.Weapon, 36, 14, WeaponId.Cannon); P(PickupKind.Weapon, -36, 14, WeaponId.MissileRack); P(PickupKind.Weapon, 13.5f, 48, WeaponId.Mortar); P(PickupKind.Weapon, -13.5f, -48, WeaponId.Rotary); P(PickupKind.Weapon, 0, -30, WeaponId.RocketPods); P(PickupKind.Weapon, 0, 32, WeaponId.TwinGuns); P(PickupKind.Weapon, 64, -22, WeaponId.RocketPods); P(PickupKind.Weapon, -64, -22, WeaponId.TwinGuns);
            Outskirts(78); stage = new Vector3(0, 0, -22);
        }
        // ---- procedural fights
        /// <summary>Deals modules onto a 5x5 board. Half the layouts are mirrored, which makes them read as designed.</summary>
        public static Arena Generate(int biome, int seed)
        {
            var a = new GameObject("Arena " + Names[biome] + " #" + seed).AddComponent<Arena>(); a.id = biome; a.seed = seed; a.generated = true; a.rnd = new System.Random(seed); a.half = GameTuning.I.arenaHalf + a.rnd.Next(3) * 4; a.Mats();
            if (biome == 0) a.SalvageEnv(); else if (biome == 1) a.PierEnv(); else if (biome == 4) { a.Vale(); return a.Done(); } else a.DowntownEnv(); a.Deal(); return a.Done();
        }
        public Vector3 playerStart; [System.NonSerialized] public bool generated;

        void Dress(float s)
        {
            if (id != 0 || !Scene3D.On) art.Patches(half, Tint(asphalt), id == 0 ? 150 : 90); if (id == 0) { for (int i = 0; i < 26; i++) { float a = rnd.Next(360), px = (float)(rnd.NextDouble() * 2 - 1) * (half - 12), pz = (float)(rnd.NextDouble() * 2 - 1) * (half - 12); var q = Quaternion.Euler(0, a, 0); for (int k = -1; k <= 1; k += 2) art.Piece(new Vector3(px, .03f, pz) + q * new Vector3(k * 1.05f, 0, 0), new Vector3(.42f, .02f, 9 + rnd.Next(14)), q, 0x5C5146, 1); } return; }
            int M = board / 2; for (int i = 0; i < board - 1; i++) { float p = (i - M + .5f) * s; for (int j = -M; j <= M; j++) { art.Lane(p, j * s, s - 17, false, 7); art.Lane(j * s, p, s - 17, true, 7); } for (int j = 0; j < board - 1; j++) { float o = (j - M + .5f) * s; for (int k = -1; k <= 1; k += 2) { art.Crossing(p, o + k * 9.5f, false); art.Crossing(p + k * 9.5f, o, true); } } }
        }

        /// <summary>Blocks along each side. Bigger arenas get more blocks instead of more emptiness.</summary>
        int board = 5;
        void Deal()
        {
            board = half < 130 ? 5 : half < 190 ? 7 : 9; int M = board / 2, L = board - 1; float s = (half - 16) / M, ringR = (half - 16) * .675f; var used = new bool[board, board]; int sym = rnd.Next(4); int sz = rnd.Next(2) * L; int sc = 1 + rnd.Next(board - 2); used[sc, sz] = true; playerStart = new Vector3((sc - M) * s, 0, (sz - M) * s);
            TrackSetup(); GroundSetup(); Pad(playerStart.x, playerStart.z, 14, 10); Dress(s); Module(Centre(), 0, 0, rnd.Next(4) * 90); used[M, M] = true; int last = -1;
            for (int x = 0; x < board; x++) for (int z = 0; z < board; z++)
                {
                    if (used[x, z]) continue; int m = -1; if (rnd.NextDouble() >= GameTuning.I.openGround) { do m = Pick(); while (m == last); last = m; m = MaybePiece(m); } int yaw = rnd.Next(4) * 90; used[x, z] = true; Module(m, (x - M) * s, (z - M) * s, yaw);
                    int mx = sym == 0 ? L - x : sym == 1 ? x : L - x, mz = sym == 0 ? z : L - z; if (sym == 3 || used[mx, mz]) continue; used[mx, mz] = true; Module(m, (mx - M) * s, (mz - M) * s, sym == 2 ? yaw + 180 : sym == 0 ? (yaw % 180 == 90 ? yaw + 180 : yaw) : (yaw % 180 == 0 ? yaw + 180 : yaw));
                }
            Zones(s, M);
            for (int i = 0; i < 4; i++) if (rnd.Next(3) == 0) { var p = Quaternion.Euler(0, i * 90, 0) * new Vector3((rnd.Next(3) - 1) * 28, 0, half - 5); R(p.x, 0, p.z, 20, 4, 10, i * 90, id == 0 ? ground : concrete); }
            int posts = board > 7 && !Perf.Low ? 12 : board > 5 ? 9 : 6; if (rig.lamps > .6f) for (int i = 0; i < posts; i++) { float ang = i / (float)posts * 6.283f + .4f; if (Hilly && OnTier(Mathf.Cos(ang) * ringR, Mathf.Sin(ang) * ringR, 4)) continue; float lr = ringR; while (lr > 20 && OnTrack(Mathf.Cos(ang) * lr, Mathf.Sin(ang) * lr, 2.5f)) lr -= 1; if (Hilly && OnTier(Mathf.Cos(ang) * lr, Mathf.Sin(ang) * lr, 4)) continue; Pad(Mathf.Cos(ang) * lr, Mathf.Sin(ang) * lr, 2.5f, 7, 0); Lamp(Mathf.Cos(ang) * lr, Mathf.Sin(ang) * lr, i % 2 == 0 ? new Color(1, .78f, .48f) : id == 1 ? new Color(.45f, .85f, 1) : new Color(1, .5f, .65f), 14, 1900, 52); }
            var spots = new List<Vector3>(); for (int i = 0; i < 400 && spots.Count < Mathf.Clamp(Mathf.RoundToInt(6 * (half / 110) * (half / 110)), 6, 18) - zones.Count / 2; i++) { var p = new Vector3((float)(rnd.NextDouble() * 2 - 1) * (half - 14), 0, (float)(rnd.NextDouble() * 2 - 1) * (half - 14)); bool ok = (p - playerStart).magnitude > 30; foreach (var q in spots) if ((q - p).magnitude < 58) ok = false; foreach (var q in zones) if ((q - p).magnitude < 42) ok = false; /* zones bring their own */ if (ok) spots.Add(p); }
            for (int i = 0; i < spots.Count; i++) P(i % 5 == 0 ? PickupKind.Health : i == 1 ? PickupKind.Turbo : i == 2 ? PickupKind.Mines : PickupKind.Weapon, spots[i].x, spots[i].z, (WeaponId)rnd.Next(6)); Scatter(); BuildGround(); BuildTrack();
        }
        int Centre() { int[][] c = { new[] { 3, 3, 8, 1 }, new[] { 3, 9, 1, 8 }, new[] { 10, 3, 7, 10 } }; return c[id][rnd.Next(4)]; }
        int Pick()
        {
            int[][] w = { new[] { 0, 0, 1, 1, 2, 3, 4, 4, 5, 6 }, new[] { 0, 0, 1, 2, 2, 3, 5, 6, 9, 1 }, new[] { 0, 0, 10, 10, 7, 7, 5, 3, 4, 6 } }; return w[id][rnd.Next(10)];
        }

        void Module(int m, float x, float z, float yaw)
        {
            if (m < 0 || (x != 0 || z != 0) && OnTrack(x, z, m >= 100 ? pieces[m - 100].radius + 6 : 13)) return; if (Hilly && (x != 0 || z != 0) && OnTier(x, z, 16)) return; // decks and ramps take this spot
            if (m >= 100) { PlacePiece(m - 100, x, z, yaw); return; }
            float by = m >= 10 ? Pad(x, z, 11, 10, 0) : Pad(x, z, 15, 12); // modules sit on a flattened plateau; city blocks stay at floor level
            var q = Quaternion.Euler(0, yaw, 0); Vector3 W(float lx, float lz) { return new Vector3(x, 0, z) + q * new Vector3(lx, 0, lz); }
            void Box(float lx, float y, float lz, float w, float h, float l, Material mat) { var p = W(lx, lz); B(p.x, y + by, p.z, w, h, l, mat, yaw); } void Ramp(float lx, float y, float lz, float w, float h, float l, float ry) { var p = W(lx, lz); R(p.x, y + by, p.z, w, h, l, yaw + ry, metal); }
            void Cn(float lx, float y, float lz, float ry) { var p = W(lx, lz); Can(p.x, y + by, p.z, yaw + ry); } void Br(float lx, float lz, int n, float y = 0) { var p = W(lx, lz); Barrels(p.x, p.z, Mathf.Max(1, n - 1), y + by); } void Cr(float lx, float lz) { var p = W(lx, lz); Crate(p.x, p.z, by); }
            void Jk(float lx, float y, float lz, Vector3 e) { var p = W(lx, lz); Junk(rnd.Next(6), p.x, y + by, p.z, e + Vector3.up * yaw); }
            switch (m)
            {
                case 0: Br(rnd.Next(7) - 3, rnd.Next(7) - 3, 3); Cr(-5, 5); Cr(-3, 5); break;
                case 1: Cn(-1.6f, 0, 3, 0); Cn(1.6f, 0, 3, 0); Ramp(0, 0, -7.5f, 6.4f, 3.2f, 9, 0); Br(5, 6, 2); break;
                case 2: Cn(-4, 0, 0, 0); Cn(-4, 3.2f, 0, 0); Cn(3.6f, 0, -4.4f, 90); if (rnd.Next(2) == 0) Cn(3.6f, 3.2f, -4.4f, 90); Br(2, 3, 2); break;
                case 3: Box(0, 0, 0, 10, 3, 10, concrete); Ramp(0, 0, -8.5f, 8, 3, 7, 0); Ramp(0, 0, 8.5f, 8, 3, 7, 180); Br(3.6f, 3.6f, 2, 3); break;
                case 4: Jk(0, 0, 0, new Vector3(0, 30, 0)); Jk(.6f, 1.6f, .5f, new Vector3(5, 110, 4)); Br(-5, 2, 2); break;
                case 5: Ramp(0, 0, -5, 8, 2.6f, 9, 0); Ramp(0, 0, 8.5f, 8, 2.6f, 7, 180); Br(0, 2.4f, 3); break;
                case 6: Box(-5, 0, 0, 1.2f, 2.6f, 12, concrete); Box(5, 0, 2, 1.2f, 2.6f, 10, concrete); Cr(0, 5); break;
                case 7: Box(0, 0, 2, 12, 4, 10, Assets.Surface("concrete", new Color(.8f, .62f, .5f))); Ramp(0, 0, -8, 8, 4, 10, 0); Br(-4.5f, 5, 2, 4); break;
                case 8: Box(0, 0, 0, 3, 24, 3, steel); Box(0, 22, 7, 2, 2, 28, steel); Box(0, 13, 19, .2f, 9, .2f, dark); Jk(0, 10.6f, 19, new Vector3(0, 25, 6)); Br(5, 4, 3); Br(-5, -4, 3); break;
                case 9: Box(-7, 0, 5, 1.4f, 18, 1.4f, steel); Box(7, 0, 5, 1.4f, 18, 1.4f, steel); Box(-7, 0, -5, 1.4f, 18, 1.4f, steel); Box(7, 0, -5, 1.4f, 18, 1.4f, steel); Box(0, 18, 5, 18, 1.6f, 1.6f, steel); Box(0, 18, -5, 18, 1.6f, 1.6f, steel); Cn(0, 0, 0, 0); break;
                default: Block(x, z, 13, 13, 16 + rnd.Next(5) * 5, new Color(.55f + rnd.Next(4) * .08f, .55f + rnd.Next(3) * .06f, .6f)); break;
            }
        }
    }
}
