using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Play mode checks for the end of a run: third boss, trophy, cutscene, mech, results. Dev bridge: call CrashCrew.EditorTools.FinaleTest.(method)</summary>
    public static class FinaleTest
    {
        static readonly string[] Ints = { "chrome", "maxheat", "best", "lastCar", "career", "gun_seen", "c_wrecks", "c_clean", "c_bosses", "c_runs", "career2", "c_wins", "c_heat", "c_vale", "c_chrome", "c_tricks", "c_rams", "c_range", "c_dm", "flame", "topper", "headstart" };
        const string File_ = "DevBridge/finale_prefs.txt";
        /// <summary>Puts the player's saved run, chrome and career counts in a file before a test. Never overwrites an unrestored one.</summary>
        public static string Keep()
        {
            if (System.IO.File.Exists(File_)) return "already kept"; var b = new System.Text.StringBuilder(); foreach (var k in Ints) b.AppendLine(k + "=" + (PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "")); b.Append("run=" + PlayerPrefs.GetString("run", "")); System.IO.File.WriteAllText(File_, b.ToString()); return "kept\n" + b;
        }
        /// <summary>Puts them back after the test.</summary>
        public static string Restore()
        {
            if (!System.IO.File.Exists(File_)) return "nothing kept"; foreach (var line in System.IO.File.ReadAllLines(File_)) { int i = line.IndexOf('='); if (i < 0) continue; string k = line.Substring(0, i), v = line.Substring(i + 1); if (v == "") PlayerPrefs.DeleteKey(k); else if (k == "run") PlayerPrefs.SetString(k, v); else PlayerPrefs.SetInt(k, int.Parse(v)); }
            PlayerPrefs.Save(); System.IO.File.Delete(File_); return "restored, chrome " + PlayerPrefs.GetInt("chrome", 0) + ", wrecks " + PlayerPrefs.GetInt("c_wrecks", 0) + ", saved run " + PlayerPrefs.HasKey("run");
        }
        /// <summary>Starts a run right at the third boss.</summary>
        public static string Landlord() { DevTest.Fight("0,4242,2,6,Boss"); return State(); }
        public static string State()
        {
            var G = GameManager.I; if (!G) return "no game"; var e = G.enc; var b = e ? e.boss : null; var s = RunState.Load();
            return "phase " + G.phase + " | finale " + (G.run != null && G.run.finale) + " | cutscene " + (bool)Intro.Live + " | title " + (e ? e.Title + " / " + e.Status + " / " + e.Brief : "-") + " | boss " + (b ? b.driver + " " + b.def.name + " walker " + (bool)b.GetComponent<MechWalker>() + " hp " + b.health.ToString("0") + "/" + b.maxHealth.ToString("0") : "-")
                + " | player " + (G.player ? G.player.health.ToString("0") : "-") + " | saved " + (s != null ? "yes, finale " + s.finale : "no") + " | arena " + (G.arena ? G.arena.name + " nav " + G.arena.nav.Reachable : "-") + " | cam " + (G.cam && G.cam.enabled);
        }
        public static string Take() { DevTest.ClickUpgrade(); return State(); }
        public static string Continue() { GameManager.I.Continue(); return State(); }
        public static string Skip() { if (Intro.Live) typeof(Intro).GetMethod("Finish", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Intro.Live, null); return State(); }
        public static string KillBoss() { var b = GameManager.I.enc.boss; if (b) b.Damage(1e6f, GameManager.I.player, b.Center, "Test"); return State(); }
        public static string Lose() { var G = GameManager.I; G.player.Damage(1e6f, G.enc.boss, G.player.Center, "Rockets"); return State(); }
        public static string Shot(string file) { ScreenCapture.CaptureScreenshot("DevBridge/" + file); return file; }
    }
}
