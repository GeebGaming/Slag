using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>
    /// The trail a car pours out with the Oil Slick or Toxic Sludge upgrade: one glossy, rounded ribbon on the ground.
    /// The player starts and stops it with a button; it comes out of a tank that refills by itself while it is off.
    /// Oil makes rivals slide and burns once something lights it (the player's button, any fire, the player's shots and blasts);
    /// the flames then run along it. Sludge poisons rivals that touch it. With both upgrades the same trail does both.
    /// It never hurts the car that left it, or that car's team.
    /// </summary>
    public partial class Slick : MonoBehaviour
    {
        class Drop { public Vector3 p, side; public float left, right, half, wl, wr, born, at, lit = -1, blob, blobSize; public bool first; }
        public static readonly List<Slick> All = new List<Slick>();
        const float Step = .55f, Swell = .45f; const int Across = 9;
        static readonly float[] X = { -1, -.95f, -.86f, -.5f, 0, .5f, .86f, .95f, 1 }, Y = { -.03f, .012f, .032f, .04f, .042f, .04f, .032f, .012f, -.03f }, Tilt = { -1.3f, -.8f, -.28f, -.05f, 0, .05f, .28f, .8f, 1.3f };

        Vehicle owner; int team; readonly List<Drop> drops = new List<Drop>(); float run, tank = 1, began = -9, ended = -9, draw, fume, burned; bool cut = true, burning; Gush gush;
        Mesh mesh; MeshRenderer rend; AudioSource roar; Light[] lamps; readonly Dictionary<Vehicle, float> slid = new Dictionary<Vehicle, float>();
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<int> t = new List<int>();

        int Oil { get { return owner ? owner.mods.oil : oilWas; } } int Sludge { get { return owner ? owner.mods.sludge : sludgeWas; } } int oilWas, sludgeWas;
        float Length { get { return GameTuning.I.trailReach * (1 + .35f * Mathf.Max(0, Mathf.Max(Oil, Sludge) - 1)); } }
        /// <summary>There is unlit oil on the ground.</summary>
        public bool CanLight { get { if (Oil <= 0) return false; foreach (var d in drops) if (d.lit < 0) return true; return false; } }
        /// <summary>How full the tank is, 0 to 1.</summary>
        public float Tank { get { return tank; } }
        public bool Pouring { get; private set; }
        /// <summary>The player's button: starts pouring, or stops early and keeps the rest. False when there is too little in the tank.</summary>
        public bool Pour()
        {
            if (Pouring) { Pouring = false; AudioMan.UI("ui_move", .5f); return true; } if (tank < GameTuning.I.trailStart) return false;
            Pouring = true; return true;
        }
        /// <summary>The lines about the trail in the fight display.</summary>
        public string Hint(bool pad)
        {
            string what = Oil <= 0 ? "SLUDGE" : Sludge > 0 ? "TOXIC OIL" : "OIL", key = pad ? "  [LB]" : "  [Q]";
            return (Pouring ? "STOP " + what + key : tank < GameTuning.I.trailStart ? what + " REFILLING" : "POUR " + what + key) + (CanLight ? pad ? "\nLIGHT OIL  [L stick]" : "\nLIGHT OIL  [T]" : "");
        }
        public int Count { get { return drops.Count; } }
        public int Lit { get { int k = 0; foreach (var d in drops) if (d.lit >= 0) k++; return k; } }

        public static Slick Create(Vehicle v)
        {
            var s = new GameObject("Slick").AddComponent<Slick>(); s.owner = v; s.team = v.team; s.mesh = new Mesh { name = "Slick" }; s.mesh.MarkDynamic(); s.gameObject.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            s.rend = s.gameObject.AddComponent<MeshRenderer>(); s.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return s;
        }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void OnDestroy() { if (mesh) Destroy(mesh); }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime; var T = GameTuning.I; if (owner) { oilWas = owner.mods.oil; sludgeWas = owner.mods.sludge; }
            if (!owner || !owner.Alive || !GameManager.I || !GameManager.I.Fighting) Pouring = false;
            if (Pouring) { if (ended >= began) began = now; tank -= dt / (T.trailPour * (1 + .35f * Mathf.Max(0, Mathf.Max(Oil, Sludge) - 1))); if (tank <= 0) { tank = 0; Pouring = false; AudioMan.UI("empty"); } } else tank = Mathf.Min(1, tank + dt * (owner ? owner.TankSpeed : 1) / T.trailRefill);
            if (!Pouring && ended < began) ended = now; if (owner && owner.Alive) { if (!gush) gush = Gush.Create(owner, transform); gush.Flow(Pouring, tank, Kind); } else if (gush) gush.Flow(false, 0, Kind);
            /* the stream takes a moment to reach the ground, and what is in the air still lands after it stops */ if (owner && owner.Alive && now > began + Gush.Fall && (Pouring || now < ended + Gush.Fall)) Lay(now); else cut = true;
            Spread(now); drops.RemoveAll(d => d.lit >= 0 ? now - d.lit > T.oilBurn : now - d.born > T.trailLife || run - d.at > Length);
            if (drops.Count == 0) { if (rend.enabled) { rend.enabled = false; mesh.Clear(); } Glow(now, dt); if (!owner) Destroy(gameObject); return; }
            Touch(now); Flames(now, dt); Glow(now, dt); draw -= dt; if (draw <= 0) { draw = .033f; Build(now); }
        }

        /// <summary>Pours a new piece behind the car whenever it has rolled far enough.</summary>
        void Lay(float now)
        {
            float rear = owner.rig.bounds.min.z; Vector3 near = owner.transform.TransformPoint(0, 1, rear), tail = owner.transform.TransformPoint(0, 1, rear - Gush.Reach); if (Physics.Linecast(near, tail, out var wall, Layers.World, QueryTriggerInteraction.Ignore)) tail = wall.point + wall.normal * .4f; if (!Physics.Raycast(tail, -owner.transform.up, out var h, 3.2f, Layers.World, QueryTriggerInteraction.Ignore) || h.normal.y < .5f) { cut = true; return; }
            var last = drops.Count > 0 ? drops[drops.Count - 1] : null; float gap = last == null ? 99 : Vector3.Distance(last.p, h.point); if (gap > 5) cut = true; if (!cut && gap < Step) return;
            if (cut)
            {   // the first of it shoots on backwards, so there is a puddle even when the car stands still
                var on = Vector3.ProjectOnPlane(-owner.transform.forward, h.normal).normalized; var far = h.point + on * 1.7f; if (!Physics.Linecast(h.point + h.normal * .5f, far + h.normal * .5f, Layers.World, QueryTriggerInteraction.Ignore) && Physics.Raycast(far + Vector3.up, Vector3.down, out var g0, 2.2f, Layers.World, QueryTriggerInteraction.Ignore)) { Add(g0.point, -on, h.normal, Step, now); last = drops[drops.Count - 1]; gap = Vector3.Distance(last.p, h.point); }
            }
            int pieces = cut || last == null ? 1 : Mathf.Clamp(Mathf.FloorToInt(gap / Step), 1, 6); /* a fast car covers several steps in one frame */ var from = last != null ? last.p : h.point;
            for (int i = 1; i <= pieces; i++)
            {
                var p = Vector3.Lerp(from, h.point, i / (float)pieces); if (pieces > 1 && Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var g, 3, Layers.World, QueryTriggerInteraction.Ignore)) p = g.point;
                var way = Vector3.ProjectOnPlane(cut || last == null ? owner.transform.forward : h.point - from, h.normal).normalized; var side = Vector3.Cross(h.normal, way).normalized; if (side.sqrMagnitude < .5f) return; Add(p, way, h.normal, cut ? Step : gap / pieces, now);
            }
        }
        void Add(Vector3 p, Vector3 way, Vector3 normal, float step, float now)
        {
                var side = Vector3.Cross(normal, way).normalized; run += step;
                var d = new Drop { p = p, side = side, born = now, at = run, first = cut, half = GameTuning.I.trailWidth * .5f * (.78f + .5f * Mathf.PerlinNoise(run * .23f, team * 7.3f + 2)) }; d.wl = Lobe(run, 3.1f); d.wr = Lobe(run, 41.7f); d.left = Ground(p - side * d.half); d.right = Ground(p + side * d.half);
                if (Random.value < .14f) { d.blob = (Random.value < .5f ? -1 : 1) * Random.Range(1.25f, 1.7f); d.blobSize = Random.Range(.16f, .4f); } drops.Add(d); cut = false;
        }
        /// <summary>How far one edge bulges here, so the two sides wander on their own like spilled liquid.</summary>
        static float Lobe(float at, float side) { return .72f + .5f * Mathf.PerlinNoise(at * .42f, side) + .22f * Mathf.PerlinNoise(at * 1.1f, side + 9); }
        /// <summary>Height of the ground at a point close to the trail, so its edges follow bumps.</summary>
        static float Ground(Vector3 p) { return Physics.Raycast(p + Vector3.up * .8f, Vector3.down, out var h, 1.8f, Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : p.y; }

        /// <summary>How wide a piece is right now, 0 to 1: it swells out when it lands and shrinks away at the end.</summary>
        float Size(Drop d, float now)
        {
            var T = GameTuning.I; float k = Mathf.Lerp(.3f, 1, Mathf.SmoothStep(0, 1, (now - d.born) / Swell)); if (d.lit >= 0) return k * Mathf.Clamp01((T.oilBurn - (now - d.lit)) / 1.4f);
            return k * Mathf.Clamp01((T.trailLife - (now - d.born)) / 2) * Mathf.Clamp01((Length - (run - d.at)) / 9);
        }

        // ---------------------------------------------------------------- fire
        /// <summary>The player's button: a spark at the tail of the car, or at the nearest oil, that sets the trail off.</summary>
        public bool Spark()
        {
            if (!owner || !CanLight) return false; Drop best = null; float bd = 1e9f; foreach (var d in drops) { if (d.lit >= 0) continue; float s = (d.p - owner.transform.position).sqrMagnitude; if (s < bd) { bd = s; best = d; } } if (best == null) return false;
            FX.Sparks(best.p + Vector3.up * .3f, Vector3.up, 18, 10); Kindle(best); return true;
        }
        /// <summary>Fire, or a shot or blast by someone, at a place: lights any oil there. by is null for fire that belongs to nobody.</summary>
        public static void Light(Vector3 p, float r, Vehicle by, bool fire = false)
        {
            for (int i = All.Count - 1; i >= 0; i--) { var s = All[i]; if (s.Oil <= 0 || !fire && (!by || by.team != s.team)) continue; for (int k = 0; k < s.drops.Count; k++) { var d = s.drops[k]; float reach = r + d.half; if (d.lit < 0 && Mathf.Abs(d.p.y - p.y) < 2.5f && (d.p - p).sqrMagnitude < reach * reach) { s.Kindle(d); break; } } }
        }
        void Kindle(Drop d)
        {
            if (d.lit >= 0) return; d.lit = Time.time; if (Time.time - burned > 1.5f) { AudioMan.Play("whoosh", d.p, .8f, .75f, 110); AudioMan.Play("flame", d.p, .8f, .9f, 110); FX.Flare(d.p + Vector3.up, new Color(1, .5f, .2f), 300, 22); } burned = Time.time;
        }
        /// <summary>The flames run along the trail both ways, and jump across where it crosses itself.</summary>
        void Spread(float now)
        {
            burning = false; if (Oil <= 0) return; float speed = GameTuning.I.oilSpread;
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i]; if (d.lit < 0) continue; burning = true; float age = now - d.lit; if (age > 1) continue; /* its neighbours caught long ago; the next stretch after a jump catches too, up to 30 m on */
                for (int j = Mathf.Max(0, i - 3); j <= Mathf.Min(drops.Count - 1, i + 3); j++) { var e = drops[j]; float far = Vector3.Distance(d.p, e.p); if (e.lit < 0 && (far < 4 || far < 30 && Mathf.Abs(i - j) == 1) && age * speed >= far) { e.lit = d.lit + far / speed; burned = now; } }
                if (age * speed > 1 && age * speed < 1 + speed * Time.deltaTime * 2) foreach (var e in drops) if (e.lit < 0 && (e.p - d.p).sqrMagnitude < 4) e.lit = now;
            }
        }

        // ---------------------------------------------------------------- what it does to rivals
        void Touch(float now)
        {
            var G = GameManager.I; if (!G || !G.Fighting) return; var T = GameTuning.I; float hurt = owner ? owner.mods.damage : 1;
            for (int c = G.vehicles.Count - 1; c >= 0; c--)
            {
                var o = G.vehicles[c]; if (!o || !o.Alive || o.team == team || o.flying) continue; var at = o.transform.position; float wide = o.rig.bounds.extents.x * .8f; bool fire = false, wet = false; Drop under = null;
                foreach (var d in drops) { float dx = d.p.x - at.x, dz = d.p.z - at.z, r = d.half + wide; if (dx * dx + dz * dz > r * r || Mathf.Abs(d.p.y - at.y) > 1.8f) continue; if (d.lit >= 0) fire |= now - d.lit < T.oilBurn - .7f; else { wet = true; under = d; } }
                if (fire) { o.Ignite(owner, T.oilFireTime); o.burnPower = (1 + .5f * (Oil - 1)) * T.oilFire * hurt; }
                if (!wet) continue; if (Sludge > 0) o.Poison(owner, T.sludgeTime, T.sludgeDamage * Sludge * hurt); if (Oil <= 0) continue; if (o.Burning) { Kindle(under); continue; } /* a rival already on fire sets it off */
                o.car.oily = T.oilSlip; if (slid.TryGetValue(o, out float was) && now - was < 1.2f || o.car.walker) { slid[o] = now; continue; } slid[o] = now; float sp = o.car.Body.linearVelocity.magnitude; if (sp < 7) continue;
                o.car.Body.AddTorque(o.transform.up * (Random.value < .5f ? -1 : 1) * Mathf.Min(3.6f, sp * .14f), ForceMode.VelocityChange); AudioMan.Play("skid", o.Center, .4f, Random.Range(1.1f, 1.3f), 60);
            }
        }

        // ---------------------------------------------------------------- looks
        void Flames(float now, float dt)
        {
            if (burning)
            {
                int lit = Lit; float each = Mathf.Min(4.5f, (Perf.Low ? 130 : 360) / (float)Mathf.Max(1, lit)); foreach (var d in drops)
                {
                    if (d.lit < 0) continue; float age = now - d.lit, k = Mathf.Clamp01(age * 5) * Mathf.Clamp01((GameTuning.I.oilBurn - age) / 1.3f); bool front = age < .25f; if (Random.value > dt * each * (front ? 3 : 1)) continue;
                    var p = d.p + d.side * Random.Range(-.75f, .75f) * d.half + Vector3.up * .25f; FX.Flame(p, (Random.value < .18f ? Random.Range(2.4f, 3.3f) : Random.Range(1.1f, 2.1f)) * (.35f + .65f * k), Vector3.up * 3.2f, .5f); if (Random.value < .07f) FX.Smoke(p + Vector3.up * 1.8f, Random.Range(1.2f, 2), .07f, .34f, Vector3.up * 3.4f, 1.5f);
                }
            }
            if (Sludge <= 0 || (fume -= dt) > 0) return; fume = Perf.Low ? .12f : .045f; var q = drops[Random.Range(0, drops.Count)]; if (q.lit >= 0) return; var s = q.p + q.side * Random.Range(-.7f, .7f) * q.half + Vector3.up * .15f; FX.Fume(s, Random.Range(.7f, 1.5f), .22f, Vector3.up * Random.Range(.5f, 1.1f), 1.5f); FX.Mote(s, Vector3.up * Random.Range(1, 2.6f), new Color(.45f, 1, .12f), .45f);
        }
        /// <summary>A few lights of its own along the burning part, and the sound of the fire at the piece nearest to the camera.</summary>
        void Glow(float now, float dt)
        {
            if (!burning && lamps == null) return; if (lamps == null) { lamps = new Light[Perf.Low ? 1 : 4]; for (int i = 0; i < lamps.Length; i++) { var g = new GameObject("Oil light"); g.transform.SetParent(transform, false); lamps[i] = g.AddComponent<Light>(); lamps[i].type = LightType.Point; lamps[i].shadows = LightShadows.None; lamps[i].color = new Color(1, .52f, .2f); lamps[i].range = 17; lamps[i].intensity = 0; } var rg = new GameObject("Oil sound"); rg.transform.SetParent(transform, false); roar = AudioMan.Loop(rg, "vent", 75); }
            var hot = new List<Drop>(); if (burning) foreach (var d in drops) if (d.lit >= 0) hot.Add(d); for (int i = 0; i < lamps.Length; i++)
            {
                var l = lamps[i]; float want = 0; if (hot.Count > i * 10) { var d = hot[Mathf.Clamp((int)((i + .5f) / Mathf.Min(lamps.Length, (hot.Count + 9) / 10) * hot.Count), 0, hot.Count - 1)]; var to = d.p + Vector3.up * 1.6f; l.transform.position = l.enabled ? Vector3.Lerp(l.transform.position, to, dt * 6) : to; want = 75 * BeamGlow.Dim * Mathf.Clamp01((GameTuning.I.oilBurn - (now - d.lit)) / 1.5f) * (.8f + .4f * Mathf.PerlinNoise(now * 9, i * 5.1f)); }
                l.intensity = Mathf.Lerp(l.intensity, want, 1 - Mathf.Exp(-dt * 9)); l.enabled = l.intensity > .5f || want > 0;
            }
            if (hot.Count > 0 && ChaseCamera.I) { var eye = ChaseCamera.I.transform.position; Drop near = hot[0]; foreach (var d in hot) if ((d.p - eye).sqrMagnitude < (near.p - eye).sqrMagnitude) near = d; roar.transform.position = near.p; } roar.volume = Mathf.MoveTowards(roar.volume, hot.Count > 0 ? .45f : 0, dt * 1.5f);
        }

        static Material oilMat, sludgeMat, bothMat;
        /// <summary>Wet goo: the car-paint path of the Surface shader, which takes gloss and metal from the textures and keeps road grain off it.</summary>
        static Material Goo(int kind, float wet = 0)
        {
            const int W = 32, H = 256; var col = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat }; var em = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat };
            float Noise(float a, float y, float s) { float k = y / H; return Mathf.Lerp(Mathf.PerlinNoise(a * s, k * H * .06f * s + 9), Mathf.PerlinNoise(a * s, (k - 1) * H * .06f * s + 9), k); } /* wraps around along the trail */
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float a = x / (float)W, f = Noise(a * 2, y, 1.1f), g = Noise(a * 2 + 5, y, 2.3f), edge = Mathf.Abs(a * 2 - 1); Color c, e;
                var film = Color.HSVToRGB(Mathf.Repeat(f * 2.4f + edge * .35f, 1), .75f, 1) * Mathf.SmoothStep(0, 1, (g - .4f) * 4) * .2f; var black = new Color(.012f, .011f, .013f) + film;
                float blob = Mathf.SmoothStep(0, 1, (g - .22f) * 2.2f); var green = Color.Lerp(new Color(.1f, .24f, .015f), new Color(.3f, .6f, .04f), blob);
                if (kind == 0) { c = black; e = film * .45f; } else if (kind == 1) { c = green; e = new Color(.1f, .34f, .01f) * (.25f + .75f * blob); } else { float k = Mathf.SmoothStep(0, 1, (f - .4f) * 6); c = Color.Lerp(black, green, k); e = new Color(.1f, .34f, .01f) * k * (.25f + .75f * blob); }
                c.a = Mathf.Lerp(.3f, .6f, Mathf.SmoothStep(0, 1, (f - .48f) * 5)) + wet; e.a = 0; /* mostly dull with wet streaks: glossy all over, low sun turned the whole trail white */ col.SetPixel(x, y, c); em.SetPixel(x, y, e);
            }
            col.Apply(); em.Apply(); var m = new Material(Assets.Lit) { name = kind == 0 ? "Oil" : kind == 1 ? "Sludge" : "Toxic oil" }; m.SetTexture("_BaseMap", col); m.SetTexture("_EmissionMap", em); m.SetColor("_BaseColor", Color.white); m.SetColor("_EmissionColor", Color.white * 1.3f); m.SetFloat("_Paint", 1); m.SetFloat("_Grain", 0); return m;
        }
        /// <summary>Rounds off both ends of every stretch: 0.25 at the last piece, full width three pieces in.</summary>
        float End(int i, int dir)
        {
            for (int k = 0; k < 3; k++) { int j = i + dir * k; if (dir < 0 ? j <= 0 || drops[j].first : j >= drops.Count - 1 || drops[j + 1].first) return k == 0 ? .25f : k == 1 ? .7f : .92f; } return 1;
        }
        int Kind { get { return Oil > 0 ? Sludge > 0 ? 2 : 0 : 1; } }
        public static Material Mat(int kind) { return kind == 0 ? (oilMat ? oilMat : oilMat = Goo(0)) : kind == 1 ? (sludgeMat ? sludgeMat : sludgeMat = Goo(1)) : (bothMat ? bothMat : bothMat = Goo(2)); }
        static readonly Material[] wets = new Material[3];
        /// <summary>The same goo, but shiny: for liquid in the air.</summary>
        public static Material Wet(int kind) { return wets[kind] ? wets[kind] : wets[kind] = Goo(kind, kind == 0 ? .2f : kind == 1 ? .04f : .12f); }
        void Build(float now)
        {
            var m = Mat(Kind); if (rend.sharedMaterial != m) rend.sharedMaterial = m; rend.enabled = true; v.Clear(); n.Clear(); u.Clear(); t.Clear();
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i]; bool head = d.first || i == 0; float k = Size(d, now) * Mathf.Min(End(i, -1), End(i, 1)), w = d.half * k, tall = Mathf.Lerp(.4f, 1, k);
                float slope = (d.right - d.left) / (2 * d.half); var up = (Vector3.up - d.side * slope).normalized; var mid = d.p; mid.y = Mathf.Max(d.p.y, (d.left + d.right) * .5f);
                for (int x = 0; x < Across; x++) { float s = X[x] * w * Mathf.Lerp(d.wl, d.wr, X[x] * .5f + .5f); var p = mid + d.side * s; p.y += s * slope + Y[x] * tall + .02f; v.Add(p); n.Add((up + d.side * (Tilt[x] + .16f * (Mathf.PerlinNoise(d.at * .5f, X[x] + 3) - .5f)) + Vector3.Cross(d.side, up) * .12f * (Mathf.PerlinNoise(d.at * .5f + 50, X[x] * 1.6f + 7) - .5f)).normalized); u.Add(new Vector2(X[x] * .5f + .5f, d.at / 14)); }
                if (d.blobSize > 0) blobs.Add((d, k, up));
                if (!head) links.Add(i);
            }
            foreach (int i in links) for (int x = 0; x < Across - 1; x++) { int a = (i - 1) * Across + x, b = i * Across + x; t.Add(a); t.Add(b); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(a + 1); }
            foreach (var (d, k, up) in blobs) Blob(d.p + d.side * d.blob * d.half, d.blob > 0 ? d.right : d.left, d.blobSize * k, d.at);
            links.Clear(); blobs.Clear(); mesh.Clear(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
        }
        readonly List<int> links = new List<int>(); readonly List<(Drop d, float k, Vector3 up)> blobs = new List<(Drop, float, Vector3)>();
        /// <summary>A round splash beside the trail.</summary>
        void Blob(Vector3 p, float ground, float r, float at)
        {
            if (r < .03f) return; p.y = ground + .02f; int o = v.Count; const int S = 10; v.Add(p + Vector3.up * .07f); n.Add(Vector3.up); u.Add(new Vector2(.5f, at / 14));
            for (int ring = 0; ring < 2; ring++) for (int i = 0; i < S; i++) { float a = i * Mathf.PI * 2 / S; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(p + d * r * (ring == 0 ? .65f : 1) + Vector3.up * (ring == 0 ? .05f : -.03f)); n.Add((Vector3.up + d * (ring == 0 ? .4f : .9f)).normalized); u.Add(new Vector2(.5f + d.x * .2f, at / 14 + d.z * .02f)); }
            for (int i = 0; i < S; i++) { int j = (i + 1) % S, a = o + 1 + i, b = o + 1 + j, c = a + S, e = b + S; t.Add(o); t.Add(b); t.Add(a); t.Add(a); t.Add(b); t.Add(e); t.Add(a); t.Add(e); t.Add(c); }
        }
    }

    public partial class Vehicle
    {
        /// <summary>The oil or sludge trail behind this car, made the first time it has one of those upgrades.</summary>
        [System.NonSerialized] public Slick slick; float poison, poisonTick, poisonPower, poisonFx; Vehicle poisoner;
        public bool Burning { get { return burn > 0; } }
        public bool Poisoned { get { return poison > 0; } }
        /// <summary>Loses power armor points a second for a while. More of it lasts longer, it does not add up.</summary>
        public void Poison(Vehicle by, float seconds, float power) { if (!Alive || by != null && by.team == team) return; poison = Mathf.Max(poison, seconds); poisonPower = power; poisoner = by; }
        public bool PourTrail() { return Alive && slick && slick.Pour(); }
        public bool LightOil() { bool lit = Alive && slick && slick.Spark(); if (lit) Net.LitOil(this); return lit; }
        void TickTrail(float dt)
        {
            if (!slick && (mods.oil > 0 || mods.sludge > 0)) slick = Slick.Create(this); if (poison <= 0) return;
            poison -= dt; poisonTick -= dt; poisonFx -= dt; if (poisonFx <= 0) { poisonFx = .07f; var b = rig.bounds.extents; FX.Fume(transform.TransformPoint(Random.Range(-b.x, b.x), Random.Range(.4f, 1.6f), Random.Range(-b.z, b.z)), Random.Range(.8f, 1.5f), .34f, Vector3.up * 1.6f + car.Body.linearVelocity * .4f, .9f); }
            if (poisonTick <= 0) { poisonTick = .4f; Damage(poisonPower * .4f, poisoner, Center, "Toxic sludge", false); }
        }
    }
}
