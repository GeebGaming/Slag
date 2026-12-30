using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlagBowl
{
    public static class GameInput
    {
        public static bool GamepadActive;
        static Gamepad Pad { get { return Coop.DriverPad; } }
        static Mouse M { get { return Coop.DriverKeys ? Mouse.current : null; } }
        static bool K(Key k) { if (!Coop.DriverKeys) return false; var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
        static bool KD(Key k) { if (!Coop.DriverKeys) return false; var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        public static float Throttle { get { float v = (K(Key.W) || K(Key.UpArrow) ? 1 : 0) - (K(Key.S) || K(Key.DownArrow) ? 1 : 0); if (Pad != null) v += Pad.rightTrigger.ReadValue() - Pad.leftTrigger.ReadValue(); v += TouchControls.Throttle; return Mathf.Clamp(v, -1, 1); } }
        public static float Steer { get { float v = (K(Key.D) || K(Key.RightArrow) ? 1 : 0) - (K(Key.A) || K(Key.LeftArrow) ? 1 : 0); if (Pad != null) { float x = Pad.leftStick.x.ReadValue(); v += Mathf.Sign(x) * x * x * .4f + x * .6f; } v += TouchControls.Steer; return Mathf.Clamp(v, -1, 1); } }
        public static bool Drift { get { return TouchControls.Held(TouchControls.Btn.Drift) || K(Key.Space) || Pad != null && Pad.buttonWest.isPressed; } }
        public static bool Turbo { get { return TouchControls.Held(TouchControls.Btn.Turbo) || K(Key.LeftShift) || Pad != null && Pad.buttonSouth.isPressed; } }
        public static bool Jump { get { return TouchControls.Held(TouchControls.Btn.Jump) || K(Key.C) || Pad != null && Pad.buttonEast.isPressed; } }
        public static bool Gun { get { return TouchControls.Held(TouchControls.Btn.Fire) || M != null && M.leftButton.isPressed || K(Key.J) || Pad != null && Pad.rightShoulder.isPressed; } }
        public static bool Turret { get { return M != null && M.rightButton.isPressed || K(Key.K) || bumperAim; } }
        public static bool TurretDown { get { return KD(Key.K) || M != null && M.rightButton.wasPressedThisFrame || bumperDown; } }
        static bool bumperAim, bumperDown, bumperLong; static float bumperAt = -1; const float Tap = .2f;
        /// <summary>Sorts out the left bumper, once a frame while driving. It aims the roof gun; with a trail upgrade (share) a quick tap pours the trail instead and only holding it aims.
        /// In co-op the driver never aims, so there it pours at once. True when it asks for the trail.</summary>
        public static bool Bumper(bool share, bool coop)
        {
            bool down = Pad != null && Pad.leftShoulder.wasPressedThisFrame, held = Pad != null && Pad.leftShoulder.isPressed; float now = Time.unscaledTime; bumperAim = bumperDown = false;
            if (!share || coop) { bumperAim = held; bumperDown = down; bumperAt = -1; bumperLong = held; return share && down; }
            if (down) { bumperAt = now; bumperLong = false; }
            if (held) { bumperAim = bumperLong || now - bumperAt >= Tap; bumperDown = bumperAim && !bumperLong; bumperLong = bumperAim; return false; }
            bool tap = bumperAt >= 0 && !bumperLong; bumperAt = -1; bumperLong = false; return tap;
        }
        /// <summary>Forgets a press that began before or outside the driving.</summary>
        public static void BumperOff() { bumperAim = bumperDown = bumperLong = false; bumperAt = -1; }
        public static bool PourDown { get { return KD(Key.Q); } }
        public static float AimSpeed { get { return PlayerPrefs.GetFloat("aim", 1); } set { PlayerPrefs.SetFloat("aim", value); } }
        public static bool InvertY { get { return PlayerPrefs.GetInt("inverty", 0) == 1; } set { PlayerPrefs.SetInt("inverty", value ? 1 : 0); } }
        public static bool ToggleTurret { get { return PlayerPrefs.GetInt("toggleturret", 0) == 1; } set { PlayerPrefs.SetInt("toggleturret", value ? 1 : 0); } }
        /// <summary>Degrees to turn this frame: x right, y up.</summary>
        public static Vector2 Aim
        {
            get
            {
                Vector2 a = M != null ? M.delta.ReadValue() * GameTuning.I.mouseAim : Vector2.zero;
                if (Pad != null) { var s = Pad.rightStick.ReadValue(); float m = s.magnitude; if (m > .12f) a += s * Mathf.Pow(m, .8f) * GameTuning.I.stickAim * new Vector2(1, .7f) * Time.unscaledDeltaTime; }
                a *= AimSpeed; if (InvertY) a.y = -a.y; return a;
            }
        }
        public static bool Special { get { return TouchControls.Held(TouchControls.Btn.Roof) || K(Key.V) || M != null && (M.backButton.isPressed || M.forwardButton.isPressed) || Pad != null && Pad.dpad.up.isPressed; } }
        public static bool PredatorDown { get { return TouchControls.Down(TouchControls.Btn.Missile) || KD(Key.G) || Pad != null && Pad.dpad.down.wasPressedThisFrame; } }
        public static bool OilDown { get { return KD(Key.T) || Pad != null && Pad.leftStickButton.wasPressedThisFrame; } }
        public static bool MineDown { get { return TouchControls.Down(TouchControls.Btn.Mine) || KD(Key.F) || KD(Key.L) || Pad != null && Pad.buttonNorth.wasPressedThisFrame; } }
        public static bool LookBack { get { return K(Key.R) || M != null && M.middleButton.isPressed || Pad != null && Pad.rightStickButton.isPressed; } }
        public static bool PauseDown { get { if (TouchControls.Down(TouchControls.Btn.Pause)) return true; if (Coop.Active) { if (Keyboard.current != null && Keyboard.current[Key.Escape].wasPressedThisFrame) return true; foreach (var p in Gamepad.all) if (p.startButton.wasPressedThisFrame) return true; return false; } return KD(Key.Escape) || Pad != null && Pad.startButton.wasPressedThisFrame; } }
        public static bool BackDown { get { return KD(Key.Escape) || Pad != null && Pad.buttonEast.wasPressedThisFrame; } }
        public static int Cycle
        {
            get
            {
                int c = 0; if (TouchControls.Down(TouchControls.Btn.Swap)) c++; if (KD(Key.E)) c++; if (KD(Key.Z)) c--; if (M != null) { float s = M.scroll.y.ReadValue(); if (s > .1f) c--; else if (s < -.1f) c++; }
                if (Pad != null) { if (Pad.dpad.right.wasPressedThisFrame) c++; if (Pad.dpad.left.wasPressedThisFrame) c--; }
                return c;
            }
        }
        public static int Slot { get { for (int i = 0; i < 9; i++) if (KD(Key.Digit1 + i)) return i; return -1; } }
        public static void Poll()
        {
            if (Pad != null && (Pad.leftStick.ReadValue().sqrMagnitude > .1f || Pad.buttonSouth.isPressed || Pad.rightTrigger.ReadValue() > .2f || Pad.dpad.ReadValue().sqrMagnitude > .1f)) GamepadActive = true;
            else if (Keyboard.current != null && Keyboard.current.anyKey.isPressed || M != null && M.delta.ReadValue().sqrMagnitude > 4) GamepadActive = false;
        }
    }

    public class PlayerDriver : MonoBehaviour
    {
        Vehicle v; float steer, scan; bool want; GameObject marker;
        void Awake() { v = GetComponent<Vehicle>(); }
        void Update()
        {
            v.autoAim = v.mods.Scoped || Coop.Active; // no scope, no tracking; in co-op the driver cannot aim the gun by hand
            bool live = GameManager.I.Fighting && v.Alive && Time.timeScale > 0 && !GameManager.I.paused;
            if (!live) { GameInput.BumperOff(); if (Time.timeScale > 0) { v.manned = want = false; Mark(false); } v.car.cmd = default; v.fireMg = false; return; }
            if (Predator.Live && Predator.Live.owner == v) { GameInput.BumperOff(); v.car.cmd = default; v.fireMg = false; v.manned = want = false; v.Trigger(false); return; } // flying the missile: nobody at the wheel
            if (GameInput.PredatorDown && Predator.Fire(v)) { v.car.cmd = default; return; }
            steer = Mathf.MoveTowards(steer, GameInput.Steer, Time.deltaTime * (Mathf.Abs(GameInput.Steer) < .1f ? 9 : 6));
            v.car.cmd = new DriveCommand { throttle = GameInput.Throttle, steer = steer, drift = GameInput.Drift, turbo = GameInput.Turbo, jump = GameInput.Jump };
            // in co-op the shared screen stays on the van, and a gunner may have taken the roof gun
            bool coop = Coop.Active, crew = CrewGuns.RoofTaken(v), roofMine = Coop.Roof == null && !crew, trail = v.mods.oil > 0 || v.mods.sludge > 0; if ((GameInput.Bumper(trail, coop) || trail && GameInput.PourDown) && !v.PourTrail()) AudioMan.UI("empty"); if (coop) v.manned = want = false; else if (crew) { want = false; Mark(false); } else Turret();
            v.fireMg = GameInput.Gun && !v.InSeat; if (roofMine) v.Trigger(v.manned ? GameInput.Gun : GameInput.Special && (GameManager.I.match || GameTuning.I.quickFireInRuns || coop || TouchControls.On)); if (GameInput.MineDown) v.DropMine(); if (v.mods.oil > 0 && GameInput.OilDown && !v.LightOil()) AudioMan.UI("empty");
            if (crew && ChaseCamera.I) ChaseCamera.I.lookBack = GameInput.LookBack; if (!roofMine) return; int c = GameInput.Cycle; if (c != 0) v.Cycle(c); int s = GameInput.Slot; if (s >= 0) for (int i = 0; i < GameTuning.Guns; i++) if (v.level[i] > 0 && s-- == 0) { v.Select(i); break; }
            if (ChaseCamera.I) ChaseCamera.I.lookBack = GameInput.LookBack && !v.manned;
            scan -= Time.deltaTime; if (scan <= 0) { scan = .08f; v.target = Find(v); }
        }

        void Turret()
        {
            want = GameInput.ToggleTurret ? (GameInput.TurretDown ? !want : want) : GameInput.Turret; bool on = want && v.HasTurret;
            if (on && !v.manned)
            {   // with a scope, start on whatever was locked, otherwise straight ahead
                var lk = v.RoofTarget; var d = lk != null && lk.Alive ? lk.Center - v.Eye : Vector3.ProjectOnPlane(v.transform.forward, Vector3.up); v.aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; v.aimPitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -50, 30); d = v.Eye; AudioMan.UI("ui_move", .5f);
            }
            v.manned = on; if (!on) { v.lockOn = null; Mark(false); return; }
            var a = GameInput.Aim * (ChaseCamera.I.cam.fieldOfView / 62) * (1 - ChaseCamera.I.Cine); v.aimYaw += a.x; v.aimPitch = Mathf.Clamp(v.aimPitch - a.y, -55, 32); UpdateAim();
        }

        /// <summary>Finds what the crosshair is on, and which rival homing weapons would chase.</summary>
        public void UpdateAim()
        {
            Vector3 eye = v.Eye, dir = v.AimRotation * Vector3.forward; var w = GameTuning.I.weapons[v.current]; bool mortar = w.gravity > 0; float max = mortar ? 72 : 210;
            v.aimHit = Vehicle.Trace(eye, dir, max, 0, v, out var h) ? h.point : eye + dir * max; if ((v.aimHit - eye).magnitude < 3) v.aimHit = eye + dir * 3;
            if (mortar && Physics.Raycast(v.aimHit + Vector3.up * .5f - dir * .3f, Vector3.down, out var g, 60, Layers.World, QueryTriggerInteraction.Ignore)) v.aimHit = g.point;
            // only a scope upgrade locks homing weapons on while manning the gun
            v.lockOn = null; float best = w.homing > 60 ? 14 : 7; if (w.homing > 0 && v.mods.Scoped) foreach (var o in GameManager.I.vehicles) { if (!o || !o.Alive || o.team == v.team) continue; var to = o.Center - eye; float an = Vector3.Angle(dir, to); if (an < best && to.magnitude < 170 && !Physics.Linecast(eye, o.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) { best = an; v.lockOn = o; } }
            Mark(mortar); if (mortar) marker.transform.position = v.aimHit + Vector3.up * .15f;
        }
        void Mark(bool on)
        {
            if (on && !marker) marker = Geo.Obj("Landing", Geo.Cylinder(GameTuning.I.weapons[(int)WeaponId.Mortar].radius, .06f, 32), Assets.Beam(new Color(1, .6f, .15f)), null, Vector3.zero, Quaternion.identity); if (marker) marker.SetActive(on);
        }
        void OnDestroy() { if (marker) Destroy(marker); }

        /// <summary>Best lock-on candidate in front of the car with line of sight. The current target is sticky.</summary>
        public static Vehicle Find(Vehicle v)
        {
            Vehicle best = null; float bs = 1e9f; Vector3 f = v.transform.forward; f.y *= .3f;
            foreach (var o in GameManager.I.vehicles)
            {
                if (!o || o == v || !o.Alive || o.team == v.team) continue; var d = o.Center - v.Center; float dist = d.magnitude; if (dist > 115) continue; var fl = d; fl.y *= .3f; float a = Vector3.Angle(f, fl); if (a > 48) continue;
                float s = a * 1.5f + dist * .55f - (o != v.target ? 0 : o.boss ? 30 : 14) /* a boss keeps the lock when his gang drives through it */; if (s >= bs) continue;
                if (Physics.Linecast(v.Center + Vector3.up * .8f, o.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) continue; bs = s; best = o;
            }
            return best;
        }
    }

    /// <summary>Drives gang cars, and the player's car during automated tests.</summary>
    public partial class AIDriver : MonoBehaviour
    {
        Vehicle v, enemy; EnemyKind kind; float think, repath, stuck, reverse, revSteer, special, mineT, strafe, totalStuck, scatter, aggression, seeT; Vector3 goal; bool goalPickup, see; readonly List<Vector3> path = new List<Vector3>(); int wp;
        static float nextVolley; // the gang takes turns with heavy weapons
        public float fireDelay = 3;

        Crafty craft; HarpoonGun hook; public void Init(Vehicle veh, EnemyKind k) { v = veh; kind = k; hook = GetComponent<HarpoonGun>(); craft = GetComponent<Crafty>(); aggression = Random.Range(.4f, 1f); special = Random.Range(2f, 5f); think = Random.value * .3f; strafe = Random.value < .5f ? -1 : 1; mineT = Random.Range(4f, 9f); goal = transform.position; nextVolley = 0; }

        void Think()
        {
            if (!v.isPlayer && GameManager.I.Derby) { ThinkDerby(); return; }
            float best = 1e9f, hp = v.health / v.maxHealth; enemy = null; goalPickup = false;
            foreach (var o in GameManager.I.vehicles) { if (!o || !o.Alive || o.team == v.team) continue; float s = Vector3.Distance(o.transform.position, transform.position); if (s < best) { best = s; enemy = o; } }
            if (v.isPlayer)
            {
                Pickup want = null; float bs = hp < .5f ? 120 : 30; foreach (var p in Pickup.All) { if (!p.Ready || p.kind == PickupKind.Health && hp > .75f || p.kind == PickupKind.Tire && v.Flats == 0) continue; float d = Vector3.Distance(p.transform.position, transform.position); if (d < bs) { bs = d; want = p; } }
                if (want != null) { goal = want.transform.position; goalPickup = true; } else { var dep = GameManager.I.enc ? GameManager.I.enc.NearestDepot(transform.position) : null; if (dep && (enemy == null || Random.value < .6f)) { goal = dep.transform.position; } else Attack(); }
                int top = -1; for (int i = 0; i < GameTuning.Guns; i++) if (v.Charges(i) > 0 && (top < 0 || v.charge[i] > v.charge[top])) top = i; if (top >= 0 && v.Charges(v.current) == 0) v.Select(top); return;
            }
            Attack();
        }
        void Attack()
        {
            if (enemy == null) { goal = GameManager.I.arena.nav.Random(); return; }
            if (v.car.walker) { goal = enemy.transform.position; return; } // straight at you; it stops at range by itself
            if (craft && craft.Goal(enemy, ref goal)) return;
            Vector3 to = enemy.transform.position - transform.position; float d = to.magnitude, near = kind != null ? kind.near : 12; var lead = enemy.transform.position + enemy.car.Body.linearVelocity * Mathf.Min(.8f, d / 40);
            if (Random.value < .07f) strafe = -strafe; if (near <= 0 || d > near * 1.7f) goal = lead; else goal = enemy.transform.position - to / d * near * .8f + Vector3.Cross(Vector3.up, to / d) * strafe * (near + 8);
        }

        void Update() { Tick(Time.deltaTime); }
        /// <summary>One frame of driving; tests call it with their own time step.</summary>
        public void Tick(float dt)
        {
            if (v == null) return; if (!GameManager.I.Live || !v.Alive) { v.car.cmd = default; v.fireMg = false; return; }
            think -= dt; repath -= dt; if (think <= 0) { think = .3f + Random.value * .2f; Think(); }
            var nav = GameManager.I.arena.nav; Vector3 pos = transform.position, aim = goal;
            if (repath <= 0) { repath = Random.Range(.6f, 1f); if (nav.Clear(pos, goal)) path.Clear(); else { nav.Path(pos, goal, path); wp = 0; } }
            if (path.Count > 0)
            {
                while (wp < path.Count - 1 && Flat(path[wp] - pos) < 6.5f) wp++; int look = wp; for (int k = Mathf.Min(path.Count - 1, wp + 4); k > wp; k--) if (nav.Clear(pos, path[k])) { look = k; break; } aim = path[look];
            }
            if (v.car.walker) { v.car.cmd = v.car.walker.Pilot(aim, enemy); if (pos.y < -8) v.car.Teleport(nav.Nearest(pos) + Vector3.up * 1.5f, transform.rotation); Shoot(dt); return; } // the mech walks: no reversing, circling or stuck-teleports
            if (aggression < .82f) { var dodge = Hazards.Avoid(pos, v.car.Body.linearVelocity); if (dodge != Vector3.zero) aim = pos + dodge * 16; }
            Vector3 l = transform.InverseTransformPoint(aim); float ang = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, dist = Flat(aim - pos), sp = v.car.ForwardSpeed; var c = new DriveCommand { steer = Mathf.Clamp(ang / 28f, -1, 1), throttle = 1 };
            foreach (var mine in Mine.All) { var ml = transform.InverseTransformPoint(mine.transform.position); if (ml.z > 0 && ml.z < 12 && Mathf.Abs(ml.x) < 3) c.steer += ml.x > 0 ? -.4f : .4f; }
            foreach (var o in GameManager.I.vehicles) { if (!o || o == v || o.team != v.team || !o.Alive) continue; var ol = transform.InverseTransformPoint(o.transform.position); if (ol.z > -2 && ol.z < 9 && Mathf.Abs(ol.x) < 3.4f) c.steer += ol.x > 0 ? -.45f : .45f; }
            float a = Mathf.Abs(ang); if (a > 70 && sp > 11) { c.throttle = -.25f; c.drift = a > 95 && sp > 14; } else if (a > 35) c.throttle = sp > v.def.topSpeed * .6f ? .2f : .85f;
            if (a > 120 && dist < 14 && sp < 6) { c.throttle = -1; c.steer = -c.steer; }
            c.turbo = v.car.turbo > 25 && a < 9 && dist > 14 && dist < 45 && (kind == null || kind.near <= 0 || v.boss) && aggression > .5f || v.car.Boosting && v.car.turbo > 4 && a < 10; if (craft) c.turbo = craft.Turbo(c.turbo, a);
            if (reverse > 0) { reverse -= dt; c.throttle = -1; c.steer = revSteer; c.turbo = c.drift = false; }
            else if (Mathf.Abs(sp) < 2.2f && Mathf.Abs(c.throttle) > .2f) { stuck += dt; if (stuck > .8f) { stuck = 0; totalStuck += 1; reverse = Random.Range(.7f, 1.3f); revSteer = Random.value < .75f ? -Mathf.Sign(ang) : Mathf.Sign(ang); repath = 0; if (totalStuck % 3 == 2) c.jump = true; } }
            else { stuck = 0; if (Mathf.Abs(sp) > 8) totalStuck = Mathf.Max(0, totalStuck - dt * .5f); }
            if (totalStuck > 5 || pos.y < -8) { totalStuck = 0; v.car.Teleport(nav.Nearest(pos + Random.insideUnitSphere * 12) + Vector3.up * 1.5f, Quaternion.Euler(0, Random.value * 360, 0)); }
            if (hook && hook.Holding) { c.throttle = -1; c.steer = Mathf.Clamp(-ang / 40, -.5f, .5f); c.turbo = c.drift = c.jump = false; stuck = reverse = 0; totalStuck = 0; } // dig in and drag the catch
            c.steer = Mathf.Clamp(c.steer, -1, 1); v.car.cmd = c; Shoot(dt);
        }

        void Shoot(float dt)
        {
            v.target = enemy; v.fireMg = false; special -= dt; mineT -= dt; if (enemy == null || !enemy.Alive) return; Vector3 to = enemy.Center - v.Center; float d = to.magnitude, a = Vector3.Angle(transform.forward, to); seeT -= dt;
            if (hook) { if (seeT <= 0) { seeT = .2f; see = !Physics.Linecast(v.Center + Vector3.up * .9f, enemy.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore); } hook.Think(enemy, d, see); return; }
            if (kind != null && kind.bomb) { if (d < 5.2f) { FX.Explosion(v.Center, 8); Explode.Damage(v.Center, 8.5f, 62 * v.mods.damage, 9, v, v, "Firecracker"); v.SelfDestruct(); } return; }
            if (seeT <= 0) { seeT = .2f; see = !Physics.Linecast(v.Center + Vector3.up * .9f, enemy.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore); scatter = Random.value; }
            v.fireMg = v.hasGun && see && d < 55 && a < 10 && (v.isPlayer || scatter < .65f); if (v.current < 0) return; var w = GameTuning.I.weapons[v.current]; bool arc = w.gravity > 0 || w.homing > 60;
            if (special <= 0 && (v.isPlayer || v.boss || !enemy.isPlayer && !enemy.human || Time.time > nextVolley) && d > w.aiMin && d < w.aiMax && (see || arc && d < w.aiMax * .6f) && (a < (arc ? 75 : 40) || v.boss) && v.Charges(v.current) > 0 && v.FireSpecial()) { special = v.isPlayer ? .8f : fireDelay * Random.Range(.8f, 1.4f); if (enemy.isPlayer || enemy.human) nextVolley = Time.time + .8f; }
            if ((v.isPlayer || v.boss || GameManager.I.match) && mineT <= 0 && v.mines > 0) { var l = transform.InverseTransformPoint(enemy.transform.position); if (l.z < -4 && l.z > -28 && Mathf.Abs(l.x) < 9) { v.DropMine(); mineT = v.isPlayer ? 4 : 6; } }
        }
        static float Flat(Vector3 d) { return new Vector2(d.x, d.z).magnitude; }
    }
}
