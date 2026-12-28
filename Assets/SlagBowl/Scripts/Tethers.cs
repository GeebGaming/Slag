using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// Wrecking Flail upgrade: a spiked ball towed on a chain. The chain is simulated here (verlet points, rope constraints)
    /// instead of with physics joints, so it swings hard without yanking the car around. Damage grows with how fast the ball
    /// is moving into a rival, plus a small bite on any touch.
    /// </summary>
    public class Flail : MonoBehaviour
    {
        const int Links = 9; const float Gravity = 26;
        public Vehicle owner; Transform hitchT; Vector3 hitchLocal; float seg, radius, level, ratio = .05f;
        readonly Vector3[] p = new Vector3[Links + 1], q = new Vector3[Links + 1]; Transform ball; readonly Transform[] link = new Transform[Links];
        readonly Dictionary<Collider, float> next = new Dictionary<Collider, float>(); Vector3 lastHitch; float spin, clock; bool hadOwner; public float TopSpeed, LastHit; public static System.Action<string> Trace;
        public Vector3 Ball { get { return p[Links]; } } public Vector3 BallVelocity { get; private set; }
        static readonly Collider[] found = new Collider[24];

        /// <summary>One flail per copy of the upgrade: a second copy hangs a second ball off the other rear corner.</summary>
        public static Flail Create(Vehicle v)
        {
            var b = v.rig.bounds; if (v.mods.flail < 2) return Attach(v.rig.body, new Vector3(0, b.center.y * .75f, b.min.z - .15f), v, 1);
            float x = b.extents.x * .72f; var l = Attach(v.rig.body, new Vector3(-x, b.center.y * .75f, b.min.z - .15f), v, 1, -1); var r = Attach(v.rig.body, new Vector3(x, b.center.y * .75f, b.min.z - .15f), v, 1, 1, 7.4f);
            l.sibling = r; r.sibling = l; return l;
        }
        /// <summary>The other ball on the same car, kept apart so the two chains don't knot.</summary>
        [System.NonSerialized] public Flail sibling; float splay;
        /// <summary>Also used by the editor preview, where there is no Vehicle behind the hitch.</summary>
        public static Flail Attach(Transform hitch, Vector3 local, Vehicle v, int lvl, float side = 0, float length = 0)
        {
            var f = new GameObject("Flail").AddComponent<Flail>(); Highlights.Track(f.transform); f.owner = v; f.hitchT = hitch; f.hitchLocal = local; f.level = Mathf.Max(1, lvl); f.splay = side; float len = length > 0 ? length : lvl > 1 ? 8.2f : 6.6f; f.seg = len / Links; f.radius = lvl > 1 ? 1.05f : .85f;
            var h = hitch.TransformPoint(local); var back = -hitch.forward + hitch.right * side * .35f; back.y = 0; back = back.sqrMagnitude < .01f ? Vector3.back : back.normalized;
            for (int i = 0; i <= Links; i++) f.p[i] = f.q[i] = h + back * f.seg * i * .95f; f.lastHitch = h; f.hadOwner = v; f.Build(); Geo.Obj("Hitch", Geo.Box(new Vector3(.36f, .28f, .4f)), Steel, hitch, local + Vector3.forward * .1f, Quaternion.identity); return f;
        }
        static Material Steel { get { return Assets.Surface("metal", new Color(.32f, .33f, .35f), .45f, .9f); } }

        void Build()
        {
            var dark = Assets.Surface("metal", new Color(.16f, .16f, .17f), .35f, .85f); var tips = Assets.Surface("metal", new Color(.78f, .76f, .72f), .6f, 1);
            ball = new GameObject("Ball").transform; ball.SetParent(transform, false); Geo.Obj("Core", Geo.Puff(), dark, ball, Vector3.zero, Quaternion.identity).transform.localScale = Vector3.one * radius * 2;
            var spike = Geo.Cylinder(.2f, .62f, 6, 0); int n = 16; for (int i = 0; i < n; i++)
            {   // spikes spread evenly over the ball
                float y = 1 - (i + .5f) * 2 / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var s = Geo.Obj("Spike", spike, tips, ball, d * (radius * .9f + .27f), Quaternion.FromToRotation(Vector3.up, d)); s.transform.localScale = Vector3.one * (radius / .85f);
            }
            var lm = Geo.Box(new Vector3(.1f, .3f, 1)); for (int i = 0; i < Links; i++) link[i] = Geo.Obj("Link", lm, Steel, transform, Vector3.zero, Quaternion.identity).transform;
        }

        void FixedUpdate()
        {
            if (!hitchT || hadOwner && !owner) { Destroy(gameObject); return; }
            float dt = Time.fixedDeltaTime; if (dt <= 0) return; Vector3 h1 = hitchT.TransformPoint(hitchLocal);
            if ((h1 - lastHitch).magnitude > 8) { for (int i = 0; i <= Links; i++) p[i] = q[i] = h1 - hitchT.forward * seg * i; lastHitch = h1; } // the car was teleported
            Vector3 carImpulse = Vector3.zero, from = p[Links]; const int Sub = 4; float h = dt / Sub;
            for (int s = 1; s <= Sub; s++)
            {
                p[0] = q[0] = Vector3.Lerp(lastHitch, h1, s / (float)Sub);
                for (int i = 1; i <= Links; i++)
                {
                    var v = p[i] - q[i]; q[i] = p[i]; bool heavy = i == Links; float r = heavy ? radius : .1f;
                    if (Physics.Raycast(p[i] + Vector3.up * 2.5f, Vector3.down, out var g, 2.5f + r + .3f, Layers.World, QueryTriggerInteraction.Ignore) && p[i].y < g.point.y + r + .02f)
                    {   // on the ground: scrape, and lose some speed sideways
                        float k = Mathf.Exp(-(heavy ? 1.6f : 4) * h); v.x *= k; v.z *= k; if (v.y < 0) v.y *= -.18f;
                    }
                    else v *= .9995f;
                    p[i] += v + Vector3.down * Gravity * h * h;
                }
                Vector3 before = p[Links] - q[Links];
                for (int it = 0; it < 8; it++) for (int i = 0; i < Links; i++)
                {   // a chain only resists stretching
                    var d = p[i + 1] - p[i]; float len = d.magnitude; if (len <= seg || len < 1e-5f) continue; float wa = i == 0 ? 0 : 1, wb = i + 1 == Links ? .22f : 1, w = wa + wb; var c = d * ((len - seg) / len);
                    p[i] += c * (wa / w); p[i + 1] -= c * (wb / w);
                }
                carImpulse += (p[Links] - q[Links]) - before;
                for (int i = 1; i <= Links; i++) Ground(i, i == Links ? radius : .1f);
                Walls();
                if (sibling && sibling.isActiveAndEnabled)
                {   // the two balls bump off each other, and each leans gently toward its own side so the chains rarely cross
                    var d = p[Links] - sibling.p[Links]; float m = d.magnitude, min = radius + sibling.radius + .25f; if (m < min && m > 1e-4f) p[Links] += d / m * (min - m) * .5f;
                    p[Links] += hitchT.right * splay * 1.2f * h * h * Gravity * .2f;
                }
            }
            lastHitch = h1; BallVelocity = (p[Links] - q[Links]) / h; if (BallVelocity.magnitude > 70) { BallVelocity = BallVelocity.normalized * 70; q[Links] = p[Links] - BallVelocity * h; }
            TopSpeed = Mathf.Max(TopSpeed, BallVelocity.magnitude);
            // the ball's weight tugs the car a little, so a whip feels heavy
            if (owner && owner.car && owner.car.Body) owner.car.Body.AddForceAtPosition(-carImpulse / h * ratio, h1, ForceMode.Acceleration);
            Hits(dt, from);
        }

        void Ground(int i, float r)
        {
            if (Physics.Raycast(p[i] + Vector3.up * 2.5f, Vector3.down, out var g, 2.5f + r, Layers.World, QueryTriggerInteraction.Ignore) && p[i].y < g.point.y + r) { p[i].y = g.point.y + r; if (q[i].y < p[i].y) q[i].y = p[i].y; } // resting on the ground must not launch it
        }
        void Walls()
        {
            var a = q[Links]; var d = p[Links] - a; float m = d.magnitude; if (m < 1e-4f) return;
            if (Physics.SphereCast(a, radius * .9f, d / m, out var w, m, Layers.World, QueryTriggerInteraction.Ignore) && w.normal.y < .6f)
            {   // bounce off walls and scenery
                var v = d; p[Links] = a + d / m * w.distance + w.normal * .02f; v = Vector3.Reflect(v, w.normal) * .45f; q[Links] = p[Links] - v;
                if (m / Time.fixedDeltaTime * 4 > 14) { FX.Sparks(w.point, w.normal, 10, 10); AudioMan.Play("clang", w.point, .5f, Random.Range(.8f, 1), 70); }
            }
        }

        static readonly RaycastHit[] swept = new RaycastHit[8];
        void Hits(float dt, Vector3 from)
        {
            clock += dt; var b = p[Links]; var d = b - from; float m = d.magnitude;
            // sweep the whole path of the ball this step, so a fast whip cannot skip through a car
            if (m > .05f) { int ns = Physics.SphereCastNonAlloc(from, radius, d / m, swept, m + .15f, 1 << Layers.Vehicle, QueryTriggerInteraction.Ignore); for (int k = 0; k < ns; k++) if (swept[k].distance > 0) Strike(swept[k].collider, swept[k].point, swept[k].normal); }
            int n = Physics.OverlapSphereNonAlloc(p[Links], radius + .2f, found, (1 << Layers.Vehicle) | (1 << Layers.Prop) | Layers.World, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++)
            {
                var c = found[k]; if (next.TryGetValue(c, out var t) && clock < t) continue; var rb = c.attachedRigidbody;
                if (rb && rb.GetComponent<Vehicle>()) { var cp = c.ClosestPoint(p[Links]); var nrm = p[Links] - cp; if (nrm.sqrMagnitude < 1e-4f) nrm = p[Links] - rb.worldCenterOfMass; Strike(c, cp, nrm.normalized); continue; }
                var de = c.GetComponentInParent<Destructible>(); float sp = BallVelocity.magnitude; if (de && sp > 6) { next[c] = clock + .4f; de.Hit(sp * .8f, owner); continue; }
                if (rb && !rb.isKinematic && rb.gameObject.layer == Layers.Prop) { next[c] = clock + .25f; rb.AddForce(BallVelocity * .6f + Vector3.up * 3, ForceMode.VelocityChange); var dd = rb.GetComponent<Destructible>(); if (dd && BallVelocity.magnitude > 7) dd.Hit(BallVelocity.magnitude * .6f, owner); }
            }
        }

        void Strike(Collider c, Vector3 cp, Vector3 nrm)
        {
            var rb = c.attachedRigidbody; var o = rb ? rb.GetComponent<Vehicle>() : null; if (!o || o == owner || !o.Alive || owner && o.team == owner.team) return; if (next.TryGetValue(c, out var t) && clock < t) return; Trace?.Invoke("strike " + o.driver + " v" + BallVelocity.magnitude.ToString("0") + " rel" + (BallVelocity - rb.GetPointVelocity(cp)).magnitude.ToString("0") + " n" + nrm.ToString("0.0") + " hp" + o.health.ToString("0") + " fight" + GameManager.I.Fighting);
            var rel = BallVelocity - rb.GetPointVelocity(cp); float speed = Mathf.Max(0, -Vector3.Dot(rel, nrm)), dmg = (6 + speed * 1.6f + speed * speed * .035f) * (level > 1 ? 1.35f : 1) * (owner ? owner.mods.damage : 1);
            foreach (var x in o.GetComponentsInChildren<Collider>()) next[x] = clock + .4f; LastHit = Mathf.Max(LastHit, dmg); if (owner) o.Damage(dmg, owner, cp, "Wrecking flail");
            // the ball bounces off, the rival gets knocked aside
            p[Links] = cp + nrm * (radius + .05f); var bv = rb.GetPointVelocity(cp) + rel - nrm * Vector3.Dot(rel, nrm) * 1.45f; q[Links] = p[Links] - bv * Time.fixedDeltaTime / 4;
            rb.AddForceAtPosition(-nrm * Mathf.Min(11, speed * .32f), cp, ForceMode.VelocityChange);
            if (speed > 26) o.car.Tumble(.5f, Vector3.Cross(Vector3.up, -nrm) * Mathf.Min(4, speed * .1f));
            FX.Sparks(cp, nrm, 6 + (int)speed, 8 + speed * .5f); AudioMan.Play(speed > 14 ? "crash" : "clang", cp, Mathf.Clamp01(.35f + speed / 30), Random.Range(.85f, 1.1f), 110);
            if (owner && owner.isPlayer && speed > 14) ChaseCamera.Kick(Mathf.Clamp01(speed / 40));
        }

        void LateUpdate()
        {
            if (!ball) return; Vector3 h1 = hitchT ? hitchT.TransformPoint(hitchLocal) : p[0];
            for (int i = 0; i < Links; i++) { var a = i == 0 ? h1 : p[i]; var d = p[i + 1] - a; float len = d.magnitude; if (len < 1e-4f) continue; link[i].position = a + d * .5f; link[i].rotation = Quaternion.LookRotation(d / len) * Quaternion.Euler(0, 0, i % 2 * 90); link[i].localScale = new Vector3(1, 1, len * 1.08f); }
            ball.position = p[Links]; var v = BallVelocity; v.y = 0; if (v.sqrMagnitude > .01f) { spin = v.magnitude * Time.deltaTime / radius * Mathf.Rad2Deg; ball.Rotate(Vector3.Cross(Vector3.up, v.normalized), spin, Space.World); }
        }

        /// <summary>Editor checks: step the simulation by hand.</summary>
        public void Step() { FixedUpdate(); LateUpdate(); }
    }

    /// <summary>The Harpooner's gun: fires a barbed spear on a cable, then brakes and reverses to drag its catch.</summary>
    public partial class HarpoonGun : MonoBehaviour
    {
        public Vehicle v; Transform turret, tip; float ready; public Harpoon shot; public bool Holding { get { return shot && shot.Stuck; } }
        public static HarpoonGun Fit(Vehicle v)
        {
            var g = v.gameObject.AddComponent<HarpoonGun>(); g.v = v; g.ready = Time.time + Random.Range(2f, 4f); var steel = Assets.Surface("metal", new Color(.28f, .3f, .32f), .45f, .85f); var brass = Assets.Surface("metal", new Color(.85f, .62f, .25f), .5f, 1);
            g.turret = new GameObject("Harpoon gun").transform; g.turret.SetParent(v.rig.socket, false); Highlights.Track(g.turret); Geo.Obj("Base", Geo.Cylinder(.5f, .3f, 10), steel, g.turret, Vector3.up * .15f, Quaternion.identity); Geo.Obj("Body", Geo.Box(new Vector3(.5f, .45f, 1.1f)), steel, g.turret, new Vector3(0, .5f, 0), Quaternion.identity);
            Geo.Obj("Barrel", Geo.Cylinder(.13f, 1.5f, 8), steel, g.turret, new Vector3(0, .55f, .9f), Quaternion.Euler(90, 0, 0)); Geo.Obj("Spool", Geo.Cylinder(.3f, .5f, 10), brass, g.turret, new Vector3(0, .5f, -.45f), Quaternion.Euler(0, 0, 90));
            g.tip = Geo.Obj("Tip", Harpoon.Head, brass, g.turret, new Vector3(0, .55f, 1.85f), Quaternion.Euler(90, 0, 0)).transform; return g;
        }
        public Vector3 Muzzle { get { return turret.TransformPoint(new Vector3(0, .55f, 1.7f)); } }

        /// <summary>Called by the driver every frame with its current target.</summary>
        public void Think(Vehicle t, float dist, bool see)
        {
            if (!t) return; var to = t.Center - turret.position; to.y = 0; if (to.sqrMagnitude > .1f) turret.rotation = Quaternion.RotateTowards(turret.rotation, Quaternion.LookRotation(to), 240 * Time.deltaTime);
            tip.gameObject.SetActive(!shot && Time.time > ready - 1.5f); if (shot || Time.time < ready || !see || dist < 8 || dist > 42) return;
            if (Vector3.Angle(turret.forward, to) > 12) return; shot = Harpoon.Fire(this, t); ready = Time.time + 9; Net.Hooked(v, t);
        }
        public void Released() { shot = null; ready = Mathf.Max(ready, Time.time + 6); }
    }

    public class Harpoon : MonoBehaviour
    {
        public HarpoonGun gun; Vehicle target, hooked; Vector3 at, vel, local; float life, len, strain; bool caught; public bool Stuck { get { return hooked; } }
        Transform head; readonly Transform[] rope = new Transform[8]; static Mesh head0, rope0;
        public static Mesh Head { get { if (!head0) head0 = Geo.Cylinder(.16f, .7f, 6, 0); return head0; } }

        public static Harpoon Fire(HarpoonGun g, Vehicle t)
        {
            var h = new GameObject("Harpoon").AddComponent<Harpoon>(); Highlights.Track(h.transform); h.gun = g; h.target = t; h.at = g.Muzzle; float d = Vector3.Distance(h.at, t.Center); var lead = t.Center + t.car.Body.linearVelocity * (d / 80) * .9f; h.vel = (lead - h.at).normalized * 80 + Vector3.up * 2; h.life = .9f; h.Build();
            AudioMan.Play("rail", h.at, .7f, 1.5f, 110); FX.Muzzle(h.at, h.vel.normalized, 1.2f); return h;
        }
        /// <summary>Editor preview: a cable already in place.</summary>
        public static Harpoon Preview(HarpoonGun g, Vehicle t, Vector3 point) { var h = new GameObject("Harpoon").AddComponent<Harpoon>(); h.gun = g; h.Build(); h.target = h.hooked = t; h.caught = true; h.local = t.transform.InverseTransformPoint(point); h.len = Vector3.Distance(g.Muzzle, point) * .9f; h.LateUpdate(); return h; }

        void Build()
        {
            var brass = Assets.Surface("metal", new Color(.85f, .62f, .25f), .5f, 1); head = Geo.Obj("Head", Head, brass, transform, Vector3.zero, Quaternion.identity).transform; if (!rope0) rope0 = Geo.Cylinder(.045f, 1, 5);
            var cable = Assets.Surface("", new Color(.12f, .12f, .12f), .3f, .2f); for (int i = 0; i < rope.Length; i++) { rope[i] = Geo.Obj("Cable", rope0, cable, transform, Vector3.zero, Quaternion.identity).transform; var r = rope[i].GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; if (!gun || !gun.v || !gun.v.Alive) { Let(false); return; }
            if (caught && !hooked) { Let(false); return; }
            if (!hooked)
            {   // in flight
                life -= dt; vel += Vector3.down * 9 * dt; var step = vel * dt;
                if (Vehicle.Trace(at, step.normalized, step.magnitude, .3f, gun.v, out var h))
                {
                    var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null;
                    if (o && o != gun.v && o.team != gun.v.team && o.Alive)
                    {
                        hooked = o; caught = true; local = o.transform.InverseTransformPoint(h.point); len = Mathf.Clamp(Vector3.Distance(gun.Muzzle, h.point), 8, 16); life = 5.5f; o.Damage(9 * gun.v.mods.damage, gun.v, h.point, "Harpoon");
                        FX.Sparks(h.point, h.normal, 14, 12); AudioMan.Play("clang", h.point, 1, .8f, 120); if (o.isPlayer) { HUD.Toast("HARPOONED! TURBO TO RIP FREE", new Color(1, .35f, .2f)); ChaseCamera.Kick(.6f); }
                        return;
                    }
                    FX.Sparks(h.point, h.normal, 8, 8); AudioMan.Play("clang", h.point, .6f, 1.2f, 80); Let(false); return;
                }
                at += step; if (life <= 0) Let(false); return;
            }
            if (!hooked.Alive) { Let(false); return; }
            // hooked: the cable acts like a stiff spring that only pulls
            life -= dt; var A = gun.Muzzle; var B = hooked.transform.TransformPoint(local); var d = B - A; float dist = d.magnitude; len = Mathf.MoveTowards(len, 7, dt * 1.2f); var dir = d / Mathf.Max(.01f, dist);
            hooked.car.slow = Mathf.Max(hooked.car.slow, .5f); bool boost = hooked.car.Boosting;
            if (dist > len)
            {
                var hb = hooked.car.Body; var gb = gun.v.car.Body; float apart = Vector3.Dot(hb.GetPointVelocity(B) - gb.linearVelocity, dir), pull = Mathf.Min(boost ? 26 : 46, (dist - len) * 20 + Mathf.Max(0, apart) * 5); float mh = hb.mass, mg = gb.mass;
                // the Harpooner digs in like an anchor: its catch feels nearly all of the pull
                hb.AddForceAtPosition(-dir * pull * mh, B, ForceMode.Force); gb.AddForce(dir * pull * mg * .12f, ForceMode.Force);
                // flooring it on turbo strains the cable until it snaps
                if (boost) strain += dt * (dist - len > .5f ? 1 : .5f); if (strain > 1.2f || dist > 45) { Snap(B); return; }
            }
            if (life <= 0) Let(true);
        }
        void Snap(Vector3 p) { FX.Sparks(p, Vector3.up, 26, 16); AudioMan.Play("clang", p, 1, 1.4f, 120); if (hooked && hooked.isPlayer) HUD.Toast("RIPPED FREE", new Color(.4f, .9f, .75f)); Let(false); }
        void Let(bool reel) { if (gun) gun.Released(); if (reel && hooked && hooked.isPlayer) HUD.Toast("CABLE RELEASED", new Color(.8f, .8f, .8f)); hooked = null; Destroy(gameObject); }

        void LateUpdate()
        {
            if (!gun || !head) return; var A = gun.Muzzle; var B = hooked ? hooked.transform.TransformPoint(local) : at; var d = B - A; float dist = d.magnitude; if (dist < .01f) return;
            float sag = hooked && dist < len ? Mathf.Sqrt(len * len - dist * dist) * .45f : 0; Vector3 P(float u) { return A + d * u + Vector3.down * sag * 4 * u * (1 - u); }
            for (int i = 0; i < rope.Length; i++) { Vector3 a = P(i / (float)rope.Length), b = P((i + 1) / (float)rope.Length), s = b - a; rope[i].position = (a + b) * .5f; rope[i].rotation = Quaternion.FromToRotation(Vector3.up, s); rope[i].localScale = new Vector3(1, s.magnitude, 1); }
            head.position = B; head.rotation = Quaternion.FromToRotation(Vector3.up, d / dist);
        }
    }
}
