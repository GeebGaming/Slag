using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>What a gang car does besides driving at you. Sent online as a byte, so add new ones at the end.</summary>
    public enum Role : byte { None, Fixer, Aegis, Sapper, Spotter, Stalker, Thief, Hauler }

    public partial class Vehicle { [NonSerialized] public Role role; /* scrap this car has taken from the player on this machine */ [NonSerialized] public int loot; }

    /// <summary>
    /// The rivals with a job. Everyone's machine carries this component for the look of it; only the car's owner lets it do anything.
    /// Fixer repairs its friends, Aegis shields them from shots fired outside its dome, Sapper mines the road in front of you, Spotter calls artillery when it can see you,
    /// Stalker waits behind you and charges, Thief rams your scrap loose and runs, and the Hauler is the prize of a convoy.
    /// </summary>
    public class Crafty : MonoBehaviour
    {
        public const float Reach = 26, Dome = 13, Lock = 2.6f; const int Greed = 60;
        public static readonly List<Crafty> All = new List<Crafty>(); public Vehicle v; public Role role; public bool dash;
        public float charge; float cool, until, scan, runT, mineT = 3, ring; Vector3 run; bool see, told; Vehicle friend; LineRenderer line; Transform spin, dome; MeshRenderer skin; GameManager G { get { return GameManager.I; } }
        void OnEnable() { All.Add(this); } void OnDisable() { All.Remove(this); }

        static readonly string[] Tip = { "", "FIXER: REPAIRS THE GANG. WRECK IT FIRST", "AEGIS: ITS DOME BLOCKS YOUR SHOTS. GET INSIDE", "SAPPER: MINES THE ROAD AHEAD OF YOU", "SPOTTER: HIDE FROM ITS BEAM OR ARTILLERY FOLLOWS", "STALKER: WATCH YOUR BACK", "THIEF: STEALS YOUR SCRAP. WRECK IT TO GET IT BACK", "" };
        public static bool Lone(Role r) { return r == Role.Fixer || r == Role.Aegis || r == Role.Spotter || r == Role.Thief; }

        public static Crafty Fit(Vehicle v, Role role)
        {
            if (role == Role.None) return null; v.role = role; var c = v.gameObject.AddComponent<Crafty>(); c.v = v; c.role = role; c.cool = role == Role.Stalker ? 5 : 3; c.Build(); if (role == Role.Sapper) v.mines = Mathf.Max(v.mines, 9); if (role == Role.Hauler && GameManager.I.enc) GameManager.I.enc.haul = v;
            string k = "met_" + role; int met = PlayerPrefs.GetInt(k, 0); if (role != Role.Hauler && met < 3) { PlayerPrefs.SetInt(k, met + 1); HUD.Toast(Tip[(int)role], Kit.Amber); } return c;
        }

        static Mesh ball;
        /// <summary>A smooth sphere of radius 1 for the dome.</summary>
        static Mesh Ball()
        {
            if (ball) return ball; const int A = 40, B = 20; var p = new List<Vector3>(); var t = new List<int>(); for (int b = 0; b <= B; b++) for (int a = 0; a <= A; a++) { float u = a * Mathf.PI * 2 / A, w = b * Mathf.PI / B; p.Add(new Vector3(Mathf.Cos(u) * Mathf.Sin(w), Mathf.Cos(w), Mathf.Sin(u) * Mathf.Sin(w))); }
            for (int b = 0; b < B; b++) for (int a = 0; a < A; a++) { int i = b * (A + 1) + a; t.AddRange(new[] { i, i + 1, i + A + 2, i, i + A + 2, i + A + 1 }); } ball = new Mesh { name = "Dome" }; ball.SetVertices(p); ball.SetNormals(p); ball.SetTriangles(t, 0); ball.RecalculateBounds(); return ball;
        }

        // ---- the gear on the roof, so you can tell them apart from far away
        static Material Steel { get { return Assets.Surface("metal", new Color(.3f, .31f, .33f), .45f, .85f); } }
        static Material Lamp(Color c) { return Assets.Surface("", c, 0, 0, FX.Night ? .9f : 2.2f); } /* night arenas are graded brighter, and a stronger lamp burns out to white there */
        Transform Put(string n, Mesh m, Material mat, Vector3 at, Quaternion q, Transform on = null) { return Geo.Obj(n, m, mat, on ? on : spin, at, q).transform; }
        void Build()
        {
            var on = v.rig.socket ? v.rig.socket : v.transform; spin = new GameObject("Gear").transform; spin.SetParent(on, false); Highlights.Track(spin); var dark = Assets.Flat(0x2A2A2C);
            if (role == Role.Fixer)
            {   // a green cross on a mast, and a welding arm
                var g = Lamp(new Color(.2f, 1, .4f)); Put("Mast", Geo.Cylinder(.12f, 1.3f, 8), Steel, Vector3.up * .65f, Quaternion.identity, on); spin.localPosition = Vector3.up * 1.8f; Put("Cross", Geo.Box(new Vector3(1.5f, .46f, .3f)), g, Vector3.zero, Quaternion.identity); Put("Cross", Geo.Box(new Vector3(.46f, 1.5f, .3f)), g, Vector3.zero, Quaternion.identity); line = Beam(new Color(.3f, 1, .5f), 2);
            }
            else if (role == Role.Aegis)
            {   // a coil of rings under the dome
                var g = Lamp(new Color(.25f, .65f, 1)); Put("Coil", Geo.Cylinder(.42f, 1.5f, 12), Steel, Vector3.up * .75f, Quaternion.identity); for (int i = 0; i < 3; i++) Put("Ring", Geo.Cylinder(.78f - i * .13f, .14f, 16), g, Vector3.up * (.35f + i * .45f), Quaternion.identity);
                dome = Geo.Obj("Dome", Ball(), Assets.Beam(new Color(.2f, .55f, 1, .13f)), null, v.transform.position, Quaternion.identity).transform; Highlights.Track(dome); var mr = skin = dome.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; dome.localScale = Vector3.one * Dome;
            }
            else if (role == Role.Sapper)
            {   // a rack of mines at the back
                Put("Rack", Geo.Box(new Vector3(2.3f, .12f, 1.3f)), Steel, new Vector3(0, -.12f, -.4f), Quaternion.identity); foreach (int s in new[] { -1, 1 }) Put("Leg", Geo.Box(new Vector3(.12f, .9f, .12f)), Steel, new Vector3(s * .7f, -.55f, -.4f), Quaternion.identity);
                for (int i = 0; i < 4; i++) { Put("Mine", Geo.Cylinder(.62f, .26f, 12, .45f), Assets.Surface("hazard", Color.white, .3f), new Vector3((i % 2 * 2 - 1) * .66f, .25f + i / 2 * .42f, -.4f), Quaternion.identity); Put("Lamp", Geo.Cylinder(.17f, .18f, 8), Lamp(new Color(1, .15f, .08f)), new Vector3((i % 2 * 2 - 1) * .66f, .45f + i / 2 * .42f, -.4f), Quaternion.identity); }
            }
            else if (role == Role.Spotter)
            {   // a dish on a tall mast
                Put("Mast", Geo.Cylinder(.1f, 2.2f, 8), Steel, Vector3.up * 1.1f, Quaternion.identity, on); spin.localPosition = Vector3.up * 2.3f; Put("Dish", Geo.Cylinder(.2f, .5f, 18, .95f), Steel, new Vector3(0, 0, .15f), Quaternion.Euler(90, 0, 0)); Put("Eye", Geo.Cylinder(.16f, .5f, 8), Lamp(new Color(1, .2f, .1f)), new Vector3(0, 0, .55f), Quaternion.Euler(90, 0, 0)); line = Beam(Color.red, 2);
            }
            else if (role == Role.Stalker)
            {   // a row of blades down the middle
                for (int i = 0; i < 4; i++) Put("Blade", Geo.Cylinder(.34f, 1.25f - i * .2f, 4, 0), dark, new Vector3(0, .5f - i * .06f, .9f - i * .62f), Quaternion.Euler(-24, 0, 0)); foreach (int s in new[] { -1, 1 }) Put("Eye", Geo.Box(new Vector3(.5f, .12f, .12f)), Lamp(new Color(.75f, .2f, 1)), new Vector3(s * .45f, .2f, 1.05f), Quaternion.identity);
            }
            else if (role == Role.Thief)
            {   // an open grabbing claw and a sack
                Put("Rack", Geo.Box(new Vector3(1.4f, .12f, 1.9f)), Steel, new Vector3(0, -.05f, 0), Quaternion.identity); Put("Arm", Geo.Cylinder(.14f, .7f, 8), Steel, new Vector3(0, .25f, .7f), Quaternion.identity);
                Put("Sack", Geo.Puff(), Assets.Flat(0x7A5C36), new Vector3(0, .5f, -.5f), Quaternion.identity).localScale = new Vector3(1.3f, 1.1f, 1.3f); for (int i = 0; i < 3; i++) Put("Claw", Geo.Cylinder(.1f, 1.1f, 6, .03f), Lamp(new Color(1, .75f, .1f)), new Vector3((i - 1) * .4f, .65f, .75f), Quaternion.Euler(50, (i - 1) * 24, 0));
            }
            else if (role == Role.Hauler)
            {   // crates under a net, and a light you can see across the arena
                var w = Assets.Flat(0x8A6B3F); Put("Crate", Geo.Box(new Vector3(1.5f, 1.1f, 1.4f)), w, new Vector3(0, .55f, .4f), Quaternion.identity); Put("Crate", Geo.Box(new Vector3(1.3f, .9f, 1.2f)), w, new Vector3(.1f, .45f, -1.1f), Quaternion.Euler(0, 12, 0)); Put("Crate", Geo.Box(new Vector3(.9f, .8f, .9f)), Assets.Surface("hazard", Color.white), new Vector3(-.1f, 1.5f, .3f), Quaternion.Euler(0, 24, 0));
                Put("Mark", Geo.Cylinder(.55f, 16, 12), Assets.Beam(new Color(1, .6f, .12f)), Vector3.up * 10, Quaternion.identity);
            }
        }
        LineRenderer Beam(Color c, float gain) { var l = new GameObject("Beam line").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Assets.Fx("fx_scorch_line", true, gain); l.positionCount = 2; l.alignment = LineAlignment.View; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.startColor = l.endColor = c; l.enabled = false; Highlights.Track(l.transform); return l; }
        void OnDestroy() { if (dome) Destroy(dome.gameObject); }

        void Update()
        {
            if (!v || !v.Alive || !G.Live) { if (line) line.enabled = false; if (dome) dome.gameObject.SetActive(v && v.Alive && !G.Live && G.phase == GameManager.Phase.Intro); return; }
            float dt = Time.deltaTime; scan -= dt; cool -= dt; ring -= dt; mineT -= dt;
            if (role == Role.Fixer) Fix(dt); else if (role == Role.Aegis) { if (!dome.gameObject.activeSelf) dome.gameObject.SetActive(true); dome.position = v.transform.position; if (skin && G.cam) skin.enabled = (G.cam.cam.transform.position - dome.position).sqrMagnitude > (Dome + 1.5f) * (Dome + 1.5f); /* seen from inside it would tint the whole screen */ spin.Rotate(0, 200 * dt, 0, Space.Self); } else if (role == Role.Spotter) Spot(dt); else if (role == Role.Sapper && v.Ours) Mine_(); else if (role == Role.Stalker && dash && Time.time > until) { dash = false; cool = Random.Range(4f, 7f); }
        }

        static bool Friend(Vehicle a, Vehicle o) { return o && o != a && o.Alive && o.team == a.team && !o.boss && o.role != Role.Hauler; }
        void Fix(float dt)
        {
            if (scan <= 0) { scan = .3f; friend = null; float low = .97f; foreach (var o in G.vehicles) if (Friend(v, o) && o.health / o.maxHealth < low && (o.Center - v.Center).sqrMagnitude < Reach * Reach) { low = o.health / o.maxHealth; friend = o; } }
            spin.Rotate(0, (friend ? 300 : 60) * dt, 0, Space.World); bool on = friend && friend.Alive; line.enabled = on; if (!on) return; line.SetPosition(0, spin.position); line.SetPosition(1, friend.Center + Vector3.up); line.widthMultiplier = .34f + .1f * Mathf.Sin(Time.time * 30);
            if (Random.value < dt * 14) FX.Sparks(friend.Center + Random.insideUnitSphere, Vector3.up, 2, 5); if (v.Ours) friend.Mend(friend.maxHealth * .05f * dt);
        }
        void Spot(float dt)
        {
            var t = v.target; bool can = t && t.Alive && cool <= 0 && (t.Center - v.Center).sqrMagnitude < 85 * 85; if (scan <= 0) { scan = .1f; see = can && !Physics.Linecast(spin.position, t.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore); }
            if (t) { var to = t.Center - spin.position; if (to.sqrMagnitude > 1) spin.rotation = Quaternion.RotateTowards(spin.rotation, Quaternion.LookRotation(to), 200 * dt); }
            bool on = can && see; charge = Mathf.Clamp(charge + (on ? dt : -dt * 1.6f), 0, Lock); line.enabled = on; if (charge <= 0) told = false; if (!on) return; if (t.isPlayer && !told && charge > .3f) { told = true; HUD.Toast("SPOTTED! GET BEHIND SOMETHING", Kit.Red); AudioMan.UI("lock", .7f); }
            float k = charge / Lock; line.startColor = line.endColor = Color.Lerp(new Color(1, .8f, .2f, .5f), new Color(1, .1f, .05f, 1), k); line.widthMultiplier = .1f + .3f * k; line.SetPosition(0, spin.position + spin.forward * .8f); line.SetPosition(1, t.Center + Vector3.up * .6f); if (charge < Lock) return;
            charge = 0; cool = 5.5f; told = false; if (!v.Ours || !G.enc) return; for (int i = 0; i < 3; i++) { var off = i == 0 ? Vector2.zero : Random.insideUnitCircle * 9; G.enc.StartCoroutine(G.enc.Strike(t.transform.position + t.car.Body.linearVelocity * (.7f + i * .25f) + new Vector3(off.x, 0, off.y), 5.5f, 80 * v.mods.damage, v)); }
        }
        void Mine_()
        {
            var t = v.target; if (mineT > 0 || v.mines <= 0 || !t || !t.Alive) return; var l = transform.InverseTransformPoint(t.transform.position); if (l.z < -5 && l.z > -34 && Mathf.Abs(l.x) < 10 && v.car.ForwardSpeed > 5) { v.DropMine(); mineT = 2.4f; }
        }

        /// <summary>How much of a hit gets through: less when the target is under a dome and whoever fired is not.</summary>
        public static float Guard(Vehicle hurt, Vehicle by)
        {
            if (All.Count == 0 || by == null || by == hurt || hurt.boss) return 1; foreach (var c in All)
            {
                if (c.role != Role.Aegis || !c.v || !c.v.Alive || c.v.team != hurt.team) continue; if ((hurt.Center - c.v.Center).sqrMagnitude > Dome * Dome || (by.Center - c.v.Center).sqrMagnitude < Dome * Dome) continue;
                if (c.ring <= 0) { c.ring = .25f; FX.Ring(hurt.Center, 6, new Color(.3f, .65f, 1, .7f), .3f); } return .4f;
            } return 1;
        }

        /// <summary>A thief's ram landed on this machine's own player.</summary>
        public static void Rob(Vehicle me, Vehicle thief)
        {
            var run = GameManager.I.run; if (run == null || GameManager.I.match || thief.loot >= Greed) return; int n = Mathf.Min(Mathf.Min(run.scrap, 12 + run.act * 6 + Random.Range(0, 6)), Greed - thief.loot); if (n <= 0) return; run.scrap -= n; thief.loot += n; HUD.Toast("THIEF TOOK " + n + " SCRAP. WRECK IT TO GET IT BACK", Kit.Red); AudioMan.UI("lose", .4f); FX.Sparks(me.Center, Vector3.up, 14, 9);
        }
        /// <summary>Its ram landed: a thief runs with the loot, a stalker drops back.</summary>
        public void Landed() { if (role == Role.Thief) until = Time.time + 14; else if (role == Role.Stalker && dash) until = Mathf.Min(until, Time.time + .4f); }

        // ---- how they drive
        Vector3 Away(Vector3 from)
        {
            runT -= .4f; if (runT > 0 && (run - transform.position).sqrMagnitude > 14 * 14) return run; runT = 6; float best = -1e9f; var me = transform.position; var off = (me - from).normalized; for (int i = 0; i < 16; i++) { var q = G.arena.nav.Random(); var to = q - me; float d = to.magnitude; if (d < 25) continue; float s = Mathf.Min(90, (q - from).magnitude) + 45 * Vector3.Dot(to / d, off); if (s > best) { best = s; run = q; } } return run;
        }
        /// <summary>Where to go, called a few times a second. False: just fight like any other car.</summary>
        public bool Goal(Vehicle foe, ref Vector3 goal)
        {
            if (!foe) return false; var p = transform.position; var f = foe.transform.position; float d = (f - p).magnitude; switch (role)
            {
                case Role.Hauler: goal = Away(f); return true;
                case Role.Thief: if (Time.time < until) { goal = Away(f); return true; } goal = f + foe.car.Body.linearVelocity * Mathf.Min(.8f, d / 40); return true;
                case Role.Sapper: if (v.mines <= 0) return false; { var vel = foe.car.Body.linearVelocity; vel.y = 0; goal = f + (vel.magnitude > 5 ? vel.normalized : foe.transform.forward) * 24; goal = G.arena.nav.Nearest(goal); return true; }
                case Role.Spotter: if (d > 26) return false; goal = Away(f); return true;
                case Role.Fixer:
                    {
                        if (d < 17) { goal = Away(f); return true; } Vehicle pal = null; float low = 9; foreach (var o in G.vehicles) if (Friend(v, o) && o.role != Role.Fixer) { float s = o.health / o.maxHealth + (o.Center - p).magnitude / 90; if (s < low) { low = s; pal = o; } } if (!pal) { if (d > 45) return false; goal = Away(f); return true; }
                        var o2 = pal.transform.position; var dir = o2 - f; dir.y = 0; goal = G.arena.nav.Nearest(o2 + (dir.sqrMagnitude > 1 ? dir.normalized : Vector3.zero) * 11); return true;
                    }
                case Role.Aegis: { Vehicle pal = null; float near = 1e9f; foreach (var o in G.vehicles) if (Friend(v, o)) { float s = (o.transform.position - f).sqrMagnitude; if (s < near) { near = s; pal = o; } } if (!pal) return false; goal = pal.transform.position; return true; }
                case Role.Stalker:
                    {
                        var lead = f + foe.car.Body.linearVelocity * Mathf.Min(.9f, d / 45); if (dash) { goal = lead; return true; } var back = -foe.transform.forward; back.y = 0; back.Normalize(); goal = G.arena.nav.Nearest(f + back * 40);
                        if (cool <= 0 && d < 62 && d > 14 && Vector3.Dot(back, (p - f) / d) > .4f && !Physics.Linecast(v.Center + Vector3.up, foe.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) { dash = true; until = Time.time + 4.5f; v.car.turbo = 100; goal = lead; AudioMan.Play("horn", v.Center, .8f, 1.35f, 110); } return true;
                    }
            } return false;
        }
        public bool Turbo(bool was, float angle) { return dash ? angle < 30 && v.car.turbo > 1 : role == Role.Thief && Time.time < until ? angle < 14 && v.car.turbo > 4 : role != Role.Hauler && role != Role.Fixer && was; }
    }
}
