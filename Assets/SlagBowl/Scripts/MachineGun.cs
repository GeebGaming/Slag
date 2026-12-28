using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>The machine gun every car has, and the upgrades that change how it fires: more directions, a fan of bullets, bullets that go through cars or bounce off walls,
    /// a barrel that speeds up, and rounds that explode. What one bullet does to what it hits is in Vehicle.Hitscan.</summary>
    public partial class Vehicle
    {
        float mgSpin, mgClock = -1; int mgCount, mgFitted; Transform mgMounts;
        // what the last Hitscan ran into, so a bullet can go on from there
        bool mgStruck; RaycastHit mgHit; Vehicle mgCar; readonly List<Vehicle> mgThrough = new List<Vehicle>();
        /// <summary>How far the Gatling Motor has wound up, 0 to 1.</summary>
        public float MgSpin { get { return mgSpin; } }
        /// <summary>Directions the gun fires in: 1, 2 with a rear gun, 4 with side guns too.</summary>
        public int MgSides { get { return mods.mgSides >= 2 ? 4 : mods.mgSides == 1 ? 2 : 1; } }

        void MachineGun()
        {
            if (mgFitted != MgSides) FitGuns();
            var T = GameTuning.I; float dt = mgClock < 0 ? 0 : Mathf.Clamp(Now - mgClock, 0, .1f); mgClock = Now; bool on = fireMg && hasGun && !overheated;
            if (mods.mgSpin > 0) mgSpin = Mathf.MoveTowards(mgSpin, on ? 1 : 0, dt / (on ? T.mgSpinUp : T.mgSpinUp * .6f)); else mgSpin = 0;
            if (!on || Now < mgNext) return;
            // (the 1.12 stands for the frame the plain gun loses on every shot, so the card's percentage is true) a sped-up gun keeps the time it lost waiting for the next frame, or the extra speed would be rounded away
            mgNext = (mgSpin > 0 ? Mathf.Max(mgNext, Now - dt) : Now) + T.mgInterval * Mathf.Lerp(1, 1.12f, mgSpin) / (1 + mods.mgSpin * mgSpin);
            heat += T.mgHeat * mods.mgHeat * Mathf.Lerp(1, T.mgSpinHeat, mgSpin); if (heat >= 1) { heat = 1; if (!NoOverheat) { overheated = true; if (isPlayer) AudioMan.UI("empty"); } } if (isPlayer) Haptics.Tick(.22f);
            mgSide = -mgSide; if (mgSide == 0) mgSide = 1;
            bool boom = false; if (mods.mgBoom > 0 && ++mgCount >= (mods.mgBoom > 1 ? T.mgBoomEvery2 : T.mgBoomEvery)) { mgCount = 0; boom = true; }
            mgThrough.Clear(); int sides = MgSides, fan = 1 + 2 * Mathf.Min(2, mods.mgFan); float side = fan == 5 ? T.mgFanSide2 : T.mgFanSide; Vector3 front = Vector3.zero;
            for (int s = 0; s < sides; s++)
            {
                MgPort(s, mgSide, out var m, out var face); if (s == 0) front = m;
                var aim = s == 0 ? AimAssist(m, 11, T.mgRange) : SideAim(m, face, 9, T.mgRange);
                for (int k = 0; k < fan; k++)
                {
                    int off = k - fan / 2; var dir = Quaternion.Euler(Random.insideUnitSphere * .9f) * (Quaternion.AngleAxis(off * T.mgFanAngle, transform.up) * aim);
                    Bullet(m, dir, fan == 1 ? 1 : off == 0 ? T.mgFanMiddle : side, boom && off == 0);
                }
                mgThrough.Clear(); FX.Muzzle(m, face, .9f);
            }
            AudioMan.Play("mg", front, isPlayer ? .32f : .38f, Random.Range(.94f, 1.08f) * (1 + .22f * mgSpin), 70);
        }

        /// <summary>Where a barrel ends and the way it points. s: 0 front, 1 rear, 2 left, 3 right; pair -1 or 1 is the barrel of the pair.</summary>
        void MgPort(int s, int pair, out Vector3 at, out Vector3 face)
        {
            var b = rig.bounds; float y = Mathf.Lerp(b.min.y, b.max.y, .42f), x = pair * b.extents.x * .62f; Vector3 l;
            if (s == 0) { l = new Vector3(x, y, b.max.z + .2f); face = transform.forward; }
            else if (s == 1) { l = new Vector3(x, y, b.min.z - .2f); face = -transform.forward; }
            else { float d = s == 2 ? -1 : 1; l = new Vector3(b.center.x + d * (b.extents.x + .2f), y, b.center.z + pair * .4f); face = transform.right * d; }
            at = transform.TransformPoint(l);
        }

        /// <summary>The same small aim help the front gun has, for a gun that points another way.</summary>
        Vector3 SideAim(Vector3 from, Vector3 face, float cone, float range)
        {
            if (isPlayer && TargetRange.Running) { var t = TargetRange.Assist(from, face, cone, range); if (t != Vector3.zero) return t; }
            Vector3 best = Vector3.zero; float ba = 1e9f; var G = GameManager.I;
            if (G) foreach (var o in G.vehicles)
            {
                if (!o || o == this || !o.Alive || o.team == team || mgThrough.Contains(o)) continue; var d = o.Center + o.car.Body.linearVelocity * .02f - from; float m = d.magnitude; if (m > range || m < .01f) continue;
                float a = Vector3.Angle(face, d); if (a < cone + 60f / Mathf.Max(4, m) && a < ba) { ba = a; best = d / m; }
            }
            return best != Vector3.zero ? best : Vector3.Slerp(face, Vector3.ProjectOnPlane(face, Vector3.up).normalized, .3f);
        }

        /// <summary>One machine gun bullet, followed through cars and off walls as far as the upgrades allow.</summary>
        void Bullet(Vector3 m, Vector3 dir, float share, bool boom)
        {
            var T = GameTuning.I; var c = team == GameManager.I.myTeam ? new Color(1, .85f, .5f) : new Color(1, .4f, .3f); if (boom) c = new Color(1, .5f, .15f);
            int through = mods.mgPierce >= 2 ? 3 : mods.mgPierce, bounce = mods.mgBounce; float range = T.mgRange, dmg = T.mgDamage * mods.mg * mods.damage * share, back = 1.5f; mgThrough.Clear();
            for (int leg = 0; leg < 8 && range > 1; leg++)
            {
                Hitscan(m, dir, range, dmg, "Machine gun", c, mods.chill, true, share, back, mgThrough); if (!mgStruck) return;
                var h = mgHit; var car = mgCar; range -= (h.point - m).magnitude;
                if (boom) { boom = false; Burst(h.point + h.normal * .2f); }
                if (car) { if (through-- <= 0) return; mgThrough.Add(car); m = h.point; dir = SideAim(m, dir, 3, range); back = 0; dmg *= T.mgOnward; continue; }
                if (bounce-- <= 0 || h.collider && h.collider.GetComponentInParent<Destructible>()) return;
                m = h.point + h.normal * .35f; dir = Bank(m, dir, h.normal); back = 0; range = Mathf.Min(range, T.mgBounceRange); dmg *= T.mgOnward; mgThrough.Clear(); FX.Sparks(h.point, h.normal, 3, 12);
            }
        }

        /// <summary>The way a bullet leaves a wall: at the nearest rival it can see from there, else like a mirror.</summary>
        Vector3 Bank(Vector3 from, Vector3 dir, Vector3 normal)
        {
            Vector3 best = Vector3.zero; float bd = GameTuning.I.mgBounceRange; var G = GameManager.I;
            if (G) foreach (var o in G.vehicles)
            {
                if (!o || o == this || !o.Alive || o.team == team) continue; var d = o.Center - from; float m = d.magnitude; if (m > bd || m < .5f || Vector3.Dot(d / m, normal) < .05f) continue;
                if (Physics.Linecast(from, o.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) continue; bd = m; best = d / m;
            }
            return best != Vector3.zero ? best : Vector3.Reflect(dir, normal).normalized;
        }

        void Burst(Vector3 p)
        {
            var T = GameTuning.I; FX.Explosion(p, 2.2f, "explosion", .3f); Explode.Damage(p, T.mgBoomRadius, T.mgBoomDamage * mods.mg * mods.damage, 2.5f, this, this, "Explosive tips");
        }

        /// <summary>Bolts a pair of barrels on for every extra direction, so you can see where the bullets come from.</summary>
        void FitGuns()
        {
            mgFitted = MgSides; if (mgMounts) { if (Application.isPlaying) Destroy(mgMounts.gameObject); else DestroyImmediate(mgMounts.gameObject); } mgMounts = null; if (mgFitted < 2) return;
            mgMounts = new GameObject("Extra guns").transform; mgMounts.SetParent(rig.body, false); var steel = Assets.Surface("metal", new Color(.13f, .14f, .16f), .45f, .7f); var trim = Assets.Surface("metal", new Color(.95f, .62f, .15f), .4f, .2f); var flat = Quaternion.Euler(90, 0, 0);
            for (int s = 1; s < mgFitted; s++) for (int pair = -1; pair <= 1; pair += 2)
            {
                MgPort(s, pair, out var at, out var face); var g = new GameObject("Gun " + s).transform; g.SetParent(mgMounts, false); g.SetPositionAndRotation(at, Quaternion.LookRotation(face, transform.up));
                Geo.Obj("Housing", Geo.Box(new Vector3(.3f, .28f, .5f)), steel, g, new Vector3(0, 0, -.42f), Quaternion.identity); Geo.Obj("Band", Geo.Box(new Vector3(.33f, .31f, .1f)), trim, g, new Vector3(0, 0, -.3f), Quaternion.identity);
                Geo.Obj("Barrel", Geo.Cylinder(.075f, .5f, 14), steel, g, new Vector3(0, 0, -.02f), flat); Geo.Obj("Tip", Geo.Cylinder(.105f, .14f, 14), steel, g, new Vector3(0, 0, .16f), flat);
            }
        }
    }
}
