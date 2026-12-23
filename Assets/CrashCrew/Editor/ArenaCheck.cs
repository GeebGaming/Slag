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
    /// <summary>Checks an arena's size, reachability, screens and stands without Play mode, and photographs it. Dev bridge: call CrashCrew.EditorTools.ArenaCheck.Run gen|built,map,seed,name[,low|full[,half size]]</summary>
    public static class ArenaCheck
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
        [MenuItem("Crash Crew/Check All Arenas")] static void Menu() { for (int i = 0; i < 3; i++) Debug.Log(Run("gen," + i + ",7,gen" + i)); for (int i = 0; i < 5; i++) Debug.Log(Run("built," + i + ",0,built" + i)); }

        /// <summary>Play mode, during a fight: how far from the player enemies and bosses would land, over 400 picks each.</summary>
        public static string Spawns()
        {
            var e = GameManager.I.enc; var m = typeof(Encounter).GetMethod("Spot", F); var p = GameManager.I.player.transform.position; string r = "player at " + p; var w = System.Diagnostics.Stopwatch.StartNew();
            foreach (var (lo, hi) in new[] { (34f, 85f), (48f, 95f) }) { int miss = 0; float far = 0, near = 1e9f; for (int i = 0; i < 400; i++) { float d = Vector3.Distance(p, (Vector3)m.Invoke(e, new object[] { lo, hi })); if (d <= lo || d >= hi) miss++; far = Mathf.Max(far, d); near = Mathf.Min(near, d); } r += string.Format(" | {0}-{1} m: {2} misses in 400, nearest {3:0}, farthest {4:0}", lo, hi, miss, near, far); }
            return r + " | " + (w.Elapsed.TotalMilliseconds / 800).ToString("0.00") + " ms each";
        }

        public static string Run(string a)
        {
            var s = a.Split(','); int id = int.Parse(s[1]), seed = int.Parse(s[2]); var b = new StringBuilder(a + ": "); bool low = Perf.Low; var T = GameTuning.I; float keepHalf = T.arenaHalf;
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var keepI = typeof(Jumbotron).GetField("I", F).GetValue(null); bool fog = RenderSettings.fog;
            try
            {
                Perf.Low = s.Length > 4 && s[4] == "low"; if (s.Length > 5) T.arenaHalf = int.Parse(s[5]); Layers.Setup(); var w = System.Diagnostics.Stopwatch.StartNew(); var ar = s[0] == "gen" ? Arena.Generate(id, seed) : Arena.Build(id); long built = w.ElapsedMilliseconds;
                var j = new GameObject("Jumbotron feed").AddComponent<Jumbotron>(); typeof(Jumbotron).GetField("I", F).SetValue(null, j); typeof(Jumbotron).GetMethod("Setup", F).Invoke(j, null); Jumbotron.Build(ar); Physics.SyncTransforms();
                int verts = 0, rends = 0, crowdV = 0; foreach (var f in ar.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh) continue; verts += f.sharedMesh.vertexCount; rends++; if (f.name == "Crowd") crowdV += f.sharedMesh.vertexCount; }
                b.Append(string.Format("{0} {1:0} m wide, built {2} ms, {3}k verts in {4} meshes, crowd {5} fans {6}k verts, {7}, lights {8}", Arena.Names[id], ar.half * 2, built, verts / 1000, rends, ar.Fans, crowdV / 1000, ar.rig.name, ar.GetComponentsInChildren<Light>().Length));
                int n = Mathf.FloorToInt(ar.half * 2 / NavGrid.Cell); b.Append(string.Format("\n  reachable {0} of {1} cells ({2:0}%)", ar.nav.Reachable, n * n, 100f * ar.nav.Reachable / (n * n)));
                // paths between far-apart spots, the way an enemy would look for them
                Random.InitState(seed + 3); int ok = 0, tried = 0; double worst = 0; var path = new System.Collections.Generic.List<Vector3>(); for (int i = 0; i < 400 && tried < 40; i++) { var p = ar.nav.Random(); var q = ar.nav.Random(); if ((p - q).magnitude < ar.half) continue; tried++; var t = System.Diagnostics.Stopwatch.StartNew(); if (ar.nav.Path(p, q, path)) ok++; worst = System.Math.Max(worst, t.Elapsed.TotalMilliseconds); } b.Append(string.Format(", long paths found {0}/{1}, slowest {2:0.0} ms", ok, tried, worst));
                // pickups must sit on or right beside ground a car can reach
                var picks = (System.Collections.IList)typeof(Arena).GetField("picks", F).GetValue(ar); int bad = 0; foreach (var o in picks) { var p = (Vector3)o.GetType().GetField("Item3").GetValue(o); if (Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var gh, 80, Layers.World, QueryTriggerInteraction.Ignore)) p = gh.point; /* pickups land on whatever is on top */ var q = ar.nav.Nearest(p); if (new Vector2(q.x - p.x, q.z - p.z).magnitude > 7) { bad++; string near = "-"; float nd = 1e9f; foreach (Transform t in ar.transform) if (t.name.StartsWith("SetPiece")) { float d = new Vector2(t.position.x - p.x, t.position.z - p.z).magnitude; if (d < nd) { nd = d; near = t.name; } } b.Append(" [pickup off at " + p + " by " + new Vector2(q.x - p.x, q.z - p.z).magnitude.ToString("0") + " m, floor there " + q.y.ToString("0.0") + ", " + near + " " + nd.ToString("0") + " m away, on " + (gh.collider ? gh.collider.name : "?") + "]"); } } b.Append(", pickups " + picks.Count + " (" + bad + " unreachable)");
                // nothing of the show may reach inside the wall
                int inside = 0, solid = 0, screens = 0; foreach (var r in ar.GetComponentsInChildren<Renderer>()) { bool show = r.name == "Crowd" || r.name == "Screen" || r.name == "Frame" || r.name == "Ad"; if (!show) continue; if (r.name == "Screen") screens++; foreach (var c in new[] { r.bounds.min, r.bounds.max, new Vector3(r.bounds.min.x, 0, r.bounds.max.z), new Vector3(r.bounds.max.x, 0, r.bounds.min.z) }) if (Mathf.Max(Mathf.Abs(c.x), Mathf.Abs(c.z)) < ar.half + 1) { inside++; b.Append(" [inside: " + r.name + " " + r.bounds + "]"); break; } if (r.GetComponent<Collider>()) solid++; } b.Append(string.Format(", screens {0}, show pieces inside the wall {1}, solid {2}", screens, inside, solid));
                Shots(ar, j, id, s[3], b);
            }
            catch (System.Exception e) { b.Append(" EXCEPTION " + e); }
            finally { T.arenaHalf = keepHalf; Perf.Low = low; RenderSettings.fog = fog; typeof(Jumbotron).GetField("I", F).SetValue(null, keepI); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            File.AppendAllText("DevBridge/arena_check.txt", b + "\n"); return b.ToString();
        }

        /// <summary>Four views in one picture: from the start, near a wall, straight at a stand, and the whole arena from above.</summary>
        static void Shots(Arena ar, Jumbotron j, int id, string name, StringBuilder b)
        {
            const int W = 960, H = 540; var T = GameTuning.I; float h = ar.half; var start = ar.nav.Nearest(ar.playerStart == Vector3.zero ? new Vector3(0, 0, -h * .6f) : ar.playerStart); var fwd = new Vector3(-start.x, 0, -start.z).normalized;
            var g = new GameObject("car").transform; g.SetPositionAndRotation(start, Quaternion.LookRotation(fwd)); PackModel.BuildVehicle(T.vehicles[0], g, PackModel.Mat(T.vehicles[0].hullHex, GameTuning.Paints[0]), -1);
            var gm = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = gm; gm.phase = GameManager.Phase.Fight; gm.arena = ar;
            var feed = (Camera)typeof(Jumbotron).GetField("cam", F).GetValue(j); typeof(Jumbotron).GetField("mode", F).SetValue(j, System.Enum.Parse(typeof(Jumbotron).GetNestedType("Mode", F), "Crowd")); typeof(Jumbotron).GetField("modeT", F).SetValue(j, 5f); typeof(Jumbotron).GetMethod("LateUpdate", F).Invoke(j, null); feed.Render(); feed.enabled = false; GameManager.I = null;
            var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade(); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 64; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; var sheet = new Texture2D(W * 2, H * 2, TextureFormat.RGB24, false);
            var near = ar.nav.Nearest(new Vector3(h * .35f, 0, h * .45f)) + Vector3.up * 4.4f;
            void Shot(int k, Vector3 eye, Vector3 look) { cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), k % 2 * W, (1 - k / 2) * H); RenderTexture.active = old; }
            Shot(0, start - fwd * 9 + Vector3.up * 4.4f, start + fwd * 10 + Vector3.up * 1.6f); Shot(1, near, new Vector3(0, 24, h)); cam.fieldOfView = 34; Shot(2, near + Vector3.up * 8, new Vector3(h * .35f, 24, h)); cam.fieldOfView = 58; RenderSettings.fog = false; Shot(3, new Vector3(h * 1.45f, h * 1.05f, -h * 1.45f), new Vector3(-h * .12f, 0, h * .12f));
            sheet.Apply(); File.WriteAllBytes("DevBridge/arena_" + name + ".jpg", sheet.EncodeToJPG(86)); Object.DestroyImmediate(sheet); cam.targetTexture = null; rt.Release();
        }
    }
}
