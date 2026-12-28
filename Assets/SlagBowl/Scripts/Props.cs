using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SlagBowl
{
    public enum PropKind { Cone, Barrier, Box, Tire, Can, Pot }

    /// <summary>Loose street junk with real physics. Cars plow through it; it never slows them much.</summary>
    public class Prop : MonoBehaviour
    {
        public Rigidbody body; PropKind kind; float quiet; static readonly Collider[] cols = new Collider[64]; static readonly Dictionary<string, Mesh> mesh = new Dictionary<string, Mesh>(); static PhysicsMaterial rubber;
        static Mesh Cyl(float r, float h, int n, float top = -1) { string k = r + "/" + h + "/" + n + "/" + top; if (!mesh.TryGetValue(k, out var m) || !m) mesh[k] = m = Geo.Cylinder(r, h, n, top); return m; } /* the sharp one, for colliders */
        static Mesh Cube(Vector3 s) { return Soft.Box(s, Mathf.Min(.07f, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .28f)); }
        static Mesh Can(float r, float h, int n, float top = -1) { return Soft.Can(r, h, n, top, .035f); }

        public static Prop Make(PropKind kind, Vector3 p, float yaw, Transform parent)
        {
            var go = new GameObject("Prop " + kind) { layer = Layers.Prop }; go.transform.SetParent(parent, true); go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); var pr = go.AddComponent<Prop>(); pr.kind = kind; float mass = 4; if (!rubber) rubber = new PhysicsMaterial("Prop") { bounciness = .35f, dynamicFriction = .5f, staticFriction = .55f };
            bool made = Scene3D.On; if (made) Scene3D.Put(kind.ToString().ToLower(), kind == PropKind.Cone ? 0xFF6A1F : 0xD8432C, go.transform, Vector3.zero, Quaternion.identity, kind == PropKind.Box); void Bit(Mesh m, int rgb, Vector3 at, Quaternion q) { if (!made) Geo.Obj("Part", m, Assets.Flat(rgb), go.transform, at, q); }
            var I = Quaternion.identity;
            switch (kind)
            {
                case PropKind.Cone: Bit(Cube(new Vector3(.84f, .1f, .84f)), 0x2A3038, Vector3.up * .05f, I); Bit(Can(.34f, 1.1f, 12, .06f), 0xFF6A1F, Vector3.up * .64f, I); Bit(Can(.262f, .24f, 12, .2f), 0xF4F1E6, Vector3.up * .62f, I); Box(new Vector3(0, .05f, 0), new Vector3(.84f, .1f, .84f)); var c = go.AddComponent<CapsuleCollider>(); c.center = Vector3.up * .62f; c.radius = .24f; c.height = 1.1f; c.sharedMaterial = rubber; mass = 3; break;
                case PropKind.Barrier: for (int i = 0; i < 4; i++) Bit(Cube(new Vector3(.55f, .34f, .16f)), i % 2 == 0 ? 0xF4F1E6 : 0xE0432C, new Vector3((i - 1.5f) * .55f, .95f, 0), I); Bit(Cube(new Vector3(2.1f, .16f, .12f)), 0xF4F1E6, Vector3.up * .5f, I); for (int s = -1; s <= 1; s += 2) { Bit(Cube(new Vector3(.12f, 1.1f, .12f)), 0x39444F, new Vector3(s * .95f, .56f, 0), I); Bit(Cube(new Vector3(.14f, .1f, .9f)), 0x39444F, new Vector3(s * .95f, .05f, 0), I); Bit(Can(.12f, .1f, 8), 0xF9AF39, new Vector3(s * .9f, 1.17f, 0), I); } Box(new Vector3(0, .6f, 0), new Vector3(2.2f, 1.15f, .3f)); Box(new Vector3(0, .05f, 0), new Vector3(2, .1f, .9f)); mass = 14; break;
                case PropKind.Box: Bit(Cube(Vector3.one * .98f), 0xC49A63, Vector3.up * .5f, I); Bit(Cube(new Vector3(.2f, .99f, .995f)), 0xE3C48F, Vector3.up * .5f, I); Box(Vector3.up * .5f, Vector3.one); go.AddComponent<Destructible>().hp = 3; mass = 5; break;
                case PropKind.Tire: if (Soft.On) Bit(Soft.Tire(.62f, .3f, .34f), 0x1D232A, Vector3.up * .17f, I); else { Bit(Cyl(.62f, .34f, 14), 0x1D232A, Vector3.up * .17f, I); Bit(Cyl(.34f, .35f, 12), 0x3C4650, Vector3.up * .17f, I); } var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = Cyl(.62f, .34f, 14); mc.convex = true; mc.sharedMaterial = rubber; mass = 9; go.transform.position = p; break;
                case PropKind.Pot: Bit(Cyl(.34f, .42f, 12, .52f), 0x9C6440, Vector3.up * .21f, I); Bit(Cyl(.52f, .42f, 12, .34f), 0xA86E48, Vector3.up * .63f, I); Bit(Cyl(.40f, .12f, 12), 0x8A5636, Vector3.up * .9f, I); Bit(Cyl(.535f, .07f, 12), 0xD8C8A0, Vector3.up * .42f, I); var pc = go.AddComponent<CapsuleCollider>(); pc.center = Vector3.up * .48f; pc.radius = .5f; pc.height = 1; mass = 5; break;
                default: Bit(Can(.42f, 1.1f, 12, .48f), 0x5E6F7C, Vector3.up * .55f, I); Bit(Can(.52f, .12f, 12), 0x39444F, Vector3.up * 1.14f, I); Bit(Can(.47f, .14f, 12), District.Amber, Vector3.up * .72f, I); var cc = go.AddComponent<CapsuleCollider>(); cc.center = Vector3.up * .6f; cc.radius = .48f; cc.height = 1.2f; Box(Vector3.up * .55f, new Vector3(.7f, 1.1f, .7f)); mass = 8; break;
            }
            void Box(Vector3 at, Vector3 s) { var b = go.AddComponent<BoxCollider>(); b.center = at; b.size = s; b.sharedMaterial = rubber; }
            if (kind == PropKind.Tire) foreach (Transform t in go.transform) t.localPosition = Vector3.zero; // collider is centred on the pivot
            var rb = pr.body = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.maxAngularVelocity = 40; rb.angularDamping = .25f; rb.linearDamping = .05f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.Sleep(); return pr;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Time.time < quiet || c.gameObject.layer != Layers.Vehicle || c.rigidbody == null) return; var v = c.rigidbody.GetComponent<Vehicle>(); var vel = v ? v.car.PrevVelocity : c.rigidbody.linearVelocity; float s = vel.magnitude; if (s < 4) return; quiet = Time.time + .5f;
            if (kind == PropKind.Pot)
            {   // pots are for smashing
                AudioMan.Play("smash", transform.position, .8f, Random.Range(.9f, 1.15f), 60); for (int i = 0; i < 7; i++) { var b = Geo.Obj("Shard", Cube(new Vector3(.3f, .08f, .26f)), Assets.Flat(0xA86E48), null, transform.position + Random.insideUnitSphere * .4f + Vector3.up * .5f, Random.rotation); b.layer = Layers.Debris; b.AddComponent<BoxCollider>(); var r = b.AddComponent<Rigidbody>(); r.mass = .4f; r.linearVelocity = vel * Random.Range(.5f, 1) + Random.insideUnitSphere * 5 + Vector3.up * 4; r.angularVelocity = Random.insideUnitSphere * 20; Destroy(b, Random.Range(2.5f, 4)); }
                if (v && v.isPlayer && !GameManager.I.match && Random.value < .4f) ScrapBit.Burst(transform.position, Random.Range(1, 4)); Destroy(gameObject); return;
            }
            // the car's nose is blunt and low, so add the lift and spin that a real bumper would give
            var side = Vector3.ProjectOnPlane(transform.position - c.rigidbody.position, vel.normalized); Launch(vel * Random.Range(.75f, 1.15f) + side * Random.Range(1f, 3f) + Vector3.up * Random.Range(.16f, .34f) * s, s * .6f);
            AudioMan.Play(kind == PropKind.Can || kind == PropKind.Barrier ? "panel" : "bonk", transform.position, Mathf.Clamp01(s / 30) * .7f, Random.Range(.85f, 1.2f) * (kind == PropKind.Box ? .75f : 1), 60);
        }
        void Launch(Vector3 v, float spin) { body.linearVelocity = v; body.angularVelocity = Random.insideUnitSphere * Mathf.Min(34, 6 + spin); }

        public static void Blast(Vector3 p, float radius, float force)
        {
            int n = Physics.OverlapSphereNonAlloc(p, radius, cols, 1 << Layers.Prop, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var pr = cols[i].GetComponent<Prop>(); if (!pr || Time.time < pr.quiet) continue; pr.quiet = Time.time + .1f; var d = pr.body.worldCenterOfMass - p; float k = 1 - Mathf.Clamp01(d.magnitude / radius) * .7f; pr.Launch(pr.body.linearVelocity + (d.normalized + Vector3.up * .8f) * (6 + force) * k * 1.4f, 20 * k); }
        }
        /// <summary>Bullets shove props without being stopped by them.</summary>
        /// <summary>Turns a built crate or barrel into a loose physics prop: cars, blasts, bullets and the flail knock it around.
        /// It sits on the prop layer, so wheels never ride up on it and it can't wedge under a car.</summary>
        public static Prop Loosen(GameObject go, float mass, PropKind kind)
        {
            if (!rubber) rubber = new PhysicsMaterial("rubber") { bounciness = .35f, dynamicFriction = .5f, staticFriction = .55f };
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Prop; foreach (var c in go.GetComponentsInChildren<Collider>()) c.sharedMaterial = rubber;
            var pr = go.AddComponent<Prop>(); pr.kind = kind; var rb = pr.body = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.maxAngularVelocity = 30; rb.angularDamping = .4f; rb.linearDamping = .08f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.sleepThreshold = .08f; rb.Sleep(); return pr;
        }
        /// <summary>Bullets also chip breakable loose props (crates, barrels) they pass.</summary>
        public static void Shove(Vector3 from, Vector3 dir, float dist, float power, float dmg, Vehicle owner) { if (Physics.Raycast(from, dir, out var h, dist, 1 << Layers.Prop, QueryTriggerInteraction.Ignore)) { var pr = h.collider.GetComponentInParent<Prop>(); if (pr && pr.body) pr.body.AddForceAtPosition((dir + Vector3.up * .5f) * power, h.point, ForceMode.VelocityChange); var d = h.collider.GetComponentInParent<Destructible>(); if (d) d.Hit(dmg, owner); } }
        public static void Shove(Vector3 from, Vector3 dir, float dist, float power) { if (Physics.Raycast(from, dir, out var h, dist, 1 << Layers.Prop, QueryTriggerInteraction.Ignore)) { var pr = h.collider.GetComponent<Prop>(); if (pr) pr.body.AddForceAtPosition((dir + Vector3.up * .5f) * power, h.point, ForceMode.VelocityChange); } }
    }

    public partial class Arena
    {
        /// <summary>Roadworks, box stacks, tire piles and trash cans, all loose.</summary>
        void SpawnProps(System.Func<float, Vector3> free)
        {
            var root = new GameObject("Props").transform; root.SetParent(transform, false);
            Prop Put(PropKind k, Vector3 p, float yaw, float up = 0) { float y = 0; if (Physics.Raycast(p + Vector3.up * 4, Vector3.down, out var h, 9, Layers.World, QueryTriggerInteraction.Ignore)) { y = h.point.y; if (y > 1.2f) return null; } return Prop.Make(k, new Vector3(p.x, y + up + .01f, p.z), yaw, root); }
            foreach (var v in GetComponentsInChildren<Vent>()) for (int i = 0; i < 6; i++) Put(PropKind.Cone, v.transform.position + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 4.1f, i * 60);
            for (int c = 0; c < Mathf.RoundToInt(GameTuning.I.propGroups * Mathf.Max(1, half * half / 12100)); c++)
            {
                if (id == 4) { var w = free(9); for (int i = 0; i < 5; i++) { float an = i * 1.257f; Put(PropKind.Pot, w + new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * 1.15f, i * 40); } continue; }
                var o = free(13); float yaw = Random.Range(0, 4) * 45; var q = Quaternion.Euler(0, yaw, 0); Vector3 W(float x, float z) { return o + q * new Vector3(x, 0, z); }
                switch (c % 5)
                {
                    case 0: for (int i = -3; i <= 3; i++) Put(PropKind.Cone, W(i * 2.3f, Mathf.Abs(i) * .5f), yaw); break;
                    case 1: Put(PropKind.Barrier, W(-1.4f, 0), yaw); Put(PropKind.Barrier, W(1.4f, 0), yaw); for (int s = -1; s <= 1; s += 2) { Put(PropKind.Cone, W(s * 3.6f, -.8f), yaw); Put(PropKind.Cone, W(s * 4.9f, -2), yaw); } break;
                    case 2: for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r; i++) Put(PropKind.Box, W((i - (2 - r) / 2f) * 1.06f, 0), yaw, r * 1.01f); break;
                    case 3: for (int k = -1; k <= 1; k += 2) for (int i = 0; i < 3; i++) Put(PropKind.Tire, W(k * .8f, 0), i * 25, .18f + i * .35f); break;
                    default: Put(PropKind.Can, W(0, 0), yaw); Put(PropKind.Can, W(1.3f, .4f), yaw + 30); Put(PropKind.Box, W(-1.4f, .2f), yaw + 20); break;
                }
            }
        }
    }

    /// <summary>The Rearview Cam upgrade: a live mirror on the HUD that flashes when somebody is about to hit you from behind.</summary>
    public class Mirror : MonoBehaviour
    {
        public static Mirror I; public Camera cam; public RenderTexture view; public bool Warn { get; private set; } float beep; int frame;
        public static Mirror Create()
        {
            if (I) return I; I = new GameObject("Rearview").AddComponent<Mirror>(); var c = I.cam = I.gameObject.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = 30; c.nearClipPlane = .2f; c.farClipPlane = 260; I.view = Perf.Low ? new RenderTexture(320, 100, 16) : new RenderTexture(640, 200, 16) { name = "Rearview" }; c.targetTexture = I.view; c.aspect = 3.2f;
            var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresDepthOption = CameraOverrideOption.Off; d.requiresColorOption = CameraOverrideOption.Off; return I;
        }
        public static bool Fitted(Vehicle p) { var G = GameManager.I; return p && p.Alive && (p.mods.mirror > 0 || G && G.match); }
        public void Track(Vehicle p) { var f = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up); if (f.sqrMagnitude < .05f) f = Vector3.forward; f.Normalize(); transform.SetPositionAndRotation(p.transform.position + Vector3.up * (p.rig.bounds.max.y + .5f) - f * (p.rig.bounds.extents.z + .1f), Quaternion.LookRotation(-f + Vector3.down * .1f)); }
        void LateUpdate()
        {
            var G = GameManager.I; var p = G ? G.player : null; bool on = G && !G.paused && (G.phase == GameManager.Phase.Fight || G.phase == GameManager.Phase.Intro) && Fitted(p); cam.enabled = on && frame++ % (Perf.Low ? 4 : Quality.MirrorEvery) == 0; if (!on) { Warn = false; return; } Track(p); // every other frame is plenty for a mirror this size (every 4th on phones)
            bool was = Warn; Warn = false; foreach (var o in G.vehicles) { if (!o || !o.Alive || o.team == p.team) continue; var l = p.transform.InverseTransformPoint(o.transform.position); if (l.z > -3 || l.z < -45 || Mathf.Abs(l.x) > 5 - l.z * .1f) continue; float close = Vector3.Dot(o.car.Body.linearVelocity - p.car.Body.linearVelocity, (p.transform.position - o.transform.position).normalized); if (close > 9 && -l.z / close < 1.3f) { Warn = true; break; } }
            if (Warn && !was && Time.unscaledTime > beep) { beep = Time.unscaledTime + 1.5f; AudioMan.UI("lock", .5f); }
        }
        void OnDestroy() { if (view) view.Release(); }
    }
}
