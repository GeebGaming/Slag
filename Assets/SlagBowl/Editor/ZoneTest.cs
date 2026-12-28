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
    /// <summary>Compares fight arenas with and without busy zones, outside Play mode. Dev bridge: call SlagBowl.EditorTools.ZoneTest.Compare map,seed writes DevBridge/zones_(map)_(seed).jpg (left without, right with) and
    /// returns the numbers. In Play mode ZoneTest.Drive act,seed fights the same arena without and with zones and logs frame rate, stuck cars and spawn spots.</summary>
    public static class ZoneTest
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        static string In(System.Func<Camera, string> f)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog; int keep = GameTuning.I.arenaZones;
            try { Layers.Setup(); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; return f(cam); }
            catch (System.Exception e) { return "EXC " + e; }
            finally { GameTuning.I.arenaZones = keep; RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }
        const int W = 800, H = 450;
        static void Snap(Camera cam, Texture2D sheet, int col, int row, int rows, Vector3 eye, Vector3 look, float fov) { var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (rows - 1 - row) * H); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); }

        class Runner : MonoBehaviour { }
        /// <summary>The open editor keeps the old number in memory after the default in the script changes; this sets it.</summary>
        public static string Count(string n) { GameTuning.I.arenaZones = int.Parse(n); return "zones " + GameTuning.I.arenaZones + ", saved in an asset: " + (AssetDatabase.Contains(GameTuning.I) ? AssetDatabase.GetAssetPath(GameTuning.I) : "no"); }
        public static string Drive(string a) { var go = new GameObject("ZoneTest"); Object.DontDestroyOnLoad(go); go.AddComponent<Runner>().StartCoroutine(Go(go, a)); return "running"; }
        static System.Collections.IEnumerator Go(GameObject me, string a)
        {
            var s = a.Split(','); int keep = GameTuning.I.arenaZones, sync = QualitySettings.vSyncCount; var log = new StringBuilder("ZONEDRIVE " + a); QualitySettings.vSyncCount = 0; Application.runInBackground = true;
            foreach (int n in new[] { keep, 0, keep })
            {
                GameTuning.I.arenaZones = n; DevTest.Fight("0," + s[1] + "," + s[0] + ",2,Fight"); GameTuning.I.arenaZones = keep; var G = GameManager.I; float t0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - t0 < 12) yield return null; yield return new WaitForSecondsRealtime(2.5f);
                DevTest.Auto(); var still = new System.Collections.Generic.Dictionary<Vehicle, float>(); var times = new System.Collections.Generic.List<float>(); int stuck = 0, inZone = 0, looks = 0; string where = ""; float end = Time.realtimeSinceStartup + 11;
                while (Time.realtimeSinceStartup < end && G.phase == GameManager.Phase.Fight)
                {
                    times.Add(Time.unscaledDeltaTime); foreach (var v in G.vehicles) { if (!v || !v.Alive || v.transform.position.y > 12) continue; /* not helicopters */ v.health = v.maxHealth; looks++; foreach (var z in G.arena.zones) if ((new Vector3(z.x, 0, z.z) - new Vector3(v.transform.position.x, 0, v.transform.position.z)).magnitude < 14) { inZone++; break; } still.TryGetValue(v, out float w); bool slow = Mathf.Abs(v.car.ForwardSpeed) < 1.5f; float w2 = slow ? w + Time.deltaTime : 0; if (w <= 3 && w2 > 3) { stuck++; where += " " + v.driver + v.transform.position.ToString("0"); } still[v] = w2; }
                    yield return null;
                }
                times.Sort(); float sum = 0; foreach (var t in times) sum += t; int c = Mathf.Max(1, times.Count);
                log.Append("\n  zones " + G.arena.zones.Count + ": phase " + G.phase + ", " + (c / Mathf.Max(sum, .01f)).ToString("0") + " fps average, slowest 1% " + (1 / times[Mathf.Min(c - 1, c * 99 / 100)]).ToString("0") + " fps, cars " + still.Count + ", stuck " + stuck + where + ", time in zones " + (100f * inZone / Mathf.Max(1, looks)).ToString("0") + "%\n    " + ArenaCheck.Spawns());
            }
            QualitySettings.vSyncCount = sync; Debug.Log(log.ToString()); Object.Destroy(me);
        }

        public static string Compare(string a)
        {
            var s = a.Split(','); int id = int.Parse(s[0]), seed = int.Parse(s[1]);
            return In(cam =>
            {
                var b = new StringBuilder(a); var sheet = new Texture2D(W * 2, H * 4, TextureFormat.RGB24, false); var eyes = new Vector3[3]; var looks = new Vector3[3]; var arenas = new Arena[2];
                int full = GameTuning.I.arenaZones; for (int pass = 1; pass >= 0; pass--)
                {
                    GameTuning.I.arenaZones = pass == 1 ? full : 0; var w = System.Diagnostics.Stopwatch.StartNew(); var ar = Arena.Generate(id, seed); long ms = w.ElapsedMilliseconds; Physics.SyncTransforms(); int verts = 0, rends = 0; foreach (var f in ar.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh) { verts += f.sharedMesh.vertexCount; rends++; }
                    Random.InitState(5); int ok = 0, tried = 0; var path = new System.Collections.Generic.List<Vector3>(); for (int i = 0; i < 400 && tried < 40; i++) { var p = ar.nav.Random(); var q = ar.nav.Random(); if ((p - q).magnitude < ar.half) continue; tried++; if (ar.nav.Path(p, q, path)) ok++; }
                    int through = 0; foreach (var z in ar.zones) { var n = ar.nav.Nearest(z); if (new Vector2(n.x - z.x, n.z - z.z).magnitude < 9 && ar.nav.Path(ar.playerStart, n, path)) through++; }
                    // how far a driver sees flat, empty ground: average clear distance at bumper height
                    float clear = 0; int rays = 0; Random.InitState(9); for (int i = 0; i < 300; i++) { var p = ar.nav.Random() + Vector3.up; for (int k = 0; k < 8; k++) { clear += Physics.Raycast(p, Quaternion.Euler(0, k * 45, 0) * Vector3.forward, out var h, 200, Layers.World, QueryTriggerInteraction.Ignore) ? h.distance : 200; rays++; } }
                    // tight spots: places a car can reach where something stands on both sides with less than 16 m between
                    int tight = 0, tightIn = 0, spots = 0; string old = ""; var near = new System.Collections.Generic.Dictionary<string, int>(); Random.InitState(11); for (int i = 0; i < 1500; i++) { var p = ar.nav.Random() + Vector3.up * .9f; spots++; bool t = false; string what = ""; for (int k = 0; k < 4 && !t; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; if (Physics.Raycast(p, d, out var h1, 16, Layers.World, QueryTriggerInteraction.Ignore) && h1.normal.y < .5f && Physics.Raycast(p, -d, out var h2, 16, Layers.World, QueryTriggerInteraction.Ignore) && h2.normal.y < .5f && h1.distance + h2.distance < 16) { t = true; what = h1.collider.name; } } if (!t) continue; tight++; foreach (var z in ar.zones) if ((new Vector3(z.x, 0, z.z) - new Vector3(p.x, 0, p.z)).magnitude < 16) { tightIn++; break; } near.TryGetValue(what, out int c0); near[what] = c0 + 1; } foreach (var kv in near) old += " " + kv.Key + ":" + kv.Value; b.Append("\n  tight spots " + (100f * tight / spots).ToString("0.0") + "% of the floor, in zones " + (100f * tightIn / spots).ToString("0.0") + "%, by" + old);
                    b.Append("\n  zones " + ar.zones.Count + ": built " + ms + " ms, " + verts / 1000 + "k verts in " + rends + " meshes, reachable " + ar.nav.Reachable + ", long paths " + ok + "/" + tried + ", zones a car can drive into " + through + "/" + ar.zones.Count + ", average open view " + (clear / rays).ToString("0") + " m, pickups " + ((System.Collections.IList)typeof(Arena).GetField("picks", F).GetValue(ar)).Count + ", vents in zones " + ar.zoneVents.Count);
                    if (pass == 1) { for (int i = 0; i < 3 && ar.zones.Count > 0; i++) { var z = ar.zones[i % ar.zones.Count]; var best = Vector3.zero; float bd = -1; for (int k = 0; k < 16; k++) { var d = Quaternion.Euler(0, k * 22.5f + 11, 0) * Vector3.forward; var e = z + d * 44; e.y = ar.Ground(e.x, e.z) + 5; if (Mathf.Abs(e.x) > ar.half - 14 || Mathf.Abs(e.z) > ar.half - 14 || Physics.CheckSphere(e, 3)) continue; float free = Physics.Raycast(e, (z + Vector3.up * 3 - e).normalized, out var h, 60, Layers.World) ? h.distance : 60; if (free > bd) { bd = free; best = e; } } eyes[i] = best; looks[i] = z + Vector3.up * 2; } }
                    var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade(); bool fog = RenderSettings.fog; RenderSettings.fog = false; Snap(cam, sheet, pass, 0, 4, new Vector3(ar.half * 1.1f, ar.half * 1.15f, -ar.half * 1.1f), new Vector3(-ar.half * .05f, 0, ar.half * .05f), 52); RenderSettings.fog = fog; for (int i = 0; i < 3; i++) Snap(cam, sheet, pass, i + 1, 4, eyes[i], looks[i], 62);
                    Object.DestroyImmediate(v.gameObject); Object.DestroyImmediate(ar.gameObject);
                }
                sheet.Apply(); File.WriteAllBytes("DevBridge/zones_" + id + "_" + seed + ".jpg", sheet.EncodeToJPG(86)); Object.DestroyImmediate(sheet); return b.ToString();
            });
        }
    }
}
