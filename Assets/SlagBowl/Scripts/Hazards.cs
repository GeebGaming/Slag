using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    public static class Hazards
    {
        public const string Ball = "Wrecking ball", Gas = "Fire vent", Shell = "Artillery shell";
        public static bool Is(string src) { return src == Ball || src == Gas || src == Shell; }
        /// <summary>Direction out of danger for an AI driver, or zero when the ground ahead is safe.</summary>
        public static Vector3 Avoid(Vector3 p, Vector3 vel)
        {
            var b = WreckingBall.I; if (b && b.Danger) { var r = p + vel * .35f - b.Spot; r.y = 0; float a = Vector3.Dot(r, b.Lane); var s = r - b.Lane * a; if (Mathf.Abs(a) < WreckingBall.Half + 7 && s.magnitude < 7) return s.sqrMagnitude < .04f ? Vector3.Cross(Vector3.up, b.Lane) : s.normalized; }
            foreach (var v in Vent.All) { if (!v.Hot) continue; var r = p + vel * .5f - v.transform.position; r.y = 0; if (r.sqrMagnitude < 36) return Quaternion.Euler(0, 40, 0) * (p - v.transform.position).normalized; } return Vector3.zero;
        }
    }

    /// <summary>A tower crane that picks a random car in reach, marks a lane on the ground, then swings a huge ball through it.</summary>
    public partial class WreckingBall : MonoBehaviour
    {
        public static WreckingBall I; public const float Half = 23, R = 2.8f; public static int Hits; enum S { Rest, Hunt, Warn, Swing, Recover }
        S state; float t, wait = 6, H, reach, yaw, trolley = 18, length, side, floor; int pass; bool whoosh; Vector3 sway, lastPivot, prev; Vehicle prey; Transform boom, cart, cable, ball; GameObject mark; AudioSource creak; readonly Dictionary<Vehicle, float> struck = new Dictionary<Vehicle, float>(); static Mesh sphere;
        public Vector3 Lane { get; private set; } public Vector3 Spot { get; private set; } public bool Danger { get { return state == S.Warn || state == S.Swing; } } public Vector3 BallAt { get { return ball.position; } } public bool Hunting { get { return state != S.Rest && state != S.Recover; } }
        Vector3 Pivot { get { return transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * trolley + Vector3.up * H; } }

        public static WreckingBall Create(Transform arena, Vector3 at, float height, float reach, float yaw)
        {
            var w = new GameObject("Wrecking crane").AddComponent<WreckingBall>(); I = w; w.transform.SetParent(arena, false); w.transform.localPosition = at; w.H = height; w.reach = reach; w.yaw = yaw; w.length = height - 14; var go = w.transform; var box = Geo.Box(Vector3.one); int amber = District.Amber, steel = District.Steel;
            Transform Bit(Transform p, Vector3 c, Vector3 s, int rgb, float glow = 0) { var b = Geo.Obj("Part", box, Assets.Flat(rgb, glow), p, c, Quaternion.identity).transform; b.localScale = s; return b; }
            w.boom = new GameObject("Boom").transform; w.boom.SetParent(go, false); w.boom.localPosition = Vector3.up * height; float len = reach + 4;
            Bit(w.boom, new Vector3(0, .6f, 0), new Vector3(3.2f, 2.8f, 3.6f), amber); Bit(w.boom, new Vector3(0, .9f, 1.86f), new Vector3(2.4f, 1.2f, .1f), District.Glass); Bit(w.boom, new Vector3(0, 5, 0), new Vector3(.7f, 7, .7f), amber);
            for (int s = -1; s <= 1; s += 2) Bit(w.boom, new Vector3(s * .8f, 1.6f, len / 2), new Vector3(.28f, .28f, len), amber); Bit(w.boom, new Vector3(0, 3, len / 2), new Vector3(.3f, .3f, len), amber); for (float z = 3; z < len; z += 4) { Bit(w.boom, new Vector3(0, 1.6f, z), new Vector3(1.8f, .18f, .18f), amber); Bit(w.boom, new Vector3(0, 2.3f, z), new Vector3(.16f, 1.5f, .16f), amber); }
            Bit(w.boom, new Vector3(0, 1.6f, -9), new Vector3(1.8f, .4f, 14), amber); Bit(w.boom, new Vector3(0, .6f, -14), new Vector3(3.4f, 3, 4), 0x7F858C); Bit(w.boom, new Vector3(0, 3.6f, len - .5f), new Vector3(.6f, .6f, .6f), 0xFF3B24, 4); Bit(w.boom, new Vector3(0, 8.8f, 0), new Vector3(.6f, .6f, .6f), 0xFF3B24, 4);
            w.cart = Bit(w.boom, new Vector3(0, .8f, 18), new Vector3(2.2f, .9f, 2.4f), steel); w.cable = Geo.Obj("Cable", Geo.Cylinder(.14f, 1, 8), Assets.Flat(0x1B222B), go, Vector3.zero, Quaternion.identity).transform;
            if (!sphere) sphere = Ball(); w.ball = Geo.Obj("Ball", sphere, Assets.Flat(0x39444F, 0, .5f), go, Vector3.zero, Quaternion.identity).transform; Geo.Obj("Belt", Geo.Cylinder(R * 1.015f, .7f, 14), Assets.Flat(amber), w.ball, Vector3.zero, Quaternion.identity); Geo.Obj("Collar", Geo.Cylinder(.9f, 1, 10, .5f), Assets.Flat(steel), w.ball, Vector3.up * R, Quaternion.identity);
            w.lastPivot = w.Pivot; w.Place(); w.prev = w.ball.position; return w;
        }
        static Mesh Ball()
        {   // faceted to match the rest of the world
            var v = new List<Vector3>(); var tr = new List<int>(); int A = Scene3D.On ? 36 : 12, B = Scene3D.On ? 24 : 8; Vector3 P(int a, int b) { float u = a * 6.2832f / A, w = b * Mathf.PI / B; return new Vector3(Mathf.Sin(w) * Mathf.Cos(u), Mathf.Cos(w), Mathf.Sin(w) * Mathf.Sin(u)) * R; } void Tri(Vector3 x, Vector3 y, Vector3 z) { if ((x - y).sqrMagnitude < 1e-5f || (y - z).sqrMagnitude < 1e-5f || (x - z).sqrMagnitude < 1e-5f) return; if (Vector3.Dot(Vector3.Cross(y - x, z - x), x + y + z) < 0) { var k = y; y = z; z = k; } for (int i = 0; i < 3; i++) tr.Add(v.Count + i); v.Add(x); v.Add(y); v.Add(z); }
            for (int a = 0; a < A; a++) for (int b = 0; b < B; b++) { Tri(P(a, b), P(a + 1, b), P(a + 1, b + 1)); Tri(P(a, b), P(a + 1, b + 1), P(a, b + 1)); } var m = new Mesh { name = "Wrecking ball" }; m.SetVertices(v); m.SetTriangles(tr, 0); if (Scene3D.On) { var n = new List<Vector3>(); foreach (var p in v) n.Add(p.normalized); m.SetNormals(n); } else m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Ball, cable and boom from the current angles. The ball always hangs at the end of its cable.</summary>
        void Place()
        {
            boom.localRotation = Quaternion.Euler(0, yaw, 0); cart.localPosition = new Vector3(0, .8f, trolley); var p = Pivot; var off = Lane * side + sway; off.y = 0; off = Vector3.ClampMagnitude(off, length * .9f); var at = p + off - Vector3.up * Mathf.Sqrt(length * length - off.sqrMagnitude); ball.position = at; var d = p - at; ball.rotation = Quaternion.FromToRotation(Vector3.up, d); cable.position = (p + at) / 2; cable.rotation = ball.rotation; cable.localScale = new Vector3(1, d.magnitude, 1);
        }
        /// <summary>For previews: freeze mid-swing over a spot.</summary>
        public void Pose(Vector3 spot, Vector3 lane, float s) { Aim(spot, 1e6f); Lane = lane; side = s; Spot = spot; length = H - R - .35f; sway = Vector3.zero; state = S.Swing; Mark(); Place(); }

        bool Aim(Vector3 spot, float dt)
        {
            var d = spot - transform.position; d.y = 0; float want = Mathf.Clamp(d.magnitude, 9, reach), dir = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; yaw = Mathf.MoveTowardsAngle(yaw, dir, 58 * dt); trolley = Mathf.MoveTowards(trolley, want, 26 * dt); var p = Pivot - spot; p.y = 0; return p.magnitude < 5;
        }
        Vehicle Choose()
        {
            var l = new List<Vehicle>(); foreach (var v in GameManager.I.vehicles) { if (!v || !v.Alive) continue; var d = v.transform.position - transform.position; d.y = 0; if (d.magnitude < reach + 6 && d.magnitude > 6) { l.Add(v); if (v.isPlayer) l.Add(v); } } return l.Count == 0 ? null : l[Random.Range(0, l.Count)];
        }
        public bool LaneClear(Vector3 spot, Vector3 d)
        {
            foreach (var h in Physics.SphereCastAll(spot - d * Half + Vector3.up * (R + 1), R - .3f, d, Half * 2, Layers.World, QueryTriggerInteraction.Ignore)) if (!h.collider.GetComponentInParent<Destructible>()) return false;
            for (int s = -1; s <= 1; s++) if (!Physics.Raycast(spot + d * s * Half * .7f + Vector3.up * 30, Vector3.down, out var g, 60, Layers.World, QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - spot.y) > 1) return false; return true;
        }
        public bool FindLane(Vector3 spot, Vector3 along, out Vector3 lane)
        {
            along.y = 0; if (along.sqrMagnitude < 1) along = Random.insideUnitSphere; along.y = 0; along.Normalize(); float o = Random.Range(-25f, 25f); foreach (float a in new[] { 0f, 45, -45, 90, 20, -20, 70, -70 }) { lane = Quaternion.Euler(0, a + o, 0) * along; if (LaneClear(spot, lane)) return true; } lane = along; return false;
        }
        void Mark()
        {
            if (mark) Kill(mark); mark = Geo.Obj("Lane", Geo.Box(new Vector3(R * 2, .05f, Half * 2 + R)), Assets.Beam(new Color(1, .13f, .05f)), null, Spot + Vector3.up * .14f, Quaternion.LookRotation(Lane)); mark.transform.SetParent(transform, true);
        }
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        void Go(S s) { state = s; t = 0; }

        void Update() { Step(Time.deltaTime); }
        public void Step(float dt)
        {
            if (dt <= 0) return; var G = GameManager.I; var T = GameTuning.I; t += dt; if (!creak) creak = AudioMan.Loop(ball.gameObject, "crane", 90); bool fight = G && G.Fighting; float up = H - 14;
            switch (state)
            {
                case S.Rest: if (Net.Follows) { NetRest(dt); break; } yaw += Mathf.Sin(Time.time * .21f) * 5 * dt; length = Mathf.MoveTowards(length, up, 8 * dt); side = Mathf.MoveTowards(side, 0, 8 * dt); if (!fight) break; if (order.HasValue) { Go(S.Hunt); break; } if (Net.CraneTaken) break; wait -= dt; if (wait <= 0) { prey = Choose(); if (prey) Go(S.Hunt); else wait = 1.5f; } break;
                case S.Hunt:
                    if (!fight || !order.HasValue && (!prey || !prey.Alive) || t > 6) { wait = 1; order = null; Go(S.Rest); break; } var along = order.HasValue ? orderAlong : prey.car.Body.linearVelocity; var aim = order ?? prey.transform.position + Vector3.ClampMagnitude(prey.car.Body.linearVelocity * 1.7f, 34); bool on = Aim(aim, dt); length = Mathf.MoveTowards(length, H - 11, 8 * dt); if (!on || t < .6f) break;
                    var under = Pivot; if (!Physics.Raycast(new Vector3(under.x, H - 2, under.z), Vector3.down, out var g, H + 10, Layers.World, QueryTriggerInteraction.Ignore) || !FindLane(g.point, along, out var lane)) { if (t > (order.HasValue ? 4 : 2.2f)) { wait = 1; order = null; Go(S.Rest); } break; }
                    Spot = g.point; floor = g.point.y; Lane = lane; side = 0; order = null; Go(S.Warn); Mark(); Net.BallWarn(Spot, Lane, floor); AudioMan.Play("horn", Spot, 1, 1, 150); if (G.player && (G.player.transform.position - Spot).magnitude < 34) HUD.Toast("WRECKING BALL", Kit.Red); break;
                case S.Warn:
                    float k = Mathf.SmoothStep(0, 1, t / T.ballWarning); side = -Half * k; length = Mathf.Lerp(H - 11, H - floor - R - .35f, k); mark.SetActive(Mathf.Repeat(t, .24f) < .17f); if (t >= T.ballWarning) { mark.SetActive(true); pass = 0; whoosh = false; struck.Clear(); Go(S.Swing); } break;
                case S.Swing:
                    const float Time1 = 1.65f; float q = Mathf.Min(1, t / Time1); side = -Half * Mathf.Cos(q * Mathf.PI) * (pass % 2 == 0 ? 1 : -1); if (!whoosh && q > .2f) { whoosh = true; AudioMan.Play("whoosh", ball.position, 1, 1, 130); } Strike(dt);
                    if (q >= 1) { pass++; t = 0; whoosh = false; if (pass >= 2 || !fight) { Kill(mark); Go(S.Recover); } } break;
                case S.Recover: side = -Half * Mathf.Cos(t * 1.9f) * Mathf.Exp(-t * .9f); length = Mathf.MoveTowards(length, up, 7 * dt); if (t > 3.2f) { wait = T.ballEvery * Random.Range(.7f, 1.3f); Go(S.Rest); } break;
            }
            var pv = Pivot; var mv = pv - lastPivot; mv.y = 0; lastPivot = pv; sway = (sway - mv) * Mathf.Exp(-dt * 1.8f); if (Danger) sway *= Mathf.Exp(-dt * 6); sway = Vector3.ClampMagnitude(sway, 7); prev = ball.position; Place(); creak.volume = Mathf.MoveTowards(creak.volume, state == S.Hunt ? .5f : 0, dt); creak.pitch = AudioMan.Warp;
        }

        void Strike(float dt)
        {
            Vector3 a = prev, b = ball.position; var G = GameManager.I; if (G == null) return; var dir = b - a; dir.y = 0; if (dir.sqrMagnitude < 1e-6f) return; dir.Normalize(); float speed = (b - a).magnitude / dt; if (speed < 7) return;
            foreach (var v in G.vehicles.ToArray())
            {
                if (!v || !v.Alive || struck.TryGetValue(v, out var last) && Time.time - last < 1.2f) continue; var c = v.Center; float u = Mathf.Clamp01(Vector3.Dot(c - a, b - a) / Mathf.Max(1e-5f, (b - a).sqrMagnitude)); var at = Vector3.Lerp(a, b, u); if ((c - at).magnitude > R + 1.7f) continue; struck[v] = Time.time; Hit(v, at, dir, speed);
            }
            foreach (var h in Physics.OverlapSphere(b, R, Layers.World, QueryTriggerInteraction.Ignore)) { var d = h.GetComponentInParent<Destructible>(); if (d && !d.depot) d.Hit(99, null); } Prop.Blast(b, R + 1.2f, speed * .4f);
        }
        void Hit(Vehicle v, Vector3 at, Vector3 dir, float speed)
        {
            var T = GameTuning.I; float share = v.isPlayer || v.human ? T.ballPlayer : v.boss ? .06f : T.ballRival; var who = v.Credit; float m = Mathf.Clamp(1700 / v.def.mass, .6f, 1.2f); v.car.Body.AddForce((dir * Mathf.Min(24, speed * .6f) + Vector3.up * 8) * m, ForceMode.VelocityChange); v.car.Tumble(1.5f, (Vector3.Cross(Vector3.up, dir) * 5 + Random.onUnitSphere * 2) * m);
            var p = Vector3.Lerp(v.Center, at, .4f); FX.Sparks(p, dir + Vector3.up, 34, 20); FX.Dust(v.transform.position, 12, 2); FX.Ring(v.transform.position, 12, new Color(1, .7f, .3f, .8f), .35f); Hits++; AudioMan.Play("clang", p, 1, Random.Range(.9f, 1.05f), 160); ChaseCamera.Shake(p, v.isPlayer ? 1.3f : .7f);
            v.Damage(v.maxHealth * share, who, p, Hazards.Ball); if (v.Alive) v.BlowNearest(p, null);
        }
        void OnDestroy() { if (I == this) I = null; if (mark) Kill(mark); }
    }

    /// <summary>A gas vent in the floor. It hisses and glows, then erupts.</summary>
    public partial class Vent : MonoBehaviour
    {
        public static readonly List<Vent> All = new List<Vent>(); float t, wait, tick; int state, turns; GameObject glow; Light lamp; public bool Hot { get { return state > 0; } } const float Reach = 3.4f;
        public static Vent Create(Transform arena, Vector3 p)
        {
            var v = new GameObject("Fire vent").AddComponent<Vent>(); v.transform.SetParent(arena, false); v.transform.position = p; v.wait = Random.Range(3f, 9f); var tr = v.transform; Geo.Obj("Rim", Geo.Cylinder(2.7f, .1f, 20), Assets.Flat(District.Amber), tr, Vector3.up * .05f, Quaternion.identity); Geo.Obj("Pit", Geo.Cylinder(2.35f, .12f, 20), Assets.Flat(0x14181E), tr, Vector3.up * .055f, Quaternion.identity);
            v.glow = Geo.Obj("Heat", Geo.Cylinder(2.3f, .02f, 20), Assets.Flat(0xFF5A1E, 3), tr, Vector3.up * .125f, Quaternion.identity); v.glow.SetActive(false); var bar = Geo.Box(Vector3.one); for (int i = -3; i <= 3; i++) Geo.Obj("Bar", bar, Assets.Flat(0x4A5866), tr, new Vector3(i * .62f, .15f, 0), Quaternion.identity).transform.localScale = new Vector3(.2f, .08f, 2 * Mathf.Sqrt(5.4f - i * i * .38f));
            v.lamp = new GameObject("Light").AddComponent<Light>(); v.lamp.transform.SetParent(tr, false); v.lamp.transform.localPosition = Vector3.up * 2.5f; v.lamp.type = LightType.Point; v.lamp.color = new Color(1, .5f, .2f); v.lamp.range = 22; v.lamp.intensity = 0; v.lamp.shadows = LightShadows.None; return v;
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Update() { Step(Time.deltaTime); }
        public void Step(float dt)
        {
            var G = GameManager.I; if (!G || !G.Fighting) { if (state > 0) { state = 0; t = 0; glow.SetActive(false); lamp.intensity = 0; } return; } t += dt; var T = GameTuning.I; var p = transform.position;
            if (state == 0) { if (t > wait) { state = 1; t = 0; AudioMan.Play("vent", p, .8f, 1, 70); } return; }
            if (state == 1)
            {
                glow.SetActive(Mathf.Repeat(t, .2f) < .13f); lamp.intensity = 60 * t; if (Random.value < dt * 18) FX.Smoke(p + Random.insideUnitSphere, 1, .6f, .35f, Vector3.up * 4, .6f);
                if (t > 1.25f) { state = 2; t = tick = 0; glow.SetActive(true); AudioMan.Play("rocket", p, 1, .6f, 100); FX.Explosion(p + Vector3.up, 3.5f, null); } return;
            }
            lamp.intensity = 420 + Random.value * 160; for (int i = 0; i < 2; i++) if (Random.value < dt * 50) FX.Flame(p + new Vector3(Random.Range(-1.6f, 1.6f), .4f, Random.Range(-1.6f, 1.6f)), Random.Range(1.6f, 2.8f), Vector3.up * Random.Range(11f, 19f), .5f); tick -= dt;
            if (tick <= 0) { tick = .25f; foreach (var v in G.vehicles.ToArray()) { if (!v || !v.Alive) continue; var d = v.transform.position - p; if (Mathf.Abs(d.y) > 7) continue; d.y = 0; if (d.magnitude > Reach) continue; v.car.Body.AddForce(Vector3.up * 3.2f, ForceMode.VelocityChange); var by = v.Credit; v.Damage(v.maxHealth * (v.isPlayer || v.human ? T.ventPlayer : v.boss ? .004f : T.ventRival), by, p, Hazards.Gas); v.Ignite(by, 1.6f); } }
            if (t > 1.9f) { state = 0; t = 0; wait = Net.On ? Net.Steady(p, ++turns) : Random.Range(5f, 11f); glow.SetActive(false); lamp.intensity = 0; }
        }
    }

    public partial class Arena
    {
        /// <summary>Stands the crane on clear ground near the middle, tall enough to swing over every roof it can reach.</summary>
        void PlaceCrane()
        {
            Physics.SyncTransforms(); bool ok = false; Vector3 best = Vector3.zero; float bd = 1e9f;
            for (int i = 0; i < 160; i++)
            {
                float a = (float)rnd.NextDouble() * 6.2832f, d = 8 + (float)rnd.NextDouble() * half * .45f; var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); if (d > bd || OnTrack(p.x, p.z, 5)) continue; if (playerStart != Vector3.zero && (p - playerStart).magnitude < 20 || playerStart == Vector3.zero && (p - stage).magnitude < 18) continue; bool clash = false; foreach (var (_, _, q) in picks) if ((q - p).magnitude < 8) clash = true;
                if (clash || Physics.CheckBox(p + Vector3.up * 3.4f, new Vector3(5.5f, 3, 5.5f), Quaternion.identity, Layers.World, QueryTriggerInteraction.Ignore)) continue; ok = true; best = p; bd = d;
            }
            if (!ok) return; float reach = Mathf.Min(98, half * .62f), top = 0; for (int x = -12; x <= 12; x++) for (int z = -12; z <= 12; z++) { var o = best + new Vector3(x, 0, z) / 12 * (reach + 6); if ((o - best).magnitude < reach + 6 && Physics.Raycast(o + Vector3.up * 120, Vector3.down, out var h, 121, Layers.World, QueryTriggerInteraction.Ignore)) top = Mathf.Max(top, h.point.y); }
            float H = Mathf.Clamp(top + 7, 34, 68); var post = new GameObject("Crane mast"); post.transform.SetParent(transform, false); post.transform.localPosition = best + Vector3.up * H / 2; post.AddComponent<BoxCollider>().size = new Vector3(3.4f, H, 3.4f); B(best.x, 0, best.z, 5.4f, 1.3f, 5.4f, concrete);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) art.Piece(best + new Vector3(sx * 1.4f, H / 2, sz * 1.4f), new Vector3(.42f, H, .42f), Quaternion.identity, District.Amber);
            int n = 0; for (float y = 2.6f; y < H; y += 2.9f, n++) for (int s = -1; s <= 1; s += 2) { art.Piece(best + new Vector3(0, y, s * 1.4f), new Vector3(2.8f, .22f, .22f), Quaternion.identity, District.Amber, 1); art.Piece(best + new Vector3(s * 1.4f, y, 0), new Vector3(.22f, .22f, 2.8f), Quaternion.identity, District.Amber, 1); float tilt = n % 2 == 0 ? 46 : -46; art.Piece(best + new Vector3(0, y + 1.45f, s * 1.4f), new Vector3(.18f, 4, .18f), Quaternion.Euler(0, 0, tilt), District.Amber, 1); art.Piece(best + new Vector3(s * 1.4f, y + 1.45f, 0), new Vector3(.18f, 4, .18f), Quaternion.Euler(tilt, 0, 0), District.Amber, 1); }
            art.plan.Add((new Vector2(best.x, best.z), new Vector2(6, 6), 45)); crane = WreckingBall.Create(transform, best, H, reach, rnd.Next(360));
        }
        public WreckingBall crane;

        /// <summary>Tire pickups and fire vents go wherever the finished floor has room.</summary>
        public void SpawnExtras()
        {
            var taken = new List<Vector3> { playerStart }; foreach (var (_, _, p) in picks) taken.Add(p); if (crane) taken.Add(crane.transform.position);
            Vector3 Free(float gap) { Vector3 b = nav.Random(); float bm = -1; for (int i = 0; i < 90; i++) { var q = nav.Random(); if (q.y > 1 || OnTrack(q.x, q.z, 5)) continue; float m = 1e9f; foreach (var o in taken) m = Mathf.Min(m, (o - q).magnitude); if (m > gap) { b = q; break; } if (m > bm) { bm = m; b = q; } } taken.Add(b); return b; }
            float area = half * half / 12100; for (int i = 0; i < Mathf.RoundToInt(2 * Mathf.Max(1, area * .8f)); i++) Pickup.Create(PickupKind.Tire, 0, Free(26)).transform.SetParent(transform, true);
            if (id == 4) { foreach (var s in stones) RuneStone.Create(transform, s, Mathf.Atan2(s.x, s.z) * Mathf.Rad2Deg, false); } else for (int i = 0; i < Mathf.Max(zoneVents.Count, Mathf.RoundToInt(GameTuning.I.vents * area)); i++) { var p = i < zoneVents.Count ? zoneVents[i] : Free(18); if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 8, Layers.World, QueryTriggerInteraction.Ignore)) p = h.point; Vent.Create(transform, p); }
            SpawnProps(Free);
        }
    }
}
