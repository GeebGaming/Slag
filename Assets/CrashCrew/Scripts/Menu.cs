using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CrashCrew
{
    public partial class Menu : MonoBehaviour
    {
        public static Menu I; public Canvas canvas; RectTransform page; Button first; Action back; GameObject lastSel;

        public static void Create()
        {
            if (I != null) return; I = new GameObject("Menu").AddComponent<Menu>(); I.canvas = Kit.MakeCanvas("MenuCanvas", 10, I.transform);
            if (EventSystem.current == null) { var e = new GameObject("EventSystem"); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); }
        }
        GameManager G { get { return GameManager.I; } }

        /// <summary>True on pages that show the car on its turntable; every other menu page has the live derby behind it.</summary>
        [NonSerialized] public bool showroom;
        RectTransform New(Action onBack, float dim = 0)
        {
            showroom = garage = flames = false; Loot.Try = null; relayout = null; if (page) Destroy(page.gameObject); canvas.gameObject.SetActive(true); page = Kit.Fill(canvas.transform, "Page"); first = null; back = onBack; lastSel = null;
            if (dim > 0) { var i = Kit.Fill(page, "Dim").gameObject.AddComponent<Image>(); i.color = new Color(.025f, .051f, .09f, Mathf.Min(.95f, dim + .12f)); } return page;
        }
        void Focus(Button b) { first = b; if (EventSystem.current) { EventSystem.current.SetSelectedGameObject(null); EventSystem.current.SetSelectedGameObject(b.gameObject); } }
        public void Hide() { showroom = garage = flames = false; Loot.Try = null; relayout = null; if (page) Destroy(page.gameObject); page = null; canvas.gameObject.SetActive(false); back = null; if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null); }

        void Update()
        {
            if (page == null) return; var es = EventSystem.current; if (es.currentSelectedGameObject != null) lastSel = es.currentSelectedGameObject; else if (GameInput.GamepadActive || lastSel == null) es.SetSelectedGameObject(lastSel != null ? lastSel : first ? first.gameObject : null);
            if (joinPage != null && joinPage == page) JoinTick(); else joinPage = null; if (garage && !G.paused) GarageKeys(); Relayout();
            if (back != null && GameInput.BackDown && !(G.paused)) { var b = back; AudioMan.UI("ui_move"); b(); }
        }

        /// <summary>Deadlock's title block: orange bar, heading, then a rule across the page.</summary>
        void Header(string s, string sub = null)
        {
            Kit.Img(page, null, Kit.Amber, Kit.TL, new Vector2(84, -74), new Vector2(12, sub != null ? 136 : 100)); Kit.Txt(page, s, 84, Kit.Paper, Kit.TL, new Vector2(112, -66), new Vector2(1300, 104), TextAnchor.MiddleLeft, true, true); if (sub != null) Kit.Txt(page, sub, 32, Kit.Dim, Kit.TL, new Vector2(114, -172), new Vector2(1400, 40), TextAnchor.MiddleLeft, false, true);
        }
        void ChromeBadge() { var b = Kit.Img(page, "Tex/ui_panel", Kit.Ink, Kit.TR, new Vector2(-60, -50), new Vector2(290, 64)); Kit.Txt(b.transform, "CHROME  <color=#FF6630>" + GameManager.Chrome + "</color>", 32, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(230, 50), TextAnchor.MiddleCenter, true); }

        // couch co-op: everyone presses A (or Enter) to take a seat, then P1 starts the run
        object joinPage; readonly Text[] seatT = new Text[4]; readonly Image[] seatBar = new Image[4];
        void CoopJoin()
        {
            New(Main); Coop.Leave(); Header("CO-OP RUN", "Up to four players share one SWAT van. Press A on a controller, or Enter on the keyboard, to join."); joinPage = page;
            for (int i = 0; i < 4; i++)
            {
                var card = Kit.Img(page, "Tex/ui_panel", Kit.Ink, Kit.TL, new Vector2(110 + i * 430, -260), new Vector2(400, 260)); seatBar[i] = Kit.Img(card.transform, null, Kit.Dim, Kit.TC, Vector2.zero, new Vector2(400, 10));
                Kit.Txt(card.transform, "P" + (i + 1) + "   " + Coop.SeatName[i], 36, Kit.Paper, Kit.TL, new Vector2(24, -30), new Vector2(360, 50), TextAnchor.MiddleLeft, true); seatT[i] = Kit.Txt(card.transform, "", 28, Kit.Dim, Kit.TL, new Vector2(24, -100), new Vector2(360, 140), TextAnchor.UpperLeft);
            }
            Kit.Txt(page, "Gunners move their crosshair with the right stick (or the mouse) and fire with the right trigger (or left click). Anyone on a side gun can press Y (Tab) to jump on the roof gun when it is free, and press it again to go back. When nobody holds the roof gun, the driver fires it on auto-aim.", 28, Kit.Dim, Kit.TL, new Vector2(114, -560), new Vector2(1680, 120), TextAnchor.UpperLeft);
            Kit.Txt(page, "P1: press START, or Enter, to roll out.     B / Esc: back", 32, Kit.Paper, Kit.TL, new Vector2(114, -700), new Vector2(1400, 44), TextAnchor.MiddleLeft, true); Seats();
        }
        void Seats()
        {
            for (int i = 0; i < 4; i++) { bool in_ = i < Coop.Players.Count; var p = in_ ? Coop.Players[i] : null; seatBar[i].color = in_ ? Coop.Colors[i] : new Color(1, 1, 1, .15f); seatT[i].text = !in_ ? (i == Coop.Players.Count ? "Press A or Enter to join" : "Empty") : (p.keys ? "Keyboard and mouse" : "Controller " + (System.Array.IndexOf(Gamepad.all.ToArray(), p.pad) + 1)) + (i == 0 ? "\nDrives, and fires the roof gun\nwhen nobody has it" : i == 3 ? "\nStarts on the roof gun" : "\nSide gun, Y for the roof"); seatT[i].color = in_ ? Kit.Paper : Kit.Dim; }
        }
        void JoinTick()
        {
            var kb = Keyboard.current; bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            foreach (var g in Gamepad.all) if (!Coop.Joined(g) && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame)) { if (Coop.Join(g, false) != null) { AudioMan.UI("ui_ok"); Seats(); } return; }
            if (enter && !Coop.KeysJoined) { if (Coop.Join(null, true) != null) { AudioMan.UI("ui_ok"); Seats(); } return; }
            var p1 = Coop.Driver; if (p1 == null) return; if (p1.pad != null ? p1.pad.startButton.wasPressedThisFrame : enter) { joinPage = null; AudioMan.UI("go"); G.NewCoopRun(); }
        }

        /// <summary>Deathmatch options. The chosen car turns on the stand behind them.</summary>
        public void MatchSetup()
        {
            New(Main); showroom = true; ChromeBadge(); Header("DEATHMATCH", "Every weapon is on the floor. Last one rolling wins."); int Wrap(int v, int n) { return (v % n + n) % n; }
            var f = Option(-270, "Car", () => GameTuning.I.vehicles[G.car].name, s => { do G.car = Wrap(G.car + s, GameTuning.I.vehicles.Length); while (!GameManager.Unlocked(G.car)); G.paint = PlayerPrefs.GetInt("paint" + G.car, GameTuning.StartPaint(G.car)); G.ShowCar(); });
            Option(-360, "Arena", () => Arena.Names[G.matchArena], s => G.matchArena = Wrap(G.matchArena + s, Arena.ValeFound ? 5 : 4)); Option(-450, "Rules", () => G.matchTeams ? "TWO TEAMS" : "FREE FOR ALL", s => G.matchTeams = !G.matchTeams); Option(-540, "Cars", () => G.matchCars.ToString(), s => G.matchCars = 4 + Wrap((G.matchCars - 4) / 2 + s, 3) * 2); Option(-630, "Rivals", () => GameManager.Skill[G.matchSkill], s => G.matchSkill = Wrap(G.matchSkill + s, 3));
            var go = Kit.Btn(page, "START", Kit.TL, new Vector2(110, -760), new Vector2(402, 78), G.StartMatch, true, 38); Kit.Btn(page, "BACK", Kit.TL, new Vector2(524, -760), new Vector2(200, 78), Main); Focus(go);
        }

        public void MatchResults(bool win)
        {
            New(G.ShowMenu, .78f); string N(int n) { return n + (n % 100 / 10 == 1 ? "TH" : n % 10 == 1 ? "ST" : n % 10 == 2 ? "ND" : n % 10 == 3 ? "RD" : "TH"); } Header(win ? (G.matchTeams ? "YOUR TEAM WINS" : "LAST ONE ROLLING") : "WRECKED", Arena.Names[G.arena.id] + "   ·   " + (win ? "" : "You placed " + N(G.matchPlace).ToLower() + " of " + G.roster.Count + "   ·   ") + "+" + G.chromeEarned + " chrome"); ChromeBadge();
            string[] h = { "", "DRIVER", "CAR", "WRECKS", "DAMAGE" }; float[] x = { 120, 220, 620, 900, 1090 }; for (int c = 0; c < 5; c++) Kit.Txt(page, h[c], 26, Kit.Amber, Kit.TL, new Vector2(x[c], -240), new Vector2(380, 40));
            for (int i = 0; i < G.roster.Count; i++)
            {
                var s = G.roster[i]; float y = -286 - i * 56; Kit.Img(page, null, s.you ? new Color(.976f, .675f, .075f, .28f) : new Color(1, 1, 1, i % 2 == 0 ? .06f : .02f), Kit.TL, new Vector2(104, y), new Vector2(1180, 54)); var tint = G.matchTeams ? (s.team == 0 ? Kit.Green : Kit.Red) : Kit.Paper;
                string[] t = { s.place == 1 && !win ? "-" : s.place.ToString(), s.name, s.car, s.kills.ToString(), Mathf.RoundToInt(s.damage).ToString() }; for (int c = 0; c < 5; c++) Kit.Txt(page, t[c], 32, c == 1 ? tint : Kit.Paper, Kit.TL, new Vector2(x[c], y), new Vector2(380, 54));
            }
            NewGuns(1310, -286); Focus(Kit.Btn(page, "REMATCH", Kit.TL, new Vector2(110, -790), new Vector2(360, 78), G.StartMatch, true)); Kit.Btn(page, "CHANGE SETUP", Kit.TL, new Vector2(486, -790), new Vector2(360, 78), () => { G.ShowMenu(); MatchSetup(); }); Kit.Btn(page, "MAIN MENU", Kit.TL, new Vector2(862, -790), new Vector2(360, 78), G.ShowMenu); if (Highlights.Count > 0) Kit.Btn(page, "WATCH HIGHLIGHTS", Kit.TL, new Vector2(1238, -790), new Vector2(420, 78), () => Highlights.Reel(() => MatchResults(win)));
        }

        Button Option(float y, string label, Func<string> val, Action<int> step, float h = 70)
        {
            Kit.Txt(page, label, 34, Kit.Paper, Kit.TL, new Vector2(114, y), new Vector2(260, h), TextAnchor.MiddleLeft, false, true); Text t = null; var b = Kit.Btn(page, val(), Kit.TL, new Vector2(470, y), new Vector2(400, h), () => { step(1); t.text = val(); }); t = b.transform.Find("Label").GetComponent<Text>();
            Kit.Btn(page, "<", Kit.TL, new Vector2(390, y), new Vector2(70, h), () => { step(-1); t.text = val(); }); Kit.Btn(page, ">", Kit.TL, new Vector2(880, y), new Vector2(70, h), () => { step(1); t.text = val(); }); return b;
        }
        // ---- run screens
        static readonly string[] Icon = { "fight", "elite", "event", "shop", "repair", "crate", "boss", "range" }; static readonly string[] TypeName = { "Fight", "Elite fight", "Unknown", "Scrapyard shop", "Repair bay", "Supply crate", "BOSS", "Target range: smash every target in time for a rare prize" };
        static Color NodeTint(NodeType t) { return t == NodeType.Range ? new Color(.35f, 1, .92f) : t == NodeType.Fight ? Kit.Paper : t == NodeType.Elite ? new Color(1, .35f, .85f) : t == NodeType.Boss ? Kit.Red : t == NodeType.Event ? Kit.Blue : t == NodeType.Shop ? Kit.Amber : t == NodeType.Repair ? Kit.Green : new Color(1, .6f, .25f); }

        /// <summary>Bottom strip shared by every run screen: armor, scrap, weapons and upgrades.</summary>
        void RunStrip()
        {
            var r = G.run; var b = Kit.Img(page, null, Kit.Panel, Kit.BC, Vector2.zero, new Vector2(2600, 150)).transform; float max = r.MaxHealth; float L = 1300 - 960 + 60; var bl = Kit.BL;
            Kit.Txt(b, GameTuning.I.vehicles[r.car].name + "   " + Mathf.CeilToInt(max * r.hp) + " / " + Mathf.CeilToInt(max), 32, Kit.Paper, bl, new Vector2(L, 88), new Vector2(420, 44), TextAnchor.MiddleLeft, true); Kit.Img(b, null, new Color(1, 1, 1, .12f), bl, new Vector2(L, 64), new Vector2(340, 18)); Kit.Img(b, null, r.hp > .5f ? Kit.Green : r.hp > .25f ? Kit.Amber : Kit.Red, bl, new Vector2(L, 64), new Vector2(340 * r.hp, 18)); Kit.Txt(b, "SCRAP  " + r.scrap + (r.FlatCount > 0 ? "     <color=#E7402F>" + r.FlatCount + (r.FlatCount == 1 ? " TIRE" : " TIRES") + " GONE</color>" : ""), 32, Kit.Amber, bl, new Vector2(L, 14), new Vector2(340, 44), TextAnchor.MiddleLeft, true);
            float x = L + 390; for (int i = 0; i < GameTuning.Guns; i++) { if (r.weapons[i] == 0) continue; Kit.Img(b, "Icons/weapon_" + i, Color.white, bl, new Vector2(x, 34), new Vector2(104, 78)); Kit.Txt(b, "LEVEL " + r.weapons[i], 22, Kit.Dim, bl, new Vector2(x, 8), new Vector2(104, 28), TextAnchor.MiddleCenter); x += 116; }
            x = L + 770; var names = new List<string>(); foreach (var id in r.ups) if (!names.Contains(id)) names.Add(id); var sb = new System.Text.StringBuilder(); foreach (var id in names) { var u = Upgrade.Get(id); int n = r.Count(id); sb.Append("<color=#" + ColorUtility.ToHtmlStringRGB(Upgrade.Tint(u.rarity)) + ">" + u.name + (n > 1 ? " x" + n : "") + "</color>    "); }
            Kit.Txt(b, names.Count == 0 ? "No upgrades yet" : sb.ToString(), names.Count > 14 ? 20 : 24, Kit.Dim, bl, new Vector2(x, 6), new Vector2(1010, 138), TextAnchor.MiddleLeft);
        }

        public void Map()
        {
            New(null, .8f); var r = G.run; Header("ACT " + (r.act + 1) + "   " + Arena.Names[r.act], (r.daily ? "Daily run   ·   " : "") + "Seed " + r.seed + (r.heat > 0 ? "   ·   Heat " + r.heat : "") + (r.bet ? "   ·   <color=#FF6630>Bet placed: next fight pays double</color>" : "")); RunStrip();
            Vector2 At(int row, int col) { return new Vector2(-690 + row * 225, (2 - col) * 118 - 8); } MapNode[,] m = G.map; Button f = null;
            for (int y = 0; y < RunState.Rows; y++) for (int c = 0; c < RunState.Cols; c++)
                {
                    var n = m[y, c]; if (n == null) continue; foreach (int k in n.next) { Vector2 a = At(y, c), b = At(y + 1, k), d = b - a; bool walked = y < r.path.Count - 1 && r.path[y] == c && r.path[y + 1] == k, open = y == r.row && c == r.col; var l = Kit.Img(page, null, walked ? Kit.Amber : open ? Kit.Paper : new Color(1, 1, 1, .16f), Kit.CC, (a + b) / 2, new Vector2(d.magnitude - 96, walked || open ? 7 : 4)); l.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
                }
            Text tip = Kit.Txt(page, "", 32, Kit.Paper, Kit.BC, new Vector2(0, 166), new Vector2(1500, 44), TextAnchor.MiddleCenter);
            for (int y = 0; y < RunState.Rows; y++) for (int c = 0; c < RunState.Cols; c++)
                {
                    var n = m[y, c]; if (n == null) continue; bool can = G.CanEnter(n), past = y < r.path.Count && r.path[y] == c, boss = n.type == NodeType.Boss; float s = boss ? 132 : 88; var tint = NodeTint(n.type);
                    if (can)
                    {
                        var b = Kit.Btn(page, "", Kit.CC, At(y, c), new Vector2(s, s), () => G.Enter(n)); var ic = Kit.Img(b.transform, "Tex/ui_node_" + Icon[(int)n.type], tint, Kit.CC, Vector2.zero, Vector2.one * s * .66f); b.name = "Node" + c; var h = b.GetComponent<HoverSelect>(); h.icon = ic; h.iconTint = tint; h.tip = tip; h.tipText = TypeName[(int)n.type]; b.gameObject.AddComponent<Pulse>(); if (f == null) f = b;
                    }
                    else { if (past) Kit.Img(page, "Tex/ui_disc", new Color(.976f, .675f, .075f, .25f), Kit.CC, At(y, c), Vector2.one * s * 1.1f); tint.a = past ? 1 : y <= r.row ? .13f : .42f; Kit.Img(page, "Tex/ui_node_" + Icon[(int)n.type], tint, Kit.CC, At(y, c), Vector2.one * s * .66f); }
                }
            Kit.Btn(page, "SAVE AND QUIT", Kit.TR, new Vector2(-60, -60), new Vector2(300, 64), G.ShowMenu, false, 28);
            if (r.FlatCount > 0) { int tc = GameTuning.I.tirePrice; var tb = Kit.Btn(page, "FIT NEW TIRE: " + tc + " SCRAP", Kit.TR, new Vector2(-380, -60), new Vector2(400, 64), () => { r.scrap -= tc; r.flats &= r.flats - 1; r.Save(); AudioMan.UI("wrench"); Map(); }, false, 28); tb.interactable = r.scrap >= tc; } if (f) Focus(f);
        }

        Button Card(Offer o, Vector2 pos, Action a, int price = 0)
        {
            var tint = o.up != null ? Upgrade.Tint(o.up.rarity) : Kit.Green; var b = Kit.Btn(page, "", Kit.CC, pos, new Vector2(394, 470), a); var t = b.transform; var cb = b.colors; cb.highlightedColor = cb.selectedColor = District.Rgb(0x2C4262); b.colors = cb; b.GetComponent<HoverSelect>().label = null;
            Kit.Img(t, null, tint, Kit.TC, Vector2.zero, new Vector2(394, 10)); Kit.Txt(t, o.up != null ? o.up.rarity.ToString().ToUpper() : "WEAPON", 25, tint, Kit.TC, new Vector2(0, -24), new Vector2(350, 34), TextAnchor.MiddleCenter, true);
            if (o.up == null) Kit.Img(t, "Icons/weapon_" + o.weapon, Color.white, Kit.TC, new Vector2(0, -62), new Vector2(136, 102)); Kit.Txt(t, o.Name, o.up == null ? 38 : 46, Kit.Paper, Kit.TC, new Vector2(0, o.up == null ? -164 : -70), new Vector2(360, o.up == null ? 50 : 120), TextAnchor.MiddleCenter, true);
            Kit.Txt(t, o.Text(G.run), 32, Kit.Dim, Kit.TC, new Vector2(0, o.up == null ? -218 : -200), new Vector2(340, 130), TextAnchor.MiddleCenter); int n = o.up != null ? G.run.Count(o.up.id) : G.run.weapons[o.weapon]; if (n > 0) Kit.Txt(t, o.up != null ? "x" + n + " FITTED" : "LEVEL " + n + " FITTED", 23, tint, Kit.BC, new Vector2(0, 98), new Vector2(340, 30), TextAnchor.MiddleCenter, true);
            var bar = Kit.Img(t, null, Kit.Amber, Kit.BC, new Vector2(0, 22), new Vector2(350, 66)); Kit.Txt(bar.transform, price > 0 ? price + " SCRAP" : "INSTALL", 32, Kit.Deep, Kit.CC, Vector2.zero, new Vector2(330, 60), TextAnchor.MiddleCenter, true); return b;
        }

        public void Reward(string title, string sub, float luck)
        {
            New(null, .78f); Header(title, sub); RunStrip(); var r = G.run; var offers = r.Offers(3, 100 + r.rerolls * 13, luck, r.Depth < 3 && r.WeaponCount < 2); if (r.fights == 1 && r.rerolls == 0 && r.Count("mirror") == 0 && offers.Count == 3) offers[2] = new Offer { up = Upgrade.Get("mirror") }; for (int i = 0; i < offers.Count; i++) { var o = offers[i]; var b = Card(o, new Vector2((i - 1) * 424, -4), () => { r.Take(o); AudioMan.UI("pickup"); G.Leave(); }); if (i == offers.Count / 2) Focus(b); }
            int cost = 15 + r.rerolls * 15; var re = Kit.Btn(page, "REROLL: " + cost + " SCRAP", Kit.BC, new Vector2(-180, 170), new Vector2(340, 60), () => { r.scrap -= cost; r.rerolls++; Reward(title, sub, luck); }, false, 28); re.interactable = r.scrap >= cost; Kit.Btn(page, "SKIP: +20 SCRAP", Kit.BC, new Vector2(180, 170), new Vector2(340, 60), () => { r.scrap += 20; G.Leave(); }, false, 28);
        }

        /// <summary>A single prize already fitted: the card pops up with one button to drive on.</summary>
        public void Prize(string title, string sub, Offer o)
        {
            New(null, .78f); Header(title, sub); RunStrip(); AudioMan.UI("win");
            if (o == null) { Kit.Txt(page, "Every upgrade is maxed out. Take 60 scrap instead.", 40, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(1200, 100), TextAnchor.MiddleCenter); Focus(Kit.Btn(page, "DRIVE ON", Kit.BC, new Vector2(0, 170), new Vector2(400, 70), G.Leave, true)); return; }
            var c = Card(o, new Vector2(0, -4), G.Leave); c.gameObject.AddComponent<Pulse>(); Kit.Txt(page, "TARGET RANGE PRIZE", 34, Kit.Amber, Kit.CC, new Vector2(0, 270), new Vector2(800, 50), TextAnchor.MiddleCenter, true);
            Focus(Kit.Btn(page, "BOLT IT ON", Kit.BC, new Vector2(0, 170), new Vector2(400, 70), G.Leave, true));
        }

        List<Offer> stock; bool patched;
        public void Shop() { stock = G.run.Offers(4, 500, .12f, true); patched = false; ShopPage(); }
        void ShopPage()
        {
            New(null, .8f); var r = G.run; Header("SCRAPYARD SHOP", "Everything is for sale. Nothing is refundable."); RunStrip(); Button f = null;
            for (int i = 0; i < 4; i++) { var o = stock[i]; if (o == null) { Kit.Txt(page, "SOLD", 60, Kit.Dim, Kit.CC, new Vector2((i - 1.5f) * 420, -4), new Vector2(380, 440), TextAnchor.MiddleCenter, true); continue; } int k = i; var b = Card(o, new Vector2((i - 1.5f) * 420, -4), () => { r.scrap -= o.price; r.Take(o); stock[k] = null; AudioMan.UI("pickup"); ShopPage(); }, o.price); b.interactable = r.scrap >= o.price && (o.up != null || r.weapons[o.weapon] > 0 || r.WeaponCount < RunState.MaxWeapons); if (b.interactable && f == null) f = b; }
            int pc = 30 + r.act * 10; var p = Kit.Btn(page, patched ? "REPAIRED" : (r.FlatCount > 0 ? "REPAIR 35% + TIRES: " : "REPAIR 35%: ") + pc + " SCRAP", Kit.BC, new Vector2(-200, 170), new Vector2(380, 60), () => { r.scrap -= pc; r.Heal(.35f); r.flats = 0; patched = true; AudioMan.UI("health"); ShopPage(); }, false, 28); p.interactable = !patched && r.scrap >= pc && (r.hp < .99f || r.flats != 0); var go = Kit.Btn(page, "DRIVE ON", Kit.BC, new Vector2(200, 170), new Vector2(380, 60), G.Leave, true, 30); Focus(f ? f : go);
        }

        public void Repair()
        {
            New(null, .8f); var r = G.run; Header("REPAIR BAY", "The boss is next. You have time for one job."); RunStrip(); Focus(Kit.Btn(page, r.FlatCount > 0 ? "REPAIR 45% ARMOR AND ALL TIRES" : "REPAIR 45% ARMOR", Kit.TL, new Vector2(110, -270), new Vector2(760, 78), () => { r.Heal(.45f); r.flats = 0; AudioMan.UI("health"); G.Leave(); }, true, 34, TextAnchor.MiddleLeft)); float y = -366;
            for (int i = 0; i < GameTuning.Guns; i++) { if (r.weapons[i] == 0 || r.weapons[i] >= 4) continue; int k = i; Kit.Btn(page, "TUNE " + GameTuning.I.weapons[i].name + ": LEVEL " + r.weapons[i] + " TO " + (r.weapons[i] + 1), Kit.TL, new Vector2(110, y), new Vector2(760, 78), () => { r.weapons[k]++; AudioMan.UI("pickup"); G.Leave(); }, false, 34, TextAnchor.MiddleLeft); y -= 96; }
        }

        public void Event(RoadEvent e)
        {
            New(null, .8f); var r = G.run; Header(e.title); RunStrip(); Kit.Txt(page, e.text, 38, Kit.Paper, Kit.TL, new Vector2(114, -210), new Vector2(1150, 170), TextAnchor.UpperLeft); float y = -410; Button f = null;
            foreach (var c in e.choices) { var k = c; var b = Kit.Btn(page, c.label, Kit.TL, new Vector2(110, y), new Vector2(1000, 78), () => Outcome(e.title, k.act(r, r.Rng(700))), false, 32, TextAnchor.MiddleLeft); b.interactable = c.can == null || c.can(r); if (b.interactable && f == null) f = b; y -= 92; } Focus(f);
        }
        public void Result(string title, string text) { Outcome(title, text); }
        void Outcome(string title, string text) { New(null, .8f); Header(title); RunStrip(); Kit.Txt(page, text, 40, Kit.Paper, Kit.TL, new Vector2(114, -210), new Vector2(1150, 220), TextAnchor.UpperLeft); Focus(Kit.Btn(page, "DRIVE ON", Kit.TL, new Vector2(110, -450), new Vector2(400, 78), G.Leave, true)); }

        /// <summary>Anything unlocked since the last results screen.</summary>
        void NewGuns(float x, float y) { foreach (var g in Career.Fresh) { Kit.Img(page, "Tex/ui_panel", new Color(.12f, .19f, .28f, .95f), Kit.TL, new Vector2(x, y), new Vector2(560, 112)); Kit.Img(page, null, Kit.Gold, Kit.TL, new Vector2(x, y), new Vector2(8, 112)); Kit.Img(page, "Icons/weapon_" + (int)g, Color.white, Kit.TL, new Vector2(x + 24, y - 10), new Vector2(122, 92)); Kit.Txt(page, "NEW GUN UNLOCKED", 26, Kit.Gold, Kit.TL, new Vector2(x + 168, y - 12), new Vector2(380, 36), TextAnchor.MiddleLeft, true); Kit.Txt(page, GameTuning.I.weapons[(int)g].name, 42, Kit.Paper, Kit.TL, new Vector2(x + 168, y - 46), new Vector2(380, 54), TextAnchor.MiddleLeft, true); y -= 124; } Career.Fresh.Clear();
            int room = 5; foreach (var i in Loot.Fresh) { bool more = room == 1 && Loot.Fresh.Count > 5; if (room-- <= 0) break; Kit.Img(page, "Tex/ui_panel", new Color(.12f, .19f, .28f, .95f), Kit.TL, new Vector2(x, y), new Vector2(560, 72)); Kit.Img(page, null, i.tint, Kit.TL, new Vector2(x, y), new Vector2(8, 72)); Kit.Txt(page, more ? "AND " + (Loot.Fresh.Count - 4) + " MORE IN THE ARSENAL" : "NEW " + Loot.Label(i.kind) + "   <color=#F5F1E6>" + i.name + "</color>", 28, Kit.Gold, Kit.TL, new Vector2(x + 28, y - 8), new Vector2(520, 56), TextAnchor.MiddleLeft, true); y -= 80; } Loot.Fresh.Clear();
            var nx = Loot.Next(); if (nx != null && room > 0) Kit.Txt(page, "NEXT UNLOCK: <color=#F5F1E6>" + nx.name + "</color>   " + nx.how + "   " + nx.Have + " / " + nx.goal, 27, Kit.Gold, Kit.TL, new Vector2(x + 4, y - 4), new Vector2(560, 72), TextAnchor.UpperLeft); }

        void Controls(Action b)
        {
            New(b, .72f); Header("CONTROLS"); string[,] r = { { "Drive / steer", "WASD or arrows", "RT, LT / left stick" }, { "Machine gun", "Left click or J", "RB" }, { "Man the roof gun", "Hold right click or K", "Hold LB" }, { "Aim and fire roof gun", "Mouse, left click", "Right stick, RB" }, { "Fire it while driving (deathmatch)", "V or side mouse button", "D-pad up" }, { "Change weapon", "Q, E, wheel or 1-9", "D-pad left / right" }, { "Drop mine", "F", "Y" }, { "Turbo", "Left shift", "A" }, { "Drift, let go to boost", "Space", "X" }, { "Jump, again in air to flip", "C", "B" }, { "Look back", "R or middle click", "Right stick click" }, { "Pause", "Esc", "Start" } };
            Kit.Txt(page, "Keyboard and mouse", 28, Kit.Amber, Kit.TL, new Vector2(520, -200), new Vector2(480, 40)); Kit.Txt(page, "Gamepad", 28, Kit.Amber, Kit.TL, new Vector2(1000, -200), new Vector2(480, 40));
            for (int i = 0; i < 12; i++) { float y = -240 - i * 47; Kit.Img(page, null, new Color(1, 1, 1, i % 2 == 0 ? .05f : 0), Kit.TL, new Vector2(100, y), new Vector2(1320, 47)); Kit.Txt(page, r[i, 0], 32, Kit.Paper, Kit.TL, new Vector2(120, y), new Vector2(380, 54)); Kit.Txt(page, r[i, 1], 32, Kit.Paper, Kit.TL, new Vector2(520, y), new Vector2(460, 54)); Kit.Txt(page, r[i, 2], 32, Kit.Paper, Kit.TL, new Vector2(1000, y), new Vector2(460, 54)); }
            Kit.Txt(page, "Ram with your nose: the plow or spikes hurt most at full speed. You can keep driving while you aim the roof gun.", 28, Kit.Dim, Kit.TL, new Vector2(114, -808), new Vector2(1400, 40)); Focus(Kit.Btn(page, "BACK", Kit.TL, new Vector2(110, -880), new Vector2(300, 78), b));
        }
        void Settings(Action b)
        {
            New(b, .72f); Header("SETTINGS"); string P(float v) { return Mathf.RoundToInt(v * 100) + "%"; } float S(float v, int s) { v = Mathf.Round(v * 10 + s) / 10; return v > 1.01f ? 0 : v < -.01f ? 1 : v; }
            Button Row(float y, string l, Func<string> val, Action<int> step) { return Option(y, l, val, step, 62); } Focus(Row(-222, "Master volume", () => P(AudioMan.MasterVol), s => AudioMan.MasterVol = S(AudioMan.MasterVol, s))); Row(-290, "Music", () => P(AudioMan.MusicVol), s => AudioMan.MusicVol = S(AudioMan.MusicVol, s)); Row(-358, "Screen shake", () => P(ChaseCamera.ShakeScale), s => ChaseCamera.ShakeScale = S(ChaseCamera.ShakeScale, s)); Row(-426, "Display", () => Screen.fullScreen ? "FULLSCREEN" : "WINDOWED", s => Screen.fullScreen = !Screen.fullScreen); Row(-494, "V-sync", () => QualitySettings.vSyncCount > 0 ? "ON" : "OFF", s => QualitySettings.vSyncCount = QualitySettings.vSyncCount > 0 ? 0 : 1); Row(-562, "Aim speed", () => P(GameInput.AimSpeed), s => GameInput.AimSpeed = Mathf.Clamp(Mathf.Round(GameInput.AimSpeed * 10 + s) / 10, .2f, 3)); Row(-630, "Aim up and down", () => GameInput.InvertY ? "INVERTED" : "NORMAL", s => GameInput.InvertY = !GameInput.InvertY); Row(-698, "Roof gun view", () => GameInput.ToggleTurret ? "TOGGLE" : "HOLD", s => GameInput.ToggleTurret = !GameInput.ToggleTurret); Row(-766, "Slow motion", () => SlowMo.Enabled ? "ON" : "OFF", s => SlowMo.Enabled = !SlowMo.Enabled); Row(-834, "Vibration", () => Haptics.Enabled ? "ON" : "OFF", s => Haptics.Enabled = !Haptics.Enabled); Kit.Btn(page, "BACK", Kit.TL, new Vector2(110, -930), new Vector2(300, 78), b);
        }

        public void PauseScreen()
        {
            New(null, .72f); Header("PAUSED", G.enc ? G.enc.Title + "   ·   " + G.enc.Brief : ""); RunStrip(); float y = -270; Button B(string s, Action a, bool p = false) { var b = Kit.Btn(page, s, Kit.TL, new Vector2(110, y), new Vector2(430, 74), a, p, 36, TextAnchor.MiddleLeft); y -= 86; return b; }
            var f = B("RESUME", Resume, true); B("CONTROLS", () => Controls(PauseScreen)); B("SETTINGS", () => Settings(PauseScreen)); B("QUIT TO MENU", G.ShowMenu); if (G.match) { Focus(f); return; } B("ABANDON RUN", () => { Hide(); G.Abandon(); }); Focus(f); Kit.Txt(page, "Quitting to the menu keeps your run. You restart this fight when you continue.", 28, Kit.Dim, Kit.TL, new Vector2(570, -528), new Vector2(900, 74));
        }
        public void Resume() { Hide(); G.Pause(false); }

        public void Results(bool win, string by)
        {
            New(G.ShowMenu, .78f); var r = G.run; Header(win ? "THE ROAD IS YOURS" : "RUN OVER", win ? "All three bosses wrecked, and Magnus Vance's mech with them." + (r.heat < 5 ? " Heat " + (r.heat + 1) + " unlocked." : "") : (r.finale ? "Final boss" : "Act " + (r.act + 1) + ", stop " + (Mathf.Max(0, r.row) + 1)) + ". Taken out by " + by + "."); ChromeBadge(); RunStrip();
            string[] a = { "Rivals wrecked", r.kills.ToString(), "Fights won", r.fights.ToString(), "Time driving", Mathf.FloorToInt(r.time / 60) + ":" + Mathf.FloorToInt(r.time % 60).ToString("00"), "Chrome earned", "+" + G.chromeEarned }; for (int i = 0; i < 4; i++) { Kit.Txt(page, a[i * 2], 36, Kit.Dim, Kit.TL, new Vector2(114, -260 - i * 60), new Vector2(340, 56)); Kit.Txt(page, a[i * 2 + 1], 48, i == 3 ? Kit.Amber : Kit.Paper, Kit.TL, new Vector2(460, -260 - i * 60), new Vector2(340, 56), TextAnchor.MiddleLeft, true); }
            NewGuns(860, -260); Focus(Kit.Btn(page, "NEW RUN", Kit.TL, new Vector2(110, -540), new Vector2(430, 78), () => { G.ShowMenu(); CarSelect(); }, true)); Kit.Btn(page, "MAIN MENU", Kit.TL, new Vector2(110, -632), new Vector2(430, 78), G.ShowMenu);
            if (Highlights.Count > 0) Kit.Btn(page, "WATCH HIGHLIGHTS", Kit.TL, new Vector2(110, -724), new Vector2(430, 78), () => Highlights.Reel(() => Results(win, by)));
        }
    }

    public class Pulse : MonoBehaviour { void Update() { transform.localScale = Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * 4.5f) * .045f); } }
}
