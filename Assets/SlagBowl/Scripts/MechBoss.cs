using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// The last boss: Magnus Vance, THE MELTER, in a two-legged mech. He comes for you after the three act bosses are wrecked (RunState.finale). The model and its run cycles come from
    /// Resources/Mech (Mech.fbx, Weapons.fbx and the aap64 palette). It is still a Vehicle underneath, so damage, the health bar,
    /// target lock, scopes, the Predator, scrap and the boss brain all work unchanged; only the moving is different (see MechWalker).
    /// </summary>
    public static class MechBoss
    {
        public const string Name = "MECH";
        /// <summary>Model scale: the imported mech is 2.9 m tall, this makes it about 7 m, four to five times a car.</summary>
        public const float Scale = 2.4f;
        public static readonly VehicleDef Def = new VehicleDef { name = Name, role = "Final boss", hullHex = "e73329", weapon = WeaponId.MissileRack, armor = 2300, topSpeed = 9, accel = 10, turn = 1.3f, mass = 40000, ram = 1.6f };

        static Material painted, shiny;
        static Material Mat(bool metal)
        {
            ref Material m = ref metal ? ref shiny : ref painted; if (m) return m;
            m = new Material(Assets.Lit) { name = metal ? "Mech shiny" : "Mech painted" }; var tex = Resources.Load<Texture2D>("Mech/aap64");
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", metal ? .62f : .32f); m.SetFloat("_Metallic", metal ? .55f : .1f); return m;
        }

        /// <summary>Builds the mech with the same named parts the cars have (fake wheels under the feet, four armor plates and a ram plate),
        /// plus a gun on each arm and a launcher on the cabin roof.</summary>
        public static VehicleRig Build(VehicleDef def, Transform parent, Material mat)
        {
            var rig = new VehicleRig { root = new GameObject("Model").transform, material = mat, mounts = new Dictionary<WeaponId, Transform>() }; rig.root.SetParent(parent, false);
            rig.body = new GameObject("Chassis").transform; rig.body.SetParent(rig.root, false);
            var m = Object.Instantiate(Resources.Load<GameObject>("Mech/Mech"), rig.body, false); m.name = "Mech"; m.transform.localScale = Vector3.one * Scale;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) { var s = r.sharedMaterials; for (int i = 0; i < s.Length; i++) s[i] = Mat(i > 0); r.sharedMaterials = s; if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true; }
            float S = Scale; Transform Bone(string n) { foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return m.transform; }

            // guns from Weapons.fbx: Gatling on the right arm (shredder), Rocket pod on the left arm (homing rack), Grenade launcher on the roof (mortar)
            var kit = Resources.Load<GameObject>("Mech/Weapons");
            Transform Gun(string piece, string bone, Vector3 at, Vector3 euler, float size, WeaponId id)
            {
                var src = kit.transform.Find(piece); var g = Object.Instantiate(src.gameObject, rig.body, false); g.name = "Gun " + piece; g.transform.localPosition = at * S; g.transform.localRotation = Quaternion.Euler(euler) * src.rotation; g.transform.localScale = src.lossyScale * S * size; // keeps the FBX's own axis fix (Blender is z-up) and unit scale
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { var s = r.sharedMaterials; for (int i = 0; i < s.Length; i++) s[i] = Mat(true); r.sharedMaterials = s; }
                g.transform.SetParent(Bone(bone), true);
                var mount = new GameObject("Mount " + id).transform; mount.SetParent(rig.body, false); mount.position = g.transform.position; rig.mounts[id] = mount; return g.transform;
            }
            Gun("Gatling", "Arm.R", new Vector3(.86f, 2.05f, .1f), Vector3.zero, 1f, WeaponId.Rotary);
            Gun("Rocket", "Arm.L", new Vector3(-.86f, 2.05f, .1f), Vector3.zero, 1f, WeaponId.MissileRack);
            Gun("Grenade", "Cabin", new Vector3(0, 3.05f, -.15f), new Vector3(-25, 0, 0), .9f, WeaponId.Mortar);
            foreach (var id in new[] { WeaponId.TwinGuns, WeaponId.RocketPods, WeaponId.Cannon }) rig.mounts[id] = rig.mounts[WeaponId.Rotary]; // anything else fires from the right arm

            // armor: plates on the hips and thighs, a ram plate across the cabin's chin. They fall off as it takes damage, like car plates.
            var dark = Mat(false); var box = Geo.Box(Vector3.one);
            Transform Plate(string n, Vector3 at, Vector3 size, string bone)
            {
                var p = Geo.Obj(n, box, dark, rig.body, at * S, Quaternion.identity).transform; p.localScale = size * S; p.SetParent(Bone(bone), true); return p;
            }
            rig.plates.Add(Plate("Armor_Side_0", new Vector3(.62f, 1.32f, .1f), new Vector3(.12f, .42f, .55f), "LegUpper.R"));
            rig.plates.Add(Plate("Armor_Side_1", new Vector3(-.62f, 1.32f, .1f), new Vector3(.12f, .42f, .55f), "LegUpper.L"));
            rig.plates.Add(Plate("Armor_Side_2", new Vector3(.58f, .95f, -.1f), new Vector3(.12f, .3f, .4f), "LegLower.R"));
            rig.plates.Add(Plate("Armor_Side_3", new Vector3(-.58f, .95f, -.1f), new Vector3(.12f, .3f, .4f), "LegLower.L"));
            rig.ram = Plate("Armor_Ram", new Vector3(0, 1.85f, .52f), new Vector3(.9f, .25f, .1f), "Cabin");

            // the car code wants wheels: four invisible ones under the feet
            for (int i = 0; i < 4; i++) { var at = new Vector3(i < 2 ? .6f * S : -.6f * S, .5f, i % 2 == 0 ? .9f * S : -.9f * S); var w = new GameObject("Wheel_" + i).transform; w.SetParent(rig.root, false); w.localPosition = at; rig.wheels.Add(w); rig.pivots.Add(at); rig.radii.Add(.5f); }
            rig.socket = new GameObject("RoofSocket").transform; rig.socket.SetParent(rig.body, false); rig.socket.localPosition = new Vector3(0, 3.0f * S, 0);
            rig.bounds = new Bounds(new Vector3(0, 1.5f * S, 0), new Vector3(2.2f * S, 3.0f * S, 1.5f * S));
            rig.renderers = rig.root.GetComponentsInChildren<Renderer>(); return rig;
        }
    }

    /// <summary>
    /// Moves the mech: it walks where the boss AI steers (throttle forward or back, steer to turn), follows the ground with a raycast
    /// (stepping up anything under 2.6 m, so ramps and kerbs are no trouble), can't be pushed, pulled or rolled, and plays the
    /// run cycle that matches how it is moving. If something blocks it for a second (a wall, a deck edge, the underside of an overpass)
    /// it fires its jump jets and hops toward the player, landing with a stomp that hurts anything close.
    /// At half health its left arm gun is blown off and it loses the homing rockets.
    /// </summary>
    public partial class MechWalker : MonoBehaviour
    {
        /// <summary>The run cycles were animated travelling 6 m per one-second loop (14.4 m at this scale). That travel is removed on
        /// import (MechClipFix) because the game moves the mech itself; the cycle plays at the speed that keeps the planted foot
        /// in step with the ground.</summary>
        public const float ClipStride = 6f * MechBoss.Scale;
        public const float StepUp = 2.6f, Walk = 8.5f, Rush = 12.5f, TurnDeg = 70, Height = 7.0f, HopTime = 1.35f;
        public const string Stand = "Armature|Stand", Fwd = "Armature|RunForward-loop", Back = "Armature|RunBackward-loop", Left = "Armature|RunLeft-loop", Right = "Armature|RunRight-loop";

        public Vehicle v; Rigidbody body; Animation anim; Transform gunL; readonly List<(Transform gun, Transform mount)> follow = new List<(Transform, Transform)>();
        /// <summary>The run cycle it is playing (or wants to): Stand, Fwd, Back, Left or Right. Also readable by tests.</summary>
        public string State { get; private set; } = Stand;
        public bool Hopping { get { return hopT >= 0; } }
        public bool ArmLost { get; private set; }
        public int Hops { get; private set; }
        /// <summary>Where the next hop goes; empty means toward the player. Tests set it.</summary>
        public Vector3? HopAim;
        /// <summary>What it was doing last step, for tests.</summary>
        public string Why = "";
        float winT, winYaw, hopCool; Vector3 winPos; Transform model; bool holding; float lastYaw, speed, yawRate, blocked, hopT = -1; Vector3 hopFrom, hopTo; float stumpSmoke;

        public void Setup(Vehicle vehicle)
        {
            v = vehicle; body = v.car.Body; v.car.walker = this;
            body.useGravity = false; body.mass = MechBoss.Def.mass; body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ; body.angularDamping = 6; body.linearDamping = 0;
            body.centerOfMass = new Vector3(0, 2, 0);
            // the hitbox starts above the knees, so ramp edges and loose props pass under the body and only the feet "touch" the ground (by raycast)
            var b = v.rig.bounds; float knee = 2.4f; var boxes = GetComponents<BoxCollider>();
            if (boxes.Length > 0) { boxes[0].center = new Vector3(0, (knee + b.max.y) * .5f, 0); boxes[0].size = new Vector3(b.size.x * .7f, b.max.y - knee, b.size.z * .9f); }
            for (int i = 1; i < boxes.Length; i++) { boxes[i].center = new Vector3(0, knee * .62f, 0); boxes[i].size = new Vector3(b.size.x * .55f, knee * .55f, b.size.z * .5f); } // thighs, so low shots still land
            var skirt = transform.Find("Skirt"); if (skirt) skirt.gameObject.SetActive(false);
            anim = GetComponentInChildren<Animation>();
            if (anim)
            {
                foreach (AnimationState s in anim) s.wrapMode = WrapMode.Loop; model = anim.transform;
                anim.Play(Stand);
            }
            foreach (Transform t in v.rig.body.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Gun ")) { var id = t.name == "Gun Gatling" ? WeaponId.Rotary : t.name == "Gun Rocket" ? WeaponId.MissileRack : WeaponId.Mortar; if (v.rig.mounts.TryGetValue(id, out var mt)) follow.Add((t, mt)); if (t.name == "Gun Rocket") gunL = t; }
        }

        /// <summary>Called from CarController.FixedUpdate in place of the wheel physics.</summary>
        public void Step(DriveCommand cmd, float dt)
        {
            if (!v || !v.Alive) return;
            if (hopT >= 0) { HopStep(dt); return; }
            var pos = body.position; var fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

            // turning: a slow, heavy pivot, quicker when it is standing still
            float turn = TurnDeg * (Mathf.Abs(cmd.throttle) < .2f ? 1.3f : 1) * cmd.steer; yawRate = Mathf.MoveTowards(yawRate, turn, 320 * dt);
            body.MoveRotation(Quaternion.Euler(0, body.rotation.eulerAngles.y + yawRate * dt, 0));

            // walking: no sliding and nothing can shove it, so the speed is set outright every step
            float want = cmd.throttle * (cmd.turbo ? Rush : Walk) * v.mods.speed;
            bool wall = want > 0 && (Physics.Raycast(pos + Vector3.up * (StepUp + .3f), fwd, 3.4f, Layers.World, QueryTriggerInteraction.Ignore)
                                     || Physics.Raycast(pos + Vector3.up * 1 + fwd * 3, Vector3.up, Height - 1, Layers.World, QueryTriggerInteraction.Ignore)); // a wall ahead, or a deck overhead it would not fit under
            if (wall) want = 0;
            speed = Mathf.MoveTowards(speed, want, 14 * dt); Why = wall ? "blocked ahead" : "walking";
            float moved = new Vector3(body.linearVelocity.x, 0, body.linearVelocity.z).magnitude, spun = Mathf.Abs(Mathf.DeltaAngle(lastYaw, body.rotation.eulerAngles.y)) / dt; lastYaw = body.rotation.eulerAngles.y;
            // stuck: told to walk but not getting anywhere, or wedged so it can't even turn
            bool stuck = Mathf.Abs(cmd.throttle) > .3f && (wall || moved < 1.2f) || (Mathf.Abs(cmd.throttle) > .05f || Mathf.Abs(cmd.steer) > .3f) && moved < .6f && spun < 8;
            blocked = stuck ? blocked + dt : Mathf.Max(0, blocked - dt * 2);
            // and a slower check that catches being snagged on something the raycasts miss: told to go for 1.5 s, but hardly moved or turned
            bool told = Mathf.Abs(cmd.throttle) > .05f || Mathf.Abs(cmd.steer) > .3f;
            if (!told) { winT = 0; winPos = pos; winYaw = body.rotation.eulerAngles.y; }
            else if ((winT += dt) > 1.5f)
            {
                var dp = pos - winPos; dp.y = 0; bool snag = dp.magnitude < 1.5f && Mathf.Abs(Mathf.DeltaAngle(winYaw, body.rotation.eulerAngles.y)) < 20;
                winT = 0; winPos = pos; winYaw = body.rotation.eulerAngles.y; if (snag) blocked = 2;
            }
            hopCool -= dt; if (blocked > (hopCool > 0 ? 2.2f : 1.1f)) { Hop(); return; } // just landed: give it longer before the next hop

            // following the ground: anything it can step onto within 2.6 m, otherwise it drops
            float vy = body.linearVelocity.y; bool onGround = false;
            if (Ground(pos, out float gy)) { float dy = gy - pos.y; if (dy > -.35f) { vy = Mathf.Clamp(dy / dt * .5f, -10, 9); onGround = true; } else vy = Mathf.Max(vy - 28 * dt, -32); }
            else vy = Mathf.Max(vy - 28 * dt, -32);
            var vel = fwd * speed + Vector3.up * vy; body.linearVelocity = vel;
            v.car.SetWalk(onGround, speed, vel);
        }

        bool Ground(Vector3 at, out float y)
        {
            y = 0; if (Physics.Raycast(at + Vector3.up * StepUp, Vector3.down, out var h, 60, Layers.World, QueryTriggerInteraction.Ignore)) { y = h.point.y; return true; }
            return false;
        }

        /// <summary>Jump jets: a big hop toward the player (onto a deck if that is where the ground is), ending in a stomp.</summary>
        public void Hop()
        {
            blocked = 0; var G = GameManager.I; var pos = body.position; var aim = HopAim ?? (G && G.Prey() is Vehicle prey && prey ? prey.transform.position : G && G.player ? G.player.transform.position : pos + transform.forward * 20);
            var dir = aim - pos; dir.y = 0; float d = dir.magnitude; dir = d > .1f ? dir / d : transform.forward;
            Vector3 to = pos + dir * Mathf.Clamp(d - 6, 12, 26);
            // land on top of whatever is there (a deck is fine) if there is room to stand; otherwise on the nearest open ground
            bool top = Physics.Raycast(new Vector3(to.x, pos.y + 80, to.z), Vector3.down, out var h, 200, Layers.World, QueryTriggerInteraction.Ignore) && h.normal.y > .8f;
            if (top && !Physics.Raycast(h.point + Vector3.up * .5f, Vector3.up, Height, Layers.World, QueryTriggerInteraction.Ignore) && (!G || !G.arena || G.arena.nav == null || Vector3.Distance(G.arena.nav.Nearest(h.point), h.point) < 30)) to = h.point;
            else { if (G && G.arena && G.arena.nav != null) to = G.arena.nav.Nearest(to); to.y = Physics.Raycast(new Vector3(to.x, pos.y + 80, to.z), Vector3.down, out h, 200, Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : pos.y; }
            hopFrom = pos; hopTo = to; hopT = 0; Hops++; body.isKinematic = true; State = Stand; if (anim) anim.CrossFade(Stand, .2f);
            FX.Dust(pos, 18, 4); AudioMan.Play("turbo", pos, 1, .55f, 140); AudioMan.Play("jump", pos, 1, .6f, 140);
        }
        void HopStep(float dt)
        {
            hopT += dt; float u = Mathf.Clamp01(hopT / HopTime), apex = Mathf.Max(hopFrom.y, hopTo.y) + 8;
            var p = Vector3.Lerp(hopFrom, hopTo, u); p.y = Mathf.Lerp(hopFrom.y, hopTo.y, u) + (apex - Mathf.Lerp(hopFrom.y, hopTo.y, u)) * 4 * u * (1 - u) * 1f; body.MovePosition(p);
            var look = hopTo - hopFrom; look.y = 0; if (look.sqrMagnitude > .1f) body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(look), 180 * dt));
            if (Random.value < dt * 30) FX.Flame(transform.position + Vector3.up * 2.2f - transform.forward * .8f, 1.6f, Vector3.down * 9, .35f);
            v.car.SetWalk(false, 0, (p - body.position) / Mathf.Max(dt, 1e-4f));
            if (u >= 1) Land();
        }
        void Land()
        {
            hopT = -1; body.isKinematic = false; body.linearVelocity = Vector3.zero; speed = 0; var p = body.position;
            FX.Explosion(p + Vector3.up * .5f, 5, "explosion"); FX.Dust(p, 30, 7); FX.Ring(p, 16, new Color(1, .6f, .3f, .8f), .45f); ChaseCamera.Kick(.8f); hopCool = 3; blocked = 0;
            Explode.Damage(p + Vector3.up, 11, 38 * v.mods.damage, 9, v, v, "Stomp"); Net.Boom(v, p, 1); winT = 0; winPos = p;
        }

        void Update()
        {
            if (!v || !v.Alive) return;
            // phase 2: the left arm gun is blown off at half health, and the homing rockets with it
            if (!ArmLost && v.health <= v.maxHealth * .5f) LoseArm();
            if (ArmLost && gunL && (stumpSmoke -= Time.deltaTime) <= 0) { stumpSmoke = .08f; var s = gunL.parent ? gunL.parent.position : transform.position + Vector3.up * 5; FX.Smoke(s, 1.2f, .06f, .6f, Vector3.up * 3, 1.4f); if (Random.value < .3f) FX.Sparks(s, Vector3.up, 4, 6); }
            Animate();
        }
        void LateUpdate()
        {
            foreach (var (gun, mount) in follow) if (gun && mount && gun.gameObject.activeInHierarchy) mount.position = gun.position;
        }

        /// <summary>
        /// How the boss AI drives the mech (the car driving logic reverses, circles and teleports when "stuck", which a slow walker
        /// trips all the time). It walks straight along the AI's path, turns on the spot first when facing away, stops at fighting
        /// range and turns to face you, and only walks on again once you have pulled well away, so it doesn't stop-start.
        /// </summary>
        public DriveCommand Pilot(Vector3 aim, Vehicle enemy)
        {
            var pos = transform.position; var c = new DriveCommand(); if (hopT >= 0) return c;
            float dE = enemy ? Flat(enemy.transform.position - pos) : 1e9f;
            if (holding) { if (dE > 27) holding = false; } else if (dE < 16) holding = true;
            var to = (holding && enemy ? enemy.transform.position : aim) - pos; to.y = 0; if (to.sqrMagnitude < .01f) return c;
            float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, Vector3.up), to, Vector3.up), a = Mathf.Abs(ang);
            c.steer = a < 4 ? 0 : Mathf.Clamp(ang / 35f, -1, 1);
            if (!holding) c.throttle = a < 35 ? 1 : a < 75 ? .45f : 0;
            c.turbo = !holding && dE > 45 && a < 12; return c;
        }
        static float Flat(Vector3 d) { d.y = 0; return d.magnitude; }

        /// <summary>Picks the run cycle from how it is moving: forward, back, turning on the spot (shuffling left or right) or standing.</summary>
        public void Animate()
        {
            string want = Hopping ? Stand : speed > .8f ? Fwd : speed < -.8f ? Back : yawRate > 18 ? Right : yawRate < -18 ? Left : Stand;
            if (want != State) { State = want; if (anim) anim.CrossFade(want, .25f); }
            if (anim && State != Stand) { var st = anim[State]; if (st != null) st.speed = State == Left || State == Right ? Mathf.Clamp(Mathf.Abs(yawRate) / 90f, .35f, .8f) : Mathf.Clamp(Mathf.Abs(speed) / ClipStride, .3f, 1.3f); } // feet keep pace with the ground
        }

        public void LoseArm()
        {
            ArmLost = true; v.Give((int)WeaponId.MissileRack, 0); if (v.current == (int)WeaponId.MissileRack) v.Cycle(1);
            var at = gunL ? gunL.position : v.Center; FX.Explosion(at, 6, "explosion_big"); FX.Sparks(at, Vector3.up, 30, 18); ChaseCamera.Kick(.6f);
            HUD.Toast(v.driver + " LOST AN ARM", new Color(1, .55f, .2f));
            if (gunL)
            {   // the gun tumbles away as wreckage
                gunL.SetParent(null, true); foreach (var t in gunL.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.Debris; var rb = gunL.gameObject.AddComponent<Rigidbody>(); /* debris: not ground or a wall to the mech */ rb.mass = 400; gunL.gameObject.AddComponent<BoxCollider>();
                rb.linearVelocity = -transform.right * 7 + Vector3.up * 9; rb.angularVelocity = Random.onUnitSphere * 5; Destroy(gunL.gameObject, 9);
                var keep = gunL; gunL = null; foreach (var r in keep.GetComponentsInChildren<Renderer>()) r.sharedMaterial = PackModel.Mat(v.def.hullHex, Color.black, true);
                gunL = new GameObject("Stump").transform; gunL.SetParent(transform, false); gunL.localPosition = new Vector3(-.86f * MechBoss.Scale, 2.05f * MechBoss.Scale, 0);
                var stump = new GameObject("Stump smoke").transform; stump.SetParent(gunL, false); gunL = stump;
            }
        }

        /// <summary>On death it stops walking and topples over.</summary>
        public void Collapse()
        {
            hopT = -1; if (anim) anim.Stop(); body.isKinematic = false; body.useGravity = true; body.constraints = RigidbodyConstraints.None; body.mass = 8000; body.centerOfMass = new Vector3(0, 4, 0); body.angularDamping = .3f;
            body.AddTorque(transform.right * Random.Range(1.2f, 2f) * (Random.value < .5f ? 1 : -1) + transform.forward * Random.Range(-.6f, .6f), ForceMode.VelocityChange);
        }
    }
}
