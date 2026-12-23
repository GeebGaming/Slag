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
    /// <summary>Editor tools for noise levels and set pieces. Nothing here needs Play mode.</summary>
    public static class LevelTools
    {
        const string PieceDir = "Assets/CrashCrew/Resources/SetPieces", MatDir = "Assets/CrashCrew/SetPieceMaterials";
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

        [MenuItem("Crash Crew/Preview Random Level")] static void PreviewMenu() { var r = Preview(System.DateTime.Now.Millisecond.ToString()); Debug.Log(r); EditorUtility.RevealInFinder("DevBridge/level_preview.jpg"); }
        [MenuItem("Crash Crew/Make Example Set Pieces")] static void MakeMenu() { Debug.Log(MakeExamples("")); }
        [MenuItem("Crash Crew/Test Levels (reach and AI)")] static void TestMenu() { Debug.Log(Test("")); }

        // ------------------------------------------------------------------ preview
        /// <summary>Renders four seeds (salvage, pier, downtown, salvage) into one 2x2 image: DevBridge/level_preview.jpg. Arg: first seed.</summary>
        public static string Preview(string a)
        {
            int seed0 = int.TryParse(a, out int sd) ? sd : 1; int[] biomes = { 0, 1, 2, 0 }; const int W = 960, H = 540; var sheet = new Texture2D(W * 2, H * 2, TextureFormat.RGB24, false); var info = new StringBuilder();
            for (int k = 0; k < 4; k++)
            {
                int seed = seed0 * 7 + k * 131; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog;
                try
                {
                    var ar = Arena.Generate(biomes[k], seed); var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade();
                    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1800; cam.fieldOfView = 58; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                    float h = ar.half; var eye = new Vector3(h * 1.02f, 34 + ar.HillTop, -h * 1.02f); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(-h * .15f, 0, h * .15f) - eye));
                    RenderSettings.fog = false; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render();
                    var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), (k % 2) * W, (1 - k / 2) * H); RenderTexture.active = old; cam.targetTexture = null; rt.Release();
                    info.AppendLine(string.Format("{0}: {1} seed {2}: hills up to {3:0.0} m, {4} set pieces, {5} scatter props, drivable cells {6}", k == 0 ? "top left" : k == 1 ? "top right" : k == 2 ? "bottom left" : "bottom right", Arena.Names[biomes[k]], seed, ar.HillTop, ar.SetPiecesPlaced, ar.ScatterPlaced, ar.nav.Reachable));
                }
                finally { RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            }
            sheet.Apply(); Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/level_preview.jpg", sheet.EncodeToJPG(86)); Object.DestroyImmediate(sheet);
            File.WriteAllText("DevBridge/level_preview.txt", info.ToString()); return info.ToString();
        }

        // ------------------------------------------------------------------ tests
        /// <summary>Reachability on many seeds (wild vs flat), and an AI fight on wild vs flat ground. Writes DevBridge/level_test.txt.</summary>
        public static string Test(string a)
        {
            float[] restoreI = null; var b = new StringBuilder(); var T = GameTuning.I; var keep = new GroundStyle[T.grounds.Length]; for (int i = 0; i < keep.Length; i++) keep[i] = T.grounds[i].style;
            try
            {
                float inten = 1; if (a.StartsWith("fight,")) { inten = float.Parse(a.Substring(6), System.Globalization.CultureInfo.InvariantCulture); a = "fight"; } var keepI = new float[T.grounds.Length]; for (int i = 0; i < keepI.Length; i++) { keepI[i] = T.grounds[i].intensity; T.grounds[i].intensity *= inten; } restoreI = keepI; b.AppendLine("hill intensity x" + inten);
                if (a != "fight") {
                b.AppendLine("REACHABILITY (drivable cells reachable from the start; the game re-rolls a layout under 330)");
                for (int bio = 0; bio < 3; bio++)
                {
                    int rejects = 0, n = 0; float wild = 0, flat = 0, top = 0, minR = 1e9f; int pieces = 0, props = 0, decks = 0, deckOk = 0; float flatShare = 0;
                    for (int seed = 1; seed <= 6; seed++)
                    {
                        T.grounds[bio].style = keep[bio]; var w = Gen(bio, seed * 101, ar => { top = Mathf.Max(top, ar.HillTop); pieces += ar.SetPiecesPlaced; props += ar.ScatterPlaced; decks += ar.decks.Count; foreach (var d in ar.decks) { var on = new Vector3(d.c.x, d.h, d.c.y); var q = ar.nav.Nearest(on); if (Mathf.Abs(q.y - d.h) < 1 && Vector2.Distance(new Vector2(q.x, q.z), d.c) < Mathf.Min(d.e.x, d.e.y)) deckOk++; } int fl = 0, all = 0; for (float x = -ar.half + 20; x < ar.half - 20; x += 4) for (float z = -ar.half + 20; z < ar.half - 20; z += 4) { all++; if (Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 80, Layers.World) && h.normal.y > .995f) fl++; } flatShare += (float)fl / all; });
                        T.grounds[bio].style = GroundStyle.Flat; var f = Gen(bio, seed * 101, null); wild += w; flat += f; minR = Mathf.Min(minR, w); if (w <= 330) rejects++; n++;
                    }
                    T.grounds[bio].style = keep[bio];
                    b.AppendLine(string.Format("{0,-13} {9} avg {1:0} cells (flat {2:0}), worst {3:0}, {4} of {5} would re-roll | tops at {6:0.0} m, {10} decks of which {11} reachable from the start, ground level (<6 deg) {12:0}% | {7} set pieces, {8} scatter props in {5} levels", Arena.Names[bio], wild / n, flat / n, minR, rejects, n, top, pieces, props, keep[bio], decks, deckOk, 100 * flatShare / n));
                }
                }
                b.AppendLine(); b.AppendLine("AI FIGHT (6 AI cars, 60 s stepped by hand, same seed on wild and flat ground)");
                foreach (var st in new[] { T.grounds[0].style, GroundStyle.Flat }) foreach (var (bio, sd) in new[] { (0, 303), (0, 77), (2, 404), (1, 55) }) { T.grounds[bio].style = st; b.AppendLine(st + " " + Arena.Names[bio] + " " + sd + ": " + Fight(bio, sd)); T.grounds[bio].style = keep[bio]; }
            }
            catch (System.Exception x) { b.AppendLine("TEST CRASHED: " + x); }
            finally { for (int i = 0; i < keep.Length; i++) { T.grounds[i].style = keep[i]; if (restoreI != null) T.grounds[i].intensity = restoreI[i]; } }
            // intensity is put back below
            Directory.CreateDirectory("DevBridge"); File.WriteAllText("DevBridge/level_test.txt", b.ToString()); return b.ToString();
        }

        /// <summary>Share of random drivable spot pairs 20-60 m apart that can see each other at gun height. Arg: hill intensity scale.</summary>
        public static string Sight(string a)
        {
            var T = GameTuning.I; float k = float.Parse(a, System.Globalization.CultureInfo.InvariantCulture); var keep = new float[3]; var keepS = new GroundStyle[3]; var b = new StringBuilder("line of sight at hill intensity x" + a + ":");
            try
            {
                for (int bio = 0; bio < 3; bio++)
                {
                    keep[bio] = T.grounds[bio].intensity; keepS[bio] = T.grounds[bio].style; T.grounds[bio].intensity = keep[bio] * k; if (k == 0) T.grounds[bio].style = GroundStyle.Flat; int ok = 0, all = 0;
                    for (int sd = 1; sd <= 3; sd++) Gen(bio, sd * 211, ar => { Random.InitState(sd); for (int i = 0; i < 400; i++) { var p = ar.nav.Random(); var q = ar.nav.Random(); float d = Vector3.Distance(p, q); if (d < 20 || d > 60) { i--; continue; } all++; var from = p + Vector3.up * 1.3f; var to = q + Vector3.up * 1.3f; if (!Physics.Raycast(from, (to - from).normalized, (to - from).magnitude - .5f, Layers.World, QueryTriggerInteraction.Ignore)) ok++; } });
                    b.Append(string.Format("  {0} {1:0}%", Arena.Names[bio], 100f * ok / all)); T.grounds[bio].intensity = keep[bio]; T.grounds[bio].style = keepS[bio];
                }
            }
            finally { for (int bio = 0; bio < 3; bio++) if (keep[bio] > 0) { T.grounds[bio].intensity = keep[bio]; T.grounds[bio].style = keepS[bio]; } }
            return b.ToString();
        }

        static int Gen(int biome, int seed, System.Action<Arena> look)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try { var ar = Arena.Generate(biome, seed); look?.Invoke(ar); return ar.nav.Reachable; }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }

        /// <summary>Six AI cars fight it out. Edit mode freezes the game clock, so guns don't really fire: "wants to fire" counts the frames an AI had a rival in its sights.</summary>
        static string Fight(int biome, int seed)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; bool log = Debug.unityLogger.logEnabled; int errs = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script; var T = GameTuning.I; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(biome, seed); g.run = new RunState { seed = 99 }; g.phase = GameManager.Phase.Fight; g.enc = Encounter.CreateMatch(g);
                HUD.I = null; HUD.Create(); Debug.unityLogger.logEnabled = false; Random.InitState(seed);
                var cars = new System.Collections.Generic.List<Vehicle>(); var start = new System.Collections.Generic.List<Vector3>();
                for (int i = 0; i < 6; i++) { var at = g.arena.nav.Random(); var v = Vehicle.Spawn(T.vehicles[i], GameTuning.Paints[i], at + Vector3.up * .6f, Quaternion.Euler(0, Random.Range(0, 360), 0), i == 0 ? "YOU" : "Rival " + i, i == 0, new Mods(), 99999, i, i == 0 ? -1 : PackModel.Kit[i]); v.Give((int)v.def.weapon, 1); g.vehicles.Add(v); v.gameObject.AddComponent<AIDriver>().Init(v, new EnemyKind { name = "x", near = 10, gun = true }); cars.Add(v); }
                g.player = cars[0]; Physics.SyncTransforms(); var path = new float[6]; var last = new Vector3[6]; for (int i = 0; i < 6; i++) last[i] = cars[i].transform.position;
                int wants = 0, carSteps = 0, rolled = 0, stuck = 0, losPairs = 0, losClear = 0;
                void Call(Object o, string m) { if (!o) return; var f = o.GetType().GetMethod(m, F); if (f == null) return; try { f.Invoke(o, null); } catch { errs++; } }
                const int steps = 750; var moved = new float[6];
                for (int s = 0; s < steps; s++)
                {
                    foreach (var v in cars) { Call(v.GetComponent<AIDriver>(), "Update"); Call(v, "Update"); if (v.fireMg) wants++; carSteps++; }
                    for (int k = 0; k < 4; k++) { foreach (var v in cars) Call(v.car, "FixedUpdate"); Physics.Simulate(.02f); }
                    for (int i = 0; i < 6; i++) { var p = cars[i].transform.position; float d = Vector3.Distance(p, last[i]); path[i] += d; last[i] = p; if (cars[i].car.Rolled) rolled++; moved[i] += d; }
                    if (s % 25 == 24) { for (int i = 0; i < 6; i++) { if (moved[i] < 3) stuck++; moved[i] = 0; } }
                    if (s % 5 == 4) { for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) { var a = cars[i].Center; var c = cars[j].Center; float d = Vector3.Distance(a, c); if (d > 70) continue; losPairs++; if (!Physics.Raycast(a + Vector3.up * .8f, (c + Vector3.up * .8f - a - Vector3.up * .8f).normalized, d - 2.5f, Layers.World, QueryTriggerInteraction.Ignore)) losClear++; } }
                }
                float avg = 0; foreach (var p in path) avg += p / 6;
                return string.Format("drove {0:0} m each on average, clear line of sight in {2:0}% of {7} car pairs sampled within 70 m, stuck (moved < 3 m in 2 s) {3:0}% of checks, upside down {4:0.0}% of frames, hills up to {5:0.0} m, errors {6}",
                    avg, 100f * wants / carSteps, 100f * losClear / Mathf.Max(1, losPairs), 100f * stuck / (6 * (steps / 25)), 100f * rolled / (6 * steps), g.arena.HillTop, errs, losPairs);
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Time.timeScale = 1; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null; }
        }

        // ------------------------------------------------------------------ example set pieces
        static Material Mat(string name, int rgb, float glow = 0)
        {
            Directory.CreateDirectory(MatDir); string path = MatDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m) return m;
            m = new Material(Resources.Load<Shader>("Shaders/Surface")) { name = name }; var c = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .12f); m.SetColor("_EmissionColor", c * glow); m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, path); return m;
        }
        static GameObject Cube(Transform p, string name, Vector3 pos, Vector3 size, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(euler); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }
        /// <summary>A ramp from a tilted slab: its top surface starts at ground level at the back and rises toward +z.</summary>
        static GameObject Kicker(Transform p, string name, Vector3 back, float width, float len, float rise, Material m, float yaw = 0)
        {
            float ang = Mathf.Atan2(rise, len), sl = Mathf.Sqrt(len * len + rise * rise); const float t = .6f; var q = Quaternion.Euler(0, yaw, 0);
            var centre = back + q * new Vector3(0, sl / 2 * Mathf.Sin(ang) - t / 2 * Mathf.Cos(ang), sl / 2 * Mathf.Cos(ang) + t / 2 * Mathf.Sin(ang));
            return Cube(p, name, centre, new Vector3(width, t, sl), m, new Vector3(-ang * Mathf.Rad2Deg, yaw, 0));
        }
        static Transform Socket(Transform p, string name, Vector3 pos) { var g = new GameObject(name).transform; g.SetParent(p, false); g.localPosition = pos; return g; }
        static void Sign(Transform p, Vector3 pos, Material white, Material red, float yaw)
        {
            var t = new GameObject("Sign (breakable)"); t.transform.SetParent(p, false); t.transform.localPosition = pos; t.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Cube(t.transform, "Post", new Vector3(0, -1.2f, 0), new Vector3(.2f, 2.4f, .2f), white).GetComponent<Collider>().enabled = false;
            var face = Cube(t.transform, "Face", Vector3.zero, new Vector3(2, 2, .25f), red); Object.DestroyImmediate(face.GetComponent<Collider>()); Cube(t.transform, "Bull", new Vector3(0, 0, -.14f), new Vector3(.8f, .8f, .05f), white).GetComponent<Collider>().enabled = false;
            var bc = t.AddComponent<BoxCollider>(); bc.size = new Vector3(2, 2, .4f); var d = t.AddComponent<Destructible>(); d.hp = d.maxHp = 5; d.target = true;
        }

        /// <summary>Makes four example set pieces in Resources/SetPieces (skips any that already exist, so your edits are safe).</summary>
        public static string MakeExamples(string a)
        {
            Directory.CreateDirectory(PieceDir); var made = new StringBuilder();
            var concrete = Mat("Concrete", 0x9A958A); var rust = Mat("Rust", 0x8A5A48); var hazard = Mat("Hazard", 0xF9AE39); var steel = Mat("Steel", 0xE59338); var white = Mat("Chalk", 0xE8E2D2); var red = Mat("TargetRed", 0xD9432C); var wood = Mat("Crate", 0xC79A5E); var dark = Mat("Dark", 0x232D3A); var green = Mat("Container", 0x3F6E5A);
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                void Save(string name, System.Action<Transform> build, float radius, float blend, bool spin = true)
                {
                    string path = PieceDir + "/" + name + ".prefab"; if (File.Exists(path)) { made.AppendLine(name + ": already there, left alone"); return; }
                    var root = new GameObject(name); var sp = root.AddComponent<SetPiece>(); sp.radius = radius; sp.blend = blend; sp.spin = spin; build(root.transform);
                    PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); made.AppendLine(name + ": made " + path);
                }
                // 1. ramp jump: kicker, gap, landing ramp down, rails. Turbo pickup on the landing.
                Save("RampJump", t =>
                {
                    Kicker(t, "Kicker", new Vector3(0, 0, -14), 7, 9, 2.8f, steel); Cube(t, "Kicker top", new Vector3(0, 1.4f, -3.6f), new Vector3(7, 2.8f, 2.2f), concrete);
                    Kicker(t, "Landing", new Vector3(0, 0, 15), 8, 11, 2.2f, steel, 180); Cube(t, "Landing top", new Vector3(0, 1.1f, 3.4f), new Vector3(8, 2.2f, 1.2f), concrete);
                    for (int s = -1; s <= 1; s += 2) { Cube(t, "Rail", new Vector3(s * 4.2f, .6f, -9), new Vector3(.3f, 1.2f, 10), hazard); Cube(t, "Post", new Vector3(s * 4.6f, 2.5f, -3.4f), new Vector3(.35f, 5, .35f), dark); }
                    Socket(t, "PickupTurbo", new Vector3(0, 0, 19));
                }, 15, 10);
                // 2. scrap fort: walls with gaps, crates inside, a health pickup in the middle, a ramp onto one wall
                Save("ScrapFort", t =>
                {
                    for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0); for (int s = -1; s <= 1; s += 2) { var w = Cube(t, "Wall", q * new Vector3(s * 5.5f, 1.6f, 9), new Vector3(7, 3.2f, 1.4f), i % 2 == 0 ? rust : green); w.transform.localRotation = q; } }
                    Kicker(t, "Wall ramp", new Vector3(-5.5f, 0, -19), 6, 8, 3.2f, steel);
                    for (int i = 0; i < 5; i++) { var c = Cube(t, "Crate (breakable)", new Vector3(-3 + i * 1.6f, .8f + (i == 2 ? 1.6f : 0), 3 - (i % 2) * 1.7f), Vector3.one * 1.5f, wood); c.AddComponent<Destructible>().hp = 3; }
                    Socket(t, "PickupHealth", new Vector3(0, 0, -2));
                }, 13, 10);
                // 3. tunnel: drive through it or over it, ramps up onto the roof from both sides
                Save("Tunnel", t =>
                {
                    for (int s = -1; s <= 1; s += 2) Cube(t, "Wall", new Vector3(s * 4.2f, 2.4f, 0), new Vector3(1.4f, 4.8f, 20), concrete);
                    Cube(t, "Roof", new Vector3(0, 5.2f, 0), new Vector3(9.8f, .8f, 20), concrete); Cube(t, "Stripe", new Vector3(0, 5.62f, 0), new Vector3(.4f, .05f, 19), hazard).GetComponent<Collider>().enabled = false;
                    for (int s = -1; s <= 1; s += 2) Kicker(t, "Side ramp", new Vector3(s * 16.8f, 0, 0), 7, 11.5f, 5.6f, steel, s > 0 ? -90 : 90);
                    Socket(t, "PickupWeapon", new Vector3(0, 0, 0));
                }, 16, 10, true);
                // 4. target alley: a low-walled lane with breakable bullseye signs along it, a jump at the end
                Save("TargetAlley", t =>
                {
                    for (int s = -1; s <= 1; s += 2) Cube(t, "Lane wall", new Vector3(s * 5, .7f, 0), new Vector3(.8f, 1.4f, 30), concrete);
                    for (int i = 0; i < 4; i++) { float z = -10 + i * 7; Sign(t, new Vector3((i % 2 == 0 ? -1 : 1) * 6.5f, 2.6f, z), white, red, i % 2 == 0 ? 90 : -90); }
                    Sign(t, new Vector3(0, 6.5f, 19), white, red, 180); Cube(t, "High post", new Vector3(0, 2.7f, 19.4f), new Vector3(.3f, 5.4f, .3f), dark);
                    Kicker(t, "End ramp", new Vector3(0, 0, 9), 6, 6, 1.8f, hazard);
                    Socket(t, "PickupWeapon", new Vector3(0, 0, -13));
                }, 17, 10);
                // 5. parking deck: drive under the first deck, ramp up onto it, ramp again onto a half deck above
                Save("ParkingDeck", t =>
                {
                    float th = Mathf.Tan(17 * Mathf.Deg2Rad);
                    Cube(t, "Deck 1", new Vector3(0, 4.2f, 0), new Vector3(24, .6f, 30), concrete); Cube(t, "Deck 2", new Vector3(0, 8.7f, 8), new Vector3(24, .6f, 14), concrete);
                    for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z++) Cube(t, "Pillar", new Vector3(x * 10.5f, 1.95f, z * 12.5f), new Vector3(1, 3.9f, 1), dark);
                    for (int x = -1; x <= 1; x += 2) Cube(t, "Upper pillar", new Vector3(x * 10.5f, 6.45f, 13.5f), new Vector3(1, 3.9f, 1), dark);
                    Kicker(t, "Ramp to deck 1", new Vector3(5.5f, 0, -15 - 4.5f / th), 11, 4.5f / th, 4.5f, steel);
                    Kicker(t, "Ramp to deck 2", new Vector3(-5.5f, 4.5f, 1 - 4.5f / th), 11, 4.5f / th, 4.5f, steel);
                    for (int x = -1; x <= 1; x += 2) Cube(t, "Kerb", new Vector3(x * 11.8f, 9.25f, 8), new Vector3(.4f, .5f, 14), hazard);
                    Socket(t, "PickupWeapon", new Vector3(0, 0, 0)); Socket(t, "PickupHealth", new Vector3(5, 9, 10));
                }, 28, 10, true);
                // 6. overpass: a bridge you can drive over or under
                Save("Overpass", t =>
                {
                    float th = Mathf.Tan(17 * Mathf.Deg2Rad), rise = 5, len = rise / th;
                    Cube(t, "Bridge", new Vector3(0, rise - .3f, 0), new Vector3(10, .6f, 16), concrete);
                    for (int s = -1; s <= 1; s += 2) { Cube(t, "Rail", new Vector3(s * 4.8f, rise + .45f, 0), new Vector3(.3f, .9f, 16), hazard); Cube(t, "Pier", new Vector3(s * 3.8f, (rise - .6f) / 2, s * 6.5f), new Vector3(1.2f, rise - .6f, 1.2f), dark); }
                    Kicker(t, "Ramp", new Vector3(0, 0, -8 - len), 10, len, rise, steel); Kicker(t, "Ramp", new Vector3(0, 0, 8 + len), 10, len, rise, steel, 180);
                    Socket(t, "PickupTurbo", new Vector3(0, 6, 0));
                }, 25, 10, true);
                // 7. scrap mesa: a raised block with ramps on two sides and drop-offs on the others
                Save("ScrapMesa", t =>
                {
                    float th = Mathf.Tan(17 * Mathf.Deg2Rad), rise = 4, len = rise / th;
                    Cube(t, "Mesa", new Vector3(0, rise / 2, 0), new Vector3(26, rise, 26), rust);
                    Kicker(t, "Ramp", new Vector3(0, 0, -13 - len), 11, len, rise, steel); Kicker(t, "Ramp", new Vector3(-13 - len, 0, 0), 11, len, rise, steel, 90);
                    Cube(t, "Container", new Vector3(9, rise + 1.3f, 8), new Vector3(2.6f, 2.6f, 7), green); Cube(t, "Container", new Vector3(-8, rise + 1.3f, 10), new Vector3(7, 2.6f, 2.6f), rust);
                    for (int i = 0; i < 4; i++) { var c = Cube(t, "Crate (breakable)", new Vector3(6 - i * 1.7f, rise + .75f, -6), Vector3.one * 1.5f, wood); c.AddComponent<Destructible>().hp = 3; }
                    Socket(t, "PickupWeapon", new Vector3(0, rise, 0));
                }, 26, 10, true);
            }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); }
            return made.ToString();
        }
    }
}
