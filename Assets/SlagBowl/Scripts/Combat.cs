using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    public static class Explode
    {
        static readonly Collider[] cols = new Collider[64];
        static readonly HashSet<Object> seen = new HashSet<Object>();

        public static void Damage(Vector3 p, float radius, float dmg, float force, Vehicle owner, Vehicle skip, string source, Vehicle direct = null)
        {
            int n = Physics.OverlapSphereNonAlloc(p, radius, cols, Layers.Shootable, QueryTriggerInteraction.Ignore);
            var found = new List<(Vehicle v, float d)>(); var props = new List<Destructible>(); seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var rb = cols[i].attachedRigidbody; var v = rb ? rb.GetComponent<Vehicle>() : null;
                if (v != null) { if (v != skip && seen.Add(v)) found.Add((v, Vector3.Distance(p, cols[i].ClosestPoint(p)))); }
                else { var d = cols[i].GetComponentInParent<Destructible>(); if (d != null && seen.Add(d)) props.Add(d); }
            }
            Slick.Light(p, radius * .6f, owner);
            foreach (var (v, d) in found)
            {
                float k = v == direct ? 1 : Mathf.Lerp(1, .3f, d / radius); if (v == owner) k *= .3f; float push = force * k * Mathf.Clamp(1600 / v.def.mass, .5f, 1.3f), hold = v.isPlayer && v.car.Body && v.Alive ? v.car.Brace(push) : 1; push *= hold; /* the player can be thrown, but not juggled */
                if (v.car.Body && v.Alive) { v.car.Body.AddForce(((v.Center - p).normalized + Vector3.up * .55f) * push, ForceMode.VelocityChange); float big = push; var axis = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(v.Center - p, Vector3.up).normalized); v.car.Tumble(big > 5 ? big * .11f : 0, axis * Mathf.Min(5, big * .42f) + Random.onUnitSphere * force * k * hold * .12f); }
                v.Damage(dmg * k, owner, p, source);
            }
            n = Physics.OverlapSphereNonAlloc(p, radius, cols, 1 << Layers.Prop, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var d = cols[i].GetComponentInParent<Destructible>(); if (d != null && seen.Add(d)) props.Add(d); } // loose crates and barrels
            foreach (var d in props) if (d) d.Hit(dmg, owner); Prop.Blast(p, radius * 1.5f, force);
        }
    }

    public class Projectile : MonoBehaviour
    {
        Vehicle owner, target; WeaponDef w; Vector3 vel; float mult, born, trail; int bounces; static Mesh shell, rocket;

        public static void Fire(Vehicle owner, WeaponDef w, Vector3 pos, Vector3 vel, float mult, Vehicle target)
        {
            if (shell == null) { shell = Geo.Cylinder(.5f, 1, 8); rocket = Geo.Cylinder(.5f, 1, 8, .25f); }
            var go = new GameObject("Projectile"); go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vel));
            var p = go.AddComponent<Projectile>(); Highlights.Track(go.transform); p.owner = owner; p.w = w; p.vel = vel; p.mult = mult; p.target = target; p.born = Time.time; p.bounces = w.bounces;
            bool isRocket = w.sfx == "rocket", big = w.gravity > 0 || w.damage > 50;
            var vis = new GameObject("Vis"); vis.transform.SetParent(go.transform, false); vis.transform.localRotation = Quaternion.Euler(90, 0, 0);
            vis.transform.localScale = big ? new Vector3(.42f, .7f, .42f) : isRocket ? new Vector3(.2f, .8f, .2f) : new Vector3(.13f, 1.3f, .13f);
            vis.AddComponent<MeshFilter>().sharedMesh = isRocket ? rocket : shell;
            vis.AddComponent<MeshRenderer>().sharedMaterial = isRocket ? Assets.Surface("", new Color(.8f, .2f, .12f)) : big ? Assets.Surface("", new Color(.12f, .12f, .12f)) : Assets.Surface("", new Color(1, .75f, .3f), 0, 0, 5);
            if (isRocket || big)
            {
                var t = go.AddComponent<TrailRenderer>(); t.time = isRocket ? .28f : .2f; t.startWidth = .34f; t.endWidth = 0; t.sharedMaterial = Assets.Fx("fx_scorch_line", true, 3); t.startColor = new Color(1, .65f, .25f, .9f); t.endColor = new Color(1, .2f, .05f, 0); t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; float age = Time.time - born;
            if (age > w.life) { Boom(transform.position, null); return; }
            if (w.gravity > 0) vel += Vector3.down * w.gravity * dt;
            if (w.homing > 0 && target != null && target.Alive && age > .16f)
            {
                var to = target.Center + target.car.Body.linearVelocity * .12f - transform.position;
                float turn = w.homing * Mathf.Clamp01((age - .16f) * 3) * dt; vel = Vector3.RotateTowards(vel, to.normalized * vel.magnitude, turn * Mathf.Deg2Rad, 0);
            }
            float dist = vel.magnitude * dt; Vector3 pos = transform.position, dir = vel.normalized;
            // the first step starts behind the muzzle, so a shot cannot skip a car that touches the barrel
            float back = age < dt * 1.5f ? 1.2f : 0;
            if (Vehicle.Trace(pos - dir * back, dir, dist + back, .16f, age < .5f || w.bounces == 0 ? owner : null, out var h))
            {
                var v = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null;
                if (v == null && bounces > 0 && h.normal.y < .7f || v == null && bounces > 0 && Vector3.Dot(dir, h.normal) > -.5f)
                {
                    bounces--; vel = Vector3.Reflect(vel, h.normal); transform.position = h.point + h.normal * .25f; FX.Sparks(h.point, h.normal, 6, 12); AudioMan.Play("bounce", h.point, .25f, Random.Range(1.2f, 1.6f), 50);
                    var d = h.collider.GetComponentInParent<Destructible>(); if (d) d.Hit(w.damage * mult, owner); return;
                }
                Boom(h.point + h.normal * .2f, v, h.collider.GetComponentInParent<Destructible>()); return;
            }
            transform.position = pos + vel * dt; transform.rotation = Quaternion.LookRotation(vel);
            trail -= dt; if (w.sfx == "rocket" && trail <= 0) { trail = .025f; FX.Smoke(transform.position, .55f, .55f, .35f, -dir * 2, .6f); }
        }

        void Boom(Vector3 p, Vehicle direct, Destructible prop = null)
        {
            if (w.radius > 3) FX.Explosion(p, w.radius * (w.damage > 50 ? 1.15f : .85f), "explosion", Mathf.Clamp(w.damage / 40, .45f, 1));
            else { FX.Explosion(p, 1.3f, null); AudioMan.Play("crash", p, .25f, Random.Range(1.3f, 1.7f), 60); }
            Explode.Damage(p, w.radius, w.damage * mult, w.force, owner, null, w.name, direct);
            if (w.gravity > 0 && w.damage > 20) { FirePatch.Create(p, owner, 4.6f, 5.5f, owner ? owner.mods.special : 1); if (direct) direct.Ignite(owner, 2.5f); }
            Destroy(gameObject);
        }
    }

    public class FirePatch : MonoBehaviour
    {
        Vehicle owner; float t = 5.5f, tick, fx, R = 4.6f, power = 1;
        public static void Create(Vector3 p, Vehicle owner, float radius = 4.6f, float life = 5.5f, float power = 1)
        {
            if (Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 14, Layers.World, QueryTriggerInteraction.Ignore)) p = h.point;
            var f = new GameObject("Fire").AddComponent<FirePatch>(); f.transform.position = p; f.owner = owner; f.R = radius; f.t = life; f.power = power;
        }
        void Update()
        {
            t -= Time.deltaTime; tick -= Time.deltaTime; fx -= Time.deltaTime;
            while (fx <= 0) { fx += .1f / R; var r = Random.insideUnitCircle * R; FX.Flame(transform.position + new Vector3(r.x, .3f, r.y), Random.Range(1f, 2.1f), Vector3.up * 3, .5f); }
            if (tick <= 0) { tick = .3f; Slick.Light(transform.position, R * .8f, owner, true); foreach (var v in GameManager.I.vehicles) if (v && v.Alive && (v.transform.position - transform.position).sqrMagnitude < R * R * 1.2f) { if (v == owner && R < 4) continue; v.Ignite(owner, v == owner ? .5f : 1.6f); if (owner && v != owner) v.burnPower = power; } }
            if (t <= 0) Destroy(gameObject);
        }
    }

    public class Mine : MonoBehaviour
    {
        public static readonly List<Mine> All = new List<Mine>();
        Vehicle owner; float born; Vector3 vel; bool landed; Renderer lamp; int no;
        public static void Drop(Vehicle owner, Vector3 p, int no = -1)
        {
            var go = new GameObject("Mine"); go.transform.position = p; var m = go.AddComponent<Mine>(); Highlights.Track(go.transform); m.owner = owner; m.no = no; Net.MineKnown(no, m); m.born = Time.time; m.vel = owner.car.Body.linearVelocity * .3f;
            Geo.Obj("Base", Geo.Cylinder(.75f, .28f, 12, .55f), Assets.Surface("hazard", Color.white, .3f), go.transform, Vector3.up * .14f, Quaternion.identity);
            m.lamp = Geo.Obj("Lamp", Geo.Cylinder(.22f, .2f, 8), Assets.Surface("", new Color(1, .15f, .08f), 0, 0, 5), go.transform, Vector3.up * .34f, Quaternion.identity).GetComponent<Renderer>();
            AudioMan.Play("mine", p, .7f);
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Update()
        {
            if (!landed)
            {
                vel += Vector3.down * 25 * Time.deltaTime; var step = vel * Time.deltaTime;
                if (Physics.Raycast(transform.position + Vector3.up * .5f, Vector3.down, out var h, .5f - Mathf.Min(0, step.y) + .05f, Layers.World, QueryTriggerInteraction.Ignore)) { transform.position = h.point; transform.up = h.normal; landed = true; }
                else transform.position += step;
            }
            float age = Time.time - born; lamp.enabled = Mathf.Repeat(age, .6f) < .3f; if (age > 45) { Destroy(gameObject); return; }
            if (age < .5f || !Net.MineOurs(no)) return;
            foreach (var v in GameManager.I.vehicles)
            {
                if (!v || !v.Alive || v == owner && age < 2.5f || owner && v != owner && v.team == owner.team) continue;
                if ((v.transform.position - transform.position).sqrMagnitude < 3.1f * 3.1f) { Detonate(); return; }
            }
        }
        void Detonate() { Net.MineGone(no); Blow(); }
        public void Blow()
        {
            float k = owner ? owner.mods.damage * owner.mods.mineDamage : 1; FX.Explosion(transform.position + Vector3.up * .4f, 5.5f); Explode.Damage(transform.position + Vector3.up * .3f, 5.5f, GameTuning.I.mineDamage * k, 9, owner, null, "Mine");
            if (owner) for (int i = 0; i < owner.mods.mineCluster; i++) { float a = i * 6.283f / owner.mods.mineCluster; Projectile.Fire(owner, Bomblet, transform.position + Vector3.up, new Vector3(Mathf.Cos(a) * 9, 13, Mathf.Sin(a) * 9), owner.mods.damage, null); } Destroy(gameObject);
        }
        static readonly WeaponDef Bomblet = new WeaponDef { name = "Bomblet", damage = 18, radius = 4.5f, gravity = 24, force = 4, life = 4, sfx = "" };
    }

    public enum PickupKind { Weapon, Health, Turbo, Mines, Tire }

    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> All = new List<Pickup>();
        public PickupKind kind; public WeaponId weapon; public bool Ready { get { return respawn <= 0; } }
        float respawn; Transform vis; Color color; Renderer ring;

        public static Pickup Create(PickupKind k, WeaponId w, Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var h, 80, Layers.World, QueryTriggerInteraction.Ignore)) p = h.point;
            var go = new GameObject("Pickup " + k); go.transform.position = p; var u = go.AddComponent<Pickup>(); u.kind = k; u.weapon = w; u.Build(); return u;
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        static Material Glow(Color c, float e) { return Assets.Surface("", c, .3f, 0, e); }

        void Build()
        {
            color = kind == PickupKind.Health ? new Color(.25f, 1, .4f) : kind == PickupKind.Turbo ? new Color(.3f, .65f, 1) : kind == PickupKind.Mines ? new Color(1, .3f, .2f) : kind == PickupKind.Tire ? new Color(.95f, .97f, 1) : new Color(1, .72f, .2f);
            ring = Geo.Obj("Pad", Geo.Cylinder(1.5f, .08f, 24), Glow(color, 1.5f), transform, Vector3.up * .05f, Quaternion.identity).GetComponent<Renderer>();
            Geo.Obj("PadIn", Geo.Cylinder(1.25f, .1f, 24), Assets.Surface("", new Color(.06f, .06f, .07f)), transform, Vector3.up * .055f, Quaternion.identity);
            vis = new GameObject("Vis").transform; vis.SetParent(transform, false); vis.localPosition = Vector3.up * 1.3f;
            var glow = Glow(color, 1.1f);
            if (kind == PickupKind.Weapon)
            {
                var r = PackModel.BuildWeapon(weapon, vis, PackModel.GunMat((int)weapon)); r.root.localScale = Vector3.one * 1.25f; r.root.localPosition = new Vector3(0, -.3f, -.4f);
            }
            else if (kind == PickupKind.Health) { Geo.Obj("a", Geo.Box(new Vector3(1.3f, .42f, .42f)), glow, vis, Vector3.zero, Quaternion.identity); Geo.Obj("b", Geo.Box(new Vector3(.42f, 1.3f, .42f)), glow, vis, Vector3.zero, Quaternion.identity); }
            else if (kind == PickupKind.Turbo) for (int i = 0; i < 2; i++) { Geo.Obj("c", Geo.Cylinder(.3f, 1.1f, 12), glow, vis, new Vector3(i * .7f - .35f, 0, 0), Quaternion.identity); Geo.Obj("t", Geo.Cylinder(.3f, .3f, 12, .1f), Assets.Surface("metal", Color.white, .5f, .5f), vis, new Vector3(i * .7f - .35f, .63f, 0), Quaternion.identity); }
            else if (kind == PickupKind.Tire)
            {
                var q = Quaternion.Euler(0, 0, 90); Geo.Obj("r", Geo.Cylinder(.95f, .5f, 18), Assets.Flat(0x1B2026), vis, Vector3.zero, q); Geo.Obj("s", Geo.Cylinder(.97f, .16f, 18), Assets.Flat(0x2C333B), vis, Vector3.zero, q); Geo.Obj("h", Geo.Cylinder(.56f, .54f, 14), glow, vis, Vector3.zero, q); Geo.Obj("n", Geo.Cylinder(.24f, .6f, 8), Assets.Flat(0x39444F), vis, Vector3.zero, q);
            }
            else { Geo.Obj("m", Geo.Cylinder(.7f, .3f, 12, .5f), Assets.Surface("hazard", Color.white), vis, Vector3.zero, Quaternion.Euler(25, 0, 0)); Geo.Obj("l", Geo.Cylinder(.2f, .5f, 8), glow, vis, Vector3.zero, Quaternion.Euler(25, 0, 0)); }
            foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c);
        }

        void Update()
        {
            if (respawn > 0) { respawn -= Time.deltaTime; if (respawn <= 0) { vis.gameObject.SetActive(true); ring.enabled = true; FX.Glow(transform.position, color, 8); } return; }
            vis.Rotate(0, 75 * Time.deltaTime, 0, Space.World); vis.localPosition = Vector3.up * (1.35f + Mathf.Sin(Time.time * 2.2f + transform.position.x) * .18f);
            foreach (var v in GameManager.I.vehicles)
            {
                if (!v || !v.Alive || v.remote || !v.isPlayer && !GameManager.I.Derby) continue; var d = v.Center - (transform.position + Vector3.up); if (d.sqrMagnitude > 3.2f * 3.2f) continue;
                if (kind == PickupKind.Health && v.health >= v.maxHealth * .98f && !v.Broken || kind == PickupKind.Tire && !v.NeedsTire || kind == PickupKind.Turbo && v.car.turbo > 92 || kind == PickupKind.Mines && v.mines >= GameTuning.I.mineMax) continue;
                Take(v); break;
            }
        }

        void Take(Vehicle v)
        {
            Net.Took(this, v); var T = GameTuning.I; string msg = "";
            switch (kind)
            {
                case PickupKind.Health: v.Heal(v.maxHealth * T.healthPickup); msg = "REPAIRED"; break;
                case PickupKind.Tire: v.FixTires(99); msg = "NEW TIRES"; break;
                case PickupKind.Turbo: v.car.turbo = 100; msg = "TURBO FULL"; break;
                case PickupKind.Mines: v.mines = Mathf.Min(T.mineMax, v.mines + 2); msg = "+2 MINES"; break;
                default:
                    if (GameManager.I.match)
                    {   // the pad hands over the weapon it shows
                        int w = (int)weapon; bool fresh = v.level[w] == 0; if (fresh) { v.Give(w, 1); v.charge[w] = 2; if (v.isPlayer) v.Select(w); } else v.charge[w] = Mathf.Min(v.MaxCharge(w), v.charge[w] + 2); msg = (fresh ? "" : "MORE ") + T.weapons[w].name; break;
                    }
                    for (int i = 0; i < GameTuning.Guns; i++) if (v.level[i] > 0) v.charge[i] = Mathf.Min(v.MaxCharge(i), v.charge[i] + 1); msg = "WEAPONS CHARGED"; break;
            }
            if (v.isPlayer) { HUD.Toast(msg, color); AudioMan.UI(kind == PickupKind.Health ? "health" : kind == PickupKind.Tire ? "wrench" : "pickup"); } else AudioMan.Play("pickup", transform.position, .3f, 1, 40);
            Empty();
        }
        /// <summary>Somebody at another machine drove over it.</summary>
        public void Emptied(Vehicle v) { AudioMan.Play("pickup", transform.position, .3f, 1, 40); Empty(); }
        void Empty()
        {
            var T = GameTuning.I; FX.Glow(transform.position, color, 14); FX.Ring(transform.position, 6, color); respawn = kind == PickupKind.Tire ? GameTuning.I.tireRespawn : kind == PickupKind.Health ? (GameManager.I.match ? 35 : 9999) : T.pickupRespawn; vis.gameObject.SetActive(false); ring.enabled = false;
        }
    }
}

namespace SlagBowl
{
    /// <summary>Scrap dropped by wrecks. Flies to the player when close, or all at once when a fight ends.</summary>
    public class ScrapBit : MonoBehaviour
    {
        public static readonly List<ScrapBit> All = new List<ScrapBit>(); static Mesh mesh; int value, gift; bool mine; /* from a box the player broke: it follows the car, because a fast car is long gone when it lands */ Vector3 vel; float t; bool landed; public static bool Vacuum;
        public static void Burst(Vector3 p, int total, bool mine = false)
        {
            if (mesh == null) mesh = Geo.Cylinder(.34f, .16f, 6); int n = Mathf.Clamp(total / 2, 1, 14);
            for (int i = 0; i < n; i++)
            {
                var go = Geo.Obj("Scrap", mesh, Assets.Surface("", new Color(1, .66f, .12f), .4f, 0, 1.6f), null, p + Vector3.up, Random.rotation); var b = go.AddComponent<ScrapBit>(); b.mine = mine; b.value = total / n + (i < total % n ? 1 : 0); var d = Random.insideUnitCircle * 7; b.vel = new Vector3(d.x, Random.Range(6f, 11f), d.y);
            }
        }
        /// <summary>One bonus from a wooden box: 1 is a charge for every gun, 2 is some armor. It waits on the ground until the player can use it.</summary>
        public static void Gift(Vector3 p, int kind)
        {
            var go = new GameObject("Gift"); go.transform.SetPositionAndRotation(p + Vector3.up, Random.rotation); var b = go.AddComponent<ScrapBit>(); b.gift = kind; b.mine = true; var d = Random.insideUnitCircle * 4; b.vel = new Vector3(d.x, Random.Range(7f, 10f), d.y);
            if (kind == 2) { var m = Assets.Surface("", new Color(.25f, 1, .4f), .3f, 0, 1.4f); Geo.Obj("a", Geo.Box(new Vector3(1.05f, .34f, .34f)), m, go.transform, Vector3.zero, Quaternion.identity); Geo.Obj("b", Geo.Box(new Vector3(.34f, 1.05f, .34f)), m, go.transform, Vector3.zero, Quaternion.identity); }
            else { Geo.Obj("a", Geo.Cylinder(.24f, .8f, 12), Assets.Surface("", new Color(1, .8f, .3f), .5f, .4f, .9f), go.transform, Vector3.zero, Quaternion.identity); Geo.Obj("b", Geo.Cylinder(.24f, .42f, 12, .05f), Assets.Surface("", new Color(1, .25f, .12f), .4f, 0, 1.6f), go.transform, Vector3.up * .6f, Quaternion.identity); }
        }
        bool Useful(Vehicle p) { if (gift == 2) return p.health < p.maxHealth - 1; if (gift == 1) { for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0 && p.charge[i] < p.MaxCharge(i) - .05f) return true; return false; } return true; }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public void Collect()
        {
            var p = GameManager.I.player; if (gift == 0) GameManager.I.AddScrap(value);
            else if (p && p.Alive && gift == 2) { p.Mend(p.maxHealth * GameTuning.I.boxMend); AudioMan.UI("health", .5f); }
            else if (p && p.Alive) { for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0) p.charge[i] = Mathf.Min(p.MaxCharge(i), p.charge[i] + 1); HUD.Toast("+1 AMMO", new Color(1, .72f, .2f)); AudioMan.UI("pickup", .6f); }
            Destroy(gameObject);
        }
        void Update()
        {
            var p = GameManager.I.player; t += Time.deltaTime; transform.Rotate(90 * Time.deltaTime, 200 * Time.deltaTime, 0); if (!p || !p.Alive) return;
            Vector3 to = p.Center - transform.position; float d = Mathf.Max(.01f, to.magnitude);
            if (t > .5f && (Vacuum || (d < 11 * p.mods.magnet || mine && d < 90) && Useful(p))) { transform.position += to / d * Mathf.Min(d, (18 + t * 10 + p.car.Body.linearVelocity.magnitude) * Time.deltaTime); if (d < 2) Collect(); return; }
            if (landed) return; vel += Vector3.down * 24 * Time.deltaTime; var s = vel * Time.deltaTime;
            if (vel.y < 0 && Physics.Raycast(transform.position, Vector3.down, out var h, .4f - s.y, Layers.World, QueryTriggerInteraction.Ignore)) { transform.position = h.point + Vector3.up * .4f; landed = true; } else transform.position += s; if (transform.position.y < -5) Destroy(gameObject);
        }
    }

    public class Drone : MonoBehaviour
    {
        Vehicle owner; int index; float next; Transform gun;
        public static void Create(Vehicle v, int i)
        {
            var go = new GameObject("Drone"); go.transform.position = v.transform.position + Vector3.up * 4; var d = go.AddComponent<Drone>(); Highlights.Track(go.transform); d.owner = v; d.index = i; var body = Assets.Surface("metal", new Color(.95f, .62f, .15f), .4f, .2f);
            Geo.Obj("b", Geo.Cylinder(.5f, .28f, 8, .3f), body, go.transform, Vector3.zero, Quaternion.identity); Geo.Obj("e", Geo.Cylinder(.16f, .2f, 8), Assets.Surface("", new Color(.3f, .8f, 1), 0, 0, 4), go.transform, Vector3.up * .2f, Quaternion.identity); d.gun = Geo.Obj("g", Geo.Box(new Vector3(.14f, .14f, .9f)), Assets.Surface("metal", new Color(.2f, .22f, .25f)), go.transform, Vector3.down * .15f, Quaternion.identity).transform;
        }
        void Update()
        {
            if (!owner || !owner.Alive) { Destroy(gameObject); return; } float a = Time.time * 1.6f + index * 2.1f; var want = owner.transform.position + new Vector3(Mathf.Cos(a) * 3.2f, owner.rig.bounds.max.y + 2.2f + Mathf.Sin(Time.time * 3 + index) * .25f, Mathf.Sin(a) * 3.2f); transform.position = Vector3.Lerp(transform.position, want, Time.deltaTime * 14);
            Vehicle t = null; float bd = 42; foreach (var v in GameManager.I.vehicles) { if (!v || !v.Alive || v.team == owner.team) continue; float d = Vector3.Distance(v.Center, transform.position); if (d < bd) { bd = d; t = v; } } if (t == null || !GameManager.I.Fighting) return;
            var dir = (t.Center - transform.position).normalized; gun.rotation = Quaternion.LookRotation(dir); if (Time.time < next) return; next = Time.time + .24f;
            if (Vehicle.Trace(transform.position, dir, 46, .25f, owner, out var h)) { var v = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (v == null) return; v.Damage(4.5f * owner.mods.damage, owner, h.point, "Gun drone"); FX.Tracer(transform.position, h.point, new Color(.5f, .85f, 1)); FX.Sparks(h.point, h.normal, 2); AudioMan.Play("mg", transform.position, .16f, 1.5f, 50); }
        }
    }
}
