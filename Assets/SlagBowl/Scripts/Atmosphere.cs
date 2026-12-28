using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlagBowl
{
    /// <summary>The living air of an arena: wind that comes in gusts and carries dust, litter and embers, smoke columns and birds beyond the wall, flags and pyro pots on the stands, and the sound
    /// of the place and its crowd. One gust drives all of it at once. Nothing here has a collider, a light or a shadow, so it never touches the driving or the lighting. How much there is: atmosphere in GameTuning.</summary>
    public class Atmosphere : MonoBehaviour
    {
        const int FxLayer = 1; // TransparentFX: the big screens' camera skips it, so none of this is drawn twice
        Arena arena; LightRig rig; ParticleSystem haze, mote, ember, litter; Vector3 wind, heading, was; float gust = .5f, time, amount, last, fire, startle; readonly List<Pot> pots = new List<Pot>(); readonly List<Bird> birds = new List<Bird>();
        class Pot { public Vector3 at; public float emit, burst, delay; } class Bird { public Transform body, left, right; public float radius, height, angle, speed, beat; public Vector3 mid; }
        static readonly int WindId = Shader.PropertyToID("_FlagWind");
        public Vector3 Wind { get { return wind; } }

        void Start() { Build(); }
        /// <summary>Puts everything up. Called once by Start, or by hand in previews.</summary>
        public void Build()
        {
            if (rig != null) return; arena = GetComponent<Arena>(); rig = arena.rig; amount = Mathf.Clamp(GameTuning.I.atmosphere, 0, 2) * (Perf.Low ? .4f : 1); int id = arena.id; bool storm = rig.haze >= .99f, vale = id == 4; var r = new System.Random(arena.seed * 13 + id + 3); float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
            wind = Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * (id == 0 ? (storm ? 11 : 6.5f) : id == 1 ? 4 : vale ? 2.5f : 3.5f); if (amount <= 0) return; Color dust = Arena.DustColor;

            // sheets of dust or mist that slide over the ground
            Color hc = id == 0 ? dust * 1.05f : id == 1 ? new Color(.72f, .78f, .85f) : new Color(.7f, .7f, .72f); hc.a = id == 0 ? (storm ? .30f : .24f) : id == 1 ? .20f : .13f;
            if (!vale) { haze = Air("Ground haze", "fx_smoke", 160, id == 0 ? 13 : 8, new Vector2(5, 8), new Vector2(9, 19), hc, new Vector4(4, 16, 3.5f, 0)); Spread(haze, new Vector3(120, 1.5f, 120), .25f); Breathe(haze, .7f, 1.35f); var ro = haze.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.12f, .12f); }
            // specks close to the camera: they show the air is there, and stream past when you drive fast
            Color mc = id == 0 ? new Color(1, .93f, .8f, .55f) : vale ? new Color(1, .92f, .55f, .8f) : new Color(.85f, .9f, 1, .4f); mote = Air("Motes", "fx_glow", 420, storm ? 130 : 100, new Vector2(2, 4), vale ? new Vector2(.07f, .15f) : new Vector2(.06f, .14f), mc, new Vector4(1.5f, 4, 0, 1)); Spread(mote, new Vector3(44, 9, 44), .8f); Swirl(mote, 1.1f);
            // paper and scraps, or leaves in the Vale, that tumble along the ground
            litter = Air("Litter", null, 60, vale ? 4 : 5, new Vector2(4, 7), new Vector2(.22f, .5f), Color.white, new Vector4(2, 5, 0, 1), true); Spread(litter, new Vector3(80, 1.2f, 80), .7f); Swirl(litter, 1.6f); var lc = litter.main; lc.startColor = Pick(vale ? new[] { 0x8FA648, 0xC9A23E, 0xE9D7DE } : new[] { 0xD8D2C0, 0xB9A98A, 0x9A8F7C, 0xC46A4A }); lc.gravityModifier = .06f;
            if (!vale) { ember = Air("Drifting embers", "fx_glow", 120, 0, new Vector2(3, 5), new Vector2(.06f, .14f), Color.white, Vector4.zero); var er = ember.GetComponent<ParticleSystemRenderer>(); er.sharedMaterial = Assets.Fx("fx_glow", true, 5); var ec = ember.main; ec.startColor = new Color(1, .42f, .1f); var ee = ember.emission; ee.rateOverTime = (rig.headlights ? 9 : 4) * amount; Spread(ember, new Vector3(80, 7, 80), .5f); Swirl(ember, 1.8f); }

            foreach (var (at, size) in arena.plumes) Plume(at, size, id == 0 ? new Color(.30f, .28f, .27f, .5f) : new Color(.55f, .56f, .58f, .4f));
            if (id != 1 && !vale) { float a = R(0, 6.28f), far = arena.half * 1.42f; for (int i = 0; i < 3; i++) { float t = a + i * R(1.6f, 2.5f); Plume(new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * (far + R(50, 120)) + Vector3.up * 3, R(1.3f, 2), new Color(.13f, .12f, .12f, .62f)); } } // something is always burning out there
            Flags(R); foreach (var s in arena.screenSpots) if (!vale) for (int e = -1; e <= 1; e += 2) pots.Add(new Pot { at = new Vector3(s.at.x, arena.wallTop, s.at.z) + s.rot * new Vector3(e * (s.width * .5f + 2.4f), .1f, 5.6f) }); PotShells();
            if (!rig.Night && !Perf.Low) for (int f = 0; f < 2; f++) Flock(r, id == 1 ? 0xDADFE2 : vale ? 0xE8E4DA : id == 0 ? 0x24211F : 0x59606A);
            // the air is already full when the fight starts
            time = R(0, 50); Follow(true); foreach (var p in new[] { haze, mote, litter, ember }) if (p) { Blow(p); p.Simulate(7, false, true, false); p.Play(); } Sounds();
        }

        // ---- particles
        ParticleSystem Air(string n, string tex, int max, float rate, Vector2 life, Vector2 size, Color c, Vector4 fade, bool sheet = false)
        {
            var go = new GameObject(n) { layer = FxLayer }; go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0; m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y); m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.playOnAwake = false;
            var e = ps.emission; e.rateOverTime = rate * amount; var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(1, .65f), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mat(tex, fade); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 4; r.sortingFudge = 20; // behind the fight's own smoke and fire
            if (sheet) { m.startRotation3D = true; m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Scrap(); r.alignment = ParticleSystemRenderSpace.World; r.enableGPUInstancing = false; var ro = ps.rotationOverLifetime; ro.enabled = true; ro.separateAxes = true; ro.x = new ParticleSystem.MinMaxCurve(-5, 5); ro.y = new ParticleSystem.MinMaxCurve(-3, 3); ro.z = new ParticleSystem.MinMaxCurve(-5, 5); }
            return ps;
        }
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        /// <summary>fade: metres from the camera where it starts and is fully there, height over which it melts into the ground, 1 for things too small to need haze.</summary>
        static Material Mat(string tex, Vector4 fade) { string k = tex + fade; if (mats.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Shader>("Shaders/FxAir")) { name = "air " + k, mainTexture = tex == null ? Texture2D.whiteTexture : Assets.Tex(tex) }; m.SetVector("_Fade", fade); m.SetFloat("_Soft", Perf.Low || fade.z <= 0 ? 0 : 1); mats[k] = m; return m; }
        static void Spread(ParticleSystem ps, Vector3 box, float carry) { var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = box; var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.speedModifierMultiplier = carry; }
        static void Breathe(ParticleSystem ps, float a, float b) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, a, 1, b)); }
        static void Swirl(ParticleSystem ps, float k) { var n = ps.noise; n.enabled = true; n.strength = k; n.frequency = .22f; n.scrollSpeed = .5f; n.quality = ParticleSystemNoiseQuality.Medium; }
        static ParticleSystem.MinMaxGradient Pick(int[] c) { var g = new Gradient { mode = GradientMode.Fixed }; var k = new GradientColorKey[c.Length]; for (int i = 0; i < k.Length; i++) k[i] = new GradientColorKey(District.Rgb(c[i]), (i + 1f) / k.Length); g.SetKeys(k, new[] { new GradientAlphaKey(1, 0) }); return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor }; }
        static Mesh scrap;
        static Mesh Scrap() { if (scrap) return scrap; scrap = new Mesh { name = "Scrap", vertices = new[] { new Vector3(-.5f, 0, -.35f), new Vector3(.5f, .12f, -.35f), new Vector3(.5f, .12f, .35f), new Vector3(-.5f, 0, .35f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; scrap.RecalculateNormals(); return scrap; }
        /// <summary>The wind in a system: the same for all of them, scaled by how easily each is carried (its speed modifier).</summary>
        void Blow(ParticleSystem ps) { if (!ps) return; var v = ps.velocityOverLifetime; var w = wind * (.45f + gust); float up = ps == ember ? 1.6f : ps == mote ? .15f : 0; v.x = w.x; v.y = up; v.z = w.z; }

        /// <summary>A column of smoke far beyond the wall that leans with the wind.</summary>
        void Plume(Vector3 at, float s, Color c)
        {
            var ps = Air("Smoke column", "fx_smoke", 70, 0, new Vector2(24, 32), new Vector2(9 * s, 14 * s), c, new Vector4(20, 60, 0, 0)); ps.transform.localPosition = at; var e = ps.emission; e.rateOverTime = 1.7f; var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1.6f * s; Breathe(ps, .35f, 3.4f); var fc = ps.colorOverLifetime; var fg = new Gradient(); fg.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .03f), new GradientAlphaKey(.75f, .45f), new GradientAlphaKey(0, 1) }); fc.color = fg; var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; var w = wind * .55f; v.x = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, w.x * .3f, 1, w.x * 1.4f)); v.y = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 5.5f * s, 1, 2.4f * s)); v.z = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, w.z * .3f, 1, w.z * 1.4f)); var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.08f, .08f); var r = ps.GetComponent<ParticleSystemRenderer>(); r.sortMode = ParticleSystemSortMode.OldestInFront; r.sortingFudge = 60; ps.Simulate(32, false, true, false); ps.Play();
        }

        // ---- on the stands
        void Flags(System.Func<float, float, float> R)
        {
            if (arena.flagpoles.Count == 0) return; int[] tint = arena.id == 4 ? new[] { 0x8E3A2E, 0xE0C878, 0x3F6A4A } : new[] { 0xC4402E, 0xE0962E, 0xE6E0D0, 0x2F6F86 }; var v = new List<Vector3>(); var k = new List<Vector4>(); var c = new List<Color>(); var t = new List<int>(); int n = 0; const int S = 10;
            foreach (var p in arena.flagpoles) { var col = District.Rgb(tint[n++ % tint.Length]); float w = R(5.4f, 6.6f), h = w * .56f, seed = R(0, 20); int o = v.Count; for (int i = 0; i <= S; i++) for (int j = 0; j < 2; j++) { v.Add(p); k.Add(new Vector4(i / (float)S * w, (j == 0 ? -1 : 0) * h * (1 - .12f * i / S), seed, i / (float)S)); c.Add(j == 0 ? col * .86f : col); if (i > 0 && j == 0) { int q = o + i * 2; t.AddRange(new[] { q - 2, q - 1, q, q, q - 1, q + 1 }); } } }
            var m = new Mesh { name = "Flags" }; m.SetVertices(v); m.SetUVs(0, k); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(16); m.bounds = b; var mat = new Material(Resources.Load<Shader>("Shaders/Flag")) { name = "Flags" }; mat.SetFloat("_Lamps", rig.headlights ? .35f : 0); var g = Geo.Obj("Flags", m, mat, transform, Vector3.zero, Quaternion.identity); g.layer = FxLayer; var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; g.AddComponent<DistrictMesh>().mesh = m; var d = wind.normalized; Shader.SetGlobalVector(WindId, new Vector4(d.x, d.z, .6f, 0));
        }
        void PotShells() { foreach (var p in pots) { var g = Geo.Obj("Pyro pot", Geo.Cylinder(.55f, 1.3f, 10, .85f), Assets.Flat(District.Steel), transform, p.at + Vector3.up * .65f, Quaternion.identity); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; p.at += Vector3.up * 1.2f; } }
        /// <summary>The pots burn low all the time and fire a jet each, one after another round the ring, when the crowd goes wild.</summary>
        void Pots(float dt)
        {
            bool hush = Highlights.Hush; Highlights.Hush = true; // scenery, not part of a replay
            for (int i = 0; i < pots.Count; i++)
            {
                var p = pots[i]; if (p.delay > 0) { p.delay -= dt; if (p.delay <= 0) p.burst = .55f; } if (p.burst > 0) p.burst -= dt; bool jet = p.burst > 0; p.emit += dt * (jet ? 40 : 7) * Mathf.Min(1, amount);
                while (p.emit > 1) { p.emit--; if (jet) FX.Flame(p.at, Random.Range(2.4f, 3.6f), new Vector3(wind.x * .25f, Random.Range(13f, 21), wind.z * .25f), .55f, false, Vector3.up * 9); else FX.Flame(p.at, Random.Range(1.5f, 2.3f), Vector3.up * 2 + wind * .1f, .6f); }
            }
            Highlights.Hush = hush;
        }

        // ---- birds
        void Flock(System.Random r, int rgb)
        {
            float R(float a, float b) { return a + (float)r.NextDouble() * (b - a); } var mid = Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * arena.half * R(.2f, .7f); float dir = r.Next(2) == 0 ? 1 : -1, rad = R(28, 55), h = R(38, 58), a0 = R(0, 6.28f), s = arena.id == 0 ? 1.5f : 1.15f; var mat = Assets.Flat(rgb);
            for (int i = 0; i < 7; i++)
            {
                var g = new GameObject("Bird") { layer = FxLayer }.transform; g.SetParent(transform, false); g.localScale = Vector3.one * s; Transform Bit(string n, Mesh m) { var o = Geo.Obj(n, m, mat, g, Vector3.zero, Quaternion.identity); o.layer = FxLayer; var mr = o.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; return o.transform; } if (!wing) Feathers();
                Bit("Body", body); birds.Add(new Bird { body = g, right = Bit("Wing", wing), left = Bit("Wing", wingL), mid = mid, radius = rad + R(-9, 9), height = h + R(-7, 7), angle = a0 + i * R(.10f, .2f), speed = dir * R(8, 10.5f), beat = R(0, 9) });
            }
        }
        static Mesh wing, wingL, body;
        static void Feathers()
        {
            Mesh Two(string n, params Vector3[] v) { var all = new List<Vector3>(v); all.AddRange(v); var t = new List<int>(); for (int i = 1; i < v.Length - 1; i++) { t.AddRange(new[] { 0, i, i + 1, v.Length, v.Length + i + 1, v.Length + i }); } var m = new Mesh { name = n }; m.SetVertices(all); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
            wing = Two("Wing", new Vector3(0, 0, .28f), new Vector3(.75f, .03f, .34f), new Vector3(1.5f, 0, -.12f), new Vector3(.7f, 0, -.2f), new Vector3(0, 0, -.22f)); wingL = Two("Wing", new Vector3(0, 0, .28f), new Vector3(-.75f, .03f, .34f), new Vector3(-1.5f, 0, -.12f), new Vector3(-.7f, 0, -.2f), new Vector3(0, 0, -.22f)); body = Two("Body", new Vector3(0, .02f, .75f), new Vector3(.13f, 0, .25f), new Vector3(.1f, 0, -.4f), new Vector3(.26f, 0, -.85f), new Vector3(-.26f, 0, -.85f), new Vector3(-.1f, 0, -.4f), new Vector3(-.13f, 0, .25f));
        }
        void Fly(float dt)
        {
            startle = Mathf.MoveTowards(startle, 0, dt * .16f); foreach (var b in birds)
            {   // they glide in a wide circle, beating now and then; a big blast sends them up and away
                b.angle += dt * b.speed * (1 + startle * 1.2f) / b.radius; float up = Mathf.SmoothStep(0, 1, startle), rad = b.radius * (1 + up * .5f); var o = new Vector3(Mathf.Cos(b.angle), 0, Mathf.Sin(b.angle)); float flap = Mathf.Clamp01(Mathf.Sin(time * .7f + b.beat) * 2 + startle * 3); b.beat += dt * startle * 2; float w = Mathf.Lerp(9, Mathf.Sin(time * 11 + b.beat * 5) * 38, flap);
                b.body.localPosition = b.mid + o * rad + Vector3.up * (b.height + up * 16 + Mathf.Sin(time * .5f + b.beat) * 2.5f); float s = Mathf.Sign(b.speed); b.body.localRotation = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x) * s) * Quaternion.Euler(0, 0, s * 16); b.right.localRotation = Quaternion.Euler(0, 0, w); b.left.localRotation = Quaternion.Euler(0, 0, -w);
            }
        }

        // ---- sound
        AudioSource bed, murmur, roar, voices; float hush, nextCheer; bool lost;
        void Sounds()
        {
            AudioSource Src(string clip) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.volume = 0; s.priority = 40; if (clip == null) return s; s.clip = Assets.Sfx(clip); s.loop = true; if (s.clip) { s.time = Random.value * s.clip.length * .9f; s.Play(); } return s; }
            bed = Src(arena.id == 0 ? "amb_yard" : arena.id == 1 ? "amb_pier" : arena.id == 4 ? "amb_vale" : "amb_city"); murmur = Src("amb_crowd"); roar = Src("amb_crowd_roar"); voices = Src(null); voices.volume = 1;
        }
        /// <summary>How loud the place is right now: full in a fight, low behind the menu, silent in cutscenes and on the map.</summary>
        static float Loud() { var G = GameManager.I; if (!G || Intro.Live) return 0; switch (G.phase) { case GameManager.Phase.Intro: case GameManager.Phase.Fight: case GameManager.Phase.Cleared: return 1; case GameManager.Phase.Over: return .55f; case GameManager.Phase.Menu: return .3f; default: return 0; } }
        void Hear(float dt)
        {
            if (!bed) return; var T = GameTuning.I; float real = Mathf.Min(Time.unscaledDeltaTime, .1f), wild = Crowd.Wild, fans = arena.Fans > 0 ? 1 : 0; hush = Mathf.MoveTowards(hush, Loud(), real * .9f); float bV = hush * T.ambienceVolume, cV = hush * T.crowdVolume * fans;
            bed.volume = bV * (.55f + .45f * gust); murmur.volume = cV * (.6f - .25f * wild); roar.volume = cV * 1.1f * Mathf.Pow(wild, 1.4f); float p = AudioMan.Warp; bed.pitch = p * (.96f + .08f * gust); murmur.pitch = p; roar.pitch = p * (.97f + .05f * wild); voices.pitch = p;
            if (wild > last + .25f && nextCheer <= 0 && hush > .5f) { nextCheer = 2.6f; int k = Random.Range(1, 4); Shout("crowd_cheer" + (k > 1 ? "_" + k : ""), cV * .9f); } nextCheer -= dt;
            bool over = GameManager.I && GameManager.I.phase == GameManager.Phase.Over; if (over && !lost && hush > .3f) Shout("crowd_groan", T.crowdVolume * fans); lost = over;
        }
        void Shout(string n, float vol) { var c = Assets.Sfx(n); if (c) voices.PlayOneShot(c, Mathf.Clamp01(vol)); }

        /// <summary>Keeps the box of air around the camera, a little ahead of where it is going.</summary>
        void Follow(bool snap)
        {
            var c = ChaseCamera.I; if (!c) return; Vector3 p = c.transform.position, f = c.transform.forward; if (snap) { was = p; heading = Vector3.zero; } float dt = Time.deltaTime; if (dt > 0) { var v = (p - was) / dt; v.y = 0; heading = v.sqrMagnitude > 120 * 120 ? Vector3.zero : Vector3.Lerp(heading, v, 1 - Mathf.Exp(-dt * 5)); } was = p;
            Around(p, f);
        }
        /// <summary>Centres the air on what this view can see.</summary>
        public void Around(Vector3 p, Vector3 f)
        {
            var flat = new Vector3(f.x, 0, f.z).normalized; float down = f.y < -.05f ? Mathf.Min(120, p.y / -f.y) : 40; var look = p + f * Mathf.Min(down, 45 + p.y); look.y = 0; if (p.y < 20) look = new Vector3(p.x, 0, p.z) + flat * 38; look += heading * .8f; var up = wind * -1.5f;
            if (haze) haze.transform.position = look + up + Vector3.up * 1.1f; if (litter) litter.transform.position = look * .5f + new Vector3(p.x, 0, p.z) * .5f + up + Vector3.up * .9f; if (ember) ember.transform.position = look + up + Vector3.up * 4; if (mote) mote.transform.position = p + flat * 13 + heading * .55f + Vector3.up * Mathf.Max(0, 1.5f - p.y * .1f);
        }

        void Update() { Step(Time.deltaTime); Follow(false); }
        /// <summary>One frame of weather.</summary>
        public void Step(float dt)
        {
            if (rig == null || amount <= 0 || dt <= 0) return; time += dt; float g = Mathf.PerlinNoise(time * .11f, 3.3f) * .7f + Mathf.PerlinNoise(time * .37f, 9.1f) * .3f; gust = Mathf.Clamp01((g - .28f) * 2.1f); Blow(haze); Blow(mote); Blow(litter); Blow(ember);
            if (haze) { var e = haze.emission; e.rateOverTimeMultiplier = (arena.id == 0 ? 13 : 8) * amount * (.45f + .9f * gust); } var d = wind.normalized; Shader.SetGlobalVector(WindId, new Vector4(d.x, d.z, gust, 0));
            float wild = Crowd.Wild; if (wild > last + .25f) { startle = 1; if (wild > .6f && fire <= 0) { fire = 5; for (int i = 0; i < pots.Count; i++) pots[i].delay = .08f + i * .09f; } } fire -= dt; Hear(dt); last = wild; Pots(dt); if (birds.Count > 0) Fly(dt);
        }
    }

    public partial class Arena
    {
        /// <summary>Filled in while the arena is built, for Atmosphere: chimneys and funnels that smoke (with their size), and the tops of the flagpoles.</summary>
        [System.NonSerialized] public readonly List<(Vector3 at, float size)> plumes = new List<(Vector3, float)>(); [System.NonSerialized] public readonly List<Vector3> flagpoles = new List<Vector3>(); [System.NonSerialized] public float wallTop;
    }
}
