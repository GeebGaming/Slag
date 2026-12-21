using UnityEngine;

namespace CrashCrew
{
    public struct DriveCommand { public float throttle, steer; public bool drift, turbo, jump; }

    /// <summary>Arcade car physics: ray-cast suspension, direct yaw control, separate grip and drift.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        const float Probe = .6f, Droop = .3f;
        public DriveCommand cmd;
        public float speedMult = 1, accelMult = 1, turboMult = 1, slow;
        [System.NonSerialized] public float turbo = 60;
        public bool Grounded { get; private set; }
        public bool Boosting { get; private set; }
        public float AirTime { get { return air; } }
        public bool Skidding { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float LateralSpeed { get; private set; }
        public float TopSpeed { get { return def.topSpeed * speedMult * rimDrag; } }
        public Rigidbody Body { get; private set; }
        /// <summary>Velocity before the physics step, i.e. before a crash changed it.</summary>
        public Vector3 PrevVelocity { get; private set; }

        VehicleDef def; VehicleRig rig;
        float[] spin, travel; bool[] contact;
        float air, steerVis, lean, pitch, jumpReady, flipTime, lastVf;
        TrailRenderer[] skids;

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

        float tumble, righting; bool stuckOver, tipped; bool player { get { return vehicle ? vehicle.isPlayer : (vehicle = GetComponent<Vehicle>()).isPlayer; } } Vehicle vehicle;
        /// <summary>On its side or roof and not going anywhere.</summary>
        public bool Scraping { get; private set; }
        public bool Rolled { get { return flipTime > .35f; } }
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

        void FixedUpdate()
        {
            if (def == null) return;
            float dt = Time.fixedDeltaTime, g = -Physics.gravity.y;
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
            bool was = Grounded; Grounded = hits > 0; if (!Grounded) air += dt; else { if (!was && air > .3f) GetComponent<Vehicle>().Landed(air); air = 0; }
            Vector3 v = Body.linearVelocity; PrevVelocity = v;
            slow = Mathf.MoveTowards(slow, 0, dt * .55f);
            float slowMul = 1 - slow * .55f;

            bool canBoost = cmd.turbo && turbo > 0 && cmd.throttle > -.1f;
            Boosting = canBoost;
            if (canBoost) turbo = Mathf.Max(0, turbo - GameTuning.I.turboDrain * dt);
            else turbo = Mathf.Min(100, turbo + GameTuning.I.turboRegen * turboMult * dt);

            if (Grounded)
            {
                normal.Normalize();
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
                float top = TopSpeed * slowMul * (Boosting ? GameTuning.I.turboSpeed : 1);
                float acc = def.accel * accelMult * (Boosting ? GameTuning.I.turboAccel : 1);
                float thr = Boosting ? Mathf.Max(cmd.throttle, 1) : cmd.throttle, a = 0;
                if (thr > .02f) a = vf < -1 ? 45 * thr : vf < top ? acc * thr * (1 - Mathf.Pow(Mathf.Clamp01(vf / top), 3)) : -(vf - top) * 1.2f;
                else if (thr < -.02f) a = vf > 1 ? 46 * thr : vf > -top * .45f ? acc * .8f * thr : 0;
                else a = -Mathf.Clamp(vf * .9f, -9, 9);
                if (cmd.drift) a -= Mathf.Clamp(vf * .35f, -8, 8);
                // steep banks: the engine and tires lose their bite and momentum bleeds away, so you ride up a wall and roll back instead of climbing it
                float climb = Mathf.Clamp01((normal.y - .3f) / .45f), frac = Mathf.Clamp01(hits / (float)n * 1.5f) * climb;
                if (normal.y < .8f) Body.AddForce(-Vector3.ProjectOnPlane(v, normal) * (.8f - normal.y) * 8f, ForceMode.Acceleration);
                Body.AddForce(fwd * a * frac, ForceMode.Acceleration);
                bool slide = cmd.drift && Mathf.Abs(vf) > 7;
                float lat = Mathf.Clamp(-vs * (slide ? 1.6f : 9f) * rimGrip, slide ? -13 : -48 * rimGrip, slide ? 13 : 48 * rimGrip);
                // tires push at road level, so the body leans out of a corner and can go over if something trips it
                Body.AddForceAtPosition(right * lat * Mathf.Max(frac, .35f * Mathf.Clamp01(hits / (float)n * 1.5f)) * Body.mass, Body.worldCenterOfMass - up * GameTuning.I.bodyRoll * (rig.bounds.size.y / 1.5f));
                // hold still on slopes
                if (Mathf.Abs(thr) < .02f && v.magnitude < 1.5f) Body.AddForce(-Vector3.ProjectOnPlane(v, normal) * 6 + Vector3.ProjectOnPlane(Vector3.up * g, normal), ForceMode.Acceleration);

                float yaw = Vector3.Dot(Body.angularVelocity, up);
                float grip = Mathf.Clamp(vf / 7f, -1, 1) * Mathf.Lerp(1, .62f, Mathf.Abs(vf) / TopSpeed) * (cmd.drift ? 1.4f : 1);
                float want = (cmd.steer + pull * Mathf.Clamp01(Mathf.Abs(vf) / 14)) * def.turn * grip;
                Body.AddTorque(up * (want - yaw) * 11, ForceMode.Acceleration);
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
                t += transform.right * cmd.throttle * 1.5f + up * (cmd.steer * 2.2f - Vector3.Dot(av, up) * 1.2f);
                Body.AddTorque(t, ForceMode.Acceleration);
                lean = Mathf.Lerp(lean, 0, .05f); pitch = Mathf.Lerp(pitch, 0, .05f);
                if (Boosting) Body.AddForce(transform.forward * def.accel * .6f, ForceMode.Acceleration);
            }

            if (cmd.jump && Grounded && Time.time > jumpReady)
            {
                jumpReady = Time.time + 1.6f; Body.AddForce(Vector3.up * 9.5f, ForceMode.VelocityChange);
                AudioMan.Play("jump", transform.position, .6f); FX.Dust(transform.position, 10, 2);
            }
            // the low centre of mass that keeps cars planted would also stand them back up like a toy, so it moves to mid-body once they tip
            bool over = !Grounded && up.y < .55f && righting <= 0; if (over != tipped) { tipped = over; Body.centerOfMass = new Vector3(0, over ? rig.bounds.center.y * 1.02f : rig.radii[0] * .75f, 0); }
            tumble = Mathf.Max(0, tumble - dt); Scraping = up.y < .35f && !Grounded && righting <= 0 && Mathf.Abs(v.y) < 1.5f && Physics.CheckSphere(Body.worldCenterOfMass, rig.bounds.extents.y + .75f, Layers.World, QueryTriggerInteraction.Ignore);
            if (Scraping) { var flat = new Vector3(v.x, 0, v.z); Body.AddForce(-Vector3.ClampMagnitude(flat / dt, 11), ForceMode.Acceleration); Body.AddTorque(-Body.angularVelocity * 1.2f, ForceMode.Acceleration); }
            flipTime = up.y < .35f && v.magnitude < 9 && righting <= 0 ? flipTime + dt : 0;
            if (Rolled && (player ? cmd.jump || flipTime > 4 : flipTime > 1.6f)) { righting = 1.1f; tumble = 0; flipTime = 0; Body.AddForce(Vector3.up * 8.5f - Vector3.ProjectOnPlane(v, Vector3.up), ForceMode.VelocityChange); AudioMan.Play("jump", transform.position, .8f, .8f); FX.Dust(transform.position, 10, 2); }
            if (righting > 0)
            {   // kick off the ground and roll back onto the wheels
                righting -= dt; var axis = Vector3.Cross(up, Vector3.up); if (axis.magnitude < .25f && up.y < 0) axis = transform.forward; Body.AddTorque(axis * 46 - Body.angularVelocity * 6, ForceMode.Acceleration); jumpReady = Time.time + .5f; if (up.y > .9f && Grounded) righting = 0; else if (righting <= 0 && up.y < .35f) stuckOver = true;
            }
            if (stuckOver)
            {
                stuckOver = false; flipTime = 0; var f = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (f.sqrMagnitude < .01f) f = Vector3.forward;
                Body.position += Vector3.up * 1.4f; Body.rotation = Quaternion.LookRotation(f); Body.angularVelocity = Vector3.zero; Body.linearVelocity = Vector3.up * 2;
            }
        }

        void Update()
        {
            if (def == null) return;
            float dt = Time.deltaTime;
            steerVis = Mathf.Lerp(steerVis, cmd.steer * 28, dt * 12);
            for (int i = 0; i < rig.wheels.Count; i++)
            {
                float locked = cmd.drift && rig.pivots[i].z < 0 ? .15f : 1;
                spin[i] += ForwardSpeed / rig.radii[i] * Mathf.Rad2Deg * dt * locked; spin[i] %= 360;
                var p = rig.pivots[i]; p.y += Mathf.Clamp(travel[i], -Droop, .28f);
                rig.wheels[i].localPosition = p;
                rig.wheels[i].localRotation = Quaternion.Euler(0, p.z > .6f ? steerVis : 0, 0) * Quaternion.Euler(spin[i], 0, 0);
            }
            rig.body.localRotation = Quaternion.Slerp(rig.body.localRotation, Quaternion.Euler(pitch, 0, -lean), dt * 10);
            foreach (var s in skids) if (s) s.emitting = Skidding && Grounded;
            if (Skidding && Grounded && Random.value < dt * 30)
                foreach (var s in skids) if (s) FX.TireSmoke(s.transform.position);
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            transform.SetPositionAndRotation(pos, rot); Body.position = pos; Body.rotation = rot;
            Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            foreach (var s in skids) if (s) s.Clear();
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
