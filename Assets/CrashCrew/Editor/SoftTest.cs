using System.Collections;
using System.IO;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Play mode photos of the rounded models next to the old sharp ones. Dev bridge: call CrashCrew.EditorTools.SoftTest.Go 0,name (sharp) or 1,name (rounded), optional third number: arena.
    /// Writes DevBridge/soft_(name)_0..4.jpg: car front, car rear, loose props, scrapyard, damaged car. The save is kept and put back.</summary>
    public static class SoftTest
    {
        public class Runner : MonoBehaviour { }
        public static string Go(string a) { if (!Application.isPlaying) return "not playing"; FinaleTest.Keep(); var s = a.Split(','); Soft.On = s[0] == "1"; var r = new GameObject("SoftTest").AddComponent<Runner>(); Object.DontDestroyOnLoad(r.gameObject); r.StartCoroutine(Run(s[1], s.Length > 2 ? int.Parse(s[2]) : 0, r.gameObject)); return "started"; }
        /// <summary>Not in Play mode: builds the Viper sharp and rounded (both bodies) and compares everything the game reads from the model, then drives both. Writes nothing to the save.</summary>
        public static string Same(string _)
        {
            var b = new System.Text.StringBuilder(); var T = GameTuning.I; var home = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); var mode = Physics.simulationMode; var sc = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive); UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Layers.Setup(); var fix = typeof(CarController).GetMethod("FixedUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = Vector3.down * .5f; ground.transform.localScale = new Vector3(4000, 1, 4000);
                for (int id = 0; id < T.vehicles.Length; id++) foreach (int kit in id < PackModel.Kit.Length ? new[] { -1, PackModel.Kit[id] } : new[] { -1 })
                {
                    if (T.vehicles[id].name == MechBoss.Name) continue;
                    var res = new string[2]; for (int on = 0; on < 2; on++)
                    {
                        Soft.On = on == 1; var v = Vehicle.Spawn(T.vehicles[id], GameTuning.Paints[0], Vector3.up * .6f, Quaternion.identity, "TEST", true, new Mods(), 100, 0, kit); var g = v.rig; var s = new System.Text.StringBuilder(); s.Append("bounds " + g.bounds.ToString("F3") + " socket " + g.socket.localPosition.ToString("F3") + " ram " + g.ram.localPosition.ToString("F3"));
                        foreach (var c in v.GetComponentsInChildren<Collider>(true)) s.Append(" col " + c.GetType().Name + (c is BoxCollider x ? x.center.ToString("F3") + x.size.ToString("F3") : c.bounds.ToString("F3"))); for (int i = 0; i < g.pivots.Count; i++) s.Append(" w " + g.pivots[i].ToString("F3") + g.radii[i].ToString("F3")); foreach (var p in g.plates) s.Append(" pl " + p.localPosition.ToString("F3")); foreach (var p in g.pipes) s.Append(" ex " + p.p.ToString("F3")); int pan = 0; foreach (Transform t in g.body) if (t.name == "FENDER" || t.name == "HOOD" || t.name == "TRUNK") pan++; s.Append(" panels " + pan);
                        Physics.SyncTransforms(); for (int i = 0; i < 200; i++) { v.car.cmd = new DriveCommand { throttle = i < 40 ? 0 : 1, steer = i > 120 ? 1 : 0 }; fix.Invoke(v.car, null); Physics.Simulate(.02f); } s.Append(" after 4 s at " + v.transform.position.ToString("F2") + " speed " + v.car.Body.linearVelocity.magnitude.ToString("F2")); res[on] = s.ToString(); Object.DestroyImmediate(v.gameObject);
                    }
                    b.Append("kit " + kit + (res[0] == res[1] ? " SAME " + res[0] : " DIFFERENT\n" + res[0] + "\n" + res[1]) + " | ");
                }
            }
            catch (System.Exception e) { b.Append("EXC " + e); }
            finally { Soft.On = true; Physics.simulationMode = mode; UnityEngine.SceneManagement.SceneManager.SetActiveScene(home); UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc, true); }
            return "SAMETEST " + b;
        }
        static IEnumerator Run(string name, int arena, GameObject me)
        {
            var G = GameManager.I; bool async_ = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = false; Time.timeScale = 1; Cheats.Rig = 1; Random.InitState(7); DevTest.Match("0," + arena + ",3,0,0"); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 25) yield return null;
            var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; p.maxHealth = p.health = 9000; foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; v.car.Teleport(new Vector3(0, .6f, G.arena.half * .8f), Quaternion.identity); }
            var at = G.arena.nav.Nearest(new Vector3(0, 0, -G.arena.half * .55f)); float open = 0; var face = Quaternion.identity; for (int k = -3; k <= 3; k++) { var q = Quaternion.Euler(0, k * 15, 0); float d = Physics.SphereCast(at + Vector3.up * 3, 1.6f, q * Vector3.forward, out var wall, 90, Layers.World, QueryTriggerInteraction.Ignore) ? wall.distance : 90; if (d > open + 3) { open = d; face = q; } }
            p.car.Teleport(at + Vector3.up * .4f, face); Vector3 W(float x, float y, float z) { return at + face * new Vector3(x, y, z); } float yaw = face.eulerAngles.y;
            Prop.Make(PropKind.Cone, W(-6, 0, 9), yaw, null); Prop.Make(PropKind.Cone, W(-4.8f, 0, 8.4f), yaw + 20, null); Prop.Make(PropKind.Barrier, W(-2.6f, 0, 9.4f), yaw + 8, null); for (int i = 0; i < 3; i++) Prop.Make(PropKind.Tire, W(-.4f, .18f + i * .35f, 9), yaw, null); Prop.Make(PropKind.Can, W(1.2f, 0, 9.2f), yaw, null); Prop.Make(PropKind.Box, W(2.8f, 0, 9), yaw + 25, null); Prop.Make(PropKind.Box, W(4.1f, 0, 9.6f), yaw - 10, null);
            yield return new WaitForSeconds(2.5f); IEnumerator Snap(int i) { yield return null; yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes("DevBridge/soft_" + name + "_" + i + ".jpg", t.EncodeToJPG(90)); Object.Destroy(t); }
            G.cam.enabled = false; var c = G.cam.cam.transform; G.cam.cam.fieldOfView = 40; HUD.I.canvas.enabled = false; var o = p.transform.position;
            c.position = o + face * new Vector3(4.6f, 2.5f, 6.2f); c.LookAt(o + Vector3.up * .7f); yield return Snap(0); c.position = o + face * new Vector3(-5, 2.8f, -6.4f); c.LookAt(o + Vector3.up * .7f); yield return Snap(1);
            c.position = W(-1, 2.6f, 1.6f); c.LookAt(W(-1, .5f, 9.2f)); yield return Snap(2);
            // the nearest crate, with whatever stands behind it
            Transform near = null; float bd = 1e9f; foreach (Transform t in G.arena.transform) if ((t.name == "Crate" || t.name == "Barrel") && (t.position - at).sqrMagnitude < bd) { bd = (t.position - at).sqrMagnitude; near = t; } Transform can = null; bd = 1e9f; if (near) foreach (Transform t in G.arena.transform) if (t.name == "Container" && (t.position - near.position).sqrMagnitude < bd) { bd = (t.position - near.position).sqrMagnitude; can = t; }
            if (near) { var n = near.position; var dir = can ? Vector3.ProjectOnPlane(n - can.position, Vector3.up).normalized : Vector3.back; c.position = n + dir * 9 + Vector3.up * 3.2f; c.LookAt(n + Vector3.up * .8f); yield return Snap(3); }
            p.Rough(0, 1 << 4, 1, 3); c.position = o + face * new Vector3(4.6f, 2.5f, 6.2f); c.LookAt(o + Vector3.up * .7f); yield return Snap(4);
            var std = Vehicle.Spawn(GameTuning.I.vehicles[0], p.color, W(-7, .6f, 0), face, "TEST", false, new Mods(), 900, 1, -1); yield return new WaitForSeconds(1.2f); var so = std.transform.position; c.position = so + face * new Vector3(4.6f, 2.5f, 6.2f) * .95f; c.LookAt(so + Vector3.up * .7f); p.gameObject.SetActive(false); yield return Snap(5); p.gameObject.SetActive(true); Object.Destroy(std.gameObject);
            // every other car, then the alternate bodies
            if (arena == 0) for (int set = 0; set < 3; set++)
                {
                    var row = new System.Collections.Generic.List<GameObject>(); int cars = GameTuning.I.vehicles.Length; for (int i = 0; i < 5; i++) { int id = set == 2 ? i + 1 : 1 + set * 5 + i; if (id >= cars) continue; var v = Vehicle.Spawn(GameTuning.I.vehicles[id], GameTuning.Paints[id % GameTuning.Paints.Length], W(-9 + i * 4.6f, .6f, 2), face * Quaternion.Euler(0, 28, 0), "TEST", false, new Mods(), 900, 1, set == 2 && id < PackModel.Kit.Length ? PackModel.Kit[id] : -1); row.Add(v.gameObject); }
                    p.gameObject.SetActive(false); c.position = W(0, 5.4f, 17); c.LookAt(W(0, .4f, 2)); foreach (var pr in Object.FindObjectsByType<Prop>(FindObjectsSortMode.None)) if ((pr.transform.position - W(0, 0, 8)).sqrMagnitude < 150) Object.Destroy(pr.gameObject); yield return new WaitForSeconds(1); yield return Snap(6 + set); foreach (var g in row) Object.Destroy(g); yield return null;
                }
            if (arena == 0)
            {   // pickups and the mech
                p.gameObject.SetActive(false); var show = new System.Collections.Generic.List<GameObject>(); int at9 = 0; foreach (PickupKind k in System.Enum.GetValues(typeof(PickupKind))) show.Add(Pickup.Create(k, WeaponId.Cannon, W(-5 + at9++ * 2.4f, .1f, 9)).gameObject);
                var hold = new GameObject("Mech show").transform; hold.SetPositionAndRotation(W(5, 0, 0), face * Quaternion.Euler(0, 20, 0)); show.Add(hold.gameObject); MechBoss.Build(MechBoss.Def, hold, null); yield return new WaitForSeconds(.6f);
                c.position = W(0, 3.2f, 17); c.LookAt(W(0, 2, 6)); yield return Snap(9); foreach (var g in show) if (g) Object.Destroy(g); yield return null;
            }
            p.gameObject.SetActive(true);
            foreach (var pr in Object.FindObjectsByType<Prop>(FindObjectsSortMode.None)) if ((pr.transform.position - W(0, 0, 8)).sqrMagnitude < 150) Object.Destroy(pr.gameObject); /* or the next run stands its props inside these */
            // frame time from the driving view, without vsync
            HUD.I.canvas.enabled = true; G.cam.enabled = true; int sync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; yield return new WaitForSeconds(1); float ms = 0; int fr = 0; while (ms < 4) { ms += Time.unscaledDeltaTime; fr++; yield return null; } QualitySettings.vSyncCount = sync;
            Cheats.Rig = -1; UnityEditor.ShaderUtil.allowAsyncCompilation = async_; int tris = 0; foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (f.sharedMesh && f.sharedMesh.isReadable) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tris += (int)f.sharedMesh.GetIndexCount(i) / 3;
            Debug.Log("SOFTTEST " + name + " at " + at + " crate " + (near ? near.position.ToString() : "none") + " frame ms " + (ms / fr * 1000).ToString("0.00") + " scene tris " + tris + " bounds " + p.rig.bounds + " wheel " + p.rig.radii[0] + " | " + Soft.Count("") + FinaleTest.Restore()); Soft.On = true; Object.Destroy(me);
        }
    }
}
