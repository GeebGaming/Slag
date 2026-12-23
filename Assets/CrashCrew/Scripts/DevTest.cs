#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEngine;

namespace CrashCrew
{
    /// <summary>Editor-only helpers for automated play tests and screenshots.</summary>
    public static class DevTest
    {
        public static string New(string a) { var s = a.Split(','); var G = GameManager.I; G.car = int.Parse(s[0]); G.paint = G.car; G.heat = 0; G.NewRun(int.Parse(s[1]), false); return "ok"; }
        /// <summary>Jump straight to a fight: car,seed,act,row,type and optional upgrade ids.</summary>
        public static string Fight(string a)
        {
            var s = a.Split(','); New(s[0] + "," + s[1]); var G = GameManager.I; G.run.act = int.Parse(s[2]); G.run.row = int.Parse(s[3]) - 1; for (int i = 5; i < s.Length; i++) G.run.ups.Add(s[i]); G.Enter(new MapNode { row = int.Parse(s[3]), col = 2, type = (NodeType)System.Enum.Parse(typeof(NodeType), s[4]) }); return G.enc.goal + " nav=" + G.arena.nav.Reachable;
        }
        /// <summary>Films real play: a match in this arena, then an explosion ahead of you (row 1) and a turbo run (row 2), as the player sees them: DevBridge/film_(arena).jpg.</summary>
        public static string Film(string a) { if (!Application.isPlaying) return "FILMED " + a + " not playing"; int last = PlayerPrefs.GetInt("lastCar", 0); var go = new GameObject("Film"); Object.DontDestroyOnLoad(go); go.AddComponent<Filmer>().StartCoroutine(Filmer.Go(int.Parse(a), last, go)); return "filming"; }
        public class Filmer : MonoBehaviour
        {
            public static System.Collections.IEnumerator Go(int arena, int last, GameObject me)
            {
                var G = GameManager.I; Time.timeScale = 1; Match(G.car + "," + arena + ",4,0,0"); PlayerPrefs.SetInt("lastCar", last); float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 20) yield return null;
                foreach (var v in G.vehicles) if (v && !v.isPlayer) { Object.Destroy(v.GetComponent<AIDriver>()); v.fireMg = false; v.car.cmd = default; } var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.car.cmd = default; float open = 0; Quaternion face = p.transform.rotation; for (int k = 0; k < 24; k++) { var q = Quaternion.Euler(0, k * 15, 0); float d = Physics.SphereCast(p.Center + Vector3.up * 2, 1.6f, q * Vector3.forward, out var wall, 45, Layers.World, QueryTriggerInteraction.Ignore) ? wall.distance : 45; if (d > open) { open = d; face = q; } } p.car.Teleport(p.transform.position + Vector3.up * .3f, face); /* look where nothing is in the way */ yield return new WaitForSeconds(2);
                const int W = 640, H = 360; var sheet = new Texture2D(W * 4, H * 3, TextureFormat.RGB24, false); var small = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); float[] at = { .1f, .4f, .8f, 1.6f, 0, .4f, .8f, 1.2f, .3f, .7f, 1.2f, 1.8f }; string log = Screen.width + "x" + Screen.height + " low=" + Perf.Low + " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()];
                foreach (int row in new[] { 0, 2, 1 })
                {
                    if (row == 0) { Face("15"); yield return new WaitForSeconds(.6f); Vehicle near = null; foreach (var v in G.vehicles) if (v && !v.isPlayer && v.Alive && (!near || Vector3.Distance(v.Center, p.Center) < Vector3.Distance(near.Center, p.Center))) near = v; near.Damage(99999, p, near.Center, "Test", false); } else if (row == 1) { yield return new WaitForSeconds(2); p.car.turbo = 100; } else { p.car.cmd = default; p.car.Body.linearVelocity = Vector3.zero; yield return new WaitForSeconds(1.5f); }
                    float s = Time.time, worst = 0; for (int i = 0; i < 4; i++)
                    {
                        while (Time.time - s < at[row * 4 + i] + (row == 1 ? .5f : 0)) { if (row == 1) { p.car.turbo = 100; p.car.cmd = new DriveCommand { throttle = 1, turbo = true }; } if (row == 2) { var fo = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up).normalized; var sd = Vector3.Cross(Vector3.up, fo); if (Random.value < Time.deltaTime * 23) { var c = Random.insideUnitCircle * 2.3f; FX.Flame(p.transform.position + fo * 7 + sd * -3 + new Vector3(c.x, .3f, c.y), Random.Range(1f, 2.1f), Vector3.up * 3, .5f); } if (Random.value < Time.deltaTime * 25) for (int k = 0; k < 2; k++) FX.Flame(p.Center + Vector3.up + fo * 1.5f, Random.Range(1.1f, 1.9f), (fo + sd * .35f + Random.insideUnitSphere * .09f) * 34, .52f); } worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
                        yield return new WaitForEndOfFrame(); var shot = ScreenCapture.CaptureScreenshotAsTexture(); Graphics.Blit(shot, small); RenderTexture.active = small; sheet.ReadPixels(new Rect(0, 0, W, H), i * W, (2 - row) * H); RenderTexture.active = null; if (row == 0 && i == 1) File.WriteAllBytes("DevBridge/film_full_" + arena + ".jpg", shot.EncodeToJPG(92)); if (row == 2 && i == 2) File.WriteAllBytes("DevBridge/film_fire_" + arena + ".jpg", shot.EncodeToJPG(92)); if (row == 1 && i == 2) File.WriteAllBytes("DevBridge/film_boost_" + arena + ".jpg", shot.EncodeToJPG(92)); Object.Destroy(shot);
                    }
                    log += " | row " + row + " slowest frame " + (worst * 1000).ToString("0") + "ms v=" + p.car.ForwardSpeed.ToString("0");
                }
                sheet.Apply(); File.WriteAllBytes("DevBridge/film_" + arena + ".jpg", sheet.EncodeToJPG(90)); Debug.Log("FILMED " + arena + " " + log); Object.Destroy(me);
            }
        }
        /// <summary>Deathmatch: car,arena,cars,teams(0/1),skill.</summary>
        public static string Match(string a) { var s = a.Split(','); var G = GameManager.I; G.car = int.Parse(s[0]); G.paint = G.car; G.matchArena = int.Parse(s[1]); G.matchCars = int.Parse(s[2]); G.matchTeams = s[3] == "1"; G.matchSkill = int.Parse(s[4]); G.StartMatch(); return "nav=" + G.arena.nav.Reachable; }
        public static string Table() { var b = new StringBuilder(GameManager.I.phase + " t=" + GameManager.I.matchTime.ToString("0") + " place=" + GameManager.I.matchPlace + "\n"); foreach (var s in GameManager.I.roster) b.AppendLine(s.place + " " + s.name + " " + s.car + " team" + s.team + " kills=" + (s.v ? s.v.kills : s.kills) + " dmg=" + (s.v ? s.v.damageDealt : s.damage).ToString("0")); return b.ToString(); }
        public static string Auto() { var p = GameManager.I.player; Object.Destroy(p.GetComponent<PlayerDriver>()); p.gameObject.AddComponent<AIDriver>().Init(p, null); return "autopilot"; }
        public static string Speed(string s) { Time.timeScale = float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); return s; }
        public static string Call(string s) { Menu.I.GetType().GetMethod(s, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(Menu.I, null); return s; }
        public static string Keys(string a)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return "no keyboard"; var st = new UnityEngine.InputSystem.LowLevel.KeyboardState();
            foreach (var k in a.Split(',')) if (System.Enum.TryParse<UnityEngine.InputSystem.Key>(k, out var key)) st.Set(key, true);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, st); return "keys " + a;
        }
        /// <summary>Virtual mouse: held buttons (L, R or -) and a movement in pixels.</summary>
        public static string Mouse(string a) { var m = UnityEngine.InputSystem.Mouse.current; if (m == null) return "no mouse"; var s = a.Split(','); var st = new UnityEngine.InputSystem.LowLevel.MouseState { delta = new Vector2(float.Parse(s[1]), float.Parse(s[2])) }; if (s[0].Contains("L")) st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); if (s[0].Contains("R")) st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right); UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, st); return "mouse " + a; }
        /// <summary>Puts a still target in front of the player and turns the gun on it.</summary>
        public static string Face(string dist)
        {
            var G = GameManager.I; var p = G.player; Vehicle t = null; foreach (var v in G.vehicles) if (v && !v.isPlayer && v.Alive) t = v; if (!t) return "no rival"; var f = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up).normalized; Object.Destroy(t.GetComponent<AIDriver>()); t.fireMg = false; t.car.cmd = default;
            t.car.Teleport(G.arena.nav.Nearest(p.transform.position + f * float.Parse(dist)) + Vector3.up, Quaternion.Euler(0, 60, 0)); return t.driver + " hp=" + t.health.ToString("0");
        }
        public static string Gun() { var p = GameManager.I.player; return "manned=" + p.manned + " yaw=" + p.aimYaw.ToString("0") + " pitch=" + p.aimPitch.ToString("0") + " hit=" + p.aimHit.ToString("0") + " lock=" + (p.lockOn ? p.lockOn.driver : "-") + " charges=" + p.Charges(p.current) + " dealt=" + p.damageDealt.ToString("0"); }
        static UnityEngine.InputSystem.Gamepad pad;
        /// <summary>Virtual gamepad. Arguments: right trigger, left stick x, then button names.</summary>
        public static string Pad(string a)
        {
            if (a == "off") { if (pad != null) UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); pad = null; return "removed"; }
            if (pad == null) pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>(); var s = a.Split(','); var inv = System.Globalization.CultureInfo.InvariantCulture;
            var st = new UnityEngine.InputSystem.LowLevel.GamepadState { rightTrigger = float.Parse(s[0], inv), leftStick = new Vector2(float.Parse(s[1], inv), 0) };
            for (int i = 2; i < s.Length; i++) if (s[i].StartsWith("look")) { var q = s[i].Substring(4).Split(':'); st.rightStick = new Vector2(float.Parse(q[0], inv), float.Parse(q[1], inv)); } else st = st.WithButton((UnityEngine.InputSystem.LowLevel.GamepadButton)System.Enum.Parse(typeof(UnityEngine.InputSystem.LowLevel.GamepadButton), s[i])); UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, st); return "pad " + a;
        }
        public static string P() { var v = GameManager.I.player; return "pos=" + v.transform.position.ToString("0.0") + " v=" + v.car.ForwardSpeed.ToString("0.0") + " yaw=" + v.transform.eulerAngles.y.ToString("0") + " turbo=" + v.car.turbo.ToString("0") + " heat=" + v.heat.ToString("0.00") + " charge=" + (v.current < 0 ? 0 : v.charge[v.current]).ToString("0.00") + " mines=" + v.mines + " grd=" + v.car.Grounded + " slot=" + v.current + " rival=" + GameManager.I.EnemiesAlive; }
        /// <summary>A bot plays whole runs. Arguments: runs, first car, speed.</summary>
        public static string Bot(string a) { var s = a.Split(','); var go = new GameObject("Bot"); Object.DontDestroyOnLoad(go); go.AddComponent<BotRunner>().Go(int.Parse(s[0]), int.Parse(s[1]), float.Parse(s[2], System.Globalization.CultureInfo.InvariantCulture)); return "started"; }
        public class BotRunner : MonoBehaviour
        {
            public void Go(int n, int car, float speed) { StartCoroutine(Run(n, car, speed)); }
            System.Collections.IEnumerator Run(int n, int car, float speed)
            {
                var G = GameManager.I;
                for (int i = 0; i < n; i++)
                {
                    New((car + i) % 6 + "," + (1000 + car * 50 + i)); string log = "";
                    while (G.run != null && G.phase != GameManager.Phase.Over)
                    {
                        yield return null;
                        if (G.phase == GameManager.Phase.Map) { var o = new System.Collections.Generic.List<MapNode>(); foreach (var m in G.map) if (m != null && G.CanEnter(m)) { o.Add(m); if (G.run.hp < .45f && (m.type == NodeType.Shop || m.type == NodeType.Repair)) { o.Add(m); o.Add(m); } } G.Enter(o[Random.Range(0, o.Count)]); }
                        else if (G.phase == GameManager.Phase.Intro) { if (!G.player.GetComponent<AIDriver>()) Auto(); }
                        else if (G.phase == GameManager.Phase.Fight)
                        {
                            float h0 = G.player.health / G.player.maxHealth; int fr = 0, sl = 0; float still = 0, alive = 0; var enc = G.enc; Time.timeScale = speed; while (G.phase == GameManager.Phase.Fight && G.matchTime < 300) { if (Time.timeScale == 1) Time.timeScale = speed; fr++; if (Time.unscaledDeltaTime > .034f) sl++; foreach (var v in G.vehicles) if (v && v.Alive) { alive += Time.deltaTime; if (v.car.Body.linearVelocity.magnitude < 1.5f) still += Time.deltaTime; } yield return null; }
                            log += "\n   a" + (G.run.act + 1) + "r" + G.run.row + " " + G.node.type + "/" + enc.goal + " t=" + G.matchTime.ToString("0") + " hp " + (h0 * 100).ToString("0") + ">" + (100 * Mathf.Max(0, G.player.health) / G.player.maxHealth).ToString("0") + " kills=" + G.run.kills + " scrap=" + G.run.scrap + " nav=" + G.arena.nav.Reachable + " still=" + (100 * still / Mathf.Max(1, alive)).ToString("0") + "% slow=" + sl + "/" + fr; if (G.matchTime >= 300) { log += " TIMEOUT"; KillAll(); G.enc.depots.Clear(); yield return new WaitForSecondsRealtime(1); }
                        }
                        else if (G.phase == GameManager.Phase.Choice) { yield return null; yield return null; var bs = new System.Collections.Generic.List<UnityEngine.UI.Button>(); foreach (var b in Menu.I.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.interactable && !b.name.StartsWith("REROLL") && !b.name.StartsWith("SKIP")) bs.Add(b); if (bs.Count > 0) bs[G.node.type == NodeType.Repair && G.run.hp < .6f ? 0 : Random.Range(0, bs.Count)].onClick.Invoke(); }
                    }
                    while (G.phase != GameManager.Phase.Over || !Menu.I.canvas.isActiveAndEnabled) yield return null; Debug.Log("RUN " + G.run.car + " ended act" + (G.run.act + 1) + " row" + G.run.row + " kills=" + G.run.kills + " time=" + G.run.time.ToString("0") + " ups=" + string.Join(",", G.run.ups) + " w=" + string.Join("", G.run.weapons) + log);
                }
                Destroy(gameObject);
            }
        }
        public static string Click(string s) { foreach (var b in Menu.I.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == s) { b.onClick.Invoke(); return "clicked"; } return "no button"; }
        public static string ClickUpgrade() { var b = Menu.I.GetComponentsInChildren<UnityEngine.UI.Button>(); if (b.Length > 0) b[0].onClick.Invoke(); return b.Length.ToString(); }
        public static string KillAll() { foreach (var v in GameManager.I.vehicles.ToArray()) if (v && !v.isPlayer) v.Damage(99999, GameManager.I.player, v.Center, "Test"); return "ok"; }
        public static string KillMe() { GameManager.I.player.Damage(99999, null, Vector3.zero, "Test"); return "ok"; }
        public static string State()
        {
            var G = GameManager.I; var b = new StringBuilder(G.phase + " t=" + G.matchTime.ToString("0.0") + " nav=" + G.arena.nav.Reachable + " fps=" + (1 / Time.smoothDeltaTime).ToString("0") + "\n");
            foreach (var v in G.vehicles) if (v) b.AppendLine(v.def.name + " " + v.driver + " hp=" + v.health.ToString("0") + "/" + v.maxHealth.ToString("0") + " pos=" + v.transform.position.ToString("0") + " v=" + v.car.ForwardSpeed.ToString("0") + " up=" + v.transform.up.y.ToString("0.0") + " grd=" + v.car.Grounded + " kills=" + v.kills + " dmg=" + v.damageDealt.ToString("0") + " w=" + v.current);
            return b.ToString();
        }
        public static string Shot(string file)
        {
            var cam = ChaseCamera.I.cam; var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = cam.targetTexture; cam.targetTexture = rt; var cs = new[] { HUD.I.canvas, Menu.I.canvas };
            foreach (var c in cs) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = .3f; } Canvas.ForceUpdateCanvases(); cam.Render();
            var a = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); RenderTexture.active = a; cam.targetTexture = old; foreach (var c in cs) c.renderMode = RenderMode.ScreenSpaceOverlay;
#if !UNITY_WEBGL // a browser has no disk to write dev screenshots to
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../DevBridge/" + file), t.EncodeToJPG(85));
#endif
            Object.Destroy(t); rt.Release(); return file;
        }
    }
}
#endif
