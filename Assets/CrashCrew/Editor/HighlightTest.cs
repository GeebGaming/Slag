using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Records a scripted fight (a ram kill, a double wreck, big air), checks the clips, and renders one replay frame
    /// with the reel's overlay: DevBridge/highlights_test.txt and highlights_test.jpg.</summary>
    public static class HighlightTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        [MenuItem("Crash Crew/Test Highlight Reel")] static void Menu() { Run(); }
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Run(); }
        static object Get(object o, string f) { return o.GetType().GetField(f, F).GetValue(o); }
        static void Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var log = new StringBuilder();
            try
            {
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); var T = GameTuning.I; g.arena = Arena.Generate(0, 4242); g.phase = GameManager.Phase.Fight;
                var hl = new GameObject("hl").AddComponent<Highlights>(); typeof(Highlights).GetField("I", F).SetValue(null, hl);
                Vehicle Car(int c, Vector3 p, bool me) { var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c], p, Quaternion.identity, me ? "YOU" : "Rival " + c, me, new Mods(), 200, me ? 0 : c, PackModel.Kit[c]); g.vehicles.Add(v); return v; }
                var o = g.arena.nav.Nearest(Vector3.zero); var me = Car(0, o, true); var a = Car(1, o + new Vector3(20, 0, 0), false); var b = Car(2, o + new Vector3(-20, 0, 10), false); g.player = me;
                me.Give((int)WeaponId.RocketPods, 1); a.Give((int)WeaponId.TwinGuns, 1); b.Give((int)WeaponId.Laser, 1); GameObject rocket = null; Vector3 rv = Vector3.zero;
                Highlights.Fight(g.arena); log.AppendLine("arena generated=" + g.arena.generated + " id=" + g.arena.id + " seed=" + g.arena.seed);
                for (int s = 0; s < 400; s++)
                {
                    float t = s * .05f; me.transform.SetPositionAndRotation(o + new Vector3(Mathf.Cos(t * .5f) * 14, 0, Mathf.Sin(t * .5f) * 14), Quaternion.Euler(0, -t * .5f * Mathf.Rad2Deg, 0));
                    a.transform.position = o + new Vector3(18 - t, 0, 4); b.transform.position = o + new Vector3(-18 + t * .5f, 0, 10);
                    // shots: the rival's guns chatter at you, you aim your pods at him and let a rocket go, the other one burns a laser
                    if (me.Weapon != null) me.Weapon.root.rotation = Quaternion.LookRotation(a.transform.position - me.Weapon.root.position);
                    if (s % 3 == 0 && s < 80) { var m0 = a.transform.position + Vector3.up * 1.4f; FX.Muzzle(m0, (me.transform.position - m0).normalized, .9f); FX.Tracer(m0, me.transform.position + Vector3.up, new Color(1, .8f, .4f)); FX.Sparks(me.transform.position + Vector3.up, Vector3.up, 3); }
                    if (s == 70) { var m1 = me.Weapon.root.position + Vector3.up * .5f; rv = (a.transform.position - m1).normalized * 40; Projectile.Fire(me, T.weapons[(int)WeaponId.RocketPods], m1, rv, 1, null); rocket = GameObject.Find("Projectile"); FX.Muzzle(m1, rv.normalized, 2.4f); }
                    if (rocket) rocket.transform.position += rv * .05f;
                    if (s > 95 && s < 110 && s % 2 == 0) Streak.Draw(new[] { b.transform.position + Vector3.up * 1.3f, me.transform.position + Vector3.up }, new Color(1, .2f, .2f), .2f, .1f, 4);
                    if (s == 80) { FX.Explosion(a.transform.position, 7.5f, null); if (rocket) Object.DestroyImmediate(rocket); a.health = 0; Highlights.Style("FLATTENED"); Highlights.Kill(a, "Ramming"); }
                    if (s == 110) { b.health = 0; Highlights.Kill(b, "Machine gun"); } // a second wreck within 9 s: DOUBLE WRECK, merged into one clip
                    if (s == 250) Highlights.Air(me, 1.9f);
                    if (s == 330) Highlights.Dodge(a);
                    hl.Step(.05f);
                }
                typeof(Highlights).GetMethod("Flush", F).Invoke(hl, null);
                var clips = (System.Collections.IList)Get(hl, "clips"); log.AppendLine("clips=" + clips.Count);
                foreach (var c in clips) { var fr = (System.Collections.IList)Get(c, "frames"); var bm = (System.Collections.IList)Get(c, "booms"); var cars = (System.Collections.IDictionary)Get(c, "cars"); log.AppendLine("  " + Get(c, "label") + " | " + Get(c, "sub") + " | score " + Get(c, "score") + " | frames " + fr.Count + " | cars " + cars.Count + " | blasts " + bm.Count + " | span " + ((float)Get(fr[fr.Count - 1], "t") - (float)Get(fr[0], "t")).ToString("0.0") + " s"); }
                int bytes = 0; foreach (var c in clips)
                {
                    int maxBits = 0; foreach (var f in (System.Collections.IList)Get(c, "frames")) { bytes += 24 + ((System.Array)Get(f, "cars")).Length * 56; var bits = (System.Array)Get(f, "bits"); if (bits == null) continue; maxBits = Mathf.Max(maxBits, bits.Length); foreach (var bt in bits) bytes += 40 + ((System.Array)Get(bt, "pp")).Length * 40; }
                    var puffs = (System.Collections.IList)Get(c, "puffs"); bytes += puffs.Count * 72; var kinds = new System.Collections.Generic.Dictionary<string, int>(); foreach (var x in puffs) { var k = Get(x, "k").ToString(); kinds[k] = kinds.TryGetValue(k, out var n0) ? n0 + 1 : 1; }
                    var ks = new StringBuilder(); foreach (var kv in kinds) ks.Append(kv.Key + " " + kv.Value + ", ");
                    log.AppendLine("  " + Get(c, "label") + ": effects " + puffs.Count + " (" + ks + ") pieces " + ((System.Collections.IDictionary)Get(c, "looks")).Count + ", most in one frame " + maxBits);
                }
                log.AppendLine("approx clip memory " + bytes / 1024 + " KB");

                // one replay frame: rebuilt models at the first clip's moment, with the reel overlay
                var clip = clips[0]; var frames = (System.Collections.IList)Get(clip, "frames"); float moment = (float)Get(clip, "moment"); object at = frames[0]; foreach (var f in frames) if ((float)Get(f, "t") <= moment) at = f;
                foreach (var v in g.vehicles) v.gameObject.SetActive(false);
                foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (tr && tr.parent == null && (tr.name == "Projectile" || tr.name == "Debris")) tr.gameObject.SetActive(false);
                float showAt = moment - 1.65f; log.AppendLine("replay of clip 1 at " + (showAt - (float)Get(clip, "t0")).ToString("0.00") + " s in: " + hl.Preview(0, showAt));
                Vector3 focus = o; foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (go.name.StartsWith("Replay ") && go.transform.parent == null && go.activeSelf && go.name != "Replay piece") { focus = go.transform.position; if (go.name.Contains(T.vehicles[0].name)) break; }
                typeof(Highlights).GetMethod("BuildUI", F).Invoke(hl, null); ((UnityEngine.UI.Text)Get(hl, "label")).text = (string)Get(clip, "label"); ((UnityEngine.UI.Text)Get(hl, "sub")).text = (string)Get(clip, "sub"); ((UnityEngine.UI.Text)Get(hl, "count")).text = "1 / " + clips.Count; ((UnityEngine.UI.Image)Get(hl, "fade")).color = Color.clear;
                var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade();
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 50; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; cam.transform.position = focus + new Vector3(-12, 7, -14); cam.transform.LookAt(focus + Vector3.up * 1.2f + new Vector3(8, 0, 2));
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
                foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) { if (!cv.isRootCanvas) continue; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = .5f; }
                Canvas.ForceUpdateCanvases(); cam.Render(); cam.Render(); var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/highlights_test.jpg", tex.EncodeToJPG(88)); rt.Release();
            }
            catch (System.Exception e) { log.AppendLine("EXCEPTION " + e); }
            finally { File.WriteAllText("DevBridge/highlights_test.txt", log.ToString()); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = null; }
        }
    }
}
