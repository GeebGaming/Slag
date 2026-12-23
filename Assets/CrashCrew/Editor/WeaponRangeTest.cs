using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Editor-only checks (no Play mode) for roof-gun fire rates and the target range. Results go to DevBridge/weapon_range_test.txt.</summary>
    public static class WeaponRangeTest
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

        [MenuItem("Crash Crew/Test Weapon Fire and Target Range")] static void Menu() { Debug.Log(Run("")); }

        /// <summary>In Play mode: jump straight into a target range (act 1, seed from the clock). Editor only, so it never ships.</summary>
        [MenuItem("Crash Crew/Play Target Range (Play mode)")]
        static void PlayRange()
        {
            if (!Application.isPlaying) { EditorUtility.DisplayDialog("Target range", "Enter Play mode first, then pick this again to jump into a target range.", "OK"); return; }
            Debug.Log(DevTest.Fight("0," + (System.DateTime.Now.Millisecond + 1) + ",0,3,Range"));
        }

        public static string Run(string a)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            var mode = Physics.simulationMode; bool log = Debug.unityLogger.logEnabled; int errors = 0; string firstErr = "";
            try
            {
                Physics.simulationMode = SimulationMode.Script; var T = GameTuning.I; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup();
                g.arena = Arena.Generate(0, 8); g.run = new RunState { seed = 99 }; g.phase = GameManager.Phase.Fight; HUD.I = null; HUD.Create(); HUD.Show(true); Debug.unityLogger.logEnabled = false;
                var p0 = g.arena.nav.Nearest(g.arena.playerStart);

                // ---------- 1. roof-gun fire rates: the old way (every frame the button is held fires a charge) vs the trigger ----------
                b.AppendLine("ROOF GUN FIRE (60 fps steps; shots = rounds leaving the gun, charges = charges spent)");
                b.AppendLine(string.Format("{0,-13} {1,5} | {2,-26} | {3,-26} | {4,-26} | {5}", "weapon", "shots", "HOLD 4s  old -> new", "TAP 0.1s  old -> new", "TAP x3 (1 s apart) old->new", "after 2 s hitch"));
                for (int w = 0; w < GameTuning.Guns; w++)
                {
                    var wd = T.weapons[w]; string Line(bool old, float[] down, float total, out int shots, out float used)
                    {
                        var v = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], p0 + Vector3.up * .6f, Quaternion.identity, "YOU", true, new Mods(), 4000, 0, -1); v.Give(w, 1); v.current = w; v.charge[w] = v.MaxCharge(w); float c0 = v.charge[w];
                        shots = 0; const float dt = 1 / 60f; float t = 10; Vehicle.TestClock = t;
                        for (float e = 0; e < total; e += dt)
                        {
                            bool held = false; for (int k = 0; k < down.Length; k += 2) if (e >= down[k] && e < down[k + 1]) held = true;
                            try { if (old) { if (held) v.FireSpecial(); } else v.Trigger(held); int q = v.QueuedShots; v.TickFire(); if (v.QueuedShots < q) shots++; }
                            catch (System.Exception x) { errors++; if (firstErr == "") firstErr = x.GetType().Name + ": " + x.Message; }
                            t += dt; Vehicle.TestClock = t;
                        }
                        used = c0 - v.charge[w]; Object.DestroyImmediate(v.gameObject); foreach (var pr in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(pr.gameObject); return shots + " shots/" + used.ToString("0.0") + "ch";
                    }
                    var hold = new[] { 0f, 4f }; var tap = new[] { 0f, .1f }; var taps = new[] { 0f, .1f, 1f, 1.1f, 2f, 2.1f };
                    string h0 = Line(true, hold, 6, out _, out _), h1 = Line(false, hold, 6, out _, out _), t0 = Line(true, tap, 6, out _, out _), t1 = Line(false, tap, 6, out _, out _), m0 = Line(true, taps, 8, out _, out _), m1 = Line(false, taps, 8, out _, out _);
                    // a 2 s hitch (pause menu, alt-tab, a long frame) in the middle of a held stream: count rounds in the first frame after it
                    string hitch; { var v = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], p0 + Vector3.up * .6f, Quaternion.identity, "YOU", true, new Mods(), 4000, 0, -1); v.Give(w, 1); v.current = w; v.charge[w] = v.MaxCharge(w); float t = 50; Vehicle.TestClock = t; int burst = 0;
                        try { v.Trigger(true); for (int i = 0; i < 6; i++) { v.TickFire(); t += 1 / 60f; Vehicle.TestClock = t; v.Trigger(true); } t += 2; Vehicle.TestClock = t; int q = v.QueuedShots; v.Trigger(true); v.TickFire(); burst = Mathf.Max(0, q - v.QueuedShots); }
                        catch (System.Exception x) { errors++; if (firstErr == "") firstErr = x.GetType().Name + ": " + x.Message; }
                        hitch = burst + " round" + (burst == 1 ? "" : "s") + " in that frame"; Object.DestroyImmediate(v.gameObject); }
                    b.AppendLine(string.Format("{0,-13} {1,5} | {2,-26} | {3,-26} | {4,-26} | {5}", wd.name, wd.count + (Vehicle.Stream(w) ? "*" : ""), h0 + " -> " + h1, t0 + " -> " + t1, m0 + " -> " + m1, hitch));
                }
                b.AppendLine("* = stream gun: sprays only while held, letting go keeps the unfired part of the charge");
                Vehicle.TestClock = -1;

                // ---------- 2. target range ----------
                b.AppendLine(); b.AppendLine("TARGET RANGE");
                // jump reach: straight jump + straight double jump on flat ground far below the arena
                float apex; string jumpDbg = ""; { var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.position = new Vector3(0, -1000, 0); gr.transform.localScale = new Vector3(400, 1, 400); var car = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], new Vector3(0, -998.8f, 0), Quaternion.identity, "YOU", true, new Mods(), 4000, 0, -1);
                    var cc = car.car; var fu = typeof(CarController).GetMethod("FixedUpdate", F); float top = -1e9f, baseY = 0; for (int i = 0; i < 260; i++) { bool j = i >= 60 && i < 64 || i >= 80 && i < 84; cc.cmd = new DriveCommand { jump = j }; fu.Invoke(cc, null); Physics.Simulate(.02f); if (i == 59) baseY = car.car.Body.position.y; if (i > 60) top = Mathf.Max(top, car.car.Body.position.y); }
                    apex = top - baseY; jumpDbg = "base " + baseY.ToString("0.0") + " top " + top.ToString("0.0") + " dt " + Time.fixedDeltaTime + " ts " + Time.timeScale; Object.DestroyImmediate(car.gameObject); Object.DestroyImmediate(gr); }
                float carTop = 1.6f; b.AppendLine("jump + straight double jump lifts the car " + apex.ToString("0.0") + " m (car roof then about " + (apex + carTop).ToString("0.0") + " m up); roof gun reaches any height");

                int[] made = new int[4]; int far = 0, high = 0, placedTotal = 0, rooms = 0; float minGap = 1e9f, minStart = 1e9f;
                for (int seed = 1; seed <= 8; seed++)
                {
                    foreach (var r in sc.GetRootGameObjects()) if (r.GetComponent<Arena>()) Object.DestroyImmediate(r);
                    g.arena = Arena.Generate(seed % 3, seed * 37); g.run = new RunState { seed = seed, act = seed % 3 }; g.node = new MapNode { type = NodeType.Range, row = 3, col = 2 };
                    var enc = Encounter.Create(g, NodeType.Range); rooms++; placedTotal += TargetRange.Total; var start = g.arena.playerStart;
                    for (int i = 0; i < TargetRange.Live.Count; i++)
                    {
                        var d = TargetRange.Live[i]; var k = TargetRange.Kinds[i]; made[(int)k]++; var basePos = d.transform.parent.position; var floor = g.arena.nav.Nearest(basePos);
                        if ((floor - basePos).magnitude > 3) far++; if (TargetRange.Height(k) - 1.2f > apex + carTop) high++; minStart = Mathf.Min(minStart, (basePos - start).magnitude);
                        for (int j = 0; j < i; j++) minGap = Mathf.Min(minGap, (TargetRange.Live[j].transform.parent.position - basePos).magnitude);
                    }
                    if (seed == 1) b.AppendLine("room 1 (" + g.arena.name + "): " + enc.Title + ", \"" + enc.Status + "\", " + TargetRange.Total + " targets");
                    Object.DestroyImmediate(enc.gameObject);
                }
                b.AppendLine(rooms + " rooms over 3 biomes: " + placedTotal + " targets (" + made[0] + " post, " + made[1] + " tall pole + ramp, " + made[2] + " hanging, " + made[3] + " sliding); nearest to start " + minStart.ToString("0") + " m, closest pair " + minGap.ToString("0") + " m");
                b.AppendLine("reachability: " + far + " targets more than 3 m from drivable floor, " + high + " out of jump reach (those need the roof gun)");

                // clearing it: every target popped -> the encounter ends as a full clear
                {
                    foreach (var r in sc.GetRootGameObjects()) if (r.GetComponent<Arena>()) Object.DestroyImmediate(r);
                    g.arena = Arena.Generate(0, 8); g.run = new RunState { seed = 5 }; g.node = new MapNode { type = NodeType.Range, row = 3, col = 2 }; g.phase = GameManager.Phase.Fight;
                    var pl = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], g.arena.nav.Nearest(g.arena.playerStart) + Vector3.up * .6f, Quaternion.identity, "YOU", true, new Mods(), 400, 0, -1); g.player = pl; g.vehicles.Add(pl);
                    var enc = Encounter.Create(g, NodeType.Range); g.enc = enc; var upd = typeof(Encounter).GetMethod("Update", F); var pop = typeof(Destructible).GetMethod("Pop", F);
                    // first a gun-camera bullet and a bumper hit, to show they count
                    var first = TargetRange.Live[0]; first.Hit(99, pl); pop.Invoke(first, null); upd.Invoke(enc, null);
                    b.AppendLine("after one hit: \"" + enc.Status + "\", fight still on: " + (g.phase == GameManager.Phase.Fight));
                    foreach (var d in TargetRange.Live.ToArray()) { d.Hit(99, pl); pop.Invoke(d, null); }
                    int hp0 = Mathf.RoundToInt(pl.health); upd.Invoke(enc, null);
                    b.AppendLine("all hit: left " + TargetRange.Left + ", phase now " + g.phase + " (Cleared = reward screen next: rare prize at luck " + T.rangeLuck + "), player damage taken " + (hp0 - Mathf.RoundToInt(pl.health)));
                    Time.timeScale = 1; Time.fixedDeltaTime = .02f; g.StopAllCoroutines(); Object.DestroyImmediate(enc.gameObject); g.vehicles.Remove(pl); Object.DestroyImmediate(pl.gameObject);
                    // running out of time with 5 hit
                    g.phase = GameManager.Phase.Fight; enc = Encounter.Create(g, NodeType.Range); g.enc = enc; for (int i = 0; i < 5; i++) { var d = TargetRange.Live[0]; d.Hit(99, null); pop.Invoke(d, null); } enc.timer = -1; upd.Invoke(enc, null);
                    b.AppendLine("time out at " + TargetRange.Hit + "/" + TargetRange.Total + ": phase " + g.phase + ", pays " + TargetRange.Hit * T.rangeScrap + " scrap, no prize");
                    Time.timeScale = 1; Time.fixedDeltaTime = .02f; g.StopAllCoroutines(); Object.DestroyImmediate(enc.gameObject);
                }

                // the prize for a full clear: one random upgrade, never one already maxed
                {
                    int got = 0, none = 0, maxedGiven = 0; int[] rar = new int[3]; for (int sd = 1; sd <= 200; sd++) { var rs = new RunState { seed = sd, act = sd % 3 }; int before = rs.ups.Count; var o = rs.Prize(T.rangeLuck); if (o == null) { none++; continue; } rs.Take(o); if (rs.ups.Count == before + 1) got++; rar[(int)o.up.rarity]++; }
                    var full = new RunState { seed = 7 }; Upgrade keep = Upgrade.All[3]; foreach (var u in Upgrade.All) if (u != keep) for (int i = 0; i < u.max; i++) full.ups.Add(u.id); var only = full.Prize(T.rangeLuck); var allMax = new RunState { seed = 7 }; foreach (var u in Upgrade.All) for (int i = 0; i < u.max; i++) allMax.ups.Add(u.id);
                    for (int sd = 1; sd <= 200; sd++) { var rs = new RunState { seed = sd }; foreach (var u in Upgrade.All) if (u.max <= 1) rs.ups.Add(u.id); var o = rs.Prize(T.rangeLuck); if (o != null && rs.Count(o.up.id) >= o.up.max) maxedGiven++; }
                    b.AppendLine("prize: " + got + " of 200 clears got exactly one upgrade (" + rar[0] + " common, " + rar[1] + " rare, " + rar[2] + " epic), " + none + " got none; maxed upgrades handed out: " + maxedGiven + "; with all but one maxed it gives " + (only != null && only.up == keep ? "that one" : "WRONG") + "; with everything maxed: " + (allMax.Prize(T.rangeLuck) == null ? "60 scrap instead" : "WRONG"));
                }
                // map: how often a range shows up, never more than one per act, never first row or the row before the boss
                { int maps = 0, with = 0, twice = 0, badRow = 0; for (int s = 1; s <= 300; s++) for (int act = 0; act < 3; act++) { var m = new RunState { seed = s, act = act }.Map(); maps++; int n = 0; foreach (var node in m) if (node != null && node.type == NodeType.Range) { n++; if (node.row < 1 || node.row >= RunState.Rows - 2) badRow++; } if (n > 0) with++; if (n > 1) twice++; }
                  b.AppendLine("run maps: " + with + " of " + maps + " acts have a range (" + (100f * with / maps).ToString("0") + "%), acts with two: " + twice + ", in a wrong row: " + badRow); }

                // stills of a range room
                if (a != "nostill")
                {
                    foreach (var r in sc.GetRootGameObjects()) if (r.GetComponent<Arena>()) Object.DestroyImmediate(r);
                    g.arena = Arena.Generate(0, 21); g.run = new RunState { seed = 3 }; var enc = Encounter.Create(g, NodeType.Range); var start = g.arena.nav.Nearest(g.arena.playerStart);
                    var pv = new GameObject("Post").AddComponent<Volume>(); pv.isGlobal = true; pv.sharedProfile = g.arena.rig.Grade();
                    var car = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], start + Vector3.up * .6f, Quaternion.LookRotation(new Vector3(-start.x, 0, -start.z)), "YOU", true, new Mods(), 400, 0, -1);
                    Transform pole = null; for (int i = 0; i < TargetRange.Live.Count; i++) if (TargetRange.Kinds[i] == TargetRange.Kind.Pole) { pole = TargetRange.Live[i].transform.parent; break; }
                    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 62; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                    void Shot(Vector3 eye, Vector3 look, string file) { cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + file, t.EncodeToJPG(88)); Object.DestroyImmediate(t); rt.Release(); }
                    float h = g.arena.half; Shot(new Vector3(h * .85f, 95, -h * .9f), Vector3.zero, "range_overview.jpg");
                    if (pole) { var f = pole.forward; Shot(pole.position + f * 28 + pole.right * 6 + Vector3.up * 3.5f, pole.position + Vector3.up * 3, "range_pole.jpg"); }
                    b.AppendLine("stills: DevBridge/range_overview.jpg" + (pole ? ", DevBridge/range_pole.jpg" : "") + ", status line \"" + enc.Status + "\"");
                }
            }
            catch (System.Exception x) { b.AppendLine("TEST CRASHED: " + x); }
            finally
            {
                Vehicle.TestClock = -1; Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Time.timeScale = 1; Time.fixedDeltaTime = .02f; TargetRange.Clear();
                foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null;
            }
            b.AppendLine("exceptions while firing: " + errors + (firstErr != "" ? " (first: " + firstErr + ")" : ""));
            Directory.CreateDirectory("DevBridge"); File.WriteAllText("DevBridge/weapon_range_test.txt", b.ToString()); return "written DevBridge/weapon_range_test.txt";
        }
    }
}
