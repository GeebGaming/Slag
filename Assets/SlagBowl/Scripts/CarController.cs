using UnityEngine;

namespace SlagBowl
{
    public struct DriveCommand { public float throttle, steer; public bool drift, turbo, jump; }

    /// <summary>Arcade car physics: ray-cast suspension, direct yaw control, separate grip and drift.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public partial class CarController : MonoBehaviour
    {
        const float Probe = .6f, Droop = .3f;
        public DriveCommand cmd;
        public float speedMult = 1, accelMult = 1, turboMult = 1, slow; /* bad parts: steering pull, and how much grip is left */ [System.NonSerialized] public float bent, bald = 1;
        /// <summary>Seconds left of driving on oil: hardly any grip or steering.</summary>
        [System.NonSerialized] public float oily;
        [System.NonSerialized] public float turbo = 60;
        public bool Grounded { get; private set; }
        public bool Boosting { get; private set; }
        public float AirTime { get { return air; } }
        public bool Skidding { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float LateralSpeed { get; private set; }
        /// <summary>How fast the driven wheels turn, in m/s at the tread. The visible wheels and the engine sound both follow it, so they always agree.</summary>
        public float WheelSpeed { get; private set; }
        public float TopSpeed { get { return def.topSpeed * speedMult * rimDrag; } }
        public Rigidbody Body { get; private set; }
        /// <summary>Velocity before the physics step, i.e. before a crash changed it.</summary>
        public Vector3 PrevVelocity { get; private set; }

        VehicleDef def; VehicleRig rig;
        float[] spin, travel; bool[] contact;
        float air, steerVis, lean, pitch, jumpReady, flipTime, lastVf;
        TrailRenderer[] skids;

        // Mario Kart style moves, player cars only: a committed drift charges a mini-turbo (yellow, orange, red sparks),
        // drifts started right after one chain into stronger boosts, and a second jump in the air can flip the car for a trick boost
        float clock, driftDir, driftCharge, miniT, miniMul = 1, lastMini = -9, flipT = -1; int chain; bool chained, prevDry, prevJump, airJumpUsed, trickReady; Vector3 flipAxis; Quaternion flipBase, flipFrom;
        /// <summary>0 while not drifting or not charged yet, then 1 (yellow), 2 (orange), 3 (red).</summary>
        public int DriftTier { get; private set; }
        public bool Drifting { get { return driftDir != 0; } }
        Vehicle owner; Vehicle Owner { get { if (!owner) owner = GetComponent<Vehicle>(); return owner; } }
        public float MiniBoost { get { return miniT; } }
        public int Chain { get { return chain; } }
        public bool Flipping { get { return flipT >= 0; } }
        /// <summary>The last air move: straight, front, back, left or right.</summary>
        public string LastAirMove { get; private set; }
        public static readonly Color[] TierColors = { Color.white, new Color(1, .86f, .12f), new Color(1, .5f, .08f), new Color(1, .13f, .05f) };

        public void Init(VehicleDef d, VehicleRig r)
        {
            def = d; rig = r;
            Body = GetComponent<Rigidbody>();
            Body.mass = d.mass; Body.useGravity = true; Body.linearDamping = .02f; Body.angularDamping = .6f;
            Body.maxAngularVelocity = 7; Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.centerOfMass = new Vector3(0, r.radii[0] * .75f, 0);
            int n = r.wheels.Count; spin = new float[n]; travel = new float[n]; contact = new bool[n];
            skids = new TrailRenderer[2]; int k = 0;
            for (int i = 0; i < n && k < 2; i++)
            {
                bool last = true;
                for (int j = 0; j < n; j++) if (r.pivots[j].x * r.pivots[i].x > 0 && r.pivots[j].z < r.pivots[i].z - .1f) last = false;
                if (!last) continue;
                var go = new GameObject("Skid"); go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(r.pivots[i].x, .04f, r.pivots[i].z);
                go.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var t = go.AddComponent<TrailRenderer>(); t.time = 5; t.startWidth = t.endWidth = .34f; t.minVertexDistance = .5f; t.alignment = LineAlignment.TransformZ;
                t.sharedMaterial = Assets.Fx("fx_scorch_line", false); t.emitting = false; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.startColor = new Color(.03f, .03f, .03f, .55f); t.endColor = new Color(.03f, .03f, .03f, 0); skids[k++] = t;
            }
        }

        float tumble, righting; bool stuckOver, tipped; float wallT, pinned; Vector3 wallN; Quaternion rightFrom, rightTo; /* wallT: just rode a wall, counts down in the air */ bool player { get { return vehicle ? vehicle.isPlayer : (vehicle = GetComponent<Vehicle>()).isPlayer; } } Vehicle vehicle;
        /// <summary>On its side or roof and not going anywhere.</summary>
        public bool Scraping { get; private set; }
        public bool Rolled { get { return flipTime > .12f; } }
        /// <summary>A hit hard enough to throw the car: it loses its balance for a moment and spins around the given axis.</summary>
        public void Tumble(float seconds, Vector3 spin) { tumble = Mathf.Max(tumble, Mathf.Min(2, seconds)); righting = 0; Body.AddTorque(spin, ForceMode.VelocityChange); }

        float[] fullR; bool[] rims; int flats; float pull;
        public bool Touching(int i) { return contact[i]; }
        /// <summary>Swaps a wheel between tire and bare rim. Returns the tire's radius.</summary>
        public float SetRim(int i, bool rim)
        {
            if (fullR == null) { fullR = rig.radii.ToArray(); rims = new bool[fullR.Length]; } rims[i] = rim; rig.radii[i] = fullR[i] * (rim ? .62f : 1); flats = 0; pull = 0; float ease = 1 / GetComponent<Vehicle>().mods.tire;
            for (int k = 0; k < rims.Length; k++) if (rims[k]) { flats++; pull += Mathf.Sign(rig.pivots[k].x) * (rig.pivots[k].z > .2f ? .07f : .03f) * ease; } rimDrag = 1 - GameTuning.I.rimSlow * flats * ease; rimGrip = 1 - .13f * flats * ease; return fullR[i];
        }
        float rimDrag = 1, rimGrip = 1;

        /// <summary>Set on the boss mech: it walks instead of driving, so the wheel physics below are skipped.</summary>
        [System.NonSerialized] public MechWalker walker;
        public void SetWalk(bool grounded, float forward, Vector3 velocity) { Grounded = grounded; ForwardSpeed = forward; LateralSpeed = 0; PrevVelocity = velocity; Skidding = false; Boosting = false; }

        void FixedUpdate()
        {
            if (def == null) return;
            if (Owner && Owner.remote) { GhostStep(Time.fixedDeltaTime); if (walker) walker.NetWalk(); return; } if (walker) { walker.Step(cmd, Time.fixedDeltaTime); return; }
            float dt = Time.fixedDeltaTime, g = -Physics.gravity.y; clock += dt; var T = GameTuning.I; miniT = Mathf.Max(0, miniT - dt);
            int n = rig.wheels.Count, hits = 0; Vector3 normal = Vector3.zero, up = transform.up;
            float k = g / (n * Droop), c = 2 * .55f * Mathf.Sqrt(g / Droop) / n;
            for (int i = 0; i < n; i++)
            {
                Vector3 o = transform.TransformPoint(rig.pivots[i] + Vector3.up * Probe);
                float max = Probe + rig.radii[i] + Droop;
                contact[i] = Physics.Raycast(o, -up, out var h, max, Layers.World, QueryTriggerInteraction.Ignore);
                if (contact[i])
                {
                    float x = max - h.distance;
                    // on banked ground the spring stiffens hard as it compresses, so a fast car rides the curve instead of bottoming out into it
                    bool bank = h.normal.y < .97f; float f = k * x * (bank && x > Droop ? 1 + (x - Droop) * 9 : 1) - c * Vector3.Dot(Body.GetPointVelocity(o), up);
                    Body.AddForceAtPosition(up * Mathf.Clamp(f, 0, g * (bank ? 16 : 5) / n) * Body.mass, o);
                    travel[i] = Mathf.Lerp(travel[i], x - Droop, .5f); hits++; normal += h.normal;
                }
                else travel[i] = Mathf.Lerp(travel[i], -Droop, .2f);
            }
            bool was = Grounded; Grounded = hits > 0; if (!Grounded) air += dt; else { if (!was && air > .3f) GetComponent<Vehicle>().Landed(air); if (!was) Touchdown(up); air = 0; airJumpUsed = false; }
            Vector3 v = Body.linearVelocity; PrevVelocity = v; if (Owner) Destructible.Plow(Owner, Body, dt);
            slow = Mathf.MoveTowards(slow, 0, dt * .55f); oily = Mathf.Max(0, oily - dt); float hold0 = (oily > 0 ? T.oilGrip : 1) * bald;
            float slowMul = 1 - slow * .55f;

            bool canBoost = cmd.turbo && turbo > 0 && cmd.throttle > -.1f;
            Boosting = canBoost;
            if (canBoost) turbo = Mathf.Max(0, turbo - GameTuning.I.turboDrain * dt);
            // refills slowly by itself, fast by drifting (ReleaseDrift). For players only while the button is up: a trickle under a held button would boost forever on an empty tank
            if (player) { bool dry = cmd.turbo && turbo <= 0; if (dry && !prevDry) HUD.Toast("OUT OF TURBO!  DRIFT TO REFILL FASTER", Kit.Amber); prevDry = dry; }
            if (player ? !cmd.turbo : !canBoost) turbo = Mathf.Min(100, turbo + GameTuning.I.turboRegen * turboMult * (def.perk == "nitro" ? 1.6f : 1) * dt);

            if (Grounded)
            {
                normal.Normalize();
                if (normal.y < .75f && up.y < .95f) { wallT = 3; wallN = normal; } else if (normal.y > .9f) wallT = 0;
                if (normal.y < .985f)
                {   // riding a bank: look a little ahead, never move into the surface, and turn the body to lie on it, so fast cars follow the curve instead of slamming into it
                    var n2 = normal; if (Physics.Raycast(Body.worldCenterOfMass + v * dt * 1.5f + up * 1.5f, -up, out var ah, 5, Layers.World, QueryTriggerInteraction.Ignore) && ah.normal.y < .995f) n2 = (normal * 2 + ah.normal).normalized;
                    float into = Vector3.Dot(v, n2); if (into < 0) { v -= n2 * into; Body.linearVelocity = v; }
                    Body.AddForce(-n2 * g * (1 - n2.y) * 1.1f, ForceMode.Acceleration); // a light hold on steep parts, so a stalled car slides back down the curve instead of peeling off and falling
                    Quaternion.FromToRotation(up, n2).ToAngleAxis(out float ang, out Vector3 ax); if (ang > 180) ang -= 360;
                    if (Mathf.Abs(ang) > .1f) Body.angularVelocity = Vector3.Project(Body.angularVelocity, up) + ax * Mathf.Clamp(ang * Mathf.Deg2Rad / dt * .35f, -9, 9);
                }
                Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, normal).normalized, right = Vector3.Cross(normal, fwd);
                float vf = Vector3.Dot(v, fwd), vs = Vector3.Dot(v, right);
                if (player) DriftStep(dt, Vector3.Dot(v, fwd), fwd);
                bool mini = miniT > 0 && cmd.throttle > -.1f, push = Boosting || mini; float boostMul = Boosting ? T.turboSpeed * (def.perk == "nitro" ? 1.12f : 1) : 1; if (mini) boostMul = Mathf.Min(T.boostCap, boostMul * T.miniSpeed * miniMul);
                float top = TopSpeed * slowMul * boostMul;
                float acc = def.accel * accelMult * (push ? T.turboAccel : 1);
                float thr = push ? Mathf.Max(cmd.throttle, 1) : cmd.throttle, a = 0;
                if (thr > .02f) a = vf < -1 ? 45 * thr : vf < top ? acc * thr * (1 - Mathf.Pow(Mathf.Clamp01(vf / top), 3)) : -(vf - top) * 1.2f;
                else if (thr < -.02f) a = vf > 1 ? 46 * thr : vf > -top * .45f ? acc * .8f * thr : 0;
                else a = -Mathf.Clamp(vf * .9f, -9, 9);
                if (cmd.drift && driftDir == 0) a -= Mathf.Clamp(vf * .35f, -8, 8); // a plain handbrake; a committed drift keeps its speed
                // steep banks: the engine and tires lose their bite and momentum bleeds away, so you ride up a wall and roll back instead of climbing it
                float climb = Mathf.Lerp(.55f, 1, (normal.y - .1f) / .6f), frac = Mathf.Clamp01(hits / (float)n * 1.5f) * climb;
                if (normal.y < .8f) { var upHill = Vector3.ProjectOnPlane(Vector3.up, normal).normalized; Body.AddForce(-Vector3.ProjectOnPlane(v, normal) * (.8f - normal.y) * .8f - upHill * Mathf.Max(0, Vector3.Dot(v, upHill)) * (.8f - normal.y) * 4, ForceMode.Acceleration); } /* going up costs speed, riding along the wall hardly does */
                Body.AddForce(fwd * a * frac, ForceMode.Acceleration);
                bool slide = cmd.drift && Mathf.Abs(vf) > 7;
                bool kart = slide && driftDir != 0 && normal.y > .95f; float lat = kart ? 0 : Mathf.Clamp(-vs * (slide ? 1.6f : 9f) * rimGrip * hold0, slide ? -13 : -48 * rimGrip * hold0, slide ? 13 : 48 * rimGrip * hold0);
                if (kart)
                {   // kart drift: the direction of travel trails the nose at a steady angle and keeps its speed, instead of tire friction scrubbing it off
                    var hv = Vector3.ProjectOnPlane(v, normal); float sp = hv.magnitude; if (sp > .1f) { float keep = Mathf.Min(sp, Mathf.Max(top, sp - 9 * dt)); // never faster than driving straight
                         var nd = Vector3.Slerp(hv / sp, Vector3.Dot(hv, fwd) >= 0 ? fwd : -fwd, 1 - Mathf.Exp(-T.driftFollow * dt)).normalized; v = v - hv + nd * keep; Body.linearVelocity = v; }
                }
                // tires push at road level, so the body leans out of a corner and can go over if something trips it
                Body.AddForceAtPosition(right * lat * Mathf.Max(frac, .35f * Mathf.Clamp01(hits / (float)n * 1.5f)) * Body.mass, Body.worldCenterOfMass - up * GameTuning.I.bodyRoll * (rig.bounds.size.y / 1.5f));
                // hold still on slopes
                if (Mathf.Abs(thr) < .02f && v.magnitude < 1.5f && normal.y > .85f) Body.AddForce(-Vector3.ProjectOnPlane(v, normal) * 6 + Vector3.ProjectOnPlane(Vector3.up * g, normal), ForceMode.Acceleration);

                float yaw = Vector3.Dot(Body.angularVelocity, up);
                float grip = Mathf.Clamp(vf / 7f, -1, 1) * Mathf.Lerp(1, .62f, Mathf.Abs(vf) / TopSpeed) * (cmd.drift ? driftDir != 0 ? T.driftTurn : 1.4f : 1);
                // a committed drift keeps turning its way: steering in tightens it, steering out widens it
                float steerIn = driftDir != 0 ? driftDir * Mathf.Lerp(T.driftHold * .5f, T.driftHold * 2, (cmd.steer * driftDir + 1) * .5f) : cmd.steer;
                float want = (steerIn + (pull + bent) * Mathf.Clamp01(Mathf.Abs(vf) / 14)) * def.turn * grip;
                Body.AddTorque(up * (want - yaw) * 11 * hold0, ForceMode.Acceleration);
                ForwardSpeed = vf; LateralSpeed = vs;
                Skidding = Mathf.Abs(vs) > 5.5f && v.magnitude > 8 || (thr < -.5f && vf > 14);
                pitch = Mathf.Lerp(pitch, Mathf.Clamp((vf - lastVf) / dt * -.07f, -2.2f, 2.8f), .12f);
                lean = Mathf.Lerp(lean, Mathf.Clamp(-yaw * vf * .075f, -5, 5), .15f);
                lastVf = vf;
            }
            else
            {
                Skidding = false; ForwardSpeed = Vector3.Dot(v, transform.forward);
                Vector3 av = Body.angularVelocity;
                // past its side a car keeps going over; lying on its roof it stays there until somebody rights it
                float hold = righting > 0 || up.y < .35f && Mathf.Abs(v.y) < 1.5f ? 0 : (1 - Mathf.Clamp01(tumble)) * (up.y < .25f ? 0 : 1); Vector3 t = Vector3.Cross(up, Vector3.up) * (player ? 6.5f : 8) * hold - new Vector3(av.x, 0, av.z) * Mathf.Lerp(.15f, 1.6f, hold);
                t += (transform.right * cmd.throttle * 1.5f + up * cmd.steer * 2.2f) * (def.perk == "air" ? 1.8f : 1) - up * Vector3.Dot(av, up) * 1.2f;
                if (wallT > 0 && tumble <= 0 && flipT < 0 && righting <= 0)
                {   // off a wall: ease away from it and turn the wheels toward whatever is below, so the car lands driving
                    wallT -= dt; float away = Vector3.Dot(v, wallN); if (away < 3.5f) Body.AddForce(Vector3.ProjectOnPlane(wallN, Vector3.up).normalized * 16, ForceMode.Acceleration);
                    var land = Physics.Raycast(Body.worldCenterOfMass, Vector3.down, out var lh, 40, Layers.World, QueryTriggerInteraction.Ignore) && lh.normal.y > .3f ? Vector3.Slerp(Vector3.up, lh.normal, .8f) : Vector3.up;
                    Quaternion.FromToRotation(up, land).ToAngleAxis(out float la, out Vector3 lx); if (la > 180) la -= 360; if (Mathf.Abs(la) > 176) lx = transform.forward; Body.angularVelocity = Vector3.Lerp(av, lx * Mathf.Clamp(la * Mathf.Deg2Rad * 6, -6, 6) + up * cmd.steer, 1 - Mathf.Exp(-dt * 14));
                }
                else if (flipT < 0) Body.AddTorque(t, ForceMode.Acceleration);
                lean = Mathf.Lerp(lean, 0, .05f); pitch = Mathf.Lerp(pitch, 0, .05f);
                if (Boosting) Body.AddForce(transform.forward * def.accel * .6f, ForceMode.Acceleration);
            }

            bool pressed = cmd.jump && !prevJump; prevJump = cmd.jump;
            if (player && pressed && !Grounded && !airJumpUsed && air > .08f && (up.y > .3f || wallT > 0) && righting <= 0 && tumble <= 0 && flipT < 0) AirJump(cmd.throttle, cmd.steer);
            if (flipT >= 0) FlipStep(dt);
            if (cmd.jump && Grounded && flipTime <= 0 && clock > jumpReady)
            {
                jumpReady = clock + 1.6f; Body.AddForce((normal.y < .8f ? (normal + Vector3.up * .35f).normalized : Vector3.up) * 9.5f, ForceMode.VelocityChange); /* off a wall you jump away from it */
                AudioMan.Play("jump", transform.position, .6f); FX.Dust(transform.position, 10, 2);
            }
            // the low centre of mass that keeps cars planted would also stand them back up like a toy, so it moves to mid-body once they tip
            bool over = !Grounded && up.y < .55f && righting <= 0 && wallT <= 0; if (over != tipped) { tipped = over; Body.centerOfMass = new Vector3(0, over ? rig.bounds.center.y * 1.02f : rig.radii[0] * .75f, 0); }
            tumble = Mathf.Max(0, tumble - dt); bool lying = up.y < .5f && !Grounded && righting <= 0 && flipT < 0 && Mathf.Abs(v.y) < 4 && Physics.CheckSphere(Body.worldCenterOfMass, rig.bounds.extents.y + .75f, Layers.World, QueryTriggerInteraction.Ignore);
            Scraping = lying && up.y < .35f && Mathf.Abs(v.y) < 1.5f && wallT <= 0;
            if (Scraping) { var flat = new Vector3(v.x, 0, v.z); Body.AddForce(-Vector3.ClampMagnitude(flat / dt, 11), ForceMode.Acceleration); Body.AddTorque(-Body.angularVelocity * 1.2f, ForceMode.Acceleration); }
            // wheels on a wall are not a rollover: the car has to lie there, or be wedged on its side without moving
            pinned = Grounded && up.y < .35f && v.magnitude < 1 && righting <= 0 ? pinned + dt : 0; flipTime = lying && (wallT <= 0 || wallT < 2.2f) || pinned > .5f ? flipTime + dt : 0;
            if (Rolled && (player ? cmd.jump || flipTime > T.rightWait : flipTime > 1.6f))
            {
                righting = T.rightTime; tumble = wallT = pinned = 0; flipTime = 0; rightFrom = Body.rotation; var fl = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (fl.sqrMagnitude < .05f) fl = Vector3.ProjectOnPlane(up, Vector3.up); if (fl.sqrMagnitude < .01f) fl = Vector3.forward; rightTo = Quaternion.LookRotation(fl);
                if (Quaternion.Angle(rightFrom, rightTo) > 175) rightFrom = rightFrom * Quaternion.Euler(0, 0, 8); /* from flat on the roof, roll sideways and not over the nose */
                var keep = Vector3.ProjectOnPlane(v, Vector3.up) * .7f; Body.linearVelocity = keep + Vector3.up * 6.5f; AudioMan.Play("jump", transform.position, .8f, .8f); FX.Dust(transform.position, 10, 2); }
            if (righting > 0)
            {   // hop off the ground and roll back onto the wheels, always in the same short time
                righting -= dt; float rk = Mathf.Clamp01(1 - righting / T.rightTime); Body.MoveRotation(Quaternion.Slerp(rightFrom, rightTo, rk * rk * (3 - 2 * rk))); Body.angularVelocity = Vector3.zero; jumpReady = clock + .3f; if (righting <= 0 && up.y < .35f) stuckOver = true;
            }
            if (stuckOver)
            {
                stuckOver = false; flipTime = 0; var f = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (f.sqrMagnitude < .01f) f = Vector3.forward;
                Body.position += Vector3.up * 1.4f; Body.rotation = Quaternion.LookRotation(f); Body.angularVelocity = Vector3.zero; Body.linearVelocity = Vector3.up * 2;
            }
        }

        /// <summary>Starts, charges and releases a committed drift. Called on the ground, player cars only.</summary>
        void DriftStep(float dt, float vf, Vector3 fwd)
        {
            var T = GameTuning.I; bool hold = cmd.drift && vf > T.driftMinSpeed;
            if (driftDir == 0) { if (hold && Mathf.Abs(cmd.steer) > .25f) { driftDir = Mathf.Sign(cmd.steer); driftCharge = 0; DriftTier = 0; chained = chain > 0 && clock - lastMini < T.chainWindow; } return; }
            if (!hold) { ReleaseDrift(fwd); return; }
            driftCharge += dt * (def.perk == "drift" ? 1.4f : 1) * (T.driftCharge + T.driftChargeSteer * Mathf.Max(0, cmd.steer * driftDir));
            DriftTier = driftCharge >= T.driftTier3 ? 3 : driftCharge >= T.driftTier2 ? 2 : driftCharge >= T.driftTier1 ? 1 : 0;
            if (DriftTier > 0 && Grounded && Owner) Owner.DriftSparks(DriftTier, dt);
        }
        void ReleaseDrift(Vector3 fwd)
        {
            var T = GameTuning.I; int tier = DriftTier; driftDir = 0; driftCharge = 0; DriftTier = 0;
            if (tier == 0) { chain = 0; return; }
            chain = chained ? Mathf.Min(chain + 1, T.chainMax + (def.perk == "drift" ? 1 : 0)) : 1; float bonus = 1 + T.chainBonus * (chain - 1); lastMini = clock;
            Boost(tier == 3 ? T.mini3 : tier == 2 ? T.mini2 : T.mini1, tier == 3 ? T.miniKick3 : tier == 2 ? T.miniKick2 : T.miniKick1, bonus, fwd);
            if (Owner) Owner.MiniTurbo(tier); 
            float had = turbo; turbo = Mathf.Min(100, turbo + DriftRefill(tier)); int got = Mathf.RoundToInt(turbo - had);
            HUD.Toast("DRIFT BOOST" + (chain > 1 ? " x" + chain : "") + (turbo >= 100 ? "   TURBO FULL" : "   +" + got + " TURBO"), TierColors[tier]); AudioMan.Play("turbo", transform.position, .7f, 1.1f + .12f * tier);
        }
        /// <summary>Turbo a drift of this tier puts back in the tank. Upgrades and the Furnace's perk raise it.</summary>
        public float DriftRefill(int tier) { var T = GameTuning.I; return tier <= 0 ? 0 : (tier == 3 ? T.driftRefill3 : tier == 2 ? T.driftRefill2 : T.driftRefill1) * turboMult * (def.perk == "nitro" ? 1.6f : 1); }
        /// <summary>A short burst: raises the top speed for a while and kicks the car forward, never past the boost cap.</summary>
        void Boost(float seconds, float kick, float bonus, Vector3 fwd)
        {
            var T = GameTuning.I; miniT = Mathf.Max(miniT, seconds * bonus); miniMul = bonus;
            float vf = Vector3.Dot(Body.linearVelocity, fwd), room = TopSpeed * T.boostCap - vf; if (room > 0) Body.AddForce(fwd * Mathf.Min(kick * bonus, room), ForceMode.VelocityChange);
        }
        /// <summary>The Skipjack's perk makes both air jumps 25% stronger.</summary>
        float Hop { get { return def.perk == "air" ? 1.25f : 1; } }
        /// <summary>Second jump in the air. The stick picks it: forward front flip, back back flip, left or right barrel roll, neutral a higher straight jump.</summary>
        void AirJump(float f, float s)
        {
            var T = GameTuning.I; var v = Body.linearVelocity; airJumpUsed = true; var flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (flat.sqrMagnitude < .01f) flat = Vector3.ProjectOnPlane(transform.up, Vector3.up); flat.Normalize();
            if (Mathf.Abs(f) < .5f && Mathf.Abs(s) < .5f) { v.y = Mathf.Max(v.y, 0) + T.doubleJump * Hop; LastAirMove = "straight"; var hv = Vector3.ProjectOnPlane(v, Vector3.up); v = Push(v, hv.magnitude > 3 ? hv.normalized : flat, hv.magnitude > 3 ? T.hopPush : 0); }
            else
            {
                v.y = Mathf.Max(v.y, 0) + T.flipJump * Hop; flipT = 0; flipFrom = Body.rotation; flipBase = Quaternion.LookRotation(flat); wallT = 0;
                // Unity turns clockwise looking along the axis: about +right the nose dips, about +forward the left side drops
                if (Mathf.Abs(f) >= Mathf.Abs(s)) { flipAxis = f > 0 ? Vector3.right : Vector3.left; LastAirMove = f > 0 ? "front" : "back"; }
                else { flipAxis = s > 0 ? Vector3.back : Vector3.forward; LastAirMove = s > 0 ? "right" : "left"; }
                // like Rocket League: the flip throws the car the way the stick points, diagonals included
                var way = flat * f + Vector3.Cross(Vector3.up, flat) * s; if (Mathf.Abs(f) > .4f && Mathf.Abs(s) > .4f) flipAxis = new Vector3(f, 0, -s).normalized; v = Push(v, way.normalized, T.flipPush * (f < -.5f ? .85f : 1));
            }
            Body.linearVelocity = v; AudioMan.Play("jump", transform.position, .6f, 1.25f); FX.Dust(transform.position, 6, 1.5f);
        }
        /// <summary>Adds speed along a direction. Already near the boost cap it still gives a third, so a flip is always felt.</summary>
        Vector3 Push(Vector3 v, Vector3 way, float amount) { float room = TopSpeed * GameTuning.I.boostCap - Vector3.Dot(v, way); return v + way * Mathf.Clamp(room, amount * .33f, amount) * Hop; }
        /// <summary>Turns the car one full turn about the chosen axis, easing in and out, and ends exactly level.</summary>
        void FlipStep(float dt)
        {
            flipT += dt; float k = Mathf.Clamp01(flipT / (GameTuning.I.flipTime * (def.perk == "air" ? .7f : 1))), e = k * k * (3 - 2 * k);
            Body.MoveRotation(Quaternion.Slerp(flipFrom, flipBase, k * 3) * Quaternion.AngleAxis(360 * e, flipAxis)); Body.angularVelocity = Vector3.zero;
            if (k >= 1) { flipT = -1; trickReady = true; } else if (Grounded && flipT > .12f) flipT = -1; // hit the ground early: no trick, the normal righting takes over
        }
        void Touchdown(Vector3 up)
        {
            var T = GameTuning.I; if (trickReady && player && Vector3.Angle(up, Vector3.up) < T.trickAngle) { Boost(T.trickBoost * (def.perk == "air" ? 1.5f : 1), T.trickKick, 1, Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized); HUD.Toast("TRICK!", Kit.Blue); Career.Add("tricks"); if (Owner) Owner.Trick(); AudioMan.Play("turbo", transform.position, .7f, 1.4f); }
            trickReady = false;
        }

        void Update()
        {
            if (def == null) return;
            float dt = Time.deltaTime; TurnWheels(dt);
            steerVis = Mathf.Lerp(steerVis, cmd.steer * 28, dt * 12);
            rig.body.localRotation = Quaternion.Slerp(rig.body.localRotation, Quaternion.Euler(pitch, 0, -lean), dt * 10);
            PlaceWheels();
            foreach (var s in skids) if (s) s.emitting = Skidding && Grounded;
            if (Skidding && Grounded && Random.value < dt * 30)
                foreach (var s in skids) if (s) FX.TireSmoke(s.transform.position);
            if (DriftTier > 0 && Grounded) foreach (var s in skids) if (s && Random.value < dt * 45) FX.DriftSparks(s.transform.position, -transform.forward, TierColors[DriftTier], DriftTier);
        }

        float lift;
        /// <summary>Looks only: puts the tires where the suspension has them. When one would run out of room, the body rides up on it instead of sinking onto the tire.</summary>
        void PlaceWheels()
        {
            float need = 0; var lay = rig.body.localRotation;
            for (int i = 0; i < rig.wheels.Count; i++)
            {
                var p = rig.Hub(i); float up = Mathf.Clamp(travel[i], -Droop, .28f), sunk = p.y - (lay * p).y; p.y += up; if (rig.room != null) need = Mathf.Max(need, up + sunk - rig.room[i]);
                rig.wheels[i].localPosition = p;
                rig.wheels[i].localRotation = Quaternion.Euler(0, p.z > .6f ? steerVis : 0, 0) * Quaternion.Euler(spin[i], 0, 0);
            }
            lift = Mathf.Max(need, Mathf.Lerp(lift, 0, Time.deltaTime * 8)); if (!walker) rig.body.localPosition = Vector3.up * lift;
        }

        /// <summary>Looks and sound only. In the air the wheels race on the throttle; a plain handbrake drags the rear ones, a powered drift does not.</summary>
        void TurnWheels(float dt)
        {
            float road = walker ? ForwardSpeed : Vector3.Dot(Body.linearVelocity, transform.forward); /* on the ground exactly the road speed, with no lag, or the tires cover the wrong distance when pulling away and braking */
            race = Mathf.Lerp(race, Grounded || walker ? 0 : cmd.throttle * TopSpeed * .25f, 1 - Mathf.Exp(-dt * (Grounded ? 25 : 6))); WheelSpeed = road + race;
            for (int i = 0; i < spin.Length; i++)
            {
                float locked = cmd.drift && !Drifting && rig.pivots[i].z < 0 ? .15f : 1;
                float turn = WheelSpeed / rig.Seen(i) * Mathf.Rad2Deg * dt * locked; spin[i] = (spin[i] + turn) % 360; rig.Tread(i, turn);
            }
        }
        float race;

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            transform.SetPositionAndRotation(pos, rot); Body.position = pos; Body.rotation = rot;
            Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            foreach (var s in skids) if (s) s.Clear();
            driftDir = driftCharge = miniT = 0; DriftTier = chain = 0; flipT = -1; trickReady = airJumpUsed = false; wallT = righting = tumble = flipTime = pinned = 0;
        }
    }

    public static class Layers
    {
        public const int Vehicle = 8, Debris = 9, Blocker = 10, Prop = 11, Bumper = 12;
        /// <summary>Everything wheels and bullets treat as scenery.</summary>
        public static readonly int World = 1 << 0;
        public static readonly int Shootable = (1 << 0) | (1 << Vehicle);

        public static void Setup()
        {
            Physics.IgnoreLayerCollision(Debris, Vehicle, true);
            Physics.IgnoreLayerCollision(Debris, Debris, true);
            Physics.IgnoreLayerCollision(Debris, Blocker, true); Physics.IgnoreLayerCollision(Debris, Prop, true); for (int i = 0; i < 32; i++) if (i != Prop) Physics.IgnoreLayerCollision(Bumper, i, true);
            Physics.gravity = Vector3.down * GameTuning.I.gravity;
        }
    }
}
