using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// Attack helicopter. It is an ordinary Vehicle underneath (so damage, kills, radar, lock-on and X-ray all just work),
    /// with the car hidden and its wheels switched off. Kind 1 sprays a gatling gun, kind 2 fires homing missiles.
    /// </summary>
    public partial class Heli : MonoBehaviour
    {
        Vehicle v; int kind; Transform rotor, rotor2, tail, body; Vector3 muzzle; AudioSource chop; float orbit, dir = 1, alt, burst, wait = 3, volley, rotorSpin = 1, swap; bool crashed; Vector3 vel;
        public static bool IsHeli(Vehicle v) { return v && v.GetComponent<Heli>(); }

        public static Heli Fit(Vehicle v, int kind)
        {
            var h = v.gameObject.AddComponent<Heli>(); h.v = v; h.kind = kind; v.flying = true; v.hasGun = false; v.mods.tire = 1000;
            foreach (var r in v.rig.root.GetComponentsInChildren<Renderer>()) r.enabled = false; foreach (var l in v.GetComponentsInChildren<Light>()) l.enabled = false;
            v.car.enabled = false; var b = v.car.Body; b.useGravity = false; b.linearDamping = 0; b.angularDamping = 4; b.constraints = RigidbodyConstraints.None; b.position = b.position + Vector3.up * 26; b.linearVelocity = Vector3.down * 4;
            h.orbit = Random.value * 360; h.dir = Random.value < .5f ? 1 : -1; h.wait = Random.Range(2.5f, 4f); h.Build(v.rig.bounds.center.y);
            h.chop = v.gameObject.AddComponent<AudioSource>(); h.chop.clip = Assets.Sfx("rotor"); h.chop.loop = true; h.chop.spatialBlend = 1; h.chop.minDistance = 12; h.chop.maxDistance = 140; h.chop.rolloffMode = AudioRolloffMode.Linear; h.chop.volume = .55f; h.chop.dopplerLevel = 0; h.chop.Play(); return h;
        }

        // The models: a news helicopter and a sky crane take turns with the gatling gun, the attack helicopter carries the missiles. Muzzle: where the shots leave, for the right side.
        static readonly (string name, Color paint, Vector3 muzzle)[] Looks = { ("news", new Color(.2f, .38f, .62f), new Vector3(0, -1.02f, 3.1f)), ("crane", new Color(.62f, .25f, .07f), new Vector3(0, -1.42f, 3.25f)), ("attack", new Color(.36f, .39f, .27f), new Vector3(2.35f, -.62f, 1.1f)) };
        static int turn;
        /// <summary>Editor tests: always this model for the gatling helicopter (0 news, 1 crane).</summary>
        public static int Always = -1;
        public string Model { get; private set; } public int Kind { get { return kind; } } public int Pick { get { return pick; } } int pick = -1;

        /// <summary>The store pack's helicopter in the game's own worn paint. False when its files are missing or the old models are asked for.</summary>
        bool Modelled(float y)
        {
            int k = pick = pick >= 0 ? pick : kind == 2 ? 2 : Always >= 0 ? Always : (Net.On ? v.netId : turn++) & 1; /* online every player must see the same one */ var L = Looks[k]; if (!PackModel.HeliMesh(L.name, "Body", Perf.Low, out _)) return false; var mat = PackModel.Mat("e73329", L.paint);
            body = new GameObject("Helicopter").transform; body.SetParent(transform, false); body.localPosition = Vector3.up * y; Model = L.name; muzzle = L.muzzle;
            Transform P(string part) { var m = PackModel.HeliMesh(L.name, part, Perf.Low, out var at); if (!m) return null; var g = Geo.Obj(part, m, mat, body, at, Quaternion.identity).transform; if (v) v.Wears(g.GetComponent<Renderer>()); return g; }
            P("Body"); rotor = P("Rotor"); rotor2 = P("Rotor2"); tail = P("Tail"); return true;
        }

        void Build(float y)
        {
            muzzle = kind == 2 ? new Vector3(1.8f, -.4f, 1.3f) : new Vector3(0, -.95f, 3.3f); if (Modelled(y)) return;
            bool m = kind == 2; var hull = Assets.Surface("metal", m ? new Color(.2f, .21f, .23f) : new Color(.27f, .3f, .22f), .35f, .5f); var dark = Assets.Surface("metal", new Color(.1f, .1f, .11f), .3f, .7f); var paint = Assets.Surface("", m ? new Color(.85f, .16f, .1f) : new Color(.95f, .7f, .15f), .3f);
            var glass = Assets.Surface("", new Color(.05f, .09f, .12f), .9f, .2f, .35f);
            body = new GameObject("Helicopter").transform; body.SetParent(transform, false); body.localPosition = Vector3.up * y;
            Transform P(string n, Mesh mesh, Material mat, Vector3 at, Vector3 size, Vector3 rot) { var g = Geo.Obj(n, mesh, mat, body, at, Quaternion.Euler(rot)).transform; g.localScale = size; return g; }
            var ball = Geo.Puff(); var cube = Geo.Box(Vector3.one); var tube = Geo.Cylinder(.5f, 1, 10);
            P("Fuselage", ball, hull, new Vector3(0, 0, .2f), new Vector3(2.3f, 2.1f, 4.8f), Vector3.zero); P("Canopy", ball, glass, new Vector3(0, .25f, 1.55f), new Vector3(1.7f, 1.35f, 2.1f), Vector3.zero);
            P("Boom", Geo.Cylinder(.5f, 1, 8, .25f), hull, new Vector3(0, .35f, -3.6f), new Vector3(.9f, 4.6f, .9f), new Vector3(-88, 0, 0)); P("Fin", cube, hull, new Vector3(0, 1.15f, -5.75f), new Vector3(.14f, 1.7f, 1), new Vector3(-12, 0, 0)); P("Tailplane", cube, hull, new Vector3(0, .5f, -5.3f), new Vector3(2, .1f, .55f), Vector3.zero);
            P("Stripe", cube, paint, new Vector3(0, .05f, -2.4f), new Vector3(.55f, .55f, 1.2f), Vector3.zero); P("Mast", tube, dark, new Vector3(0, 1.2f, .1f), new Vector3(.45f, .6f, .45f), Vector3.zero);
            for (int s = -1; s <= 1; s += 2) { P("Skid", tube, dark, new Vector3(s * .95f, -1.35f, .2f), new Vector3(.16f, 3.6f, .16f), new Vector3(90, 0, 0)); P("Strut", tube, dark, new Vector3(s * .78f, -1.05f, 1), new Vector3(.12f, .7f, .12f), new Vector3(0, 0, s * 22)); P("Strut", tube, dark, new Vector3(s * .78f, -1.05f, -.6f), new Vector3(.12f, .7f, .12f), new Vector3(0, 0, s * 22)); }
            rotor = new GameObject("Rotor").transform; rotor.SetParent(body, false); rotor.localPosition = new Vector3(0, 1.55f, .1f); for (int i = 0; i < 2; i++) Geo.Obj("Blade", Geo.Box(new Vector3(.42f, .07f, 11.5f)), dark, rotor, Vector3.zero, Quaternion.Euler(0, i * 90, 0));
            tail = new GameObject("Tail rotor").transform; tail.SetParent(body, false); tail.localPosition = new Vector3(.2f, 1.25f, -5.9f); Geo.Obj("Blade", Geo.Box(new Vector3(.06f, 1.9f, .2f)), dark, tail, Vector3.zero, Quaternion.identity); Geo.Obj("Blade", Geo.Box(new Vector3(.06f, .2f, 1.9f)), dark, tail, Vector3.zero, Quaternion.identity);
            if (m) for (int s = -1; s <= 1; s += 2) { P("Wing", cube, hull, new Vector3(s * 1.35f, -.15f, .1f), new Vector3(1.2f, .12f, .6f), Vector3.zero); P("Pod", tube, dark, new Vector3(s * 1.8f, -.4f, .25f), new Vector3(.42f, 1.5f, .42f), new Vector3(90, 0, 0)); P("Tip", Geo.Cylinder(.5f, 1, 8, 0), paint, new Vector3(s * 1.8f, -.4f, 1.1f), new Vector3(.4f, .3f, .4f), new Vector3(90, 0, 0)); }
            else { P("Gun", tube, dark, new Vector3(0, -.95f, 2), new Vector3(.36f, 1.3f, .36f), new Vector3(90, 0, 0)); P("Barrels", tube, dark, new Vector3(0, -.95f, 2.85f), new Vector3(.2f, .7f, .2f), new Vector3(90, 0, 0)); }
        }

        /// <summary>Only the look, for a replay: the same model with turning rotors and nobody flying it.</summary>
        public static Heli Stand(GameObject on, int kind, int pick, float y) { var h = on.AddComponent<Heli>(); h.kind = kind; h.pick = pick; h.Build(y); return h; }
        public void Shot() { rotorSpin = .4f; }

        Vector3 Muzzle(int side) { return body.TransformPoint(side * muzzle.x, muzzle.y, muzzle.z); }

        void FixedUpdate()
        {
            if (!v) return; var b = v.car.Body; float dt = Time.fixedDeltaTime; if (dt <= 0) return;
            if (!v.Alive) { Fall(b, dt); return; } if (v.remote) { Shadow(b, dt); return; }
            var G = GameManager.I; Vehicle t = null; float best = 1e9f; if (G) foreach (var o in G.vehicles) { if (!o || !o.Alive || o.team == v.team || IsHeli(o)) continue; float d = (o.transform.position - b.position).sqrMagnitude; if (d < best) { best = d; t = o; } }
            v.target = t; Vector3 home = t ? t.transform.position : Vector3.zero;
            // circle the target, now and then changing direction
            swap -= dt; if (swap <= 0) { swap = Random.Range(5f, 10f); if (Random.value < .4f) dir = -dir; }
            float R = kind == 2 ? 38 : 25; orbit += dir * (kind == 2 ? 11 : 16) / R * Mathf.Rad2Deg * dt; var want = home + Quaternion.Euler(0, orbit, 0) * Vector3.forward * R;
            float floor = Physics.Raycast(new Vector3(want.x, 90, want.z), Vector3.down, out var gh, 120, Layers.World, QueryTriggerInteraction.Ignore) ? gh.point.y : 0, under = Physics.Raycast(b.position, Vector3.down, out var uh, 60, Layers.World, QueryTriggerInteraction.Ignore) ? uh.point.y : floor;
            float a = Mathf.Max(floor, under) + (kind == 2 ? 14 : 10); alt = alt == 0 ? b.position.y : Mathf.MoveTowards(alt, a, 9 * dt); want.y = alt;
            var go = Vector3.ClampMagnitude((want - b.position) * 1.1f, 24); vel = Vector3.MoveTowards(b.linearVelocity, go, 16 * dt); b.linearVelocity = vel;
            // nose at the target, leaning into the way it is flying
            var face = t ? t.Center - b.position : b.linearVelocity; face.y = 0; if (face.sqrMagnitude < .01f) face = transform.forward; var yaw = Quaternion.LookRotation(face);
            var local = Quaternion.Inverse(yaw) * vel; var rot = yaw * Quaternion.Euler(Mathf.Clamp(local.z * 1.3f, -18, 18), 0, Mathf.Clamp(-local.x * 1.3f, -22, 22)); b.MoveRotation(Quaternion.Slerp(b.rotation, rot, 1 - Mathf.Exp(-dt * 4))); b.angularVelocity = Vector3.zero;
            if (t && G.Live) Shoot(t, dt);
        }

        void Shoot(Vehicle t, float dt)
        {
            var m = Muzzle(1); var to = t.Center - m; float d = to.magnitude; bool see = d < (kind == 2 ? 80 : 58) && !Physics.Linecast(m, t.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore); float pace = Mathf.Max(.5f, v.mods.recharge);
            if (kind == 1)
            {   // gatling: bursts with a pause to dodge between
                if (burst > 0) { burst -= dt; volley -= dt; if (volley <= 0 && see) { volley = .075f; Gatling(m, t); } if (burst <= 0) wait = Random.Range(1.8f, 2.8f) / pace; return; }
                wait -= dt; if (wait <= 0 && see) { burst = 1.6f; volley = 0; Net.HeliFire(v, t); AudioMan.Play("rotary", m, .7f, .9f, 120); }
                return;
            }
            wait -= dt; if (wait > 0 || !see) return; wait = Random.Range(5.5f, 7.5f) / pace; Net.HeliFire(v, t); StartCoroutine(Volley(t));
        }

        void Gatling(Vector3 m, Vehicle t)
        {
            var aim = t.Center + t.car.Body.linearVelocity * .12f - m; var dirn = Quaternion.Euler(Random.insideUnitSphere * 4f) * aim.normalized; var end = m + dirn * 70;
            if (Vehicle.Trace(m, dirn, 70, 0, v, out var h)) { end = h.point; var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (o && o.team != v.team) o.Damage(1.7f * v.mods.damage, v, h.point, "Chopper gatling"); else FX.Dust(h.point, 1, .5f); FX.Sparks(h.point, h.normal, 2); }
            FX.Tracer(m, end, new Color(1, .55f, .25f), .22f); FX.Muzzle(m, dirn, .7f); AudioMan.Play("mg", m, .3f, Random.Range(.8f, .9f), 100);
        }

        System.Collections.IEnumerator Volley(Vehicle t)
        {
            var w = GameTuning.I.weapons[(int)WeaponId.MissileRack]; if (t.isPlayer) HUD.Toast("MISSILES INCOMING", new Color(1, .3f, .2f));
            for (int i = 0; i < 2; i++)
            {
                if (!v || !v.Alive || !t) yield break; var m = Muzzle(i == 0 ? -1 : 1); var fly = (body.forward + Vector3.down * .25f).normalized * Mathf.Max(30, w.speed * .8f);
                Projectile.Fire(v, w, m, fly, .55f, t); FX.Muzzle(m, fly.normalized, 1.4f); AudioMan.Play(string.IsNullOrEmpty(w.sfx) ? "rocket" : w.sfx, m, .9f, 1.1f, 140); yield return new WaitForSeconds(.35f);
            }
        }

        void Fall(Rigidbody b, float dt)
        {
            if (crashed) return; b.useGravity = true; b.AddTorque(Vector3.up * 5, ForceMode.Acceleration); rotorSpin = Mathf.MoveTowards(rotorSpin, .25f, dt * .5f); if (chop) chop.pitch = Mathf.MoveTowards(chop.pitch, .5f, dt * .4f);
            if (Random.value < dt * 30) FX.Smoke(body.TransformPoint(0, .4f, -2.5f), 1.6f, .1f, .6f, Vector3.up * 2, 1.6f);
            if (Physics.Raycast(b.position + Vector3.up, Vector3.down, out var h, 2.6f, Layers.World, QueryTriggerInteraction.Ignore))
            {   // hits the ground: one more explosion that hurts anyone underneath
                crashed = true; FX.Explosion(h.point + Vector3.up, 9, "explosion_big"); Explode.Damage(h.point + Vector3.up, 9, 34, 10, v.lastAttacker, v, "Chopper crash"); if (rotor) rotor.gameObject.SetActive(false); if (rotor2) rotor2.gameObject.SetActive(false); if (chop) chop.Stop(); b.angularDamping = 2;
            }
        }

        void LateUpdate()
        {
            if (!rotor) return; rotor.Rotate(0, 1500 * rotorSpin * Time.deltaTime, 0, Space.Self); if (rotor2) rotor2.Rotate(0, -1500 * rotorSpin * Time.deltaTime, 0, Space.Self); if (tail) tail.Rotate(2400 * rotorSpin * Time.deltaTime, 0, 0, Space.Self); if (chop && v.Alive) chop.pitch = (.95f + vel.magnitude * .006f) * AudioMan.Warp;
        }
    }
}
