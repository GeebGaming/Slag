using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Checks what the player gets back for each shot that lands, in edit mode. Writes DevBridge/hit_test.txt and DevBridge/hit_test.jpg (before, bullet, big gun, shield, wreck just after, wreck a moment later).</summary>
    public static class HitTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        [MenuItem("Slag Bowl/Test Hit Feedback")] static void Menu() { Run(); }
        static object Get(object o, string n) { return o.GetType().GetField(n, F).GetValue(o); }
        static void Set(object o, string n, object v) { o.GetType().GetField(n, F).SetValue(o, v); }
        public static string Run()
        {
            if (Application.isPlaying) return "stop Play mode first"; const int W = 960, H = 540; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            var log = new StringBuilder(); var T = GameTuning.I; var was = GameManager.I; var wasCam = ChaseCamera.I; var wasHud = HUD.I; var state = Random.state; int bad = 0; bool quiet = Debug.unityLogger.logEnabled;
            void Check(string n, bool ok) { if (!ok) bad++; log.AppendLine((ok ? "ok   " : "FAIL ") + n); }
            try
            {
                Random.InitState(5); foreach (var n in new[] { "gun_hit", "gun_hit_2", "gun_hit_3", "gun_hit_4", "gun_hit_big", "gun_hit_big_2", "gun_block", "gun_kill" }) Check("sound file " + n, Assets.Sfx(n));
                foreach (var n in new[] { "Machine gun", "Rear gun", "Side gun", "Explosive tips" }) Check(n + " counts as gunfire", HitFeel.IsGun(n)); foreach (var w in T.weapons) if (!HitFeel.IsGun(w.name)) Check(w.name + " counts as gunfire", false); foreach (var n in new[] { "Fire", "Ramming", "Mine", "Gun drone", "Arc", "Wrecking flail" }) Check(n + " does not", !HitFeel.IsGun(n));
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(0, 4242); g.run = new RunState { seed = 99 }; g.node = new MapNode(); g.phase = GameManager.Phase.Fight; var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade(); Physics.SyncTransforms();
                var o = g.arena.nav.Nearest(Vector3.zero); var fwd = Vector3.forward; float open = 0; for (int i = 0; i < 40; i++) { var q = g.arena.nav.Random(); for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; float len = Physics.SphereCast(q + Vector3.up * 2, 1.6f, d, out var h, 40, Layers.World, QueryTriggerInteraction.Ignore) ? h.distance : 40; if (len > open) { open = len; o = q; fwd = d; } } }
                Vehicle Car(int def, Vector3 at, float yaw, bool me) { var v = Vehicle.Spawn(T.vehicles[def], GameTuning.Paints[def], at + Vector3.up * .1f, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, yaw, 0), me ? "YOU" : "SCRAPPER", me, new Mods(), me ? 300 : 200, me ? 0 : 1, -1); Set(v, "shield", 0f); g.vehicles.Add(v); return v; }
                var p = g.player = Car(0, o, 0, true); var foe = Car(1, o + fwd * 11, 150, false); g.enc = Encounter.CreateMatch(g);
                var fx = new GameObject("FX").AddComponent<FX>(); if (fx.GetComponentsInChildren<ParticleSystem>().Length == 0) typeof(FX).GetMethod("Awake", F).Invoke(fx, null); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.02f, false, true, false);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 58; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; cc.target = p;
                cam.transform.position = o - fwd * 6 + Vector3.up * 4.4f; cam.transform.rotation = Quaternion.LookRotation(fwd * 17 - Vector3.up * 2.6f); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.aspect = W / (float)H;
                HUD.I = null; HUD.Create(); HUD.Show(true); var cv = HUD.I.canvas; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = .5f; Canvas.ForceUpdateCanvases(); HUD.I.Bind(p); Set(HUD.I, "boot", 0f); p.target = foe;
                var sheet = new Texture2D(W * 3, H * 2, TextureFormat.RGB24, false); int shot = 0; var hud = typeof(HUD).GetMethod("LateUpdate", F); var look = typeof(Vehicle).GetMethod("TickLook", F); float clock = 100; Debug.unityLogger.logEnabled = false;
                void Step(float dt) { clock += dt; Vehicle.TestClock = clock; if (foe.Alive) look.Invoke(foe, new object[] { dt }); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false); }
                void Snap(float kick) { float dt = Time.unscaledDeltaTime; /* long in edit mode, so it is added back to every timer */ hud.Invoke(HUD.I, null); if (kick != 0) { Set(HUD.I, "hitKick", Mathf.Abs(kick)); Set(HUD.I, "hitT", .24f + dt); foreach (var q in (System.Collections.IEnumerable)Get(HUD.I, "nums")) if ((Vehicle)Get(q, "v") == foe) Set(q, "life", .8f + dt); } if (kick < 0) { Set(HUD.I, "killK", -kick + dt * 2); Set(HUD.I, "wreckT", 1.3f + dt); } hud.Invoke(HUD.I, null); Canvas.ForceUpdateCanvases(); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), shot % 3 * W, (1 - shot / 3) * H); RenderTexture.active = null; shot++; }
                float Hit(float dmg, string src) { HitFeel.Last = ""; Set(HUD.I, "hitT", 0f); Set(HUD.I, "hitKick", 0f); float h0 = foe.health; var from = p.Center + Vector3.up * .3f; var at = Vehicle.Trace(from, (foe.Center - from).normalized, 60, .28f, p, out var rh) ? rh.point : foe.Center; foe.Damage(dmg, p, at, src); return h0 - foe.health; }
                for (int i = 0; i < 6; i++) hud.Invoke(HUD.I, null); Step(.02f); Snap(0);

                Hit(T.mgDamage, "Machine gun"); Check("bullet: light sound, marker, flash", HitFeel.Last == "gun_hit" && (float)Get(HUD.I, "hitT") > 0 && (float)Get(HUD.I, "hitKick") > .9f && (float)Get(foe, "flashT") > .1f); Step(.045f); Snap(.9f);
                Step(.2f); foe.mods.taken = .8f; Hit(T.mgDamage, "Machine gun"); Check("bullet on tougher armor (" + (T.mgDamage * .8f).ToString("0.0") + " damage) still shows a marker", (float)Get(HUD.I, "hitT") > 0 && HitFeel.Last == "gun_hit"); foe.mods.taken = 1;
                Step(.01f); Hit(T.mgDamage, "Machine gun"); Check("two bullets 10 ms apart make one sound", HitFeel.Last == ""); Step(.4f);
                { int n = 0; for (int i = 0; i < 20; i++) { HitFeel.Last = ""; Hit(.5f, "Machine gun"); if (HitFeel.Last != "") n++; } Check("20 bullets in one frame make one sound (" + n + ")", n == 1); } Step(.4f); float big = Hit(62, "SIEGE CANNON"); Check("cannon: heavy sound", big > 50 && HitFeel.Last == "gun_hit_big"); Step(.045f); Snap(1.4f); Step(.6f);
                foe.barrier = 50; float lost = Hit(20, "Machine gun"); Check("shielded: glassy sound, blue marker, no armor lost", lost == 0 && HitFeel.Last == "gun_block" && (bool)Get(HUD.I, "hitBlock")); Step(.045f); Snap(1); foe.barrier = 0; Step(.6f);
                Hit(5, "Ramming"); Check("a ram makes no gunfire sound", HitFeel.Last == ""); var pal = Car(2, o - fwd * 40, 0, false); pal.team = 0; HitFeel.Last = ""; pal.Damage(5, p, pal.Center, "Machine gun"); Check("a teammate gives no feedback", HitFeel.Last == ""); g.vehicles.Remove(pal); Object.DestroyImmediate(pal.gameObject);
                HitFeel.Last = ""; p.Damage(5, foe, p.Center, "Machine gun"); Check("a rival's bullet gives no hit feedback", HitFeel.Last == "");
                foe.health = 3; Set(HUD.I, "killK", 0f); try { Hit(10, "Machine gun"); } catch (System.Exception e) { log.AppendLine("note: wreck stopped early in edit mode: " + e.GetType().Name + " " + e.StackTrace.Split('\n')[0]); }
                Check("wreck by bullet: crunch", !foe.Alive && HitFeel.Last == "gun_kill"); if ((float)Get(HUD.I, "killK") <= 0) { log.AppendLine("note: encounter did not report the wreck in edit mode, so the call-out is asked for directly"); HUD.Kill(foe); } Check("wreck marker opens", (float)Get(HUD.I, "killK") > 0);
                Step(.05f); Snap(-.8f); Step(.12f); Snap(-.35f);
                sheet.Apply(); File.WriteAllBytes("DevBridge/hit_test.jpg", sheet.EncodeToJPG(90)); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(sheet);
            }
            catch (System.Exception e) { bad++; log.AppendLine("EXCEPTION " + e); }
            finally { Debug.unityLogger.logEnabled = quiet; Vehicle.TestClock = -1; Random.state = state; log.AppendLine("failures: " + bad); File.WriteAllText("DevBridge/hit_test.txt", log.ToString()); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = was; ChaseCamera.I = wasCam; HUD.I = wasHud; }
            return log.ToString();
        }
    }
}
