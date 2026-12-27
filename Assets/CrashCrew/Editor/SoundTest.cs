using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Play mode checks for sound and hits. Dev bridge: call CrashCrew.EditorTools.SoundTest.(method). Back up the save first with FinaleTest.Keep and put it back with FinaleTest.Restore.</summary>
    public static class SoundTest
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        static AudioSource Music { get { var i = typeof(AudioMan).GetField("I", Any).GetValue(null); return (AudioSource)typeof(AudioMan).GetField("music", Any).GetValue(i); } }
        static EngineSound Engine(Vehicle v) { return (EngineSound)typeof(Vehicle).GetField("engine", Any).GetValue(v); }
        /// <summary>Mutes the editor during a test (1) and unmutes it (0).</summary>
        public static string Mute(string a) { UnityEditor.EditorUtility.audioMasterMute = a == "1"; return "muted " + UnityEditor.EditorUtility.audioMasterMute; }
        /// <summary>How many recordings each sound has, and which engine and song files load.</summary>
        public static string Clips()
        {
            var b = new StringBuilder(); foreach (var n in new[] { "crash", "crash_big", "mg", "explosion", "explosion_big", "clang", "hit", "cannon", "rocket", "smash", "panel", "tirepop", "rotary", "twin" }) { int k = Assets.Sfx(n) ? 1 : 0; while (Assets.Sfx(n + "_" + (k + 1))) k++; b.Append(n + " " + k + ", "); }
            foreach (var n in new[] { "music_battle", "music_battle_2", "music_battle_3", "music_boss", "music_finale", "engine_light_low", "engine_light_high", "engine_mid_low", "engine_mid_high", "engine_heavy_low", "engine_heavy_high" }) { var c = Assets.Sfx(n); b.Append("\n" + n + (c ? " " + c.length.ToString("0.0") + "s ch" + c.channels : " MISSING")); } return b.ToString();
        }
        public static string Now() { var G = GameManager.I; var m = Music; var b = new StringBuilder("music setting " + AudioMan.MusicVol + " master " + AudioMan.MasterVol + " | phase " + G.phase + " music " + (m.clip ? m.clip.name : "none") + " vol " + m.volume.ToString("0.00") + " playing " + m.isPlaying + " timeScale " + Time.timeScale); foreach (var v in G.vehicles) if (v && v.Alive) b.Append("\n  " + v.driver + " " + v.def.mass + "kg " + Engine(v).Report()); return b.ToString(); }
        /// <summary>Drives the player's car up through the gears, then rams a parked rival at these speeds (m/s), and logs freezes, sounds and frame times.</summary>
        public static string Ram(string speeds) { var go = new GameObject("SoundTest"); go.AddComponent<Runner>().StartCoroutine(Go(go, speeds)); return "running"; }
        /// <summary>Starts a fight in each act, a boss and the finale, and logs which song plays and how the change fades. Puts the music volume back.</summary>
        public static string Songs() { var go = new GameObject("SoundTest"); Object.DontDestroyOnLoad(go); go.AddComponent<Runner>().StartCoroutine(Tour(go)); return "running"; }
        static IEnumerator Tour(GameObject me)
        {
            float was = AudioMan.MusicVol; bool had = PlayerPrefs.HasKey("music"); AudioMan.MusicVol = .5f; var log = new StringBuilder("SONGTEST"); var G = GameManager.I;
            foreach (var f in new[] { "0,4242,0,1,Fight", "0,4242,1,1,Fight", "0,4242,2,1,Fight", "0,4242,0,6,Boss", "finale", "menu" })
            {
                if (f == "finale") { G.Finale(); yield return null; FinaleTest.Skip(); } else if (f == "menu") G.ShowMenu(); else DevTest.Fight(f); string fade = ""; for (int i = 0; i < 5; i++) { yield return new WaitForSecondsRealtime(.22f); fade += Music.volume.ToString("0.00") + " "; }
                log.Append("\n  " + f + ": " + Music.clip.name + " fades in " + fade + "| act " + (G.run != null ? G.run.act + " finale " + G.run.finale : "-"));
            }
            if (had) AudioMan.MusicVol = was; else PlayerPrefs.DeleteKey("music"); PlayerPrefs.Save(); log.Append("\n  music setting back to " + AudioMan.MusicVol); Debug.Log(log.ToString()); Object.Destroy(me);
        }
        public static string Settings() { typeof(Menu).GetMethod("Settings", Any).Invoke(Menu.I, new object[] { (System.Action)Menu.I.Main }); return "settings page"; }
        class Runner : MonoBehaviour { }
        static IEnumerator Go(GameObject me, string speeds)
        {
            var G = GameManager.I; float w0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - w0 < 10) yield return null; var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); Vehicle o = null;
            foreach (var v in G.vehicles) if (v && !v.isPlayer && v.Alive) { var ai = v.GetComponent<AIDriver>(); if (ai) ai.enabled = false; v.fireMg = false; v.car.cmd = default; v.health = v.maxHealth = 1e5f; if (!o) o = v; } p.health = p.maxHealth = 1e5f; var log = new StringBuilder("SOUNDTEST");
            Vector3 at = Vector3.zero, dir = Vector3.forward; float best = 0; for (int i = 0; i < 60; i++) { var q = G.arena.nav.Random(); if (q.y > .5f) continue; for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; float len = Physics.SphereCast(q + Vector3.up * 1.8f, 1.6f, d, out var h, 150, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 150; if (len > best) { best = len; at = q; dir = d; } } }
            void Put(Vehicle v, Vector3 pos, Vector3 vel) { v.transform.SetPositionAndRotation(pos + Vector3.up * .5f, Quaternion.LookRotation(dir)); v.car.Body.position = v.transform.position; v.car.Body.rotation = v.transform.rotation; v.car.Body.linearVelocity = vel; v.car.Body.angularVelocity = Vector3.zero; }
            Put(o, at + Vector3.Cross(Vector3.up, dir) * 12, Vector3.zero); Put(p, at, Vector3.zero); yield return new WaitForSeconds(.8f); p.car.cmd = new DriveCommand { throttle = 1 }; log.Append(" | road " + best.ToString("0") + " m");
            for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(.4f); log.Append("\n  " + p.car.ForwardSpeed.ToString("0") + " m/s " + Engine(p).Report()); }
            foreach (var s in speeds.Split(','))
            {
                float sp = float.Parse(s), frozen = 0, end; p.car.cmd = default; Put(o, at + dir * 16, Vector3.zero); Put(p, at, dir * sp); p.car.cmd = new DriveCommand { throttle = 1 }; Haptics.InBackground = true; GameInput.GamepadActive = true; string heard = ""; float rumble = 0; end = Time.realtimeSinceStartup + 1.8f; float least = 1; int frames = 0; float worst = 0;
                while (Time.realtimeSinceStartup < end) { yield return null; GameInput.GamepadActive = true; float u = Time.unscaledDeltaTime; frames++; worst = Mathf.Max(worst, u); if (Time.timeScale < .1f) frozen += u; least = Mathf.Min(least, Time.timeScale); rumble = Mathf.Max(rumble, Haptics.Low); foreach (var a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (a.isPlaying && a.clip && a.clip.name.StartsWith("crash") && !heard.Contains(a.clip.name + " ")) heard += a.clip.name + " "; }
                log.Append("\n  ram at " + s + " m/s: frozen " + (frozen * 1000).ToString("0") + " ms, lowest clock " + least.ToString("0.00") + ", clock after " + Time.timeScale + ", heard " + heard + ", vibration " + rumble.ToString("0.00") + ", " + (frames / 1.8f).ToString("0") + " fps, worst frame " + (worst * 1000).ToString("0") + " ms"); yield return new WaitForSeconds(.6f);
            }
            // a pause in the middle of a freeze must leave the clock at 1 afterwards
            yield return new WaitForSecondsRealtime(1.2f); SlowMo.Freeze(.1f); float during = Time.timeScale; G.Pause(true); yield return new WaitForSecondsRealtime(.3f); G.Pause(false); yield return new WaitForSecondsRealtime(.4f); log.Append("\n  paused mid-freeze: clock " + during + " then " + Time.timeScale); Debug.Log(log.ToString()); Object.Destroy(me);
        }
    }
}
