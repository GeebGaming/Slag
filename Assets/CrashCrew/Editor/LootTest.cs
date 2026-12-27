using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Checks for everything a player can unlock. Dev bridge: call CrashCrew.EditorTools.LootTest.(method). Every method that changes the save puts it back.</summary>
    public static class LootTest
    {
        static readonly List<string> Strings = new List<string> { "run", "loot_seen" };
        static List<string> Ints { get { var l = new List<string> { "chrome", "maxheat", "best", "lastCar", "career", "career2", "gun_seen", "vale", "flame", "topper", "headstart" }; foreach (var s in new[] { "wrecks", "clean", "bosses", "runs", "wins", "heat", "vale", "chrome", "tricks", "rams", "range", "dm" }) l.Add("c_" + s); for (int i = 0; i < GameTuning.Cars; i++) foreach (var s in new[] { "car", "paint", "kit", "gun" }) l.Add(s + i); foreach (var i in Loot.All) l.Add("own_" + i.Key); return l; } }
        static Dictionary<string, object> held;
        static void Keep() { if (held != null) return; held = new Dictionary<string, object>(); foreach (var k in Ints) held[k] = PlayerPrefs.HasKey(k) ? (object)PlayerPrefs.GetInt(k) : null; foreach (var k in Strings) held[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null; }
        static void Back() { if (held == null) return; foreach (var k in held) if (k.Value == null) PlayerPrefs.DeleteKey(k.Key); else if (k.Value is int n) PlayerPrefs.SetInt(k.Key, n); else PlayerPrefs.SetString(k.Key, (string)k.Value); PlayerPrefs.Save(); held = null; }
        public static string Hold() { Keep(); System.IO.File.WriteAllLines("Backups/before-unlockables/save.txt", held.Where(k => k.Value != null).Select(k => k.Key + "=" + k.Value)); return "held " + held.Count(k => k.Value != null) + " values, chrome " + GameManager.Chrome + ", run " + PlayerPrefs.GetString("run", "").Length + " letters"; }
        public static string Release() { Back(); return "restored, chrome " + PlayerPrefs.GetInt("chrome", 0) + ", run " + PlayerPrefs.GetString("run", "").Length + " letters"; }

        /// <summary>What this save has and what is left.</summary>
        public static string List() { Loot.Count(out int d, out int t, out int f); return d + " of " + t + ", " + f + " new\n" + string.Join("\n", Loot.All.Select(i => (i.Done ? "[x] " : "[ ] ") + Loot.Label(i.kind) + " " + i.name + "  " + (i.cost > 0 ? i.cost + " chrome" : i.Have + "/" + i.goal + " " + i.stat))); }

        /// <summary>Rules: thresholds, buying, old saves, runs and daily runs. Play mode, main menu.</summary>
        public static string Rules()
        {
            if (!Application.isPlaying) return "not playing"; var b = new System.Text.StringBuilder(); int bad = 0; void Ok(string what, bool good) { if (!good) { bad++; b.AppendLine("FAIL " + what); } else b.Append(what + " ok, "); } Keep(); var G = GameManager.I;
            try
            {
                Ok("keys unique", Loot.All.Select(i => i.Key).Distinct().Count() == Loot.All.Length); Ok("paint colors unique", Loot.All.Where(i => i.kind == LootKind.Paint).All(i => GameTuning.Special(GameTuning.Paint(i.id), out _)) && !GameTuning.Paints.Any(p => GameTuning.Special(p, out _))); Ok("a card behind every card milestone", Loot.All.Count(i => i.kind == LootKind.Card) == Upgrade.Earned.Length && Loot.All.Where(i => i.kind == LootKind.Card).All(i => Upgrade.Earned[i.id].name == i.name));
                // a brand-new player
                foreach (var k in Ints) PlayerPrefs.DeleteKey(k); foreach (var k in Strings) PlayerPrefs.DeleteKey(k); Loot.Count(out int d, out _, out int f); Ok("new player has nothing", d == 0 && f == 0 && Loot.Fitted(LootKind.Topper) == 0 && !GameManager.Unlocked(10) && Upgrade.Pool(false).Length == Upgrade.All.Length);
                foreach (var i in Loot.All.Where(x => x.goal > 0)) { PlayerPrefs.SetInt("c_" + i.stat, i.goal - 1); Loot.Fresh.Clear(); bool before = i.Done; Career.Add(i.stat); if (before || !i.Done || !Loot.Fresh.Contains(i) || !i.New) Ok(i.Key, false); } b.Append("every milestone opens exactly at its goal, ");
                foreach (var i in Loot.All.Where(x => x.cost > 0)) { GameManager.Chrome = i.cost - 1; bool poor = Loot.Buy(i); GameManager.Chrome = i.cost + 5; bool rich = Loot.Buy(i), twice = Loot.Buy(i); if (poor || !rich || twice || GameManager.Chrome != 5 || !i.Done) Ok("buy " + i.Key, false); } b.Append("buying ok, "); foreach (var i in Loot.All.Where(x => x.goal > 0)) PlayerPrefs.SetInt("c_" + i.stat, 9999); Loot.Count(out d, out int t, out _); Ok("everything earned", d == t && GameManager.Unlocked(10) && Upgrade.Pool(false).Length == Upgrade.All.Length + Upgrade.Earned.Length); Ok("nothing left to chase", Loot.Next() == null);
                PlayerPrefs.SetInt("chrome", 9999); Ok("kingpin can't be bought", !GameManager.Buy(10)); Career.Raise("heat", 1); Ok("raise never lowers", Career.Get("heat") >= 3);
                // an old save without the new counts
                foreach (var k in Ints) PlayerPrefs.DeleteKey(k); PlayerPrefs.SetInt("career", 1); PlayerPrefs.SetInt("chrome", 100); PlayerPrefs.SetInt("car3", 1); PlayerPrefs.SetInt("maxheat", 2); PlayerPrefs.SetInt("vale", 1); PlayerPrefs.SetInt("c_runs", 35); Ok("old save credited", Career.Get("chrome") == 220 && Career.Get("wins") == 2 && Career.Get("vale") == 1 && Career.Get("runs") == 35);
                // head starts and the daily
                foreach (var i in Loot.All) { if (i.goal > 0) PlayerPrefs.SetInt("c_" + i.stat, 9999); if (i.cost > 0) PlayerPrefs.SetInt("own_" + i.Key, 1); }
                G.car = 0; G.heat = 0; for (int s = 0; s <= 6; s++) { Loot.Fit(LootKind.Start, s); G.NewRun(100 + s, false); var r = G.run; bool good = s == 0 ? r.scrap == 25 && r.ups.Count == 0 && r.WeaponCount == 1 : s == 1 ? r.scrap == 65 : s == 5 ? r.WeaponCount == 2 : r.ups.Count == 1 && Upgrade.Get(r.ups[0]).id == r.ups[0]; var again = RunState.Load(); Ok("head start " + s, good && again.ups.Count == r.ups.Count && again.scrap == r.scrap); G.NewRun(100 + s, true); Ok("daily " + s, G.run.scrap == 25 && G.run.ups.Count == 0 && G.run.WeaponCount == 1); }
                var names = new HashSet<string>(Upgrade.Earned.Select(u => u.id)); int seen = 0, daily = 0; for (int sd = 0; sd < 300; sd++) { seen += new RunState { seed = sd }.Offers(3, 100, .3f).Count(o => o.up != null && names.Contains(o.up.id)); daily += new RunState { seed = sd, daily = true }.Offers(3, 100, .3f).Count(o => o.up != null && names.Contains(o.up.id)); } Ok("earned cards offered (" + seen + " of 900), never in a daily", seen > 20 && daily == 0);
                foreach (var u in Upgrade.Earned) { var r = new RunState(); r.ups.Add(u.id); r.Build(); } var k1 = new RunState { car = 10 }; Ok("kingpin scrap", Mathf.Abs(k1.Build().scrap - 1.3f) < .001f && Mathf.Abs(new RunState { car = 10, coop = 2 }.Build().scrap - 1) < .001f);
            }
            catch (System.Exception e) { bad++; b.AppendLine("EXC " + e); }
            finally { Back(); Loot.Fresh.Clear(); Career.Fresh.Clear(); G.car = PlayerPrefs.GetInt("lastCar", 0); G.paint = PlayerPrefs.GetInt("paint" + G.car, GameTuning.StartPaint(G.car)); G.ShowMenu(); }
            return (bad == 0 ? "ALL PASSED: " : bad + " FAILED: ") + b;
        }

        /// <summary>Unlocks everything until Release is called. Call Hold first.</summary>
        public static string Everything() { if (held == null) return "call Hold first"; foreach (var i in Loot.All) { if (i.goal > 0) PlayerPrefs.SetInt("c_" + i.stat, 9999); if (i.cost > 0) PlayerPrefs.SetInt("own_" + i.Key, 1); } return "ok"; }
        /// <summary>Opens the garage on a car.</summary>
        public static string Garage(string car) { if (held == null) return "call Hold first"; typeof(Menu).GetMethod("CarSelect", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Menu.I, null); return Press("CAR" + car); }
        /// <summary>Compiles the game's scripts the way a browser build does, without building. Not in Play mode.</summary>
        public static string Web() { var r = UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(new UnityEditor.Build.Player.ScriptCompilationSettings { target = BuildTarget.WebGL, group = BuildTargetGroup.WebGL }, "Temp/WebCompile"); int n = r.assemblies == null ? 0 : r.assemblies.Count; return n > 0 ? "browser scripts compile, " + n + " assemblies" : "FAILED"; }
        /// <summary>Marks every earned item as not looked at yet, so its NEW dot shows again.</summary>
        public static string Unseen() { PlayerPrefs.DeleteKey("loot_seen"); PlayerPrefs.Save(); return "chrome " + PlayerPrefs.GetInt("chrome", 0) + ", wrecks " + PlayerPrefs.GetInt("c_wrecks", -1) + ", run " + PlayerPrefs.GetString("run", "").Length; }
        public static string Tab(string a) { Loot.Try = null; typeof(Menu).GetMethod("Arsenal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Menu.I, new object[] { int.Parse(a), (System.Action)Menu.I.Main }); return MenuShot.Check(); }
        /// <summary>Highlights a row of the Arsenal the way the mouse would, e.g. paint16 or topper3.</summary>
        public static string Pick(string key) { foreach (var b in Menu.I.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == key) { UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(b.gameObject); return "picked " + key; } return "no " + key; }
        public static string Press(string key) { foreach (var b in Menu.I.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == key && b.interactable) { b.onClick.Invoke(); return "pressed " + key; } return "no " + key; }

        /// <summary>A deathmatch with special paint, topper, flame and head start fitted. Hold and Everything first; Release after.</summary>
        public static string Fight(string a) { if (held == null) return "call Hold first"; var s = a.Split(',').Select(int.Parse).ToArray(); var G = GameManager.I; G.car = s[0]; G.paint = s[1]; Loot.Fit(LootKind.Topper, s[2]); Loot.Fit(LootKind.Flame, s[3]); G.matchArena = 0; G.StartMatch(); return "started"; }
        public static string State()
        {
            var G = GameManager.I; var p = G.player; if (!p) return "no player, phase " + G.phase; Transform top = null; foreach (var t in p.GetComponentsInChildren<Transform>(true)) if (t.name == "Topper") top = t;
            return "phase " + G.phase + ", car " + p.def.name + ", flame " + p.rig.flame + ", topper " + (top ? top.childCount + " parts on " + top.parent.name + " at " + p.transform.InverseTransformPoint(top.position) + " visible " + top.gameObject.activeInHierarchy : "none") + ", rivals with one " + G.vehicles.Count(v => v && v != p && v.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Topper")) + ", rams " + Career.Get("rams") + ", dm " + Career.Get("dm") + ", wrecks " + Career.Get("wrecks") + ", chrome total " + Career.Get("chrome");
        }
        /// <summary>Boosts the player's car for a photo from behind it.</summary>
        public static string Boost(string file) { var p = GameManager.I.player; int n = 0; void Tick() { if (!p || !Application.isPlaying) { EditorApplication.update -= Tick; return; } typeof(CarController).GetMethod("Boost", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(p.car, new object[] { 1f, 0f, 1f, p.transform.forward }); if (++n == 25) ScreenCapture.CaptureScreenshot("DevBridge/" + file); if (n > 40) EditorApplication.update -= Tick; } EditorApplication.update += Tick; return "boosting"; }
        /// <summary>Wrecks every rival by ramming.</summary>
        public static string Ram() { var G = GameManager.I; int n = 0; foreach (var v in G.vehicles.ToArray()) if (v && v.Alive && v != G.player) { typeof(Vehicle).GetField("shield", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(v, 0f); v.Damage(1e6f, G.player, v.Center, "Ramming"); n++; } return n + " hit"; }
        /// <summary>The results page of a won run, with fresh unlocks on it.</summary>
        public static string Results() { var G = GameManager.I; if (held == null) return "call Hold first"; G.car = 0; G.NewRun(77, false); foreach (var k in new[] { "c_wins", "c_heat" }) PlayerPrefs.SetInt(k, 0); Loot.Fresh.Clear(); Career.Fresh.Clear(); typeof(GameManager).GetMethod("Finish", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(G, new object[] { true, "" }); return "wins " + Career.Get("wins") + ", heat " + Career.Get("heat"); }

        /// <summary>One picture of cars wearing the new paints, toppers and flames, in edit mode: DevBridge/loot.jpg. a = first car,kit</summary>
        public static string Sheet(string a)
        {
            var home = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); var sc = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive); UnityEngine.SceneManagement.SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog; const int W = 480, H = 340;
            try
            {
                RenderSettings.fog = false; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = Color.white * .9f; RenderSettings.ambientEquatorColor = Color.white * .6f; RenderSettings.ambientGroundColor = Color.white * .35f; var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2; sun.transform.rotation = Quaternion.Euler(42, 20, 0);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.2f, .25f, .32f); cam.fieldOfView = 32; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; var sheet = new Texture2D(W * 4, H * 6, TextureFormat.RGB24, false); int n = 0;
                void Shot(int car, int kit, Color paint, Loot.Item wear, bool front)
                {
                    var d = GameTuning.I.vehicles[car]; var root = new GameObject("car").transform; root.position = Vector3.right * 60 * n; var m = PackModel.Mat(d.hullHex, paint); var rig = PackModel.BuildVehicle(d, root, m, kit); Loot.Try = wear; Loot.Dress(rig); Loot.Try = null; PackModel.BuildWeapon(d.weapon, rig.socket, m); if (wear != null && wear.kind == LootKind.Flame) new Exhaust(rig, false).Set(true, 1);
                    cam.transform.position = root.position + new Vector3(4.4f, 3.6f, front ? 9.5f : -9.5f); cam.transform.LookAt(root.position + new Vector3(0, .9f, front ? 0 : -.5f)); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), n % 4 * W, (5 - n / 4) * H); n++; Object.DestroyImmediate(root.gameObject);
                }
                foreach (var i in Loot.All) if (i.kind == LootKind.Paint) Shot(n % 5, PackModel.Kit[n % 5], i.tint, null, true); int c = 0; foreach (var i in Loot.All) if (i.kind == LootKind.Topper) { Shot(c, c % 2 == 0 && c < 6 ? PackModel.Kit[c] : -1, GameTuning.Paints[c], i, i.id == 3); c++; } foreach (var i in Loot.All) if (i.kind == LootKind.Flame && i.id > 0 && n < 22) Shot(0, 0, GameTuning.Paints[8], i, false); Shot(10, -1, GameTuning.Paints[8], null, true); Shot(10, -1, GameTuning.Paint(19), null, false);
                sheet.Apply(); System.IO.File.WriteAllBytes("DevBridge/loot.jpg", sheet.EncodeToJPG(88)); Object.DestroyImmediate(sheet); cam.targetTexture = null; RenderTexture.active = null; rt.Release();
            }
            finally { Loot.Try = null; RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); UnityEngine.SceneManagement.SceneManager.SetActiveScene(home); UnityEditor.SceneManagement.EditorSceneManager.CloseScene(sc, true); }
            return "drawn";
        }
    }
}
