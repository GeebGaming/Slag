using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Cuts a car body into panels along the wheel arches, hood and trunk, so each one can come off.</summary>
    public static class BodyCut
    {
        public const int Hood = 4, Trunk = 5, Count = 6; // 0-3 are fenders: front right, front left, rear right, rear left
        public class Set { public Mesh shell; public Mesh[] panel = new Mesh[Count], under = new Mesh[Count]; public Vector3[] hinge = new Vector3[Count]; }
        struct V { public Vector3 p, n; public Vector2 u; public Color32 c; public Vector4 w; }
        static readonly Dictionary<int, Set> cache = new Dictionary<int, Set>();

        static V Mix(V a, V b, float t) { return new V { p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t).normalized, u = a.u, c = Color32.Lerp(a.c, b.c, t), w = Vector4.Lerp(a.w, b.w, t) }; }
        static void Split(List<V> poly, int axis, float at, bool keepAbove, out List<V> inside, out List<V> outside)
        {
            inside = new List<V>(); outside = new List<V>(); int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                V a = poly[i], b = poly[(i + 1) % n]; float da = (a.p[axis] - at) * (keepAbove ? 1 : -1), db = (b.p[axis] - at) * (keepAbove ? 1 : -1);
                if (da >= 0) inside.Add(a); if (da <= 0) outside.Add(a); if (da > 0 && db < 0 || da < 0 && db > 0) { var m = Mix(a, b, da / (da - db)); inside.Add(m); outside.Add(m); }
            }
        }
        /// <summary>True when the whole polygon lies past one side of the box, so there is nothing to cut.</summary>
        static bool Clear(List<V> poly, Vector3 lo, Vector3 hi) { for (int a = 0; a < 3; a++) { bool under = true, over = true; foreach (var q in poly) { if (q.p[a] > lo[a]) under = false; if (q.p[a] < hi[a]) over = false; } if (under || over) return true; } return false; }
        static Mesh Build(List<List<V>> polys, Vector3 origin, string name)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var c = new List<Color32>(); var w = new List<Vector4>();
            var seen = new Dictionary<(Vector3, Vector3, Vector2, int), int>(); var id = new List<int>(); // points that agree are shared, so curved bodywork stays smooth when a dent recalculates the light
            foreach (var p in polys) { if (p.Count < 3) continue; id.Clear(); foreach (var q in p) { var k = (q.p, q.n, q.u, q.c.r | q.c.g << 8 | q.c.b << 16 | q.c.a << 24); if (!seen.TryGetValue(k, out int s)) { seen[k] = s = v.Count; v.Add(q.p - origin); n.Add(q.n); u.Add(q.u); c.Add(q.c); w.Add(q.w); } id.Add(s); } for (int i = 2; i < p.Count; i++) { t.Add(id[0]); t.Add(id[i - 1]); t.Add(id[i]); } }
            var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetColors(c); m.SetUVs(1, w); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        public static Set Get(Mesh body, VehicleRig rig)
        {
            int key = body.GetInstanceID(); if (cache.TryGetValue(key, out var set) && set.shell) return set; set = new Set(); var b = rig.bounds; float ex = b.extents.x, fz = -99, rz = 99, R = 0;
            for (int i = 0; i < rig.pivots.Count; i++) { fz = Mathf.Max(fz, rig.pivots[i].z); rz = Mathf.Min(rz, rig.pivots[i].z); R = rig.radii[i]; }
            var lo = new Vector3[Count]; var hi = new Vector3[Count]; float arch = R * 2 + .24f, deck = R * 1.7f;
            for (int i = 0; i < 4; i++) { bool right = i % 2 == 0; float z = i < 2 ? fz : rz; lo[i] = new Vector3(right ? ex * .62f : -ex - 1, -1, z - .8f); hi[i] = new Vector3(right ? ex + 1 : -ex * .62f, arch, z + .8f); }
            lo[Hood] = new Vector3(-ex * .62f, deck, fz - .5f); hi[Hood] = new Vector3(ex * .62f, 9, b.max.z + 1); lo[Trunk] = new Vector3(-ex * .62f, deck, b.min.z - 1); hi[Trunk] = new Vector3(ex * .62f, 9, rz + .3f);
            var vs = body.vertices; var ns = body.normals; var us = body.uv; var ts = body.triangles; var cs = body.colors32; var ws = new List<Vector4>(); body.GetUVs(1, ws); var white = new Color32(255, 255, 255, 255); var rest = new List<List<V>>(); var cut = new List<List<V>>[Count]; for (int z = 0; z < Count; z++) cut[z] = new List<List<V>>();
            for (int i = 0; i < ts.Length; i += 3)
            {
                var todo = new List<List<V>> { new List<V> { At(ts[i]), At(ts[i + 1]), At(ts[i + 2]) } }; V At(int k) { return new V { p = vs[k], n = ns[k], u = us[k], c = cs.Length > 0 ? cs[k] : white, w = ws.Count > 0 ? ws[k] : Vector4.zero }; }
                if (ws.Count > 0 && ws[ts[i]].w > 7.5f) { rest.AddRange(todo); continue; } /* cab, cage, cargo and engine are not part of any panel */
                for (int z = 0; z < Count; z++)
                {
                    var next = new List<List<V>>();
                    foreach (var poly in todo) { if (Clear(poly, lo[z], hi[z])) { next.Add(poly); continue; } var cur = poly; for (int a = 0; a < 6 && cur.Count > 2; a++) { Split(cur, a / 2, a % 2 == 0 ? lo[z][a / 2] : hi[z][a / 2], a % 2 == 0, out var inn, out var outt); if (outt.Count > 2) next.Add(outt); cur = inn; } if (cur.Count > 2) cut[z].Add(cur); }
                    todo = next;
                }
                rest.AddRange(todo);
            }
            set.shell = Build(rest, Vector3.zero, body.name + " shell"); float dark = PackModel.PaintU("171d26"); var c = b.center;
            for (int z = 0; z < Count; z++)
            {
                if (cut[z].Count < 4) continue; var raw = Build(cut[z], Vector3.zero, "x"); var pb = raw.bounds; Object.DestroyImmediate(raw);
                set.hinge[z] = z == Hood ? new Vector3(0, pb.max.y, pb.min.z) : z == Trunk ? new Vector3(0, pb.max.y, pb.max.z) : new Vector3(pb.center.x > 0 ? pb.min.x : pb.max.x, pb.max.y, pb.center.z); set.panel[z] = Build(cut[z], set.hinge[z], "Panel " + z);
                // what you see once the panel is gone: the same shape, pulled in and painted as bare frame
                var inner = new List<List<V>>(); foreach (var p in cut[z]) { var q = new List<V>(p); for (int k = 0; k < q.Count; k++) { var e = q[k]; var d = e.p - c; e.p = c + new Vector3(d.x * .92f, d.y * .92f, d.z * .965f); e.u = new Vector2(dark, .5f); q[k] = e; } inner.Add(q); } set.under[z] = Build(inner, Vector3.zero, "Frame " + z);
            }
            cache[key] = set; return set;
        }
    }

    /// <summary>Everything that breaks off a car: tires, fenders, hood, trunk, and the dents in between.</summary>
    public partial class Vehicle
    {
        class Panel { public Transform t; public GameObject under; public float wear, swing, speed; public int state, id; } // state: 0 bolted, 1 loose, 2 gone
        class Tire { public float wear, limit; public bool flat; public GameObject rim; }
        readonly List<Panel> panels = new List<Panel>(); readonly List<Tire> tires = new List<Tire>(); MeshFilter shell; bool ownMeshes; AudioSource rimLoop; float rollTip, dentPool, dentNext, popNext; int panelSide;
        static Mesh unitCyl, unitBox; static readonly string[] PanelName = { "FENDER", "FENDER", "FENDER", "FENDER", "HOOD", "TRUNK" };

        public int TireCount { get { return tires.Count; } }
        public bool IsFlat(int i) { return tires[i].flat; }
        public float TireWear(int i) { return tires[i].flat ? 1 : Mathf.Clamp01(tires[i].wear / tires[i].limit); }
        public int Flats { get { int n = 0; foreach (var t in tires) if (t.flat) n++; return n; } }
        public bool NeedsTire { get { foreach (var t in tires) if (t.flat || t.wear > t.limit * .5f) return true; return false; } }
        public int FlatMask { get { int m = 0; for (int i = 0; i < tires.Count; i++) if (tires[i].flat) m |= 1 << i; return m; } }
        public int PanelMask { get { int m = 0; foreach (var p in panels) if (p.state == 2) m |= 1 << p.id; return m; } }
        public bool Broken { get { if (Flats > 0) return true; foreach (var p in panels) if (p.state > 0) return true; return false; } }
        /// <summary>Who gets the credit when the arena finishes this car off.</summary>
        public Vehicle Credit { get { return lastAttacker && lastAttacker.Alive && lastAttacker.team != team && Time.time - lastHitTime < 5 ? lastAttacker : null; } }

        void InitParts()
        {
            foreach (var r in rig.radii) tires.Add(new Tire { limit = TireLimit() }); shell = CutBody(rig, mat, (i, t, under) => panels.Add(new Panel { id = i, t = t, under = under }));
        }
        /// <summary>Splits the body into a shell and the panels that can come off (fenders, hood, trunk), each with the bare frame
        /// under it built and hidden. The highlight reel uses it too, so replayed cars lose the same panels.</summary>
        public static MeshFilter CutBody(VehicleRig rig, Material mat, System.Action<int, Transform, GameObject> made)
        {
            var body = rig.body.Find("Body"); if (!body) return null; var shell = body.GetComponent<MeshFilter>(); string shell0 = shell.sharedMesh.name; var cut = BodyCut.Get(shell.sharedMesh, rig); shell.sharedMesh = cut.shell;
            for (int i = 0; i < BodyCut.Count; i++)
            {
                if (!cut.panel[i]) continue; var t = Geo.Obj(PanelName[i], cut.panel[i], mat, rig.body, cut.hinge[i], Quaternion.identity).transform; var under = Geo.Obj("Frame", cut.under[i], mat, rig.body, Vector3.zero, Quaternion.identity);
                if (i == BodyCut.Hood)
                {   /* an engine to look at once the hood is gone */
                    if (!unitBox) unitBox = Geo.Box(Vector3.one); var pb = cut.panel[i].bounds; var at = cut.hinge[i] + new Vector3(0, pb.center.y + pb.extents.y * .15f, pb.center.z - .05f); bool bare = false; var v8 = rig.modelled ? PackModel.Engine(shell0, out bare) : null;
                    if (v8) { var e = Geo.Obj("Engine", v8, mat, under.transform, at + new Vector3(0, -.03f, 0), Quaternion.identity).transform; e.localScale = Vector3.one * Mathf.Clamp(pb.size.z / 1.05f, .7f, 1.1f); }
                    void Bit(Vector3 o, Vector3 s, int rgb) { Geo.Obj("Engine", unitBox, Assets.Flat(rgb, 0, .4f), under.transform, at + o, Quaternion.identity).transform.localScale = s; } 
                    if (!v8 && !bare) { Bit(Vector3.zero, new Vector3(.62f, .3f, .7f), 0x7C8894); Bit(new Vector3(0, .2f, 0), new Vector3(.3f, .14f, .44f), District.Fire); for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) Bit(new Vector3(s * .36f, .06f, (k - 1) * .22f), new Vector3(.2f, .1f, .1f), 0xB6C4CC); }
                }
                under.SetActive(false); made(i, t, under);
            }
            return shell;
        }
        float TireLimit() { return maxHealth * GameTuning.I.tireShare * Random.Range(.8f, 1.25f) * mods.tire; }

        int NearestWheel(Vector3 local, bool standing)
        {
            int b = -1; float bd = 1e9f; for (int i = 0; i < tires.Count; i++) { if (standing && tires[i].flat) continue; float d = (rig.pivots[i] - local).sqrMagnitude; if (d < bd) { bd = d; b = i; } } return b;
        }

        void HitParts(float dmg, Vector3 point, Vehicle by, string source)
        {
            if (flying) return; /* a helicopter hides a car, which must not lose tires or panels */ if (source == "Fire" || source == "Arc" || source == "Toxic sludge" || dmg <= 0) return; var l = transform.InverseTransformPoint(point); if (l.sqrMagnitude > 64) l = l.normalized * 3; var T = GameTuning.I;
            int w = NearestWheel(l, true); if (w >= 0) { tires[w].wear += dmg; if (tires[w].wear >= tires[w].limit) BlowTire(w, by); }
            Panel near = null; float bd = 1e9f; foreach (var p in panels) { if (p.state == 2) continue; float d = (p.t.localPosition + p.t.GetComponent<MeshFilter>().sharedMesh.bounds.center - l).sqrMagnitude; if (d < bd) { bd = d; near = p; } }
            if (near != null) { near.wear += dmg; float off = maxHealth * T.panelShare; if (near.wear >= off) Drop(near); else if (near.state == 0 && near.wear > off * .45f) Loosen(near); }
            dentPool += dmg; if (dentPool > 9 && Time.time > dentNext && (!ChaseCamera.I || (ChaseCamera.I.transform.position - transform.position).sqrMagnitude < 90 * 90)) { Dent(l, dentPool); dentPool = 0; dentNext = Time.time + .12f; }
        }

        void Loosen(Panel p) { p.state = 1; p.under.SetActive(true); p.speed = 260; FX.Sparks(p.t.position, Vector3.up, 8, 8); AudioMan.Play("bounce", p.t.position, .5f, .8f); }
        void Drop(Panel p, bool quiet = false)
        {
            if (flying) return; p.state = 2; p.under.SetActive(true); if (!quiet) { Debris(p.t, car.Body.linearVelocity * .6f + (p.t.position - transform.position).normalized * 4 + Vector3.up * Random.Range(5f, 8f)); FX.Sparks(p.t.position, Vector3.up, 12, 12); AudioMan.Play("panel", p.t.position, .8f, Random.Range(.85f, 1.15f)); } p.t.gameObject.SetActive(false);
        }

        /// <summary>Tears a tire off. The car then runs on the bare rim: slower, lower at that corner and pulling to that side.</summary>
        public bool BlowTire(int i, Vehicle by, bool quiet = false)
        {
            if (car.walker || flying) return false; // the mech has feet and a helicopter has skids, not tires
            if (i < 0 || i >= tires.Count || tires[i].flat || Flats >= GameTuning.I.maxRims || !quiet && Time.time < popNext) return false; popNext = Time.time + 1.2f; var t = tires[i]; t.flat = true; var w = rig.wheels[i]; float R = car.SetRim(i, true); if (!t.rim) t.rim = BuildRim(w, R, rig.rim, rig.pivots[i].x > 0, mat); t.rim.SetActive(true); w.GetComponent<MeshRenderer>().enabled = false;
            if (!rimLoop) rimLoop = AudioMan.Loop(gameObject, "rim", 55); if (quiet) return true; ThrowTire(w); FX.Sparks(w.position, Vector3.up, 16, 12); FX.Dust(w.position, 6, 1.3f); AudioMan.Play("tirepop", w.position, 1, Random.Range(.9f, 1.1f), 120);
            car.Body.AddTorque(transform.up * Mathf.Sign(rig.pivots[i].x) * Mathf.Min(3, Mathf.Abs(car.ForwardSpeed) * .12f), ForceMode.VelocityChange);
            if (isPlayer) { HUD.Toast("TIRE GONE: GRAB A TIRE PICKUP", Kit.Red); ChaseCamera.Kick(.6f); } else if (by && by.isPlayer) HUD.Toast("TIRE SHOT OFF", Kit.Amber); return true;
        }
        public bool BlowNearest(Vector3 world, Vehicle by) { popNext = 0; return BlowTire(NearestWheel(transform.InverseTransformPoint(world), true), by); }

        static GameObject BuildRim(Transform wheel, float R, Mesh rim, bool right, Material mat)
        {
            if (rim)
            {   /* the same wheel that sat in the tire, with the bead still on it */
                var bare = new GameObject("Rim"); bare.transform.SetParent(wheel, false); float r = wheel.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y; if (!unitCyl) unitCyl = Geo.Cylinder(1, 1, 14); Geo.Obj("Rim part", rim, mat, bare.transform, Vector3.zero, Quaternion.identity).transform.localScale = new Vector3(right ? -1 : 1, r * 2, r * 2);
                Geo.Obj("Rim part", unitCyl, Assets.Flat(0x30343A, 0, .4f), bare.transform, Vector3.right * (right ? -.06f : .06f), Quaternion.Euler(0, 0, 90)).transform.localScale = new Vector3(r * .6f, .28f, r * .6f); return bare;
            }
            if (!unitCyl) unitCyl = Geo.Cylinder(1, 1, 14); if (!unitBox) unitBox = Geo.Box(Vector3.one); var go = new GameObject("Rim"); go.transform.SetParent(wheel, false); float k = 1 / Mathf.Max(.01f, wheel.localScale.x); go.transform.localScale = Vector3.one * k; var side = Quaternion.Euler(0, 0, 90);
            void Bit(Mesh m, int rgb, Vector3 at, Vector3 s, Quaternion q) { Geo.Obj("Rim part", m, Assets.Flat(rgb, 0, .55f), go.transform, at, q).transform.localScale = s; }
            Bit(unitCyl, 0x8E99A3, Vector3.zero, new Vector3(R * .6f, .3f, R * .6f), side); Bit(unitCyl, 0x1B222B, Vector3.zero, new Vector3(R * .48f, .31f, R * .48f), side); Bit(unitCyl, 0xC4CDD4, Vector3.zero, new Vector3(R * .16f, .36f, R * .16f), side);
            for (int i = 0; i < 3; i++) Bit(unitBox, 0xC4CDD4, Vector3.zero, new Vector3(.335f, R * .13f, R * 1.06f), Quaternion.Euler(i * 60, 0, 0)); for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(i * 120 + 25, 0, 0); Bit(unitBox, 0x15191F, q * new Vector3(.05f, R * .64f, 0), new Vector3(.2f, R * .12f, R * .34f), q * Quaternion.Euler(14, 0, 0)); }
            return go;
        }
        void ThrowTire(Transform w)
        {
            var mf = w.GetComponent<MeshFilter>(); var go = new GameObject("Loose tire") { layer = Layers.Debris }; go.transform.SetPositionAndRotation(w.position + Vector3.up * .3f, transform.rotation); go.transform.localScale = w.lossyScale; go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var c = go.AddComponent<SphereCollider>(); c.radius = mf.sharedMesh.bounds.extents.y; var rb = go.AddComponent<Rigidbody>(); rb.mass = 12; rb.maxAngularVelocity = 60; rb.angularDamping = .1f; rb.constraints = RigidbodyConstraints.FreezeRotationZ; float s = Mathf.Sign(transform.InverseTransformPoint(w.position).x);
            rb.linearVelocity = car.Body.linearVelocity * 1.08f + transform.right * s * 5 + Vector3.up * 6; rb.angularVelocity = transform.right * Mathf.Max(8, car.ForwardSpeed * 2); Destroy(go, 10);
        }

        /// <summary>Puts new tires on, worst first.</summary>
        public void FixTires(int n)
        {
            for (int i = 0; i < tires.Count; i++) { var t = tires[i]; if (!t.flat) { if (n >= tires.Count) t.wear = 0; continue; } if (n-- <= 0) continue; t.flat = false; t.wear = 0; t.limit = TireLimit(); car.SetRim(i, false); t.rim.SetActive(false); rig.wheels[i].GetComponent<MeshRenderer>().enabled = true; FX.Glow(rig.wheels[i].position, Kit.Paper, 6); }
        }
        public void FixPanels(int n)
        {
            for (int want = 2; want > 0; want--) foreach (var p in panels) { if (p.state != want || n <= 0) continue; n--; p.state = 0; p.wear = 0; p.swing = p.speed = 0; p.t.localRotation = Quaternion.identity; p.t.gameObject.SetActive(true); p.under.SetActive(false); }
        }
        /// <summary>Brings back the damage carried over from earlier fights in a run.</summary>
        public void RestoreDamage(int flats, int gone) { for (int i = 0; i < tires.Count; i++) if ((flats >> i & 1) == 1) BlowTire(i, null, true); foreach (var p in panels) if ((gone >> p.id & 1) == 1) Drop(p, true); }

        void UpdateParts(float dt)
        {
            float v = car.Body.linearVelocity.magnitude, grind = 0; if (isPlayer && car.Rolled && Time.time > rollTip) { rollTip = Time.time + 1.7f; HUD.Toast("ROLLED OVER: " + (GameInput.GamepadActive ? "B" : "C") + " TO FLIP BACK", Kit.Amber); }
            if (car.Scraping && v > 3 && Random.value < dt * 45) FX.Sparks(Center - Vector3.up * .6f + Random.insideUnitSphere * .9f, Vector3.up * .4f - car.Body.linearVelocity / v * .6f, 3, 5 + v * .25f);
            for (int i = 0; i < tires.Count; i++)
            {
                if (!tires[i].flat || !car.Touching(i)) continue; grind = Mathf.Max(grind, v); if (v > 4 && Random.value < dt * Mathf.Min(40, v * 1.6f)) FX.Sparks(rig.wheels[i].position - transform.up * rig.radii[i], -transform.forward * .9f + Vector3.up * .5f, 2, 4 + v * .3f);
            }
            if (rimLoop) { rimLoop.volume = Mathf.MoveTowards(rimLoop.volume, Mathf.Clamp01(grind / 26) * (isPlayer ? .3f : .4f), dt * 2); rimLoop.pitch = AudioMan.Warp * (.75f + grind / 60); }
            foreach (var p in panels)
            {   // loose panels lift with speed, rattle, and drop back shut
                if (p.state != 1) continue; float max = p.id == BodyCut.Hood ? 62 : p.id == BodyCut.Trunk ? 48 : 38, want = (p.id == BodyCut.Hood ? 9 : 14) + Mathf.Clamp01(v / 34) * max * .7f + Mathf.Sin(Time.time * (9 + p.id * 1.7f)) * Mathf.Min(9, v * .4f);
                p.speed += ((want - p.swing) * 70 - p.speed * 5) * dt; p.swing += p.speed * dt; if (p.swing < 3) { p.swing = 3; p.speed = Mathf.Abs(p.speed) * .3f; } if (p.swing > max) { p.swing = max; p.speed = 0; }
                p.t.localRotation = p.id == BodyCut.Hood ? Quaternion.Euler(-p.swing, 0, 0) : p.id == BodyCut.Trunk ? Quaternion.Euler(p.swing, 0, 0) : Quaternion.Euler(0, 0, p.id % 2 == 0 ? p.swing : -p.swing);
            }
        }

        // ---- dents
        static float Jitter(Vector3 p) { float s = Mathf.Sin(Mathf.Round(p.x * 50) * 12.99f + Mathf.Round(p.y * 50) * 78.2f + Mathf.Round(p.z * 50) * 37.7f) * 43758.5f; return s - Mathf.Floor(s); }
        void Dent(Vector3 at, float dmg)
        {
            if (!shell) return; if (!ownMeshes) { ownMeshes = true; shell.sharedMesh = Instantiate(shell.sharedMesh); foreach (var p in panels) { var f = p.t.GetComponent<MeshFilter>(); f.sharedMesh = Instantiate(f.sharedMesh); } }
            // hits land on the simple collision box, so start from the nearest real bodywork
            var all = new List<(Mesh m, Vector3 o, Vector3[] v)> { (shell.sharedMesh, Vector3.zero, shell.sharedMesh.vertices) }; foreach (var p in panels) if (p.state < 2) { var m = p.t.GetComponent<MeshFilter>().sharedMesh; all.Add((m, p.t.localPosition, m.vertices)); }
            float bd = 1e9f; var c = at; foreach (var (m, o, v) in all) for (int i = 0; i < v.Length; i++) { float d = (v[i] + o - at).sqrMagnitude; if (d < bd) { bd = d; c = v[i] + o; } }
            var mid = rig.bounds.center; mid.z = Mathf.Lerp(mid.z, c.z, .35f); var dir = (mid - c).normalized; float r = Mathf.Clamp(.5f + dmg * .012f, .55f, 1.15f), depth = Mathf.Clamp(dmg * .009f, .07f, .24f);
            foreach (var (m, o, v) in all)
            {
                bool hit = false; for (int i = 0; i < v.Length; i++) { var p = v[i] + o; float d = (p - c).magnitude; if (d > r) continue; hit = true; v[i] += dir * depth * (1 - d / r) * (.35f + 1.1f * Jitter(p)) * Mathf.Clamp01((mid - p).magnitude - .45f); }
                if (hit) { m.vertices = v; m.RecalculateNormals(); }
            }
        }
        void OnDestroy() { if (!ownMeshes) return; if (shell) Destroy(shell.sharedMesh); foreach (var p in panels) if (p.t) Destroy(p.t.GetComponent<MeshFilter>().sharedMesh); }

        /// <summary>For previews: hurts the car the way a fight would.</summary>
        public void Rough(int flats, int loose, int gone, int dents)
        {
            for (int i = 0; i < tires.Count; i++) if ((flats >> i & 1) == 1) BlowTire(i, null, true); foreach (var p in panels) { if ((gone >> p.id & 1) == 1) Drop(p, true); else if ((loose >> p.id & 1) == 1) { p.state = 1; p.under.SetActive(true); p.swing = 24; p.t.localRotation = p.id == BodyCut.Hood ? Quaternion.Euler(-32, 0, 0) : p.id == BodyCut.Trunk ? Quaternion.Euler(28, 0, 0) : Quaternion.Euler(0, 0, p.id % 2 == 0 ? 26 : -26); } }
            for (int i = 0; i < dents; i++) { float a = i * 2.4f; Dent(new Vector3(Mathf.Cos(a) * 1.3f, .9f, Mathf.Sin(a) * 2.4f), 26); }
        }
    }
}
