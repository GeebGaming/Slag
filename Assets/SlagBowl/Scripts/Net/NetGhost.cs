using System;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>What a car's owner reports about it, thirty times a second.</summary>
    public class NetGhost { public double t; public Vector3 pos, vel, spin; public Quaternion rot; public bool grounded; }

    public partial class Vehicle
    {
        /// <summary>Online: the car's number, whose machine drives it, and whether a person does. remote: it belongs to another machine, and this one only shows it.</summary>
        [NonSerialized] public int netId = 255, owner; /* the friend who drives this gang car, or -1 */ [NonSerialized] public int pilot = -1; [NonSerialized] public bool remote, human; public readonly NetGhost ghost = new NetGhost();
        float netBefore; public bool Ours { get { return !remote; } }

        public void WriteState(NetBuf w)
        {
            var b = car.Body; int f = (car.Grounded || flying || car.walker ? 1 : 0) | (car.Boosting ? 2 : 0) | (car.Skidding ? 4 : 0) | (fireMg && hasGun && !overheated ? 8 : 0) | (manned ? 16 : 0) | (car.cmd.drift ? 32 : 0) | (car.MiniBoost > 0 ? 64 : 0) | (aimPoint.HasValue ? 128 : 0);
            w.Byte(netId); w.Byte(f); w.Bool(slick && slick.Pouring); w.V3(b.position); w.Rot(b.rotation); w.H3(b.linearVelocity); w.H3(b.angularVelocity); w.SByte(Mathf.RoundToInt(car.cmd.throttle * 100)); w.SByte(Mathf.RoundToInt(car.cmd.steer * 100)); w.Byte(car.DriftTier); w.SByte(current);
            w.H3((manned ? aimHit : aimPoint ?? transform.position) - b.position); var t = manned ? lockOn : target; w.Byte(t ? t.netId : 255); w.Half(health); w.Half(barrier); w.Byte(FlatMask); w.Byte(PanelMask);
        }
        /// <summary>Always reads the whole report, also when v is null because the car is gone or the sender may not speak for it.</summary>
        public static void ReadState(NetBuf r, Vehicle v, double t, Net net)
        {
            int f = r.RByte(); bool pour = r.RBool(); Vector3 pos = r.RV3(); var rot = r.RRot(); Vector3 vel = r.RH3(), spin = r.RH3(); float thr = r.RSByte() / 100f, st = r.RSByte() / 100f; int tier = Mathf.Min(r.RByte(), 3), gun = r.RSByte(); var aim = r.RH3(); int tg = r.RByte(); float hp = r.RHalf(), bar = r.RHalf(); int flats = r.RByte(), gone = r.RByte();
            if (!v || !v.Alive || t <= v.ghost.t) return; var g = v.ghost; g.t = t; g.pos = pos; g.rot = rot; g.vel = vel; g.spin = spin; g.grounded = (f & 1) != 0;
            v.car.GhostLook((f & 1) != 0, (f & 2) != 0, (f & 4) != 0, (f & 64) != 0, tier, new DriveCommand { throttle = thr, steer = st, drift = (f & 32) != 0, turbo = (f & 2) != 0 });
            v.fireMg = (f & 8) != 0; v.overheated = false; bool own = CrewGuns.OwnAim(v), man = (f & 16) != 0; v.manned = man || CrewGuns.Rider(v); if (man && !own) v.aimHit = pos + aim; v.aimPoint = !v.manned && (f & 128) != 0 ? pos + aim : (Vector3?)null; var o = net.Car(tg); v.target = o; if (!own) v.lockOn = man ? o : null;
            if (hp > 0) v.health = Mathf.Min(hp, v.maxHealth); v.barrier = bar; if (gun >= 0 && gun < GameTuning.Guns && gun != v.current && v.queued == 0) { v.level[gun] = Mathf.Max(1, v.level[gun]); v.current = gun; v.Mount(gun); } v.WearLike(flats, gone); if (v.slick) v.slick.NetPour(pour);
        }
        /// <summary>Loses or regains the same tires and panels as the real car.</summary>
        void WearLike(int flats, int gone)
        {
            int f = FlatMask, p = PanelMask; if (f == flats && p == gone) return; if ((f & ~flats) != 0) FixTires(99); if ((p & ~gone) != 0) FixPanels(99); popNext = 0;
            for (int i = 0; i < tires.Count; i++) if ((flats >> i & 1) == 1 && !tires[i].flat) { popNext = 0; BlowTire(i, null); } foreach (var q in panels) if ((gone >> q.id & 1) == 1 && q.state != 2) Drop(q);
        }

        /// <summary>Another machine's shot reached one of our cars.</summary>
        public void NetHit(float dmg, Vehicle by, Vector3 p, string src, bool feedback) { netApplying = true; try { Damage(dmg, by, p, src, feedback); } finally { netApplying = false; } }
        static bool netApplying;
        /// <summary>Who decides about this damage. True: not this machine, stop here.</summary>
        bool NetRoute(float dmg, Vehicle by, Vector3 p, string src, bool feedback)
        {
            if (!Net.Fight || netApplying && Ours) return false; if (by != null && by != this ? !by.Ours : !Ours) return true; /* the shooter's machine reports it; dangers without a shooter belong to the car they hurt */
            if (Ours) return false; if (by.team != team) Net.Hit(this, dmg, by, p, src, feedback); return true;
        }
        /// <summary>The owner says this car was hurt: show it, and give our own player the credit.</summary>
        public void NetHurt(Vehicle by, float took, float hp, float bar, Vector3 p, string src, bool blocked, bool crit)
        {
            if (!Alive) return; if (hp > 0) health = Mathf.Min(hp, maxHealth); barrier = bar; lastHitTime = Time.time; bool mine = by && by.isPlayer && by != this; if (isPlayer) { HUD.Hurt(took, by ? by.transform.position : p); if (took > 8) ChaseCamera.Kick(Mathf.Min(.7f, took * .02f)); } if (by && by != this) { lastAttacker = by; by.damageDealt += took; if (by.Ours && by.mods.leech > 0) by.Mend(took * by.mods.leech); }
            if (blocked) { FX.Ring(Center, 5, new Color(.3f, .65f, 1, .6f), .25f); if (mine) HitFeel.Landed(this, 0, p, by, src, true, false); return; }
            if (mine) { HUD.DamageDealt(this, took, p, crit); HitFeel.Landed(this, took, p, by, src, false, crit); } HitLook(took, p); UpdatePlates(by);
        }
        public void NetDead(Vehicle by, float before, string src)
        {
            if (!Alive) return; health = 0; if (by && by != this) { if (by.Ours) by.BuildKill(src); if (by.isPlayer) { GameManager.I.PlayerKill(this, before, src); HitFeel.Killed(this, by, src); } } Die(by, src);
        }
        public void NetFire(int gun, bool man, Vector3 aim, Vehicle at)
        {
            if (!Alive) return; queued = 0; level[gun] = Mathf.Max(1, level[gun]); if (current != gun || weapon == null) { current = gun; Mount(gun); } charge[gun] = 2; specNext = 0; manned = man; if (man) { aimHit = aim; lockOn = at; } else { target = at; aimPoint = at || aim == Vector3.zero ? (Vector3?)null : aim; } FireSpecial();
        }
        public void NetStop() { queued = 0; }
    }

    public partial class CarController
    {
        /// <summary>From now on this car follows its owner's reports. It stays a solid body, so cars still slam into each other.</summary>
        public void Ghost() { Body.useGravity = false; Body.linearDamping = Body.angularDamping = 0; Body.maxAngularVelocity = 25; }
        /// <summary>It is ours after all, or a wreck: normal physics again.</summary>
        public void Unghost() { Body.useGravity = true; Body.linearDamping = .02f; Body.angularDamping = .6f; Body.maxAngularVelocity = 7; }
        public void GhostLook(bool grounded, bool boost, bool skid, bool mini, int tier, DriveCommand c) { Grounded = grounded; Boosting = boost; Skidding = skid; miniT = mini ? .15f : 0; DriftTier = tier; cmd = c; }

        /// <summary>Where the owner's last report puts the car now: carried on for as long as the report is old, along the curve it was driving.</summary>
        public static void Foresee(NetGhost g, float age, float gravity, out Vector3 pos, out Vector3 vel, out Quaternion rot)
        {
            float turn = g.spin.magnitude; var ax = turn > .001f ? g.spin / turn : Vector3.up; rot = Quaternion.AngleAxis(turn * age * Mathf.Rad2Deg, ax) * g.rot;
            if (g.grounded) { float yaw = g.spin.y * age * Mathf.Rad2Deg; vel = Quaternion.AngleAxis(yaw, Vector3.up) * g.vel; pos = g.pos + Quaternion.AngleAxis(yaw * .5f, Vector3.up) * g.vel * age; }
            else { vel = g.vel + Vector3.down * gravity * age; pos = g.pos + g.vel * age + Vector3.down * (.5f * gravity * age * age); }
        }
        float apart; /* how long this car has been well away from where its owner says it is */
        void GhostStep(float dt)
        {
            var g = Owner.ghost; miniT = Mathf.Max(0, miniT - dt); if (g.t == 0) { Body.linearVelocity = Body.angularVelocity = Vector3.zero; return; }
            float age = Mathf.Clamp((float)(Net.Now - g.t), 0, .35f); Foresee(g, age, -Physics.gravity.y, out var pos, out var vel, out var rot); if (!g.grounded && vel.y < 0 && !walker && Physics.Linecast(g.pos + Vector3.up, pos, out var floor, Layers.World, QueryTriggerInteraction.Ignore)) { pos = new Vector3(pos.x, Mathf.Max(pos.y, floor.point.y + .4f), pos.z); vel.y = 0; } /* a falling car lands: the guess must not carry it through the floor */
            var off = pos - Body.position; apart = off.sqrMagnitude > 1.6f * 1.6f ? apart + dt : 0; bool lost = Net.Now - g.t > 1.2; if (lost) vel = Vector3.zero;
            PrevVelocity = vel; ForwardSpeed = Vector3.Dot(vel, transform.forward); LateralSpeed = Vector3.Dot(vel, transform.right);
            if (off.sqrMagnitude > 12 * 12 || apart > (off.y > 1.6f ? .15f : .5f)) { apart = 0; /* stuck behind or under something */ transform.SetPositionAndRotation(pos, rot); Body.position = pos; Body.rotation = rot; Body.linearVelocity = vel; Body.angularVelocity = g.spin; foreach (var s in skids) if (s) s.Clear(); return; }
            float pull = Time.time - Owner.lastBump < .2f ? 4 : 11; /* right after a crash the crash shows first, then the owner's word */ Body.linearVelocity = vel + Vector3.ClampMagnitude(off * pull, 30);
            (rot * Quaternion.Inverse(Body.rotation)).ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (Mathf.Abs(a) > .05f && !float.IsInfinity(ax.x)) Body.angularVelocity = (lost ? Vector3.zero : g.spin) + ax * (a * Mathf.Deg2Rad * pull); else Body.angularVelocity = g.spin;
            for (int i = 0; i < contact.Length; i++)
            {   /* wheels on the ground, for looks, sparks and sound */
                float max = Probe + rig.radii[i] + Droop; contact[i] = Grounded && Physics.Raycast(transform.TransformPoint(rig.pivots[i] + Vector3.up * Probe), -transform.up, out var h, max, Layers.World, QueryTriggerInteraction.Ignore) && (travel[i] = Mathf.Lerp(travel[i], max - h.distance - Droop, .5f)) > -9; if (!contact[i]) travel[i] = Mathf.Lerp(travel[i], -Droop, .2f);
            }
        }
    }
}
