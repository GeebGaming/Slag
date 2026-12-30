using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SlagBowl
{
    /// <summary>World-space particle systems shared by the whole game, so explosions cost no instantiation.</summary>
    public class FX : MonoBehaviour
    {
        static FX I;
        ParticleSystem fire, smoke, spark, ring, dust, flash, tracer, chunk, billow, ember, scorch, hot; Volume blast; float punch, tired;
        struct Meteor { public Vector3 p, v; public float t, size, fx; } readonly System.Collections.Generic.List<Meteor> meteors = new System.Collections.Generic.List<Meteor>(); readonly System.Collections.Generic.List<(float at, Vector3 p, float r)> later = new System.Collections.Generic.List<(float, Vector3, float)>(); readonly System.Collections.Generic.List<(float until, Vector3 p, float r)> burning = new System.Collections.Generic.List<(float, Vector3, float)>();
        Light[] lights; float[] lightTtl; int nextLight;

        public static void Create() { if (I == null) I = new GameObject("FX").AddComponent<FX>(); }

        void Awake()
        {
            I = this;
            fire = Tongues("Fire", Assets.Flame(5), 2200); { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(.25f, 0), new GradientAlphaKey(1, .16f), new GradientAlphaKey(.9f, .5f), new GradientAlphaKey(0, 1) }); var fc = fire.colorOverLifetime; fc.color = g; } billow = Tongues("Billow", Assets.Blast(5), 900); var bs = billow.sizeOverLifetime; bs.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .3f, 0, 7), new Keyframe(.16f, .85f, 1.2f, 1.2f), new Keyframe(1, 1.35f)));
            var air = billow.velocityOverLifetime; air.enabled = true; air.speedModifier = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1, 0, -6), new Keyframe(.12f, .42f, -2.4f, -2.4f), new Keyframe(.35f, .16f, -.2f, -.2f), new Keyframe(1, .1f))); /* the air stops the blast almost at once, then it drifts */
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
            blast = gameObject.AddComponent<Volume>(); blast.isGlobal = true; blast.priority = 15; blast.weight = 0; var vp = ScriptableObject.CreateInstance<VolumeProfile>(); blast.sharedProfile = vp; var bl = vp.Add<Bloom>(false); bl.intensity.Override(.34f); bl.scatter.Override(.76f); vp.Add<ColorAdjustments>(false).postExposure.Override(.08f);
            blazes = new Blaze[Perf.Low ? 3 : 8]; for (int i = 0; i < blazes.Length; i++) { var l = new GameObject("BlastLight").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; blazes[i] = new Blaze { l = l }; }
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
        /// <summary>Tongues of fire: cards that always end in a point. The shader reads where each one points from its 3D rotation, which nothing else uses.</summary>
        ParticleSystem Tongues(string n, Material m, int max)
        {
            var ps = Make(n, m, max, .5f, 1, 0, Color.white, Color.white, Color.white); var main = ps.main; main.startRotation3D = true; var sz = ps.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .45f), new Keyframe(.25f, .95f), new Keyframe(1, .8f)));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sortMode = ParticleSystemSortMode.Distance; r.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomXY, ParticleSystemVertexStream.Center, ParticleSystemVertexStream.SizeX, ParticleSystemVertexStream.Rotation3D }); return ps;
        }
        /// <summary>One lump of an explosion. r is the blast radius; land is the height of the ground, which the fire melts into instead of being cut off by it; cool is how fast it turns to smoke, 1 being five times in its life.</summary>
        static void Billow(Vector3 p, Vector3 v, float size, float life, float r, float cool, float land) { var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = Color.white, rotation3D = new Vector3(land / 50, 1 / Mathf.Max(r, 1), cool) * Mathf.Rad2Deg }; I.billow.Emit(e, 1); }
        /// <summary>One tongue of fire. tip is the way it points, whatever way it drifts; stretch makes it longer and thinner.</summary>
        static void Fire(Vector3 p, Vector3 v, float size, float life, Vector3 tip, float stretch, Color c)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation3D = (tip.sqrMagnitude < 1e-4f ? Vector3.up : tip.normalized) * stretch * Mathf.Rad2Deg }; I.fire.Emit(e, 1);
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
            Highlights.Hush = true; /* an explosion's own aftermath: the reel replays the explosion itself */
            Fly(dt); Burn(dt); Assets.Flame(5).SetFloat("_Dim", Night ? .5f : 1); /* the night grade is much brighter */
            for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].at) { var l = later[i]; later.RemoveAt(i); Fireball(l.p, l.r, false); AudioMan.Play("explosion", l.p, .5f, Random.Range(1.1f, 1.35f), 110); }
            for (int i = burning.Count - 1; i >= 0; i--) { var b = burning[i]; if (Time.time > b.until) { burning.RemoveAt(i); continue; } if (Random.value < dt * 24) { var o = Random.insideUnitCircle * b.r; float left = Mathf.Clamp01(b.until - Time.time); Flame(b.p + new Vector3(o.x, .2f, o.y), Random.Range(.7f, 1.5f) * (.4f + left * .6f), Vector3.up * 3, .6f); } }
            Highlights.Hush = false;
        }
        /// <summary>An explosion lighting up everything around it. These lights are only for explosions, so gunfire can never steal them.</summary>
        class Blaze { public Light l; public float t, life, power; public float Now { get { return l.enabled ? l.intensity : 0; } } }
        Blaze[] blazes; readonly Vector4[] glowAt = new Vector4[3], glowCol = new Vector4[3];
        void Shine(Vector3 p, float r, bool full)
        {
            var rig = GameManager.I && GameManager.I.arena ? GameManager.I.arena.rig : Rig; bool night = rig != null && rig.Night, dim = rig != null && rig.headlights; Assets.Blast(5).SetFloat("_Glow", night ? 2.2f : 4.4f); /* the night grade is brighter, so the fire is not */ float q = Mathf.Clamp(r / 6f, .15f, 1.8f), power = (night ? 1050 : dim ? 650 : 480) * q * (full ? 1 : .5f); Blaze b = null;
            foreach (var x in blazes) if (x.l.enabled && x.t < .7f && (x.l.transform.position - p).sqrMagnitude < (r + 5) * (r + 5)) { x.power = Mathf.Min(Mathf.Max(x.power, power) * 1.2f, 3200); x.t *= .5f; x.life = Mathf.Max(x.life, .5f + q * 1.7f); return; } /* a pile-up shares one light */
            foreach (var x in blazes) if (b == null || x.Now < b.Now) b = x; if (b.Now > power) return;
            b.t = 0; b.life = .5f + q * 1.7f; b.power = power; b.l.transform.position = p + Vector3.up * (1.2f + r * .5f); b.l.range = (night ? 46 : 32) + r * 4; b.l.enabled = true; b.l.intensity = power; b.l.color = new Color(1, .74f, .42f);
        }
        public static bool Night { get { var g = GameManager.I && GameManager.I.arena ? GameManager.I.arena.rig : Rig; return g != null && g.Night; } }
        /// <summary>For previews without a game running.</summary>
        public static LightRig Rig;
        void Burn(float dt)
        {
            for (int i = 0; i < 3; i++) glowCol[i] = Vector4.zero; int n = 0;
            foreach (var b in blazes)
            {   // a white-hot flash, then the fireball's own flicker, cooling from yellow to deep orange
                if (!b.l.enabled) continue; b.t += dt; float k = b.t / b.life; if (k >= 1) { b.l.enabled = false; continue; }
                b.l.intensity = b.power * (1.3f * Mathf.Exp(-b.t * 13) + Mathf.Pow(1 - k, 1.8f) * (.72f + .5f * Mathf.PerlinNoise(b.t * 11, b.power))); b.l.color = Color.Lerp(new Color(1, .74f, .42f), new Color(1, .4f, .12f), Mathf.Sqrt(k));
                if (n < 3) { var at = b.l.transform.position; glowAt[n] = new Vector4(at.x, at.y, at.z, .035f); glowCol[n++] = b.l.color * Mathf.Min(b.l.intensity * .006f, 5); }
            }
            Shader.SetGlobalVectorArray("_BlastPos", glowAt); Shader.SetGlobalVectorArray("_BlastCol", glowCol); /* smoke catches the glow too */
        }
        void Fly(float dt)
        {
            for (int i = meteors.Count - 1; i >= 0; i--)
            {   // burning wreckage that leaves its own trail
                var m = meteors[i]; m.v += Vector3.down * 20 * dt; m.p += m.v * dt; m.t -= dt; m.fx -= dt; if (m.p.y < .15f) { if (m.v.y < -7) { m.v = new Vector3(m.v.x * .5f, -m.v.y * .3f, m.v.z * .5f); Sparks(m.p, Vector3.up, 6, 8); } else { m.v = Vector3.zero; } m.p.y = .15f; }
                while (m.fx <= 0) { m.fx += .03f; float k = Mathf.Clamp01(m.t); Fire(m.p, Vector3.up * 1.2f, m.size * (.65f + k) * Random.Range(.9f, 1.4f), .42f, Vector3.up * 5 - m.v + Random.insideUnitSphere * 2, Random.Range(1.1f, 1.5f), Color.white); if (Random.value < .25f) Emit(smoke, m.p, Vector3.up * 2, m.size * 1.5f, 1.1f, new Color(.13f, .12f, .12f, .5f)); } if (m.t <= 0) meteors.RemoveAt(i); else meteors[i] = m;
            }
        }

        /// <summary>Everything that blows up comes through here. r is roughly the blast radius in metres.</summary>
        public static void Explosion(Vector3 p, float r, string sfx = "explosion", float vol = 1)
        {
            if (I == null) return; Highlights.Boom(p, r, sfx); Jumbotron.Hot(p, r); float q = Mathf.Clamp(r / 6f, .25f, 2.4f); Fireball(p, r, true);
            if (r > 5) for (int i = 0; i < Mathf.RoundToInt(2 * q); i++) { var o = Random.insideUnitSphere * r * .6f; o.y = Mathf.Abs(o.y) * .6f + .5f; I.later.Add((Time.time + Random.Range(.12f, .5f), p + o, r * Random.Range(.3f, .5f))); }
            if (sfx != null) AudioMan.Play(sfx, p, vol, Random.Range(.88f, 1.12f), 160); if (r > 5 && sfx != null) AudioMan.Play("rumble", p, Mathf.Min(1, .45f * q), Random.Range(.9f, 1.1f), 220); ChaseCamera.Shake(p, q * 1.25f);
        }

        /// <summary>How much a near blast brightens the whole screen, 0 to 1. Off: it bleached the orange out of the fire.</summary>
        const float Punch = 0;
        static void Fireball(Vector3 p, float r, bool full)
        {
            Standout.Boom(p, r); float q = Mathf.Clamp(r / 6f, .2f, 2.4f); bool big = r > 3.5f && full; float near = ChaseCamera.I ? Mathf.Clamp01(1 - Vector3.Distance(p, ChaseCamera.I.transform.position) / (30 + r * 7)) : 0;
            // the flash: one blinding frame, then a hot core
            Glare(p, Vector3.zero, r * 3.4f, .07f, new Color(1, .6f, .28f)); Glare(p, Vector3.zero, r * 2.2f, .22f, new Color(.8f, .3f, .08f)); if (full) { I.punch = Mathf.Max(I.punch, near * Mathf.Min(1, q * .75f) * (1 - I.tired) * Punch); I.tired = Mathf.Min(.85f, I.tired + near * .4f); }
            float land = Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var under, r * 2 + 2, Layers.World, QueryTriggerInteraction.Ignore) ? under.point.y : p.y - 40;
            // the fireball: billows thrown out hard and stopped by the air, hot in the middle, that burn out into smoke
            float many = Perf.Low ? .55f : Quality.Fx; for (int i = 0; i < (32 * q + 7) * many; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * 1.2f - .1f; Billow(p + d * r * .25f, d * r * 3.1f, r * Random.Range(.38f, .72f), Random.Range(.8f, 1.6f), r, .26f, land); }
            // lumps that choke first: thick smoke that rolls up out of the fire and hangs around after it is gone
            for (int i = 0; i < 17 * q * many; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + .25f; Billow(p + d * r * .3f + Vector3.up * r * .1f, d * r * 1.5f + Vector3.up * r * Random.Range(.5f, 2.1f), r * Random.Range(.5f, .95f), Random.Range(2, 3.8f), r, Random.Range(1, 1.9f), land); }
            for (int i = 0; i < 16 * q * many; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) + .3f; Chunk(p, d * Random.Range(9, 27), .3f); }
            for (int i = 0; i < 22 * q + 5; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Emit(I.spark, p, d * Random.Range(12, 42), Random.Range(.14f, .34f), Random.Range(.35f, 1), Color.white, false); }
            for (int i = 0; i < 26 * q; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + .25f; Emit(I.ember, p + d * r * .3f, d * Random.Range(5, 15), Random.Range(.1f, .26f), Random.Range(1.2f, 3.2f), Color.white, false); }
            I.Shine(p, r, full); if (!big) return;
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
        public static void Flare(Vector3 p, Color c, float power, float range) { Highlights.Note(Highlights.Fk.Flare, p, Vector3.zero, c, power, range); if (I == null) return; float d = ChaseCamera.I ? Vector3.Distance(p, ChaseCamera.I.transform.position) : 50; Flash(p - Vector3.up, c, power * Mathf.Lerp(.25f, .8f, d / 20), range, .35f); Glare(p, Vector3.zero, range * .09f, .1f, c); }
        /// <summary>A short glare with no light of its own.</summary>
        public static void Glint(Vector3 p, Color c, float size) { Highlights.Note(Highlights.Fk.Glint, p, Vector3.zero, c, size); if (I != null) Glare(p, Vector3.zero, size, .1f, c); }
        public static void Mote(Vector3 p, Vector3 v, Color c, float life) { Highlights.Note(Highlights.Fk.Mote, p, v, c, life); if (I != null) Emit(I.spark, p, v, .3f, life, c, false); }

        static void Chunk(Vector3 p, Vector3 v, float k = 1)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize3D = new Vector3(Random.Range(.1f, .5f), Random.Range(.05f, .2f), Random.Range(.1f, .5f)) * k, startLifetime = Random.Range(.9f, 1.8f), rotation3D = Random.insideUnitSphere * 180, startColor = Color.white };
            I.chunk.Emit(e, 1);
        }

        /// <summary>Flakes of metal knocked off a car.</summary>
        public static void Chips(Vector3 p, Vector3 dir, int n) { if (I != null) for (int i = 0; i < n; i++) Chunk(p, (dir + Vector3.up * .6f + Random.insideUnitSphere * .8f) * Random.Range(4f, 11f), .35f); }

        public static void Muzzle(Vector3 p, Vector3 dir, float size)
        {
            Highlights.Note(Highlights.Fk.Muzzle, p, dir, default, size);
            if (I == null) return;
            Glare(p + dir * size * .25f, Vector3.zero, size * Random.Range(.8f, 1.2f), .06f, new Color(1, .8f, .45f));
            if (size > 1.5f) { for (int i = 0; i < 5; i++) Emit(I.smoke, p, dir * Random.Range(2, 8) + Random.insideUnitSphere, size * .5f, Random.Range(.4f, .9f), new Color(.6f, .58f, .55f, .4f)); Flash(p, new Color(1, .7f, .35f), 25 * size, 12, .15f); }
        }

        public static void Tracer(Vector3 a, Vector3 b, Color c, float size = .28f)
        {
            Highlights.Note(Highlights.Fk.Tracer, a, b, c, size);
            if (I == null) return;
            float d = Vector3.Distance(a, b); if (d < 1) return;
            Emit(I.tracer, a, (b - a) / d * 260, size, d / 260, c, false);
        }

        public static void Bolt(Vector3 a, Vector3 b)
        {
            Highlights.Note(Highlights.Fk.Bolt, a, b, default);
            if (I == null) return; Vector3 p = a; int n = 7; for (int i = 1; i <= n; i++) { var q = Vector3.Lerp(a, b, i / (float)n) + (i < n ? Random.insideUnitSphere * 1.1f : Vector3.zero); float d = Vector3.Distance(p, q); for (int k = 0; k < 4; k++) Emit(I.spark, Vector3.Lerp(p, q, k / 4f), (q - p) * 2, .45f, .2f, new Color(.4f, .75f, 1), false); p = q; }
            Glare(b, Vector3.zero, 3, .1f, new Color(.5f, .8f, 1));
        }

        public static void Sparks(Vector3 p, Vector3 n, int count, float speed = 9)
        {
            Highlights.Note(Highlights.Fk.Sparks, p, n, default, speed, n: count);
            if (I == null) return;
            for (int i = 0; i < count; i++) Emit(I.spark, p, (n + Random.insideUnitSphere) * Random.Range(.4f, 1) * speed, Random.Range(.08f, .18f), Random.Range(.15f, .45f), Color.white, false);
        }

        /// <summary>Hot sparks thrown back from a drifting wheel, colored by how charged the mini-turbo is.</summary>
        public static void DriftSparks(Vector3 p, Vector3 back, Color c, int count)
        {
            Highlights.Note(Highlights.Fk.Drift, p, back, c, n: count);
            if (I == null) return;
            for (int i = 0; i < count; i++) Emit(I.spark, p, (back * 6 + Vector3.up * 2.5f + Random.insideUnitSphere * 2.5f) * Random.Range(.5f, 1), Random.Range(.08f, .16f), Random.Range(.12f, .3f), c, false);
        }

        public static void Dust(Vector3 p, int count, float size)
        {
            Highlights.Note(Highlights.Fk.Dust, p, Vector3.zero, default, size, n: count);
            if (I == null) return; Color c = Arena.DustColor;
            for (int i = 0; i < count; i++) { var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) * .4f; c.a = .4f; Emit(I.dust, p + d, d * 5, size * Random.Range(.7f, 1.3f), Random.Range(.5f, 1.1f), c); }
        }

        public static void TireSmoke(Vector3 p)
        {
            Highlights.Note(Highlights.Fk.Tire, p, Vector3.zero, default);
            if (I == null) return; Color c = Color.Lerp(Arena.DustColor, Color.white, .3f); c.a = .3f;
            Emit(I.dust, p + Random.insideUnitSphere * .2f, Vector3.up * .9f + Random.insideUnitSphere * .8f, Random.Range(.9f, 1.6f), Random.Range(.5f, 1.1f), c);
        }

        public static void Smoke(Vector3 p, float size, float grey, float alpha, Vector3 v, float life = 1.1f)
        {
            Highlights.Note(Highlights.Fk.Smoke, p, v, default, size, grey, alpha, life);
            if (I != null) Emit(I.smoke, p, v + Random.insideUnitSphere * .5f, size, life * Random.Range(.8f, 1.2f), new Color(grey, grey, grey, alpha));
        }

        /// <summary>A puff of poison gas.</summary>
        public static void Fume(Vector3 p, float size, float alpha, Vector3 v, float life) { if (I != null) Emit(I.smoke, p, v + Random.insideUnitSphere * .4f, size, life * Random.Range(.8f, 1.2f), new Color(.36f, .72f, .1f, alpha)); }

        /// <summary>A lick of fire. It points the way it drifts, or along tip when that is given (fire on a moving car streams back).</summary>
        public static void Flame(Vector3 p, float size, Vector3 v, float life = .45f, bool blue = false, Vector3 tip = default)
        {
            Highlights.Note(Highlights.Fk.Flame, p, v, new Color(tip.x, tip.y, tip.z), size, life, b: blue);
            if (I != null) { bool stands = tip == default && !blue && v.x * v.x + v.z * v.z < 4; if (stands) { v *= .3f; life *= 1.8f; } /* the filmed fire already rises, so a fire on the ground stays where it burns */ var u = v + Random.insideUnitSphere * (stands ? .25f : .6f); if (tip == default) tip = stands ? Vector3.up * 4 + Random.insideUnitSphere : u + Vector3.up * 2; if (!blue && Random.value < (Perf.Low ? .1f : .35f)) Emit(I.ember, p + Random.insideUnitSphere * size * .3f, u + Vector3.up * Random.Range(1.5f, 4), Random.Range(.05f, .11f), Random.Range(.6f, 1.5f), Color.white, false); for (int i = blue || stands ? 1 : 0; i < 2; i++) Fire(p + Vector3.Scale(Random.insideUnitSphere, new Vector3(.6f, .25f, .6f)) * size, u, size * Random.Range(.42f, .8f), life * Random.Range(.8f, 1.4f), tip.normalized + Random.insideUnitSphere * .3f, Random.Range(1, 1.4f) + Mathf.Min(.5f, tip.magnitude * .012f), blue ? new Color(.3f, .6f, 1) : Color.white); }
        }

        /// <summary>A car on fire: small separate flames out of its windows, hood, wheel wells and underneath, not one big one. Call it every frame.</summary>
        public static void CarFire(Transform car, Bounds b, Vector3 vel, float perSecond)
        {
            float n = perSecond * Time.deltaTime * (Perf.Low ? .6f : 1); var e = b.extents; Vector3 lean = Vector3.up * 6 - vel * .5f;
            for (; n > 0; n--)
            {
                if (n < 1 && Random.value > n) break; float s = Random.value < .5f ? -1 : 1, k = Random.value; Vector3 at;
                if (k < .4f) at = new Vector3(s * e.x * .72f, b.min.y + e.y * 1.35f, Random.Range(-.5f, .3f) * e.z); else if (k < .6f) at = new Vector3(Random.Range(-.6f, .6f) * e.x, b.min.y + e.y * 1.15f, e.z * Random.Range(.5f, .95f)); else if (k < .8f) at = new Vector3(s * e.x * .9f, b.min.y + e.y * .5f, (Random.value < .5f ? -.62f : .62f) * e.z); else at = new Vector3(Random.Range(-1f, 1f) * e.x, b.min.y + .1f, Random.Range(-.9f, .9f) * e.z);
                Flame(car.TransformPoint(new Vector3(b.center.x, 0, b.center.z) + at), Random.Range(.6f, 1.15f), Vector3.up * .9f + vel * .72f, .42f, false, lean);
            }
        }

        public static void Ring(Vector3 p, float size, Color c, float life = .5f) { Highlights.Note(Highlights.Fk.Ring, p, Vector3.zero, c, size, life); if (I != null) Emit(I.ring, p + Vector3.up * .25f, Vector3.zero, size, life, c); }
        public static void Glow(Vector3 p, Color c, int n) { Highlights.Note(Highlights.Fk.Glow, p, Vector3.zero, c, n: n); if (I != null) for (int i = 0; i < n; i++) Emit(I.spark, p + Random.insideUnitSphere * 1.4f, Vector3.up * Random.Range(3, 8), .25f, Random.Range(.4f, .9f), c, false); }

        public static void Clear() { Standout.Clear(); if (I != null) { foreach (var p in I.GetComponentsInChildren<ParticleSystem>()) p.Clear(); I.meteors.Clear(); I.later.Clear(); I.burning.Clear(); I.punch = I.tired = 0; I.blast.weight = 0; foreach (var l in I.lights) l.enabled = false; foreach (var b in I.blazes) b.l.enabled = false; } }
    }

    /// <summary>Pooled 3D one-shots plus cross-faded music.</summary>
    public class AudioMan : MonoBehaviour
    {
        static AudioMan I; AudioSource[] pool; float[] basePitch; int next; public static float Warp = 1; AudioSource ui, music, old; string track; float rise, fall, duck; static readonly Dictionary<string, AudioClip[]> takes = new Dictionary<string, AudioClip[]>(); static readonly Dictionary<string, int> lastTake = new Dictionary<string, int>();
        public static float MusicVol { get { return PlayerPrefs.GetFloat("music", .55f); } set { PlayerPrefs.SetFloat("music", value); } }
        public static float MasterVol { get { return PlayerPrefs.GetFloat("master", .8f); } set { PlayerPrefs.SetFloat("master", value); AudioListener.volume = value; } }

        public static void Create() { if (I == null) I = new GameObject("Audio").AddComponent<AudioMan>(); }
        void Awake()
        {
            I = this; AudioListener.volume = MasterVol; pool = new AudioSource[28]; basePitch = new float[28];
            for (int i = 0; i < pool.Length; i++) { pool[i] = Src(1); pool[i].minDistance = 9; pool[i].rolloffMode = AudioRolloffMode.Linear; pool[i].dopplerLevel = 0; }
            ui = Src(0); ui.ignoreListenerPause = true; music = Src(0); old = Src(0); foreach (var m in new[] { music, old }) { m.loop = true; m.ignoreListenerPause = true; m.priority = 0; }
        }
        AudioSource Src(float blend) { var g = new GameObject("src"); g.transform.SetParent(transform); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = blend; return s; }
        /// <summary>One of the recordings of a sound: name, name_2, name_3 and so on, never the same one twice in a row.</summary>
        static AudioClip Take(string n)
        {
            if (!takes.TryGetValue(n, out var all)) { var l = new List<AudioClip>(); var c = Assets.Sfx(n); if (c) { l.Add(c); for (int i = 2; (c = Assets.Sfx(n + "_" + i)) != null; i++) l.Add(c); } takes[n] = all = l.ToArray(); }
            if (all.Length < 2) return all.Length == 0 ? null : all[0]; lastTake.TryGetValue(n, out int was); int k = (was + Random.Range(1, all.Length)) % all.Length; lastTake[n] = k; return all[k];
        }
        /// <summary>Turns the music down for a moment so a big hit has room.</summary>
        public static void Duck(float a) { if (I != null) I.duck = Mathf.Max(I.duck, a); }
        void Update() { music.pitch = old.pitch = Mathf.Lerp(.72f, 1, (Warp - .5f) * 2); for (int i = 0; i < pool.Length; i++) if (pool[i].isPlaying) pool[i].pitch = basePitch[i] * Warp; float dt = Time.unscaledDeltaTime, full = MusicVol * .6f * (1 - duck); duck = Mathf.MoveTowards(duck, 0, dt * .9f); rise = Mathf.MoveTowards(rise, 1, dt * 1.6f); fall = Mathf.MoveTowards(fall, 0, dt * 1.6f); music.volume = rise * full; old.volume = fall * full; if (fall <= 0 && old.isPlaying) old.Stop(); }

        public static void Play(string n, Vector3 p, float vol = 1, float pitch = 1, float range = 95)
        {
            if (I == null) return; var c = Take(n); if (c == null) return;
            var s = I.pool[I.next = (I.next + 1) % I.pool.Length];
            s.Stop(); s.transform.position = p; s.clip = c; s.volume = vol; I.basePitch[I.next] = pitch; s.pitch = pitch * Warp; s.maxDistance = range; s.Play();
        }
        public static void UI(string n, float vol = .7f) { if (I == null) return; var c = Take(n); if (c != null) I.ui.PlayOneShot(c, vol); }
        AudioSource[] hitSrc; int hitNext;
        /// <summary>A sound in the player's ears that can change pitch, for shots that land. A few overlap; none of them can be cut off by the fight's own sounds.</summary>
        public static void Hit(string n, float vol, float pitch)
        {
            if (I == null) return; var c = Take(n); if (c == null) return; if (I.hitSrc == null) { I.hitSrc = new AudioSource[5]; for (int i = 0; i < 5; i++) { I.hitSrc[i] = I.Src(0); I.hitSrc[i].priority = 40; } }
            var s = I.hitSrc[I.hitNext = (I.hitNext + 1) % 5]; s.Stop(); s.clip = c; s.volume = vol; s.pitch = pitch * Warp; s.Play();
        }
        public static void Music(string n)
        {
            if (I == null || I.track == n) return; I.track = n; var t = I.old; I.old = I.music; I.music = t; I.fall = I.rise; I.rise = 0; /* the old song fades out under the new one */ t.Stop(); t.clip = Assets.Sfx(n); t.volume = 0; if (t.clip) t.Play();
        }
        public static AudioSource Loop(GameObject go, string n, float range = 60)
        {
            var s = go.AddComponent<AudioSource>(); s.clip = Assets.Sfx(n); s.loop = true; s.spatialBlend = 1; s.minDistance = 6; s.maxDistance = range; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = .3f; s.volume = 0; s.Play(); if (s.clip) s.time = Random.value * Mathf.Min(.9f, s.clip.length * .9f); return s;
        }
    }

    public class ChaseCamera : MonoBehaviour
    {
        public static ChaseCamera I; public Camera cam; public Vehicle target; public bool lookBack;
        float shake, fov = 62, seat, cine; bool shooting; Vector3 side, other; [System.NonSerialized] public Vector3 heading = Vector3.forward; float shotDist;
        /// <summary>How far the dodge shot has taken over from the normal view, 0 to 1.</summary>
        public float Cine { get { return Mathf.SmoothStep(0, 1, cine); } }
        Vector3 dir = Vector3.forward, vel, smoothPos; float loose, wide;
        /// <summary>How far the camera has let go of the car's nose because the car is being thrown about, 0 to 1.</summary>
        public float Loose { get { return loose; } }
        /// <summary>Editor tests step the camera with their own time.</summary>
        public static float TestDt = -1;
        public static float ShakeScale { get { return PlayerPrefs.GetFloat("shake", 1); } set { PlayerPrefs.SetFloat("shake", value); } }

        void Awake() { I = this; cam = GetComponent<Camera>(); }
        public static void Shake(Vector3 p, float amt) { if (I == null) return; float a = amt * Mathf.Clamp01(1 - Vector3.Distance(p, I.transform.position) / 50); I.shake = Mathf.Min(1.6f, I.shake + a); Haptics.Hit(a * .6f); }
        public static void Kick(float a) { if (I != null) I.shake = Mathf.Min(1.6f, I.shake + a); Haptics.Hit(a); }

        /// <summary>How much the gun seat zooms in, per gun.</summary>
        public static float AimZoom(int w) { return w == (int)WeaponId.Cannon ? 20 : w == (int)WeaponId.Railgun ? 27 : w == (int)WeaponId.Flamer ? 2 : w == (int)WeaponId.MissileRack ? 6 : 10; }
        float Zoom() { return AimZoom(target.current); }
        /// <summary>How far the camera has moved into the gun seat, 0 to 1 (eased).</summary>
        public float Seat { get { return Mathf.SmoothStep(0, 1, seat); } }
        float aimFov = 50;

        public void Snap()
        {
            if (target == null) return; dir = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up).normalized; smoothPos = target.transform.position; loose = wide = 0; LateUpdate();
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
            float dt = TestDt >= 0 ? TestDt : Time.deltaTime; var body = target.car.Body; Vector3 v = body.linearVelocity; v.y = 0;
            Vector3 f = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up); float level = Mathf.InverseLerp(.25f, .7f, f.magnitude); f.Normalize(); /* nose straight up on a wall: forward has no meaning there, so the camera holds its view */
            // a thrown car spins, the view does not: it keeps looking where it looked, backs off to show what is around, and eases in behind the car once it drives again
            bool thrown = GameTuning.I.steadyCamera && target.car.Thrown; loose = Mathf.MoveTowards(loose, thrown ? 1 : 0, dt / (thrown ? .08f : .7f)); wide = Mathf.Lerp(wide, thrown ? 1 : 0, 1 - Mathf.Exp(-dt * (thrown ? 5 : 2.2f)));
            if (f.sqrMagnitude > .1f)
            {
                var want = v.magnitude > 9 && Vector3.Dot(v, f) > 0 ? (f * 1.7f + v.normalized).normalized : f;
                dir = Vector3.Slerp(dir, want, 1 - Mathf.Exp(-dt * 5.5f * level * (1 - loose)));
            }
            float size = target.rig.bounds.size.z / 4.6f;
            float speed01 = Mathf.Clamp01(v.magnitude / 45);
            var d = lookBack ? -dir : dir;
            Vector3 tp = target.transform.position;
            smoothPos = new Vector3(tp.x, Mathf.Lerp(smoothPos.y, tp.y, 1 - Mathf.Exp(-dt * 9)), tp.z);
            Vector3 focus = smoothPos + Vector3.up * (1.9f * size) + d * Mathf.Lerp(4.5f, 1.5f, wide);
            Vector3 pos = smoothPos + Vector3.up * ((3.9f + 1.6f * wide) * size + .2f) - d * (Mathf.Lerp(8.2f, 9.4f, speed01) * (1 + .35f * wide) * size);
            Vector3 from = smoothPos + Vector3.up * 2.2f, to = pos - from;
            if (Physics.SphereCast(from, .45f, to.normalized, out var h, to.magnitude, Layers.World, QueryTriggerInteraction.Ignore)) pos = from + to.normalized * Mathf.Max(1.5f, h.distance);
            var rot = Quaternion.LookRotation(focus - pos); seat = Mathf.MoveTowards(seat, target.InSeat && target.HasTurret ? 1 : 0, Time.unscaledDeltaTime / Mathf.Max(.01f, GameTuning.I.adsBlendTime)); /* eased both ways, and it can turn back mid-way */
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
            fov = Mathf.Lerp(fov, Mathf.Lerp(62, 72, speed01) + (target.car.Boosting ? 9 : 0), 1 - Mathf.Exp(-dt * 4)); aimFov = Mathf.Lerp(aimFov, CrewGuns.Fov(target, 60 - Zoom()) + (target.car.Boosting ? 3 : 0), 1 - Mathf.Exp(-dt * 9)); float view = Mathf.Lerp(fov, aimFov, Seat); cam.fieldOfView = Mathf.Lerp(view - SlowMo.Amount * (SlowMo.I && SlowMo.I.dodge ? 0 : 9), 50, mix);
        }
    }
}
