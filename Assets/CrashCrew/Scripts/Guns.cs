using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>Lifetime records and the guns they unlock. Nothing here resets when a run ends.</summary>
    public static class Career
    {
        public class Milestone { public WeaponId gun; public string stat, text; public int goal; public int Have { get { return Mathf.Min(goal, Get(stat)); } } public bool Done { get { return Get(stat) >= goal; } } }
        public static readonly Milestone[] All =
        {
            new Milestone { gun = WeaponId.Flamer, stat = "runs", goal = 3, text = "Finish 3 runs, win or lose" },
            new Milestone { gun = WeaponId.Ripsaw, stat = "wrecks", goal = 50, text = "Wreck 50 rivals" },
            new Milestone { gun = WeaponId.Tesla, stat = "bosses", goal = 1, text = "Beat a boss" },
            new Milestone { gun = WeaponId.Railgun, stat = "clean", goal = 10, text = "Land 10 clean kills" },
            new Milestone { gun = WeaponId.Singularity, stat = "bosses", goal = 5, text = "Beat 5 bosses" },
        };
        /// <summary>Unlocked since the last results screen.</summary>
        public static readonly List<WeaponId> Fresh = new List<WeaponId>();
        static void Seed()
        {   // credit what earlier versions of the game already recorded
            if (PlayerPrefs.GetInt("career", 0) == 1) return; PlayerPrefs.SetInt("career", 1); int best = PlayerPrefs.GetInt("best", 0); PlayerPrefs.SetInt("c_bosses", best / RunState.Rows); PlayerPrefs.SetInt("c_runs", best > 0 ? 1 : 0);
        }
        static void Seed2()
        {   // the counts added with Loot: credit wins, the Green Vale and all chrome ever earned from an older save
            if (PlayerPrefs.GetInt("career2", 0) == 1) return; PlayerPrefs.SetInt("career2", 1); int heat = PlayerPrefs.GetInt("maxheat", 0), earned = PlayerPrefs.GetInt("chrome", 0); var v = GameTuning.I.vehicles; for (int i = 0; i < v.Length; i++) if (PlayerPrefs.GetInt("car" + i, 0) == 1) earned += v[i].unlockCost;
            PlayerPrefs.SetInt("c_wins", heat); PlayerPrefs.SetInt("c_heat", heat); PlayerPrefs.SetInt("c_vale", PlayerPrefs.GetInt("vale", 0)); PlayerPrefs.SetInt("c_chrome", earned);
        }
        public static int Get(string stat) { Seed(); Seed2(); return PlayerPrefs.GetInt("c_" + stat, 0); }
        public static void Add(string stat, int n = 1)
        {
            if (!Application.isPlaying || n <= 0) return; /* editor tests must not count */ int was = Get(stat); PlayerPrefs.SetInt("c_" + stat, was + n); foreach (var m in All) if (m.stat == stat && was < m.goal && was + n >= m.goal) { Fresh.Add(m.gun); PlayerPrefs.Save(); HUD.Toast("NEW GUN UNLOCKED: " + GameTuning.I.weapons[(int)m.gun].name, Kit.Gold); AudioMan.UI("win", .7f); }
            Loot.Reached(stat, was, was + n);
        }
        /// <summary>For counts that are a level reached, not a tally: lifts it to v, never lowers it.</summary>
        public static void Raise(string stat, int v) { Add(stat, v - Get(stat)); }
        public static bool Unlocked(int w) { if (w < GameTuning.Base) return true; foreach (var m in All) if ((int)m.gun == w) return m.Done; return w < GameTuning.Guns; } // guns with no milestone are open from the start
        public static List<int> Exotics() { var l = new List<int>(); for (int i = GameTuning.Base; i < GameTuning.Guns; i++) if (Unlocked(i)) l.Add(i); return l; }
        /// <summary>The gun a car starts with. The garage lets you swap in anything you have unlocked.</summary>
        public static int Starter(int car) { int sig = (int)GameTuning.I.vehicles[car].weapon, g = PlayerPrefs.GetInt("gun" + car, sig); return g >= GameTuning.Base && g < GameTuning.Guns && Unlocked(g) ? g : sig; }
        public static void NextStarter(int car) { var l = new List<int> { (int)GameTuning.I.vehicles[car].weapon }; l.AddRange(Exotics()); int i = l.IndexOf(Starter(car)); PlayerPrefs.SetInt("gun" + car, l[(i + 1) % l.Count]); }
    }

    /// <summary>A glowing line that fades: lightning, rail shots.</summary>
    public class Streak : MonoBehaviour
    {
        LineRenderer l; float t, life, width; Color c;
        public static void Draw(IList<Vector3> pts, Color c, float width, float life, float gain = 8)
        {
            if (pts.Count > 1) Highlights.Note(Highlights.Fk.Streak, pts[0], Vector3.zero, c, width, life, gain, pts: pts); if (!Application.isPlaying) return; var s = new GameObject("Streak").AddComponent<Streak>(); var l = s.l = s.gameObject.AddComponent<LineRenderer>(); l.sharedMaterial = Assets.Fx("fx_scorch_line", true, gain); l.positionCount = pts.Count; int f = 0; if (ChaseCamera.I) while (f < pts.Count - 1 && Vector3.Distance(pts[f], ChaseCamera.I.transform.position) < 7) f++; Vector3 begin = f == 0 ? pts[0] : Vector3.Lerp(pts[f - 1], pts[f], 7 / Mathf.Max(7, Vector3.Distance(pts[f - 1], pts[f]))); for (int i = 0; i < pts.Count; i++) l.SetPosition(i, i < f ? begin : pts[i]); l.alignment = LineAlignment.View; l.numCapVertices = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.startColor = l.endColor = c; l.widthMultiplier = width; s.life = s.t = life; s.width = width; s.c = c;
        }
        void Update() { t -= Time.deltaTime; if (t <= 0) { Destroy(gameObject); return; } float k = t / life; l.widthMultiplier = width * (.4f + .6f * k); var q = c; q.a = k * k; l.startColor = l.endColor = q; }
        /// <summary>Forked lightning between two points.</summary>
        public static void Lightning(Vector3 a, Vector3 b, Color c, float width)
        {
            for (int s = 0; s < 3; s++) { var p = new List<Vector3>(); int n = Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / 1.6f), 4, 22); float amp = s == 0 ? .7f : 1.5f; for (int i = 0; i <= n; i++) { float u = i / (float)n; p.Add(Vector3.Lerp(a, b, u) + (i == 0 || i == n ? Vector3.zero : Random.insideUnitSphere * amp)); } Draw(p, s == 0 ? Color.Lerp(c, Color.white, .5f) : c, width * (s == 0 ? 1 : .45f), .16f + s * .05f, s == 0 ? 10 : 6); }
            FX.Flare(b, c, 420, 24); FX.Sparks(b, Vector3.up, 8, 12);
        }
    }

    public partial class Vehicle
    {
        /// <summary>The gun this car was fitted with at the start. It recharges even in a deathmatch.</summary>
        [System.NonSerialized] public int starter = -1;
        static readonly Color Volt = new Color(.45f, .78f, 1), Rail = new Color(.55f, 1, .9f);

        void FireExotic(WeaponDef w, int i, Vector3 m, Vector3 tgt, Vehicle chase)
        {
            var dir = (tgt - m).normalized; var G = GameManager.I;
            switch (queuedId)
            {
                case WeaponId.Flamer:
                    for (int k = 0; k < 2; k++) FX.Flame(m + dir * .4f, Random.Range(1.1f, 1.9f), (dir + Random.insideUnitSphere * .09f) * Random.Range(30f, 40f) + car.Body.linearVelocity, Random.Range(.45f, .62f)); if (i % 7 == 0) { AudioMan.Play(w.sfx, m, .6f, Random.Range(.9f, 1.1f), 80); FX.Flare(m + dir * 6, new Color(1, .5f, .2f), 240, 26); }
                    foreach (var o in G.vehicles.ToArray()) { if (!o || !o.Alive || o.team == team) continue; var d = o.Center - m; if (d.magnitude > w.aiMax + 5 || Vector3.Angle(dir, d) > 10 + 60 / Mathf.Max(5, d.magnitude) || Physics.Linecast(m, o.Center + Vector3.up * .4f, Layers.World, QueryTriggerInteraction.Ignore)) continue; o.Damage(w.damage * queuedMult, this, o.Center - d.normalized * 1.5f, w.name); if (o.Alive) { o.Ignite(this, 2.4f); o.burnPower = Mathf.Max(1, queuedMult); } if (isPlayer && i % 4 == 0) AudioMan.UI("hit", .2f); }
                    if (Physics.Raycast(m, dir, out var fh, w.aiMax, Layers.World, QueryTriggerInteraction.Ignore)) { var ds = fh.collider.GetComponentInParent<Destructible>(); if (ds) ds.Hit(w.damage * 3, this); } break;
                case WeaponId.Ripsaw: dir.y = 0; SawBlade.Fire(this, w, m, (dir.normalized + transform.right * (i - 1) * .06f).normalized * w.speed + Vector3.ProjectOnPlane(car.Body.linearVelocity, Vector3.up) * .3f, queuedMult); AudioMan.Play(w.sfx, m, .9f, Random.Range(.94f, 1.06f), 100); FX.Sparks(m, dir, 10, 14); break;
                case WeaponId.Tesla:
                    Vehicle first = null; float bs = 1e9f; foreach (var o in G.vehicles) { if (!o || !o.Alive || o.team == team) continue; var d = o.Center - m; float a = Vector3.Angle(dir, d); if (d.magnitude > w.aiMax || a > (manned ? 16 : 38) || Physics.Linecast(m, o.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) continue; float s = a + d.magnitude * .5f; if (s < bs) { bs = s; first = o; } } AudioMan.Play(w.sfx, m, .9f, Random.Range(.9f, 1.15f), 120); FX.Flare(m, Volt, 300, 22);
                    if (!first) { var end = Trace(m, dir, w.aiMax * .7f, 0, this, out var th) ? th.point : m + dir * w.aiMax * .6f + Random.insideUnitSphere * 2; Streak.Lightning(m, end, Volt, .5f); var dt = th.collider ? th.collider.GetComponentInParent<Destructible>() : null; if (dt) dt.Hit(w.damage, this); break; }
                    var seen = new List<Vehicle>(); var from = m; var cur = first; float dmg = w.damage * queuedMult; while (cur && seen.Count < 4) { seen.Add(cur); Streak.Lightning(from, cur.Center, Volt, .6f); from = cur.Center; cur.car.slow = Mathf.Min(.75f, cur.car.slow + .22f); cur.car.turbo = Mathf.Max(0, cur.car.turbo - 14); cur.Damage(dmg, this, cur.Center, w.name); dmg *= .72f; Vehicle next = null; float nd = 21; foreach (var o in G.vehicles) { if (!o || !o.Alive || o.team == team || seen.Contains(o)) continue; float d = Vector3.Distance(o.Center, from); if (d < nd) { nd = d; next = o; } } cur = next; } if (isPlayer) AudioMan.UI("hit", .35f); break;
                case WeaponId.Laser: FireLaser(w, m, dir); break;
                case WeaponId.NailGun: FireNails(w, m, dir); break;
                case WeaponId.TowHook: TowHook.Fire(this, w, m, dir, queuedMult); break;
                case WeaponId.Railgun:
                    var stop = m + dir * 280; var all = Physics.RaycastAll(m - dir, dir, 281, Layers.Shootable, QueryTriggerInteraction.Ignore); System.Array.Sort(all, (x, y) => x.distance.CompareTo(y.distance)); var struck = new HashSet<Vehicle> { this };
                    foreach (var h in all) { var o = h.rigidbody ? h.rigidbody.GetComponent<Vehicle>() : null; if (o) { if (!struck.Add(o) || o.team == team) continue; o.car.Body.AddForce(dir * 11 + Vector3.up * 4, ForceMode.VelocityChange); o.car.Tumble(.8f, Vector3.Cross(Vector3.up, dir) * 3.4f); FX.Sparks(h.point, -dir, 26, 22); FX.Explosion(h.point, 2.4f, null); o.Damage(w.damage * queuedMult, this, h.point, w.name); continue; } var ds2 = h.collider.GetComponentInParent<Destructible>(); if (ds2) { ds2.Hit(w.damage, this); continue; } stop = h.point; FX.Explosion(h.point, 3.2f, null); break; }
                    Streak.Draw(new[] { m, stop }, Rail, 1.1f, .5f, 10); Streak.Draw(new[] { m, stop }, Color.white, .35f, .28f, 12); var tw = new List<Vector3>(); var side = Vector3.Cross(dir, Vector3.up).normalized; var upv = Vector3.Cross(side, dir); int seg = Mathf.Clamp((int)(stop - m).magnitude, 8, 160); for (int k = 0; k <= seg; k++) { float a = k * .9f; tw.Add(Vector3.Lerp(m, stop, k / (float)seg) + (side * Mathf.Cos(a) + upv * Mathf.Sin(a)) * .55f); } Streak.Draw(tw, Rail, .22f, .75f, 7); FX.Flare(m, Rail, 900, 34); FX.Muzzle(m, dir, 4.5f); AudioMan.Play(w.sfx, m, 1, 1, 200); Prop.Shove(m, dir, (stop - m).magnitude, 22); car.Body.AddForce(-transform.forward * 5, ForceMode.VelocityChange); if (isPlayer) ChaseCamera.Kick(1); break;
                default: Vector3 flat = tgt - m; float dy = flat.y; flat.y = 0; float time = Mathf.Clamp(flat.magnitude / w.speed, .5f, 2); Orb.Fire(this, w, m, flat / time + Vector3.up * (dy / time + .5f * w.gravity * time), queuedMult); AudioMan.Play(w.sfx, m, 1, 1, 130); FX.Flare(m, new Color(.7f, .4f, 1), 400, 24); break;
            }
        }
        /// <summary>Shots a railgun holds at a level.</summary>
        public static int RailShots(int lv) { var s = GameTuning.I.railShots; return s == null || s.Length == 0 ? 2 : s[Mathf.Clamp(lv - 1, 0, s.Length - 1)]; }
        /// <summary>How far the railgun has charged, 0 to 1.</summary>
        public float RailCharge { get { return queued > 0 && queuedId == WeaponId.Railgun ? Mathf.Clamp01(1 - (queueNext - Now) / Mathf.Max(.01f, GameTuning.I.railCharge)) : 0; } }
        float coilHeat, coilFx;
        /// <summary>The coils light up from the breech to the muzzle while it charges, pull sparks in, and cool off after the shot.</summary>
        void Coils(float dt)
        {
            float k = RailCharge; bool on = queued > 0 && queuedId == WeaponId.Railgun; coilHeat = on ? k : Mathf.Max(0, coilHeat - dt * 1.4f); int n = weapon.cells.Length;
            for (int i = 0; i < n; i++) { var m = coilHeat * n > i + .02f ? GunShapes.CoilLit : GunShapes.CoilDim; if (weapon.cells[i] && weapon.cells[i].sharedMaterial != m) weapon.cells[i].sharedMaterial = m; }
            if (!on || (coilFx -= dt) > 0) return; coilFx = .05f; var c = weapon.Muzzle(0); var o = Random.onUnitSphere * (.5f + .9f * k); FX.Mote(c + o, -o * 4 + car.Body.linearVelocity, Rail, .24f); FX.Glint(c, Rail, (.3f + 1.1f * k) * (manned ? .45f : 1));
        }
        /// <summary>Extra wear on the tire nearest to a point.</summary>
        public void Shred(Vector3 point, float amount, Vehicle by) { if (!Alive) return; int w = NearestWheel(transform.InverseTransformPoint(point), true); if (w < 0) return; tires[w].wear += amount; if (tires[w].wear >= tires[w].limit) BlowTire(w, by); }
    }

    /// <summary>Hugs the ground, bounces off walls and goes straight through cars.</summary>
    public class SawBlade : MonoBehaviour
    {
        Vehicle owner; WeaponDef w; Vector3 vel; float mult, t, fx; int bounces; Transform disc; readonly Dictionary<Vehicle, float> cut = new Dictionary<Vehicle, float>();
        public static SawBlade Fire(Vehicle o, WeaponDef w, Vector3 p, Vector3 v, float mult) { var s = new GameObject("Saw blade").AddComponent<SawBlade>(); Highlights.Track(s.transform); s.owner = o; s.w = w; s.vel = v; s.mult = mult; s.bounces = w.bounces; s.transform.position = p; s.disc = GunShapes.Blade(s.transform, 1.05f); return s; }
        void FixedUpdate() { Step(Time.fixedDeltaTime); }
        public void Step(float dt)
        {
            t += dt; fx -= dt; foreach (var k in new List<Vehicle>(cut.Keys)) cut[k] -= dt; if (t > w.life) { End(); return; } var p = transform.position; float dist = vel.magnitude * dt; var dir = vel.normalized;
            if (Physics.SphereCast(p, .35f, dir, out var h, dist + .3f, Layers.World, QueryTriggerInteraction.Ignore) && h.normal.y < .6f) { var d = h.collider.GetComponentInParent<Destructible>(); if (d) d.Hit(w.damage * mult, owner); else { if (bounces-- <= 0) { End(); return; } vel = Vector3.Reflect(vel, h.normal); vel.y = 0; vel = vel.normalized * dist / dt; FX.Sparks(h.point, h.normal, 16, 16); AudioMan.Play("clang", h.point, .22f, 2.2f, 70); dir = vel.normalized; } } p += vel * dt;
            if (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var g, 12, Layers.World, QueryTriggerInteraction.Ignore)) { p.y = Mathf.MoveTowards(p.y, g.point.y + .62f, dt * 22); if (fx <= 0) { fx = .05f; FX.Sparks(new Vector3(p.x, g.point.y + .1f, p.z), Vector3.up * .5f - dir * .7f, 2, 9); } } transform.position = p; disc.Rotate(0, 1700 * dt, 0, Space.Self);
            var G = GameManager.I; if (!G) return; foreach (var v in G.vehicles.ToArray()) { if (!v || !v.Alive || v == owner || owner && v.team == owner.team || cut.TryGetValue(v, out var left) && left > 0) continue; var q = v.transform.InverseTransformPoint(p); if (Mathf.Abs(q.x) > v.rig.bounds.extents.x + .9f || Mathf.Abs(q.z) > v.rig.bounds.extents.z + .9f || Mathf.Abs(q.y) > 2.6f) continue; cut[v] = .4f; FX.Sparks(p, -dir + Vector3.up, 22, 18); AudioMan.Play("crash", p, .5f, 1.5f, 80); v.Damage(w.damage * mult, owner, p, w.name); v.Shred(p, w.damage * mult * 1.8f, owner); if (owner && owner.isPlayer) AudioMan.UI("hit", .3f); }
        }
        void End() { FX.Explosion(transform.position, 1.6f, null); if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject); }
    }

    /// <summary>Lands, becomes a black hole for two seconds, then lets go of everything at once.</summary>
    public class Orb : MonoBehaviour
    {
        Vehicle owner; WeaponDef w; Vector3 vel; float mult, t, fx; bool open; Transform core, disc; Light lamp; static readonly Collider[] near = new Collider[64]; public const float Pull = 24, Hold = 2.3f;
        public static Orb Fire(Vehicle o, WeaponDef w, Vector3 p, Vector3 v, float mult)
        {
            var s = new GameObject("Singularity").AddComponent<Orb>(); Highlights.Track(s.transform); s.owner = o; s.w = w; s.vel = v; s.mult = mult; s.transform.position = p; s.core = Geo.Obj("Core", Geo.Puff(), Guns.Void, s.transform, Vector3.zero, Quaternion.identity).transform; s.disc = new GameObject("Disc").transform; s.disc.SetParent(s.transform, false); s.disc.localRotation = Quaternion.Euler(14, 0, 8); for (int i = 0; i < 3; i++) { var r = Geo.Obj("Ring", Guns.Ring(1 + i * .34f, .16f - i * .03f), Assets.Flat(i == 0 ? 0xFFD9A0 : i == 1 ? 0xB070FF : 0x5A4CFF, 6 - i * 1.5f), s.disc, Vector3.zero, Quaternion.identity); r.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            s.lamp = s.gameObject.AddComponent<Light>(); s.lamp.type = LightType.Point; s.lamp.color = new Color(.66f, .4f, 1); s.lamp.range = 30; s.lamp.intensity = 120; s.lamp.shadows = LightShadows.None; s.transform.localScale = Vector3.one * .6f; return s;
        }
        void FixedUpdate() { Step(Time.fixedDeltaTime); }
        public void Step(float dt)
        {
            t += dt; fx -= dt; disc.Rotate(0, 420 * dt, 0, Space.Self); var G = GameManager.I;
            if (!open)
            {
                vel += Vector3.down * w.gravity * dt; var p = transform.position; bool hit = Physics.SphereCast(p, .4f, vel.normalized, out var h, vel.magnitude * dt + .2f, Layers.World, QueryTriggerInteraction.Ignore); if (!hit && G) foreach (var v in G.vehicles) if (v && v.Alive && v != owner && (v.Center - p).sqrMagnitude < 6) hit = true; transform.position = p + vel * dt; if (!hit && t < 3) return;
                open = true; t = 0; var at = transform.position; if (Physics.Raycast(at + Vector3.up * 3, Vector3.down, out var g, 20, Layers.World, QueryTriggerInteraction.Ignore)) at.y = g.point.y + 2.6f; transform.position = at; AudioMan.Play("hole", at, 1, 1, 180); return;
            }
            float k = t / Hold; transform.localScale = Vector3.one * Mathf.Lerp(.8f, 2.6f, Mathf.SmoothStep(0, 1, k * 1.6f)) * (k > .9f ? (1 - k) * 10 + .05f : 1); lamp.intensity = 400 + 900 * k; var c = transform.position; float pull = 46 * Mathf.Min(1, k * 2.5f);
            if (G) foreach (var v in G.vehicles) { if (!v || !v.Alive || v.car.Body == null) continue; var d = c - v.Center; float m = d.magnitude; if (m > Pull || m < .5f) continue; float f = pull * (1 - m / Pull) * (v == owner ? .35f : v.boss ? .4f : 1); var n = d / m; v.car.Body.AddForce((n + Vector3.Cross(Vector3.up, n) * .45f + Vector3.up * .12f) * f * dt, ForceMode.VelocityChange); if (m < 9 && v != owner) v.car.Tumble(.3f, Vector3.zero); }
            int cnt = Physics.OverlapSphereNonAlloc(c, Pull, near, 1 << Layers.Prop | 1 << Layers.Debris, QueryTriggerInteraction.Ignore); for (int i = 0; i < cnt; i++) { var b = near[i].attachedRigidbody; if (!b) continue; var d = c - b.worldCenterOfMass; b.AddForce((d.normalized * 1.3f + Vector3.up * .5f) * pull * 1.4f * dt, ForceMode.VelocityChange); }
            if (fx <= 0) { fx = .03f; var o = Random.onUnitSphere * Random.Range(6f, 16f); o.y = Mathf.Abs(o.y) * .5f; FX.Mote(c + o, -o * 2.2f, new Color(.7f, .45f, 1), .45f); }
            if (t < Hold) return; FX.Explosion(c, 11, "explosion_big"); FX.Flare(c, new Color(.7f, .45f, 1), 2600, 60); FX.Ring(c, 46, new Color(.7f, .5f, 1, .9f), .6f); Explode.Damage(c, w.radius, w.damage * mult, w.force, owner, owner, w.name); if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }
    }

    /// <summary>Shared pieces for the Singularity. The guns themselves are built in GunShapes.</summary>
    public static class Guns
    {
        static readonly Dictionary<string, Mesh> mesh = new Dictionary<string, Mesh>(); static Mesh M(string k, System.Func<Mesh> f) { if (!mesh.TryGetValue(k, out var m) || !m) mesh[k] = m = f(); return m; }
        public static Mesh Ring(float r, float w) { return M("r" + r + "/" + w, () => { const int A = 40, B = 8; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); for (int a = 0; a <= A; a++) for (int b = 0; b <= B; b++) { float u = a * 6.2832f / A, q = b * 6.2832f / B; var d = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u)); var k = d * Mathf.Cos(q) + Vector3.up * Mathf.Sin(q); v.Add(d * r + k * w * .5f); n.Add(k); } for (int a = 0; a < A; a++) for (int b = 0; b < B; b++) { int i = a * (B + 1) + b; t.AddRange(new[] { i, i + 1, i + B + 2, i, i + B + 2, i + B + 1 }); } var m = new Mesh { name = "Ring" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }); }
        static Material voidMat; public static Material Void { get { if (!voidMat) { voidMat = new Material(Assets.Lit) { name = "Void" }; voidMat.SetColor("_BaseColor", Color.black); voidMat.SetFloat("_Smoothness", 0); voidMat.SetFloat("_Grain", 0); } return voidMat; } }
    }
}
