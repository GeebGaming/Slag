using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Renders arenas and cars to image files without entering Play mode.</summary>
    public static class LookPreview
    {
        [MenuItem("Crash Crew/Render look previews")] static void All() { for (int i = 0; i < 4; i++) Shot("arena," + i + ",7,look" + i + ".jpg"); }

        /// <summary>kind(arena|boss),biome,seed,file[,camera]</summary>
        public static string Shot(string a)
        {
            var s = a.Split(','); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); string info = "";
            try
            {
                int id = int.Parse(s[1]), seed = int.Parse(s[2]), cm = s.Length > 4 ? int.Parse(s[4]) : 0; var w = System.Diagnostics.Stopwatch.StartNew(); var ar = s[0] == "arena" && id != 3 ? Arena.Generate(id, seed) : Arena.Build(id); info = "built in " + w.ElapsedMilliseconds + " ms, nav " + ar.nav.Reachable; int verts = 0, rends = 0; foreach (var f in ar.GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh) verts += f.sharedMesh.vertexCount; rends++; } info += ", " + verts / 1000 + "k verts, " + rends + " meshes";
                var T = GameTuning.I; var start = ar.nav.Nearest(id == 3 ? new Vector3(23, 0, -62) : ar.playerStart == Vector3.zero ? new Vector3(0, 0, -ar.half * .6f) : ar.playerStart); var fwd = id == 3 ? Vector3.forward : new Vector3(-start.x, 0, -start.z).normalized;
                void Car(int c, Vector3 p, float yaw, int kit, int paint) { if (Physics.Raycast(p + Vector3.up * 30, Vector3.down, out var h, 60, 1)) p = h.point; var g = new GameObject("car").transform; g.SetPositionAndRotation(p, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, yaw, 0)); var m = PackModel.Mat(T.vehicles[c].hullHex, GameTuning.Paints[paint]); var rig = PackModel.BuildVehicle(T.vehicles[c], g, m, kit); PackModel.BuildWeapon(T.vehicles[c].weapon, rig.socket, m); if (ar.rig.headlights) Beams.Headlights(rig.body, rig.bounds); }
                var side = Vector3.Cross(Vector3.up, fwd); Car(0, start, 0, -1, 0); Car(1, start + fwd * 15 + side * 6, 150, PackModel.Kit[1], 1); Car(2, start + fwd * 20 - side * 6, 200, PackModel.Kit[2], 8); Car(5, start + fwd * 27 + side * 1, 170, PackModel.Kit[5], 5); Car(3, start + fwd * 12 - side * 9, 120, PackModel.Kit[3], 3);
                FX fx = null; if (cm == 3)
                {   // explosions at three ages, plus battle smoke on the nearest rival
                    fx = new GameObject("FX").AddComponent<FX>(); typeof(FX).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(fx, null); void Run(float t) { foreach (var p in fx.GetComponentsInChildren<ParticleSystem>()) p.Simulate(t, false, false, false); }
                    FX.Explosion(start + fwd * 24 - side * 13, 7.5f, null); Run(.55f); FX.Explosion(start + fwd * 19 + side * 12, 7.5f, null); Run(.16f); FX.Explosion(start + fwd * 34 + side * 1, 9, null); for (int i = 0; i < 12; i++) { FX.Smoke(start + fwd * 20 - side * 6 + Vector3.up * (1.5f + i * .35f) + side * i * .12f, 1.2f, .25f, .5f, Vector3.up * 2); } FX.Tracer(start + Vector3.up * 2, start + fwd * 40 + Vector3.up, Color.yellow); Run(.1f);
                }
                var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade(); info += ", " + ar.rig.name;
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 64; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; Vector3 eye = cm == 1 ? new Vector3(ar.half * .9f, 75, -ar.half * .95f) : cm == 2 ? start + fwd * 34 + Vector3.up * 2.6f + side * 3 : start - fwd * 9 + Vector3.up * 4.4f, look = cm == 1 ? Vector3.zero : cm == 2 ? start + fwd * 16 + Vector3.up * 1.2f : start + fwd * 10 + Vector3.up * 1.6f; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/" + s[3], t.EncodeToJPG(88)); Object.DestroyImmediate(t); rt.Release();
            }
            finally { SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            return info;
        }

        /// <summary>cars,file.jpg = six cars in stages of damage; ball,file.jpg,biome,seed = crane mid-swing; props,file.jpg = loose junk.</summary>
        public static string Damage(string a)
        {
            var s = a.Split(','); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); string info = "";
            try
            {
                bool ball = s[0] == "ball"; var ar = !ball ? Arena.Build(0) : s[2] == "3" ? Arena.Build(3) : Arena.Generate(int.Parse(s[2]), int.Parse(s[3])); var T = GameTuning.I; var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade(); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 40; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                Vehicle Car(int c, Vector3 p, float yaw, int kit) { var x = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c], p, Quaternion.Euler(0, yaw, 0), "x", false, new Mods(), 200, 1, kit); x.Give((int)T.vehicles[c].weapon, 1); return x; }
                if (ball)
                {
                    if (!ar.crane) return "NO CRANE"; Physics.SyncTransforms(); int ok = 0, n = 0; Vector3 spot = Vector3.zero, lane = Vector3.forward; bool got = false; for (int i = 0; i < 60; i++) { var q = ar.nav.Random(); var d = q - ar.crane.transform.position; d.y = 0; if (d.magnitude > 60 || d.magnitude < 12 || q.y > 1) continue; n++; if (ar.crane.FindLane(q, Random.insideUnitSphere, out var l)) { ok++; if (!got || d.magnitude > 26 && d.magnitude < 40) { got = true; spot = q; lane = l; } } } info = "lanes free " + ok + "/" + n + ", crane at " + ar.crane.transform.position + ", reachable " + ar.nav.Reachable;
                    ar.crane.Pose(spot, lane, 3); Car(0, spot + lane * 9, 30, -1); Car(1, spot + lane * 16 + Vector3.Cross(Vector3.up, lane) * 5, 200, 1); ar.SpawnExtras(); var eye = spot + Vector3.Cross(Vector3.up, lane) * 30 - lane * 20 + Vector3.up * 13; cam.fieldOfView = 62; cam.transform.position = eye; cam.transform.LookAt(spot + Vector3.up * 11);
                }
                else if (s[0] == "props")
                {
                    var o = new Vector3(0, 0, -50); for (int i = 0; i < 6; i++) Prop.Make(PropKind.Cone, o + new Vector3(i * 1.5f - 7, 0, -2), 0, ar.transform); Prop.Make(PropKind.Barrier, o + new Vector3(4, 0, -1), 10, ar.transform); for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r; i++) Prop.Make(PropKind.Box, o + new Vector3(-5 + (i - (2 - r) / 2f) * 1.06f, r * 1.01f, 2), 0, ar.transform); for (int i = 0; i < 3; i++) Prop.Make(PropKind.Tire, o + new Vector3(0, .18f + i * .35f, 1.5f), 0, ar.transform); Prop.Make(PropKind.Can, o + new Vector3(7, 0, 1), 0, ar.transform); Vent.Create(ar.transform, o + new Vector3(4, 0, 6)); Pickup.Create(PickupKind.Tire, 0, o + new Vector3(-1, 0, 6)); cam.transform.position = o + new Vector3(0, 4, -13); cam.transform.LookAt(o + Vector3.up * .8f);
                }
                else
                {
                    var o = new Vector3(0, 0, -50); Car(0, o + new Vector3(-6, .02f, 0), 150, -1); Car(0, o + new Vector3(-2, .02f, 0), 150, -1).Rough(0, 0b010001, 0, 4); Car(0, o + new Vector3(2, -.02f, 0), 150, -1).Rough(1, 0, 0b010011, 10); Car(0, o + new Vector3(6, -.02f, 0), 150, -1).Rough(1, 0, 0b111111, 14);
                    Car(2, o + new Vector3(-7.5f, .02f, 6), 215, 3).Rough(0, 0b010001, 0, 4); Car(1, o + new Vector3(-2.6f, .02f, 6), 215, 1).Rough(0, 0b100000, 0b010010, 8); Car(4, o + new Vector3(2.4f, .02f, 6), 215, -1).Rough(4, 0b000010, 0b011000, 8); Car(5, o + new Vector3(7.5f, .02f, 6), 215, -1).Rough(8, 0b010000, 0b000010, 8); cam.transform.position = o + new Vector3(0, 5.2f, -12); cam.transform.LookAt(o + new Vector3(0, .7f, 1.6f));
                }
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + s[1], t.EncodeToJPG(88)); Object.DestroyImmediate(t); rt.Release(); return s[0] + " " + info;
            }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); WreckingBall.I = null; }
        }

        /// <summary>A whole fight stepped by hand in edit mode. Timers that read the game clock stand still, so this hunts for exceptions, not balance.</summary>
        public static string Soak(string a)
        {
            var p = a.Split(','); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; var grav = Physics.gravity; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var seen = new System.Collections.Generic.Dictionary<string, int>(); var states = new System.Collections.Generic.HashSet<string>(); int vents = 0, struckN = 0;  WreckingBall.Hits = 0; int flatN = 0, panelN = 0, dead = 0, rolled = 0;
            bool log = Debug.unityLogger.logEnabled;
            try
            {
                Physics.simulationMode = SimulationMode.Script; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = int.Parse(p[0]) == 3 ? Arena.Build(3) : Arena.Generate(int.Parse(p[0]), int.Parse(p[1])); g.run = new RunState { seed = 99 }; g.run.weapons[0] = 2; g.phase = GameManager.Phase.Fight; var T = GameTuning.I;
                Vehicle Car(int c, int team, bool me) { var at = g.arena.nav.Random(); var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c], at + Vector3.up * .5f, Quaternion.identity, me ? "YOU" : "Rival " + team, me, new Mods { mirror = 1 }, me ? 4000 : 160, team, me ? -1 : PackModel.Kit[c]); v.Give((int)v.def.weapon, 1); g.vehicles.Add(v); var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, new EnemyKind { name = "x", near = 10, gun = true }); return v; }
                g.player = Car(0, 0, true); for (int i = 1; i < 6; i++) Car(i, i, false); g.enc = Encounter.CreateMatch(g); g.arena.SpawnPickups(); g.arena.SpawnExtras(); var cc = new GameObject("Cam").AddComponent<Camera>().gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cc.GetComponent<Camera>(); cc.target = g.player; HUD.I = null; HUD.Create(); HUD.Show(true); HUD.I.Bind(g.player); Mirror.I = null; Mirror.Create(); SlowMo.I = null; SlowMo.Create(); g.player.gameObject.AddComponent<NearMiss>(); Physics.SyncTransforms(); Debug.unityLogger.logEnabled = false; g.player.mods.reflex = 1;
                void Call(Object o, string m) { if (!o) return; var f = o.GetType().GetMethod(m, F); if (f == null) return; try { f.Invoke(o, null); } catch (System.Reflection.TargetInvocationException e) { string k = e.InnerException.GetType().Name + ": " + e.InnerException.Message + "\n" + string.Join("\n", System.Linq.Enumerable.Take(e.InnerException.StackTrace.Split('\n'), 3)); seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; } }
                int steps = int.Parse(p[2]); for (int s = 0; s < steps; s++)
                {
                    foreach (var v in g.vehicles.ToArray()) { if (!v) continue; Call(v.GetComponent<AIDriver>(), "Update"); Call(v, "Update"); if (v.isPlayer && s == 0) Call(v.GetComponent<NearMiss>(), "Awake"); Call(v.GetComponent<NearMiss>(), "FixedUpdate"); } for (int k = 0; k < 4; k++) { foreach (var v in g.vehicles) if (v && v.car.enabled) Call(v.car, "FixedUpdate"); foreach (var q in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Call(q, "FixedUpdate"); Physics.Simulate(.02f); } foreach (var v in g.vehicles) if (v) Call(v.car, "Update");
                    if (g.arena.crane) g.arena.crane.Step(.08f); if (g.arena.crane) states.Add(typeof(WreckingBall).GetField("state", F).GetValue(g.arena.crane).ToString()); foreach (var q in g.arena.GetComponentsInChildren<Vent>()) { bool was = q.Hot; q.Step(.08f); if (!was && q.Hot) vents++; } foreach (var q in g.arena.GetComponentsInChildren<Pickup>()) Call(q, "Update"); Call(cc, "LateUpdate"); Call(HUD.I, "LateUpdate"); Call(Mirror.I, "LateUpdate"); Call(SlowMo.I, "Update");
                    if (s % 25 == 0) { var v = g.vehicles[Random.Range(0, g.vehicles.Count)]; if (v && v.Alive) { typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); Explode.Damage(v.Center + Random.onUnitSphere * 2, 6, 30, 11, null, null, "Test"); } } foreach (var v in g.vehicles) if (v) typeof(Vehicle).GetField("shield", F).SetValue(v, 0f);
                    foreach (var v in g.vehicles) if (v && v.Alive && v.car.Rolled) rolled++;
                }
                // repair paths and the ball itself
                foreach (var v in g.vehicles.ToArray()) { if (!v) continue; flatN += v.Flats; for (int m = v.PanelMask; m != 0; m &= m - 1) panelN++; if (!v.Alive) { dead++; continue; } if (!g.arena.crane) continue; typeof(WreckingBall).GetMethod("Hit", F).Invoke(g.arena.crane, new object[] { v, v.Center + Vector3.right * 2, Vector3.left, 34f }); struckN++; Physics.Simulate(.02f); if (v.Alive) { int had = v.Flats; v.Heal(50); v.FixTires(99); if (v.Flats != 0) states.Add("TIRES NOT FIXED"); if (had == 0) states.Add("ball left tires on"); } }
                Debug.unityLogger.logEnabled = log; var b = new System.Text.StringBuilder("dt " + Time.deltaTime + ", crane states " + string.Join(" ", states) + ", tires lost " + flatN + ", panels lost " + panelN + ", wrecked " + dead + ", car-steps rolled over " + rolled + ", swings landed on cars " + (WreckingBall.Hits - struckN) + ", vent eruptions " + vents + ", forced ball hits " + struckN + ", crane " + (g.arena.crane ? "yes" : "NO") + ", exceptions " + seen.Count + "\n"); foreach (var kv in seen) b.AppendLine("x" + kv.Value + " " + kv.Key); return b.ToString();
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Physics.gravity = grav; Time.timeScale = 1; Time.fixedDeltaTime = .02f; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null; ChaseCamera.I = null; SlowMo.I = null; Mirror.I = null; WreckingBall.I = null; }
        }

        /// <summary>Co-op van: two gunners fire their side guns at rivals on each flank: van</summary>
        public static string Van(string a)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; bool log = Debug.unityLogger.logEnabled; var b = new System.Text.StringBuilder(); var errs = new System.Collections.Generic.Dictionary<string, int>();
            try
            {
                Physics.simulationMode = SimulationMode.Script; var T = GameTuning.I; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(0, 8); g.run = new RunState { seed = 99, coop = 3 }; g.phase = GameManager.Phase.Fight; g.enc = Encounter.CreateMatch(g); g.match = false;
                Coop.Leave(); Coop.Join(null, true); Coop.Join(null, false).test = true; Coop.Join(null, false).test = true;
                var cam = new GameObject("Cam").AddComponent<Camera>(); var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; HUD.I = null; HUD.Create(); HUD.Show(true); Debug.unityLogger.logEnabled = false;
                void Call(Object o, string m) { if (!o) return; var f = o.GetType().GetMethod(m, F); if (f == null) return; try { f.Invoke(o, null); } catch (System.Reflection.TargetInvocationException e) { string k = e.InnerException.GetType().Name + ": " + e.InnerException.Message + " " + e.InnerException.StackTrace.Split('\n')[0]; errs[k] = errs.TryGetValue(k, out int n) ? n + 1 : 1; } }
                var st = g.arena.nav.Nearest(g.arena.playerStart); var f0 = new Vector3(-st.x, 0, -st.z).normalized; var side = Vector3.Cross(Vector3.up, f0);
                var van = Vehicle.Spawn(Coop.VanDef, Color.black, st + Vector3.up * .6f, Quaternion.LookRotation(f0), "SWAT VAN", true, new Mods(), 640, 0, PackModel.Kit[5]); g.player = van; g.vehicles.Add(van); var sv = SwatVan.Fit(van); HUD.I.Bind(van);
                Vehicle Foe(Vector3 at) { var v = Vehicle.Spawn(T.vehicles[1], Color.red, at + Vector3.up * .6f, Quaternion.LookRotation(-side), "Rival", false, new Mods(), 400, 1, PackModel.Kit[1]); g.vehicles.Add(v); typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); return v; }
                var left = Foe(st - side * 16 + f0 * 3); var right = Foe(st + side * 18 - f0 * 4); Physics.SyncTransforms(); for (int i = 0; i < 4; i++) Physics.Simulate(.02f);
                cam.transform.SetPositionAndRotation(st - f0 * 14 + Vector3.up * 6, Quaternion.LookRotation(f0 * 14 - Vector3.up * 4)); var size = ((RectTransform)HUD.I.canvas.transform).rect.size;
                Vector2 Cross(Vehicle o) { var q = cam.WorldToScreenPoint(o.Center); return new Vector2((q.x / Screen.width - .5f) * size.x, (q.y / Screen.height - .5f) * size.y); }
                Coop.Players[1].cross = Cross(left); Coop.Players[2].cross = Cross(right);
                for (int s = 0; s < 120; s++) { foreach (var o in new[] { left, right }) typeof(Vehicle).GetField("shield", F).SetValue(o, 0f); Call(sv, "Update"); }
                b.Append("van armor ").Append(van.maxHealth).Append(", top speed ").Append(Coop.VanDef.topSpeed).Append(", left rival lost ").Append(Mathf.RoundToInt(400 - left.health)).Append(", right rival lost ").Append(Mathf.RoundToInt(400 - right.health)).Append(", gun heat ").Append(Coop.Players[1].heat.ToString("0.00")).Append("/").Append(Coop.Players[2].heat.ToString("0.00")).Append(", overheated ").Append(Coop.Players[1].hot);
                // the roof gun goes to a gunner and comes back
                Coop.Players[1].seat = Seat.Roof; Call(sv, "Update"); bool roofAim = van.aimPoint.HasValue || van.target; Coop.Players[1].seat = Seat.Left; Call(sv, "Update"); b.Append(", roof gun aimed by P2 ").Append(roofAim).Append(", back to driver ").Append(!van.aimPoint.HasValue);
                b.Append(", enemy armor x").Append(Coop.EnemyArmor).Append(", damage x").Append(Coop.EnemyDamage).Append(", exceptions ").Append(errs.Count); foreach (var kv in errs) b.Append("\nx").Append(kv.Value).Append(" ").Append(kv.Key); return b.ToString();
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Coop.Leave(); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null; ChaseCamera.I = null; }
        }

        /// <summary>Drives cars into the arena edge from many angles and speeds and reports any that slam to a stop: banks,file.jpg</summary>
        public static string Banks(string a)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; var grav = Physics.gravity; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; bool log = Debug.unityLogger.logEnabled; var b = new System.Text.StringBuilder(); var fixedStep = typeof(CarController).GetMethod("FixedUpdate", F); int bad = 0, all = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script; var T = GameTuning.I; Physics.gravity = Vector3.down * T.gravity; Layers.Setup(); Debug.unityLogger.logEnabled = false;
                for (int id = 0; id < 4; id++)
                {
                    var ar = id == 3 ? Arena.Build(3) : Arena.Generate(id, 8); float half = ar.half; var line = new System.Text.StringBuilder((id == 3 ? "City" : "Arena " + id) + ": ");
                    foreach (Transform t in ar.transform) { bool keep = t.name == "Bank" || t.name == "Wall" || t.name == "Blocker"; var bc = t.GetComponent<BoxCollider>(); if (bc && bc.size.x > 250) keep = true; if (!keep) t.gameObject.SetActive(false); } Physics.SyncTransforms();
                    // (start, heading) pairs: straight at a side, 45 degrees into a side, and into a corner
                    var runs = new (string name, Vector3 at, float yaw)[] { ("side", new Vector3(10, 0, half - 40), 0), ("angled", new Vector3(-30, 0, half - 36), 45), ("corner", new Vector3(half - 45, 0, half - 45), 45), ("far side", new Vector3(half - 40, 0, -20), 90) };
                    foreach (var r in runs) foreach (float mph in new[] { 40f, 65f, 90f })
                    {
                        var v = Vehicle.Spawn(T.vehicles[0], Color.red, r.at + Vector3.up * .6f, Quaternion.Euler(0, r.yaw, 0), "x", false, new Mods(), 500, 0, -1); Physics.SyncTransforms(); var fw = v.transform.forward; v.car.Body.linearVelocity = fw * mph / 2.237f; v.car.cmd = new DriveCommand { throttle = 1 };
                        float top = 0, jolt = 0, joltY = 0; var last = v.car.Body.linearVelocity; for (int s = 0; s < 260; s++) { if (s == 110) v.car.cmd = new DriveCommand { throttle = 0 }; fixedStep.Invoke(v.car, null); Physics.Simulate(.02f); var now = v.car.Body.linearVelocity; float dv = last.magnitude - now.magnitude; if (s > 2 && dv > jolt) { jolt = dv; joltY = v.transform.position.y; } if (a == "trace" && id == 0 && r.name == "side" && mph == 40 && (dv > 2.5f || s % 10 == 0)) b.Append("t").Append(s).Append(" y").Append(v.transform.position.y.ToString("0.0")).Append(" z").Append((half - v.transform.position.z).ToString("0.0")).Append(" v").Append(now.magnitude.ToString("0")).Append(" vy").Append(now.y.ToString("0")).Append(" up").Append(v.transform.up.ToString("0.0")).Append(" g").Append(v.car.Grounded ? 1 : 0).Append(" dv").Append(dv.ToString("0.0")).Append("\n"); last = now; top = Mathf.Max(top, v.transform.position.y); }
                        bool ok = jolt < 5 && v.transform.up.y > .8f; all++; if (!ok) bad++; line.Append(r.name).Append(" ").Append(mph).Append(": up ").Append(top.ToString("0.0")).Append("m jolt ").Append(jolt.ToString("0.0")).Append("@").Append(joltY.ToString("0")).Append(v.transform.up.y > .8f ? "" : " TIPPED").Append(ok ? "" : " <<").Append(" | "); Object.DestroyImmediate(v.gameObject);
                    }
                    b.AppendLine(line.ToString()); if (id < 3 || a.Length == 0) Object.DestroyImmediate(ar.gameObject);
                    else
                    {   // picture of the last arena: a car riding the bank and the rounded corner
                        foreach (Transform t in ar.transform) t.gameObject.SetActive(true); var v = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], new Vector3(10, .6f, half - 40), Quaternion.identity, "x", false, new Mods(), 500, 0, -1); Physics.SyncTransforms(); v.car.Body.linearVelocity = Vector3.forward * 26; v.car.cmd = new DriveCommand { throttle = 1 }; for (int s = 0; s < 34; s++) { fixedStep.Invoke(v.car, null); Physics.Simulate(.02f); }
                        Physics.gravity = grav; var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = ar.rig.Grade(); var cam = new GameObject("Shot").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 60; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var eye = new Vector3(-12, 6, half - 46); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(v.transform.position + Vector3.right * 6 - eye));
                        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tx.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + a, tx.EncodeToJPG(88)); Object.DestroyImmediate(tx); rt.Release();
                    }
                }
                b.Append(all - bad).Append(" of ").Append(all).Append(" runs rode the bank cleanly"); return b.ToString();
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Physics.gravity = grav; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }

        /// <summary>Helicopters and the curved walls, stepped by hand: air,arena,seed,file.jpg</summary>
        public static string Air(string a)
        {
            var p = a.Split(','); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; var grav = Physics.gravity; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; bool log = Debug.unityLogger.logEnabled; var b = new System.Text.StringBuilder(); var errs = new System.Collections.Generic.Dictionary<string, int>();
            try
            {
                Physics.simulationMode = SimulationMode.Script; var T = GameTuning.I; Physics.gravity = Vector3.down * T.gravity; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(int.Parse(p[0]), int.Parse(p[1])); g.run = new RunState { seed = 99 }; g.phase = GameManager.Phase.Fight; g.match = true; g.enc = Encounter.CreateMatch(g);
                var cc = new GameObject("Cam").AddComponent<Camera>().gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cc.GetComponent<Camera>(); HUD.I = null; HUD.Create(); HUD.Show(true); Debug.unityLogger.logEnabled = false;
                void Call(Object o, string m) { if (!o) return; var f = o.GetType().GetMethod(m, F); if (f == null) return; try { f.Invoke(o, null); } catch (System.Reflection.TargetInvocationException e) { string k = e.InnerException.GetType().Name + ": " + e.InnerException.Message + " " + e.InnerException.StackTrace.Split('\n')[0]; errs[k] = errs.TryGetValue(k, out int n) ? n + 1 : 1; } }
                void Step(int n) { for (int s = 0; s < n; s++) { foreach (var v in g.vehicles.ToArray()) if (v) { if (v.car.enabled) Call(v.car, "FixedUpdate"); Call(v, "Update"); } foreach (var h in Object.FindObjectsByType<Heli>(FindObjectsSortMode.None)) { Call(h, "FixedUpdate"); Call(h, "LateUpdate"); } foreach (var q in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Call(q, "FixedUpdate"); Physics.Simulate(.02f); } }
                Vehicle Car(int c, Vector3 at, float yaw, int team, float hp) { var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c], at + Vector3.up * .6f, Quaternion.Euler(0, yaw, 0), team == 0 ? "YOU" : "Chopper", team == 0, new Mods(), hp, team, PackModel.Kit[c]); g.vehicles.Add(v); return v; }
                // 1. two helicopters attack a parked car
                var st = g.arena.nav.Nearest(g.arena.playerStart); var me = Car(0, st, 0, 0, 5000); g.player = me; var h1 = Car(0, st + new Vector3(20, 0, 30), 0, 1, 125); Heli.Fit(h1, 1); var h2 = Car(0, st + new Vector3(-25, 0, 35), 0, 1, 165); Heli.Fit(h2, 2); Physics.SyncTransforms();
                float lowest = 99, highest = 0, near = 999, far = 0; for (int s = 0; s < 600; s++) { Step(1); foreach (var h in new[] { h1, h2 }) { float above = h.transform.position.y - me.transform.position.y, d = Vector3.Distance(Vector3.ProjectOnPlane(h.transform.position - me.transform.position, Vector3.up), Vector3.zero); if (s > 150) { lowest = Mathf.Min(lowest, above); highest = Mathf.Max(highest, above); near = Mathf.Min(near, d); far = Mathf.Max(far, d); } } }
                b.Append("helis after 12 s: height above car ").Append(lowest.ToString("0")).Append("-").Append(highest.ToString("0")).Append(" m, distance ").Append(near.ToString("0")).Append("-").Append(far.ToString("0")).Append(" m, gatling damage to car ").Append(Mathf.RoundToInt(5000 - me.health));
                // shoot one down
                typeof(Vehicle).GetField("shield", F).SetValue(h1, 0f); try { h1.Damage(500, me, h1.Center, "Test"); } catch (System.Exception e) { b.Append(" [death: " + e.GetType().Name + " " + e.StackTrace.Split('\n')[0] + "]"); } float y0 = h1.transform.position.y; Step(250); b.Append(", downed chopper fell from ").Append(y0.ToString("0")).Append(" m to ").Append(h1.transform.position.y.ToString("0.0")).Append(" m, crashed ").Append(typeof(Heli).GetField("crashed", F).GetValue(h1.GetComponent<Heli>())).Append(", loose car parts ").Append(Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Length > 0 ? CountDebris() : 0).Append("\n");
                int CountDebris() { int n = 0; foreach (var x in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (x.gameObject.name == "Debris") n++; return n; }
                // 2. the curved wall: drive straight at it at different speeds
                g.vehicles.Remove(h1); g.vehicles.Remove(h2); Object.DestroyImmediate(h1.gameObject); Object.DestroyImmediate(h2.gameObject); g.vehicles.Remove(me); Object.DestroyImmediate(me.gameObject); var half = g.arena.half;
                foreach (float mph in new[] { 30f, 55f, 80f })
                {
                    var c = Car(0, new Vector3(20, 0, half - 22), 0, 0, 5000); Physics.SyncTransforms(); c.car.Body.linearVelocity = Vector3.forward * mph / 2.237f; float top = 0, tilt = 0; for (int s = 0; s < 220; s++) { c.car.cmd = new DriveCommand { throttle = s < 60 ? 1 : 0 }; Step(1); top = Mathf.Max(top, c.transform.position.y); tilt = Mathf.Max(tilt, Vector3.Angle(c.transform.up, Vector3.up)); }
                    b.Append("into wall at ").Append(mph).Append(" mph: rode up to ").Append(top.ToString("0.0")).Append(" m, tilted ").Append(tilt.ToString("0")).Append(" deg, ended ").Append((half - c.transform.position.z).ToString("0")).Append(" m from wall, upright ").Append(c.transform.up.y.ToString("0.00")).Append("; "); g.vehicles.Remove(c); Object.DestroyImmediate(c.gameObject);
                }
                // 3. a picture: two helicopters over the player near a bank
                var at = new Vector3(30, 0, half - 30); var hero = Car(0, at, 20, 0, 500); var c1 = Car(0, at + new Vector3(-8, 0, 20), 0, 1, 125); Heli.Fit(c1, 1); var c2 = Car(0, at + new Vector3(14, 0, 14), 0, 1, 165); Heli.Fit(c2, 2); Physics.SyncTransforms(); for (int s = 0; s < 200; s++) foreach (var h in new[] { c1, c2 }) { Call(h.GetComponent<Heli>(), "FixedUpdate"); Physics.Simulate(.02f); } foreach (var h in new[] { c1, c2 }) Call(h.GetComponent<Heli>(), "LateUpdate");
                Physics.gravity = grav; var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = g.arena.rig.Grade(); var cam = new GameObject("Shot").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 62; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var eye = at + new Vector3(-6, 3.2f, -14); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at + new Vector3(4, 7, 22) - eye));
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tx.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + p[2], tx.EncodeToJPG(88)); Object.DestroyImmediate(tx); rt.Release();
                b.Append("\nexceptions ").Append(errs.Count); foreach (var kv in errs) b.Append("\nx").Append(kv.Value).Append(" ").Append(kv.Key); return b.ToString();
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Physics.gravity = grav; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null; ChaseCamera.I = null; }
        }

        /// <summary>Flail and harpoon, stepped by hand with real car physics: tow,arena,seed,file.jpg</summary>
        public static string Tow(string a)
        {
            var p = a.Split(','); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; bool log = Debug.unityLogger.logEnabled; var b = new System.Text.StringBuilder(); var errs = new System.Collections.Generic.Dictionary<string, int>();
            try
            {
                Physics.simulationMode = SimulationMode.Script; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Generate(int.Parse(p[0]), int.Parse(p[1])); g.run = new RunState { seed = 99 }; g.phase = GameManager.Phase.Fight; var T = GameTuning.I;
                var cc = new GameObject("Cam").AddComponent<Camera>().gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cc.GetComponent<Camera>(); HUD.I = null; HUD.Create(); HUD.Show(true); Debug.unityLogger.logEnabled = false;
                void Call(Object o, string m) { if (!o) return; var f = o.GetType().GetMethod(m, F); if (f == null) return; try { f.Invoke(o, null); } catch (System.Reflection.TargetInvocationException e) { string k = e.InnerException.GetType().Name + ": " + e.InnerException.Message + " " + e.InnerException.StackTrace.Split('\n')[0]; errs[k] = errs.TryGetValue(k, out int n) ? n + 1 : 1; } }
                // open ground: the middle of the arena, cleared of scenery
                var grav = Physics.gravity; Physics.gravity = Vector3.down * T.gravity; var st = new Vector3(3000, 0, 0); var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = st + new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(400, 1, 400); ground.GetComponent<Renderer>().enabled = false;
                Vehicle Car(int c, Vector3 at, float yaw, int team, Mods m) { var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c], at + Vector3.up * .6f, Quaternion.Euler(0, yaw, 0), team == 0 ? "YOU" : "Rival", team == 0, m, team == 0 ? 4000 : 400, team, PackModel.Kit[c]); g.vehicles.Add(v); return v; }
                void Step(int n, System.Action each = null) { for (int s = 0; s < n; s++) { each?.Invoke(); foreach (var v in g.vehicles) if (v && v.car.enabled) Call(v.car, "FixedUpdate"); foreach (var f in Object.FindObjectsByType<Flail>(FindObjectsSortMode.None)) Call(f, "FixedUpdate"); foreach (var h in Object.FindObjectsByType<Harpoon>(FindObjectsSortMode.None)) Call(h, "FixedUpdate"); Physics.Simulate(.02f); foreach (var v in g.vehicles) typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); } foreach (var f in Object.FindObjectsByType<Flail>(FindObjectsSortMode.None)) Call(f, "LateUpdate"); }
                // 1. the flail: drive past three parked rivals, then throw the car into a hard drift so the ball whips round
                Vehicle me = null; Flail fl = null; float maxStretch = 0, minY = 99; bool nan = false; var speeds = new System.Collections.Generic.List<string>(); var path = new System.Collections.Generic.List<(Vector3 p, Vector3 v)>();
                Vehicle[] FlailRun(System.Collections.Generic.List<Vector3> at)
                {   // drive straight, then throw the car into a hard drift so the ball whips round
                    if (me) { g.vehicles.Remove(me); Object.DestroyImmediate(me.gameObject); } if (fl) Object.DestroyImmediate(fl.gameObject); me = Car(0, st, 0, 0, new Mods { flail = 1 }); fl = Object.FindFirstObjectByType<Flail>(); var ds = at.ConvertAll(q => Car(1 + at.IndexOf(q) % 5, q - Vector3.up * .6f, at.IndexOf(q) * 70, 1, new Mods())).ToArray(); Physics.SyncTransforms(); path.Clear(); speeds.Clear();
                    for (int s = 0; s < 260; s++)
                    {
                        float t = s * .02f; me.car.cmd = new DriveCommand { throttle = 1, steer = t < 1.7f ? 0 : t < 3.4f ? -1 : .6f, drift = t > 1.7f && t < 3.1f }; Step(1);
                        var bp = fl.Ball; path.Add((bp, fl.BallVelocity)); if (float.IsNaN(bp.x)) nan = true; minY = Mathf.Min(minY, bp.y); maxStretch = Mathf.Max(maxStretch, Vector3.Distance(bp, me.rig.body.position)); if (s % 26 == 0) speeds.Add(Mathf.RoundToInt(me.car.Body.linearVelocity.magnitude * 2.237f) + "/" + Mathf.RoundToInt(fl.BallVelocity.magnitude * 2.237f));
                    }
                    return ds;
                }
                FlailRun(new System.Collections.Generic.List<Vector3>()); b.Append("flail ").Append(fl ? "made" : "MISSING").Append(", car/ball mph every half second ").Append(string.Join(" ", speeds)).Append(", ball top speed ").Append(Mathf.RoundToInt(fl.TopSpeed * 2.237f)).Append(" mph, farthest from car ").Append(maxStretch.ToString("0.0")).Append(" m, lowest ").Append(minY.ToString("0.00")).Append(nan ? ", NaN!" : "");
                // put parked rivals right where the ball went: one in a slow moment, two at whip speed
                var spots = new System.Collections.Generic.List<Vector3>(); var hitAt = new System.Collections.Generic.List<string>(); int last = -99; foreach (int want in new[] { 0, 1, 1 }) for (int s = 30; s < path.Count; s++) { float sp = path[s].v.magnitude; bool ok = want == 0 ? sp > 4 && sp < 12 : sp > 32; if (!ok || s - last < 35 || spots.Exists(q => Vector3.Distance(q, path[s].p) < 9)) continue; var off = Vector3.ProjectOnPlane(path[s].v, Vector3.up).normalized * 2.6f; spots.Add(new Vector3(path[s].p.x, st.y, path[s].p.z) + off); hitAt.Add(Mathf.RoundToInt(sp * 2.237f) + " mph"); last = s; break; }
                var tr = new System.Collections.Generic.List<string>(); Flail.Trace = x => { if (tr.Count < 14) tr.Add(x); }; Vehicle[] dummies = null; for (int i = 0; i < spots.Count; i++) { if (dummies != null) foreach (var d in dummies) { g.vehicles.Remove(d); Object.DestroyImmediate(d.gameObject); } dummies = FlailRun(new System.Collections.Generic.List<Vector3> { spots[i] }); b.Append(", rival in ball path at ").Append(hitAt[i]).Append(" lost ").Append(Mathf.RoundToInt(400 - dummies[0].health)); } b.Append(", biggest hit ").Append(Mathf.RoundToInt(fl.LastHit));
                // a parked car rolling slowly into a still ball
                me.car.cmd = default; Step(150, () => me.car.cmd = new DriveCommand { throttle = -1 }); foreach (var d in dummies) { g.vehicles.Remove(d); Object.DestroyImmediate(d.gameObject); }
                var bump = Car(1, fl.Ball + Vector3.right * 9, -90, 1, new Mods()); Physics.SyncTransforms(); float bh = bump.health; Step(90, () => { me.car.cmd = new DriveCommand { throttle = 0 }; bump.car.cmd = new DriveCommand { throttle = .35f }; }); b.Append(", slow car into still ball lost ").Append(Mathf.RoundToInt(bh - bump.health)).Append("\n").Append(string.Join("\n", tr)).Append("\n"); Flail.Trace = null; g.vehicles.Remove(bump); Object.DestroyImmediate(bump.gameObject);
                Object.DestroyImmediate(fl.gameObject); g.vehicles.Remove(me); Object.DestroyImmediate(me.gameObject);
                // 2. the harpoon: a car tries to drive away, first free, then hooked, then on turbo
                float Run(bool hook, bool turbo, out string what)
                {
                    var runner = Car(0, st, 0, 0, new Mods()); var hunter = Car(3, st + new Vector3(0, 0, -16), 0, 1, new Mods()); var gun = HarpoonGun.Fit(hunter); Physics.SyncTransforms(); Step(40); Harpoon shot = null; if (hook) shot = Harpoon.Fire(gun, runner); what = "";
                    float v0 = 0; for (int s = 0; s < 200; s++) { runner.car.cmd = new DriveCommand { throttle = 1, turbo = turbo && s > 60 }; hunter.car.cmd = new DriveCommand { throttle = shot && shot.Stuck ? -1 : 0 }; runner.car.turbo = 100; Step(1); if (s == 20) what = shot ? (shot.Stuck ? "hooked" : "missed") : "free"; if (s == 199) what += shot && shot.Stuck ? ", still hooked at 4 s" : ", free at 4 s"; if (turbo && s > 60 && !(shot && shot.Stuck) && !what.Contains("ripped")) what += ", ripped free " + ((s - 60) * .02f).ToString("0.0") + " s into turbo"; if (s >= 150) v0 += runner.car.Body.linearVelocity.magnitude / 50; }
                    float hurt = 4000 - runner.health; what += ", harpoon hit " + Mathf.RoundToInt(hurt); g.vehicles.Remove(runner); g.vehicles.Remove(hunter); if (shot) Object.DestroyImmediate(shot.gameObject); Object.DestroyImmediate(runner.gameObject); Object.DestroyImmediate(hunter.gameObject); return v0 * 2.237f;
                }
                float free = Run(false, false, out var w0), held = Run(true, false, out var w1), boost = Run(true, true, out var w2);
                b.Append("runner speed after 4 s: free ").Append(free.ToString("0")).Append(" mph (").Append(w0).Append("), hooked ").Append(held.ToString("0")).Append(" mph (").Append(w1).Append("), hooked on turbo ").Append(boost.ToString("0")).Append(" mph (").Append(w2).Append(")\n");
                // 3. a picture: the flail mid-swing and a Harpooner with its cable in a rival
                Physics.gravity = grav; Object.DestroyImmediate(ground); var cam0 = g.arena.nav.Nearest(g.arena.playerStart); var fwd = new Vector3(-cam0.x, 0, -cam0.z).normalized; var side = Vector3.Cross(Vector3.up, fwd);
                var hero = Car(0, cam0 + fwd * 14, 0, 0, new Mods { flail = 1 }); hero.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0, -60, 0) * fwd); var f2 = Object.FindFirstObjectByType<Flail>(); Physics.SyncTransforms(); for (int s = 0; s < 120; s++) { hero.transform.position += hero.transform.forward * .5f; hero.transform.Rotate(0, 2.2f, 0); Physics.SyncTransforms(); Call(f2, "FixedUpdate"); } Call(f2, "LateUpdate");
                var prey = Car(1, hero.transform.position + side * 12 + fwd * 10, 0, 1, new Mods()); var hun = Car(3, prey.transform.position + fwd * 16 + side * 4, 0, 1, new Mods()); hun.team = 1; prey.team = 0; hun.transform.rotation = Quaternion.LookRotation(prey.transform.position - hun.transform.position); prey.transform.rotation = Quaternion.LookRotation(-(hun.transform.position - prey.transform.position)); var hg = HarpoonGun.Fit(hun); Physics.SyncTransforms(); Harpoon.Preview(hg, prey, prey.Center - prey.transform.forward * 1.6f + Vector3.up * .3f);
                var vol = new GameObject("Post").AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.sharedProfile = g.arena.rig.Grade(); var cam = new GameObject("Shot").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 58; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var look = Vector3.Lerp(hero.transform.position, prey.transform.position, .5f); var eye = look - fwd * 26 - side * 10 + Vector3.up * 14; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(1600, 900, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tx.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + p[2], tx.EncodeToJPG(88)); Object.DestroyImmediate(tx); rt.Release();
                b.Append("exceptions ").Append(errs.Count); foreach (var kv in errs) b.Append("\nx").Append(kv.Value).Append(" ").Append(kv.Key); return b.ToString();
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null; ChaseCamera.I = null; }
        }

        /// <summary>Steps the real car physics by hand on flat ground, with no game running.</summary>
        public static string PhysicsCheck()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; var b = new System.Text.StringBuilder(); var grav = Physics.gravity; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var fixedStep = typeof(CarController).GetMethod("FixedUpdate", F);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Physics.gravity = Vector3.down * GameTuning.I.gravity; var floor = new GameObject("Floor").AddComponent<BoxCollider>(); floor.size = new Vector3(4000, 2, 4000); floor.transform.position = Vector3.down; var T = GameTuning.I; Vehicle v = null;
                void New(int c, int kit, Vector3 speed) { if (v) Object.DestroyImmediate(v.gameObject); v = Vehicle.Spawn(T.vehicles[c], Color.red, Vector3.up * .1f, Quaternion.identity, "x", true, new Mods(), 200, 0, kit); Physics.SyncTransforms(); v.car.Body.linearVelocity = speed; }
                float low = 1; void Run(float sec, System.Action<float> each = null) { for (float t = 0; t < sec; t += .02f) { each?.Invoke(t); fixedStep.Invoke(v.car, null); Physics.Simulate(.02f); low = Mathf.Min(low, v.transform.up.y); } }
                for (int c = 0; c < 6; c++)
                {
                    string line = T.vehicles[c].name; New(c, -1, Vector3.zero); v.car.cmd = new DriveCommand { throttle = 1 }; Run(6); line += ": top " + v.car.ForwardSpeed.ToString("0.0") + ", drift off line " + v.transform.position.x.ToString("0.0"); low = 1; v.car.cmd = new DriveCommand { throttle = 1, steer = 1 }; Run(3); line += "; full lock lowest upright " + low.ToString("0.00"); low = 1; Run(3, t => v.car.cmd = new DriveCommand { throttle = 1, drift = true, steer = Mathf.Repeat(t, 1) < .5f ? 1 : -1 }); line += "; slalom drift " + low.ToString("0.00");
                    New(c, -1, Vector3.zero); v.BlowTire(0, null, true); v.car.cmd = new DriveCommand { throttle = 1 }; Run(6); line += "; front rim: top " + v.car.ForwardSpeed.ToString("0.0") + ", heading " + Mathf.DeltaAngle(0, v.transform.eulerAngles.y).ToString("0") + ", lean " + Vector3.Angle(v.transform.up, Vector3.up).ToString("0.0"); low = 1; v.car.cmd = new DriveCommand { throttle = 1, steer = 1 }; Run(2); line += ", lock " + low.ToString("0.00");
                    New(c, -1, Vector3.forward * 20); Run(.3f); v.car.Body.AddForce(Vector3.up * 7 + Vector3.right * 9, ForceMode.VelocityChange); v.car.Tumble(1.2f, Vector3.back * 4.5f); v.car.cmd = default; low = 1; Run(2); line += "; big side hit lowest " + low.ToString("0.00"); Run(2.5f); line += ", after 4.5 s upright " + v.transform.up.y.ToString("0.00") + " rolled " + v.car.Rolled;
                    v.car.Body.rotation = Quaternion.Euler(0, 0, 178); v.car.Body.position = Vector3.up * 2.4f; v.car.Body.linearVelocity = v.car.Body.angularVelocity = Vector3.zero; v.car.cmd = default; Run(2); bool rolled = v.car.Rolled; v.car.cmd = new DriveCommand { jump = true }; float took = -1; Run(3, t => { if (t > .05f) v.car.cmd = default; if (took < 0 && t > .3f && v.transform.up.y > .9f) took = t; }); line += "; on roof " + rolled + ", flip key rights it in " + took.ToString("0.0") + " s, upright " + v.transform.up.y.ToString("0.00"); b.AppendLine(line);
                }
                int over = 0, tries = 0, past = 0; for (int i = 0; i < 24; i++) { New(i % 6, -1, Quaternion.Euler(0, i * 40, 0) * Vector3.forward * 18); Run(.2f); v.car.Body.AddForce(Vector3.up * (5 + i % 4) + Vector3.right * 9, ForceMode.VelocityChange); v.car.Tumble(1.1f, Vector3.back * (3 + i % 5 * .6f)); v.car.cmd = default; low = 1; Run(3.2f); tries++; if (low < .2f) past++; if (v.transform.up.y < .35f) over++; } b.AppendLine("hard side hits that end upside down or on the side: " + over + "/" + tries + ", went past 80 degrees: " + past);
                foreach (PropKind k in System.Enum.GetValues(typeof(PropKind)))
                {
                    New(0, -1, Vector3.zero); var pr = Prop.Make(k, new Vector3(0, k == PropKind.Tire ? .18f : .01f, 40), 0, null); Physics.SyncTransforms(); v.car.cmd = new DriveCommand { throttle = 1 }; float top = 0, far = 0, before = 0; Run(4, t => { if (v.transform.position.z < 36) before = v.car.ForwardSpeed; top = Mathf.Max(top, pr.transform.position.y); far = Mathf.Max(far, pr.body.linearVelocity.magnitude); }); b.AppendLine(k + ": thrown to " + far.ToString("0") + " m/s, " + top.ToString("0.0") + " m high; car speed before " + before.ToString("0.0") + ", after " + v.car.ForwardSpeed.ToString("0.0") + ", upright " + v.transform.up.y.ToString("0.00")); Object.DestroyImmediate(pr.gameObject);
                }
                return b.ToString();
            }
            finally { Physics.simulationMode = mode; Physics.gravity = grav; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }

        /// <summary>What is blocking the sun from a patch of open ground?</summary>
        public static string SunCheck(string a)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var b = new System.Text.StringBuilder();
            try
            {
                var s = a.Split(','); var ar = Arena.Generate(int.Parse(s[0]), int.Parse(s[1])); var sun = RenderSettings.sun; b.AppendLine(ar.rig.name + " sun forward " + sun.transform.forward + " ambient up " + RenderSettings.ambientProbe[0, 0] + " ground " + RenderSettings.ambientGroundColor);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 60; cam.allowHDR = true; var st = ar.playerStart; cam.transform.position = st * .6f + Vector3.up * 9; cam.transform.rotation = Quaternion.Euler(60, 0, 0);
                float Lum() { var rt = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGBFloat); cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(64, 64, TextureFormat.RGBAFloat, false); t.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null; var c = Color.black; foreach (var q in t.GetPixels()) c += q / 4096f; return (c.r + c.g + c.b) / 3; }
                b.AppendLine("normal " + Lum()); sun.shadows = LightShadows.None; b.AppendLine("sun shadows off " + Lum()); sun.shadows = LightShadows.Soft; float was = sun.intensity; sun.intensity = 0; b.AppendLine("sun off " + Lum()); sun.intensity = was; RenderSettings.sun = sun;
                foreach (var r in ar.GetComponentsInChildren<MeshRenderer>()) if (r.shadowCastingMode != ShadowCastingMode.Off && r.bounds.size.magnitude > 90) b.AppendLine("big caster " + r.name + " " + r.sharedMaterial.GetColor("_BaseColor") + " " + r.bounds);
                foreach (var pitch in new[] { 13f, 17, 21, 25 }) { sun.transform.rotation = Quaternion.Euler(pitch, -52, 0); b.AppendLine("pitch " + pitch + ": " + Lum()); } return b.ToString();
            }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); WreckingBall.I = null; }
        }

        /// <summary>Draws the menu icons for the unlockable guns.</summary>
        public static string GunIcons()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog;
            try
            {
                RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Color.white * .9f; RenderSettings.ambientEquatorColor = Color.white * .6f; RenderSettings.ambientGroundColor = Color.white * .35f; Assets.SurfaceGlobals(false, 0, Color.grey, Color.black); var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.4f; sun.transform.rotation = Quaternion.Euler(42, 150, 0); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.orthographic = true; cam.allowHDR = false;
                for (int g = GameTuning.Base; g < GameTuning.Guns; g++)
                {
                    var root = new GameObject("Gun").transform; var w = Guns.Build((WeaponId)g, root); root.rotation = Quaternion.Euler(0, 122, 0); root.position = Vector3.right * g * 20; var b = new Bounds(root.position, Vector3.zero); bool one = false; foreach (var r in root.GetComponentsInChildren<Renderer>()) { if (!one) { b = r.bounds; one = true; } else b.Encapsulate(r.bounds); }
                    cam.transform.rotation = Quaternion.Euler(18, 0, 0); cam.transform.position = b.center - cam.transform.forward * 12; cam.aspect = 4f / 3; cam.orthographicSize = Mathf.Max(b.extents.y * 1.15f, b.extents.x / cam.aspect * 1.08f); var rt = new RenderTexture(256, 192, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(256, 192, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 256, 192), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null; File.WriteAllBytes("Assets/CrashCrew/Resources/Icons/weapon_" + g + ".png", t.EncodeToPNG()); Object.DestroyImmediate(root.gameObject);
                }
                return "ok";
            }
            finally { RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); AssetDatabase.Refresh(); }
        }

        /// <summary>Fires every unlockable gun at a row of parked cars and reports what it did.</summary>
        public static string GunCheck()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; var b = new System.Text.StringBuilder(); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; bool log = Debug.unityLogger.logEnabled;
            try
            {
                Physics.simulationMode = SimulationMode.Script; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; g.phase = GameManager.Phase.Fight; g.run = new RunState { seed = 1 }; var floor = new GameObject("Floor").AddComponent<BoxCollider>(); floor.size = new Vector3(900, 2, 900); floor.transform.position = Vector3.down; var T = GameTuning.I; Debug.unityLogger.logEnabled = false;
                for (int w = 0; w < GameTuning.Guns; w++)
                {
                    foreach (var v in g.vehicles) if (v) Object.DestroyImmediate(v.gameObject); g.vehicles.Clear(); Vehicle Car(int team, Vector3 p) { var v = Vehicle.Spawn(T.vehicles[team % 6], Color.red, p, Quaternion.identity, "x", team == 0, new Mods(), 1000, team); typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); g.vehicles.Add(v); return v; }
                    var me = Car(0, Vector3.zero); for (int i = 0; i < 4; i++) Car(i + 1, new Vector3(i * 1.4f - 2, 0, 15 + i * 9)); g.player = me; me.Give(w, 1); me.target = g.vehicles[1]; Physics.SyncTransforms(); string err = ""; var def = T.weapons[w];
                    try { typeof(Vehicle).GetField("queuedId", F).SetValue(me, (WeaponId)w); typeof(Vehicle).GetField("queuedMult", F).SetValue(me, 1f); for (int i = 0; i < def.count; i++) { typeof(Vehicle).GetField("queued", F).SetValue(me, 1); typeof(Vehicle).GetMethod("FireQueued", F).Invoke(me, null); } for (int s = 0; s < 260; s++) { foreach (var q in Object.FindObjectsByType<SawBlade>(FindObjectsSortMode.None)) q.Step(.02f); foreach (var q in Object.FindObjectsByType<Orb>(FindObjectsSortMode.None)) q.Step(.02f); if (w < GameTuning.Base) foreach (var q in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) typeof(Projectile).GetMethod("FixedUpdate", F).Invoke(q, null); Physics.Simulate(.02f); } }
                    catch (System.Exception e) { err = " ERROR " + (e.InnerException ?? e).Message + (e.InnerException ?? e).StackTrace.Split('\n')[0]; }
                    string hits = ""; float sum = 0; int flats = 0; for (int i = 1; i < 5; i++) { float d = 1000 - g.vehicles[i].health; sum += d; hits += d.ToString("0") + " "; flats += g.vehicles[i].Flats; } b.AppendLine(def.name + ": damage to cars in order " + hits + "total " + sum.ToString("0") + ", own " + (1000 - me.health).ToString("0") + ", tires " + flats + ", first car now at " + g.vehicles[1].transform.position.ToString("0") + err);
                }
                return b.ToString();
            }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); foreach (var q in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(q.gameObject); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = null; }
        }

        /// <summary>Runs the dodge detector on scripted passes, with no game running.</summary>
        public static string DodgeCheck()
        {
            var b = new System.Text.StringBuilder(); void Case(string name, System.Func<float, Vector3> me, System.Func<float, Vector3> car, bool want)
            {
                var t = new NearMiss.Threat(); bool hit = false, got = false; float bump = -99, min = 99; for (float s = .02f; s < 3; s += .02f) { Vector3 a = me(s), c = car(s), va = (a - me(s - .02f)) / .02f, vc = (c - car(s - .02f)) / .02f, rel = c - a; min = Mathf.Min(min, rel.magnitude); if (rel.magnitude < 2.6f) { bump = s; hit = true; } bool aimed = vc.magnitude > 13 && Vector3.Dot(vc.normalized, -rel.normalized) > .8f; if (NearMiss.Step(t, rel, vc - va, aimed, s, bump)) got = true; }
                b.AppendLine((got == want ? "ok    " : "WRONG ") + name + ": slow-mo " + got + ", contact " + hit + ", closest " + min.ToString("0.0") + " m");
            }
            Vector3 Dodge(float s, float when, float speed) { return new Vector3(Mathf.Max(0, s - when) * speed, 0, 0); } Vector3 Ram(float s, float x = 0) { return new Vector3(x, 0, 30 - 26 * s); }
            Case("head-on, no dodge", s => Vector3.zero, s => Ram(s), false); Case("swerve 0.5 s before impact", s => Dodge(s, .6f, 9), s => Ram(s), true); Case("swerve 0.3 s before impact", s => Dodge(s, .85f, 14), s => Ram(s), true); Case("early swerve, 1 s before", s => Dodge(s, .05f, 9), s => Ram(s), false); Case("car passing 4 m to the side", s => Vector3.zero, s => Ram(s, 4), false); Case("car passing 12 m away", s => Vector3.zero, s => Ram(s, 12), false); Case("slow car, 10 m/s", s => Dodge(s, 1.5f, 9), s => new Vector3(0, 0, 20 - 10 * s), false);
            Case("side-on ram, we accelerate clear", s => new Vector3(0, 0, 6 * s + Mathf.Max(0, s - .8f) * 22), s => new Vector3(30 - 26 * s, 0, 7), true); return b.ToString();
        }

        /// <summary>Renders one interface page: main, cars, map, reward, shop, pause, results or hud.</summary>
        public static string Page(string a)
        {
            var s = a.Split(','); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; Canvas cv = null;
            try
            {
                bool dodge = s[0] == "dodge", slow = s[0] == "slowmo" || dodge, hud = s[0] == "hud" || slow; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; g.arena = hud ? (s[2] == "3" ? Arena.Build(3) : Arena.Generate(int.Parse(s[2]), 7)) : Arena.Build(0); g.car = 0; g.run = new RunState { flats = 5, seed = 4242, scrap = 145, hp = .68f, row = 2, col = 2, kills = 19, fights = 3, time = 512 }; g.run.weapons[0] = 2; g.run.weapons[2] = 1; g.run.ups.AddRange(new[] { "hot", "hot", "shock", "plate", "drone" }); g.map = g.run.Map(); for (int c = 0; c < 5; c++) if (g.map[2, c] != null) { g.run.col = c; break; } g.run.path.AddRange(new[] { 2, 2, g.run.col }); g.node = new MapNode(); g.chromeEarned = 96;
                var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = g.arena.rig.Grade(); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 46; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                if (!hud)
                {
                    g.phase = GameManager.Phase.Menu; if (s[0] == "main" || s[0] == "cars") g.ShowCar(); cam.transform.position = g.arena.stage + new Vector3(-1.6f, 3.1f, -10.4f); cam.transform.LookAt(g.arena.stage + new Vector3(-2.7f, 1.7f, 0)); Menu.I = null; Menu.Create(); cv = Menu.I.canvas; var M = typeof(Menu);
                    if (s[0] == "main") Menu.I.Main(); else if (s[0] == "cars") M.GetMethod("CarSelect", F).Invoke(Menu.I, null); else if (s[0] == "map") Menu.I.Map(); else if (s[0] == "reward") Menu.I.Reward("FIGHT WON", "Field repair: +8% armor. Now bolt on one upgrade.", .2f); else if (s[0] == "shop") Menu.I.Shop(); else if (s[0] == "arsenal") M.GetMethod("Arsenal", F).Invoke(Menu.I, null); else if (s[0] == "settings") M.GetMethod("Settings", F).Invoke(Menu.I, new object[] { (System.Action)(() => { }) }); else if (s[0] == "results") Menu.I.Results(false, "Shredder, shredder"); else M.GetMethod("PauseScreen", F).Invoke(Menu.I, null);
                }
                else
                {
                    var T = GameTuning.I; g.phase = GameManager.Phase.Fight; var st = g.arena.nav.Nearest(g.arena.playerStart); var f = new Vector3(-st.x, 0, -st.z).normalized; var side = Vector3.Cross(Vector3.up, f); Vehicle Car(int c, Vector3 p, float yaw, int team, string n) { var x = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[team == 0 ? 0 : 8], p + Vector3.up * .1f, Quaternion.LookRotation(f) * Quaternion.Euler(0, yaw, 0), n, team == 0, new Mods(), 300, team, team == 0 ? -1 : PackModel.Kit[c]); g.vehicles.Add(x); return x; }
                    g.player = Car(0, st, 0, 0, "YOU"); if (s.Length > 3 && s[3] == "6") { Coop.Leave(); for (int i = 0; i < 4; i++) Coop.Join(null, i == 0); g.run.coop = 4; g.vehicles.Remove(g.player); Object.DestroyImmediate(g.player.gameObject); g.player = Vehicle.Spawn(Coop.VanDef, new Color(.08f, .1f, .16f), st + Vector3.up * .6f, Quaternion.LookRotation(f), "SWAT VAN", true, new Mods(), 640, 0, PackModel.Kit[5]); g.vehicles.Add(g.player); SwatVan.Fit(g.player); Coop.Players[1].cross = new Vector2(-330, -40); Coop.Players[2].cross = new Vector2(360, 70); Coop.Players[3].seat = Seat.Roof; Coop.Players[3].cross = new Vector2(40, 150); Coop.Players[1].heat = .55f; } g.player.Give(0, 2); g.player.Give(2, 1); g.player.health = 204; var e = Car(1, st + f * 22 + side * 5, 150, 1, "Podder"); e.health = 160; Car(2, st + f * 34 - side * 9, 200, 1, "Cannoneer"); g.player.target = e; g.enc = Encounter.Create(g, NodeType.Elite); var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; cc.target = g.player; cam.fieldOfView = 64; cam.transform.position = st - f * 8.5f + Vector3.up * 4.2f; cam.transform.LookAt(st + f * 5 + Vector3.up * 1.8f);
                    HUD.I = null; HUD.Create(); typeof(HUD).GetField("manned", F).SetValue(HUD.I, 9); cv = HUD.I.canvas; HUD.Show(true); cam.aspect = 16f / 9; Canvas.ForceUpdateCanvases(); HUD.I.Bind(g.player); HUD.Feed("YOU", "Siege cannon", "Scrapper", true, false); if (!slow) { HUD.Toast("WEAPONS CHARGED", Kit.Gold); g.player.mods.mirror = 1; g.player.BlowTire(0, null, true); Mirror.I = null; var mi = Mirror.Create(); Car(0, st - f * 14 + side * 1.5f, 0, 1, "Behind"); mi.Track(g.player); HUD.I.Bind(g.player); } else { SlowMo.I = null; SlowMo.Create(); typeof(SlowMo).GetField("amount", F).SetValue(SlowMo.I, 1f); SlowMo.I.GetComponent<Volume>().weight = 1; if (!dodge) HUD.Moment("CLEAN KILL", "LONG SHOT  71 M", Kit.Amber); else
                    {   // page dodge,<file>,<biome>,<metres the rival has gone past>,<1 = roof-gun view>
                        e.transform.SetPositionAndRotation(st + side * 3.8f - f * float.Parse(s[3]) + Vector3.up * .1f, Quaternion.LookRotation(-f)); Physics.SyncTransforms(); g.player.manned = s.Length > 4 && s[4] == "1"; g.player.aimYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; SlowMo.I.focus = e; SlowMo.I.dodge = true; typeof(SlowMo).GetField("length", F).SetValue(SlowMo.I, 2f); typeof(SlowMo).GetField("left", F).SetValue(SlowMo.I, 1.4f); HUD.Moment("CLOSE CALL", "+25 TURBO", Kit.Blue); cam.aspect = 16f / 9; cc.Snap();
                        Vector3 pa = cam.WorldToViewportPoint(g.player.Center), pb = cam.WorldToViewportPoint(e.Center); Debug.Log("dodge shot: you " + pa.ToString("0.00") + ", rival " + pb.ToString("0.00") + ", fov " + cam.fieldOfView + ", speed " + GameTuning.I.dodgeSlow + ", seconds " + GameTuning.I.dodgeTime);
                    } }
                }
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.planeDistance = 1;
                // the interface is drawn after the color grade, as it is in the game
                var uc = new GameObject("UiCam").AddComponent<Camera>(); uc.transform.SetParent(cam.transform, false); uc.cullingMask = 1 << 5; uc.nearClipPlane = .1f; uc.farClipPlane = 5; uc.fieldOfView = cam.fieldOfView; uc.clearFlags = CameraClearFlags.SolidColor; uc.targetTexture = rt; uc.enabled = false; uc.GetUniversalAdditionalCameraData().renderPostProcessing = false; cam.cullingMask &= ~(1 << 5); cv.worldCamera = uc; Canvas.ForceUpdateCanvases();
                if (hud) { typeof(HUD).GetField("boot", F).SetValue(HUD.I, 0f); if (s.Length > 3 && s[0] == "hud") { HUD.I.Bind(g.player); typeof(HUD).GetField("boot", F).SetValue(HUD.I, 0f); typeof(HUD).GetField("lastGun", F).SetValue(HUD.I, 0); g.AddScrap(12); HUD.DamageDealt(g.player.target, 46, g.player.target.Center, true); HUD.Kill(g.player.target); HUD.Kill(g.player.target); HUD.Hurt(9, g.player.Center + Vector3.right * 9); g.player.car.turbo = 70; typeof(HUD).GetField("neon", F).SetValue(HUD.I, 1f); HUD.Feed("YOU", "Siege cannon", "Scrapper", true, false); } } if (hud) for (int i = 0; i < 12; i++) { if (slow) typeof(HUD).GetField("momentT", F).SetValue(HUD.I, 1.2f + Time.unscaledDeltaTime); typeof(HUD).GetMethod("LateUpdate", F).Invoke(HUD.I, null); } if (hud && s.Length > 3 && s[0] == "hud")
                {   // page hud,<file>,<biome>,1 = on turbo, a wreck and a hit; 2 = nearly dead and just hit, 3 = X-ray Scope, 4 = X-ray Scope with a lock, hurt, 5 = plain gun aim (no scope), 7 = Targeting Scope with a lock
                    void Set(string n, object v) { typeof(HUD).GetField(n, F).SetValue(HUD.I, v); } float dt = Time.unscaledDeltaTime; Set("hitT", .24f + dt); if (s[3][0] > '2')
                    {
                        var e = g.player.target; g.player.manned = true; g.player.mods.xray = s[3] == "3" || s[3] == "4" ? 1 : 0; g.player.mods.scope = s[3] == "7" ? 1 : 0; var to = e.Center - g.player.Eye; g.player.aimYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + (s[3] == "3" ? -6 : 0); g.player.aimPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; var aim = g.player.AimRotation * Vector3.forward; g.player.aimHit = Vehicle.Trace(g.player.Eye, aim, 210, 0, g.player, out var th) ? th.point : g.player.Eye + aim * 210; if (s[3] == "4") { g.player.lockOn = e; g.player.health = 80; } if (s[3] == "7") g.player.lockOn = e; Set("hitT", 0f); Set("wreckT", 0f);
                        ChaseCamera.I.Snap(); Sight.I = null; Sight.Create(); var tick = typeof(Sight).GetMethod("LateUpdate", F); tick.Invoke(Sight.I, null); typeof(HUD).GetMethod("LateUpdate", F).Invoke(HUD.I, null); Set("cut", 0f); Set("hurtA", 0f); Set("gaugeHit", 0f); foreach (var q in (System.Collections.IEnumerable)typeof(HUD).GetField("nums", F).GetValue(HUD.I)) q.GetType().GetField("life").SetValue(q, .001f);
                    }
                    else if (s[3] == "2") { g.player.health = 62; HUD.Hurt(20, g.player.Center + Vector3.right * 9); Set("gaugeHit", .5f + dt * 3.5f); } else { HUD.DamageDealt(g.player.target, 46, g.player.target.Center, true); Set("hitT", .24f + dt); Set("wreckT", 1.3f + dt); Set("neon", 1f); typeof(CarController).GetProperty("Boosting").SetValue(g.player.car, true); g.player.car.Body.linearVelocity = g.player.transform.forward * 48; Set("shown", 108f); }
                    typeof(HUD).GetMethod("LateUpdate", F).Invoke(HUD.I, null); var sv = g.player.GetComponent<SwatVan>(); if (sv) typeof(SwatVan).GetMethod("Update", F).Invoke(sv, null);
                }
                foreach (var tr in cv.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5; Canvas.ForceUpdateCanvases(); if (Mirror.I) { Mirror.I.Track(g.player); Mirror.I.cam.Render(); Mirror.I.cam.Render(); Debug.Log("mirror at " + Mirror.I.transform.position + " looking " + Mirror.I.transform.forward + ", car behind at " + g.vehicles[g.vehicles.Count - 1].transform.position); } void Lit() { if (Sight.I) typeof(Sight).GetMethod("LateUpdate", F).Invoke(Sight.I, null); } Lit(); cam.Render(); Lit(); cam.Render();
                var old = RenderTexture.active; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); byte[] Grab() { RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); RenderTexture.active = old; return t.GetRawTextureData(); }
                var world = Grab(); uc.backgroundColor = Color.black; uc.Render(); uc.Render(); var dark = Grab(); uc.backgroundColor = Color.white; uc.Render(); var lit = Grab(); var lin = new float[256]; for (int i = 0; i < 256; i++) lin[i] = Mathf.GammaToLinearSpace(i / 255f); for (int i = 0; i < world.Length; i++) world[i] = (byte)(Mathf.LinearToGammaSpace(Mathf.Clamp01(lin[dark[i]] + lin[world[i]] * Mathf.Max(0, lin[lit[i]] - lin[dark[i]]))) * 255 + .5f); t.LoadRawTextureData(world); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; File.WriteAllBytes("DevBridge/" + s[1], t.EncodeToJPG(88)); Object.DestroyImmediate(t); rt.Release(); return s[0] + (slow ? ", dt " + Time.unscaledDeltaTime : "");
            }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); foreach (var m in Object.FindObjectsByType<Menu>(FindObjectsSortMode.None)) Object.DestroyImmediate(m.gameObject); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); Menu.I = null; HUD.I = null; GameManager.I = null; ChaseCamera.I = null; SlowMo.I = null; Sight.I = null; Sight.On = Sight.XRay = false; Coop.Leave(); Mirror.I = null; WreckingBall.I = null; }
        }
    }
}
