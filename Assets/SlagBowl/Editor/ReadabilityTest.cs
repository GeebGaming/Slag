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
    /// <summary>Can you follow a crowded boss fight? In edit mode: throws the same car with the same blasts with the old and new settings and measures how far the view swings,
    /// checks the cap on backup and the boss lock, and photographs a boss fight without and with the outlines. Writes DevBridge/readability_test.txt and .jpg.</summary>
    public static class ReadabilityTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public; const float Dt = .02f;
        [MenuItem("Slag Bowl/Test Fight Readability")] static void Menu() { Run(); }
        static object Get(object o, string n) { return o.GetType().GetField(n, F).GetValue(o); }
        static void Set(object o, string n, object v) { o.GetType().GetField(n, F).SetValue(o, v); }
        static GameObject Hold(string n) { return new GameObject(n); }

        /// <summary>Editor bridge: tries one strength for repeat blasts without changing the setting for good.</summary>
        public static string Push(string share) { float was = GameTuning.I.repeatPush; GameTuning.I.repeatPush = float.Parse(share, System.Globalization.CultureInfo.InvariantCulture); try { return Run(); } finally { GameTuning.I.repeatPush = was; } }
        public static string Run()
        {
            if (Application.isPlaying) return "stop Play mode first"; var log = new StringBuilder(); int bad = 0; void Check(string n, bool ok) { if (!ok) bad++; log.AppendLine((ok ? "ok   " : "FAIL ") + n); }
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var T = GameTuning.I; var was = GameManager.I; var wasCam = ChaseCamera.I; var wasHud = HUD.I; var state = Random.state; var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime;
            bool steady = T.steadyCamera, stand = T.standout; float brace = T.braceTime; bool quiet = Debug.unityLogger.logEnabled;
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup(); var g = Hold("gm").AddComponent<GameManager>(); GameManager.I = g; g.run = new RunState { seed = 99 }; g.node = new MapNode(); g.phase = GameManager.Phase.Fight;
                var cam = Hold("Cam").AddComponent<Camera>(); cam.fieldOfView = 62; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; var late = typeof(ChaseCamera).GetMethod("LateUpdate", F); var step = typeof(CarController).GetMethod("FixedUpdate", F);

                // ---- the same barrage, old and new
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, 299.5f, 0); ground.transform.localScale = new Vector3(900, 1, 900); Physics.SyncTransforms(); var sums = new float[2, 4];
                for (int now = 0; now < 2; now++) for (int seed = 0; seed < 10; seed++)
                {
                    T.steadyCamera = now == 1; T.braceTime = now == 1 ? brace : -1; Random.InitState(seed * 7 + 3); g.vehicles.Clear();
                    var v = Vehicle.Spawn(T.vehicles[0], Color.red, new Vector3(0, 300.6f, -100), Quaternion.identity, "YOU", true, new Mods(), 300, 0); v.health = v.maxHealth = 1e6f; g.vehicles.Add(v); g.player = v; cc.target = v; ChaseCamera.TestDt = Dt; Physics.SyncTransforms();
                    for (int i = 0; i < 25; i++) { step.Invoke(v.car, null); Physics.Simulate(Dt); } v.car.Body.linearVelocity = Vector3.forward * 28; cc.Snap(); float yaw = cam.transform.eulerAngles.y, swing = 0, fast = 0, air = 0, over = 0;
                    var r = new System.Random(seed); int strikes = 0;
                    for (int n = 0; n < 300; n++)
                    {
                        if (n >= 20 && n % 8 == 4 && strikes < 9) { strikes++; float a = (float)r.NextDouble() * 6.283f, q = 1.5f + (float)r.NextDouble() * 2; var at = v.Center + new Vector3(Mathf.Cos(a) * q, -.6f, Mathf.Sin(a) * q); Physics.SyncTransforms(); Explode.Damage(at, 5.5f, 0, 7, null, null, "Artillery"); }
                        v.car.cmd = new DriveCommand { throttle = 1 }; step.Invoke(v.car, null); Physics.Simulate(Dt); late.Invoke(cc, null); float y = cam.transform.eulerAngles.y, d = Mathf.Abs(Mathf.DeltaAngle(yaw, y)); yaw = y; swing += d; fast = Mathf.Max(fast, d / Dt); if (!v.car.Grounded) air += Dt; if (v.transform.up.y < .3f) over += Dt;
                    }
                    sums[now, 0] += swing / 10; sums[now, 1] += fast / 10; sums[now, 2] += air / 10; sums[now, 3] += over / 10; g.vehicles.Clear(); Object.DestroyImmediate(v.gameObject);
                }
                for (int i = 0; i < 2; i++) log.AppendLine((i == 0 ? "old" : "new") + ": view swings " + sums[i, 0].ToString("0") + " deg in 6 s, fastest " + sums[i, 1].ToString("0") + " deg/s, wheels off the ground " + sums[i, 2].ToString("0.0") + " s, tipped over " + sums[i, 3].ToString("0.0") + " s");
                Check("the view swings less when thrown", sums[1, 0] < sums[0, 0] * .7f); Check("the car lands sooner", sums[1, 2] < sums[0, 2]); Check("but it is still thrown", sums[1, 2] > .5f);
                { var c = Hold("brace").AddComponent<CarController>(); float a = c.Brace(3.5f), b = c.Brace(7), d = c.Brace(7); Check("a weak blast does not use up a strong one: " + a.ToString("0.00") + ", " + b.ToString("0.00") + ", " + d.ToString("0.00"), a == 1 && b >= .5f && d == T.repeatPush); Object.DestroyImmediate(c.gameObject); }
                T.steadyCamera = steady; T.braceTime = brace; Object.DestroyImmediate(ground);

                // ---- the fight scene
                Random.InitState(5); g.arena = Arena.Generate(0, 4242); Physics.SyncTransforms(); var post = Hold("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade(); var o = g.arena.nav.Nearest(Vector3.zero); var fwd = Vector3.forward; float open = 0;
                for (int i = 0; i < 60; i++) { var q = g.arena.nav.Random(); for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; float len = Physics.SphereCast(q + Vector3.up * 2, 3, d, out var h, 60, Layers.World, QueryTriggerInteraction.Ignore) ? h.distance : 60; if (len > open) { open = len; o = q; fwd = d; } } } var right = Vector3.Cross(Vector3.up, fwd);
                Vehicle Car(int def, Vector3 at, float yaw, string n) { var hit = Physics.Raycast(at + Vector3.up * 20, Vector3.down, out var h, 60, Layers.World, QueryTriggerInteraction.Ignore) ? h.point : at; var v = Vehicle.Spawn(T.vehicles[def], GameTuning.Paints[n == "YOU" ? 0 : 6], hit + Vector3.up * .1f, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, yaw, 0), n, n == "YOU", new Mods(), 300, n == "YOU" ? 0 : 1, -1); g.vehicles.Add(v); return v; }
                g.vehicles.Clear(); var p = g.player = Car(0, o, 0, "YOU"); var boss = Car(3, o + fwd * 30 + right * 5, 170, "THE FOREMAN"); boss.boss = true; Car(1, o + fwd * 17 - right * 1.5f, 150, "SCRAPPER"); Car(2, o + fwd * 21 + right * 11, 200, "PODDER"); Car(1, o - fwd * 14 + right * 9, 0, "RAMMER"); g.enc = Encounter.CreateMatch(g); g.enc.boss = boss; Physics.SyncTransforms();

                // ---- lock and backup
                p.target = boss; Check("the boss keeps the lock with a minion nearer", PlayerDriver.Find(p) == boss); p.target = null; Check("a nearer minion can still be picked first", PlayerDriver.Find(p) != boss);
                var other = Hold("enc").AddComponent<Encounter>(); foreach (var f in typeof(Encounter).GetFields(F)) if (!f.IsStatic && !f.IsLiteral && f.DeclaringType == typeof(Encounter) && !f.IsInitOnly) f.SetValue(other, f.GetValue(g.enc)); Set(other, "pending", 0); Set(other, "backup", 8); var call = typeof(Encounter).GetMethod("Backup", F); g.vehicles.RemoveRange(2, 3); if (Get(other, "rnd") == null) Set(other, "rnd", new System.Random(1));
                for (int i = 0; i < 200; i++) call.Invoke(other, new object[] { .1f }); Check("backup stops at " + T.bossGuards + " (" + Get(other, "pending") + " on the way, " + Get(other, "backup") + " waiting)", (int)Get(other, "pending") == T.bossGuards && (int)Get(other, "backup") == 8 - T.bossGuards); Object.DestroyImmediate(other.gameObject); g.vehicles.Clear(); foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None)) if (v.gameObject.scene == sc) g.vehicles.Add(v);

                // ---- pictures: without, with, and with the boss behind
                const int W = 1280, H = 720; var fx = Hold("FX").AddComponent<FX>(); if (fx.GetComponentsInChildren<ParticleSystem>().Length == 0) typeof(FX).GetMethod("Awake", F).Invoke(fx, null); typeof(FX).GetField("I", F).SetValue(null, fx); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.02f, false, true, false);
                var so = Hold("Standout").AddComponent<Standout>(); Standout.I = so; cc.target = p; ChaseCamera.TestDt = Dt; cc.Snap(); for (int i = 0; i < 30; i++) late.Invoke(cc, null);
                foreach (var at in new[] { o + fwd * 9 - right * 3, o + fwd * 20 + right * 2, o + fwd * 24 + right * 8, o + fwd * 2 + right * 2 }) FX.Explosion(at + Vector3.up * .5f, 6, null); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) for (int i = 0; i < 30; i++) ps.Simulate(.025f, false, false, false);
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.aspect = W / (float)H; HUD.I = null; HUD.Create(); HUD.Show(true); var cv = HUD.I.canvas; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = .5f; Canvas.ForceUpdateCanvases(); HUD.I.Bind(p); Set(HUD.I, "boot", 0f); p.target = null; var hud = typeof(HUD).GetMethod("LateUpdate", F); Debug.unityLogger.logEnabled = false;
                var sheet = new Texture2D(W, H * 3, TextureFormat.RGB24, false);
                for (int shot = 0; shot < 3; shot++)
                {
                    T.standout = shot > 0; if (shot == 2) { p.transform.rotation *= Quaternion.Euler(0, 115, 0); Physics.SyncTransforms(); cc.Snap(); for (int i = 0; i < 40; i++) late.Invoke(cc, null); } for (int i = 0; i < 4; i++) hud.Invoke(HUD.I, null); Canvas.ForceUpdateCanvases();
                    if (T.standout) for (int i = 0; i < 40; i++) so.Draw(g, cc, Dt); cam.Render(); if (T.standout) so.Draw(g, cc, Dt); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), 0, (2 - shot) * H); RenderTexture.active = null;
                    if (shot == 1) { log.AppendLine("outline strength: you " + so.Strength(p).ToString("0.00") + ", boss " + so.Strength(boss).ToString("0.00")); Check("the boss is outlined", so.Strength(boss) >= .55f); Check("your car is outlined behind a blast", so.Strength(p) > .3f); }
                    if (shot == 2) Check("arrows for rivals out of view", ((System.Collections.ICollection)Get(HUD.I, "around")).Count > 0);
                }
                sheet.Apply(); File.WriteAllBytes("DevBridge/readability_test.jpg", sheet.EncodeToJPG(90)); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(sheet);
            }
            catch (System.Exception e) { bad++; log.AppendLine("EXCEPTION " + e); }
            finally { Debug.unityLogger.logEnabled = quiet; ChaseCamera.TestDt = -1; T.steadyCamera = steady; T.standout = stand; T.braceTime = brace; Standout.Clear(); Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; Random.state = state; log.AppendLine("failures: " + bad); File.WriteAllText("DevBridge/readability_test.txt", log.ToString()); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = was; ChaseCamera.I = wasCam; HUD.I = wasHud; }
            return log.ToString();
        }
    }
}
