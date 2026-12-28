using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// <summary>Checks every machine gun upgrade outside Play mode: which rivals get hit, how fast it fires, how hot it gets and how often the second copy is offered (DevBridge/mg_test.txt).
    /// Look photographs them from above and from the chase view (DevBridge/mg_look.jpg).</summary>
    public static class MachineGunTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; const float Dt = 1 / 60f;
        static readonly MethodInfo gun = typeof(Vehicle).GetMethod("MachineGun", F); static GameManager g;
        static Vehicle Car(Vector3 at, bool me, Mods m = null, int car = 0) { var v = Vehicle.Spawn(GameTuning.I.vehicles[car], GameTuning.Paints[me ? 0 : 3], at, Quaternion.identity, me ? "YOU" : "Rival", me, m ?? new Mods(), 90000, me ? 0 : 1, -1); typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); g.vehicles.Add(v); if (me) g.player = v; return v; }
        static Mods With(params string[] ids) { var r = new RunState(); foreach (var i in ids) r.ups.Add(i); return r.Build(); }
        static float clock = 50;
        /// <summary>Holds the trigger; returns bullets fired by the front barrels.</summary>
        static void Hold(Vehicle v, float secs, bool cool = true, System.Action each = null) { v.fireMg = true; for (float t = 0; t < secs; t += Dt) { clock += Dt; Vehicle.TestClock = clock; if (cool) { v.heat = 0; v.overheated = false; } gun.Invoke(v, null); each?.Invoke(); } }

        [MenuItem("Slag Bowl/Test Machine Gun Upgrades")] static void Menu() { Run(); }
        public static string Run()
        {
            if (Application.isPlaying) return "stop Play mode first"; var b = new StringBuilder(); int bad = 0; void Is(string what, bool ok) { if (!ok) bad++; b.AppendLine((ok ? "ok   " : "FAIL ") + what); }
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var was = GameManager.I; var state = Random.state; bool log = Debug.unityLogger.logEnabled;
            try
            {
                Random.InitState(5); g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.run = new RunState { seed = 7 }; g.phase = GameManager.Phase.Fight; HUD.I = null; HUD.Create(); Debug.unityLogger.logEnabled = false;
                var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.position = new Vector3(0, -900.5f, 0); gr.transform.localScale = new Vector3(500, 1, 500); var o = new Vector3(0, -899.4f, 0);
                Vehicle[] Ring(float d) { return new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }.Select(q => Car(o + q * d, false)).ToArray(); }
                void Clear() { foreach (var v in g.vehicles.ToArray()) if (v) Object.DestroyImmediate(v.gameObject); g.vehicles.Clear(); }
                float[] Lost(Vehicle[] r) { return r.Select(v => v.maxHealth - v.health).ToArray(); } string S(float[] x) { return string.Join(" / ", x.Select(q => q.ToString("0"))); }
                // directions, with rivals in front, behind, left and right
                foreach (var (ids, hit) in new[] { (new string[0], 1), (new[] { "rear" }, 2), (new[] { "rear", "rear" }, 4) })
                {
                    var me = Car(o, true, With(ids)); var r = Ring(18); Physics.SyncTransforms(); me.target = r[0]; Hold(me, 2); var l = Lost(r); Is(ids.Length + " x Rear Gunner, damage in 2 s front/rear/left/right: " + S(l), l.Take(hit).All(q => q > 20) && l.Skip(hit).All(q => q == 0));
                    var mounts = me.GetComponentsInChildren<Transform>().Count(t => t.name == "Barrel"); Is("  extra barrels on the car: " + mounts, mounts == (hit - 1) * 2); Clear();
                }
                // fan
                float plain = 0; foreach (int n in new[] { 0, 1, 2 }) foreach (float d in new[] { 6f, 30f })
                {
                    var me = Car(o, true, With(Enumerable.Repeat("fan", n).ToArray())); var r = Car(o + Vector3.forward * d, false); var side = Car(o + new Vector3(d > 10 ? 3.2f : 5, 0, d), false); Physics.SyncTransforms(); me.target = r; Hold(me, 2); float a = 90000 - r.health, c = 90000 - side.health; if (n == 0 && d < 10) plain = a; b.AppendLine("     " + n + " x Scatter Shot at " + d + " m: " + a.ToString("0") + " on the target, " + c.ToString("0") + " on a car beside it"); if (n > 0 && d < 10) Is("  close-up total is " + ((a + c) / plain).ToString("0.00") + " x the plain gun", a + c > plain * 1.2f && a + c < plain * 2.6f); if (n > 0 && d > 10) Is("  spreads to the car beside it", c > 0); Clear();
                }
                // through cars: four in a line
                foreach (var (n, hit) in new[] { (0, 1), (1, 2), (2, 4) }) { var me = Car(o, true, With(Enumerable.Repeat("pierce", n).ToArray())); var r = new[] { 12f, 22, 32, 42 }.Select(z => Car(o + Vector3.forward * z, false)).ToArray(); Physics.SyncTransforms(); me.target = r[0]; Hold(me, 2); var l = Lost(r); Is(n + " x Punch-Through, four cars in a line: " + S(l), l.Take(hit).All(q => q > 10) && l.Skip(hit).All(q => q == 0)); Clear(); }
                // bounce: a wall ahead, the rival off to the side; then a wall that hides it until the second bounce
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = o + new Vector3(0, 5, 25); wall.transform.localScale = new Vector3(40, 12, 1);
                    foreach (int n in new[] { 0, 1 }) { var me = Car(o, true, With(Enumerable.Repeat("rico", n).ToArray())); var r = Car(o + new Vector3(-15, 0, 8), false); Physics.SyncTransforms(); Hold(me, 2); float a = 90000 - r.health; Is(n + " x Ricochet, rival beside you and a wall ahead: " + a.ToString("0"), n == 0 ? a == 0 : a > 15); Is("  you are not hit by your own bullets", me.health == me.maxHealth); Clear(); }
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.position = o + new Vector3(0, 5, -12); box.transform.localScale = new Vector3(24, 12, 1);
                    { var me = Car(o, true, With("rico", "rico")); Physics.SyncTransforms(); Hold(me, 1); Is("two bounces with nobody about: no errors", true); Clear(); } Object.DestroyImmediate(wall); Object.DestroyImmediate(box);
                }
                // rate of fire and heat
                foreach (int n in new[] { 0, 1, 2 })
                {
                    var me = Car(o, true, With(Enumerable.Repeat("gatling", n).ToArray())); int shots = 0, last = 0; var f = typeof(Vehicle).GetField("mgSide", F); void Count() { int s = (int)f.GetValue(me); if (s != last) { shots++; last = s; } } Physics.SyncTransforms(); Hold(me, 3, true, Count); shots = 0; Hold(me, 2, true, Count); float rate = shots / 2f;
                    float up = me.MgSpin; me.fireMg = false; for (int i = 0; i < 90; i++) { clock += Dt; Vehicle.TestClock = clock; gun.Invoke(me, null); } b.AppendLine("     " + n + " x Gatling Motor: " + rate.ToString("0.0") + " shots a second at full speed, spin " + up.ToString("0.00") + " then " + me.MgSpin.ToString("0.00") + " after letting go"); if (n == 0) plain = rate; else Is("  " + (rate / plain).ToString("0.00") + " x the plain gun", rate / plain > (n == 1 ? 1.5f : 2.1f)); Clear();
                }
                foreach (var ids in new[] { new string[0], new[] { "cold" }, new[] { "cold", "cold" }, new[] { "gatling" }, new[] { "gatling", "gatling" }, new[] { "gatling", "gatling", "cold", "cold" } })
                { var me = Car(o, true, With(ids)); Physics.SyncTransforms(); float t = 0; me.fireMg = true; while (!me.overheated && t < 60) { t += Dt; clock += Dt; Vehicle.TestClock = clock; me.heat = Mathf.Max(0, me.heat - GameTuning.I.mgCool * Dt * .25f); gun.Invoke(me, null); } b.AppendLine("     overheats after " + (t >= 60 ? "never" : t.ToString("0.0") + " s") + " with " + (ids.Length == 0 ? "no upgrades" : string.Join(", ", ids))); Clear(); }
                // explosive rounds: a car next to the target feels them
                foreach (int n in new[] { 0, 1, 2 }) { var me = Car(o, true, With(Enumerable.Repeat("tips", n).ToArray())); var r = Car(o + Vector3.forward * 20, false); var near = Car(o + new Vector3(4.2f, 0, 20), false); Physics.SyncTransforms(); me.target = r; Hold(me, 4); float a = 90000 - r.health, c = 90000 - near.health; Is(n + " x Explosive Tips, 4 s: " + a.ToString("0") + " on the target, " + c.ToString("0") + " on the car next to it", n == 0 ? c == 0 : c > 0); Clear(); }
                // everything at once, and what it costs
                { var me = Car(o, true, With("rear", "rear", "fan", "fan", "rico", "rico", "pierce", "pierce", "gatling", "gatling", "tips", "tips", "cold", "cold")); var r = Ring(20); Physics.SyncTransforms(); me.target = r[0]; var w = System.Diagnostics.Stopwatch.StartNew(); Hold(me, 3); b.AppendLine("     all upgrades maxed, 3 s: " + S(Lost(r)) + ", " + (w.Elapsed.TotalMilliseconds / 180).ToString("0.00") + " ms a frame"); Is("  all four rivals hit, you are not", Lost(r).All(q => q > 50) && me.health == me.maxHealth); Clear(); }
                // a rival without upgrades fires as before
                { var foe = Car(o, false); foe.hasGun = true; var me = Car(o + Vector3.forward * 20, true); Physics.SyncTransforms(); foe.target = me; Hold(foe, 2); Is("a rival's plain gun: " + (90000 - me.health).ToString("0"), me.health < 90000); Clear(); }
                // cards
                string[] steps = { "rear", "fan", "rico", "pierce", "gatling", "tips" }; foreach (var id in steps) { var u = Upgrade.Get(id); Is(u.name + " (" + u.rarity + "): " + u.TextAt(0) + " | then: " + u.TextAt(1), u.id == id && u.max == 2 && u.next != null && u.TextAt(1) != u.TextAt(0)); }
                int withStep = 0, any = 0, over = 0, gunCards = 0; const int N = 3000; for (int s = 0; s < N; s++) { var r = new RunState { seed = s, row = s % 6 }; r.ups.Add("rear"); if (r.Offers(3, 100, 0).Any(q => q.up != null && q.up.id == "rear")) withStep++; var e = new RunState { seed = s, row = s % 6 }; if (e.Offers(3, 100, 0).Any(q => q.up != null && q.up.id == "rear")) any++; if (e.Offers(3, 100, 0).Any(q => q.up != null && (steps.Contains(q.up.id) || q.up.id == "cold"))) gunCards++; r.ups.Add("rear"); if (r.Offers(3, 100, 0).Any(q => q.up != null && q.up.id == "rear")) over++; }
                b.AppendLine("     a reward screen shows Rear Gunner " + (100f * any / N).ToString("0.0") + "% of the time, " + (100f * withStep / N).ToString("0.0") + "% once you own the first; any machine gun card " + (100f * gunCards / N).ToString("0") + "%"); Is("  the second copy comes up more often, a third never", withStep > any * 3 && over == 0);
            }
            catch (System.Exception e) { bad++; b.AppendLine("CRASHED " + e); }
            finally { Debug.unityLogger.logEnabled = log; Vehicle.TestClock = -1; Random.state = state; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = was; g = null; }
            b.AppendLine("failures: " + bad); File.WriteAllText("DevBridge/mg_test.txt", b.ToString()); return b.ToString();
        }

        /// <summary>Rows: the plain gun, rear, all four, fan, ricochet, everything. Columns: from above, from the chase view, close on the car.</summary>
        public static string Look()
        {
            if (Application.isPlaying) return "stop Play mode first"; const int W = 900, H = 520; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var was = GameManager.I; var wasCam = ChaseCamera.I; var state = Random.state;
            var rows = new[] { new[] { "rear" }, new[] { "rear", "rear" }, new[] { "fan", "fan" }, new[] { "rico" }, new[] { "tips", "tips" } }; var sheet = new Texture2D(W * 3, H * rows.Length, TextureFormat.RGB24, false);
            try
            {
                Random.InitState(3); g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); var ar = Arena.Build(0); g.arena = ar; g.phase = GameManager.Phase.Fight; HUD.I = null; HUD.Create(); if (HUD.I) HUD.I.canvas.enabled = false; var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = ar.rig.Grade(); FX.Rig = ar.rig;
                var fx = new GameObject("FX").AddComponent<FX>(); if (fx.GetComponentsInChildren<ParticleSystem>().Length == 0) typeof(FX).GetMethod("Awake", F).Invoke(fx, null); var fly = typeof(FX).GetMethod("Fly", F); var burn = typeof(FX).GetMethod("Burn", F);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 58; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
                var o = new Vector3(0, 0, -50); if (Physics.Raycast(o + Vector3.up * 30, Vector3.down, out var gh, 60, 1)) o = gh.point; o += Vector3.up * .1f; cam.transform.position = o + new Vector3(0, 8, -20); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.02f, false, true, false);
                for (int row = 0; row < rows.Length; row++)
                {
                    bool rico = rows[row][0] == "rico"; var me = Car(o, true, With(rows[row])); var spots = rico ? new[] { new Vector3(-13, 0, 4) } : new[] { new Vector3(0, 0, 17), new Vector3(1, 0, -16), new Vector3(-15, 0, 1), new Vector3(15, 0, 0) }; foreach (var q in spots) Car(o + q, false, null, 1); GameObject wall = null; if (rico) { wall = Geo.Obj("Wall", Geo.Box(new Vector3(22, 5, 1)), Assets.Surface("hazard", Color.white, .3f), null, o + new Vector3(0, 2.4f, 16), Quaternion.identity); wall.AddComponent<BoxCollider>().size = new Vector3(22, 5, 1); }
                    Physics.SyncTransforms(); me.target = rico ? null : g.vehicles[1];
                    void Tick(float dt) { fly.Invoke(fx, new object[] { dt }); burn.Invoke(fx, new object[] { dt }); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false); }
                    for (int col = 0; col < 3; col++)
                    {
                        cam.transform.position = o + (col == 0 ? new Vector3(0, 34, -3) : col == 1 ? new Vector3(0, 6.5f, -13) : new Vector3(-6.5f, 3.4f, -6.5f)); cam.transform.LookAt(o + (col == 0 ? new Vector3(0, 0, rico ? 5 : .5f) : col == 1 ? new Vector3(0, 1.5f, 8) : new Vector3(0, .9f, 0))); int want = (int)typeof(Vehicle).GetField("mgCount", F).GetValue(me);
                        Hold(me, 1.2f, true, () => Tick(Dt)); int before; int guard = 0; var side = typeof(Vehicle).GetField("mgSide", F); do { before = (int)side.GetValue(me); Hold(me, Dt * .5f); if ((int)side.GetValue(me) != before && (rows[row][0] != "tips" || (int)typeof(Vehicle).GetField("mgCount", F).GetValue(me) == 0)) break; Tick(Dt); } while (++guard < 200); /* stop on the frame a shot leaves */ Tick(rows[row][0] == "tips" ? .06f : .018f);
                        cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (rows.Length - 1 - row) * H); RenderTexture.active = null;
                    }
                    foreach (var v in g.vehicles.ToArray()) if (v) Object.DestroyImmediate(v.gameObject); g.vehicles.Clear(); if (wall) Object.DestroyImmediate(wall); for (int i = 0; i < 100; i++) Tick(.05f);
                }
                sheet.Apply(); File.WriteAllBytes("DevBridge/mg_look.jpg", sheet.EncodeToJPG(90)); cam.targetTexture = null; rt.Release(); return "mg look done";
            }
            catch (System.Exception e) { return "EXC " + e; }
            finally { Vehicle.TestClock = -1; FX.Rig = null; Random.state = state; ChaseCamera.I = wasCam; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = was; g = null; Shader.SetGlobalVectorArray("_BlastCol", new Vector4[3]); Object.DestroyImmediate(sheet); }
        }
    }
}
