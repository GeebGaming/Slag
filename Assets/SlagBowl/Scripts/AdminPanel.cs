#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlagBowl
{
    /// <summary>
    /// Developer admin panel: F1 (or Select + Start on a gamepad) during play. Hand out guns and upgrades, spawn rivals,
    /// jump to any kind of fight or arena, and change time. Only compiled in the Editor and in Development builds.
    /// </summary>
    public class AdminPanel : MonoBehaviour
    {
        static AdminPanel I;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I) return; var go = new GameObject("Admin panel"); DontDestroyOnLoad(go); I = go.AddComponent<AdminPanel>(); }

        bool open, pauseWhileOpen = true, infAmmo, infTurbo, freezeAI, showFps; float savedScale = 1, timeScale = 1, fps, fpsT; int fpsN;
        int tab; static readonly string[] Tabs = { "WEAPONS", "UPGRADES", "PLAYER", "SPAWN", "LEVEL", "RUN", "DEBUG" };
        Vector2 scroll; string search = "", seedText = "", status = ""; float spawnDist = 30, armorSet = 100; int mapPick, stylePick = 4, rigPick = -1, actPick, rowPick = 2, elitePick;
        GUIStyle box, head, btn, on, label, small, field; Texture2D ink, cyan, dark;
        static readonly Color Cyan = new Color(.37f, .88f, 1), Ink = new Color(.025f, .05f, .09f, .94f);

        GameManager G { get { return GameManager.I; } }
        Vehicle Me { get { return G ? G.player : null; } }
        bool InFight { get { return G && G.player && (G.phase == GameManager.Phase.Fight || G.phase == GameManager.Phase.Intro); } }

        void Update()
        {
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool toggle = kb != null && kb[Key.F1].wasPressedThisFrame || pad != null && (pad.selectButton.isPressed && pad.startButton.wasPressedThisFrame || pad.startButton.isPressed && pad.selectButton.wasPressedThisFrame);
            if (toggle) Toggle();
            Cheats.PanelOpen = open;
            if (open && pauseWhileOpen && Time.timeScale != 0) { savedScale = Time.timeScale; Time.timeScale = 0; }
            fpsN++; fpsT += Time.unscaledDeltaTime; if (fpsT >= .5f) { fps = fpsN / fpsT; fpsN = 0; fpsT = 0; }
            var p = Me; if (!p || !p.Alive) return;
            if (infAmmo) for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0) p.charge[i] = p.MaxCharge(i);
            if (infTurbo) p.car.turbo = 100;
            if (freezeAI && G) foreach (var v in G.vehicles) { if (!v || v.isPlayer) continue; var ai = v.GetComponent<AIDriver>(); if (ai) ai.enabled = false; var h = v.GetComponent<Heli>(); if (h) h.enabled = false; v.car.cmd = default; v.fireMg = false; }
        }

        void Toggle()
        {
            open = !open; Cheats.PanelOpen = open;
            if (open) { savedScale = Time.timeScale; if (pauseWhileOpen) Time.timeScale = 0; }
            else if (pauseWhileOpen && Time.timeScale == 0) Time.timeScale = savedScale <= 0 ? 1 : savedScale;
        }
        void Resume() { if (Time.timeScale == 0) Time.timeScale = savedScale <= 0 ? 1 : savedScale; }

        void Styles()
        {
            if (box != null) return;
            Texture2D T(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); t.hideFlags = HideFlags.DontSave; return t; }
            ink = T(Ink); cyan = T(new Color(.37f, .88f, 1, .9f)); dark = T(new Color(.11f, .17f, .26f, 1));
            box = new GUIStyle { normal = { background = ink }, padding = new RectOffset(14, 14, 12, 12) };
            head = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Cyan } };
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(.96f, .95f, .9f) }, wordWrap = true };
            small = new GUIStyle(label) { fontSize = 12, normal = { textColor = new Color(.69f, .75f, .82f) } };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { background = dark, textColor = new Color(.96f, .95f, .9f) }, hover = { background = T(new Color(.18f, .27f, .4f)), textColor = Color.white }, active = { background = cyan, textColor = Color.black }, padding = new RectOffset(8, 8, 6, 6) };
            on = new GUIStyle(btn) { normal = { background = cyan, textColor = Color.black }, hover = { background = cyan, textColor = Color.black } };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 15 };
        }

        void OnGUI()
        {
            if (showFps) GUI.Label(new Rect(10, 6, 200, 24), "FPS " + Mathf.RoundToInt(fps), new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = Cyan } });
            if (!open) return; Styles();
            float s = Mathf.Clamp(Screen.height / 1080f, .8f, 2f); var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = 620, h = Screen.height / s - 40; GUILayout.BeginArea(new Rect(20, 20, w, h), box);
            GUILayout.BeginHorizontal(); GUILayout.Label("ADMIN PANEL", head); GUILayout.FlexibleSpace(); GUILayout.Label("F1 to close", small); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); bool p2 = GUILayout.Toggle(pauseWhileOpen, " Pause while open", GUILayout.Width(170)); if (p2 != pauseWhileOpen) { pauseWhileOpen = p2; if (!p2) Resume(); else { savedScale = Time.timeScale; Time.timeScale = 0; } }
            GUILayout.Label(G ? "Phase: " + G.phase + (G.run != null ? "   Act " + (G.run.act + 1) + "  Stop " + (G.run.row + 1) + "   Scrap " + G.run.scrap : "   (no run)") : "no game", small); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); for (int i = 0; i < Tabs.Length; i++) if (GUILayout.Button(Tabs[i], tab == i ? on : btn)) { tab = i; scroll = Vector2.zero; } GUILayout.EndHorizontal();
            if (status != "") GUILayout.Label(status, small);
            scroll = GUILayout.BeginScrollView(scroll);
            try { switch (tab) { case 0: Weapons(); break; case 1: Upgrades(); break; case 2: PlayerTab(); break; case 3: Spawn(); break; case 4: Level(); break; case 5: RunTab(); break; default: DebugTab(); break; } }
            catch (System.Exception x) { status = "Error: " + x.Message; Debug.LogException(x); }
            GUILayout.EndScrollView(); GUILayout.EndArea(); GUI.matrix = m;
        }

        bool B(string t, params GUILayoutOption[] o) { return GUILayout.Button(t, btn, o); }
        void Section(string t) { GUILayout.Space(8); GUILayout.Label(t, head); }
        bool NeedFight() { if (InFight) return true; GUILayout.Label("Start a fight first (LEVEL or RUN tab).", label); return false; }

        // ---------------------------------------------------------------- weapons
        void Weapons()
        {
            Section("WEAPONS"); if (!NeedFight()) return; var p = Me; var T = GameTuning.I;
            GUILayout.BeginHorizontal(); infAmmo = GUILayout.Toggle(infAmmo, " Infinite ammo"); if (B("Refill all charges")) { for (int i = 0; i < GameTuning.Guns; i++) if (p.level[i] > 0) p.charge[i] = p.MaxCharge(i); status = "Charges refilled"; } GUILayout.EndHorizontal();
            for (int i = 0; i < GameTuning.Guns; i++)
            {
                var wd = T.weapons[i]; GUILayout.BeginHorizontal();
                GUILayout.Label((p.current == i ? "> " : "") + wd.name + (p.level[i] > 0 ? "  (lv " + p.level[i] + ", " + p.Charges(i) + "/" + p.MaxCharge(i) + ")" : ""), label, GUILayout.Width(300));
                for (int lv = 1; lv <= 3; lv++) if (GUILayout.Button("Lv " + lv, p.level[i] == lv ? on : btn, GUILayout.Width(56))) { Give(i, lv); }
                if (p.level[i] > 0 && B("Equip", GUILayout.Width(70))) { p.Select(i); status = wd.name + " in hand"; }
                GUILayout.EndHorizontal(); GUILayout.Label(wd.blurb, small);
            }
        }
        void Give(int w, int lv)
        {
            var p = Me; p.Give(w, lv); p.charge[w] = p.MaxCharge(w); p.Select(w); if (G.run != null) G.run.weapons[w] = lv; status = GameTuning.I.weapons[w].name + " level " + lv + " given and equipped";
        }

        // ---------------------------------------------------------------- upgrades
        void Upgrades()
        {
            Section("UPGRADES"); if (G == null || G.run == null) { GUILayout.Label("Start a run first (RUN tab).", label); return; }
            var run = G.run; GUILayout.BeginHorizontal(); GUILayout.Label("Search", label, GUILayout.Width(60)); search = GUILayout.TextField(search, field, GUILayout.Width(220));
            if (B("Random rare")) { var l = Upgrade.All.Where(u => u.rarity == Rarity.Rare && Count(u) < u.max).ToList(); if (l.Count > 0) Add(l[Random.Range(0, l.Count)], 1); }
            if (B("Clear all")) { run.ups.Clear(); Apply(); status = "All upgrades removed"; } GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); if (B("Refill Predator")) { if (Me) { Me.predators = Me.mods.predator > 0 ? 1 : 0; status = Me.predators > 0 ? "Predator ready (G)" : "Take the Predator Missile upgrade first"; } } if (B("Refill mines")) { if (Me) { Me.mines = GameTuning.I.mineStart + Me.mods.mines; status = "Mines: " + Me.mines; } } GUILayout.EndHorizontal();
            foreach (var r in new[] { Rarity.Common, Rarity.Rare, Rarity.Epic })
            {
                GUILayout.Label(r.ToString().ToUpper(), head);
                foreach (var u in Upgrade.All)
                {
                    if (u.rarity != r) continue; if (search != "" && u.name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0 && u.text.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    int n = Count(u); GUILayout.BeginHorizontal(); GUILayout.Label(u.name + "  " + n + "/" + u.max, n > 0 ? head : label, GUILayout.Width(330));
                    GUI.enabled = n > 0; if (B("-", GUILayout.Width(40))) Add(u, -1); GUI.enabled = n < u.max; if (B("+", GUILayout.Width(40))) Add(u, 1); GUI.enabled = true;
                    GUILayout.EndHorizontal(); GUILayout.Label(u.text, small);
                }
            }
        }
        int Count(Upgrade u) { return G.run.ups.Count(x => x == u.id); }
        void Add(Upgrade u, int d) { if (d > 0) G.run.ups.Add(u.id); else G.run.ups.Remove(u.id); Apply(); status = (d > 0 ? "Added " : "Removed ") + u.name + " (" + Count(u) + "/" + u.max + ")"; }
        /// <summary>Rebuilds the player's upgrade stats right now, and redoes the ones that are built when the car spawns.</summary>
        void Apply()
        {
            var p = Me; if (!p) return; var m = G.run.Build(); int oldFlail = p.mods.flail, oldDrones = p.mods.drones; p.mods = m;
            if (m.flail != oldFlail) { foreach (var f in FindObjectsByType<Flail>(FindObjectsSortMode.None)) if (f.owner == p) Destroy(f.gameObject); if (m.flail > 0) Flail.Create(p); }
            for (int i = oldDrones; i < m.drones; i++) Drone.Create(p, i);
            p.predators = m.predator > 0 ? 1 : 0; p.mines = Mathf.Max(p.mines, GameTuning.I.mineStart + m.mines); p.barrier = Mathf.Max(p.barrier, m.barrier);
            float max = G.run.MaxHealth; if (max > 0) { float k = p.health / Mathf.Max(1, p.maxHealth); p.maxHealth = max; p.health = Mathf.Max(1, max * k); }
        }

        // ---------------------------------------------------------------- player
        void PlayerTab()
        {
            Section("PLAYER"); if (!NeedFight()) return; var p = Me;
            GUILayout.BeginHorizontal(); Cheats.God = GUILayout.Toggle(Cheats.God, " God mode (no damage)"); infTurbo = GUILayout.Toggle(infTurbo, " Infinite turbo"); GUILayout.EndHorizontal();
            GUILayout.Label("Armor " + Mathf.RoundToInt(p.health) + " / " + Mathf.RoundToInt(p.maxHealth), label);
            GUILayout.BeginHorizontal(); armorSet = GUILayout.HorizontalSlider(armorSet, 1, p.maxHealth, GUILayout.Width(300)); if (B("Set " + Mathf.RoundToInt(armorSet))) p.health = armorSet; if (B("Full repair")) { p.Heal(p.maxHealth); status = "Repaired"; } GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); if (B("+100 scrap")) G.AddScrap(100); if (B("+1000 scrap")) G.AddScrap(1000); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (B("Flip upright")) { var f = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up); if (f.sqrMagnitude < .01f) f = Vector3.forward; p.car.Teleport(p.transform.position + Vector3.up * 1.5f, Quaternion.LookRotation(f)); status = "Upright"; }
            if (B("Teleport onto a deck")) { var a = G.arena; if (a && a.decks.Count > 0) { var d = a.decks[Random.Range(0, a.decks.Count)]; p.car.Teleport(new Vector3(d.c.x, d.h + 1.5f, d.c.y), p.transform.rotation); status = "On a deck " + d.h.ToString("0.0") + " m up"; } else status = "This arena has no decks (terrain style Tiers makes them)"; }
            if (B("Teleport to start")) p.car.Teleport(G.arena.nav.Nearest(G.arena.playerStart) + Vector3.up * 1.5f, Quaternion.identity);
            GUILayout.EndHorizontal();
        }

        // ---------------------------------------------------------------- spawn
        void Spawn()
        {
            Section("SPAWN"); if (!NeedFight()) return; var enc = G.enc;
            GUILayout.BeginHorizontal(); GUILayout.Label("Distance in front: " + Mathf.RoundToInt(spawnDist) + " m", label, GUILayout.Width(220)); spawnDist = GUILayout.HorizontalSlider(spawnDist, 10, 80, GUILayout.Width(250)); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Kind", label, GUILayout.Width(60)); elitePick = GUILayout.Toolbar(elitePick, new[] { "Normal", "Elite" }, btn, GUILayout.Width(240)); GUILayout.EndHorizontal();
            int c = 0; GUILayout.BeginHorizontal();
            foreach (var k in EnemyKind.All) { if (B(k.name, GUILayout.Width(185))) { Encounter.SpawnAt = Ahead(); enc.StartCoroutine(enc.Drop(k, elitePick == 1)); Resume(); status = "Dropping " + (elitePick == 1 ? "an elite " : "a ") + k.name; } if (++c % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (B("Mech boss (final)")) { Encounter.ForceMech = true; Encounter.SpawnAt = Ahead(); typeof(Encounter).GetMethod("SpawnBoss", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(enc, null); Encounter.SpawnAt = null; status = "Mech spawned"; }
            if (B("Boss of this act")) { Encounter.SpawnAt = Ahead(); typeof(Encounter).GetMethod("SpawnBoss", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(enc, null); Encounter.SpawnAt = null; status = "Boss spawned"; }
            if (B("Kill all enemies")) { int n = 0; foreach (var v in G.vehicles.ToArray()) if (v && !v.isPlayer && v.Alive) { v.Damage(1e6f, Me, v.Center, "Admin"); n++; } status = n + " wrecked"; }
            GUILayout.EndHorizontal();
            bool fz = GUILayout.Toggle(freezeAI, " Freeze AI (rivals stop driving and shooting)"); if (fz != freezeAI) { freezeAI = fz; if (!fz) foreach (var v in G.vehicles) if (v) { var ai = v.GetComponent<AIDriver>(); if (ai) ai.enabled = true; var h = v.GetComponent<Heli>(); if (h) h.enabled = true; } }
            Section("PROPS"); GUILayout.BeginHorizontal();
            if (B("Crate pile")) Pile(false); if (B("Barrel pile")) Pile(true); GUILayout.EndHorizontal();
        }
        Vector3 Ahead() { var p = Me; var f = Vector3.ProjectOnPlane(p.transform.forward, Vector3.up).normalized; return G.arena.nav.Nearest(p.transform.position + f * spawnDist); }
        void Pile(bool barrels)
        {
            var a = G.arena; var at = Ahead(); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(Arena).GetField("looseCount", F).SetValue(a, 0); // the panel's piles don't count against the arena's cap
            if (barrels) typeof(Arena).GetMethod("Barrels", F).Invoke(a, new object[] { at.x, at.z, 6, at.y });
            else { var crate = typeof(Arena).GetMethod("Crate", F); for (int i = 0; i < 9; i++) crate.Invoke(a, new object[] { at.x + (i % 3 - 1) * 1.8f, at.z + (i / 3 % 2) * 1.8f, at.y + (i / 6) * 1.7f, 1.7f }); }
            status = (barrels ? "6 barrels" : "9 crates") + " dropped " + Mathf.RoundToInt(spawnDist) + " m ahead";
        }

        // ---------------------------------------------------------------- level
        static readonly string[] Styles_ = { "Flat", "Gentle", "Flat mid", "Wild", "Tiers" };
        void Level()
        {
            Section("NEW ARENA"); GUILayout.Label("Starts a fresh fight with these settings (a run starts if none is going).", small);
            GUILayout.BeginHorizontal(); GUILayout.Label("Map", label, GUILayout.Width(90)); int mp = GUILayout.Toolbar(mapPick, Arena.Names.Take(3).ToArray(), btn); if (mp != mapPick) { mapPick = mp; rigPick = -1; } GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Terrain", label, GUILayout.Width(90)); stylePick = GUILayout.Toolbar(stylePick, Styles_, btn); GUILayout.EndHorizontal();
            var rigs = LightRig.All[mapPick]; var names = new List<string> { "Random" }; names.AddRange(rigs.Select(r => r.name));
            GUILayout.BeginHorizontal(); GUILayout.Label("Time of day", label, GUILayout.Width(90)); rigPick = GUILayout.SelectionGrid(rigPick + 1, names.ToArray(), 3, btn) - 1; GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Seed", label, GUILayout.Width(90)); seedText = GUILayout.TextField(seedText, field, GUILayout.Width(140)); GUILayout.Label("(blank = random)", small); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); if (B("Fight here")) Arena_(NodeType.Fight); if (B("Elite fight")) Arena_(NodeType.Elite); if (B("Boss fight")) Arena_(NodeType.Boss); if (B("Target Range")) Arena_(NodeType.Range); if (B("Convoy")) Arena_(NodeType.Convoy); GUILayout.EndHorizontal();
            if (G && G.arena) { GUILayout.Label("Now: " + G.arena.name + "   lights: " + (G.arena.rig != null ? G.arena.rig.name : "?") + "   decks: " + G.arena.decks.Count, small); if (B("Regenerate (same settings, new seed)")) { seedText = ""; Arena_(G.node != null ? G.node.type : NodeType.Fight); } }
        }
        void Arena_(NodeType type)
        {
            int seed = int.TryParse(seedText, out var sd) ? sd : Random.Range(1, 1 << 20);
            Cheats.Biome = mapPick; Cheats.Seed = seed; Cheats.Style = stylePick; Cheats.Rig = rigPick;
            try { Go(type, mapPick, -1); } finally { Cheats.Biome = Cheats.Seed = Cheats.Style = Cheats.Rig = -1; }
            status = "Seed " + seed + ": " + Arena.Names[mapPick] + ", " + Styles_[stylePick] + " terrain";
        }
        /// <summary>Starts a run if needed, then enters a node of the given type.</summary>
        void Go(NodeType type, int act, int row)
        {
            if (G.run == null || G.match) { G.NewRun(Random.Range(1, 99999999), false); }
            if (act >= 0) G.run.act = Mathf.Clamp(act, 0, 2); int r = row >= 0 ? row : Mathf.Clamp(G.run.row + 1, 0, RunState.Rows - 1); G.run.row = r - 1; G.run.finale = false;
            if (G.map == null) G.map = G.run.Map(); Time.timeScale = 1; savedScale = 1; open = false; Cheats.PanelOpen = false;
            if (type == NodeType.Event || type == NodeType.Shop || type == NodeType.Repair || type == NodeType.Crate || type == NodeType.Market) Leave(); // menu stops: clear the fight away first
            G.Enter(new MapNode { row = r, col = 2, type = type });
        }

        // ---------------------------------------------------------------- run
        void RunTab()
        {
            Section("RUN"); GUILayout.Label(G.run == null ? "No run going: any button below starts one with the car picked in the garage." : "Act " + (G.run.act + 1) + ", stop " + (G.run.row + 1) + ", " + G.run.ups.Count + " upgrades", small);
            GUILayout.BeginHorizontal(); GUILayout.Label("Act", label, GUILayout.Width(60)); actPick = GUILayout.Toolbar(actPick, new[] { "1", "2", "3" }, btn, GUILayout.Width(200)); GUILayout.Label("Stop", label, GUILayout.Width(50)); rowPick = Mathf.RoundToInt(GUILayout.HorizontalSlider(rowPick, 0, RunState.Rows - 1, GUILayout.Width(150))); GUILayout.Label((rowPick + 1).ToString(), label); GUILayout.EndHorizontal();
            int c = 0; GUILayout.BeginHorizontal();
            foreach (NodeType t in System.Enum.GetValues(typeof(NodeType))) { if (B(t.ToString(), GUILayout.Width(140))) { Go(t, actPick, rowPick); status = "Entered " + t; } if (++c % 4 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (B("Reward screen (pick one)")) { if (G.run == null) G.NewRun(Random.Range(1, 99999999), false); Leave(); G.phase = GameManager.Phase.Choice; Menu.I.Reward("ADMIN REWARD", "Pick one.", .5f); }
            if (B("Back to the map")) { if (G.run != null) { Leave(); if (G.map == null) G.map = G.run.Map(); G.OpenMap(); } }
            GUILayout.EndHorizontal();
            if (B("FINAL BOSS (cutscene, then the mech)")) { if (G.run == null || G.match) G.NewRun(Random.Range(1, 99999999), false); Leave(); G.Finale(); status = "Final boss"; }
            if (B("New run (random seed)")) { G.NewRun(Random.Range(1, 99999999), false); Leave(); G.map = G.run.Map(); G.OpenMap(); status = "New run"; }
        }
        /// <summary>Tears down the current fight so a menu screen can take over.</summary>
        void Leave()
        {
            open = false; Cheats.PanelOpen = false; Time.timeScale = 1; savedScale = 1;
            if (Predator.Live) Destroy(Predator.Live.gameObject); G.StopAllCoroutines();
            typeof(GameManager).GetMethod("Clear", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(G, null); HUD.Show(false);
        }

        // ---------------------------------------------------------------- debug
        void DebugTab()
        {
            Section("DEBUG"); showFps = GUILayout.Toggle(showFps, " Show FPS (top left)");
            GUILayout.Label("Time scale " + timeScale.ToString("0.00") + "x" + (pauseWhileOpen ? "  (takes effect when the panel closes)" : ""), label);
            GUILayout.BeginHorizontal(); float ts = GUILayout.HorizontalSlider(timeScale, .05f, 3, GUILayout.Width(300)); foreach (var v in new[] { .25f, .5f, 1f, 2f }) if (B(v + "x", GUILayout.Width(56))) ts = v; GUILayout.EndHorizontal();
            if (!Mathf.Approximately(ts, timeScale)) { timeScale = ts; savedScale = ts; if (!pauseWhileOpen) Time.timeScale = ts; }
            GUILayout.Label("Keys: F1 panel · G Predator missile · F mine · C jump (twice to flip) · Space drift", small);
        }

        void OnDisable() { Cheats.PanelOpen = false; }
    }
}
#endif
