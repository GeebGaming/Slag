using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SlagBowl
{
    /// <summary>
    /// The end-of-run highlight reel. While you fight, every car near you is written down 20 times a second (position, rotation,
    /// alive, the gun it carries and where it points, lost armor and panels, how worn the paint is) into a 7 second ring buffer,
    /// along with every explosion, every shot effect (muzzle flashes, tracers, beams, bolts, sparks, smoke) and everything a weapon
    /// puts in the world (shells, rockets, saw blades, flails, drones, harpoons, debris). When something worth seeing happens (a wreck, a multi-wreck,
    /// a boss kill, a close call, big air, your own last moment) the few seconds around it are copied out as a clip and scored; the
    /// best six of the run are kept. When the run ends the clips are replayed with rebuilt cars, guns and shots in a rebuilt copy of that
    /// fight's arena, with slow motion on the moment itself and a label. No video, so it costs well under a megabyte.
    /// </summary>
    public class Highlights : MonoBehaviour
    {
        public static Highlights I; public static bool Playing { get { return I && I.playing; } }
        public static int Count { get { return I ? I.clips.Count : 0; } }
        const float Hz = 20, Keep = 7, Before = 4.2f, After = 2.2f, Range = 140; const int MaxCars = 16, MaxClips = 6, MaxBits = 48, MaxTracked = 220;
        static readonly int WearId = Shader.PropertyToID("_Wear");

        struct Snap { public short id; public bool alive, boost; public sbyte w; public byte hp, plates, panels; public Vector3 p; public Quaternion r, aim; }
        /// <summary>One thing a weapon put in the world, at one moment: where it is, and where each of its meshes and lines is.</summary>
        struct Bit { public int id; public uint on; public Vector3 p; public Quaternion r; public Vector3[] pp, ps; public Quaternion[] pr; public Vector3[][] lines; }
        class Frame { public float t; public Snap[] cars; public Bit[] bits; }
        /// <summary>How a tracked piece looks, written down the first time it is filmed.</summary>
        class Look { public Mesh[] mesh; public Material[][] mats; public Material[] lineMat; public float[] lineW; public Color[] lineC; public bool trail, lamp, beam; public Material trailMat; public float trailTime, trailW0, trailW1, lampRange, lampPower; public Color trailC0, trailC1, lampC; }
        public enum Fk : byte { Muzzle, Tracer, Bolt, Sparks, Drift, Dust, Tire, Smoke, Flame, Ring, Glow, Flare, Mote, Streak, Glint }
        /// <summary>One effect call, played again through the same FX call.</summary>
        struct Puff { public float t, x, y, z, w; public Fk k; public bool b; public int n; public Vector3 a, v; public Color c; public Vector3[] pts; }
        class Tracked { public Transform root; public int id; public MeshRenderer[] rends; public LineRenderer[] lines; }
        class CarInfo { public VehicleDef def; public Color color; public int kit, heli, look; public bool me; }
        struct Blast { public float t, r; public Vector3 p; public string sfx; }
        struct ArenaKey { public bool gen; public int id, seed; public bool Same(ArenaKey o) { return gen == o.gen && id == o.id && (!gen || seed == o.seed); } }
        class Clip { public string label, sub; public float score, t0, moment; public int order; public ArenaKey arena; public List<Frame> frames = new List<Frame>(); public List<Blast> booms = new List<Blast>(); public Dictionary<int, CarInfo> cars = new Dictionary<int, CarInfo>(); public int focus; public List<Puff> puffs = new List<Puff>(); public Dictionary<int, Look> looks = new Dictionary<int, Look>(); }
        class Pending { public string label, sub; public float score, at; public int focus; }

        readonly List<Frame> ring = new List<Frame>(); readonly List<Blast> booms = new List<Blast>(); readonly List<Clip> clips = new List<Clip>(); readonly List<Pending> pending = new List<Pending>();
        readonly Dictionary<Vehicle, int> ids = new Dictionary<Vehicle, int>(); readonly Dictionary<int, CarInfo> infos = new Dictionary<int, CarInfo>();
        readonly List<Puff> puffs = new List<Puff>(); readonly List<Tracked> tracked = new List<Tracked>(); readonly Dictionary<int, Look> looks = new Dictionary<int, Look>();
        ArenaKey arena; bool recording, playing, skipAll, skipOne; float clock, sampleT, lastKillAt = -99; int streak, order, nextBit, bucket = -1, hot, calm; string style; Vector3 center;
        /// <summary>Set while FX plays out an explosion's own aftermath (falling embers, burning ground): the reel replays the explosion itself.</summary>
        public static bool Hush;

        public static void Create() { if (!I) { I = new GameObject("Highlights").AddComponent<Highlights>(); DontDestroyOnLoad(I.gameObject); } }

        // ---------------------------------------------------------------- recording
        /// <summary>A new run (or a quick match): forget the old reel.</summary>
        public static void Reset() { if (!I) return; I.Flush(); I.clips.Clear(); I.order = 0; I.ring.Clear(); I.booms.Clear(); I.pending.Clear(); I.puffs.Clear(); }
        /// <summary>A fight is starting in this arena.</summary>
        public static void Fight(Arena a)
        {
            if (!I || !a) return; I.Flush(); I.ring.Clear(); I.booms.Clear(); I.ids.Clear(); I.infos.Clear(); I.streak = 0; I.lastKillAt = -99; I.clock = 0; I.sampleT = 0;
            I.arena = new ArenaKey { gen = a.generated, id = a.id, seed = a.seed }; I.recording = true; I.puffs.Clear(); I.looks.Clear(); I.bucket = -1; foreach (var m in I.tracked) m.rends = null;
        }
        /// <summary>Something a weapon put in the world (or a car part flying off), to be filmed for as long as it lasts.</summary>
        public static void Track(Transform t)
        {
            if (!I || I.playing || !t || Attract.On) return; if (I.tracked.Count >= MaxTracked) { I.tracked.RemoveAll(m => !m.root); if (I.tracked.Count >= MaxTracked) return; }
            I.tracked.Add(new Tracked { root = t, id = I.nextBit++ });
        }
        /// <summary>An effect call worth seeing again. Busy moments keep every shot but thin out the sparks and smoke.</summary>
        public static void Note(Fk k, Vector3 a, Vector3 v, Color c, float x = 0, float y = 0, float z = 0, float w = 0, int n = 0, bool b = false, IList<Vector3> pts = null)
        {
            var h = I; if (!h || !h.recording || h.playing || Hush || (a - h.center).sqrMagnitude > Range * Range) return;
            int bk = (int)(h.clock * Hz); if (bk != h.bucket) { h.bucket = bk; h.hot = h.calm = 0; }
            bool quiet = k == Fk.Sparks || k == Fk.Drift || k == Fk.Dust || k == Fk.Tire || k == Fk.Smoke || k == Fk.Flame || k == Fk.Glow || k == Fk.Mote;
            if (quiet ? ++h.calm > (Perf.Low ? 6 : 14) : ++h.hot > 40) return;
            Vector3[] copy = null; if (pts != null) { copy = new Vector3[Mathf.Min(pts.Count, 24)]; for (int i = 0; i < copy.Length; i++) copy[i] = pts[i]; }
            h.puffs.Add(new Puff { t = h.clock, k = k, a = a, v = v, c = c, x = x, y = y, z = z, w = w, n = n, b = b, pts = copy });
        }
        public static void Boom(Vector3 p, float r, string sfx) { if (I && I.recording && !I.playing) I.booms.Add(new Blast { t = I.clock, p = p, r = r, sfx = sfx }); }
        /// <summary>Why a kill was special, told just before the wreck itself is reported.</summary>
        public static void Style(string why) { if (I) I.style = why; }
        public static void Kill(Vehicle v, string src)
        {
            if (!I || !I.recording) return; var G = GameManager.I; float now = I.clock; I.streak = now - I.lastKillAt < 9 ? I.streak + 1 : 1; I.lastKillAt = now; int k = I.streak;
            string label = v.boss ? "BOSS DOWN" : k == 2 ? "DOUBLE WRECK" : k == 3 ? "TRIPLE WRECK" : k >= 4 ? "PILE-UP x" + k : src == "Predator missile" ? "DIRECT HIT" : I.style ?? "WRECKED";
            float score = 10 + (k - 1) * 14 + (I.style != null ? 9 : 0) + (v.boss ? 45 : v.elite ? 10 : 0) + (src == "Predator missile" ? 8 : 0);
            string sub = (I.style != null && label != I.style ? I.style + "   ·   " : "") + v.driver.ToUpper() + "   ·   " + src.ToUpper(); I.style = null; I.Mark(label, sub, score, v);
        }
        public static void Dodge(Vehicle o) { if (I && I.recording) I.Mark("CLOSE CALL", "MISSED BY INCHES   ·   " + o.driver.ToUpper(), 9, o); }
        public static void Air(Vehicle me, float air) { if (I && I.recording && air > 1.1f) I.Mark("SKY HIGH", air.ToString("0.0") + " SECONDS OF AIR", 4 + air * 5, me); }
        public static void Wrecked(Vehicle me, Vehicle by) { if (I && I.recording) I.Mark("LAST STAND", by != null ? "TAKEN OUT BY " + by.driver.ToUpper() : "WRECKED", 6, by ? by : me); }

        void Mark(string label, string sub, float score, Vehicle focus)
        {
            int f = focus ? Id(focus) : -1;
            foreach (var p in pending) if (clock - p.at < 3) { if (score > p.score) { p.label = label; p.sub = sub; p.focus = f; } p.score = Mathf.Max(p.score, score) + Mathf.Min(p.score, score) * .5f; p.at = clock; return; }
            pending.Add(new Pending { label = label, sub = sub, score = score, at = clock, focus = f });
        }
        int Id(Vehicle v)
        {
            if (ids.TryGetValue(v, out int id)) return id; id = ids.Count; ids[v] = id; var h = v.GetComponent<Heli>(); infos[id] = new CarInfo { def = v.def, color = v.color, kit = v.kit, me = v.isPlayer, heli = h ? h.Kind : 0, look = h ? h.Pick : -1 }; return id;
        }

        void Update()
        {
            if (playing || !recording) return; var G = GameManager.I; if (!G) return;
            bool live = G.phase == GameManager.Phase.Fight || G.phase == GameManager.Phase.Cleared || G.phase == GameManager.Phase.Over && G.player;
            if (!live) { if (G.phase == GameManager.Phase.Menu || G.phase == GameManager.Phase.Map || G.phase == GameManager.Phase.Choice) { Flush(); recording = false; } return; }
            Step(Time.deltaTime);
        }
        /// <summary>Advances the recording clock (Update calls it; the editor test drives it directly).</summary>
        public void Step(float dt)
        {
            var G = GameManager.I; clock += dt; sampleT -= dt; if (sampleT <= 0) { sampleT += 1 / Hz; Sample(G); }
            for (int i = pending.Count - 1; i >= 0; i--) if (clock - pending[i].at >= After) { Cut(pending[i]); pending.RemoveAt(i); }
        }
        void Sample(GameManager G)
        {
            var me = G.player; if (!me) return; center = me.transform.position; var near = new List<Vehicle>(); foreach (var v in G.vehicles) if (v && (v == me || (v.transform.position - me.transform.position).sqrMagnitude < Range * Range)) near.Add(v);
            if (near.Count > MaxCars) { near.Sort((a, b) => (a.transform.position - me.transform.position).sqrMagnitude.CompareTo((b.transform.position - me.transform.position).sqrMagnitude)); near.RemoveRange(MaxCars, near.Count - MaxCars); }
            var f = new Frame { t = clock, cars = new Snap[near.Count] }; for (int i = 0; i < near.Count; i++)
            {
                var v = near[i]; var wr = v.Weapon; bool gun = wr != null && wr.root; float hp = v.maxHealth > 0 ? Mathf.Clamp01(v.health / v.maxHealth) : 0;
                f.cars[i] = new Snap { id = (short)Id(v), alive = v.Alive, boost = v.Alive && (v.car.Boosting || v.car.MiniBoost > 0), p = v.transform.position, r = v.transform.rotation, w = (sbyte)(gun ? (int)wr.id : -1), aim = gun ? Quaternion.Inverse(v.transform.rotation) * wr.root.rotation : Quaternion.identity, hp = (byte)Mathf.RoundToInt(hp * 255), plates = (byte)v.PlatesLost, panels = (byte)v.PanelMask };
            }
            var bits = new List<Bit>();
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                var m = tracked[i]; if (!m.root) { tracked.RemoveAt(i); continue; } if (bits.Count >= MaxBits || !m.root.gameObject.activeInHierarchy || (m.root.position - center).sqrMagnitude > Range * Range) continue;
                if (m.rends == null) Capture(m); int n = m.rends.Length; var b = new Bit { id = m.id, p = m.root.position, r = m.root.rotation, pp = new Vector3[n], pr = new Quaternion[n], ps = new Vector3[n] };
                for (int j = 0; j < n; j++) { var r = m.rends[j]; if (!r) continue; var t = r.transform; b.pp[j] = t.position; b.pr[j] = t.rotation; b.ps[j] = t.lossyScale; if (r.enabled && r.gameObject.activeInHierarchy) b.on |= 1u << j; }
                if (m.lines.Length > 0) { b.lines = new Vector3[m.lines.Length][]; for (int j = 0; j < m.lines.Length; j++) { var l = m.lines[j]; if (!l || !l.enabled) continue; var q = new Vector3[Mathf.Min(l.positionCount, 16)]; for (int u = 0; u < q.Length; u++) q[u] = l.useWorldSpace ? l.GetPosition(u) : l.transform.TransformPoint(l.GetPosition(u)); b.lines[j] = q; } }
                bits.Add(b);
            }
            f.bits = bits.ToArray();
            ring.Add(f); while (ring.Count > 0 && clock - ring[0].t > Keep) ring.RemoveAt(0); while (booms.Count > 0 && clock - booms[0].t > Keep) booms.RemoveAt(0); while (puffs.Count > 0 && clock - puffs[0].t > Keep) puffs.RemoveAt(0);
        }
        /// <summary>Writes down what a tracked piece is made of: its meshes and materials, its lines, its trail and its light.</summary>
        void Capture(Tracked m)
        {
            var rs = new List<MeshRenderer>(); foreach (var r in m.root.GetComponentsInChildren<MeshRenderer>(true)) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && rs.Count < 32) rs.Add(r); }
            m.rends = rs.ToArray(); m.lines = m.root.GetComponentsInChildren<LineRenderer>(true); int nl = m.lines.Length;
            var k = new Look { mesh = new Mesh[rs.Count], mats = new Material[rs.Count][], lineMat = new Material[nl], lineW = new float[nl], lineC = new Color[nl] };
            for (int i = 0; i < rs.Count; i++) { k.mesh[i] = rs[i].GetComponent<MeshFilter>().sharedMesh; k.mats[i] = rs[i].sharedMaterials; }
            for (int i = 0; i < nl; i++) { k.lineMat[i] = m.lines[i].sharedMaterial; k.lineW[i] = m.lines[i].widthMultiplier; k.lineC[i] = m.lines[i].startColor; }
            var tr = m.root.GetComponentInChildren<TrailRenderer>(true); if (tr) { k.trail = true; k.trailMat = tr.sharedMaterial; k.trailTime = tr.time; k.trailW0 = tr.startWidth; k.trailW1 = tr.endWidth; k.trailC0 = tr.startColor; k.trailC1 = tr.endColor; }
            var li = m.root.GetComponentInChildren<Light>(true); if (li) { k.lamp = true; k.lampC = li.color; k.lampRange = li.range; k.lampPower = li.intensity; }
            k.beam = m.root.name == "Laser beam"; looks[m.id] = k;
        }
        /// <summary>Copies the seconds around a moment out of the ring buffer, if it beats the weakest clip already kept.</summary>
        void Cut(Pending p)
        {
            if (clips.Count >= MaxClips) { float low = 1e9f; foreach (var c in clips) low = Mathf.Min(low, c.score); if (p.score <= low) return; }
            var clip = new Clip { label = p.label, sub = p.sub, score = p.score, moment = p.at, arena = arena, focus = p.focus, order = order++ };
            foreach (var f in ring) if (f.t >= p.at - Before && f.t <= p.at + After) { clip.frames.Add(f); foreach (var s in f.cars) if (!clip.cars.ContainsKey(s.id)) clip.cars[s.id] = infos[s.id]; if (f.bits != null) foreach (var b in f.bits) if (!clip.looks.ContainsKey(b.id) && looks.TryGetValue(b.id, out var lk)) clip.looks[b.id] = lk; }
            if (clip.frames.Count < 8) return; clip.t0 = clip.frames[0].t; foreach (var b in booms) if (b.t >= clip.t0 && b.t <= p.at + After) clip.booms.Add(b); foreach (var x in puffs) if (x.t >= clip.t0 && x.t <= p.at + After) clip.puffs.Add(x);
            clips.Add(clip); if (clips.Count > MaxClips) { Clip worst = clips[0]; foreach (var c in clips) if (c.score < worst.score) worst = c; clips.Remove(worst); }
        }
        /// <summary>The fight ended: cut whatever moments are still waiting for their last seconds.</summary>
        void Flush() { foreach (var p in pending) Cut(p); pending.Clear(); }

        // ---------------------------------------------------------------- playback
        Canvas ui; Text label, sub, count, rec; Image fade, band; Action after; readonly List<GameObject> actors = new List<GameObject>();

        /// <summary>Plays the reel, then calls then. With nothing to show it calls then straight away.</summary>
        public static void Reel(Action then)
        {
            if (!I) { then(); return; } I.Flush(); I.recording = false; if (I.clips.Count == 0 || I.playing) { then(); return; }
            I.after = then; I.StartCoroutine(I.Play());
        }

        IEnumerator Play()
        {
            playing = true; skipAll = false; var G = GameManager.I; G.Clear(); HUD.Show(false); Menu.I.Hide(); BuildUI(); var list = new List<Clip>(clips); list.Sort((a, b) => a.order.CompareTo(b.order));
            label.text = "HIGHLIGHTS"; sub.text = list.Count + (list.Count == 1 ? " MOMENT" : " MOMENTS") + " FROM THIS RUN"; count.text = ""; fade.color = Color.black;
            for (int n = 0; n < list.Count && !skipAll; n++)
            {
                var c = list[n]; skipOne = false; fade.color = Color.black; yield return null;
                if (!G.arena || !Key(G.arena).Same(c.arena)) { var a = c.arena.gen ? Arena.Generate(c.arena.id, c.arena.seed) : Arena.Build(c.arena.id); G.UseArena(a); }
                var st = Open(c); count.text = (n + 1) + " / " + list.Count; float t = c.t0, end = c.frames[c.frames.Count - 1].t; float shown = 0; Vector3 look = Vector3.zero, eye = Vector3.zero; bool first = true;
                float spin = UnityEngine.Random.Range(0, 360f), dir = UnityEngine.Random.value < .5f ? -1 : 1;
                while (t < end && !skipOne && !skipAll)
                {
                    float near = Mathf.Abs(t - c.moment); Time.timeScale = Mathf.Lerp(.3f, 1, Mathf.SmoothStep(0, 1, (near - .35f) / .9f)); Time.fixedDeltaTime = .02f * Time.timeScale;
                    Advance(st, t); Vector3 me = st.me, focus = st.focus; bool hasMe = st.hasMe, hasFocus = st.hasFocus;
                    // the camera circles the moment: your car, leaning toward whatever the moment is about as it happens
                    if (!hasMe) me = hasFocus ? focus : look; if (!hasFocus) focus = me; float w = Mathf.Clamp01(1 - (near - .6f) / 1.6f) * .55f;
                    var want = Vector3.Lerp(me, focus, (focus - me).magnitude < 40 ? w : 0) + Vector3.up * 1.2f; look = first ? want : Vector3.Lerp(look, want, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5));
                    spin += Time.unscaledDeltaTime * 9 * dir; float dist = 12 + Mathf.Clamp((focus - me).magnitude * .35f, 0, 10); var off = Quaternion.Euler(0, spin, 0) * new Vector3(0, 4.2f + dist * .18f, -dist);
                    var wantEye = look + off; if (Physics.Raycast(look, off.normalized, out var hit, off.magnitude, 1)) wantEye = hit.point - off.normalized * .6f; eye = first ? wantEye : Vector3.Lerp(eye, wantEye, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 4)); first = false;
                    G.cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); G.cam.cam.fieldOfView = Mathf.Lerp(58, 46, 1 - Mathf.Clamp01(near / 1.2f));
                    // the label lands with the moment
                    bool show = t > c.moment - .5f; if (show && shown == 0) { label.text = c.label; sub.text = c.sub; AudioMan.UI("count", .5f); } shown = show ? shown + Time.unscaledDeltaTime : 0;
                    label.color = new Color(Kit.Amber.r, Kit.Amber.g, Kit.Amber.b, Mathf.Clamp01(shown * 4)); band.color = new Color(0, 0, 0, .5f * Mathf.Clamp01(shown * 4)); sub.color = new Color(1, 1, 1, Mathf.Clamp01(shown * 3 - .3f)); label.transform.localScale = Vector3.one * (1 + Mathf.Clamp01(.22f - shown) * 2.2f);
                    if (n == 0 && t - c.t0 < 1.4f && shown == 0) { label.color = Kit.Paper; sub.color = Kit.Dim; }
                    fade.color = new Color(0, 0, 0, Mathf.Clamp01(1 - (t - c.t0) * 4) + Mathf.Clamp01((t - (end - .3f)) * 4)); rec.color = new Color(1, .2f, .15f, Mathf.Repeat(Time.unscaledTime, 1) < .6f ? 1 : .2f);
                    yield return null; t += Time.deltaTime;
                }
                st.Close(); label.text = sub.text = "";
            }
            Time.timeScale = 1; Time.fixedDeltaTime = .02f; FX.Clear(); Destroy(ui.gameObject); playing = false; var then = after; after = null; then?.Invoke();
        }

        static ArenaKey Key(Arena a) { return new ArenaKey { gen = a.generated, id = a.id, seed = a.seed }; }
        static void Kill(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// <summary>A rebuilt car: the model, the gun it carried, its loose panels, and paint that wears as it did.</summary>
        class Ride { public GameObject go; public VehicleRig rig; public CarInfo info; public Material paint; public WeaponRig gun; public Exhaust exhaust; public int gunId = -1, plates, panels = -1; public float wear = -1; public bool wrecked; public Heli fly; public MaterialPropertyBlock look; public readonly List<MeshRenderer> skin = new List<MeshRenderer>(); public readonly Dictionary<int, (Transform t, GameObject under)> cut = new Dictionary<int, (Transform, GameObject)>(); }
        /// <summary>A rebuilt shell, rocket, blade, flail, drone, harpoon or bit of debris.</summary>
        class Piece { public GameObject go; public Transform[] parts; public LineRenderer[] lines; public TrailRenderer trail; public BeamGlow glow; public bool seen, fresh = true; }
        /// <summary>Everything rebuilt for one clip, and how far through it the replay is.</summary>
        class Stage
        {
            public Clip clip; public int fi, bi, xi; public Vector3 me, focus; public bool hasMe, hasFocus;
            public readonly Dictionary<int, Ride> cars = new Dictionary<int, Ride>(); public readonly Dictionary<int, Piece> pieces = new Dictionary<int, Piece>();
            public void Close() { foreach (var r in cars.Values) Kill(r.go); foreach (var p in pieces.Values) Kill(p.go); cars.Clear(); pieces.Clear(); }
        }

        static Stage Open(Clip c) { var s = new Stage { clip = c }; foreach (var kv in c.cars) { var r = Car(kv.Value); if (r != null) s.cars[kv.Key] = r; } return s; }

        /// <summary>Moves the clip on to time t: cars, guns and damage, the pieces in flight, and every effect and explosion due by then.</summary>
        static void Advance(Stage s, float t)
        {
            var c = s.clip; while (s.fi < c.frames.Count - 2 && c.frames[s.fi + 1].t <= t) s.fi++; var A = c.frames[s.fi]; var B = c.frames[Mathf.Min(s.fi + 1, c.frames.Count - 1)]; float k = B.t > A.t ? Mathf.Clamp01((t - A.t) / (B.t - A.t)) : 0;
            s.hasMe = s.hasFocus = false;
            foreach (var kv in s.cars)
            {
                int id = kv.Key; var r = kv.Value; Snap? sa = null, sb = null; foreach (var x in A.cars) if (x.id == id) { sa = x; break; } foreach (var x in B.cars) if (x.id == id) { sb = x; break; }
                if (sa == null) { r.go.SetActive(false); continue; } r.go.SetActive(true); var a1 = sa.Value; var b1 = sb ?? a1; var old = r.go.transform.position;
                r.go.transform.SetPositionAndRotation(Vector3.Lerp(a1.p, b1.p, k), Quaternion.Slerp(a1.r, b1.r, k)); Spin(r.rig, Vector3.Dot(r.go.transform.position - old, r.go.transform.forward));
                Dress(r, a1, b1, k); if (!a1.alive && !r.wrecked) { r.wrecked = true; Wreck(r.rig, r.info); if (r.fly) r.fly.Shot(); }
                if (r.info.me) { s.me = r.go.transform.position; s.hasMe = true; } if (id == c.focus) { s.focus = r.go.transform.position; s.hasFocus = true; }
            }
            foreach (var p in s.pieces.Values) p.seen = false;
            if (A.bits != null) foreach (var x in A.bits)
            {
                if (!s.pieces.TryGetValue(x.id, out var p)) { if (!c.looks.TryGetValue(x.id, out var lk)) continue; p = s.pieces[x.id] = Build(lk); }
                Bit y = x; bool both = false; if (B.bits != null) foreach (var z in B.bits) if (z.id == x.id) { y = z; both = true; break; } Pose(p, x, y, both ? k : 0); p.seen = true;
            }
            foreach (var p in s.pieces.Values) if (!p.seen && p.go.activeSelf) { p.go.SetActive(false); p.fresh = true; }
            while (s.bi < c.booms.Count && c.booms[s.bi].t <= t) { var b = c.booms[s.bi++]; FX.Explosion(b.p, b.r, b.sfx); }
            while (s.xi < c.puffs.Count && c.puffs[s.xi].t <= t) Replay(c.puffs[s.xi++]);
        }

        static Ride Car(CarInfo c)
        {
            var go = new GameObject("Replay " + c.def.name);
            try
            {
                var paint = PackModel.Mat(c.def.hullHex, c.color); var rig = PackModel.BuildVehicle(c.def, go.transform, paint, c.kit, !c.me); var r = new Ride { go = go, rig = rig, info = c, paint = paint, look = new MaterialPropertyBlock() };
                Vehicle.CutBody(rig, paint, (i, t, under) => r.cut[i] = (t, under)); if (c.me && c.def.name != Coop.VanDef.name) Loot.Dress(rig);
                Heli fly = null; if (c.heli > 0) { foreach (var m in go.GetComponentsInChildren<Renderer>(true)) m.enabled = false; foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false; fly = r.fly = Heli.Stand(go, c.heli, c.look, rig.bounds.center.y); } // a helicopter hides the car it is built on
                foreach (var b in go.GetComponentsInChildren<Behaviour>()) if (!(b is Light) && b != fly) b.enabled = false; foreach (var col in go.GetComponentsInChildren<Collider>()) Kill(col);
                foreach (var m in go.GetComponentsInChildren<MeshRenderer>(true)) if (m.sharedMaterial && m.sharedMaterial.HasProperty(WearId)) r.skin.Add(m);
                return r;
            }
            catch (Exception e) { Debug.LogWarning("Highlight model skipped: " + e.Message); Kill(go); return null; }
        }
        /// <summary>The gun, where it pointed, the armor and panels already gone, and the paint wear, all as they were at that moment.</summary>
        static void Dress(Ride r, Snap a, Snap b, float k)
        {
            if (r.wrecked) return; var rig = r.rig; if (r.exhaust == null) r.exhaust = new Exhaust(rig, false); if (a.alive) r.exhaust.Set(a.boost, Time.deltaTime); else r.exhaust.Off();
            if (a.w != r.gunId && !r.fly) { if (r.gun != null && r.gun.root) Kill(r.gun.root.gameObject); r.gun = null; r.gunId = a.w; if (a.w >= 0) r.gun = Gun(r, a.w); }
            if (r.gun != null && r.gun.root && rig.mounts == null) r.gun.root.rotation = r.go.transform.rotation * Quaternion.Slerp(a.aim, b.aim, k);
            if (a.plates != r.plates) { r.plates = a.plates; for (int i = 0; i < 5; i++) { int j = i % 2 == 0 ? i / 2 : 2 + i / 2; Transform t = i < 4 ? (j < rig.plates.Count ? rig.plates[j] : null) : rig.ram; if (t) t.gameObject.SetActive(i >= a.plates); } }
            if (a.panels != r.panels) { r.panels = a.panels; foreach (var kv in r.cut) { bool gone = (a.panels & (1 << kv.Key)) != 0; kv.Value.t.gameObject.SetActive(!gone); kv.Value.under.SetActive(gone); } }
            float wear = Mathf.Clamp01((1 - Mathf.Lerp(a.hp, b.hp, k) / 255f) * 1.15f - .08f);
            if (Mathf.Abs(wear - r.wear) > .01f) { r.wear = wear; r.look.SetFloat(WearId, wear); foreach (var m in r.skin) if (m) m.SetPropertyBlock(r.look); }
        }
        /// <summary>The same gun model the car mounts in a fight (the mech fires from its own arms, so its gun stays hidden).</summary>
        static WeaponRig Gun(Ride r, int w)
        {
            var rig = r.rig; var g = PackModel.BuildWeapon((WeaponId)w, rig.socket, w == (int)r.info.def.weapon ? r.paint : PackModel.GunMat(w));
            if (rig.mounts != null) { g.root.SetParent(rig.mounts.TryGetValue((WeaponId)w, out var mt) ? mt : rig.socket, false); g.root.localPosition = Vector3.zero; foreach (var x in g.root.GetComponentsInChildren<Renderer>(true)) x.enabled = false; }
            foreach (var col in g.root.GetComponentsInChildren<Collider>(true)) Kill(col); foreach (var m in g.root.GetComponentsInChildren<MeshRenderer>(true)) if (m.sharedMaterial && m.sharedMaterial.HasProperty(WearId)) r.skin.Add(m); r.wear = -1; return g;
        }

        static Piece Build(Look l)
        {
            var p = new Piece { go = new GameObject("Replay piece"), parts = new Transform[l.mesh.Length], lines = new LineRenderer[l.lineMat.Length] };
            for (int i = 0; i < l.mesh.Length; i++) { if (!l.mesh[i]) continue; var g = new GameObject("Part"); g.transform.SetParent(p.go.transform, false); g.AddComponent<MeshFilter>().sharedMesh = l.mesh[i]; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = l.mats[i]; mr.shadowCastingMode = ShadowCastingMode.Off; p.parts[i] = g.transform; }
            for (int i = 0; i < p.lines.Length; i++) { var lr = new GameObject("Line").AddComponent<LineRenderer>(); lr.transform.SetParent(p.go.transform, false); lr.sharedMaterial = l.lineMat[i]; lr.widthMultiplier = l.lineW[i]; lr.startColor = lr.endColor = l.lineC[i]; lr.positionCount = 0; lr.shadowCastingMode = ShadowCastingMode.Off; p.lines[i] = lr; }
            if (l.trail) { var t = p.trail = p.go.AddComponent<TrailRenderer>(); t.sharedMaterial = l.trailMat; t.time = l.trailTime; t.startWidth = l.trailW0; t.endWidth = l.trailW1; t.startColor = l.trailC0; t.endColor = l.trailC1; t.shadowCastingMode = ShadowCastingMode.Off; t.emitting = false; }
            if (l.lamp) { var li = p.go.AddComponent<Light>(); li.type = LightType.Point; li.color = l.lampC; li.range = l.lampRange; li.intensity = l.lampPower; li.shadows = LightShadows.None; }
            if (l.beam) p.glow = new BeamGlow(p.go.transform, Perf.Low ? 1 : 3); p.go.SetActive(false); return p;
        }
        static void Pose(Piece p, Bit x, Bit y, float k)
        {
            bool fresh = p.fresh; if (fresh) { p.go.SetActive(true); p.fresh = false; }
            p.go.transform.SetPositionAndRotation(Vector3.Lerp(x.p, y.p, k), Quaternion.Slerp(x.r, y.r, k)); bool same = y.pp != null && y.pp.Length == x.pp.Length;
            for (int i = 0; i < p.parts.Length && i < x.pp.Length; i++)
            {
                var t = p.parts[i]; if (!t) continue; bool on = (x.on & (1u << i)) != 0; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue;
                t.SetPositionAndRotation(same ? Vector3.Lerp(x.pp[i], y.pp[i], k) : x.pp[i], same ? Quaternion.Slerp(x.pr[i], y.pr[i], k) : x.pr[i]); t.localScale = x.ps[i];
            }
            for (int i = 0; i < p.lines.Length; i++)
            {
                var l = p.lines[i]; var a = x.lines != null && i < x.lines.Length ? x.lines[i] : null; if (a == null) { l.positionCount = 0; continue; } var b = y.lines != null && i < y.lines.Length ? y.lines[i] : null;
                l.positionCount = a.Length; for (int u = 0; u < a.Length; u++) l.SetPosition(u, b != null && b.Length == a.Length ? Vector3.Lerp(a[u], b[u], k) : a[u]);
            }
            if (p.glow != null) { if (p.lines.Length > 0 && p.lines[0].positionCount > 1) p.glow.Place(p.lines[0].GetPosition(0), p.lines[0].GetPosition(1), Color.Lerp(p.lines[0].startColor, new Color(1, .3f, .12f), .7f), 1.2f); else p.glow.Off(); }
            if (p.trail && fresh) { p.trail.Clear(); p.trail.emitting = true; }
        }
        static void Replay(Puff x)
        {
            switch (x.k)
            {
                case Fk.Muzzle: FX.Muzzle(x.a, x.v, x.x); break;
                case Fk.Tracer: FX.Tracer(x.a, x.v, x.c, x.x); break;
                case Fk.Bolt: FX.Bolt(x.a, x.v); break;
                case Fk.Sparks: FX.Sparks(x.a, x.v, x.n, x.x); break;
                case Fk.Drift: FX.DriftSparks(x.a, x.v, x.c, x.n); break;
                case Fk.Dust: FX.Dust(x.a, x.n, x.x); break;
                case Fk.Tire: FX.TireSmoke(x.a); break;
                case Fk.Smoke: FX.Smoke(x.a, x.x, x.y, x.z, x.v, x.w); break;
                case Fk.Flame: FX.Flame(x.a, x.x, x.v, x.y, x.b, new Vector3(x.c.r, x.c.g, x.c.b)); break;
                case Fk.Ring: FX.Ring(x.a, x.x, x.c, x.y); break;
                case Fk.Glow: FX.Glow(x.a, x.c, x.n); break;
                case Fk.Flare: FX.Flare(x.a, x.c, x.x, x.y); break;
                case Fk.Glint: FX.Glint(x.a, x.c, x.x); break;
                case Fk.Mote: FX.Mote(x.a, x.v, x.c, x.x); break;
                case Fk.Streak: if (x.pts != null && x.pts.Length > 1) Streak.Draw(x.pts, x.c, x.x, x.y, x.z); break;
            }
        }

        /// <summary>Editor test: lays clip n out at time t (no slow motion, no overlay) and leaves it standing. Returns what it built.</summary>
        public string Preview(int n, float t)
        {
            var list = new List<Clip>(clips); list.Sort((a, b) => a.order.CompareTo(b.order)); var c = list[n]; var s = Open(c);
            for (float u = c.t0; u <= t; u += .05f) Advance(s, u); Advance(s, t);
            int guns = 0, parts = 0, on = 0; foreach (var r in s.cars.Values) if (r.gun != null && r.gun.root) guns++; foreach (var p in s.pieces.Values) { if (p.go.activeSelf) on++; foreach (var q in p.parts) if (q && q.gameObject.activeInHierarchy) parts++; }
            return "cars " + s.cars.Count + ", guns mounted " + guns + ", pieces " + s.pieces.Count + " (" + on + " in view, " + parts + " meshes), effects replayed " + s.xi + " of " + c.puffs.Count;
        }

        static void Spin(VehicleRig rig, float moved) { if (rig == null) return; for (int i = 0; i < rig.wheels.Count && i < rig.radii.Count; i++) if (rig.wheels[i]) { float turn = moved / Mathf.Max(.2f, rig.Seen(i)) * Mathf.Rad2Deg; rig.wheels[i].Rotate(Vector3.right, turn, Space.Self); rig.Tread(i, turn); } }
        static void Wreck(VehicleRig rig, CarInfo c) { if (rig == null) return; var m = PackModel.Mat(c.def.hullHex, c.color, true); foreach (var r in rig.root.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = m; foreach (var w in rig.wheels) if (w) w.gameObject.SetActive(false); foreach (var l in rig.root.GetComponentsInChildren<Light>()) l.enabled = false; }

        void BuildUI()
        {
            ui = Kit.MakeCanvas("Highlights canvas", 60, transform); var root = ui.transform;
            Kit.Img(root, null, Color.black, Kit.TC, Vector2.zero, new Vector2(4000, 120)).rectTransform.pivot = new Vector2(.5f, 1); Kit.Img(root, null, Color.black, Kit.BC, Vector2.zero, new Vector2(4000, 150)).rectTransform.pivot = new Vector2(.5f, 0);
            rec = Kit.Txt(root, "● REPLAY", 38, Kit.Red, Kit.TL, new Vector2(60, -36), new Vector2(400, 50), TextAnchor.MiddleLeft, true); count = Kit.Txt(root, "", 34, Kit.Dim, Kit.TR, new Vector2(-60, -36), new Vector2(300, 50), TextAnchor.MiddleRight, true);
            band = Kit.Img(root, null, new Color(0, 0, 0, .5f), Kit.BC, new Vector2(0, 150), new Vector2(4000, 210)); band.rectTransform.pivot = new Vector2(.5f, 0); band.raycastTarget = false;
            label = Kit.Txt(root, "", 120, Kit.Amber, Kit.BC, new Vector2(0, 290), new Vector2(1800, 150), TextAnchor.MiddleCenter, true, true); label.rectTransform.pivot = new Vector2(.5f, .5f);
            sub = Kit.Txt(root, "", 38, Kit.Paper, Kit.BC, new Vector2(0, 196), new Vector2(1800, 60), TextAnchor.MiddleCenter, true, true); sub.rectTransform.pivot = new Vector2(.5f, .5f);
            Kit.Btn(root, "NEXT", Kit.BR, new Vector2(-470, 36), new Vector2(200, 78), () => skipOne = true); Kit.Btn(root, "SKIP ALL", Kit.BR, new Vector2(-60, 36), new Vector2(390, 78), () => skipAll = true, true);
            fade = Kit.Img(root, null, Color.black, Kit.CC, Vector2.zero, new Vector2(4000, 3000)); fade.raycastTarget = false;
        }
        void LateUpdate()
        {
            if (!playing) return; var kb = Keyboard.current; var pad = Gamepad.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame) || pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)) skipAll = true;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) || pad != null && pad.buttonSouth.wasPressedThisFrame) skipOne = true;
        }
    }
}
