using System.Collections;
using System.IO;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Play mode photos of an arena for judging the art style. Dev bridge: call CrashCrew.EditorTools.ComicTest.Go arena,name[,rig]
    /// Writes DevBridge/look_(name)_0..3.jpg: driving view, a street at car height, a rival up close, and an explosion. Same spots every time, so two runs can be compared. A name starting with before is shot in the older realistic look.</summary>
    public static class ComicTest
    {
        public class Runner : MonoBehaviour { }
        public static string Go(string a) { if (!Application.isPlaying) return "not playing"; FinaleTest.Keep(); var s = a.Split(','); Cheats.Rig = s.Length > 2 ? int.Parse(s[2]) : -1; var r = new GameObject("ComicTest").AddComponent<Runner>(); Object.DontDestroyOnLoad(r.gameObject); r.StartCoroutine(Run(int.Parse(s[0]), s[1], r.gameObject)); return "started"; }
        /// <summary>Compiles the comic shaders the way a browser build would and lists anything that fails.</summary>
        public static string Browser()
        {
            var b = new System.Text.StringBuilder(); string[][] keys = { new string[0], new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_CLUSTER_LIGHT_LOOP", "_SCREEN_SPACE_OCCLUSION", "_SHADOWS_SOFT" }, new[] { "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS" } };
            foreach (var n in new[] { "Surface", "Sky", "Terrain", "Crowd", "Screen" })
            {
                var sub = UnityEditor.ShaderUtil.GetShaderData(Resources.Load<Shader>("Shaders/" + n)).GetSubshader(0);
                for (int p = 0; p < sub.PassCount; p++) foreach (var k in n == "Surface" && p == 0 ? keys : new[] { keys[0] }) foreach (var stage in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment })
                    { var r = sub.GetPass(p).CompileVariant(stage, k, UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x, UnityEditor.BuildTarget.WebGL); if (!r.Success && stage == UnityEditor.Rendering.ShaderType.Vertex || r.Messages.Length > 0) foreach (var m in r.Messages) b.Append(n + " pass " + p + " " + m.severity + ": " + m.message + " line " + m.line + " | "); b.Append(n[0] + (r.Success ? "+" : "-") + " "); }
            }
            return b.ToString();
        }
        static IEnumerator Run(int arena, string name, GameObject me)
        {
            var G = GameManager.I; bool async_ = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false; int sync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; Time.timeScale = 1; Random.InitState(7); DevTest.Match("0," + arena + ",3,0,0"); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 25) yield return null;
            var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; p.maxHealth = p.health = 900; Vehicle foe = null; foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; foe = v; }
            // the most open view from a fixed spot
            var at = G.arena.nav.Nearest(new Vector3(0, 0, -G.arena.half * .55f)); float open = 0; var face = Quaternion.identity; for (int k = -3; k <= 3; k++) { var q = Quaternion.Euler(0, k * 15, 0); float d = Physics.SphereCast(at + Vector3.up * 3, 1.6f, q * Vector3.forward, out var wall, 90, Layers.World, QueryTriggerInteraction.Ignore) ? wall.distance : 90; if (d > open + 3) { open = d; face = q; } }
            if (arena == 3) { at = new Vector3(23, 0, -98); face = Quaternion.identity; } p.car.Teleport(at + Vector3.up * .4f, face); foe.car.Teleport(G.arena.nav.Nearest(at + face * new Vector3(5, 0, 20)) + Vector3.up * .5f, face * Quaternion.Euler(0, 130, 0)); yield return new WaitForSeconds(2.5f);
            float ms = 0; int n = 0; for (float s = 0; s < 2; s += Time.unscaledDeltaTime) { ms += Time.unscaledDeltaTime; n++; yield return null; }
            IEnumerator Snap(int i) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes("DevBridge/look_" + name + "_" + i + ".jpg", t.EncodeToJPG(88)); Object.Destroy(t); }
            yield return Snap(0); G.cam.enabled = false; var c = G.cam.cam.transform; G.cam.cam.fieldOfView = 55; HUD.I.canvas.enabled = false;
            c.position = at + face * new Vector3(-6, 4.5f, -9); c.LookAt(at + face * new Vector3(4, 5, 30)); yield return null; yield return Snap(1);
            c.position = p.transform.position + face * new Vector3(3.6f, 1.5f, 5.2f); c.LookAt(p.transform.position + Vector3.up * .9f); yield return null; yield return Snap(2);
            c.position = at + face * new Vector3(0, 4, -6); c.LookAt(foe.Center); foe.Damage(1e6f, p, foe.Center, "Test"); yield return new WaitForSeconds(.35f); yield return Snap(3);
            HUD.I.canvas.enabled = true; G.cam.enabled = true; QualitySettings.vSyncCount = sync; Cheats.Rig = -1; UnityEditor.ShaderUtil.allowAsyncCompilation = async_; Debug.Log("COMICTEST " + name + " " + G.arena.name + " rig " + G.arena.rig.name + " at " + at + " ms " + (ms / n * 1000).ToString("0.00") + " screen " + Screen.width + "x" + Screen.height + " | " + FinaleTest.Restore()); Object.Destroy(me);
        }
    }
}
