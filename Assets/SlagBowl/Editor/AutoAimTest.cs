using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>The player's roof gun may only follow rivals with a scope upgrade; a rival's gun always may. Runs in edit mode, writes DevBridge/autoaim_test.txt.</summary>
    public static class AutoAimTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        [MenuItem("Slag Bowl/Test Roof Gun Auto Aim")] static void Menu() { Run(); }
        static string Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var log = new StringBuilder(); var T = GameTuning.I; var was = GameManager.I; int bad = 0;
            try
            {
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(0, 4242); g.phase = GameManager.Phase.Fight; var o = g.arena.nav.Nearest(Vector3.zero) + Vector3.up * .5f;
                Vehicle Car(Vector3 at, bool me, int team, Mods m) { var v = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], at, Quaternion.identity, me ? "YOU" : "FOE", me, m, 300, team, -1); g.vehicles.Add(v); return v; }
                var foe = Car(o + new Vector3(9, 0, 12), false, 1, new Mods()); var aim = typeof(Vehicle).GetMethod("AimTurret", F); var upd = typeof(PlayerDriver).GetMethod("Update", F);
                var cases = new (string n, bool me, Mods m, bool track)[] { ("player, no scope", true, new Mods(), false), ("player, targeting scope", true, new Mods { scope = 1 }, true), ("player, x-ray scope", true, new Mods { xray = 1 }, true), ("rival", false, new Mods(), true) };
                foreach (var c in cases)
                {
                    var v = Car(o, c.me, c.me ? 0 : 2, c.m);
                    if (c.me) { g.player = v; var d = v.gameObject.AddComponent<PlayerDriver>(); typeof(PlayerDriver).GetField("v", F).SetValue(d, v); g.phase = GameManager.Phase.Menu; upd.Invoke(d, null); g.phase = GameManager.Phase.Fight; } // the real driver decides
                    foreach (int w in new[] { (int)WeaponId.Cannon, (int)WeaponId.MissileRack, (int)WeaponId.Mortar, (int)WeaponId.Laser })
                    {
                        v.Give(w, 1); v.Select(w); v.target = foe; for (int i = 0; i < 120; i++) aim.Invoke(v, new object[] { .02f });
                        var fw = Vector3.ProjectOnPlane(v.Weapon.root.forward, Vector3.up); float off = Vector3.Angle(fw, v.transform.forward), on = Vector3.Angle(fw, Vector3.ProjectOnPlane(foe.Center - v.Weapon.root.position, Vector3.up));
                        bool ok = c.track ? on < 3 : off < 1; if (!ok) bad++; log.AppendLine((ok ? "ok   " : "FAIL ") + c.n + ", " + (WeaponId)w + ": " + off.ToString("0.0") + " deg off the nose, " + on.ToString("0.0") + " deg off the rival");
                    }
                    g.vehicles.Remove(v); Object.DestroyImmediate(v.gameObject);
                }
            }
            catch (System.Exception e) { bad++; log.AppendLine("EXCEPTION " + e); }
            finally { log.AppendLine("failures: " + bad); System.IO.File.WriteAllText("DevBridge/autoaim_test.txt", log.ToString()); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = was; }
            return log.ToString();
        }
    }
}
