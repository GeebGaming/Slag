using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Checks the drift track and the wooden boxes. Outside Play mode: Plan first,count (is every track clear and flat), Shot map,seed (DevBridge/track_(map)_(seed).jpg), Boxes x (speed lost to boxes). In Play mode: Lap map,seed drives a lap in a real fight and logs it.</summary>
    public static class TrackTest
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        static string In(System.Func<string> f)
        {
            if (Application.isPlaying) return "not in Play mode"; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog; float keep = GameTuning.I.trackWidth; var mode = Physics.simulationMode; var gm = GameManager.I;
            try { Layers.Setup(); return f(); }
            catch (System.Exception e) { return "EXC " + e; }
            finally { GameManager.I = gm; Physics.simulationMode = mode; GameTuning.I.trackWidth = keep; RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }
        public static string Plan(string a) { var s = a.Split(','); int first = int.Parse(s[0]), count = int.Parse(s[1]); return In(() =>
        {
            var b = new StringBuilder(); for (int seed = first; seed < first + count; seed++) for (int id = 0; id < 3; id++) foreach (bool with in s.Length > 2 ? new[] { true } : new[] { true, false })
            {
                if (!with && seed > first) continue; float w = GameTuning.I.trackWidth; if (!with) GameTuning.I.trackWidth = 0; var t0 = System.Diagnostics.Stopwatch.StartNew(); var ar = Arena.Generate(id, seed); GameTuning.I.trackWidth = w; long ms = t0.ElapsedMilliseconds; Physics.SyncTransforms(); int n = ar.track.Count, blocked = 0, bumpy = 0; string by = ""; float tight = 1e9f;
                for (int i = 0; i < n; i++)
                {
                    var p = ar.track[i]; var f = (ar.track[(i + 1) % n] - ar.track[(i + n - 1) % n]).normalized; var side = Vector3.Cross(Vector3.up, f); var cs = Physics.OverlapBox(p + Vector3.up * 2, new Vector3(w / 2 - .6f, 1.6f, 2), Quaternion.LookRotation(f), 1 | 1 << Layers.Prop, QueryTriggerInteraction.Ignore); if (cs.Length > 0) { blocked++; if (by.Length < 90) by += " " + cs[0].name + p.ToString("0"); }
                    for (float o = -w / 2 + .5f; o < w / 2; o += 2) if (!Physics.Raycast(p + side * o + Vector3.up * 3, Vector3.down, out var h, 5, 1) || h.point.y > .12f) bumpy++;
                    float an = Vector3.Angle(p - ar.track[(i + n - 3) % n], ar.track[(i + 3) % n] - p) * Mathf.Deg2Rad; if (an > .001f) tight = Mathf.Min(tight, 12 / an);
                }
                b.Append("\n" + id + "/" + seed + (with ? "" : " WITHOUT") + ": loop " + n * 4 + " m, tightest bend " + tight.ToString("0") + " m, blocked " + blocked + by + ", not flat " + bumpy + ", zones " + ar.zones.Count + ", decks " + ar.decks.Count + ", hill " + ar.HillTop.ToString("0.0") + ", boxes " + System.Array.FindAll(ar.GetComponentsInChildren<Destructible>(), d => d.Wood).Length + ", crane " + (ar.crane != null) + ", nav " + ar.nav.Reachable + ", " + ms + " ms"); Object.DestroyImmediate(ar.gameObject);
            }
            return b.ToString();
        }); }
        const int W = 960, H = 540;
        public static string Shot(string a) { var s = a.Split(','); return In(() =>
        {
            var ar = Arena.Generate(int.Parse(s[0]), int.Parse(s[1])); Physics.SyncTransforms(); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade();
            var sheet = new Texture2D(W * 2, H, TextureFormat.RGB24, false); void Snap(int col, Vector3 eye, Vector3 look, float fov) { var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), col * W, 0); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); }
            RenderSettings.fog = false; Snap(0, new Vector3(0, ar.half * 2.1f, -ar.half * 1.25f), new Vector3(0, 0, -ar.half * .08f), 50); RenderSettings.fog = true; if (ar.track.Count > 0) { int i = ar.track.Count / 5; Snap(1, ar.track[i] + Vector3.up * 5, ar.track[i + 7], 66); }
            sheet.Apply(); File.WriteAllBytes("DevBridge/track_" + s[0] + "_" + s[1] + ".jpg", sheet.EncodeToJPG(86)); Object.DestroyImmediate(sheet); return "track " + ar.track.Count * 4 + " m";
        }); }
        /// <summary>The same drive with and without boxes in the way, stepped by hand.</summary>
        public static string Boxes(string unused) { return In(() =>
        {
            var b = new StringBuilder(); Physics.simulationMode = SimulationMode.Script; var step = typeof(CarController).GetMethod("FixedUpdate", F); var floor = new GameObject("Floor"); floor.transform.position = new Vector3(0, -500.5f, 0); floor.AddComponent<BoxCollider>().size = new Vector3(900, 1, 900);
            foreach (int car in new[] { 0, 6, 8 }) foreach (float speed in new[] { 1f, 6f, 15f, 35f }) { var ends = new float[3]; var ups = ""; int left = 0; for (int k = 0; k < 3; k++)
            {   // 0 = clear road, 1 = loose boxes, 2 = boxes that are bolted down
                var made = new System.Collections.Generic.List<GameObject>(); if (k > 0) for (int i = 0; i < 12; i++) { var g = new GameObject("Crate"); g.transform.position = new Vector3((i % 3 - 1) * 1.75f, -499.13f + (i >= 9 ? 1.72f : 0), 8 + i / 3 % 3 * 2.2f); g.AddComponent<BoxCollider>().size = Vector3.one * 1.7f; g.AddComponent<Destructible>().hp = 3; if (k == 1) Prop.Loosen(g, 72, PropKind.Box); made.Add(g); }
                var T = GameTuning.I; var v = Vehicle.Spawn(T.vehicles[car], Color.red, new Vector3(0, -499.3f, 0), Quaternion.identity, "TEST", true, new Mods(), 300, 0); Physics.SyncTransforms(); for (int i = 0; i < 25; i++) { v.car.cmd = default; step.Invoke(v.car, null); Physics.Simulate(.02f); } v.car.Body.linearVelocity = Vector3.forward * speed;
                for (int i = 0; i < 75; i++) { v.car.cmd = new DriveCommand { throttle = 1 }; step.Invoke(v.car, null); Physics.Simulate(.02f); } ends[k] = v.car.Body.linearVelocity.magnitude; ups += v.transform.up.y > .95f ? "" : " tipped"; foreach (var g in made) if (g) { left++; Object.DestroyImmediate(g); } Object.DestroyImmediate(v.gameObject);
            } b.Append("\n" + GameTuning.I.vehicles[car].name + " from " + speed + " m/s, speed after 1.5 s: clear road " + ends[0].ToString("0.0") + ", loose boxes " + ends[1].ToString("0.0") + ", fixed boxes " + ends[2].ToString("0.0") + ", boxes left " + left + "/24" + ups); }
            return b.ToString();
        }); }

        class Runner : MonoBehaviour { }
        public static string Lap(string a) { var go = new GameObject("TrackTest"); Object.DontDestroyOnLoad(go); go.AddComponent<Runner>().StartCoroutine(Go(go, a.Split(','))); return "running"; }
        static System.Collections.IEnumerator Go(GameObject me, string[] s)
        {
            Application.runInBackground = true; DevTest.Fight("0," + s[1] + "," + s[0] + ",2,Fight"); var G = GameManager.I; float w0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - w0 < 12) yield return null; yield return null; var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); var ar = G.arena; int n = ar.track.Count;
            foreach (var v in G.vehicles) if (v && v != p) { var ai = v.GetComponent<AIDriver>(); if (ai) ai.enabled = false; v.fireMg = false; v.car.cmd = default; } if (n == 0) { Debug.Log("LAP no track"); yield break; }
            if (s.Length > 2 && ar.crane) ar.crane.gameObject.SetActive(false); p.health = p.maxHealth = 1e6f; int at = 0; p.car.Teleport(ar.track[0] + Vector3.up * .7f, Quaternion.LookRotation(ar.track[2] - ar.track[0])); yield return new WaitForSeconds(.4f); float t0 = Time.time, drift = 0, on = 0, all = 0, top = 0, slow = 99, wide = 0; int laps = 0, shot = 0; string why = ""; float lastSp = 0;
            while (Time.time - t0 < 60 && laps < 1)
            {
                var c = p.transform.position; for (int k = 0; k < 12; k++) { int nx = (at + 1) % n; if ((ar.track[nx] - c).sqrMagnitude < (ar.track[at] - c).sqrMagnitude) { at = nx; if (at == 0) laps++; } else break; }
                float sp = p.car.Body.linearVelocity.magnitude; var aim = ar.track[(at + 3 + Mathf.RoundToInt(sp * .12f)) % n]; var l = p.transform.InverseTransformPoint(aim); float ang = Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, bend = Vector3.Angle(ar.track[(at + 2) % n] - ar.track[at], ar.track[(at + 10) % n] - ar.track[(at + 8) % n]);
                p.car.cmd = new DriveCommand { throttle = 1, steer = Mathf.Clamp(ang / 14, -1, 1), drift = bend > 17 && sp > 14 }; float d = ar.TrackDist(c.x, c.z), dt = Time.deltaTime; all += dt; if (p.car.Drifting) drift += dt; if (d < GameTuning.I.trackWidth / 2) on += dt; wide = Mathf.Max(wide, d); top = Mathf.Max(top, sp); if (Time.time - t0 > 3) slow = Mathf.Min(slow, sp); if (lastSp - sp > 5 && why.Length < 400) { why += "\n    lost " + (lastSp - sp).ToString("0") + " m/s at " + c.ToString("0") + ", " + d.ToString("0") + " m from the middle, near"; foreach (var o in Physics.OverlapSphere(c, 7, 1 | 1 << Layers.Vehicle | 1 << Layers.Prop)) if (o.name != "Track" && o.attachedRigidbody != p.car.Body && !why.EndsWith(o.name)) why += " " + o.name; why += ", tires off " + p.FlatMask; } lastSp = sp;
                if (shot < 2 && p.car.Drifting && p.car.DriftTier > 0 && Time.time - t0 > 4 + shot * 6) { ScreenCapture.CaptureScreenshot("DevBridge/lap_" + s[0] + "_" + shot++ + ".png"); } yield return null;
            }
            float took = Time.time - t0; string res = "LAP " + string.Join(",", s) + ": " + (laps > 0 ? "done in " : "NOT done in ") + took.ToString("0.0") + " s, " + n * 4 + " m, drifting " + (100 * drift / all).ToString("0") + "%, on the track " + (100 * on / all).ToString("0") + "%, farthest from the middle " + wide.ToString("0.0") + " m, speed " + slow.ToString("0") + " to " + top.ToString("0") + " m/s" + why;
            // then smash 40 boxes for real, with one gun charge and half the armor missing
            p.maxHealth = 1000; p.health = 500; for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0) p.charge[i] = 0; int scrap = G.run.scrap, smashed = 0; float mended = 0, ammo = 0, hp0 = p.health, ch0 = 0; void Watch() { if (p.health > hp0 + .01f) mended += p.health - hp0; hp0 = p.health; float c1 = 0; for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0) c1 += p.charge[i]; if (c1 > ch0 + .5f) ammo++; ch0 = c1; if (c1 > 1.9f) for (int i = 0; i < GameTuning.Guns; i++) { p.charge[i] = 0; ch0 = 0; } } float worst = 0; var crate = typeof(Arena).GetMethod("Crate", F); typeof(Arena).GetField("looseCount", F).SetValue(ar, 0);
            for (int i = 0; i < 40; i++) { int k = (at + 8) % n; crate.Invoke(ar, new object[] { ar.track[k].x, ar.track[k].z, .05f, 1.7f }); var box = ar.GetComponentsInChildren<Destructible>(); var last = box[box.Length - 1]; float t1 = Time.time; while (last && Time.time - t1 < 4) { var c = p.transform.position; for (int q = 0; q < 12; q++) { int nx = (at + 1) % n; if ((ar.track[nx] - c).sqrMagnitude < (ar.track[at] - c).sqrMagnitude) at = nx; else break; } var l = p.transform.InverseTransformPoint((last.transform.position - c).magnitude < 34 && p.transform.InverseTransformPoint(last.transform.position).z > 0 ? last.transform.position : ar.track[(at + 4) % n]); p.car.cmd = new DriveCommand { throttle = 1, steer = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg / 14, -1, 1) }; float v0 = p.car.Body.linearVelocity.magnitude; yield return new WaitForFixedUpdate(); Watch(); if (!last) { smashed++; worst = Mathf.Max(worst, v0 - p.car.Body.linearVelocity.magnitude); if (smashed == 6) ScreenCapture.CaptureScreenshot("DevBridge/lap_box.png"); } } }
            p.car.cmd = default; for (int i = 0; i < 100; i++) { yield return new WaitForFixedUpdate(); Watch(); } Debug.Log(res + "\n  boxes: smashed " + smashed + " of 40, most speed lost in the step a box broke " + worst.ToString("0.00") + " m/s, scrap +" + (G.run.scrap - scrap) + ", armor repaired " + mended.ToString("0") + " of 1000, ammo boxes " + ammo + ", loot left on the ground " + ScrapBit.All.Count); Object.Destroy(me);
        }
    }
}
