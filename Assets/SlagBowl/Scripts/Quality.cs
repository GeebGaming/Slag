using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SlagBowl
{
    /// <summary>
    /// The graphics setting: Low, Medium, High or Ultra (the full look), or Auto, which starts from the graphics card's memory and steps down after a fight that ran too slowly.
    /// It only changes how things are drawn. Driving, damage, arenas and how many cars there are stay the same on every setting.
    /// </summary>
    public class Quality : MonoBehaviour
    {
        public static readonly string[] Names = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
        /// <summary>What the player picked: 0 to 3, or -1 for Auto.</summary>
        public static int Choice { get { return PlayerPrefs.GetInt("gfx", -1); } set { PlayerPrefs.SetInt("gfx", value); PlayerPrefs.Save(); Apply(); } }
        /// <summary>The level in use, 0 to 3.</summary>
        public static int Level { get; private set; } = 3;
        public static string Label { get { return Choice < 0 ? "AUTO (" + Names[Level] + ")" : Names[Level]; } }
        /// <summary>Steps through Auto, Low, Medium, High, Ultra.</summary>
        public static void Step(int s) { Choice = (Choice + 1 + s + 5) % 5 - 1; }

        /// <summary>How many lumps of fire and smoke an explosion throws out.</summary>
        public static float Fx { get { return Level <= 0 ? .55f : Level == 1 ? .8f : 1; } }
        /// <summary>The mirror is drawn once in this many frames.</summary>
        public static int MirrorEvery { get { return Level <= 0 ? 4 : Level == 1 ? 3 : 2; } }
        public static SoftShadowQuality Soft { get { return Level >= 3 ? SoftShadowQuality.High : Level == 2 ? SoftShadowQuality.Medium : SoftShadowQuality.Low; } }

        /// <summary>A guess from what the card reports. Auto corrects it after the first slow fight.</summary>
        static int Guess()
        {
            string n = SystemInfo.graphicsDeviceName.ToLower(); int mb = SystemInfo.graphicsMemorySize; bool shared = n.Contains("intel") && !n.Contains("arc") || n.Contains("radeon(tm) graphics") || n.Contains("vega");
            return shared || mb < 3500 ? 0 : mb < 5500 ? 1 : mb < 7500 ? 2 : 3;
        }

        static Quality I; static bool saved; static float dist, scale; static int msaa, cascades, map; static UpscalingFilterSelection filter;
        public static void Create()
        {
            if (Perf.Low || I) return; /* phones have their own setup */ I = new GameObject("Quality").AddComponent<Quality>(); DontDestroyOnLoad(I.gameObject); Apply();
        }
        static ScriptableRendererFeature Ao() { var a = UniversalRenderPipeline.asset; if (a) foreach (var d in a.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion) return f; return null; }

        public static void Apply()
        {
            var a = UniversalRenderPipeline.asset; if (!a || Perf.Low) return; if (!saved) { saved = true; dist = a.shadowDistance; scale = a.renderScale; msaa = a.msaaSampleCount; cascades = a.shadowCascadeCount; map = a.mainLightShadowmapResolution; filter = a.upscalingFilter; }
            int c = Choice, q = Level = Mathf.Clamp(c < 0 ? PlayerPrefs.GetInt("gfx_auto", Guess()) : c, 0, 3);
            a.shadowDistance = q >= 3 ? 160 : q == 2 ? 130 : q == 1 ? 90 : 60; a.shadowCascadeCount = q >= 2 ? 4 : 2; a.mainLightShadowmapResolution = q >= 2 ? 4096 : 2048; a.msaaSampleCount = q >= 3 ? 4 : q == 2 ? 2 : 1;
            a.renderScale = q >= 2 ? 1 : q == 1 ? .85f : .67f; a.upscalingFilter = q >= 2 ? filter : UpscalingFilterSelection.FSR; QualitySettings.meshLodThreshold = q >= 2 ? 1 : q == 1 ? 1.6f : 2.5f;
            var ao = Ao(); if (ao) ao.SetActive(q >= 2); Sun(RenderSettings.sun);
        }
        /// <summary>Gives an arena's sun the shadow softness of the current setting.</summary>
        public static void Sun(Light sun) { if (sun && !Perf.Low) sun.GetUniversalAdditionalLightData().softShadowQuality = Soft; }

        // ---- Auto: if a fight spent too long under 70 frames a second, the next one starts a step lower. Never in the middle of a fight, where the change would show.
        int frames, slow; bool was;
        void Update()
        {
            var G = GameManager.I; bool on = G && G.phase == GameManager.Phase.Fight && !G.paused && !Application.isEditor && Choice < 0; if (on) { frames++; if (Time.unscaledDeltaTime > 1 / 70f) slow++; }
            bool fight = G && (G.phase == GameManager.Phase.Fight || G.phase == GameManager.Phase.Cleared); if (was && !fight) { if (Choice < 0 && frames > 1200 && slow > frames * .2f && Level > 0) { PlayerPrefs.SetInt("gfx_auto", Level - 1); PlayerPrefs.Save(); Apply(); } frames = slow = 0; } was = fight;
        }
        /// <summary>The settings above live on shared project assets, so in the editor they are put back when play stops.</summary>
        void OnDestroy()
        {
            var a = UniversalRenderPipeline.asset; if (!Application.isEditor || !saved || !a) return; a.shadowDistance = dist; a.renderScale = scale; a.msaaSampleCount = msaa; a.shadowCascadeCount = cascades; a.mainLightShadowmapResolution = map; a.upscalingFilter = filter; QualitySettings.meshLodThreshold = 1; var ao = Ao(); if (ao) ao.SetActive(true); saved = false;
        }
    }
}
