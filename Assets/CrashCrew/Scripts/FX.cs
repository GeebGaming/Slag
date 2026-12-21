using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CrashCrew
{
    /// <summary>World-space particle systems shared by the whole game, so explosions cost no instantiation.</summary>
    public class FX : MonoBehaviour
    {
        static FX I;
        ParticleSystem fire, smoke, spark, ring, dust, flash, tracer, chunk, ember, scorch, hot; Volume blast; float punch, tired;
        struct Meteor { public Vector3 p, v; public float t, size, fx; } readonly System.Collections.Generic.List<Meteor> meteors = new System.Collections.Generic.List<Meteor>(); readonly System.Collections.Generic.List<(float at, Vector3 p, float r)> later = new System.Collections.Generic.List<(float, Vector3, float)>(); readonly System.Collections.Generic.List<(float until, Vector3 p, float r)> burning = new System.Collections.Generic.List<(float, Vector3, float)>();
        Light[] lights; float[] lightTtl; int nextLight;

        public static void Create() { if (I == null) I = new GameObject("FX").AddComponent<FX>(); }

        void Awake()
        {
            I = this;
            fire = Puff("Fire", Assets.Puff(5), 2200, .5f, 1, 0, Color.white, Color.white, Color.white);
            smoke = Puff("Smoke", Assets.Puff(0), 1500, .45f, 1, -.12f, Color.white, Color.white, Color.white);
            dust = Puff("Dust", Assets.Puff(0), 800, .4f, 1, 0, Color.white, Color.white, Color.white);
            flash = Make("Flash", Assets.Fx("fx_flash", true, 4), 300, 1, .6f, 0, Color.white, Color.white, Color.white);
            ring = Make("Ring", Assets.Fx("fx_ring", true, 2), 100, .15f, 1, 0, Color.white, Color.white, Color.white, ParticleSystemRenderMode.HorizontalBillboard);
            spark = Make("Spark", Assets.Fx("fx_spark", true, 4), 2500, 1, .3f, 1.1f, new Color(1, .9f, .6f), new Color(1, .6f, .2f), new Color(1, .25f, .05f), ParticleSystemRenderMode.Stretch);
            var sr = spark.GetComponent<ParticleSystemRenderer>(); sr.lengthScale = 1; sr.velocityScale = .045f;
            tracer = Make("Tracer", Assets.Fx("fx_spark", true, 5), 800, 1, 1, 0, Color.white, Color.white, Color.white, ParticleSystemRenderMode.Stretch);
            var tr = tracer.GetComponent<ParticleSystemRenderer>(); tr.lengthScale = 1; tr.velocityScale = .022f;
            chunk = Make("Chunk", Assets.Flat(0x2A3442), 600, 1, .9f, 1.5f, Color.white, Color.white, Color.white, ParticleSystemRenderMode.Mesh);
            var cr = chunk.GetComponent<ParticleSystemRenderer>(); cr.mesh = Geo.Box(Vector3.one); cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var rot = chunk.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = 6; rot.y = 4; rot.z = 5;
            ember = Make("Ember", Assets.Fx("fx_glow", true, 7), 2500, 1, .2f, .22f, new Color(1, .85f, .5f), new Color(1, .42f, .1f), new Color(.9f, .12f, .02f)); var ns = ember.noise; ns.enabled = true; ns.strength = 2.6f; ns.frequency = .35f; ns.scrollSpeed = .6f;
            scorch = Make("Scorch", Assets.Fx("fx_scorch", false), 120, 1, 1, 0, Color.white, Color.white, Color.white, ParticleSystemRenderMode.HorizontalBillboard); hot = Make("Hot ground", Assets.Fx("fx_glow", true, 5), 80, 1, .8f, 0, new Color(1, .55f, .2f), new Color(1, .25f, .05f), new Color(.6f, .05f, 0), ParticleSystemRenderMode.HorizontalBillboard);
            blast = gameObject.AddComponent<Volume>(); blast.isGlobal = true; blast.priority = 15; blast.weight = 0; var vp = ScriptableObject.CreateInstance<VolumeProfile>(); blast.sharedProfile = vp; var bl = vp.Add<Bloom>(false); bl.intensity.Override(.6f); bl.scatter.Override(.76f); vp.Add<ColorAdjustments>(false).postExposure.Override(.28f);
            lights = new Light[8]; lightTtl = new float[8];
            for (int i = 0; i < 8; i++)
            {
                var l = new GameObject("FxLight").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Point; l.range = 24; l.shadows = LightShadows.None; l.enabled = false; lights[i] = l;
            }
        }

        /// <summary>Soft clouds that swell quickly, then spread and thin out.</summary>
        ParticleSystem Puff(string n, Material m, int max, float s0, float peak, float grav, Color a, Color b, Color c)
        {
            var ps = Make(n, m, max, s0, peak, grav, a, b, c, ParticleSystemRenderMode.Mesh); var sz = ps.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, s0 * .55f), new Keyframe(.25f, peak * .78f), new Keyframe(1, peak * 1.12f))); var col = ps.colorOverLifetime; col.enabled = true;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.mesh = Geo.Puff(); r.enableGPUInstancing = false; r.alignment = ParticleSystemRenderSpace.World; r.sortMode = ParticleSystemSortMode.Distance; var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = .8f; rot.y = 1.1f; rot.z = .6f; puffs.Add(ps); return ps;
        }
        readonly System.Collections.Generic.HashSet<ParticleSystem> puffs = new System.Collections.Generic.HashSet<ParticleSystem>();

        ParticleSystem Make(string n, Material m, int max, float s0, float s1, float grav, Color a, Color b, Color c, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = grav; main.startSpeed = 0; main.startRotation3D = mode == ParticleSystemRenderMode.Mesh;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, s0, 0, (s1 - s0) * 2.2f), new Keyframe(1, s1, 0, 0)));
            var col = ps.colorOverLifetime; col.enabled = mode != ParticleSystemRenderMode.Mesh;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, .4f), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.85f, .35f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.renderMode = mode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 3;
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 p, Vector3 v, float size, float life, Color c, bool spin = true)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = c };
            if (I.puffs.Contains(ps)) e.rotation3D = Random.insideUnitSphere * 180; else if (spin) e.rotation = Random.value * 360;
            ps.Emit(e, 1);
        }

        /// <summary>A bright additive sprite that can never blind the player: it shrinks and dims close to the camera, and slow motion does not stretch it.</summary>
        static void Glare(Vector3 p, Vector3 v, float size, float life, Color c)
        {
            float d = ChaseCamera.I ? Vector3.Distance(p, ChaseCamera.I.transform.position) : 50, k = Mathf.Clamp01((d - 2) / 22); c *= Mathf.Lerp(.3f, 1, k); c.a = 1; Emit(I.flash, p, v, Mathf.Min(size, d * Mathf.Lerp(.22f, .6f, k)), life * Mathf.Clamp(Time.timeScale, .1f, 1), c);
        }

        static void Flash(Vector3 p, Color c, float power, float range, float ttl, float lift = 1)
        {
            int i = I.nextLight = (I.nextLight + 1) % I.lights.Length; var l = I.lights[i];
            l.transform.position = p + Vector3.up * lift; l.color = c; l.intensity = power; l.range = range; l.enabled = true; I.lightTtl[i] = ttl;
        }

        void Update()
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (!lights[i].enabled) continue;
                lightTtl[i] -= Time.unscaledDeltaTime; lights[i].intensity *= Mathf.Exp(-Time.unscaledDeltaTime * (lights[i].range > 30 ? 3.4f : 9)) * Random.Range(.93f, 1.05f);
                if (lightTtl[i] <= 0) lights[i].enabled = false;
            }
            float dt = Time.deltaTime, real = Time.unscaledDeltaTime; punch = Mathf.MoveTowards(punch * Mathf.Exp(-real * 6), 0, real * .05f); tired = Mathf.MoveTowards(tired, 0, real * .6f); blast.weight = punch;
            for (int i = meteors.Count - 1; i >= 0; i--)
            {   // burning wreckage that leaves its own trail
                var m = meteors[i]; m.v += Vector3.down * 20 * dt; m.p += m.v * dt; m.t -= dt; m.fx -= dt; if (m.p.y < .15f) { if (m.v.y < -7) { m.v = new Vector3(m.v.x * .5f, -m.v.y * .3f, m.v.z * .5f); Sparks(m.p, Vector3.up, 6, 8); } else { m.v = Vector3.zero; } m.p.y = .15f; }
                while (m.fx <= 0) { m.fx += .03f; float k = Mathf.Clamp01(m.t); Emit(fire, m.p, Vector3.up * 1.2f, m.size * (.5f + k) * Random.Range(.8f, 1.2f), .42f, Color.white); if (Random.value < .25f) Emit(smoke, m.p, Vector3.up * 2, m.size * 1.5f, 1.1f, new Color(.13f, .12f, .12f, .5f)); } if (m.t <= 0) meteors.RemoveAt(i); else meteors[i] = m;
            }
            for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].at) { var l = later[i]; later.RemoveAt(i); Fireball(l.p, l.r, false); AudioMan.Play("explosion", l.p, .5f, Random.Range(1.1f, 1.35f), 110); }
            for (int i = burning.Count - 1; i >= 0; i--) { var b = burning[i]; if (Time.time > b.until) { burning.RemoveAt(i); continue; } if (Random.value < dt * 24) { var o = Random.insideUnitCircle * b.r; float left = Mathf.Clamp01(b.until - Time.time); Flame(b.p + new Vector3(o.x, .2f, o.y), Random.Range(.7f, 1.5f) * (.4f + left * .6f), Vector3.up * 3, .6f); } }
        }

        /// <summary>Everything that blows up comes through here. r is roughly the blast radius in metres.</summary>
        public static void Explosion(Vector3 p, float r, string sfx = "explosion", float vol = 1)
        {
            if (I == null) return; float q = Mathf.Clamp(r / 6f, .25f, 2.4f); Fireball(p, r, true);
            if (r > 5) for (int i = 0; i < Mathf.RoundToInt(2 * q); i++) { var o = Random.insideUnitSphere * r * .6f; o.y = Mathf.Abs(o.y) * .6f + .5f; I.later.Add((Time.time + Random.Range(.12f, .5f), p + o, r * Random.Range(.3f, .5f))); }
            if (sfx != null) AudioMan.Play(sfx, p, vol, Random.Range(.88f, 1.12f), 160); if (r > 5 && sfx != null) AudioMan.Play("rumble", p, Mathf.Min(1, .45f * q), Random.Range(.9f, 1.1f), 220); ChaseCamera.Shake(p, q * 1.25f);
        }

        static void Fireball(Vector3 p, float r, bool full)
        {
            float q = Mathf.Clamp(r / 6f, .2f, 2.4f); bool big = r > 3.5f && full; float near = ChaseCamera.I ? Mathf.Clamp01(1 - Vector3.Distance(p, ChaseCamera.I.transform.position) / (30 + r * 7)) : 0;
            // the flash: one blinding frame, then a hot core
            Glare(p, Vector3.zero, r * 3.4f, .07f, new Color(1, .6f, .28f)); Glare(p, Vector3.zero, r * 2.2f, .22f, new Color(.8f, .3f, .08f)); if (full) { I.punch = Mathf.Max(I.punch, near * Mathf.Min(1, q * .75f) * (1 - I.tired)); I.tired = Mathf.Min(.85f, I.tired + near * .4f); }
            for (int i = 0; i < 9 * q + 3; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y); Emit(I.fire, p + d * r * .22f, d * r * 2.1f, r * Random.Range(.45f, .8f), Random.Range(.4f, .8f), Color.white); }
            // slower fire that rolls upward and turns to soot
            for (int i = 0; i < 9 * q; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * .6f; Emit(I.fire, p + d * r * .4f + Vector3.up * r * .1f, d * r * .6f + Vector3.up * r * Random.Range(.35f, .95f), r * Random.Range(.5f, .95f), Random.Range(1f, 2f), Color.white); }
            for (int i = 0; i < 7 * q; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + .3f; float g = Random.Range(.05f, .17f); Emit(I.smoke, p + d * r * .45f, d * r * .45f + Vector3.up * r * Random.Range(.25f, .6f), r * Random.Range(.7f, 1.2f), Random.Range(1.8f, 3.6f), new Color(g, g * .96f, g * .92f, .85f)); }
            for (int i = 0; i < 22 * q + 5; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Emit(I.spark, p, d * Random.Range(12, 42), Random.Range(.14f, .34f), Random.Range(.35f, 1), Color.white, false); }
            for (int i = 0; i < 26 * q; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + .25f; Emit(I.ember, p + d * r * .3f, d * Random.Range(5, 15), Random.Range(.1f, .26f), Random.Range(1.2f, 3.2f), Color.white, false); }
            Flash(p, new Color(1, .58f, .24f), (full ? 420 : 150) * Mathf.Min(q, 1.5f), 31 + r * 4, 1.3f, 1 + r * .45f); if (!big) return;
            bool floor = Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var h, r * .8f + 1, Layers.World, QueryTriggerInteraction.Ignore); Emit(I.ring, p + Vector3.up * .3f, Vector3.zero, r * 4.2f, .42f, new Color(1, .42f, .14f, .5f)); Emit(I.ring, p + Vector3.up * .3f, Vector3.zero, r * 2.4f, .26f, new Color(1, .6f, .3f, .7f));
            if (floor)
            {   // blast wave kicks up dust, and the ground stays hot for a while
                for (int i = 0; i < 16; i++) { float a = i / 16f * 6.2832f + Random.value * .3f; var d = new Vector3(Mathf.Cos(a), .06f, Mathf.Sin(a)); var c = Arena.DustColor; c.a = .5f; Emit(I.dust, h.point + d * r * .5f + Vector3.up * .5f, d * r * Random.Range(1.9f, 2.8f), r * Random.Range(.35f, .55f), Random.Range(.6f, 1.1f), c); }
                Emit(I.scorch, h.point + Vector3.up * Random.Range(.04f, .07f), Vector3.zero, r * 1.5f, 16, new Color(.02f, .018f, .016f, .85f)); Emit(I.hot, h.point + Vector3.up * .09f, Vector3.zero, r * 1.5f, 2.6f, new Color(1, .5f, .2f, .75f)); if (I.burning.Count < 14) I.burning.Add((Time.time + Random.Range(1.8f, 3.4f), h.point, r * .42f));
            }
            for (int i = 0; i < 8 * q; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) + .6f; Chunk(p, d * Random.Range(6, 19)); }
            for (int i = 0; i < 3 * q && I.meteors.Count < 26; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) + .7f; I.meteors.Add(new Meteor { p = p, v = d.normalized * Random.Range(11, 23), t = Random.Range(1, 2.2f), size = Random.Range(.35f, .75f) }); }
        }

        /// <summary>A burst of light with no fire.</summary>
        public static void Flare(Vector3 p, Color c, float power, float range) { if (I == null) return; float d = ChaseCamera.I ? Vector3.Distance(p, ChaseCamera.I.transform.position) : 50; Flash(p - Vector3.up, c, power * Mathf.Lerp(.25f, .8f, d / 20), range, .35f); Glare(p, Vector3.zero, range * .09f, .1f, c); }
        public static void Mote(Vector3 p, Vector3 v, Color c, float life) { if (I != null) Emit(I.spark, p, v, .3f, life, c, false); }

        static void Chunk(Vector3 p, Vector3 v)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize3D = new Vector3(Random.Range(.1f, .5f), Random.Range(.05f, .2f), Random.Range(.1f, .5f)), startLifetime = Random.Range(.9f, 1.8f), rotation3D = Random.insideUnitSphere * 180, startColor = Color.white };
            I.chunk.Emit(e, 1);
        }

        public static void Muzzle(Vector3 p, Vector3 dir, float size)
        {
            if (I == null) return;
            Glare(p + dir * size * .25f, Vector3.zero, size * Random.Range(.8f, 1.2f), .06f, new Color(1, .8f, .45f));
            if (size > 1.5f) { for (int i = 0; i < 5; i++) Emit(I.smoke, p, dir * Random.Range(2, 8) + Random.insideUnitSphere, size * .5f, Random.Range(.4f, .9f), new Color(.6f, .58f, .55f, .4f)); Flash(p, new Color(1, .7f, .35f), 25 * size, 12, .15f); }
        }

        public static void Tracer(Vector3 a, Vector3 b, Color c, float size = .28f)
        {
            if (I == null) return;
            float d = Vector3.Distance(a, b); if (d < 1) return;
            Emit(I.tracer, a, (b - a) / d * 260, size, d / 260, c, false);
        }

        public static void Bolt(Vector3 a, Vector3 b)
        {
            if (I == null) return; Vector3 p = a; int n = 7; for (int i = 1; i <= n; i++) { var q = Vector3.Lerp(a, b, i / (float)n) + (i < n ? Random.insideUnitSphere * 1.1f : Vector3.zero); float d = Vector3.Distance(p, q); for (int k = 0; k < 4; k++) Emit(I.spark, Vector3.Lerp(p, q, k / 4f), (q - p) * 2, .45f, .2f, new Color(.4f, .75f, 1), false); p = q; }
            Glare(b, Vector3.zero, 3, .1f, new Color(.5f, .8f, 1));
        }

        public static void Sparks(Vector3 p, Vector3 n, int count, float speed = 9)
        {
            if (I == null) return;
            for (int i = 0; i < count; i++) Emit(I.spark, p, (n + Random.insideUnitSphere) * Random.Range(.4f, 1) * speed, Random.Range(.08f, .18f), Random.Range(.15f, .45f), Color.white, false);
        }

        public static void Dust(Vector3 p, int count, float size)
        {
            if (I == null) return; Color c = Arena.DustColor;
            for (int i = 0; i < count; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * .4f; c.a = .4f; Emit(I.dust, p + d, d * 5, size * Random.Range(.7f, 1.3f), Random.Range(.5f, 1.1f), c); }
        }

        public static void TireSmoke(Vector3 p)
        {
            if (I == null) return; Color c = Color.Lerp(Arena.DustColor, Color.white, .3f); c.a = .3f;
            Emit(I.dust, p + Random.insideUnitSphere * .2f, Vector3.up * .9f + Random.insideUnitSphere * .8f, Random.Range(.9f, 1.6f), Random.Range(.5f, 1.1f), c);
        }

        public static void Smoke(Vector3 p, float size, float grey, float alpha, Vector3 v, float life = 1.1f)
        {
            if (I != null) Emit(I.smoke, p, v + Random.insideUnitSphere * .5f, size, life * Random.Range(.8f, 1.2f), new Color(grey, grey, grey, alpha));
        }

        public static void Flame(Vector3 p, float size, Vector3 v, float life = .45f, bool blue = false)
        {
            if (I != null) { if (blue) Glare(p, v + Random.insideUnitSphere * .6f, size, life * Random.Range(.7f, 1.2f), new Color(.35f, .65f, 1)); else Emit(I.fire, p, v + Random.insideUnitSphere * .6f, size, life * Random.Range(.7f, 1.2f), Color.white); }
        }

        public static void Ring(Vector3 p, float size, Color c, float life = .5f) { if (I != null) Emit(I.ring, p + Vector3.up * .25f, Vector3.zero, size, life, c); }
        public static void Glow(Vector3 p, Color c, int n) { if (I != null) for (int i = 0; i < n; i++) Emit(I.spark, p + Random.insideUnitSphere * 1.4f, Vector3.up * Random.Range(3, 8), .25f, Random.Range(.4f, .9f), c, false); }

        public static void Clear() { if (I != null) { foreach (var p in I.GetComponentsInChildren<ParticleSystem>()) p.Clear(); I.meteors.Clear(); I.later.Clear(); I.burning.Clear(); I.punch = I.tired = 0; I.blast.weight = 0; foreach (var l in I.lights) l.enabled = false; } }
    }

    /// <summary>Pooled 3D one-shots plus cross-faded music.</summary>
    public class AudioMan : MonoBehaviour
    {
        static AudioMan I; AudioSource[] pool; float[] basePitch; int next; public static float Warp = 1; AudioSource ui, music; string track;
        public static float MusicVol { get { return PlayerPrefs.GetFloat("music", .55f); } set { PlayerPrefs.SetFloat("music", value); } }
        public static float MasterVol { get { return PlayerPrefs.GetFloat("master", .8f); } set { PlayerPrefs.SetFloat("master", value); AudioListener.volume = value; } }

        public static void Create() { if (I == null) I = new GameObject("Audio").AddComponent<AudioMan>(); }
        void Awake()
        {
            I = this; AudioListener.volume = MasterVol; pool = new AudioSource[28]; basePitch = new float[28];
            for (int i = 0; i < pool.Length; i++) { pool[i] = Src(1); pool[i].minDistance = 9; pool[i].rolloffMode = AudioRolloffMode.Linear; pool[i].dopplerLevel = 0; }
            ui = Src(0); ui.ignoreListenerPause = true; music = Src(0); music.loop = true; music.ignoreListenerPause = true;
        }
        AudioSource Src(float blend) { var g = new GameObject("src"); g.transform.SetParent(transform); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = blend; return s; }
        void Update() { music.pitch = Mathf.Lerp(.72f, 1, (Warp - .5f) * 2); for (int i = 0; i < pool.Length; i++) if (pool[i].isPlaying) pool[i].pitch = basePitch[i] * Warp; music.volume = Mathf.MoveTowards(music.volume, MusicVol * .6f, Time.unscaledDeltaTime); }

        public static void Play(string n, Vector3 p, float vol = 1, float pitch = 1, float range = 95)
        {
            if (I == null) return; var c = Assets.Sfx(n); if (c == null) return;
            var s = I.pool[I.next = (I.next + 1) % I.pool.Length];
            s.Stop(); s.transform.position = p; s.clip = c; s.volume = vol; I.basePitch[I.next] = pitch; s.pitch = pitch * Warp; s.maxDistance = range; s.Play();
        }
        public static void UI(string n, float vol = .7f) { if (I == null) return; var c = Assets.Sfx(n); if (c != null) I.ui.PlayOneShot(c, vol); }
        public static void Music(string n)
        {
            if (I == null || I.track == n) return; I.track = n; I.music.clip = Assets.Sfx(n); I.music.volume = 0; if (I.music.clip) I.music.Play();
        }
        public static AudioSource Loop(GameObject go, string n, float range = 60)
        {
            var s = go.AddComponent<AudioSource>(); s.clip = Assets.Sfx(n); s.loop = true; s.spatialBlend = 1; s.minDistance = 6; s.maxDistance = range; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = .3f; s.volume = 0; s.Play(); s.time = Random.value * .9f; return s;
        }
    }

    public class ChaseCamera : MonoBehaviour
    {
        public static ChaseCamera I; public Camera cam; public Vehicle target; public bool lookBack;
        float shake, fov = 62, seat, cine; bool shooting; Vector3 side, other; [System.NonSerialized] public Vector3 heading = Vector3.forward; float shotDist;
        /// <summary>How far the dodge shot has taken over from the normal view, 0 to 1.</summary>
        public float Cine { get { return Mathf.SmoothStep(0, 1, cine); } }
        Vector3 dir = Vector3.forward, vel, smoothPos;
        public static float ShakeScale { get { return PlayerPrefs.GetFloat("shake", 1); } set { PlayerPrefs.SetFloat("shake", value); } }

        void Awake() { I = this; cam = GetComponent<Camera>(); }
        public static void Shake(Vector3 p, float amt) { if (I != null) I.shake = Mathf.Min(1.6f, I.shake + amt * Mathf.Clamp01(1 - Vector3.Distance(p, I.transform.position) / 50)); }
        public static void Kick(float a) { if (I != null) I.shake = Mathf.Min(1.6f, I.shake + a); }

        float Zoom() { return target.current == (int)WeaponId.Cannon ? 20 : target.current == (int)WeaponId.Railgun ? 27 : target.current == (int)WeaponId.Flamer ? 2 : target.current == (int)WeaponId.MissileRack ? 6 : 10; }

        public void Snap()
        {
            if (target == null) return; dir = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up).normalized; smoothPos = target.transform.position; LateUpdate();
        }

        /// <summary>Picks the side to film a dodge from: square to the line between the cars, near where the view already is, with nothing in the way.</summary>
        public static Vector3 PickSide(Vector3 a, Vector3 b, Vector3 eye)
        {
            var mid = (a + b) / 2; var line = Vector3.ProjectOnPlane(b - a, Vector3.up).normalized; var near = Vector3.ProjectOnPlane(eye - mid, Vector3.up).normalized; Vector3 best = Vector3.up; float top = -99;
            for (int p = 0; p < 2; p++) for (int i = 0; i < 16; i++)
            {
                var flat = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward; float pitch = p == 0 ? 24 : 52; var d = flat * Mathf.Cos(pitch * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(pitch * Mathf.Deg2Rad); var at = mid + d * 19;
                float s = (1 - Mathf.Abs(Vector3.Dot(flat, line))) + Vector3.Dot(flat, near) * .55f - p * .7f; if (Blocked(a, at)) s -= 3; if (Blocked(b, at)) s -= 3; if (s > top) { top = s; best = d; }
            }
            return best;
        }
        static bool Blocked(Vector3 a, Vector3 b) { a += Vector3.up * .8f; return Physics.SphereCast(a, .5f, (b - a).normalized, out _, (b - a).magnitude, Layers.World, QueryTriggerInteraction.Ignore); }

        /// <summary>Distance back along d, from the middle of both cars, that keeps both whole cars in the picture.</summary>
        public static float FitBoth(Vector3 a, Vector3 b, Vector3 d, float fov, float aspect)
        {
            var q = Quaternion.Inverse(Quaternion.LookRotation(-d)); float th = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), far = 13; var mid = (a + b) / 2;
            foreach (var p in new[] { a, b }) { var l = q * (p - mid); far = Mathf.Max(far, (Mathf.Abs(l.x) + 4.8f) / (th * aspect) - l.z, (Mathf.Abs(l.y) + 4.2f) / th - l.z); }
            return Mathf.Min(far, 42);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime; var body = target.car.Body; Vector3 v = body.linearVelocity; v.y = 0;
            Vector3 f = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up).normalized;
            if (f.sqrMagnitude > .1f)
            {
                var want = v.magnitude > 9 && Vector3.Dot(v, f) > 0 ? (f * 1.7f + v.normalized).normalized : f;
                dir = Vector3.Slerp(dir, want, 1 - Mathf.Exp(-dt * 5.5f));
            }
            float size = target.rig.bounds.size.z / 4.6f;
            float speed01 = Mathf.Clamp01(v.magnitude / 45);
            var d = lookBack ? -dir : dir;
            Vector3 tp = target.transform.position;
            smoothPos = new Vector3(tp.x, Mathf.Lerp(smoothPos.y, tp.y, 1 - Mathf.Exp(-dt * 9)), tp.z);
            Vector3 focus = smoothPos + Vector3.up * (1.9f * size) + d * 4.5f;
            Vector3 pos = smoothPos + Vector3.up * (3.9f * size + .2f) - d * (Mathf.Lerp(8.2f, 9.4f, speed01) * size);
            Vector3 from = smoothPos + Vector3.up * 2.2f, to = pos - from;
            if (Physics.SphereCast(from, .45f, to.normalized, out var h, to.magnitude, Layers.World, QueryTriggerInteraction.Ignore)) pos = from + to.normalized * Mathf.Max(1.5f, h.distance);
            var rot = Quaternion.LookRotation(focus - pos); bool cutNow = seat > .5f != target.manned; seat = target.manned ? 1 : 0;
            if (seat > 0 && target.HasTurret) { float e = Mathf.SmoothStep(0, 1, seat); pos = Vector3.Lerp(pos, target.Eye, e); rot = Quaternion.Slerp(rot, target.AimRotation * Quaternion.Euler(-target.kick, 0, 0), e); }
            heading = rot * Vector3.forward; var sm = SlowMo.Amount; if (sm > 0 && SlowMo.I.focus && seat < .5f && !SlowMo.I.dodge)
            {   // lean toward the car that earned it, without taking the road out of view
                var kill = SlowMo.I.focus.Center - pos; if (Vector3.Angle(rot * Vector3.forward, kill) < 75) rot = Quaternion.Slerp(rot, Quaternion.LookRotation(kill), sm * .28f);
            }
            // dodge: leave the driver's view, film both cars from the side, and be back behind the wheel before time is
            bool film = SlowMo.I && SlowMo.I.dodge && SlowMo.I.focus && target.Alive && SlowMo.I.Progress < .62f; float ut = Time.unscaledDeltaTime;
            if (film) { other = SlowMo.I.focus.Center; if (!shooting) { shooting = true; side = PickSide(target.Center, other, pos); shotDist = 0; } }
            cine = Mathf.MoveTowards(cine, film ? 1 : 0, ut / (film ? .32f : .5f)); float mix = Cine;
            if (cine <= 0) shooting = false;
            else
            {
                if (!film && SlowMo.I && SlowMo.I.focus) other = SlowMo.I.focus.Center;
                Vector3 a = target.Center, mid = (a + other) / 2; side = Quaternion.Euler(0, 7 * ut, 0) * side; float fit = FitBoth(a, other, side, 50, cam.aspect); shotDist = shotDist == 0 ? fit : Mathf.Lerp(shotDist, fit, 1 - Mathf.Exp(-ut * 12));
                // the two cars are one picture: swing around their middle instead of cutting straight through them
                pos = mid + Vector3.Slerp(pos - mid, side * shotDist, mix); rot = Quaternion.Slerp(rot, Quaternion.LookRotation(-side), mix); if (mix < 1 && mix > 0) { float floor = target.transform.position.y + 1.2f; if (pos.y < floor) pos.y = floor; }
            }
            cam.nearClipPlane = seat > .5f && mix < .02f ? .06f : .2f; transform.position = pos; transform.rotation = rot;
            shake = Mathf.MoveTowards(shake, 0, dt * 2.4f);
            float s = shake * shake * ShakeScale * (1 - seat * .55f) * (1 - mix * .8f); float t = Time.time * 27;
            transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 1) - .5f) * 7 * s, (Mathf.PerlinNoise(t, 5) - .5f) * 7 * s, (Mathf.PerlinNoise(t, 9) - .5f) * 8 * s);
            fov = Mathf.Lerp(fov, (target.manned ? 60 - Zoom() : Mathf.Lerp(62, 72, speed01)) + (target.car.Boosting ? target.manned ? 3 : 9 : 0), cutNow ? 1 : 1 - Mathf.Exp(-dt * (target.manned ? 9 : 4))); cam.fieldOfView = Mathf.Lerp(fov - SlowMo.Amount * (SlowMo.I && SlowMo.I.dodge ? 0 : 9), 50, mix);
        }
    }
}
