using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SlagBowl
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
        static bool hung;
        public void Main()
        {
            if (!GameManager.Unlocked(G.car)) PickCar(GameManager.Unlocked(PlayerPrefs.GetInt("lastCar", 0)) ? PlayerPrefs.GetInt("lastCar", 0) : 0); /* a car you only looked at in the garage is not yours to drive */
            New(null); if (LiveDerby) { Deck.Fade(page, false, .72f, Vector2.zero, new Vector2(.55f, 1)); Deck.Fade(page, true, .86f, Vector2.zero, new Vector2(1, .42f)); Deck.Layer(page, "Sparks").gameObject.AddComponent<Embers>().raycastTarget = false; }
            var body = Body(Main); float w = view.x; var saved = RunState.Load(); var T = GameTuning.I; bool drop = Fresh && !hung; hung |= Fresh; /* the crane lets everything down once, when the game starts */ float k = Mathf.Clamp((view.y - BeamH - 172) / 812, .7f, 1.1f);

            // the name, and below it the big one: your own car over a torn door
            var side = Kit.Rect(body, "Left", Kit.TL, new Vector2(16, -BeamH), new Vector2(10, 10)); side.localScale = new Vector3(k, k, 1); Letters(side, "slag", 0, new Vector2(296, 0), new Vector2(0, -132), 590, new Vector2(0, .165f), -.23f, .235f, drop); Letters(side, "bowl", 1, new Vector2(420, 0), new Vector2(0, -338), 590, new Vector2(0, .115f), -.243f, .247f, drop);
            int car = saved != null ? saved.car : G.car; bool coop = saved != null && saved.coop > 0; var def = coop ? Coop.VanDef : T.vehicles[car]; string ride = coop ? "SWAT VAN" : def.name, main = saved != null ? "CONTINUE" : "NEW RUN";
            string id = coop ? PartMesh.Ride(def, Color.black, PackModel.Kit[5], -1) : PartMesh.Ride(def, GameTuning.Paint(PlayerPrefs.GetInt("paint" + car, GameTuning.StartPaint(car))), GameManager.MyKit(car), Career.Starter(car));
            var hh = Thing(side, main, 2, new Vector2(368, -446), new Vector2(620, 262), id, 410, new Vector2(206, -98), "hud_sign", new Vector2(668, 272), new Vector2(0, -128), saved != null ? (Action)G.Continue : CarSelect); hh.calm = .6f; hh.shine = .3f; /* on black a big glow turns into a brown cloud */ hh.partIdle = .95f; hh.idle = .92f; hh.transform.SetAsFirstSibling(); /* its chains come down behind the name */ var hero = hh.GetComponent<Button>(); var ht = hh.panel;
            Steel.Paint(ht, main, 82, Kit.Paper, Kit.CC, new Vector2(-116, 26), new Vector2(330, 96), TextAnchor.MiddleLeft); Steel.Paint(ht, saved == null ? "3 BOSSES. ONE LIFE." : saved.finale ? "THE LAST FIGHT IS WAITING" : "ACT " + (saved.act + 1) + ", STOP " + Mathf.Min(RunState.Rows, saved.row + 2) + "   " + ride, 27, Kit.Gold, Kit.CC, new Vector2(-116, -34), new Vector2(330, 34), TextAnchor.MiddleLeft); Steel.Paint(ht, saved == null ? "PICK YOUR RIDE" : "ARMOR " + Mathf.RoundToInt(saved.hp * 100) + "%", 25, Steel.Dust, Kit.CC, new Vector2(-116, -68), new Vector2(330, 32), TextAnchor.MiddleLeft);
            if (drop) hh.Drop(.26f); Button again = null; if (saved != null) { var lower = Kit.Rect(side, "Again", Kit.TL, Vector2.zero, new Vector2(10, 10)); lower.SetSiblingIndex(hh.transform.GetSiblingIndex()); again = Steel.Strip(lower, "NEW RUN", "NEW RUN", null, Kit.TL, new Vector2(112, -722), new Vector2(380, 74), CarSelect, 0, false, 40); foreach (int s in new[] { -1, 1 }) Chain(lower, new Vector2(302 + s * 150, -690), new Vector2(302 + s * 158, -742), 22).transform.SetAsFirstSibling(); if (drop) Deck.Slide(lower, new Vector2(0, 900), .5f, false); }

            // other ways to play, each hanging as its own thing
            Loot.Count(out int got, out int of, out int fresh); of += Career.All.Length; foreach (var m in Career.All) if (m.Done) got++;
            var tiles = new List<(string name, string text, string part, string art, Action act)> { ("DEATHMATCH", "Last car rolling wins", "skull", "menu_tag0", MatchSetup) };
            if (!Application.isMobilePlatform) tiles.Add(("CO-OP RUN", "Up to 4 players, one van", PartMesh.Ride(Coop.VanDef, Color.black, PackModel.Kit[5], -1), "menu_tag1", CoopJoin)); /* one screen, one phone: co-op stays on PC */
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) tiles.Add(("ONLINE", "Co-op or versus, 2 to 4 players", "tracer", "menu_tag3", () => OnlinePage())); tiles.Add(("DAILY RUN", "Same road for everyone today", "clock", "menu_tag2", () => { G.heat = 0; G.NewRun(int.Parse(DateTime.UtcNow.ToString("yyyyMMdd")), true); })); tiles.Add(("ARSENAL", got + " of " + of + " unlocked", "ammo", "menu_tag3", () => Arsenal(0, Main)));
            float x0 = 16 + 716 * k, deep = view.y - BeamH - 178; bool two = tiles.Count >= 4 && (w - 20 - x0) / tiles.Count < 222; /* on squarer screens: two rows of two, the lower ones on longer chains */ int cols = two ? (tiles.Count + 1) / 2 : tiles.Count; float step = Mathf.Min(two ? 400 : 330, (w - 20 - x0) / cols), z = Mathf.Min(1.12f, Mathf.Min(step / 292, two ? deep / 930 : 9)); x0 += (w - 20 - x0 - step * cols) / 2; float[] low = two ? cols == 3 ? new float[] { 10, 50, 20, 504, 508 } : new float[] { 10, 50, 462, 502 } : new float[] { 96, 214, 132, 246, 160 }; float slack = two ? z : Mathf.Clamp01((view.y - BeamH - 190 - 470 * z) / 250); var row = Kit.Rect(body, "Things", Kit.TL, new Vector2(0, -BeamH), new Vector2(10, 10)); row.localScale = new Vector3(z, z, 1);
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i]; bool van = t.name == "CO-OP RUN"; var h = Thing(row, t.name, i + 3, new Vector2((x0 + (i % cols + (two && i >= cols && tiles.Count % 2 == 1 ? 1 : .5f)) * step) / z, -low[i] * slack / z), new Vector2(284, 452), t.part, van ? 300 : 286, new Vector2(0, van ? -150 : -160), t.art, new Vector2(306, 158), new Vector2(0, -330), t.act); h.idle = .92f; h.partIdle = .9f; h.calm = .8f; if (two && i >= cols) h.transform.SetSiblingIndex(i - cols); /* its chain passes behind the upper ones */ if (drop) h.Drop(.36f + i * .1f);
                Steel.Paint(h.panel, t.name, 41, Kit.Paper, Kit.CC, new Vector2(0, 14), new Vector2(222, 50)); Steel.Para(h.panel, t.text, 22, 16, District.Rgb(0xE9E2D4), Kit.CC, new Vector2(0, -28), new Vector2(236, 30), TextAnchor.MiddleCenter);
                if (t.name == "ARSENAL" && fresh > 0) { var cap = Kit.Rect(h.panel, "New", Kit.CC, new Vector2(122, 66), new Vector2(74, 74)); Kit.Img(cap, "Tex/menu_capring", Color.white, Kit.CC, Vector2.zero, new Vector2(86, 86)); Kit.Img(cap, "Tex/menu_capw", Kit.Amber, Kit.CC, Vector2.zero, new Vector2(86, 86)); Steel.Paint(cap, fresh + "\nNEW", 21, Kit.Paper, Kit.CC, Vector2.zero, new Vector2(60, 60)); }
            }
            float right = 24; void Key(string label, Action act) { Steel.Key(body, label, Kit.BR, new Vector2(-right, 10), 138, act); right += 146; } if (Application.platform != RuntimePlatform.WebGLPlayer) Key("QUIT", Application.Quit); /* a browser tab can't close itself */ Key("SETTINGS", () => Settings(Main)); Key("CONTROLS", () => Controls(Main)); Key("WATCH\nINTRO", () => Intro.Play(G.ShowMenu));
            Records(body, right); Beam(body, "THE LINK DERBY", "Presented by Magnus Vance");
            if (again) { var up = hero.navigation; hero.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = again, selectOnRight = Array.Find(body.GetComponentsInChildren<Button>(), b => b.name == "DEATHMATCH") }; } /* down from CONTINUE goes to NEW RUN, not past it */
            Focus(hero);
        }

        /// <summary>Bottom left: chrome on the same drums as scrap in a fight, your best, and the next thing to earn.</summary>
        void Records(RectTransform body, float right)
        {
            var d = Steel.Dial(body, Kit.BL, new Vector2(22, 8), 150, "menu_bezel"); Steel.Line(d, "CHROME", 20, Kit.Gold, Kit.CC, new Vector2(0, 34), new Vector2(100, 24), TextAnchor.MiddleCenter); int c = GameManager.Chrome, n = Mathf.Max(3, c.ToString().Length); if (n > 5) Steel.Line(d, c.ToString(), 34, Kit.Gold, Kit.CC, new Vector2(0, -6), new Vector2(110, 40), TextAnchor.MiddleCenter); else { float g = Mathf.Min(27, 112f / n); string s = c.ToString().PadLeft(n, '0'); for (int i = 0; i < n; i++) { var q = Kit.Img(d, "Tex/hud_drum", Color.white, Kit.CC, new Vector2((i - (n - 1) / 2f) * g, -6), new Vector2(g - 1.5f, 44)); Kit.Txt(q.transform, s[i].ToString(), n > 4 ? 28 : 33, i >= n - c.ToString().Length ? Kit.Gold : new Color(.44f, .36f, .235f), Kit.CC, Vector2.zero, new Vector2(40, 44), TextAnchor.MiddleCenter, true); } }
            string a = "", b = ""; void Add(string k, string v) { a += (a == "" ? "" : "      ") + "<color=#BDB4A4>" + k + "</color>  " + v; }
            int best = RunState.Best, wrecks = Career.Get("wrecks"), bosses = Career.Get("bosses"); if (best > 0) Add("BEST RUN", "ACT " + (best / RunState.Rows + 1) + ", STOP " + (best % RunState.Rows + 1)); if (wrecks > 0) Add("WRECKED", wrecks.ToString()); if (bosses > 0) Add("BOSSES", bosses.ToString()); if (a == "") a = "LAST CAR ROLLING TAKES IT ALL";
            foreach (var m in Career.All) if (!m.Done) { b = "<color=#FFAE39>NEXT GUN: " + GameTuning.I.weapons[(int)m.gun].name + "</color>   " + m.text + "  (" + m.Have + "/" + m.goal + ")"; break; } if (b == "") { var nx = Loot.Next(); if (nx != null) b = "<color=#FFAE39>NEXT " + Loot.Label(nx.kind) + ": " + nx.name + "</color>   " + nx.how + "  (" + nx.Have + "/" + nx.goal + ")"; }
            float w = view.x - 196 - right - 20; Steel.Paint(body, a, 30, Kit.Paper, Kit.BL, new Vector2(190, 84), new Vector2(w, 40), TextAnchor.MiddleLeft); Steel.Paint(body, b, 26, Kit.Paper, Kit.BL, new Vector2(190, 42), new Vector2(w, 36), TextAnchor.MiddleLeft);
        }

        // ---- arsenal
        /// <summary>True on the page that shows off boost flames: the car on the stand keeps its exhausts lit.</summary>
        [NonSerialized] public bool flames; static readonly string[] Tabs = { "GUNS", "PAINT", "FLAMES", "TOPPERS", "HEAD STARTS", "CARDS" };
        static readonly string[] TabText = { "Guns you earn turn up in runs and deathmatch. Pick one to start with it.", "Special paint for the car on the stand.", "The color of your boost, on every car.", "Something for the back of your car, or the front.", "One bonus at the start of every run. Not in daily or co-op runs.", "Earned cards join the upgrades you are offered in runs." };

        /// <summary>Everything there is to earn or buy: what it does, how close you are, and a button to fit it. The highlighted one is shown on the car, earned or not.</summary>
        void Arsenal(int tab, Action leave)
        {
            New(leave); showroom = true; flames = tab == 2; Action again = () => Arsenal(tab, leave); Deck.Fade(page, false, .94f, Vector2.zero, new Vector2(.78f, 1)); Deck.Layer(page, "Sparks").gameObject.AddComponent<Embers>().raycastTarget = false; var body = Body(again); int c = G.car; G.ShowCar();
            Steel.Paint(body, TabText[tab], 26, Kit.Paper, Kit.TL, new Vector2(70, -102), new Vector2(880, 36), TextAnchor.MiddleLeft);
            Button on = null; float tx = 70; for (int i = 0; i < Tabs.Length; i++) { int k = i; float tw = i == 4 ? 180 : 132; var b = Steel.Strip(body, "TAB" + i, Tabs[i], null, Kit.TL, new Vector2(tx, -142), new Vector2(tw, 46), () => Arsenal(k, leave), i % 3, i == tab, 27); tx += tw + 8; if (i == tab) on = b; if (i > 0 && Loot.AnyNew((LootKind)(i - 1)) && i != tab) { var dot = Kit.Img(b.transform, "Tex/ui_disc", Kit.Gold, Kit.TR, new Vector2(2, 4), new Vector2(18, 18)); dot.name = "New"; } }
            Beam(body, "ARSENAL", "Earn it, then bolt it on", 520); BeamEnd(body, leave);
            float y = -204; if (tab == 0) foreach (var m in Career.All)
                {
                    var w = GameTuning.I.weapons[(int)m.gun]; int g = (int)m.gun; bool fit = m.Done && Career.Starter(c) == g; var b = Row(body, "GUN" + g, y, 100, w.name, w.blurb, Kit.Gold, m.Done, fit, false, m.text, m.Have, m.goal, 0, () => { PlayerPrefs.SetInt("gun" + c, fit ? (int)GameTuning.I.vehicles[c].weapon : g); Again(again, "GUN" + g); }); y -= 108;
                    var pv = PartView.Make(b.transform, "gun" + g, Vector2.zero, 128); var pr = (RectTransform)pv.transform; pr.anchorMin = pr.anchorMax = Kit.LC; pr.anchoredPosition = new Vector2(76, 0); pv.yaw = -20; pv.lit = m.Done ? 1.05f : .16f; pv.Draw();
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
            const float W = 880; bool gun = key.StartsWith("GUN"), tall = h > 80 && !gun; float L = gun ? 140 : 74; var b = Steel.Slab(p, key, Kit.TL, new Vector2(70, y), new Vector2(W, h), act); var fx = Deck.Fx(b); fx.grow = .012f; if (fit) fx.Tint(Steel.GoTop, Steel.GoBottom); var t = b.transform;
            if (!gun) { Kit.Img(t, "Tex/menu_capring", Color.white, Kit.LC, new Vector2(12, 0), new Vector2(56, 56)); Kit.Img(t, "Tex/menu_capw", tint, Kit.LC, new Vector2(12, 0), new Vector2(56, 56)); } var a1 = Kit.Txt(t, name, gun ? 36 : 28, done ? Kit.Paper : Steel.Dust, Kit.LC, new Vector2(L, tall ? 25 : h * .2f), new Vector2(330, 36), TextAnchor.MiddleLeft, true); var a2 = Kit.Txt(t, text, gun ? 25 : 21, Steel.Dust, Kit.LC, new Vector2(L, tall ? -15 : -h * .24f), new Vector2(gun ? 420 : 450, tall ? 50 : 28)); fx.Ink(a1).Ink(a2); var R = new Vector2(1, .5f);
            if (done) { fx.Ink(Kit.Txt(t, fit ? "FITTED" : fresh ? "NEW" : goal == 0 && cost == 0 ? "" : cost > 0 ? "BOUGHT" : "EARNED", 28, fit || fresh ? Kit.Gold : Steel.Dust, R, new Vector2(-40, 0), new Vector2(200, 40), TextAnchor.MiddleRight, true)); return b; }
            if (cost > 0) { bool rich = GameManager.Chrome >= cost; fx.Ink(Kit.Txt(t, "BUY: " + cost + " CHROME", 28, rich ? Kit.Gold : Steel.Dust, R, new Vector2(-40, rich ? 0 : h * .2f), new Vector2(320, 36), TextAnchor.MiddleRight, true)); if (!rich) fx.Ink(Kit.Txt(t, cost - GameManager.Chrome + " more to go", 21, Steel.Dust, R, new Vector2(-40, -h * .24f), new Vector2(320, 28), TextAnchor.MiddleRight)); return b; }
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
            Action home = Net.On ? (Action)FromGarage : Main; New(home); showroom = garage = true; var hit = Kit.Fill(page, "Turn the car").gameObject; hit.AddComponent<Image>().color = Color.clear; hit.AddComponent<DragSpin>();
            Deck.Fade(page, false, .7f, Vector2.zero, new Vector2(.45f, 1)); Deck.Fade(page, false, .7f, new Vector2(.66f, 0), Vector2.one, true); Deck.Fade(page, true, .88f, Vector2.zero, new Vector2(1, .34f)); Deck.Layer(page, "Sparks").gameObject.AddComponent<Embers>().raycastTarget = false;
            var body = Body(CarSelect); float w = view.x; var T = GameTuning.I; int c = G.car, total = T.vehicles.Length; var d = T.vehicles[c]; bool own = GameManager.Unlocked(c), swap = Career.Exotics().Count > 0; string here = null; float k = Mathf.Clamp((view.y - BeamH - 178) / 790, .7f, 1.05f); Color cream = District.Rgb(0xE9E2D4);

            // who it is, painted on a door, and what is special about it on a plate chained below
            var left = Kit.Rect(body, "Left", Kit.TL, new Vector2(14, -BeamH), new Vector2(10, 10)); left.localScale = new Vector3(k, k, 1); var h = Thing(left, "About", c, new Vector2(306, 0), new Vector2(10, 10), null, 0, Vector2.zero, "menu_panel2", new Vector2(640, 520), new Vector2(0, -270), null, .27f, .37f); var t = h.panel;
            if (d.perkText != "") { int q = d.perkText.IndexOf(':'); foreach (int s in new[] { -1, 1 }) Chain(h.sling, new Vector2(s * 130, -480), new Vector2(s * 136, -556), 24); var p = Kit.Img(h.sling, "Tex/menu_tag2", new Color(.95f, .95f, .95f), Kit.CC, new Vector2(0, -626), new Vector2(520, 226)).transform; string perk = d.perkText.Substring(q + 1).Trim(); Steel.Paint(p, q > 0 ? d.perkText.Substring(0, q) : "PERK", 32, Kit.Gold, Kit.CC, new Vector2(0, 42), new Vector2(400, 38)); Steel.Para(p, char.ToUpper(perk[0]) + perk.Substring(1), 25, 18, cream, Kit.CC, new Vector2(0, -22), new Vector2(414, 82), TextAnchor.MiddleCenter); }
            Steel.Paint(t, d.name, 78, Kit.Paper, Kit.CC, new Vector2(0, 124), new Vector2(440, 84)); Steel.Paint(t, d.role.ToUpper(), 27, Kit.Gold, Kit.CC, new Vector2(0, 74), new Vector2(440, 32)); Steel.Para(t, d.blurb, 25, 18, cream, Kit.CC, new Vector2(0, 22), new Vector2(430, 64), TextAnchor.MiddleCenter);
            string[] names = { "ARMOR", "SPEED", "HANDLING", "RAMMING" }; float[] vals = { d.armor / 330, (d.topSpeed - 20) / 24, (d.turn - 1.2f) / 1.9f, d.ram * Mathf.Sqrt(d.mass / 1500) / 2.5f };
            for (int i = 0; i < 4; i++) { float y = -34 - i * 37; Steel.Paint(t, names[i], 26, Steel.Dust, Kit.CC, new Vector2(-152, y), new Vector2(130, 32), TextAnchor.MiddleLeft); StatBar.Create(t, i, vals[i], new Vector2(-72, y), 290); }
            if (Fresh) h.Drop(.02f); else h.Shove(.02f, c % 2 == 0 ? .22f : -.22f);

            // what you can change: the gun hangs there itself
            int mh = own && !Net.On ? GameManager.MaxHeat : 0; float tall = 354 + 62 * ((swap ? 1 : 0) + (c < PackModel.Kit.Length ? 1 : 0) + 1) + (G.paint >= GameTuning.Paints.Length ? 28 : 0) + (mh > 0 ? 218 : own ? 146 : 186), rk = Mathf.Min(k, (view.y - BeamH - 222) / tall); /* it all has to end above START RUN */ var right = Kit.Rect(body, "Right", Kit.TR, new Vector2(-20 - 400 * rk, -BeamH), new Vector2(10, 10)); right.pivot = Kit.TL; right.localScale = new Vector3(rk, rk, 1); int gun = Career.Starter(c); var gd = T.weapons[gun]; var g0 = Thing(right, "Gun", c + 1, new Vector2(200, 0), new Vector2(10, 10), "gun" + gun, 270, new Vector2(0, -112), "menu_tag3", new Vector2(430, 184), new Vector2(0, -242), null); g0.partIdle = 1.05f;
            Steel.Paint(g0.panel, gd.name, 38, Kit.Paper, Kit.CC, new Vector2(0, 28), new Vector2(320, 44)); Steel.Para(g0.panel, gd.blurb, 23, 16, cream, Kit.CC, new Vector2(0, -26), new Vector2(330, 56), TextAnchor.MiddleCenter); if (Fresh) g0.Drop(.12f); float ry = -354;
            if (swap) { Steel.Strip(right, "SWAP GUN", "STARTING GUN", "SWAP", Kit.TL, new Vector2(10, ry), new Vector2(380, 52), () => { Career.NextStarter(c); G.ShowCar(); Again(CarSelect, "SWAP GUN"); }, 1); ry -= 62; }
            if (c < PackModel.Kit.Length) { bool dl = GameManager.MyKit(c) >= 0; Steel.Strip(right, "BODY", "BODY", dl ? "DEADLOCK" : "ORIGINAL", Kit.TL, new Vector2(10, ry), new Vector2(380, 52), () => { PlayerPrefs.SetInt("kit" + c, dl ? 0 : 1); G.ShowCar(); Again(CarSelect, "BODY"); }, 0); ry -= 62; }
            Steel.Strip(right, "STYLE", "STYLE", "FLAMES, TOPPERS", Kit.TL, new Vector2(10, ry), new Vector2(380, 52), () => Arsenal(1, () => { G.ShowCar(); CarSelect(); }), 2); ry -= 62;

            // paint comes in bottle caps
            if (G.paint >= GameTuning.Paints.Length) { Steel.Paint(right, "PAINT: " + Loot.Find(LootKind.Paint, G.paint)?.name, 24, Kit.Gold, Kit.TL, new Vector2(20, ry + 4), new Vector2(360, 28)); ry -= 28; }
            for (int i = 0; i < GameTuning.Paints.Length; i++)
            {
                int q = i; var r = Kit.Rect(right, "PAINT" + i, Kit.TL, new Vector2(8 + i % 5 * 78, ry - i / 5 * 72), new Vector2(70, 66)); Deck.Center(r); var area = r.gameObject.AddComponent<Image>(); area.color = Color.clear; var glow = Kit.Img(r, "Tex/fx_glow", Steel.A(Kit.Gold, 0), Kit.CC, Vector2.zero, new Vector2(150, 150)); if (i == G.paint) Kit.Img(r, "Tex/ui_disc", Kit.Gold, Kit.CC, Vector2.zero, new Vector2(84, 84)); Kit.Img(r, "Tex/menu_capring", Color.white, Kit.CC, Vector2.zero, new Vector2(86, 86)); Kit.Img(r, "Tex/menu_capw", GameTuning.Paints[i], Kit.CC, Vector2.zero, new Vector2(86, 86));
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); G.paint = q; PlayerPrefs.SetInt("paint" + c, q); G.ShowCar(); Again(CarSelect, "PAINT" + q); }); var f = r.gameObject.AddComponent<Lift>(); f.grow = .16f; f.tilt = 1; f.glow = glow; f.glowMost = .9f;
            }
            ry -= 152; G.heat = Mathf.Min(G.heat, GameManager.MaxHeat);
            if (mh > 0) { Steel.Paint(right, "HEAT " + G.heat, 32, G.heat > 0 ? Kit.Amber : Kit.Paper, Kit.TL, new Vector2(80, ry), new Vector2(240, 34)); Steel.Paint(right, G.heat > 0 ? "Tougher gang, +" + G.heat * 20 + "% chrome" : "Normal", 21, Steel.Dust, Kit.TL, new Vector2(74, ry - 34), new Vector2(252, 28)); Steel.Strip(right, "HEAT-", "<", null, Kit.TL, new Vector2(6, ry), new Vector2(64, 58), () => { G.heat = Mathf.Max(0, G.heat - 1); Again(CarSelect, "HEAT-"); }, 0, false, 40); Steel.Strip(right, "HEAT+", ">", null, Kit.TL, new Vector2(330, ry), new Vector2(64, 58), () => { G.heat = Mathf.Min(mh, G.heat + 1); Again(CarSelect, "HEAT+"); }, 0, false, 40); }

            // flip through them
            float a0 = 14 + 612 * k, a1 = w - 30 - 404 * k, mid = (a0 + a1) / 2 - w / 2, reach = Mathf.Min(400, (a1 - a0) / 2 - 60), arrowY = reach < 290 ? -.19f * view.y : 0; /* on squarer screens the arrows drop below the car */
            for (int s = -1; s <= 1; s += 2) { int step = s; string n = s < 0 ? "PREVIOUS CAR" : "NEXT CAR"; var b = Steel.Key(body, " ", Kit.CC, new Vector2(mid + s * reach, arrowY), 96, () => NextCar(step, n)); b.name = n; var g = Kit.Img(b.transform, "Tex/ui_chevron", Kit.Paper, Kit.CC, Vector2.zero, new Vector2(46, 46)); if (s < 0) g.rectTransform.localScale = new Vector3(-1, 1, 1); Deck.Fx(b).Ink(g); }

            // every car, standing on the rail, and the way out
            const float Big = 216; float sw = (w - 28 - Big - 30) / total; var rail = Kit.Rect(body, "Rail", Kit.BL, new Vector2(-300, 8), new Vector2(w - Big + 300, 50)).gameObject.AddComponent<RawImage>(); rail.texture = Assets.Tex("hud_rail"); rail.uvRect = new Rect(0, 0, (w - Big + 300) / 800, 1); rail.raycastTarget = false; var strip = Kit.Rect(body, "Cars", Kit.BL, new Vector2(28, 8), new Vector2(100, 140));
            for (int i = 0; i < total; i++)
            {
                int q = i; bool u = GameManager.Unlocked(i), on = i == c; var r = Kit.Rect(strip, "CAR" + i, Kit.BL, new Vector2(i * sw, 0), new Vector2(sw - 4, 146)); Deck.Center(r); var area = r.gameObject.AddComponent<Image>(); area.color = Color.clear; var glow = Kit.Img(r, "Tex/fx_glow", Steel.A(Kit.Amber, 0), Kit.CC, new Vector2(0, 16), new Vector2(sw * 1.7f, 210)); if (on) { Kit.Img(r, "Tex/fx_glow", Steel.A(Kit.Gold, .55f), Kit.CC, new Vector2(0, 14), new Vector2(sw * 1.6f, 200)); here = r.name; }
                float iw = Mathf.Min(sw * (on ? 1.16f : 1.02f), on ? 190 : 160); var ic = Kit.Img(r, "Icons/car_" + i, u ? on ? Color.white : new Color(.8f, .8f, .8f) : new Color(.16f, .14f, .12f, .95f), Kit.BC, new Vector2(0, on ? 38 : 40), new Vector2(iw, iw * .625f)); var nm = u ? Steel.Paint(r, T.vehicles[i].name, 22, on ? Kit.Gold : Kit.Paper, Kit.BC, new Vector2(0, 11), new Vector2(sw - 14, 28)) : Steel.Paint(r, T.vehicles[i].earn != "" ? "WIN" : T.vehicles[i].unlockCost.ToString(), 24, Kit.Gold, Kit.BC, new Vector2(0, 11), new Vector2(sw - 14, 28)); if (!u) Kit.Img(r, "Tex/ui_padlock", Kit.Gold, Kit.CC, new Vector2(0, 20), new Vector2(40, 40));
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); PickCar(q); Again(CarSelect, "CAR" + q); }); var f = r.gameObject.AddComponent<Lift>(); f.grow = .07f; f.glow = glow; if (u) f.Ink(ic, Color.white); f.Ink(nm, Kit.Gold);
            }
            bool prize = d.earn != "", rich = !prize && GameManager.Chrome >= d.unlockCost; if (!own) Steel.Paint(body, prize ? "Win a run to take it" : rich ? "Costs " + d.unlockCost + " chrome" : "Needs " + (d.unlockCost - GameManager.Chrome) + " more chrome", 26, Kit.Gold, Kit.BR, new Vector2(-14, 226), new Vector2(330, 32), TextAnchor.MiddleRight);
            var go = Steel.Key(body, own ? Net.On ? "TAKE\nTHIS ONE" : "START\nRUN" : rich ? "UNLOCK" : "LOCKED", Kit.BR, new Vector2(-12, 8), Big - 4, () => { if (own && Net.On) FromGarage(); else if (own) G.NewRun(UnityEngine.Random.Range(1, 99999999), false); else if (GameManager.Buy(c)) { AudioMan.UI("win", .6f); Again(CarSelect, "START RUN"); } }, true, own && G.heat > 0 && !Net.On ? "HEAT " + G.heat : null); if (!own) go.name = "UNLOCK"; go.interactable = own || rich;
            Beam(body, "CHOOSE YOUR RIDE", (c + 1) + " / " + total, 520); BeamEnd(body, home);
            foreach (var b in strip.GetComponentsInChildren<Button>()) if (b.name == here && !go.interactable) { Focus(b); return; } Focus(go);
        }
    }

    /// <summary>Runs something when a button is highlighted, by mouse, keys or controller.</summary>
    public class OnPick : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler { public Action act; public void OnSelect(UnityEngine.EventSystems.BaseEventData e) { act(); } }
}
