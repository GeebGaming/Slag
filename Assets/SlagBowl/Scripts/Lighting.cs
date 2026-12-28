using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SlagBowl
{
    /// <summary>One time of day: sun, fill light, sky, haze, ambient bounce and color grade, designed together.</summary>
    public class LightRig
    {
        public string name; public Color top, mid, bot, sun, ambSky, ambSide, ambGround, fill; public Vector3 angle; public float power, fillPower, fog, stars, glow, exposure = .1f, warmth, saturation = -9, shadow = 1, lamps; public bool headlights, wet;
        static Color C(int rgb) { return District.Rgb(rgb); }

        // Colors are picked from what these hours really look like: pale warm light, slightly blue shade, gray haze. Strong color only comes from actual light sources.
        public static readonly LightRig[][] All =
        {
            new[] // Salvage Yard
            {
                new LightRig { name = "GOLDEN HOUR", top = C(0x3F6C9E), mid = C(0xC3CCD3), bot = C(0x66655F), angle = new Vector3(17, -52, 0), sun = C(0xFFE4C4), power = 4.3f, fill = C(0xA9BAD6), fillPower = .16f, ambSky = C(0x7C90B0), ambSide = C(0x84888E), ambGround = C(0x55534F), fog = .0026f, glow = .5f, warmth = 0, exposure = 0.05f, lamps = .4f, cloud = .42f, haze = .5f },
                new LightRig { name = "HIGH NOON", top = C(0x3A68A6), mid = C(0xB9CAD8), bot = C(0x726B60), angle = new Vector3(57, -38, 0), sun = C(0xFFF3E0), power = 4.6f, fill = C(0xB4C4DC), fillPower = .12f, ambSky = C(0x8299BC), ambSide = C(0x82858A), ambGround = C(0x5E564B), fog = .0015f, glow = .1f, warmth = 1, exposure = -.3f, cloud = .5f, haze = .3f },
                new LightRig { name = "DUST STORM", top = C(0x858A8E), mid = C(0xABA89F), bot = C(0x6B6863), angle = new Vector3(34, 24, 0), sun = C(0xFFF0DC), power = 1.5f, fill = C(0xC6C8C8), fillPower = .12f, ambSky = C(0x8B8E90), ambSide = C(0x7E7D7A), ambGround = C(0x55534F), fog = .0082f, glow = 1.2f, warmth = 0, exposure = 0.08f, headlights = true, lamps = 1, shadow = .6f, cloud = .9f, haze = 1 },
            },
            new[] // Pier 13
            {
                new LightRig { name = "MOONLIGHT", top = C(0x070B14), mid = C(0x243040), bot = C(0x0A0E13), angle = new Vector3(42, 138, 0), sun = C(0xA9BEDC), power = 1.15f, fill = C(0x7F93B5), fillPower = .05f, ambSky = C(0x2C3A50), ambSide = C(0x2A333F), ambGround = C(0x171C21), fog = .0032f, stars = 1, glow = .8f, warmth = -4, exposure = .75f, headlights = true, wet = true, lamps = 1.1f, cloud = .45f, haze = .5f },
                new LightRig { name = "FOGGY DAWN", top = C(0x7688A0), mid = C(0xBDB7B4), bot = C(0x565B61), angle = new Vector3(13, 112, 0), sun = C(0xFFDDC2), power = 1.9f, fill = C(0xA5B4C8), fillPower = .1f, ambSky = C(0x8793A4), ambSide = C(0x818388), ambGround = C(0x484C52), fog = .0066f, glow = 1, warmth = 0, exposure = -.05f, headlights = true, wet = true, lamps = .6f, shadow = .7f, cloud = .75f, haze = .9f },
            },
            new[] // Downtown
            {
                new LightRig { name = "SUNSET", top = C(0x31456F), mid = C(0xA7A3B3), bot = C(0x42444E), angle = new Vector3(13, 40, 0), sun = C(0xFFC89E), power = 3.6f, fill = C(0x93A2C6), fillPower = .16f, ambSky = C(0x64769C), ambSide = C(0x747682), ambGround = C(0x3E4149), fog = 0.0027f, glow = .7f, warmth = -2, exposure = 0.28f, fogMix = .34f, headlights = true, lamps = .7f, cloud = .55f, haze = .6f },
                new LightRig { name = "NEON NIGHT", top = C(0x090A10), mid = C(0x332E33), bot = C(0x0E0D10), angle = new Vector3(52, -28, 0), sun = C(0x9DAECB), power = .75f, fill = C(0x8A94AC), fillPower = .05f, ambSky = C(0x2E3340), ambSide = C(0x35322F), ambGround = C(0x1B1A1C), fog = .0036f, stars = .25f, glow = .9f, warmth = 0, exposure = .8f, headlights = true, wet = true, lamps = 1.2f, cloud = .6f, haze = .7f },
            },
            new[] // City
            {
                new LightRig { name = "CITY LIGHTS", top = C(0x0A0C13), mid = C(0x3A3436), bot = C(0x100F12), angle = new Vector3(50, -36, 0), sun = C(0xA3B3CE), power = .9f, fill = C(0x8A94AC), fillPower = .06f, ambSky = C(0x343A48), ambSide = C(0x3C3836), ambGround = C(0x201F21), fog = .0030f, stars = .3f, glow = .9f, warmth = 1, exposure = .8f, headlights = true, wet = true, lamps = 1.2f, cloud = .5f, haze = .7f },
            },
            new[] // The Green Vale
            {
                new LightRig { name = "FIRST LIGHT", top = C(0x3F78B4), mid = C(0xD6E0DA), bot = C(0x7C8C64), angle = new Vector3(31, -34, 0), sun = C(0xFFE8BE), power = 4.6f, fill = C(0xB4CCE8), fillPower = .16f, ambSky = C(0x86A2C2), ambSide = C(0x8C988A), ambGround = C(0x5C6A42), fog = .0019f, glow = 1, warmth = 3, exposure = -.05f, saturation = 8, cloud = .6f, haze = .45f },
            },
        };
        public float fogMix = .18f, cloud = .4f, haze = .4f; public bool Night { get { return power < 1.4f; } }

        public void Apply(Transform parent)
        {
            var l = new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(parent); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(angle); l.color = sun; l.intensity = power; l.shadows = LightShadows.Soft; l.shadowStrength = shadow; RenderSettings.sun = l; Quality.Sun(l);
            // the fill comes from roughly opposite the sun in the complementary color, so shaded faces keep their shape
            var f = new GameObject("Fill").AddComponent<Light>(); f.transform.SetParent(parent); f.type = LightType.Directional; f.transform.rotation = Quaternion.Euler(28, angle.y + 155, 0); f.color = fill; f.intensity = fillPower; f.shadows = LightShadows.None;
            var m = new Material(Resources.Load<Shader>("Shaders/Sky")); m.SetColor("_Top", top); m.SetColor("_Mid", mid); m.SetColor("_Bot", bot); m.SetColor("_SunCol", sun * Mathf.Clamp(power * .28f, .05f, 1.2f)); m.SetVector("_SunDir", -l.transform.forward); m.SetFloat("_Stars", stars); m.SetFloat("_Cloud", cloud); m.SetFloat("_Haze", haze); RenderSettings.skybox = m;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = Color.Lerp(mid, bot, fogMix); RenderSettings.fogDensity = fog; RenderSettings.ambientMode = AmbientMode.Trilight; float sky = Night ? 2.4f : 1.45f; RenderSettings.ambientSkyColor = ambSky * sky; RenderSettings.ambientEquatorColor = ambSide * sky; RenderSettings.ambientGroundColor = ambGround * sky; RenderSettings.reflectionIntensity = 1; Assets.SurfaceGlobals(wet, parent.GetComponent<Arena>() ? parent.GetComponent<Arena>().id : 0, Color.Lerp(ambGround, ambSide, .5f), sun * Mathf.Min(.5f, power * .05f)); Shader.SetGlobalVector("_SceneLight", (Vector4)Vector4.Min((Vector4)(ambSky.linear * .9f + sun.linear * power * .22f), Vector4.one * 1.05f)); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = Reflection();
        }

        /// <summary>Photographs the finished arena once, so paint and puddles reflect real buildings and lamps.</summary>
        public void Capture(Vector3 at)
        {
            try
            {
                var rt = new RenderTexture(Perf.Low ? 64 : 128, Perf.Low ? 64 : 128, 16, RenderTextureFormat.ARGBHalf) { dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, name = "Arena reflection" }; var go = new GameObject("Reflection camera"); go.transform.position = at; var cam = go.AddComponent<Camera>(); cam.farClipPlane = 1700; cam.nearClipPlane = .3f; cam.enabled = false; cam.allowMSAA = false;
                var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; bool ok = cam.RenderToCubemap(rt); if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); if (!ok) { rt.Release(); return; }
                rt.GenerateMips(); if (shot) shot.Release(); shot = rt; RenderSettings.customReflectionTexture = rt;
            }
            catch (System.Exception e) { Debug.LogWarning("Reflection capture skipped: " + e.Message); }
        }
        static RenderTexture shot;
        Cubemap mirror;
        /// <summary>A tiny sky reflection in this rig's colors, so paint and wet road mirror the sky that is actually there.</summary>
        Cubemap Reflection()
        {
            if (mirror) return mirror; const int N = 16; mirror = new Cubemap(N, TextureFormat.RGBA32, true) { name = "Sky reflection" }; var px = new Color[N * N];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float v = 1 - 2 * (y + .5f) / N, u = 2 * (x + .5f) / N - 1, h = f == 2 ? 1 : f == 3 ? -1 : v; h /= Mathf.Sqrt(1 + u * u + v * v); px[y * N + x] = h > 0 ? Color.Lerp(mid, top, Mathf.Pow(h, .6f)) : Color.Lerp(mid, bot, Mathf.Min(1, -h * 3)); }
                mirror.SetPixels(px, (CubemapFace)f);
            }
            mirror.Apply(true); return mirror;
        }

        public VolumeProfile Grade()
        {
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.name = name; var b = p.Add<Bloom>(true); b.intensity.value = Night ? .38f : .22f; b.threshold.value = 1.1f; b.scatter.value = .7f; b.clamp.value = 5; b.tint.value = Color.white; b.highQualityFiltering.value = true; p.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var c = p.Add<ColorAdjustments>(true); c.postExposure.value = exposure + (Night ? .75f : .1f); c.contrast.value = Night ? 2 : 6; c.saturation.value = saturation; p.Add<WhiteBalance>(true).temperature.value = warmth; var v = p.Add<Vignette>(true); v.intensity.value = .22f; v.smoothness.value = .55f; var g = p.Add<FilmGrain>(true); g.type.value = FilmGrainLookup.Thin1; g.intensity.value = Night ? .22f : .12f; g.response.value = .8f; return p;
        }
    }

    /// <summary>Soft visible beams for lamps and headlights.</summary>
    public static class Beams
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Mesh lamp, head;
        static Material Mat(Color c, float alpha, float length)
        {
            string k = c.ToString() + alpha + length; if (mats.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Shader>("Shaders/LightCone")); c.a = alpha; m.SetColor("_Color", c); m.SetFloat("_Len", length); mats[k] = m; return m;
        }
        static GameObject Cone(Mesh mesh, Material m, Transform parent, Vector3 pos, Quaternion rot) { var g = Geo.Obj("Beam", mesh, m, parent, pos, rot); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g; }
        static Mesh sweep; public static GameObject Sweep(Transform parent, float length, Color c) { if (!sweep) sweep = Geo.Cylinder(17, 170, 18, .8f); return Cone(sweep, Mat(c, .035f, length), parent, Vector3.zero, Quaternion.identity); }
        static Light Spot(Transform parent, Vector3 pos, Quaternion rot, Color c, float power, float range, float angle) { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.localPosition = pos; l.transform.localRotation = rot; l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * .35f; l.color = c; l.intensity = power; l.range = range; l.shadows = LightShadows.None; return l; }

        public static void Lamp(Transform parent, Vector3 head, Color c, float power, float range)
        {
            if (!lamp) lamp = Geo.Cylinder(1, 1, 20, .06f); var g = Cone(lamp, Mat(c, .028f, 1), parent, head - Vector3.up * head.y * .5f, Quaternion.identity); g.transform.localScale = new Vector3(head.y * .62f, head.y, head.y * .62f); Spot(parent, head, Quaternion.Euler(90, 0, 0), c, power, range, 128);
        }
        public static void Headlights(Transform car, Bounds b, bool shadows = false)
        {
            if (!head) head = Geo.Cylinder(1.5f, 9, 16, .1f); var c = new Color(1, .95f, .86f); var beam = Spot(car, new Vector3(0, b.center.y, b.max.z + .5f), Quaternion.Euler(5, 0, 0), c, 520, 58, 58); if (shadows) { beam.shadows = LightShadows.Soft; beam.shadowNearPlane = .5f; }
            for (int s = -1; s <= 1; s += 2) Cone(head, Mat(c, .016f, 9), car, new Vector3(s * b.extents.x * .62f, b.center.y * .78f, b.max.z + 4.6f), Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(-3, 0, 0));
        }
    }

    /// <summary>Bends time for a moment. The fight keeps running; only the clock, sound and picture change.</summary>
    public class SlowMo : MonoBehaviour
    {
        public static SlowMo I; Volume vol; float left, length, depth, ready, amount; public static float Amount { get { return I ? I.amount : 0; } } public Vehicle focus; public bool dodge;
        /// <summary>0 to 1 through the current moment in real time, 1 when nothing is happening.</summary>
        public float Progress { get { return left > 0 && length > 0 ? 1 - left / length : 1; } }
        public static bool Enabled { get { return !Net.On && PlayerPrefs.GetInt("slowmo", 1) == 1; } set { PlayerPrefs.SetInt("slowmo", value ? 1 : 0); } }

        public static void Create()
        {
            if (I) return; I = new GameObject("SlowMo").AddComponent<SlowMo>(); var v = I.vol = I.gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 20; v.weight = 0; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
            p.Add<ChromaticAberration>(true).intensity.value = .35f; p.Add<LensDistortion>(false).intensity.Override(-.12f); var g = p.Add<Vignette>(true); g.intensity.value = .42f; g.smoothness.value = .55f; p.Add<ColorAdjustments>(false).saturation.Override(-28);
        }

        /// <summary>Returns false while another slow-down is recent, so the effect stays special.</summary>
        public static bool Trigger(float speed, float seconds, Vehicle look, bool force = false)
        {
            if (!I || !Enabled || GameManager.I.phase != GameManager.Phase.Fight || Time.unscaledTime < I.ready && !force) return false; float k = GameManager.I.player ? GameManager.I.player.mods.reflex : 1;
            I.depth = speed; I.length = I.left = seconds * k; I.ready = Time.unscaledTime + seconds * k + GameTuning.I.slowCooldown; I.focus = look; I.dodge = false; AudioMan.UI("slow", .7f); return true;
        }
        float freeze, freezeReady, was = 1; const float FreezeScale = .04f;
        /// <summary>Holds the picture for a few hundredths of a second of real time, so a big hit lands. Lives here because this class owns the clock during a fight. Off when slow motion is off.</summary>
        public static void Freeze(float seconds)
        {
            if (!I || !Enabled || I.left > 0 || I.freeze > 0 || Time.timeScale <= 0 || Time.unscaledTime < I.freezeReady || !GameManager.I || GameManager.I.phase != GameManager.Phase.Fight || GameManager.I.paused) return;
            I.was = Time.timeScale; I.freeze = seconds; I.freezeReady = Time.unscaledTime + seconds + .8f; Time.timeScale = FreezeScale;
        }
        void Thaw() { freeze = 0; if (Mathf.Approximately(Time.timeScale, FreezeScale)) Time.timeScale = was; /* anything else that took the clock meanwhile keeps it */ }
        void OnDisable() { if (freeze > 0) Thaw(); }
        /// <summary>Fast in, hold, smooth out. t runs 0 to 1 in real time.</summary>
        public static float Curve(float t) { return t < .08f ? t / .08f : t < .62f ? 1 : Mathf.SmoothStep(1, 0, (t - .62f) / .38f); }

        void Update()
        {
            var G = GameManager.I; bool live = G && G.phase == GameManager.Phase.Fight && !G.paused; if (G && G.paused) { vol.weight = 0; return; }
            if (freeze > 0) { if (!live || left > 0) Thaw(); else if (Time.timeScale > 0) { freeze -= Time.unscaledDeltaTime; if (freeze <= 0) Thaw(); } }
            if (left > 0 && live)
            {
                left -= Time.unscaledDeltaTime; amount = left <= 0 ? 0 : Curve(1 - left / length); float s = Mathf.Lerp(1, depth, amount); Time.timeScale = s; Time.fixedDeltaTime = .02f * Mathf.Max(.25f, s);
            }
            else { if (left > 0 && Time.timeScale == 1) Time.fixedDeltaTime = .02f; left = 0; amount = Mathf.MoveTowards(amount, 0, Time.unscaledDeltaTime * 4); if (!live) focus = null; }
            vol.weight = amount; AudioMan.Warp = Mathf.Lerp(1, .5f, amount);
        }
    }

    /// <summary>Spots a car that was about to ram the player and got dodged at the last moment.</summary>
    public class NearMiss : MonoBehaviour
    {
        public class Threat { public float armed = -9, closest = 99; }
        readonly Dictionary<Vehicle, Threat> threats = new Dictionary<Vehicle, Threat>(); Vehicle me;
        void Awake() { me = GetComponent<Vehicle>(); }

        /// <summary>
        /// rel: rival position minus ours. vel: rival velocity minus ours. Arms when the rival is under .75 s from hitting us.
        /// Reports true once it has gone past close by without contact.
        /// </summary>
        public static bool Step(Threat t, Vector3 rel, Vector3 vel, bool aimed, float now, float lastContact)
        {
            rel.y = vel.y = 0; float v2 = vel.sqrMagnitude, dist = rel.magnitude; if (v2 < 1) return false; float eta = -Vector3.Dot(rel, vel) / v2, miss = (rel + vel * eta).magnitude;
            if (aimed && eta > .05f && eta < .75f && miss < 2.3f && v2 > 17 * 17) { if (now - t.armed > 1.3f) t.closest = dist; t.armed = now; }
            if (now - t.armed > 1.3f) return false; if (lastContact >= t.armed - .75f) { t.armed = -9; return false; } t.closest = Mathf.Min(t.closest, dist);
            if (eta >= 0) return false; bool close = t.closest < 5.4f; t.armed = -9; return close;
        }

        void FixedUpdate()
        {
            var G = GameManager.I; if (!G.Fighting || !me.Alive) return;
            foreach (var o in G.vehicles)
            {
                if (!o || !o.Alive || o.team == me.team) continue; var rel = o.transform.position - me.transform.position; if (rel.sqrMagnitude > 60 * 60 || Mathf.Abs(rel.y) > 4) continue; if (!threats.TryGetValue(o, out var t)) threats[o] = t = new Threat();
                // only a rival driving at us counts, not us shaving past a parked car
                bool aimed = o.car.ForwardSpeed > 13 && Vector3.Dot(o.transform.forward, -rel.normalized) > .8f; if (Step(t, rel, o.car.Body.linearVelocity - me.car.Body.linearVelocity, aimed, Time.time, Mathf.Max(me.lastBump, o.lastBump))) { Dodged(o); return; }
            }
        }
        void Dodged(Vehicle o)
        {
            var T = GameTuning.I; if (!SlowMo.Trigger(T.dodgeSlow, T.dodgeTime, o)) return; SlowMo.I.dodge = true; Highlights.Dodge(o); me.car.turbo = Mathf.Min(100, me.car.turbo + T.dodgeTurbo); if (me.mods.reflex > 1) me.Mend(10); HUD.Moment("CLOSE CALL", "+" + Mathf.RoundToInt(T.dodgeTurbo) + " TURBO", Kit.Blue); ChaseCamera.Kick(.3f);
        }
    }
}
