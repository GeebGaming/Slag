using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SlagBowl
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

        /// <summary>The heading painted on the crane beam, and a line below it.</summary>
        void Header(string s, string sub = null, bool chrome = false)
        {
            Deck.Fade(page, false, .8f, Vector2.zero, new Vector2(.7f, 1)); Beam(page, s, null, 420); if (chrome) BeamEnd(page, null); if (sub != null) { var g = Steel.Glass(page, Kit.TL, new Vector2(40, -116), new Vector2(400, 62)); var t = Kit.Txt(g.transform, sub, 30, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(400, 50), TextAnchor.MiddleCenter); float most = page.rect.width - 80; g.rectTransform.sizeDelta = new Vector2(Mathf.Min(most, t.preferredWidth + 60), 62); t.rectTransform.sizeDelta = new Vector2(Mathf.Min(most - 50, t.preferredWidth + 8), 50); t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 30; }
        }
        void ChromeBadge() { var b = Steel.Glass(page, Kit.TR, new Vector2(-60, -50), new Vector2(290, 64)); Kit.Txt(b.transform, "CHROME  <color=#FFAE39>" + GameManager.Chrome + "</color>", 32, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(230, 50), TextAnchor.MiddleCenter, true); }

        // couch co-op: everyone presses A (or Enter) to take a seat, then P1 starts the run
        object joinPage; readonly Text[] seatT = new Text[4]; readonly Image[] seatBar = new Image[4];
        void CoopJoin()
        {
            New(Main); Coop.Leave(); Header("CO-OP RUN", "Up to four players share one SWAT van. Press A on a controller, or Enter on the keyboard, to join."); joinPage = page;
            for (int i = 0; i < 4; i++)
            {
                var card = Steel.Frame(page, Kit.TL, new Vector2(110 + i * 430, -260), new Vector2(400, 260)); seatBar[i] = Kit.Img(card.transform, null, Steel.Dust, Kit.TC, new Vector2(0, -14), new Vector2(364, 7));
                Kit.Txt(card.transform, "P" + (i + 1) + "   " + Coop.SeatName[i], 36, Kit.Paper, Kit.TC, new Vector2(0, -30), new Vector2(340, 50), TextAnchor.MiddleLeft, true); seatT[i] = Kit.Txt(card.transform, "", 28, Steel.Dust, Kit.TC, new Vector2(0, -100), new Vector2(340, 140), TextAnchor.UpperLeft);
            }
            Steel.Glass(page, Kit.TL, new Vector2(80, -542), new Vector2(1746, 222)); Kit.Txt(page, "Gunners move their crosshair with the right stick (or the mouse) and fire with the right trigger (or left click). Anyone on a side gun can press Y (Tab) to jump on the roof gun when it is free, and press it again to go back. When nobody holds the roof gun, the driver fires it on auto-aim.", 28, Steel.Dust, Kit.TL, new Vector2(114, -560), new Vector2(1680, 120), TextAnchor.UpperLeft);
            Kit.Txt(page, "P1: press START, or Enter, to roll out.     B / Esc: back", 32, Kit.Paper, Kit.TL, new Vector2(114, -700), new Vector2(1400, 44), TextAnchor.MiddleLeft, true); Seats();
        }
        void Seats()
        {
            for (int i = 0; i < 4; i++) { bool in_ = i < Coop.Players.Count; var p = in_ ? Coop.Players[i] : null; seatBar[i].color = in_ ? Coop.Colors[i] : new Color(1, 1, 1, .15f); seatT[i].text = !in_ ? (i == Coop.Players.Count ? "Press A or Enter to join" : "Empty") : (p.keys ? "Keyboard and mouse" : "Controller " + (System.Array.IndexOf(Gamepad.all.ToArray(), p.pad) + 1)) + (i == 0 ? "\nDrives, and fires the roof gun\nwhen nobody has it" : i == 3 ? "\nStarts on the roof gun" : "\nSide gun, Y for the roof"); seatT[i].color = in_ ? Kit.Paper : Steel.Dust; }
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
            New(Main); showroom = true; Header("DEATHMATCH", "Every weapon is on the floor. Last one rolling wins.", true); int Wrap(int v, int n) { return (v % n + n) % n; }
            var f = Option(-270, "Car", () => GameTuning.I.vehicles[G.car].name, s => { do G.car = Wrap(G.car + s, GameTuning.I.vehicles.Length); while (!GameManager.Unlocked(G.car)); G.paint = PlayerPrefs.GetInt("paint" + G.car, GameTuning.StartPaint(G.car)); G.ShowCar(); });
            Option(-360, "Arena", () => Arena.Names[G.matchArena], s => G.matchArena = Wrap(G.matchArena + s, Arena.ValeFound ? 5 : 4)); Option(-450, "Rules", () => G.matchTeams ? "TWO TEAMS" : "FREE FOR ALL", s => G.matchTeams = !G.matchTeams); Option(-540, "Cars", () => G.matchCars.ToString(), s => G.matchCars = 4 + Wrap((G.matchCars - 4) / 2 + s, 3) * 2); Option(-630, "Rivals", () => GameManager.Skill[G.matchSkill], s => G.matchSkill = Wrap(G.matchSkill + s, 3));
            var go = Steel.Btn(page, "START", Kit.TL, new Vector2(110, -760), new Vector2(402, 78), G.StartMatch, true, 38); Steel.Btn(page, "BACK", Kit.TL, new Vector2(524, -760), new Vector2(200, 78), Main); Focus(go);
        }

        public void MatchResults(bool win)
        {
            New(G.ShowMenu, .78f); string N(int n) { return n + (n % 100 / 10 == 1 ? "TH" : n % 10 == 1 ? "ST" : n % 10 == 2 ? "ND" : n % 10 == 3 ? "RD" : "TH"); } Header(win ? (G.matchTeams ? "YOUR TEAM WINS" : "LAST ONE ROLLING") : "WRECKED", Arena.Names[G.arena.id] + "   ·   " + (win ? "" : "You placed " + N(G.matchPlace).ToLower() + " of " + G.roster.Count + "   ·   ") + "+" + G.chromeEarned + " chrome", true);
            string[] h = { "", "DRIVER", "CAR", "WRECKS", "DAMAGE" }; float[] x = { 120, 220, 620, 900, 1090 }; for (int c = 0; c < 5; c++) Kit.Txt(page, h[c], 26, Kit.Amber, Kit.TL, new Vector2(x[c], -240), new Vector2(380, 40));
            for (int i = 0; i < G.roster.Count; i++)
            {
                var s = G.roster[i]; float y = -286 - i * 56; Kit.Img(page, null, s.you ? new Color(.976f, .675f, .075f, .28f) : new Color(1, 1, 1, i % 2 == 0 ? .06f : .02f), Kit.TL, new Vector2(104, y), new Vector2(1180, 54)); var tint = G.matchTeams ? (s.team == G.myTeam ? Kit.Green : Kit.Red) : Kit.Paper;
                string[] t = { s.place == 1 && !win ? "-" : s.place.ToString(), s.name, s.car, s.kills.ToString(), Mathf.RoundToInt(s.damage).ToString() }; for (int c = 0; c < 5; c++) Kit.Txt(page, t[c], 32, c == 1 ? tint : Kit.Paper, Kit.TL, new Vector2(x[c], y), new Vector2(380, 54));
            }
            if (Net.On) { OnlineButtons(); return; } NewGuns(1310, -286); Focus(Steel.Btn(page, "REMATCH", Kit.TL, new Vector2(110, -790), new Vector2(360, 78), G.StartMatch, true)); Steel.Btn(page, "CHANGE SETUP", Kit.TL, new Vector2(486, -790), new Vector2(360, 78), () => { G.ShowMenu(); MatchSetup(); }); Steel.Btn(page, "MAIN MENU", Kit.TL, new Vector2(862, -790), new Vector2(360, 78), G.ShowMenu); if (Highlights.Count > 0) Steel.Btn(page, "WATCH HIGHLIGHTS", Kit.TL, new Vector2(1238, -790), new Vector2(420, 78), () => Highlights.Reel(() => MatchResults(win)));
        }

        Button Option(float y, string label, Func<string> val, Action<int> step, float h = 70)
        {
            Kit.Txt(page, label, 34, Kit.Paper, Kit.TL, new Vector2(114, y), new Vector2(260, h), TextAnchor.MiddleLeft, false, true); Text t = null; void Say() { t.text = val(); t.transform.localScale = Vector3.one * Mathf.Min(1, (400 - 36) / Mathf.Max(1, t.preferredWidth)); } var b = Steel.Btn(page, val(), Kit.TL, new Vector2(470, y), new Vector2(400, h), () => { step(1); Say(); }); t = b.transform.Find("Label").GetComponent<Text>();
            Steel.Btn(page, "<", Kit.TL, new Vector2(390, y), new Vector2(70, h), () => { step(-1); Say(); }); Steel.Btn(page, ">", Kit.TL, new Vector2(880, y), new Vector2(70, h), () => { step(1); Say(); }); return b;
        }
        // ---- run screens
        static readonly string[] Icon = { "fight", "elite", "event", "shop", "repair", "crate", "boss", "range" }; static readonly string[] TypeName = { "Fight", "Elite fight", "Unknown", "Scrapyard shop", "Repair bay", "Supply crate", "BOSS", "Target range: smash every target in time for a rare prize" };
        static Color NodeTint(NodeType t) { return t == NodeType.Range ? new Color(.35f, 1, .92f) : t == NodeType.Fight ? Kit.Paper : t == NodeType.Elite ? new Color(1, .35f, .85f) : t == NodeType.Boss ? Kit.Red : t == NodeType.Event ? Kit.Blue : t == NodeType.Shop ? Kit.Amber : t == NodeType.Repair ? Kit.Green : new Color(1, .6f, .25f); }

        public void Map()
        {
            New(null, .8f); var r = G.run; SteelHeader(page, "ACT " + (r.act + 1) + "   " + Arena.Names[r.act], (r.daily ? "Daily run   ·   " : "") + (Net.On ? Net.Hosting ? "You pick the road for everyone   ·   " : "The host picks the road   ·   " : "") + "Seed " + r.seed + (r.heat > 0 ? "   ·   Heat " + r.heat : "") + (r.bet ? "   ·   <color=#FF6630>Bet placed: next fight pays double</color>" : ""), 720); Follow(Map); RunStrip();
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
            Steel.Btn(page, Net.On ? "LEAVE" : "SAVE AND QUIT", Kit.TR, new Vector2(-60, -60), new Vector2(300, 64), G.ShowMenu, false, 28); Steel.Btn(page, "BUILDS", Kit.TR, new Vector2(-60, -142), new Vector2(300, 64), () => BuildsPage(Map), false, 28);
            if (r.FlatCount > 0) { int tc = GameTuning.I.tirePrice; var tb = Steel.Btn(page, "FIT NEW TIRE: " + tc + " SCRAP", Kit.TR, new Vector2(-380, -60), new Vector2(400, 64), () => { r.scrap -= tc; r.flats &= r.flats - 1; r.Save(); AudioMan.UI("wrench"); Map(); }, false, 28); tb.interactable = r.scrap >= tc; } if (f) Focus(f);
        }

        public void Reward(string title, string sub, float luck)
        {
            New(null, .5f); var body = Body(() => Reward(title, sub, luck)); var r = G.run; var offers = r.Offers(3, 100 + r.rerolls * 13, luck, r.Depth < 3 && r.WeaponCount < 2); if (r.fights == 1 && r.rerolls == 0 && r.Count("mirror") == 0 && offers.Count == 3) offers[2] = new Offer { up = Upgrade.Get("mirror") };
            bool side = CapColumn(3); var row = HangRow(body, offers.Count, side, out float gap); Button mid = null; for (int i = 0; i < offers.Count; i++) { var o = offers[i]; string me = "CARD" + i; var b = Card(row, me, o, HangAt(i, offers.Count, gap), () => { r.Take(o); AudioMan.UI("pickup"); Break(me, true, G.Leave); }, "BOLT IT ON"); if (i == offers.Count / 2) mid = b; if (!still && Application.isPlaying) b.GetComponent<Hang>().Drop(.05f + i * .16f); }
            RunStrip(body, 372, !side); if (side) Caps(body, true); Beam(body, title, sub); int cost = 15 + r.rerolls * 15; var re = Steel.Key(body, "REROLL", Kit.BR, new Vector2(-196, 6), 172, () => { r.scrap -= cost; r.rerolls++; Reward(title, sub, luck); }, false, cost + " SCRAP"); re.interactable = r.scrap >= cost; Steel.Key(body, "SKIP", Kit.BR, new Vector2(-18, 6), 172, () => { r.scrap += 20; G.Leave(); }, false, "+20 SCRAP"); if (mid) Focus(mid);
        }

        /// <summary>A single prize already fitted: it hangs there with one button to drive on.</summary>
        public void Prize(string title, string sub, Offer o) { AudioMan.UI("win"); PrizePage(title, sub, o); }
        void PrizePage(string title, string sub, Offer o)
        {
            New(null, .5f); var body = Body(() => PrizePage(title, sub, o)); bool side = CapColumn(3);
            if (o == null) { Kit.Txt(body, "Every upgrade is maxed out. Take 60 scrap instead.", 40, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(1200, 100), TextAnchor.MiddleCenter); RunStrip(body, 190); Beam(body, title, sub); Focus(Steel.Key(body, "DRIVE\nON", Kit.BR, new Vector2(-18, 6), 172, G.Leave, true)); return; }
            void Go() { Break("CARD0", true, G.Leave); } var c = Card(HangRow(body, 1, side, out _), "CARD0", o, Vector2.zero, Go, "BOLT IT ON", true); if (!still && Application.isPlaying) c.GetComponent<Hang>().Drop(.05f); RunStrip(body, 190, !side); if (side) Caps(body, true); Beam(body, title, sub); Steel.Key(body, "BOLT\nIT ON", Kit.BR, new Vector2(-18, 6), 172, Go, true); Focus(c);
        }

        List<Offer> stock; bool patched; readonly bool[] sold = new bool[4];
        public void Shop() { stock = G.run.Offers(4, 500, .12f, true); patched = false; Array.Clear(sold, 0, 4); ShopPage(true); }
        /// <summary>fresh: the shop has just opened, so the crane lets the stock down.</summary>
        void ShopPage(bool fresh = false)
        {
            New(null, .5f); var body = Body(() => ShopPage()); var r = G.run; Button f = null; int n = Mathf.Min(4, stock.Count); bool side = CapColumn(n); var row = HangRow(body, n, side, out float gap);
            for (int i = 0; i < n; i++)
            {
                int k = i; var o = stock[i]; string me = "CARD" + i, no = r.scrap < o.price ? o.price + " SCRAP: " + (o.price - r.scrap) + " SHORT" : o.up == null && r.weapons[o.weapon] == 0 && r.WeaponCount >= RunState.MaxWeapons ? "NO FREE GUN MOUNT" : null;
                var b = Card(row, me, o, HangAt(i, n, gap), () => { r.scrap -= o.price; r.Take(o); sold[k] = true; AudioMan.UI("pickup"); Break(me, false, () => ShopPage()); }, o.price + " SCRAP", false, no, sold[i]); if (b && b.interactable && f == null) f = b; if (b && fresh && !still && Application.isPlaying) b.GetComponent<Hang>().Drop(.05f + i * .14f);
            }
            RunStrip(body, 372, !side); if (side) Caps(body, true); Beam(body, "SCRAPYARD SHOP", "Everything is for sale. Nothing is refundable.");
            int pc = 30 + r.act * 10; var p = Steel.Key(body, patched ? "REPAIRED" : r.FlatCount > 0 ? "REPAIR 35%\n+ TIRES" : "REPAIR\n35%", Kit.BR, new Vector2(-196, 6), 172, () => { r.scrap -= pc; r.Heal(.35f); r.flats = 0; patched = true; AudioMan.UI("health"); ShopPage(); }, false, patched ? null : pc + " SCRAP"); p.interactable = !patched && r.scrap >= pc && (r.hp < .99f || r.flats != 0); var go = Steel.Key(body, "DRIVE\nON", Kit.BR, new Vector2(-18, 6), 172, G.Leave, true); Focus(f ? f : go);
        }

        public void Repair()
        {
            New(null, .8f); var r = G.run; SteelHeader(page, "REPAIR BAY", "The boss is next. You have time for one job."); RunStrip(); Follow(Repair); Focus(Steel.Btn(page, r.FlatCount > 0 ? "REPAIR 45% ARMOR AND ALL TIRES" : "REPAIR 45% ARMOR", Kit.TL, new Vector2(110, -270), new Vector2(760, 78), () => { r.Heal(.45f); r.flats = 0; AudioMan.UI("health"); G.Leave(); }, true, 34, TextAnchor.MiddleLeft)); float y = -366;
            for (int i = 0; i < GameTuning.Guns; i++) { if (r.weapons[i] == 0 || r.weapons[i] >= 4) continue; int k = i; Steel.Btn(page, "TUNE " + GameTuning.I.weapons[i].name + ": LEVEL " + r.weapons[i] + " TO " + (r.weapons[i] + 1), Kit.TL, new Vector2(110, y), new Vector2(760, 78), () => { r.weapons[k]++; AudioMan.UI("pickup"); G.Leave(); }, false, 34, TextAnchor.MiddleLeft); y -= 96; }
        }

        public void Event(RoadEvent e)
        {
            New(null, .8f); var r = G.run; SteelHeader(page, e.title); RunStrip(); Kit.Txt(page, e.text, 38, Kit.Paper, Kit.TL, new Vector2(114, -210), new Vector2(1150, 170), TextAnchor.UpperLeft); float y = -410; Button f = null;
            foreach (var c in e.choices) { var k = c; var b = Steel.Btn(page, c.label, Kit.TL, new Vector2(110, y), new Vector2(1000, 78), () => Outcome(e.title, k.act(r, r.Rng(700))), false, 32, TextAnchor.MiddleLeft); b.interactable = c.can == null || c.can(r); if (b.interactable && f == null) f = b; y -= 92; } Focus(f);
        }
        public void Result(string title, string text) { Outcome(title, text); }
        void Outcome(string title, string text) { New(null, .8f); SteelHeader(page, title); RunStrip(); Kit.Txt(page, text, 40, Kit.Paper, Kit.TL, new Vector2(114, -210), new Vector2(1150, 220), TextAnchor.UpperLeft); Focus(Steel.Btn(page, "DRIVE ON", Kit.TL, new Vector2(110, -450), new Vector2(400, 78), G.Leave, true)); }

        /// <summary>Anything unlocked since the last results screen.</summary>
        void NewGuns(float x, float y) { foreach (var g in Career.Fresh) { Steel.Glass(page, Kit.TL, new Vector2(x, y), new Vector2(560, 112)); Kit.Img(page, null, Kit.Gold, Kit.TL, new Vector2(x, y), new Vector2(8, 112)); Kit.Img(page, "Icons/weapon_" + (int)g, Color.white, Kit.TL, new Vector2(x + 24, y - 10), new Vector2(122, 92)); Kit.Txt(page, "NEW GUN UNLOCKED", 26, Kit.Gold, Kit.TL, new Vector2(x + 168, y - 12), new Vector2(380, 36), TextAnchor.MiddleLeft, true); Kit.Txt(page, GameTuning.I.weapons[(int)g].name, 42, Kit.Paper, Kit.TL, new Vector2(x + 168, y - 46), new Vector2(380, 54), TextAnchor.MiddleLeft, true); y -= 124; } Career.Fresh.Clear();
            int room = 5; foreach (var i in Loot.Fresh) { bool more = room == 1 && Loot.Fresh.Count > 5; if (room-- <= 0) break; Steel.Glass(page, Kit.TL, new Vector2(x, y), new Vector2(560, 72)); Kit.Img(page, null, i.tint, Kit.TL, new Vector2(x, y), new Vector2(8, 72)); Kit.Txt(page, more ? "AND " + (Loot.Fresh.Count - 4) + " MORE IN THE ARSENAL" : "NEW " + Loot.Label(i.kind) + "   <color=#F5F1E6>" + i.name + "</color>", 28, Kit.Gold, Kit.TL, new Vector2(x + 28, y - 8), new Vector2(520, 56), TextAnchor.MiddleLeft, true); y -= 80; } Loot.Fresh.Clear();
            var nx = Loot.Next(); if (nx != null && room > 0) Kit.Txt(page, "NEXT UNLOCK: <color=#F5F1E6>" + nx.name + "</color>   " + nx.how + "   " + nx.Have + " / " + nx.goal, 27, Kit.Gold, Kit.TL, new Vector2(x + 4, y - 4), new Vector2(560, 72), TextAnchor.UpperLeft); }

        void Controls(Action b)
        {
            New(b, .72f); Header("CONTROLS"); Steel.Glass(page, Kit.TL, new Vector2(70, -176), new Vector2(1380, 688)); string[,] r = { { "Drive / steer", "WASD or arrows", "RT, LT / left stick" }, { "Machine gun", "Left click or J", "RB" }, { "Man the roof gun", "Hold right click or K", "Hold LB" }, { "Aim and fire roof gun", "Mouse, left click", "Right stick, RB" }, { "Fire it while driving (deathmatch)", "V or side mouse button", "D-pad up" }, { "Change weapon", "Z, E, wheel or 1-9", "D-pad left / right" }, { "Drop mine", "F", "Y" }, { "Pour oil or sludge (upgrade)", "Q", "Tap LB" }, { "Light the oil", "T", "Left stick click" }, { "Turbo", "Left shift", "A" }, { "Drift, let go to boost and refill", "Space", "X" }, { "Jump, again in air to flip", "C", "B" }, { "Look back", "R or middle click", "Right stick click" }, { "Pause", "Esc", "Start" } };
            Kit.Txt(page, "Keyboard and mouse", 28, Kit.Amber, Kit.TL, new Vector2(520, -200), new Vector2(480, 40)); Kit.Txt(page, "Gamepad", 28, Kit.Amber, Kit.TL, new Vector2(1000, -200), new Vector2(480, 40));
            int rows = r.GetLength(0); float tall = 564f / rows; for (int i = 0; i < rows; i++) { float y = -240 - i * tall; Kit.Img(page, null, new Color(1, 1, 1, i % 2 == 0 ? .05f : 0), Kit.TL, new Vector2(100, y), new Vector2(1320, tall)); for (int c = 0; c < 3; c++) Kit.Txt(page, r[i, c], 28, Kit.Paper, Kit.TL, new Vector2(c == 0 ? 120 : c == 1 ? 520 : 1000, y), new Vector2(c == 0 ? 390 : 460, tall + 4)); }
            Kit.Txt(page, "Ram with your nose: the plow or spikes hurt most at full speed. You can keep driving while you aim the roof gun.", 28, Steel.Dust, Kit.TL, new Vector2(114, -808), new Vector2(1400, 40)); Focus(Steel.Strip(page, "BACK", "BACK", null, Kit.TR, new Vector2(-28, -17), new Vector2(170, 56), b, 0, false, 32));
        }
        void Settings(Action b)
        {
            New(b, .72f); Header("SETTINGS"); string P(float v) { return Mathf.RoundToInt(v * 100) + "%"; } float S(float v, int s) { v = Mathf.Round(v * 10 + s) / 10; return v > 1.01f ? 0 : v < -.01f ? 1 : v; }
            Button Row(float y, string l, Func<string> val, Action<int> step) { return Option(y, l, val, step, 62); } Focus(Row(-222, "Master volume", () => P(AudioMan.MasterVol), s => AudioMan.MasterVol = S(AudioMan.MasterVol, s))); Row(-290, "Music", () => P(AudioMan.MusicVol), s => AudioMan.MusicVol = S(AudioMan.MusicVol, s)); Row(-358, "Screen shake", () => P(ChaseCamera.ShakeScale), s => ChaseCamera.ShakeScale = S(ChaseCamera.ShakeScale, s)); Row(-426, "Display", () => Screen.fullScreen ? "FULLSCREEN" : "WINDOWED", s => Screen.fullScreen = !Screen.fullScreen); Row(-494, "V-sync", () => QualitySettings.vSyncCount > 0 ? "ON" : "OFF", s => QualitySettings.vSyncCount = QualitySettings.vSyncCount > 0 ? 0 : 1); Row(-562, "Aim speed", () => P(GameInput.AimSpeed), s => GameInput.AimSpeed = Mathf.Clamp(Mathf.Round(GameInput.AimSpeed * 10 + s) / 10, .2f, 3)); Row(-630, "Aim up and down", () => GameInput.InvertY ? "INVERTED" : "NORMAL", s => GameInput.InvertY = !GameInput.InvertY); Row(-698, "Roof gun view", () => GameInput.ToggleTurret ? "TOGGLE" : "HOLD", s => GameInput.ToggleTurret = !GameInput.ToggleTurret); Row(-766, "Slow motion", () => SlowMo.Enabled ? "ON" : "OFF", s => SlowMo.Enabled = !SlowMo.Enabled); Row(-834, "Vibration", () => Haptics.Enabled ? "ON" : "OFF", s => Haptics.Enabled = !Haptics.Enabled); Row(-902, "Graphics", () => Quality.Label, Quality.Step); Steel.Strip(page, "BACK", "BACK", null, Kit.TR, new Vector2(-28, -17), new Vector2(170, 56), b, 0, false, 32);
        }

        public void PauseScreen()
        {
            New(null, .72f); SteelHeader(page, "PAUSED", G.enc ? G.enc.Title + "   ·   " + G.enc.Brief : ""); RunStrip(); Follow(PauseScreen); float y = -270; Button B(string s, Action a, bool p = false) { var b = Steel.Btn(page, s, Kit.TL, new Vector2(110, y), new Vector2(430, 74), a, p, 36, TextAnchor.MiddleLeft); y -= 86; return b; }
            var f = B("RESUME", Resume, true); if (!G.match) B("BUILDS", () => BuildsPage(PauseScreen)); B("CONTROLS", () => Controls(PauseScreen)); B("SETTINGS", () => Settings(PauseScreen)); B("QUIT TO MENU", G.ShowMenu); if (G.match || Net.On) { Focus(f); return; } B("ABANDON RUN", () => { Hide(); G.Abandon(); }); Focus(f); Kit.Txt(page, "Quitting to the menu keeps your run. You restart this fight when you continue.", 28, Kit.Dim, Kit.TL, new Vector2(570, -614), new Vector2(900, 74));
        }
        public void Resume() { Hide(); G.Pause(false); }

        public void Results(bool win, string by)
        {
            New(G.ShowMenu, .78f); var r = G.run; SteelHeader(page, win ? "THE ROAD IS YOURS" : "RUN OVER", win ? "All three bosses wrecked, and Magnus Vance's mech with them." + (r.heat < 5 ? " Heat " + (r.heat + 1) + " unlocked." : "") : (r.finale ? "Final boss" : "Act " + (r.act + 1) + ", stop " + (Mathf.Max(0, r.row) + 1)) + ". Taken out by " + by + ".", 400); ChromeBadge(); RunStrip();
            string[] a = { "Rivals wrecked", r.kills.ToString(), "Fights won", r.fights.ToString(), "Time driving", Mathf.FloorToInt(r.time / 60) + ":" + Mathf.FloorToInt(r.time % 60).ToString("00"), "Chrome earned", "+" + G.chromeEarned }; for (int i = 0; i < 4; i++) { Kit.Txt(page, a[i * 2], 36, Kit.Dim, Kit.TL, new Vector2(114, -260 - i * 60), new Vector2(340, 56)); Kit.Txt(page, a[i * 2 + 1], 48, i == 3 ? Kit.Amber : Kit.Paper, Kit.TL, new Vector2(460, -260 - i * 60), new Vector2(340, 56), TextAnchor.MiddleLeft, true); }
            NewGuns(860, -260); if (Net.On) { RoadOver(); return; } Focus(Steel.Btn(page, "NEW RUN", Kit.TL, new Vector2(110, -540), new Vector2(430, 78), () => { G.ShowMenu(); CarSelect(); }, true)); Steel.Btn(page, "MAIN MENU", Kit.TL, new Vector2(110, -632), new Vector2(430, 78), G.ShowMenu);
            if (Highlights.Count > 0) Steel.Btn(page, "WATCH HIGHLIGHTS", Kit.TL, new Vector2(110, -724), new Vector2(430, 78), () => Highlights.Reel(() => Results(win, by)));
        }
    }

    public class Pulse : MonoBehaviour { void Update() { transform.localScale = Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * 4.5f) * .045f); } }
}
