using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// The three newer roof guns (Laser, Nail Gun, Tow Hook) and the upgrades built on driving tricks:
    /// drift sparks, mini-turbos, flips, airtime and height.
    /// </summary>
    public partial class Vehicle
    {
        // ---- Laser: the longer it stays on one thing, the harder it burns
        [System.NonSerialized] public Object laserOn; [System.NonSerialized] public float laserHeat, laserSeen = -9;
        /// <summary>Damage multiplier for a beam that has stayed on its target for <paramref name="heat"/> seconds.</summary>
        public static float LaserRamp(float heat) { var T = GameTuning.I; return 1 + (T.laserMaxMult - 1) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(heat / T.laserRampTime)); }
        static readonly Color LaserCold = new Color(1, .18f, .12f), LaserHot = new Color(1, .85f, .6f);

        float laserUntil = -9; LaserBeam beam;
        /// <summary>True while the beam is burning. It outlasts one damage tick, so ticks and back-to-back charges join into one unbroken beam.</summary>
        public bool LaserOn { get { return Alive && weapon != null && weapon.id == WeaponId.Laser && Now <= laserUntil; } }
        /// <summary>How hot the beam is, 0 to 1.</summary>
        public float LaserGlow { get { return Mathf.Clamp01(laserHeat / GameTuning.I.laserRampTime); } }
        public static Color LaserColor(float k) { return Color.Lerp(LaserCold, LaserHot, k); }
        /// <summary>Where the beam runs right now: from the muzzle to the first thing in the way.</summary>
        public bool LaserPath(out Vector3 m, out Vector3 end, out RaycastHit h)
        {
            m = weapon.Muzzle(0); var t = manned ? null : RoofTarget; var at = t != null && t.Alive ? t.Center : manned ? aimHit : aimPoint ?? transform.position + transform.forward * 38;
            return LaserCast(m, (at - m).normalized, out end, out h);
        }
        bool LaserCast(Vector3 m, Vector3 dir, out Vector3 end, out RaycastHit h)
        {
            if (Trace(m - dir * 1.2f, dir, 1.2f, 0, this, out h)) { end = m; return true; } /* the muzzle is poking into something: burn that */
            float range = GameTuning.I.weapons[(int)WeaponId.Laser].aiMax + 30; bool hit = Physics.Raycast(m, dir, out h, range, Layers.Shootable | (1 << Layers.Prop), QueryTriggerInteraction.Ignore); end = hit ? h.point : m + dir * range; return hit;
        }

        /// <summary>One damage tick. The beam itself is drawn every frame by LaserBeam.</summary>
        void FireLaser(WeaponDef w, Vector3 m, Vector3 dir)
        {
            var T = GameTuning.I; Object hitThing = null; Vehicle hv = null; Destructible hd = null;
            if (LaserCast(m, dir, out var hp, out var h))
            {
                hv = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (hv == this) hv = null;
                hd = hv ? null : h.collider.GetComponentInParent<Destructible>(); hitThing = hv ? hv : (Object)hd;
            }
            // same target within the grace window: keep heating up; anything else starts again from cold
            float now = Now; if (hitThing != null && hitThing == laserOn && now - laserSeen <= T.laserGrace) laserHeat += w.interval; else laserHeat = 0;
            laserOn = hitThing; if (hitThing != null) laserSeen = now;
            float k = LaserGlow, dmg = w.damage * queuedMult * LaserRamp(laserHeat);
            if (hv && hv.team != team) hv.Damage(dmg, this, hp, w.name); else if (hd) hd.Hit(dmg, this);
            if (hitThing != null && h.rigidbody && !hv) h.rigidbody.AddForceAtPosition(dir * .4f, hp, ForceMode.VelocityChange);
            laserUntil = now + Mathf.Max(w.interval * 1.7f, Time.deltaTime * 1.5f); if (!Application.isPlaying) return;
            if (!beam) beam = LaserBeam.Create(this);
            if (h.collider) { if (!hv) Slick.Light(hp, .9f, this); FX.Glint(hp - dir * .15f, LaserColor(k), 1.1f + 1.3f * k); if (Random.value < .4f + k * .5f) FX.Sparks(hp, (h.normal - dir).normalized, 2 + (int)(k * 5), 8 + k * 6); }
        }

        // ---- Nail Gun: quick stream of nails that punch through the first car into a second, and chew tires
        void FireNails(WeaponDef w, Vector3 m, Vector3 dir)
        {
            dir = (dir + Random.insideUnitSphere * w.spread * .012f).normalized; float range = w.aiMax + 25; var stop = m + dir * range;
            var all = Physics.RaycastAll(m - dir * 1.2f, dir, range + 1.2f, Layers.Shootable, QueryTriggerInteraction.Ignore); System.Array.Sort(all, (x, y) => x.distance.CompareTo(y.distance)); int pierced = 0; var hitCars = new HashSet<Vehicle> { this };
            foreach (var h in all)
            {
                var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null;
                if (o) { if (!hitCars.Add(o)) continue; if (o.team != team) { o.Damage(w.damage * queuedMult * (pierced == 0 ? 1 : .6f), this, h.point, w.name); o.Shred(h.point, w.damage * queuedMult * .6f, this); FX.Sparks(h.point, -dir, 3, 10); } if (++pierced >= 2) { stop = h.point; break; } continue; }
                var d = h.collider.GetComponentInParent<Destructible>(); if (d) d.Hit(w.damage * queuedMult, this); stop = h.point; FX.Sparks(h.point, h.normal, 2, 8); break;
            }
            Prop.Shove(m, dir, (stop - m).magnitude, 3, w.damage, this); FX.Tracer(m, stop, new Color(.85f, .9f, 1)); if (shotIndex % 2 == 0) AudioMan.Play(w.sfx, m, .32f, Random.Range(1.35f, 1.55f), 80);
        }

        // ---- the driving-trick upgrades
        float sparkAcc;
        /// <summary>Spark Grinder: called every physics step while the car is drifting with sparks.</summary>
        public void DriftSparks(int tier, float dt)
        {
            if (mods.sparkDmg <= 0 || !Alive || GameManager.I == null || !GameManager.I.Live) return;
            sparkAcc += dt; if (sparkAcc < .2f) return; float t = sparkAcc; sparkAcc = 0; var rear = transform.TransformPoint(0, .3f, rig.bounds.min.z + .4f);
            foreach (var o in GameManager.I.vehicles.ToArray())
            {
                if (!o || o == this || !o.Alive || o.team == team || (o.Center - rear).magnitude > GameTuning.I.sparkReach) continue;
                o.Damage(mods.sparkDmg * tier * t, this, o.Center, "Spark grinder"); if (tier >= 2) o.Ignite(this, 1.2f); FX.Sparks(o.Center, Vector3.up, 6, 12);
            }
        }
        /// <summary>Boost Loader: a mini-turbo puts charge back into the gun in hand.</summary>
        public void MiniTurbo(int tier) { BuildDrift(tier); if (mods.miniReload <= 0 || current < 0 || level[current] == 0) return; charge[current] = Mathf.Min(MaxCharge(current), charge[current] + mods.miniReload * tier); }
        /// <summary>Stunt Credit: a clean flip landing repairs armor and adds turbo.</summary>
        public void Trick() { BuildTrick(); if (mods.stuntHeal <= 0) return; Mend(mods.stuntHeal); car.turbo = Mathf.Min(100, car.turbo + 20); FX.Ring(Center, 6, new Color(.4f, .8f, 1, .7f), .3f); }
        /// <summary>Hang Time and High Ground: extra damage from the air or from above.</summary>
        public float TrickDamage(Vehicle victim)
        {
            float k = 1; if (mods.airDmg > 0 && car && !car.Grounded) k *= 1 + mods.airDmg;
            if (mods.highGround > 0 && victim && Center.y - victim.Center.y > 2.5f) k *= 1 + mods.highGround; return k;
        }
    }

    /// <summary>The Tow Hook: a barbed hook on a cable that sticks in a rival and reels it in toward you, then rips free.</summary>
    public class TowHook : MonoBehaviour
    {
        public static readonly List<TowHook> Live = new List<TowHook>();
        public Vehicle owner, prey; WeaponDef w; float mult, t; Vector3 local; LineRenderer line; public bool Latched { get { return prey; } }
        public static TowHook Fire(Vehicle o, WeaponDef w, Vector3 m, Vector3 dir, float mult)
        {
            // pick the rival closest to the aim line inside a narrow cone, in plain sight
            Vehicle best = null; float bs = 1e9f; var G = GameManager.I;
            if (G) foreach (var v in G.vehicles) { if (!v || !v.Alive || v == o || v.team == o.team) continue; var d = v.Center - m; float a = Vector3.Angle(dir, d); if (d.magnitude > w.aiMax || a > (o.manned ? 6 : 14) || Physics.Linecast(m, v.Center, Layers.World, QueryTriggerInteraction.Ignore)) continue; float s = a * 2 + d.magnitude * .2f; if (s < bs) { bs = s; best = v; } }
            var h = new GameObject("Tow hook").AddComponent<TowHook>(); h.owner = o; h.w = w; h.mult = mult; Live.Add(h); Highlights.Track(h.transform);
            h.line = h.gameObject.AddComponent<LineRenderer>(); h.line.sharedMaterial = Assets.Fx("fx_scorch_line", true, 2); h.line.widthMultiplier = .09f; h.line.positionCount = 2; h.line.startColor = h.line.endColor = new Color(.75f, .78f, .8f);
            AudioMan.Play(w.sfx, m, .9f, .8f, 90);
            if (!best)
            {   // a miss: the cable whips out and drops
                Vector3 end = Physics.Raycast(m, dir, out var hit, w.aiMax, Layers.Shootable, QueryTriggerInteraction.Ignore) ? hit.point : m + dir * w.aiMax; h.line.SetPositions(new[] { m, end }); h.t = w.life - .25f;
                var ds = hit.collider ? hit.collider.GetComponentInParent<Destructible>() : null; if (ds) ds.Hit(w.damage, o); if (hit.rigidbody && hit.rigidbody.gameObject.layer == Layers.Prop) hit.rigidbody.AddForce(-dir * 14 + Vector3.up * 4, ForceMode.VelocityChange); return h;
            }
            h.prey = best; h.local = best.transform.InverseTransformPoint(best.Center); best.Damage(w.damage * mult, o, best.Center, w.name); FX.Sparks(best.Center, -dir, 14, 16); AudioMan.Play("clang", best.Center, .8f, .9f, 80); return h;
        }
        void FixedUpdate() { Step(Time.fixedDeltaTime); }
        public void Step(float dt)
        {
            t += dt; if (!owner || !owner.Alive || t > w.life || prey && !prey.Alive) { End(); return; }
            var a = owner.transform.TransformPoint(0, owner.rig.bounds.max.y * .8f, 0); if (!prey) { line.SetPosition(0, a); return; }
            var b = prey.transform.TransformPoint(local); line.SetPosition(0, a); line.SetPosition(1, b); var d = a - b; float m = d.magnitude; if (m < 7) { Rip(); return; }
            // reel in: the rival is dragged toward you (bosses resist), and you get tugged a little the other way
            var n = d / m; float pull = GameTuning.I.harpoonPull * (prey.boss ? .35f : 1);
            if (prey.car.walker) owner.car.Body.AddForce(-n * pull * .6f * dt, ForceMode.VelocityChange); // the mech does not budge: you get reeled in to it instead
            else { prey.car.Body.AddForce((n + Vector3.up * .08f) * pull * dt, ForceMode.VelocityChange); owner.car.Body.AddForce(-n * pull * .12f * dt, ForceMode.VelocityChange); } prey.car.slow = Mathf.Max(prey.car.slow, .35f);
        }
        void Rip() { if (prey) { prey.Damage(w.damage * .6f * mult, owner, prey.Center, w.name); FX.Sparks(prey.Center, Vector3.up, 16, 14); AudioMan.Play("clang", prey.Center, .7f, 1.2f, 80); } End(); }
        void End() { Live.Remove(this); if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject); }
    }
}
