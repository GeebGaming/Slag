using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CrashCrew
{
    /// <summary>The main menu and the garage. Both lay themselves out again when the window or screen changes shape.</summary>
    public partial class Menu
    {
        /// <summary>True while the car selection screen is up: the camera puts the car in the middle.</summary>
        [NonSerialized] public bool garage;
        Action relayout; Vector2 laid; Rect laidSafe; bool still; Vector2 view;

        Vector2 CanvasSize { get { return ((RectTransform)canvas.transform).rect.size; } }

        /// <summary>The area the page may use: inside phone notches, and never smaller than the layout needs (tiny or very wide windows shrink it instead).</summary>
        RectTransform Body(Action again)
        {
            relayout = again; laid = CanvasSize; laidSafe = Screen.safeArea; var r = Kit.Fill(page, "Body"); float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            Vector2 lo = new Vector2(laidSafe.xMin / sw, laidSafe.yMin / sh), hi = new Vector2(laidSafe.xMax / sw, laidSafe.yMax / sh); if (hi.x <= lo.x || hi.y <= lo.y) { lo = Vector2.zero; hi = Vector2.one; }
            var size = Vector2.Scale(laid, hi - lo); float s = Mathf.Min(1, size.x / 1600, size.y / 930); if (s <= 0) s = 1; view = size / s; r.anchorMin = r.anchorMax = (lo + hi) / 2; r.sizeDelta = view; r.localScale = new Vector3(s, s, 1); return r;
        }
        void Relayout()
        {
            if (relayout == null || (CanvasSize - laid).sqrMagnitude < 4 && Screen.safeArea == laidSafe) return; var es = UnityEngine.EventSystems.EventSystem.current; var on = es ? es.currentSelectedGameObject : null; Again(relayout, on ? on.name : null);
        }
        /// <summary>Rebuilds a page in place: no slide-in, and the same button stays selected.</summary>
        void Again(Action build, string select)
        {
            still = true; try { build(); } finally { still = false; } if (select == null) return; foreach (var b in page.GetComponentsInChildren<Button>()) if (b.name == select && b.interactable) { Focus(b); return; }
        }

        // ---- main menu
        public void Main()
        {
            if (!GameManager.Unlocked(G.car)) PickCar(GameManager.Unlocked(PlayerPrefs.GetInt("lastCar", 0)) ? PlayerPrefs.GetInt("lastCar", 0) : 0); /* a car you only looked at in the garage is not yours to drive */
            New(null); Deck.Fade(page, false, .8f, Vector2.zero, new Vector2(.62f, 1)); Deck.Fade(page, true, .82f, Vector2.zero, new Vector2(1, .55f)); Deck.Layer(page, "Sparks").gameObject.AddComponent<Embers>().raycastTarget = false;
            var body = Body(Main); float w = view.x; var saved = RunState.Load(); var T = GameTuning.I;

            // the name, tilted like a fight poster
            var logo = Kit.Rect(body, "Logo", Kit.TL, new Vector2(78, -30), new Vector2(620, 320)); logo.localRotation = Quaternion.Euler(0, 0, 3.2f);
            Deck.Title(logo, "CRASH", 172, Color.white, Kit.Paper, Kit.TL, new Vector2(0, -6), new Vector2(600, 170), 8); Deck.Title(logo, "CREW", 172, Kit.Gold, Kit.Amber, Kit.TL, new Vector2(64, -160), new Vector2(600, 170), 8);
            Deck.Tape(logo, Kit.TL, new Vector2(8, -330), new Vector2(500, 18), .12f); Deck.Slide(logo, new Vector2(-260, 0), 0, still);

            // the big one
            int car = saved != null ? saved.car : G.car; bool coop = saved != null && saved.coop > 0; string ride = coop ? "SWAT VAN" : T.vehicles[car].name;
            var hero = Deck.Button(body, saved != null ? "CONTINUE" : "NEW RUN", Kit.TL, new Vector2(84, -384), new Vector2(690, 158), saved != null ? (Action)G.Continue : CarSelect, true); var ht = hero.transform; hero.gameObject.AddComponent<Glint>();
            var h1 = Kit.Txt(ht, saved != null ? "CONTINUE" : "NEW RUN", 82, Kit.Paper, Kit.TL, new Vector2(38, -10), new Vector2(420, 92), TextAnchor.MiddleLeft, true); var h2 = Kit.Txt(ht, saved == null ? "3 bosses. One life. Pick your ride." : saved.finale ? "The last fight is waiting" : "Act " + (saved.act + 1) + ", stop " + Mathf.Min(RunState.Rows, saved.row + 2) + "   ·   " + ride + "   ·   Armor " + Mathf.RoundToInt(saved.hp * 100) + "%", 29, Kit.Paper, Kit.TL, new Vector2(34, -104), new Vector2(520, 38), TextAnchor.MiddleLeft);
            Deck.Fx(hero).Ink(h1).Ink(h2); if (!coop) Kit.Img(ht, "Icons/car_" + car, Color.white, new Vector2(1, .5f), new Vector2(34, 22), new Vector2(300, 188)); Deck.Slide(hero, new Vector2(-320, 0), .08f, still);
            Button again = null; if (saved != null) { var n = again = Deck.Button(body, "NEW RUN", Kit.TL, new Vector2(72, -558), new Vector2(400, 76), CarSelect); var nt = Kit.Txt(n.transform, "NEW RUN", 38, Kit.Paper, Kit.LC, new Vector2(38, 0), new Vector2(300, 60), TextAnchor.MiddleLeft, true); Deck.Fx(n).Ink(nt); Deck.Slide(n, new Vector2(-320, 0), .14f, still); }

            // other ways to play, along the bottom
            Loot.Count(out int got, out int of, out int fresh); of += Career.All.Length; foreach (var m in Career.All) if (m.Done) got++;
            var tiles = new List<(string name, string text, string icon, Color tint, Action act)> { ("DEATHMATCH", "Last car rolling wins", "Tex/ui_node_elite", Kit.Red, MatchSetup) };
            if (!Application.isMobilePlatform) tiles.Add(("CO-OP RUN", "Up to 4 players, one van", "Tex/ui_players", Kit.Blue, CoopJoin)); /* one screen, one phone: co-op stays on PC */
            tiles.Add(("DAILY RUN", "Same road for everyone today", "Tex/ui_daily", Kit.Gold, () => { G.heat = 0; G.NewRun(int.Parse(DateTime.UtcNow.ToString("yyyyMMdd")), true); })); tiles.Add(("ARSENAL", got + " of " + of + " unlocked" + (fresh > 0 ? "   ·   " + fresh + " NEW" : ""), "Tex/ui_shells", Kit.Green, () => Arsenal(0, Main)));
            float gap = 22, tw = (w - 168 - gap * (tiles.Count - 1)) / tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i]; var b = Deck.Button(body, t.name, Kit.BL, new Vector2(84 + i * (tw + gap), 78), new Vector2(tw, 176), t.act); var r = b.transform; var bar = Deck.Plate(r, t.tint, Color.Lerp(t.tint, Color.black, .35f), Kit.LC, new Vector2(0, 0), new Vector2(12, 176)); bar.raycastTarget = false;
                var glyph = Kit.Img(r, t.icon, new Color(t.tint.r, t.tint.g, t.tint.b, .95f), Kit.TR, new Vector2(-20, -16), new Vector2(88, 88)); var a1 = Kit.Txt(r, t.name, 46, Kit.Paper, Kit.BL, new Vector2(28, 50), new Vector2(tw - 40, 56), TextAnchor.MiddleLeft, true); var a2 = Kit.Txt(r, t.text, 27, Kit.Dim, Kit.BL, new Vector2(26, 16), new Vector2(tw - 40, 34));
                Deck.Fx(b).Ink(glyph).Ink(a1).Ink(a2); Deck.Slide(b, new Vector2(0, -240), .14f + i * .05f, still);
            }

            // small things, top right
            float x = -60; Chrome(body, ref x); void Mini(string name, string label, Action act) { x -= 16; Deck.Small(body, name, label, Kit.TR, new Vector2(x, -36), new Vector2(150, 68), act); x -= 150; }
            if (Application.platform != RuntimePlatform.WebGLPlayer) Mini("QUIT", "QUIT", Application.Quit); /* a browser tab can't close itself */ Mini("SETTINGS", "SETTINGS", () => Settings(Main)); Mini("CONTROLS", "CONTROLS", () => Controls(Main)); Mini("WATCH INTRO", "INTRO", () => Intro.Play(G.ShowMenu));

            if (again) { var intro = Array.Find(body.GetComponentsInChildren<Button>(), b => b.name == "WATCH INTRO"); hero.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = again, selectOnUp = intro, selectOnRight = intro }; } /* down from CONTINUE goes to NEW RUN, not past it */
            News(); Focus(hero);
        }

        void Chrome(RectTransform body, ref float x)
        {
            var c = Deck.Plate(body, Deck.SteelTop, Deck.SteelBottom, Kit.TR, new Vector2(x, -36), new Vector2(236, 68)); Kit.Img(c.transform, "Tex/ui_nut", Kit.Gold, Kit.LC, new Vector2(20, 0), new Vector2(44, 44)); Kit.Txt(c.transform, GameManager.Chrome.ToString(), 38, Kit.Gold, Kit.LC, new Vector2(74, 0), new Vector2(90, 60), TextAnchor.MiddleLeft, true); Kit.Txt(c.transform, "CHROME", 21, Kit.Dim, new Vector2(1, .5f), new Vector2(-20, 0), new Vector2(80, 60), TextAnchor.MiddleRight, true); x -= 236;
        }

        /// <summary>The broadcast strip along the bottom: your records and the next gun to earn.</summary>
        void News()
        {
            string sep = "     <color=#FF6630>///</color>     ", s = ""; void Add(string k, string v) { s += "<color=#FFAE39>" + k + "</color>  " + v + sep; }
            int best = PlayerPrefs.GetInt("best", 0); if (best > 0) Add("BEST RUN", "ACT " + (best / RunState.Rows + 1) + ", STOP " + (best % RunState.Rows + 1)); int wrecks = Career.Get("wrecks"), bosses = Career.Get("bosses"), clean = Career.Get("clean"); if (wrecks > 0) Add("RIVALS WRECKED", wrecks.ToString()); if (clean > 0) Add("CLEAN KILLS", clean.ToString()); if (bosses > 0) Add("BOSSES BEATEN", bosses.ToString());
            foreach (var m in Career.All) if (!m.Done) { Add("NEXT GUN", GameTuning.I.weapons[(int)m.gun].name + ": " + m.text.ToUpper() + "  (" + m.Have + "/" + m.goal + ")"); break; }
            var nx = Loot.Next(); if (nx != null) Add("NEXT " + Loot.Label(nx.kind), nx.name + ": " + nx.how.ToUpper() + "  (" + nx.Have + "/" + nx.goal + ")");
            for (int i = 0; i < GameTuning.I.vehicles.Length; i++) if (!GameManager.Unlocked(i)) { var d = GameTuning.I.vehicles[i]; if (d.earn != "") { Add("IN THE GARAGE", d.name + ": WIN A RUN TO TAKE IT"); break; } Add("IN THE GARAGE", d.name + (GameManager.Chrome >= d.unlockCost ? " IS READY TO BUY" : " NEEDS " + (d.unlockCost - GameManager.Chrome) + " MORE CHROME")); break; }
            Add("TODAY", "MAGNUS VANCE PRESENTS THE LINK DERBY"); var strip = Deck.Layer(page, "News"); strip.anchorMax = new Vector2(1, 0); strip.pivot = Kit.BC; strip.sizeDelta = new Vector2(0, 46); var back = strip.gameObject.AddComponent<Image>(); back.color = new Color(.015f, .025f, .045f, .94f); back.raycastTarget = false; Ticker.Create(strip, s, 25); var tape = Deck.Tape(page, Kit.BC, new Vector2(0, 46), new Vector2(4000, 6)); tape.name = "News edge";
        }

        // ---- arsenal
        /// <summary>True on the page that shows off boost flames: the car on the stand keeps its exhausts lit.</summary>
        [NonSerialized] public bool flames; static readonly string[] Tabs = { "GUNS", "PAINT", "FLAMES", "TOPPERS", "HEAD STARTS", "CARDS" };
        static readonly string[] TabText = { "Guns you earn turn up in runs and deathmatch. Pick one to start with it.", "Special paint for the car on the stand.", "The color of your boost, on every car.", "Something for the back of your car, or the front.", "One bonus at the start of every run. Not in daily or co-op runs.", "Earned cards join the upgrades you are offered in runs." };

        /// <summary>Everything there is to earn or buy: what it does, how close you are, and a button to fit it. The highlighted one is shown on the car, earned or not.</summary>
        void Arsenal(int tab, Action leave)
        {
            New(leave); showroom = true; flames = tab == 2; Action again = () => Arsenal(tab, leave); Deck.Fade(page, false, .94f, Vector2.zero, new Vector2(.78f, 1)); Deck.Layer(page, "Sparks").gameObject.AddComponent<Embers>().raycastTarget = false; var body = Body(again); int c = G.car; G.ShowCar();
            float x = -60; Chrome(body, ref x); Deck.Small(body, "BACK", "BACK", Kit.TL, new Vector2(64, -36), new Vector2(140, 68), leave); Deck.Title(body, "ARSENAL", 66, Color.white, Kit.Paper, Kit.TL, new Vector2(236, -34), new Vector2(400, 72), 4); Kit.Txt(body, TabText[tab], 25, Kit.Paper, Kit.TL, new Vector2(520, -40), new Vector2(640, 64), TextAnchor.MiddleLeft, false, true);
            Button on = null; float tx = 64; for (int i = 0; i < Tabs.Length; i++) { int k = i; float tw = i == 4 ? 176 : 132; var b = Deck.Small(body, "TAB" + i, Tabs[i], Kit.TL, new Vector2(tx, -122), new Vector2(tw, 50), () => Arsenal(k, leave), 25); tx += tw + 8; if (i == tab) { Deck.Fx(b).Tint(Deck.FireTop, Deck.FireBottom); on = b; } if (i > 0 && Loot.AnyNew((LootKind)(i - 1)) && i != tab) { var dot = Kit.Img(b.transform, "Tex/ui_disc", Kit.Gold, Kit.TR, new Vector2(2, 4), new Vector2(18, 18)); dot.name = "New"; } }
            float y = -190; if (tab == 0) foreach (var m in Career.All)
                {
                    var w = GameTuning.I.weapons[(int)m.gun]; int g = (int)m.gun; bool fit = m.Done && Career.Starter(c) == g; var b = Row(body, "GUN" + g, y, 100, w.name, w.blurb, Kit.Gold, m.Done, fit, false, m.text, m.Have, m.goal, 0, () => { PlayerPrefs.SetInt("gun" + c, fit ? (int)GameTuning.I.vehicles[c].weapon : g); Again(again, "GUN" + g); }); y -= 108;
                    var ic = Kit.Img(b.transform, "Icons/weapon_" + g, m.Done ? Color.white : new Color(.17f, .22f, .3f, 1), Kit.LC, new Vector2(18, 0), new Vector2(104, 78));
                }
            else
            {
                var kind = (LootKind)(tab - 1); var news = new List<string>(); foreach (var i in Loot.All) if (i.kind == kind && i.New) news.Add(i.Key); Loot.Seen(kind);
                foreach (var i in Loot.All)
                {
                    if (i.kind != kind) continue; var it = i; bool card = kind == LootKind.Card, fit = i.Done && !card && (kind == LootKind.Paint ? G.paint == i.id : Loot.Fitted(kind) == i.id);
                    var b = Row(body, i.Key, y, card ? 88 : 60, i.name, card ? Upgrade.Earned[i.id].text : i.text, i.tint, i.Done, fit, news.Contains(i.Key), i.how, i.goal > 0 ? i.Have : 0, i.goal, i.cost, () =>
                    {
                        if (!it.Done) { if (Loot.Buy(it)) { AudioMan.UI("win", .6f); Loot.Seen(it.kind); } else { AudioMan.UI("empty"); return; } } else if (card) return;
                        if (it.kind == LootKind.Paint) { G.paint = it.id; PlayerPrefs.SetInt("paint" + c, it.id); } else Loot.Fit(it.kind, fit ? 0 : it.id); Again(again, it.Key);
                    });
                    if (kind == LootKind.Paint || kind == LootKind.Flame || kind == LootKind.Topper) b.gameObject.AddComponent<OnPick>().act = () => { if (Loot.Try == it) return; Loot.Try = it; if (it.kind != LootKind.Paint) Showroom.Face(it.kind == LootKind.Topper && it.id == 3 ? 205 : 40); G.ShowCar(); };
                    y -= card ? 96 : 66;
                }
            }
            Focus(on);
        }
        /// <summary>One line of the Arsenal: what it is on the left; on the right that you have it, what it costs, or how far along you are.</summary>
        Button Row(Transform p, string key, float y, float h, string name, string text, Color tint, bool done, bool fit, bool fresh, string how, int have, int goal, int cost, Action act)
        {
            const float W = 880; bool gun = key.StartsWith("GUN"), tall = h > 80 && !gun; float L = gun ? 140 : 74; var b = Deck.Button(p, key, Kit.TL, new Vector2(70, y), new Vector2(W, h), act, false, .04f); var fx = Deck.Fx(b); fx.grow = .012f; if (fit) fx.Tint(Color.Lerp(Deck.SteelTop, Kit.Gold, .28f), Color.Lerp(Deck.SteelBottom, Kit.Gold, .16f)); var t = b.transform;
            if (!gun) Deck.Plate(t, Color.Lerp(tint, Color.white, .15f), Color.Lerp(tint, Color.black, .2f), Kit.LC, new Vector2(18, 0), new Vector2(40, 38)); var a1 = Kit.Txt(t, name, gun ? 36 : 28, done ? Kit.Paper : Kit.Dim, Kit.LC, new Vector2(L, tall ? 25 : h * .2f), new Vector2(330, 36), TextAnchor.MiddleLeft, true); var a2 = Kit.Txt(t, text, gun ? 25 : 21, Kit.Dim, Kit.LC, new Vector2(L, tall ? -15 : -h * .24f), new Vector2(gun ? 420 : 450, tall ? 50 : 28)); fx.Ink(a1).Ink(a2); var R = new Vector2(1, .5f);
            if (done) { fx.Ink(Kit.Txt(t, fit ? "FITTED" : fresh ? "NEW" : goal == 0 && cost == 0 ? "" : cost > 0 ? "BOUGHT" : "EARNED", 28, fit || fresh ? Kit.Gold : Kit.Dim, R, new Vector2(-40, 0), new Vector2(200, 40), TextAnchor.MiddleRight, true)); return b; }
            if (cost > 0) { bool rich = GameManager.Chrome >= cost; fx.Ink(Kit.Txt(t, "BUY: " + cost + " CHROME", 28, rich ? Kit.Gold : Kit.Dim, R, new Vector2(-40, rich ? 0 : h * .2f), new Vector2(320, 36), TextAnchor.MiddleRight, true)); if (!rich) fx.Ink(Kit.Txt(t, cost - GameManager.Chrome + " more to go", 21, Kit.Dim, R, new Vector2(-40, -h * .24f), new Vector2(320, 28), TextAnchor.MiddleRight)); return b; }
            fx.Ink(Kit.Txt(t, how, 23, Kit.Paper, R, new Vector2(-40, h * .2f), new Vector2(300, 30), TextAnchor.MiddleRight)); fx.Ink(Kit.Txt(t, have + " / " + goal, 22, Kit.Gold, R, new Vector2(-40, -h * .22f), new Vector2(120, 28), TextAnchor.MiddleRight, true));
            Kit.Img(t, null, new Color(1, 1, 1, .14f), R, new Vector2(-162, -h * .22f), new Vector2(150, 9)); var bar = Kit.Img(t, null, Kit.Amber, R, new Vector2(-312 + 150f * have / goal, -h * .22f), new Vector2(150f * have / goal, 9)); return b;
        }

        // ---- garage
        void PickCar(int k) { G.car = k; G.paint = PlayerPrefs.GetInt("paint" + k, GameTuning.StartPaint(k)); G.ShowCar(); }
        void NextCar(int step, string select) { int n = GameTuning.I.vehicles.Length; PickCar(((G.car + step) % n + n) % n); Again(CarSelect, select); }
        void GarageKeys()
        {
            var kb = Keyboard.current; var pad = Gamepad.current; int step = kb != null && kb.eKey.wasPressedThisFrame || pad != null && pad.rightShoulder.wasPressedThisFrame ? 1 : kb != null && kb.qKey.wasPressedThisFrame || pad != null && pad.leftShoulder.wasPressedThisFrame ? -1 : 0; if (step != 0) { AudioMan.UI("ui_ok", .5f); NextCar(step, "CAR" + ((G.car + step + GameTuning.I.vehicles.Length) % GameTuning.I.vehicles.Length)); }
        }

        void CarSelect()
        {
            New(Main); showroom = garage = true; var hit = Kit.Fill(page, "Turn the car").gameObject; hit.AddComponent<Image>().color = Color.clear; hit.AddComponent<DragSpin>();
            Deck.Fade(page, false, .86f, Vector2.zero, new Vector2(.5f, 1)); Deck.Fade(page, false, .8f, new Vector2(.62f, 0), Vector2.one, true); Deck.Fade(page, true, .85f, Vector2.zero, new Vector2(1, .42f)); Deck.Layer(page, "Sparks").gameObject.AddComponent<Embers>().raycastTarget = false;
            var body = Body(CarSelect); float w = view.x; var T = GameTuning.I; int c = G.car, total = T.vehicles.Length; var d = T.vehicles[c]; bool own = GameManager.Unlocked(c), swap = Career.Exotics().Count > 0; string here = null; Button go;

            // who it is
            float x = -60; Chrome(body, ref x); Deck.Small(body, "BACK", "BACK", Kit.TL, new Vector2(64, -36), new Vector2(140, 68), Main); Kit.Txt(body, "CHOOSE YOUR RIDE   <color=#FFAE39>" + (c + 1) + " / " + total + "</color>", 32, Kit.Paper, Kit.TL, new Vector2(232, -36), new Vector2(500, 68), TextAnchor.MiddleLeft, true, true);
            var left = Kit.Rect(body, "Left", Kit.TL, new Vector2(60, -112), new Vector2(600, 600)); Deck.Title(left, d.name, 124, Color.white, Kit.Paper, Kit.TL, new Vector2(0, 0), new Vector2(600, 130), 6);
            var tag = Deck.Plate(left, Deck.FireTop, Deck.FireBottom, Kit.TL, new Vector2(4, -140), new Vector2(60, 42)); var tagT = Kit.Txt(tag.transform, d.role.ToUpper(), 27, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(400, 42), TextAnchor.MiddleCenter, true); tag.rectTransform.sizeDelta = new Vector2(tagT.preferredWidth + 44, 42);
            Kit.Txt(left, d.blurb, 29, Kit.Paper, Kit.TL, new Vector2(2, -192), new Vector2(540, 74), TextAnchor.UpperLeft, false, true);
            string[] names = { "ARMOR", "SPEED", "HANDLING", "RAMMING" }; float[] vals = { d.armor / 330, (d.topSpeed - 20) / 24, (d.turn - 1.2f) / 1.9f, d.ram * Mathf.Sqrt(d.mass / 1500) / 2.5f };
            for (int i = 0; i < 4; i++) { float y = -284 - i * 48; Kit.Img(left, "Tex/ui_stat" + i, Kit.Gold, Kit.TL, new Vector2(2, y), new Vector2(34, 34)); Kit.Txt(left, names[i], 27, Kit.Paper, Kit.TL, new Vector2(50, y), new Vector2(140, 34), TextAnchor.MiddleLeft, true, true); StatBar.Create(left, i, vals[i], new Vector2(188, y - 5), 350); }
            if (d.perkText != "") { int k = d.perkText.IndexOf(':'); var p = Deck.Plate(left, Deck.SteelTop, Deck.SteelBottom, Kit.TL, new Vector2(0, -482), new Vector2(548, 112), .06f); Deck.Plate(p.transform, Kit.Gold, Kit.Amber, Kit.LC, Vector2.zero, new Vector2(8, 112), .06f); Kit.Txt(p.transform, k > 0 ? d.perkText.Substring(0, k) : "PERK", 27, Kit.Gold, Kit.TL, new Vector2(26, -8), new Vector2(500, 34), TextAnchor.MiddleLeft, true); string perk = d.perkText.Substring(k + 1).Trim(); Kit.Txt(p.transform, char.ToUpper(perk[0]) + perk.Substring(1), 24, Kit.Paper, Kit.TL, new Vector2(24, -44), new Vector2(506, 62), TextAnchor.UpperLeft); }
            Deck.Slide(left, new Vector2(-260, 0), 0, still);

            // what you can change
            var right = Kit.Rect(body, "Right", Kit.TR, new Vector2(-60, -124), new Vector2(410, 600)); int gun = Career.Starter(c); var gd = T.weapons[gun]; var gp = Deck.Plate(right, Deck.SteelTop, Deck.SteelBottom, Kit.TL, Vector2.zero, new Vector2(410, 196), .04f); var gt = gp.transform;
            Kit.Txt(gt, "STARTING GUN", 23, Kit.Gold, Kit.TL, new Vector2(24, -10), new Vector2(250, 30), TextAnchor.MiddleLeft, true); Kit.Img(gt, "Icons/weapon_" + gun, Color.white, Kit.TL, new Vector2(16, -44), new Vector2(136, 102)); Kit.Txt(gt, gd.name, 36, Kit.Paper, Kit.TL, new Vector2(160, -42), new Vector2(240, 44), TextAnchor.MiddleLeft, true); Kit.Txt(gt, gd.blurb, 24, Kit.Dim, Kit.TL, new Vector2(160, -88), new Vector2(232, 90), TextAnchor.UpperLeft);
            if (swap) Deck.Small(right, "SWAP GUN", "SWAP", Kit.TR, new Vector2(-10, 14), new Vector2(116, 60), () => { Career.NextStarter(c); G.ShowCar(); Again(CarSelect, "SWAP GUN"); }, 26); float ry = -210;
            if (c < PackModel.Kit.Length) { bool dl = GameManager.MyKit(c) >= 0; var b = Deck.Button(right, "BODY", Kit.TL, new Vector2(0, ry), new Vector2(410, 66), () => { PlayerPrefs.SetInt("kit" + c, dl ? 0 : 1); G.ShowCar(); Again(CarSelect, "BODY"); }, false, .06f); var b1 = Kit.Txt(b.transform, "BODY", 26, Kit.Gold, Kit.LC, new Vector2(24, 0), new Vector2(120, 60), TextAnchor.MiddleLeft, true); var b2 = Kit.Txt(b.transform, dl ? "DEADLOCK" : "ORIGINAL", 30, Kit.Paper, new Vector2(1, .5f), new Vector2(-24, 0), new Vector2(230, 60), TextAnchor.MiddleRight, true); Deck.Fx(b).Ink(b1).Ink(b2); ry -= 80; }
            { var b = Deck.Button(right, "STYLE", Kit.TL, new Vector2(0, ry), new Vector2(410, 66), () => Arsenal(1, () => { G.ShowCar(); CarSelect(); }), false, .06f); var b1 = Kit.Txt(b.transform, "STYLE", 26, Kit.Gold, Kit.LC, new Vector2(24, 0), new Vector2(120, 60), TextAnchor.MiddleLeft, true); var b2 = Kit.Txt(b.transform, "FLAMES, TOPPERS +", 27, Kit.Paper, new Vector2(1, .5f), new Vector2(-24, 0), new Vector2(260, 60), TextAnchor.MiddleRight, true); Deck.Fx(b).Ink(b1).Ink(b2); ry -= 80; }
            Kit.Txt(right, G.paint < GameTuning.Paints.Length ? "PAINT" : "PAINT   " + Loot.Find(LootKind.Paint, G.paint)?.name, 26, Kit.Gold, Kit.TL, new Vector2(8, ry), new Vector2(390, 32), TextAnchor.MiddleLeft, true, true); ry -= 38;
            for (int i = 0; i < GameTuning.Paints.Length; i++)
            {
                int k = i; var pos = new Vector2(i % 5 * 82, ry - i / 5 * 62); if (i == G.paint) Deck.Plate(right, Kit.Gold, Kit.Gold, Kit.TL, pos + new Vector2(-6, 6), new Vector2(86, 66)); var col = GameTuning.Paints[i];
                var b = Deck.Button(right, "PAINT" + i, Kit.TL, pos, new Vector2(74, 54), () => { G.paint = k; PlayerPrefs.SetInt("paint" + c, k); G.ShowCar(); Again(CarSelect, "PAINT" + k); }); var fx = Deck.Fx(b); fx.Tint(Color.Lerp(col, Color.white, .12f), Color.Lerp(col, Color.black, .22f)); fx.hotTop = Color.Lerp(col, Color.white, .6f); fx.hotBottom = col; fx.grow = .12f;
            }
            ry -= 138; int mh = GameManager.MaxHeat; G.heat = Mathf.Min(G.heat, mh);
            if (mh > 0) { Kit.Txt(right, "HEAT " + G.heat, 32, G.heat > 0 ? Kit.Amber : Kit.Paper, Kit.TL, new Vector2(84, ry), new Vector2(240, 34), TextAnchor.MiddleCenter, true, true); Kit.Txt(right, G.heat > 0 ? "Tougher gang, +" + G.heat * 20 + "% chrome" : "Normal", 23, Kit.Dim, Kit.TL, new Vector2(74, ry - 36), new Vector2(262, 30), TextAnchor.MiddleCenter); Deck.Small(right, "HEAT-", "<", Kit.TL, new Vector2(0, ry), new Vector2(74, 66), () => { G.heat = Mathf.Max(0, G.heat - 1); Again(CarSelect, "HEAT-"); }, 34); Deck.Small(right, "HEAT+", ">", Kit.TL, new Vector2(336, ry), new Vector2(74, 66), () => { G.heat = Mathf.Min(mh, G.heat + 1); Again(CarSelect, "HEAT+"); }, 34); }
            Deck.Slide(right, new Vector2(260, 0), .06f, still);

            // flip through them
            float mid = (620 + w - 480) / 2 - w / 2, reach = Mathf.Min(430, (w - 1100) / 2 - 62), arrowY = reach < 290 ? -.17f * view.y : 10; /* on squarer screens the arrows drop below the car */
            for (int s = -1; s <= 1; s += 2) { int step = s; string n = s < 0 ? "PREVIOUS CAR" : "NEXT CAR"; var b = Deck.Button(body, n, Kit.CC, new Vector2(mid + s * reach, arrowY), new Vector2(72, 116), () => NextCar(step, n)); var g = Kit.Img(b.transform, "Tex/ui_chevron", Kit.Paper, Kit.CC, new Vector2(0, 0), new Vector2(54, 54)); if (s < 0) g.rectTransform.localScale = new Vector3(-1, 1, 1); Deck.Fx(b).Ink(g); Deck.Slide(b, new Vector2(s * -60, 0), .16f, still); }

            // every car, and the way out
            float gw = 392, sw = (w - 128 - gw - 26 - 8 * (total - 1)) / total; var strip = Kit.Rect(body, "Cars", Kit.BL, new Vector2(64, 40), new Vector2(100, 140));
            for (int i = 0; i < total; i++)
            {
                int k = i; bool u = GameManager.Unlocked(i); var b = Deck.Button(strip, "CAR" + i, Kit.BL, new Vector2(i * (sw + 8), 0), new Vector2(sw, 140), () => { PickCar(k); Again(CarSelect, "CAR" + k); }); var fx = Deck.Fx(b); if (i == c) { fx.Tint(Deck.FireTop, Deck.FireBottom); here = b.name; }
                float iw = Mathf.Min(sw + 6, 164); Kit.Img(b.transform, "Icons/car_" + i, u ? Color.white : new Color(.2f, .26f, .36f, .8f), Kit.CC, new Vector2(0, 14), new Vector2(iw, iw * .625f));
                if (u) fx.Ink(Kit.Txt(b.transform, T.vehicles[i].name, 21, i == c ? Kit.Paper : Kit.Dim, Kit.BC, new Vector2(-6, 6), new Vector2(sw, 28), TextAnchor.MiddleCenter, true)); else { fx.Ink(Kit.Img(b.transform, "Tex/ui_padlock", Kit.Gold, Kit.CC, new Vector2(0, 16), new Vector2(44, 44))); fx.Ink(Kit.Txt(b.transform, T.vehicles[i].earn != "" ? "WIN" : T.vehicles[i].unlockCost.ToString(), 24, Kit.Gold, Kit.BC, new Vector2(-6, 6), new Vector2(sw, 28), TextAnchor.MiddleCenter, true)); }
            }
            Deck.Slide(strip, new Vector2(0, -220), .1f, still); bool prize = d.earn != "", rich = !prize && GameManager.Chrome >= d.unlockCost;
            go = Deck.Button(body, own ? "START RUN" : "UNLOCK", Kit.BR, new Vector2(-64, 40), new Vector2(gw, 140), () => { if (own) G.NewRun(UnityEngine.Random.Range(1, 99999999), false); else if (GameManager.Buy(c)) { AudioMan.UI("win", .6f); Again(CarSelect, "START RUN"); } }, true); go.interactable = own || rich;
            var g1 = Kit.Txt(go.transform, own ? "START RUN" : rich ? "UNLOCK" : "LOCKED", 66, Kit.Paper, Kit.TC, new Vector2(4, -10), new Vector2(gw - 30, 80), TextAnchor.MiddleCenter, true); var g2 = Kit.Txt(go.transform, own ? (G.heat > 0 ? "Heat " + G.heat + ", +" + G.heat * 20 + "% chrome" : "3 bosses. One life.") : prize ? "Win a run to take it" : rich ? "Costs " + d.unlockCost + " chrome" : "Needs " + (d.unlockCost - GameManager.Chrome) + " more chrome", 27, Kit.Paper, Kit.BC, new Vector2(-6, 14), new Vector2(gw - 30, 34), TextAnchor.MiddleCenter); Deck.Fx(go).Ink(g1).Ink(g2); if (go.interactable) go.gameObject.AddComponent<Glint>(); Deck.Slide(go, new Vector2(300, 0), .16f, still);
            foreach (var b in strip.GetComponentsInChildren<Button>()) if (b.name == here && !go.interactable) { Focus(b); return; } Focus(go);
        }
    }

    /// <summary>Runs something when a button is highlighted, by mouse, keys or controller.</summary>
    public class OnPick : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler { public Action act; public void OnSelect(UnityEngine.EventSystems.BaseEventData e) { act(); } }

    /// <summary>A slow glint across the main button, so the eye lands on it first.</summary>
    public class Glint : MonoBehaviour
    {
        RectTransform r; Image i; float w;
        void Start()
        {
            var me = (RectTransform)transform; w = me.rect.width; float h = me.rect.height; i = Deck.Plate(me, Color.white, Color.white, Kit.LC, Vector2.zero, new Vector2(46, h - 4), Deck.Lean); r = i.rectTransform; r.SetAsFirstSibling(); i.color = Color.clear;
        }
        void Update() { float u = Mathf.Repeat(Time.unscaledTime * .32f, 1) / .3f; bool on = u < 1; i.color = new Color(1, 1, 1, on ? Mathf.Sin(u * Mathf.PI) * .28f : 0); if (on) r.anchoredPosition = new Vector2(Mathf.Lerp(8, w - 54, u), 0); }
    }
}
