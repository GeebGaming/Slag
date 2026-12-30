using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Health, armor plates, weapons and death. Driving lives in CarController.</summary>
    public partial class Vehicle : MonoBehaviour
    {
        public VehicleDef def; public VehicleRig rig; public CarController car; public Mods mods = new Mods();
        public string driver; [System.NonSerialized] public bool flying; public bool isPlayer, boss, elite, ranged = true, hasGun = true; public int team; public float barrier, worth = 1; public string affix = ""; public Color color;
        public float health, maxHealth; public bool Alive { get { return health > 0; } }
        public int kills; public float damageDealt;
        public Vehicle lastAttacker; public float lastHitTime = -99; [System.NonSerialized] public float lastBump = -99;

        // weapons
        public int[] level = new int[GameTuning.Guns]; public float[] charge = new float[GameTuning.Guns]; public int current = -1; public int mines; [System.NonSerialized] public int predators;
        public float heat; public bool overheated; public Vehicle target; public Vector3? aimPoint;
        public int Signature { get { return (int)def.weapon; } }
        public int MaxCharge(int i) { return (i == (int)WeaponId.Railgun ? RailShots(level[i]) : 2 + (level[i] >= 2 ? 1 : 0)) + mods.charges + (Scavenged(i) ? 2 : 0); }
        /// <summary>In a deathmatch, weapons picked up off the floor carry ammo instead of recharging.</summary>
        public bool Scavenged(int i) { return GameManager.I && GameManager.I.match && i != (starter >= 0 ? starter : Signature); }
        public int Charges(int i) { return i < 0 || level[i] == 0 ? 0 : Mathf.FloorToInt(charge[i] + .001f); }
        public void Give(int w, int lv) { level[w] = lv; charge[w] = isPlayer && w == (int)WeaponId.Railgun ? 2 : 1.5f; if (current < 0) { current = w; Mount(w); } }
        public Vector3 Center { get { return transform.position + transform.up * (rig.bounds.center.y * .9f); } }
        [System.NonSerialized] public bool fireMg;

        // First-person turret. While manned, the roof weapon follows the player's own aim instead of auto-targeting.
        [System.NonSerialized] public bool manned; [System.NonSerialized] public float aimYaw, aimPitch; [System.NonSerialized] public Vector3 aimHit; public Vehicle lockOn; public float kick;
        /// <summary>Off for a player without a scope upgrade: the unmanned roof gun then points straight ahead and does not track rivals. PlayerDriver sets it; rivals always track.</summary>
        [System.NonSerialized] public bool autoAim = true; public Vehicle RoofTarget { get { return autoAim ? target : null; } }
        public bool HasTurret { get { return weapon != null; } }
        public Quaternion AimRotation { get { return Quaternion.Euler(aimPitch, aimYaw, 0); } }
        WeaponRig hiddenGun; bool hiddenKeep; readonly List<MeshRenderer> hidden = new List<MeshRenderer>();
        /// <summary>The gun camera looks out from the roof, so this car is left out of its own picture but keeps its shadow.
        /// With keepGun (a plain aim, no scope) the gun itself stays in view, so you see its barrels in front of you.</summary>
        public void ShowSelf(bool on, bool keepGun = false)
        {
            if (on ? hidden.Count == 0 : hidden.Count > 0 && hiddenGun == weapon && hiddenKeep == keepGun) return; foreach (var r in hidden) if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; hidden.Clear(); hiddenGun = weapon; hiddenKeep = keepGun; if (on) return;
            var gun = CrewGuns.Keep(this); if (!gun) gun = keepGun && weapon != null ? weapon.root : null;
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On && !(gun && r.transform.IsChildOf(gun))) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; hidden.Add(r); }
        }
        public Vector3 Eye
        {
            get
            {   if (CrewGuns.Eye(this, out var side)) return side; /* the seat sits behind and above the gun, worked out from the gun's own size: high enough that the barrels stay in the bottom of the picture, clear of the crosshair and the line of fire */
                var T = GameTuning.I; var b = GunBox(); float back = b.min.z - .55f, reach = Mathf.Max(1, b.max.z - back), half = Mathf.Tan((60 - ChaseCamera.AimZoom((int)weapon.id)) * .5f * Mathf.Deg2Rad);
                float lift = b.max.y + Mathf.Max(T.adsLift, reach * T.adsClear * half); return rig.socket.position + AimRotation * new Vector3(b.center.x, lift, back);
            }
        }
        Bounds gunBox; WeaponRig boxOf;
        /// <summary>The mounted gun's size in its own frame (unscaled, at rest), measured once per gun.</summary>
        Bounds GunBox()
        {
            if (boxOf == weapon) return gunBox; boxOf = weapon; var inv = Matrix4x4.TRS(weapon.root.position, weapon.root.rotation, Vector3.one).inverse; bool any = false; var b = new Bounds(new Vector3(0, .4f, 0), new Vector3(.6f, .6f, 1.4f));
            foreach (var mf in weapon.root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue; var m = inv * mf.transform.localToWorldMatrix; var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++) { var c = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))); if (!any) { b = new Bounds(c, Vector3.zero); any = true; } else b.Encapsulate(c); }
            }
            gunBox = b; return b;
        }

        WeaponRig weapon; Material mat; EngineSound engine; AudioSource skid, boost;
        float mgNext, specNext, ramNext, burn, burnTick, smokeTick, spinSpeed, shield; Vehicle burner; int mgSide, queued, shotIndex; WeaponId queuedId; float queueNext, queuedMult; Vector3 recoil;
        int platesLost; float trailT; public float burnPower = 1;

        public static Vehicle Spawn(VehicleDef def, Color paint, Vector3 pos, Quaternion rot, string driver, bool player, Mods mods, float hp, int team, int kit = -1)
        {
            var go = new GameObject(def.name + (player ? " (Player)" : "")) { layer = Layers.Vehicle };
            go.transform.SetPositionAndRotation(pos, rot);
            var v = go.AddComponent<Vehicle>(); v.def = def; v.driver = driver; v.isPlayer = player; v.color = paint; v.mods = mods; v.team = team;
            v.mat = PackModel.Mat(def.hullHex, paint); v.rig = PackModel.BuildVehicle(def, go.transform, v.mat, kit, !player); v.kit = kit;
            var b = v.rig.bounds; float bottom = .5f;
            var pm = new PhysicsMaterial("Car") { dynamicFriction = .05f, staticFriction = .05f, bounciness = .15f, frictionCombine = PhysicsMaterialCombine.Minimum };
            var hull = go.AddComponent<BoxCollider>(); float hullTop = Mathf.Lerp(b.min.y, b.max.y, .55f);
            hull.center = new Vector3(0, (bottom + hullTop) * .5f, b.center.z + .15f); hull.size = new Vector3(b.size.x * .98f, hullTop - bottom, b.size.z + .35f); hull.sharedMaterial = pm;
            var cabin = go.AddComponent<BoxCollider>(); cabin.center = new Vector3(0, (hullTop + b.max.y) * .5f, b.center.z); cabin.size = new Vector3(b.size.x * .8f, b.max.y - hullTop, b.size.z * .5f); cabin.sharedMaterial = pm;
            // a low skirt that only loose props can touch, so cones and tires do not slip under the car
            var skirt = new GameObject("Skirt") { layer = Layers.Bumper }; skirt.transform.SetParent(go.transform, false); var sk = skirt.AddComponent<BoxCollider>(); sk.center = new Vector3(0, .36f, b.center.z + .1f); sk.size = new Vector3(b.size.x, .5f, b.size.z + .3f); sk.sharedMaterial = pm;
            go.AddComponent<Rigidbody>(); v.car = go.AddComponent<CarController>(); v.car.Init(def, v.rig);
            v.car.speedMult = mods.speed; v.car.accelMult = mods.accel; v.car.turboMult = mods.turbo; v.car.bent = mods.bent; v.car.bald = mods.grip;
            v.maxHealth = v.health = hp; v.barrier = mods.barrier; v.mines = GameTuning.I.mineStart + mods.mines; v.predators = mods.predator > 0 ? 1 : 0; if (!player) v.car.turbo = 20; for (int i = 0; i < mods.drones; i++) Drone.Create(v, i); if (mods.flail > 0) Flail.Create(v);
            v.engine = new EngineSound(go, def.mass, player); v.skid = AudioMan.Loop(go, "skid", 45); v.boost = AudioMan.Loop(go, "turbo", 60);
            v.InitParts(); if (player && def.name != Coop.VanDef.name && !(Net.Crew && Net.Me != Net.Driver)) Loot.Dress(v.rig); v.shield = .5f; var ar = GameManager.I ? GameManager.I.arena : null; if (ar && ar.rig != null && ar.rig.headlights) Beams.Headlights(v.rig.body, v.rig.bounds, player); if (player) go.AddComponent<NearMiss>(); return v;
        }

        void Mount(int w)
        {
            if (weapon != null) Destroy(weapon.root.gameObject); if (w < 0) { weapon = null; return; }
            weapon = PackModel.BuildWeapon((WeaponId)w, rig.socket, w == Signature ? mat : PackModel.GunMat(w));
            if (rig.mounts != null) { weapon.root.SetParent(rig.mounts.TryGetValue((WeaponId)w, out var mt) ? mt : rig.socket, false); weapon.root.localPosition = Vector3.zero; foreach (var r in weapon.root.GetComponentsInChildren<Renderer>(true)) r.enabled = false; } // the mech fires from its own arm guns
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(true);
        }

        public void Select(int w) { if (w < 0 || level[w] == 0 || w == current || queued > 0) return; current = w; Mount(w); if (isPlayer) AudioMan.UI("ui_move", .5f); }
        public void Cycle(int dir)
        {
            if (current < 0) return;
            const int N = GameTuning.Guns; for (int i = 1; i <= N; i++) { int w = ((current + dir * i) % N + N) % N; if (level[w] > 0) { Select(w); return; } }
        }

        Exhaust exhaust;
        void Update()
        {
            if (!Alive || car.Body == null) return;
            float dt = Time.deltaTime; shield -= dt;
            var T = GameTuning.I;
            if (mods.regen > 0 && !remote && Time.time - lastHitTime > 5 && health < maxHealth) { float h0 = health; health = Mathf.Min(maxHealth, health + mods.regen * dt); healPending += health - h0; }
            if (mods.bleed > 0 && !remote && GameManager.I.Fighting && health > maxHealth * .5f) health = Mathf.Max(maxHealth * .5f, health - maxHealth * mods.bleed * dt);
            for (int i = 0; i < GameTuning.Guns; i++) if (level[i] > 0 && !Scavenged(i)) charge[i] = Mathf.Min(MaxCharge(i), charge[i] + dt * mods.recharge * HurtRecharge / T.weapons[i].recharge);
            if (mods.barrier > 0 && Time.time - lastHitTime > 4) barrier = Mathf.Min(mods.barrier, barrier + dt * 14);
            if (mods.trail > 0 && car.Boosting && car.Grounded && (trailT -= dt) <= 0) { trailT = .16f; FirePatch.Create(transform.TransformPoint(0, .5f, rig.bounds.min.z - 1), this, 2.2f, 2.4f, mods.trail); }
            heat = Mathf.Max(0, heat - T.mgCool * dt * (fireMg && !overheated ? .25f : 1)); if (overheated && heat < .25f) overheated = false;

            // burning
            if (burn > 0)
            {
                burn -= dt; burnTick -= dt; FX.CarFire(transform, rig.bounds, car.Body.linearVelocity, 34);
                if (burnTick <= 0) { burnTick = .4f; Damage(3.2f * burnPower, burner, Center, "Fire", false); if (!Alive) return; }
            }
            TickTrail(dt); if (!Alive) return; TickBuild(dt); DamageSmoke(dt);
            if (def.name != MechBoss.Name) { if (exhaust == null) exhaust = new Exhaust(rig, isPlayer); exhaust.Set(car.Boosting || car.MiniBoost > 0, dt); }

            UpdateParts(dt); TickLook(dt);
            AimTurret(dt);
            MachineGun();
            TickFire();

            engine.Tick(Mathf.Abs(car.WheelSpeed) / car.TopSpeed, Mathf.Abs(car.cmd.throttle), car.Boosting, dt);
            skid.volume = Mathf.MoveTowards(skid.volume, car.Skidding ? .26f : 0, dt * 2); boost.volume = Mathf.MoveTowards(boost.volume, car.Boosting ? .5f : 0, dt * 4);
        }

        void AimTurret(float dt)
        {
            if (weapon == null) return; kick = Mathf.Lerp(kick, 0, dt * 8); bool ray = weapon.id == WeaponId.Laser || weapon.id == WeaponId.Railgun; var from = weapon.root.position + (ray ? weapon.root.up * .56f : Vector3.zero); /* the beam must run straight out of the barrel, so the laser and the railgun aim from the barrel itself */
            if (manned)
            {
                var want = Quaternion.LookRotation(aimHit - from, transform.up); if (weapon.id == WeaponId.Mortar) want = Quaternion.LookRotation(Vector3.ProjectOnPlane(aimHit - weapon.root.position, transform.up), transform.up);
                weapon.root.rotation = Quaternion.RotateTowards(weapon.root.rotation, want, dt * 900); recoil = Vector3.Lerp(recoil, Vector3.zero, dt * 9); weapon.root.localPosition = weapon.root.localRotation * recoil; Spin(dt); return;
            }
            Vector3 to = transform.forward;
            var target = RoofTarget; if (target != null && target.Alive) to = target.Center - from;
            else if (aimPoint.HasValue) to = aimPoint.Value - from;
            Vector3 l = transform.InverseTransformDirection(to);
            float yaw = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, pit = weapon.id == WeaponId.Mortar ? 0 : -Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg;
            var q = Quaternion.Euler(Mathf.Clamp(pit, ray ? -60 : -25, ray ? 35 : 8), yaw, 0);
            weapon.root.localRotation = Quaternion.RotateTowards(weapon.root.localRotation, q, dt * (ray && queued > 0 ? 2400 : 420));
            recoil = Vector3.Lerp(recoil, Vector3.zero, dt * 9); weapon.root.localPosition = weapon.root.localRotation * recoil;
            Spin(dt);
        }
        void Spin(float dt)
        {
            if (weapon.blade) weapon.blade.Rotate(0, (queued > 0 ? 1500 : 240) * dt, 0, Space.Self); if (weapon.spinner) { spinSpeed = Mathf.MoveTowards(spinSpeed, queued > 0 ? weapon.spinRate : 0, dt * 3000); weapon.spinner.Rotate(0, 0, spinSpeed * dt, Space.Self); } if (weapon.cells != null) Coils(dt);
        }

        Vector3 AimAssist(Vector3 from, float cone, float range)
        {
            if (isPlayer && TargetRange.Running && (target == null || !target.Alive)) { var t = TargetRange.Assist(from, transform.forward, cone, range); if (t != Vector3.zero) return t; }
            if (target != null && target.Alive)
            {
                var d = target.Center + target.car.Body.linearVelocity * .02f - from;
                if (d.magnitude < range && Vector3.Angle(transform.forward, d) < cone + 60f / Mathf.Max(4, d.magnitude)) return d.normalized;
            }
            return Vector3.Slerp(transform.forward, Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, .3f);
        }

        static readonly RaycastHit[] hits = new RaycastHit[24];
        /// <summary>Nearest hit that is not part of this car. Starts inside the car so point-blank shots connect.</summary>
        public static bool Trace(Vector3 from, Vector3 dir, float dist, float radius, Vehicle self, out RaycastHit best, List<Vehicle> through = null)
        {
            int n = radius > 0 ? Physics.SphereCastNonAlloc(from, radius, dir, hits, dist, Layers.Shootable, QueryTriggerInteraction.Ignore) : Physics.RaycastNonAlloc(from, dir, hits, dist, Layers.Shootable, QueryTriggerInteraction.Ignore);
            best = default; float bd = float.MaxValue; bool ok = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= bd) continue;
                if (self != null && hits[i].rigidbody == self.car.Body) continue; if (through != null && through.Count > 0 && hits[i].rigidbody && through.Contains(hits[i].rigidbody.GetComponent<Vehicle>())) continue;
                best = hits[i]; bd = hits[i].distance; ok = true;
            }
            if (ok && best.distance == 0 && best.point == Vector3.zero) { best.point = from; best.normal = -dir; }
            return ok;
        }

        void Hitscan(Vector3 m, Vector3 dir, float range, float dmg, string src, Color c, float slow, bool gun = false, float share = 1, float back = 1.5f, List<Vehicle> through = null)
        {
            mgStruck = false; Vector3 origin = m - dir * Mathf.Min(back, rig.bounds.extents.z); Vector3 end = m + dir * range;
            if (Trace(origin, dir, range, .28f, this, out var h, through))
            {
                end = h.point; var v = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; mgStruck = true; mgHit = h; mgCar = v;
                if (v != null) { v.Damage(dmg, this, h.point, src); if (gun && v.team != team) Proc(v, dmg, share); v.car.slow = Mathf.Min(.75f, v.car.slow + slow * .1f); }
                else { var d = h.collider.GetComponentInParent<Destructible>(); if (d) d.Hit(dmg, this); else Slick.Light(h.point, .6f, this); }
                FX.Sparks(h.point, h.normal, v ? 4 : 2);
            }
            FX.Tracer(m, end, c); Prop.Shove(m, dir, (end - m).magnitude, 5, dmg, this);
        }

        void Proc(Vehicle v, float dmg, float share = 1)
        {
            if (mods.burn > 0 && Random.value < mods.burn * share) v.Ignite(this, 2.4f);
            if (mods.shock <= 0 || Random.value > mods.shock * share) return; Vector3 from = v.Center; int n = 0;
            foreach (var o in GameManager.I.vehicles.ToArray()) { if (!o || !o.Alive || o.team == team || n > 3 || Vector3.Distance(o.Center, from) > 22) continue; n++; FX.Bolt(from, o.Center); o.Damage(9 * mods.mg * mods.damage, this, o.Center, "Arc"); }
            AudioMan.Play("hit", from, .7f, .6f);
        }

        /// <summary>Clock for the roof gun. An editor test can drive it; in the game it is Time.time.</summary>
        public static float TestClock = -1; static float Now { get { return TestClock >= 0 ? TestClock : Time.time; } }
        bool trigPrev; int queuedTotal;
        /// <summary>A stream gun (twin cannons, shredder, flamethrower) sprays only while the trigger is held.</summary>
        public static bool Stream(int w) { return w >= 0 && GameTuning.I.weapons[w].count >= GameTuning.I.streamShots; }
        /// <summary>The player's roof-gun trigger. Each pull fires one charge: holding it no longer empties every charge back to back.
        /// Stream guns keep firing while held, and letting go stops them and gives back the part of the charge that wasn't fired.</summary>
        public void Trigger(bool held)
        {
            bool pull = held && !trigPrev; trigPrev = held;
            if (queued > 0 && !held && Stream((int)queuedId) && shotIndex >= GameTuning.I.streamTap) { int w = (int)queuedId; charge[w] = Mathf.Min(MaxCharge(w), charge[w] + (float)queued / Mathf.Max(1, queuedTotal)); queued = 0; Net.Stopped(this); return; }
            if (pull || held && queued == 0 && Stream(current)) FireSpecial();
        }
        public void TickFire() { if (queued > 0 && Now >= queueNext) FireQueued(); }
        public int QueuedShots { get { return queued; } }

        public bool FireSpecial()
        {
            if (queued > 0 || Now < specNext || !Alive || current < 0) return false;
            if (Charges(current) <= 0) { if (isPlayer) { AudioMan.UI("empty"); specNext = Now + .35f; for (int i = 1; i < GameTuning.Guns; i++) if (Charges((current + i) % GameTuning.Guns) > 0) { Select((current + i) % GameTuning.Guns); break; } } return false; }
            if (Random.value >= mods.freeShot) charge[current] -= 1;
            var w = GameTuning.I.weapons[current]; queuedId = (WeaponId)current; queued = w.count + (w.count > 1 ? Mathf.RoundToInt(mods.extraShots * Mathf.Max(1, w.count / 6f)) : 0); shotIndex = 0; queuedTotal = queued; queueNext = Now + (queuedId == WeaponId.Rotary ? .25f : queuedId == WeaponId.Railgun ? GameTuning.I.railCharge : 0);
            queuedMult = (current == Signature && (Net.Fight ? human : team == 0) ? GameTuning.I.signatureDamage : 1) * mods.special * mods.damage * (1 + .35f * (level[current] - 1)) * (manned ? GameTuning.I.mannedDamage : 1) * RoofBonus(); specNext = Now + .45f; if (queuedId == WeaponId.Railgun) { AudioMan.Play("charge", Center, .9f, .45f / Mathf.Max(.2f, GameTuning.I.railCharge), 120); FX.Flare(weapon.Muzzle(0), Rail, 200, 16); } Net.Fired(this, current); return true;
        }

        void FireQueued()
        {
            var w = GameTuning.I.weapons[(int)queuedId]; queued--; queueNext = Now + w.interval; int i = shotIndex++;
            Vector3 m = weapon.Muzzle(i), dir; float range = w.aiMax + (manned ? 60 : 25); var target = manned ? null : RoofTarget; var chase = manned ? lockOn : RoofTarget;
            Vector3 tgt = target != null && target.Alive ? target.Center : manned ? aimHit : aimPoint ?? transform.position + transform.forward * 38;
            if ((int)queuedId >= GameTuning.Base) { if (target != null && target.Alive && w.speed > 0) tgt += target.car.Body.linearVelocity * Mathf.Min(1.4f, (tgt - m).magnitude / w.speed) * .85f; FireExotic(w, i, m, tgt, chase); recoil = new Vector3(0, 0, queuedId == WeaponId.Railgun ? -.6f : queuedId == WeaponId.Flamer || queuedId == WeaponId.Laser ? -.03f : -.15f); if (manned) kick = Mathf.Min(7, kick + (queuedId == WeaponId.Railgun ? 6 : queuedId == WeaponId.Flamer || queuedId == WeaponId.Laser ? .12f : 1.2f)); return; }
            if (queuedId == WeaponId.Mortar)
            {
                if (target != null && target.Alive) tgt += target.car.Body.linearVelocity * .9f; tgt += Random.insideUnitSphere * w.spread * i * (manned ? .45f : .8f); tgt.y = Mathf.Min(tgt.y, transform.position.y + 8);
                Vector3 flat = tgt - m; float dy = flat.y; flat.y = 0; float time = Mathf.Clamp(flat.magnitude / w.speed, .9f, 2.2f);
                dir = flat / time + Vector3.up * (dy / time + .5f * w.gravity * time);
                Projectile.Fire(this, w, m, dir, queuedMult, null); FX.Muzzle(m, dir.normalized, 2.4f);
            }
            else
            {
                dir = target != null && target.Alive ? tgt - m : manned ? aimHit - m : weapon.root.forward;
                if (target != null && w.homing < 60 && w.speed > 0) dir += target.car.Body.linearVelocity * (dir.magnitude / w.speed) * .8f;
                dir = Quaternion.Euler(Random.insideUnitSphere * w.spread * (manned ? .55f : 1)) * dir.normalized;
                if (queuedId == WeaponId.Rotary) { Hitscan(m, dir, range, w.damage * queuedMult, w.name, new Color(.5f, 1, .85f), 1.1f); FX.Muzzle(m, dir, 1.2f); }
                else
                {
                    if (queuedId == WeaponId.MissileRack) dir = (dir + Vector3.up * .45f + transform.right * ((i % 2) * 2 - 1) * .4f).normalized;
                    Projectile.Fire(this, w, m, dir * w.speed, queuedMult, w.homing > 0 ? chase : null);
                    FX.Muzzle(m, dir, queuedId == WeaponId.Cannon ? 4.2f : 1.5f);
                }
            }
            bool big = queuedId == WeaponId.Cannon; recoil = new Vector3(0, 0, big ? -.6f : queuedId == WeaponId.Mortar ? -.25f : -.1f);
            if (manned) { kick += big ? 5.5f : queuedId == WeaponId.Mortar ? 3 : queuedId == WeaponId.Rotary ? .28f : 1; kick = Mathf.Min(kick, 7); }
            if (big) { car.Body.AddForce(-transform.forward * 4, ForceMode.VelocityChange); if (isPlayer) ChaseCamera.Kick(.75f); }
            AudioMan.Play(w.sfx, m, w.count > 20 ? .34f : big ? 1 : .6f, Random.Range(.93f, 1.07f), big ? 140 : 90);
        }

        public bool DropMine()
        {
            if (mines <= 0 || !Alive) return false;
            mines--; var at = transform.TransformPoint(0, .6f, rig.bounds.min.z - 1.4f); Mine.Drop(this, at, Net.MineOut(this, at)); return true;
        }

        public void Ignite(Vehicle by, float seconds) { if (Alive && (by == null || by == this || by.team != team)) { burn = Mathf.Max(burn, seconds); burner = by; } }

        public void Damage(float dmg, Vehicle by, Vector3 point, string source, bool feedback = true)
        {
            if (!Alive || shield > 0 || GameManager.I == null || !GameManager.I.Live || isPlayer && Cheats.God) return;
            if (by != null && by != this && by.team == team) return; // the gang never hurts itself
            if (NetRoute(dmg, by, point, source, feedback)) return; bool crit = false;
            if (by != null && by != this)
            {
                dmg *= Net.HitScale(source); if (by.mods.rage > 0) dmg *= 1 + by.mods.rage * (1 - by.health / by.maxHealth);
                dmg *= by.TrickDamage(this) * by.BuildDamage(this, source);
                if (by.mods.crit > 0 && Random.value < by.mods.crit) { dmg *= by.mods.critMult; crit = true; by.CritMend(); }
            }
            if (boss && by != null && by != this && Vector3.Dot(transform.forward, (by.transform.position - Center).normalized) < -.6f) { dmg *= GameTuning.I.weakPoint; crit = true; }
            if (car.Boosting) dmg *= mods.boostGuard; if (mods.driftGuard > 0 && car.Drifting) dmg *= 1 - mods.driftGuard;
            dmg *= mods.taken * BuildGuard() * Crafty.Guard(this, by); if (isPlayer && by != null && by.role == Role.Thief && source == "Ramming") Crafty.Rob(this, by); if (barrier > 0) { float a = Mathf.Min(barrier, dmg); barrier -= a; dmg -= a; lastHitTime = Time.time; FX.Ring(Center, 5, new Color(.3f, .65f, 1, .6f), .25f); if (dmg <= 0) { Net.Hurt(this, by, 0, point, source, true, false); if (by != null && by.isPlayer && by != this) HitFeel.Landed(this, 0, point, by, source, true, false); return; } } float before = health; health = CheatDeath(dmg) ? Mathf.Min(health, 1) : Mathf.Max(0, health - dmg); lastHitTime = Time.time;
            if (by != null && by != this) { lastAttacker = by; by.damageDealt += before - health; if (by.mods.leech > 0) by.Mend((before - health) * by.mods.leech); }
            if (isPlayer && feedback) { HUD.Hurt(dmg, by != null ? by.transform.position : point); if (dmg > 8) ChaseCamera.Kick(Mathf.Min(.7f, dmg * .02f)); }
            if (by != null && by.isPlayer && by != this) HUD.DamageDealt(this, before - health, point, crit);
            netBefore = before; Net.Hurt(this, by, before - health, point, source, false, crit); HitLook(before - health, point); if (by != null && by.isPlayer && by != this) HitFeel.Landed(this, before - health, point, by, source, false, crit); UpdatePlates(by); HitParts(before - health, point, by, source); if (health <= 0) { if (by != null && by != this && !by.remote) by.BuildKill(source); if (by != null && by.isPlayer && by != this) { GameManager.I.PlayerKill(this, before, source); HitFeel.Killed(this, by, source); } Die(by, source); }
        }

        public void Mend(float a) { if (!Alive || a <= 0 || remote) return; float h0 = health; health = Mathf.Min(maxHealth, health + a); healPending += health - h0; }
        /// <summary>Wreck without credit: bombs that went off and stragglers at the end of a fight.</summary>
        public void SelfDestruct() { if (!Alive) return; health = 0; Die(null, "wrecked"); }
        public void Landed(float air)
        {
            landedAt = Time.time; if (isPlayer) Highlights.Air(this, air);
            if (mods.slam <= 0 || air < .55f || !GameManager.I.Live) return; FX.Ring(transform.position, 20, new Color(1, .7f, .3f, .8f), .4f); FX.Dust(transform.position, 18, 2.4f); AudioMan.Play("mortar", transform.position, .9f, .7f); ChaseCamera.Kick(.5f); Explode.Damage(transform.position, 9, mods.slam * mods.damage, 6, this, this, "Shockwave");
        }

        public void Heal(float a) { if (!Alive || remote) return; float h0 = health; health = Mathf.Min(maxHealth, health + a); HealLook(Mathf.Max(health - h0, a > 0 ? 1 : 0)); burn = poison = 0; UpdatePlates(null); FixPanels(3); FixTires(1); }

        /// <summary>Hides plates lost in earlier fights, without throwing debris.</summary>
        public void RefreshPlates() { float hp = health / maxHealth; int want = hp > .82f ? 0 : hp > .64f ? 1 : hp > .48f ? 2 : hp > .34f ? 3 : hp > .18f ? 4 : 5; while (platesLost < want) { (platesLost < 4 ? rig.plates[platesLost % 2 == 0 ? platesLost / 2 : 2 + platesLost / 2] : rig.ram).gameObject.SetActive(false); platesLost++; } }

        void UpdatePlates(Vehicle by)
        {
            float hp = health / maxHealth; int want = hp > .82f ? 0 : hp > .64f ? 1 : hp > .48f ? 2 : hp > .34f ? 3 : hp > .18f ? 4 : 5;
            while (platesLost < want) { Shed(platesLost < 4 ? rig.plates[platesLost % 2 == 0 ? platesLost / 2 : 2 + platesLost / 2] : rig.ram); platesLost++; }
            while (platesLost > want) { platesLost--; (platesLost < 4 ? rig.plates[platesLost % 2 == 0 ? platesLost / 2 : 2 + platesLost / 2] : rig.ram).gameObject.SetActive(true); }
        }

        void Shed(Transform part)
        {
            if (!part.gameObject.activeSelf) return; part.gameObject.SetActive(false); Debris(part, car.Body.linearVelocity * .7f + (part.position - Center).normalized * 6 + Vector3.up * 5);
            FX.Sparks(part.position, Vector3.up, 10, 12); AudioMan.Play("bounce", part.position, .8f, Random.Range(.8f, 1.1f));
        }

        static void Debris(Transform src, Vector3 vel)
        {
            var who = src.GetComponentInParent<Vehicle>(); if (who && who.flying) return; /* helicopters have no car parts to shed */ if (Perf.Low && Random.value < .5f) return; // phones shed half the pieces
            var mf = src.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return;
            var go = new GameObject("Debris") { layer = Layers.Debris }; Highlights.Track(go.transform); go.transform.SetPositionAndRotation(src.position, src.rotation); go.transform.localScale = src.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; go.AddComponent<MeshRenderer>().sharedMaterial = src.GetComponent<MeshRenderer>().sharedMaterial;
            var c = go.AddComponent<BoxCollider>(); c.center = mf.sharedMesh.bounds.center; c.size = mf.sharedMesh.bounds.size;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 20; rb.linearVelocity = vel; rb.angularVelocity = Random.insideUnitSphere * 12; Destroy(go, Perf.Low ? Random.Range(2.5f, 4f) : Random.Range(5f, 8f));
        }

        void Die(Vehicle by, string source)
        {
            Net.Dead(this, by, netBefore, source); if (remote) car.Unghost(); health = 0; healT = flashT = 0; if (look != null) { look.SetColor(FlashId, Color.clear); look.SetFloat(WearId, 1); foreach (var r in paintRends) if (r) r.SetPropertyBlock(look); }
            fireMg = manned = false; queued = 0; car.cmd = default; engine.Stop(); skid.Stop(); boost.Stop();
            FX.Explosion(Center, boss ? 11 : 7.5f, "explosion_big", 1);
            for (int i = 0; i < rig.wheels.Count; i++) { var w = rig.wheels[i]; if (!tires[i].flat) Debris(w, car.Body.linearVelocity * .5f + (w.position - Center).normalized * 8 + Vector3.up * Random.Range(5, 10)); w.gameObject.SetActive(false); }
            foreach (var p in rig.plates) if (p.gameObject.activeSelf) { p.gameObject.SetActive(false); Debris(p, Random.onUnitSphere * 8 + Vector3.up * 6); }
            if (rimLoop) rimLoop.Stop(); int shed = 0; foreach (var p in panels) if (p.state < 2 && shed++ < 3) Drop(p); var wreck = PackModel.Mat(def.hullHex, color, true); foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false; foreach (var r in rig.root.GetComponentsInChildren<Renderer>()) { if (r.name == "Beam") r.enabled = false; else r.sharedMaterial = wreck; }
            car.Body.AddForce(Vector3.up * 9, ForceMode.VelocityChange); car.Body.AddTorque(Random.onUnitSphere * 5, ForceMode.VelocityChange);
            car.enabled = false; if (car.walker) car.walker.Collapse(); foreach (var c in GetComponents<BoxCollider>()) c.sharedMaterial = null; car.Body.linearDamping = .5f;
            gameObject.AddComponent<Wreck>();
            if (by == this) by = null; if (by != null) { by.kills++; by.Mend(by.mods.healOnKill); if (by.mods.blast > 0) Explode.Damage(Center, 9, by.mods.blast * by.mods.damage, 5, by, this, "Wreck"); }
            if (by != null && by.isPlayer) SlowMo.Freeze(boss ? .12f : HitFeel.IsGun(source) ? .085f : .06f); if (isPlayer || boss || by != null && by.isPlayer) AudioMan.Duck(.55f); GameManager.I.OnDeath(this, by, source);
        }

        /// <summary>The Dozer's blade: a loose crate or barrel it hits nose-first goes flying instead of sliding under it.</summary>
        void Plow(Rigidbody rb, Vector3 at)
        {
            if (!rb.GetComponent<Prop>() || Time.time < plowNext) return; var to = rb.worldCenterOfMass - Center; to.y = 0; float speed = Vector3.Dot(car.PrevVelocity, to.normalized);
            if (speed < 6 || Vector3.Dot(transform.forward, to.normalized) < .5f) return; plowNext = Time.time + .1f;
            rb.AddForce((to.normalized * speed * .9f + Vector3.up * (6 + speed * .35f)), ForceMode.VelocityChange); rb.AddTorque(Random.insideUnitSphere * 8, ForceMode.VelocityChange);
            FX.Sparks(at, -transform.forward, 10, 10); AudioMan.Play("crash", at, .5f, 1.2f, 80);
        }
        float plowNext;
        void OnCollisionEnter(Collision c)
        {
            if (c.rigidbody && c.gameObject.layer == Layers.Vehicle) lastBump = Time.time;
            if (!Alive || c.rigidbody == null) { if (Alive && c.relativeVelocity.magnitude > 11) { AudioMan.Play("crash", c.GetContact(0).point, Mathf.Clamp01(c.relativeVelocity.magnitude / 40), Random.Range(.9f, 1.1f)); FX.Sparks(c.GetContact(0).point, c.GetContact(0).normal, 8, 10); if (isPlayer) ChaseCamera.Kick(.3f); } return; }
            var o = c.rigidbody.GetComponent<Vehicle>(); if (o == null && def.perk == "plow") Plow(c.rigidbody, c.GetContact(0).point); if (o == null || !o.Alive || o.team == team || Time.time < ramNext) return;
            var T = GameTuning.I; Vector3 to = (o.Center - Center).normalized; var p = c.GetContact(0).point;
            float rel = c.relativeVelocity.magnitude; Vector3 myVel = car.PrevVelocity; float closing = Vector3.Dot(myVel, to), facing = Vector3.Dot(transform.forward, to);
            if (closing < T.ramMinSpeed || facing < .45f) return; // only the attacker's nose deals ram damage
            ramNext = Time.time + .55f; bool plate = rig.ram.gameObject.activeSelf;
            float dmg = (closing - T.ramMinSpeed * .5f) * T.ramDamage * Mathf.Clamp(Mathf.Sqrt(def.mass / o.def.mass), .6f, 1.6f) * def.ram * mods.ram * (plate ? 1 : .6f) * (car.Boosting ? 1.3f : 1);
            o.Damage(dmg * mods.damage * (o.def.perk == "plow" ? .6f : 1), this, p, "Ramming"); if (role != Role.None) GetComponent<Crafty>().Landed(); if (o.mods.thorns > 0) Damage(dmg * o.mods.thorns * 1.2f, o, p, "Spite"); if (mods.ramHeal > 0) Mend(mods.ramHeal); if (mods.ramBlast > 0) { FX.Explosion(p, 4); Explode.Damage(p, 7, mods.ramBlast * mods.damage, 6, this, this, "Blast plow"); } o.car.Body.AddForce((to + Vector3.up * .35f) * Mathf.Min(9, closing * .25f), ForceMode.VelocityChange);
            // catching someone side-on at speed puts them on their roof
            float across = Mathf.Abs(Vector3.Dot(o.transform.right, to)), shove = (closing - 15) * across * Mathf.Clamp(def.mass / o.def.mass, .5f, 1.5f); if (shove > 0 && o.def.perk != "plow") { if (o.isPlayer) shove *= o.car.Brace(shove * .4f); o.car.Body.AddForce(Vector3.up * Mathf.Min(6, shove * .4f), ForceMode.VelocityChange); o.car.Tumble(shove * .09f, Vector3.Cross(Vector3.up, to) * Mathf.Min(5.5f, shove * .38f)); }
            FX.Sparks(p, Vector3.up, 24, 16); bool heavy = closing > GameTuning.I.heavyRam, mine = isPlayer || o.isPlayer; AudioMan.Play(heavy ? "crash_big" : "crash", p, heavy ? 1 : Mathf.Clamp01(rel / 28), Random.Range(.92f, 1.08f), heavy ? 160 : 120);
            if (mine) ChaseCamera.Kick(Mathf.Clamp01(closing / 35)); if (mine && heavy) { AudioMan.Duck(.45f); SlowMo.Freeze(Mathf.Lerp(.05f, GameTuning.I.ramFreeze, (closing - GameTuning.I.heavyRam) / 20)); }
        }
    }

    public class Wreck : MonoBehaviour
    {
        float t; Vehicle v; void Awake() { v = GetComponent<Vehicle>(); }
        void Update()
        {
            t += Time.deltaTime; if (v && v.rig != null) FX.CarFire(transform, v.rig.bounds, v.car.Body.linearVelocity, 46);
            if (Random.value < Time.deltaTime * 9) { FX.Smoke(transform.position + Vector3.up * 2, 2, .08f, .55f, Vector3.up * 3, 2); }
            if (t > 9 && !(v && v.isPlayer && Net.Fight)) { FX.Explosion(transform.position, 3, null); Destroy(gameObject); }
        }
    }
}
