using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>What the host has set for an online match: a list of rows, each with the choice picked. Everybody reads it in the lobby and it travels with the start of the fight.</summary>
    public class NetRules
    {
        public class Row { public string key, name, about; public string[] text; public float[] val; public int def; }
        static Row R(string key, string name, int def, string about, string[] text, params float[] val) { return new Row { key = key, name = name, def = def, about = about, text = text, val = val }; }
        public const int Lives = 0, Goal = 1, Time = 2, Wait = 3, Cars = 4, Guns = 5, Rams = 6, Armor = 7, Start = 8, Pads = 9, Danger = 10;
        /// <summary>A new setting goes at the end, with its number above.</summary>
        public static readonly Row[] All =
        {
            R("lives", "Lives", 5, "How often you can be wrecked before you are out", new[] { "1", "2", "3", "5", "10", "NO LIMIT" }, 1, 2, 3, 5, 10, 0),
            R("goal", "Wrecks to win", 3, "The first driver or team with this many wrecks wins", new[] { "OFF", "3", "5", "10", "15", "20", "30" }, 0, 3, 5, 10, 15, 20, 30),
            R("time", "Time limit", 3, "When it runs out, the most wrecks wins", new[] { "OFF", "3 MIN", "5 MIN", "10 MIN", "15 MIN", "20 MIN" }, 0, 3, 5, 10, 15, 20),
            R("wait", "Back after", 1, "How long a wrecked driver waits for the next car", new[] { "3 S", "5 S", "8 S", "12 S" }, 3, 5, 8, 12),
            R("cars", "Computer cars", 2, "Computer drivers fill the places up to this many cars", new[] { "NONE", "FILL TO 4", "FILL TO 6", "FILL TO 8" }, 0, 4, 6, 8),
            R("guns", "Gun power", 1, "How hard every gun and mine hits. Full is the same as in a solo run", new[] { "25%", "45%", "70%", "FULL" }, .25f, .45f, .7f, 1),
            R("rams", "Ram power", 1, "How hard ramming hits", new[] { "50%", "75%", "FULL", "150%" }, .5f, .75f, 1, 1.5f),
            R("armor", "Armor", 1, "How much every car can take", new[] { "LIGHT", "NORMAL", "HEAVY", "TANK" }, .7f, 1, 1.5f, 2.2f),
            R("start", "Starting gun", 0, "The roof gun everybody starts with", Starts(), 0),
            R("pads", "Pickups", 0, "What lies around in the arena", new[] { "EVERYTHING", "NO GUNS", "NO REPAIRS", "NONE" }, 0, 1, 2, 3),
            R("danger", "Arena dangers", 0, "The wrecking ball and the fire vents", new[] { "ON", "OFF" }, 1, 0),
        };
        static string[] Starts() { var l = new List<string> { "YOUR OWN", "RANDOM" }; for (int i = 0; i < GameTuning.Base; i++) l.Add(GameTuning.I.weapons[i].name.ToUpper()); return l.ToArray(); }

        public readonly byte[] pick = new byte[All.Length];
        public NetRules() { for (int i = 0; i < All.Length; i++) pick[i] = (byte)All[i].def; }
        public static NetRules Saved() { var r = new NetRules(); for (int i = 0; i < All.Length; i++) r.pick[i] = (byte)Mathf.Clamp(PlayerPrefs.GetInt("netset_" + All[i].key, All[i].def), 0, All[i].text.Length - 1); return r; }
        public void Step(int row, int by) { int n = All[row].text.Length; pick[row] = (byte)(((pick[row] + by) % n + n) % n); PlayerPrefs.SetInt("netset_" + All[row].key, pick[row]); }
        public NetRules Copy() { var r = new NetRules(); Array.Copy(pick, r.pick, pick.Length); return r; }
        public void Write(NetBuf w) { w.Byte(pick.Length); foreach (byte b in pick) w.Byte(b); }
        public static NetRules Read(NetBuf b) { var r = new NetRules(); int n = b.RByte(); for (int i = 0; i < n; i++) { int v = b.RByte(); if (i < All.Length) r.pick[i] = (byte)Mathf.Min(v, All[i].text.Length - 1); } return r; }

        public float this[int row] { get { return All[row].val[Mathf.Min(pick[row], All[row].val.Length - 1)]; } }
        /// <summary>0: no limit.</summary>
        public int MaxLives { get { return (int)this[Lives]; } }
        public int Target { get { return (int)this[Goal]; } }
        /// <summary>A match with no lives to lose, nothing to reach and no clock would never end, so that one gets ten minutes.</summary>
        public int Minutes { get { int m = (int)this[Time]; return m == 0 && MaxLives == 0 && Target == 0 ? 10 : m; } }
        public string Say(int row) { return row == Time && (int)this[Time] != Minutes ? Minutes + " MIN" : All[row].text[pick[row]]; }
        /// <summary>Decided by wrecks and not by who is left.</summary>
        public bool Scored { get { return Target > 0 || MaxLives == 0; } }
        public bool Classic { get { return MaxLives == 1 && Target == 0; } }
        public string Short { get { string s = Target > 0 ? "FIRST TO " + Target : MaxLives == 0 ? "MOST WRECKS" : MaxLives == 1 ? "ONE LIFE" : MaxLives + " LIVES"; return Minutes > 0 ? s + ", " + Minutes + " MIN" : s; } }
        public string Long { get { return (Target > 0 ? "First to " + Target + " wrecks" : MaxLives == 0 ? "Most wrecks wins" : "Last one left wins") + (MaxLives == 0 ? ", no limit on lives" : MaxLives == 1 ? ", one life" : ", " + MaxLives + " lives") + (Minutes > 0 ? ", " + Minutes + " minutes" : "") + (MaxLives != 1 ? ", back after " + this[Wait] + " s" : "") + ". Guns " + Say(Guns).ToLower() + ", rams " + Say(Rams).ToLower() + ", armor " + Say(Armor).ToLower() + ", pickups: " + Say(Pads).ToLower() + ", dangers " + Say(Danger).ToLower() + "."; } }
        /// <summary>The gun a car gets, given the one its driver picked. Exotics stay possible with your own.</summary>
        public int Gun(int own) { int s = pick[Start]; return s == 0 ? own : s == 1 ? Random.Range(0, GameTuning.Base) : s - 2; }
    }

    public partial class Net
    {
        [NonSerialized] public NetRules set = new NetRules(); /* what the lobby shows a guest */
        /// <summary>The rules that count now: those of the fight, or what the lobby shows.</summary>
        public static NetRules Rules { get { return !On ? null : I.fight != null && I.fight.rules != null && (I.fighting || GameManager.I.match) ? I.fight.rules : I.host ? GameManager.I.netRules : I.set; } }
        /// <summary>In an online match with more to it than one life each.</summary>
        public static bool Arcade { get { return On && GameManager.I.match && !Rules.Classic; } }
        /// <summary>How much of a hit gets through in an online match. Everything else in the game is left alone.</summary>
        public static float HitScale(string src) { if (!Fight || !GameManager.I.match) return 1; var r = Rules; return src == "Ramming" || src == "Spite" || src == "Blast plow" ? r[NetRules.Rams] : r[NetRules.Guns]; }

        /// <summary>The last match was one life each, last one rolling.</summary>
        public bool Lone { get { return fight == null || fight.rules == null || fight.rules.Classic; } }
        static readonly HashSet<string> warm = new HashSet<string>();
        /// <summary>Drivers come back in any car, and the first car of a kind takes long to build. So all of them are built once while everybody is still waiting, one a frame.</summary>
        System.Collections.IEnumerator Warm(NetFight f)
        {
            var T = GameTuning.I; for (int c = 0; c < T.vehicles.Length; c++) for (int kit = 0; kit < (c < PackModel.Kit.Length ? 2 : 1); kit++) for (int me = 0; me < 2; me++)
                    {
                        if (me == 1 && !GameManager.Unlocked(c) || !warm.Add(c + "/" + kit + "/" + me)) continue; var d = T.vehicles[c]; var go = new GameObject("Warm"); go.transform.position = Vector3.down * 400; var mat = PackModel.Mat(d.hullHex, Color.gray);
                        try { var rig = PackModel.BuildVehicle(d, go.transform, mat, kit == 1 ? PackModel.Kit[c] : -1, me == 0); Vehicle.CutBody(rig, mat, (i, t, under) => { }); } finally { DestroyImmediate(go); } yield return null; if (!fighting || fight != f) yield break;
                    }
            Built();
        }

        // ---- a wrecked driver comes back
        void Spec(NetBuf b, CarSpec c) { b.Byte(c.id); b.Byte(c.owner); b.Byte(c.car); b.SByte(c.kit); b.Byte(c.gun); b.Byte(c.team); b.Byte(c.style); b.Bool(c.human); Tint(b, c.paint); b.Str(c.name); b.Float(c.hp); b.Float(c.damage); b.Float(c.recharge); b.Float(c.yaw); b.V3(c.at); }
        CarSpec Spec(NetBuf b)
        {
            var c = new CarSpec { id = b.RByte(), owner = b.RByte(), car = Mathf.Min(b.RByte(), GameTuning.I.vehicles.Length - 1), kit = b.RSByte(), gun = Mathf.Min(b.RByte(), GameTuning.Guns - 1), team = b.RByte(), style = Mathf.Min(b.RByte(), 3), human = b.RBool(), paint = Tint(b), name = Tidy(b.RStr()), hp = b.RFloat(), damage = b.RFloat(), recharge = b.RFloat(), yaw = b.RFloat(), at = b.RV3() };
            if (c.id >= MaxCars) throw new FormatException("car number"); c.kit = KitOf(c.car, c.kit); return c;
        }
        /// <summary>One of our drivers is back in the arena.</summary>
        public void Return(CarSpec c) { Begin(M.Return); Spec(w, c); All(); GameManager.I.PutBack(c); }
        void Returned() { var c = Spec(r); var s = GameManager.I.Of(c.id); if (s == null || host && (s.owner != from || c.owner != from)) return; GameManager.I.PutBack(c); }
        /// <summary>The car that driver has now, when a shot comes from one that is already scrap.</summary>
        public Vehicle Latest(Vehicle v) { return v ? Car(v.netId) ?? v : v; }

        // ---- what the sign, the clock and the title say in such a match. Null: as always.
        static string Best(out int mine) { var G = GameManager.I; int top = 0; mine = 0; foreach (var s in G.roster) { int k = G.Wrecks(s); if (s.team == G.myTeam) mine = k; else top = Mathf.Max(top, k); } return top.ToString(); }
        public static string MatchStatus
        {
            get
            {
                if (!Arcade || GameManager.I.roster.Count == 0) return null; var r = Rules; var me = GameManager.I.MyRow; if (!r.Scored) { int n = me != null ? r.MaxLives - me.deaths : 0; return n <= 0 ? "OUT OF LIVES" : n == 1 ? "LAST LIFE" : n + " LIVES LEFT"; }
                string best = Best(out int mine); return r.Target > 0 ? "YOU " + mine + " OF " + r.Target : "YOU " + mine + ", BEST " + best;
            }
        }
        public static string MatchTitle { get { return !Arcade ? null : Rules.Target > 0 ? "FIRST TO " + Rules.Target : Rules.MaxLives == 0 ? "MOST WRECKS WINS" : Rules.MaxLives + " LIVES EACH"; } }
        public static string MatchBrief { get { return !Arcade ? null : (Rules.Scored ? "Every wreck counts." : "Last " + (GameManager.I.matchTeams ? "team" : "one") + " with a life left wins.") + (Rules.Minutes > 0 ? " " + Rules.Minutes + " minutes." : "") + " Wrecked? Change your car and come back"; } }
        /// <summary>The clock on the sign: time gone, or time left when there is a limit.</summary>
        public static float Clock(float gone) { return On && GameManager.I.match && Rules.Minutes > 0 ? Mathf.Max(0, Rules.Minutes * 60 - gone) : gone; }
    }

    public partial class Vehicle
    {
        /// <summary>Nothing hurts it for a moment: a driver who just came back.</summary>
        public void Spare(float s) { shield = Mathf.Max(shield, s); }
    }

    public partial class GameManager
    {
        NetRules rulesSet; public NetRules netRules { get { return rulesSet ?? (rulesSet = NetRules.Saved()); } }
        /// <summary>You are wrecked and choosing the car you come back with.</summary>
        public bool Picking { get; private set; } [NonSerialized] public float backAt; [NonSerialized] public bool picked, driveNow; public static bool TestPick;
        public Standing Of(int id) { foreach (var s in roster) if (s.id == id) return s; return null; }
        public Standing MyRow { get { foreach (var s in roster) if (s.you) return s; return null; } }
        /// <summary>The wrecks that count for this driver: his own, or those of his team.</summary>
        public int Wrecks(Standing s) { if (!matchTeams) return s.kills; int n = 0; foreach (var q in roster) if (q.team == s.team) n += q.kills; return n; }
        bool Left(Standing s) { var r = Net.Rules; return !s.gone && (r.MaxLives == 0 || s.deaths < r.MaxLives); }

        /// <summary>Somebody left: that driver does not come back.</summary>
        public void Gone(int owner) { foreach (var s in roster) if (s.owner == owner && s.human) s.gone = true; }

        /// <summary>Every machine counts the same wrecks, because everyone hears about every one of them.</summary>
        void ScoreDeath(Vehicle v, Vehicle by)
        {
            var s = Of(v.netId); if (s == null) return; s.deaths++; s.damage = v.damageDealt; var k = by != null && by.team != v.team ? Of(by.netId) : null; if (k != null) { k.kills++; if (k.you) { run.kills++; HUD.Kill(v); } }
            int still = 0; foreach (var q in roster) if (q != s && (Left(q) || q.v && q.v.Alive)) still++; if (!Left(s)) s.place = still + 1; if (!v.Ours || phase != Phase.Fight) return;
            if (!Left(s)) return; if (!v.isPlayer) StartCoroutine(RobotBack(s, v)); /* our own player: Comeback, from OnDeath */
        }
        IEnumerator RobotBack(Standing s, Vehicle v)
        {
            var spec = s.spec; yield return new WaitForSeconds(Net.Rules[NetRules.Wait] + Random.Range(0, 1.2f)); if (!Net.Fight || phase != Phase.Fight || s.gone) yield break; Place(spec); spec.gun = Net.Rules.Gun(spec.gun); Net.I.Return(spec);
        }

        /// <summary>Our own player: watch the one who did it, pick a car, and back in.</summary>
        IEnumerator Comeback(Vehicle by)
        {
            var s = MyRow; if (s == null || !Left(s)) { yield return Spectate(by); yield break; } backAt = Time.time + Net.Rules[NetRules.Wait]; picked = driveNow = false; HUD.Big("WRECKED", 1.6f); AudioMan.UI("lose"); yield return new WaitForSeconds(1.3f); if (!Net.Fight || phase != Phase.Fight) yield break;
            Picking = true; HUD.Show(false); float asked = Time.time; if (!paused) Menu.I.BackPage(); if (TestPick) StartCoroutine(TestChange());
            while (Net.Fight && phase == Phase.Fight)
            {
                if (by && by.Alive) { if (cam.target != by) { cam.target = by; cam.Snap(); } } else { by = null; foreach (var v in vehicles) if (v && v.Alive && (!by || v.human && !by.human)) by = v; }
                if (!paused && !Menu.I.BackOpen) Menu.I.BackPage(); if (Time.time >= backAt && (driveNow || !picked || Time.time > backAt + 15)) break; yield return null;
            }
            Picking = false; if (Menu.I.BackOpen) Menu.I.Hide(); if (!Net.Fight || phase != Phase.Fight) yield break; HUD.Show(true); KeepOwn(); PlayerPrefs.SetInt("lastCar", car); PlayerPrefs.Save(); Net.I.Changed(); /* the others learn about flames and roof pieces first */
            var T = GameTuning.I; var c = s.spec; c.car = car; c.kit = MyKit(car); c.paint = GameTuning.Paint(paint); c.gun = Net.Rules.Gun(Career.Starter(car)); c.hp = T.vehicles[car].armor * T.armorScale * Net.Rules[NetRules.Armor]; Place(c); Net.I.Return(c);
        }
        IEnumerator TestChange() { yield return new WaitForSeconds(.6f); int n = GameTuning.I.vehicles.Length; do car = (car + 1) % n; while (!Unlocked(car)); paint = (paint + 1) % GameTuning.Paints.Length; }

        /// <summary>Where to come back: open ground, away from the enemy, and not on top of anybody.</summary>
        void Place(CarSpec c)
        {
            Vector3 best = arena.playerStart; float bs = -1e9f;
            for (int i = 0; i < 40; i++)
            {
                float a = Random.value * 6.283f, d = arena.half * Random.Range(.3f, .88f); var p = arena.nav.Nearest(new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d)); float foe = 130, any = 99, mate = 130;
                foreach (var v in vehicles) { if (!v) continue; float m = Vector3.Distance(v.transform.position, p); any = Mathf.Min(any, m); if (!v.Alive) continue; if (v.team == c.team) mate = Mathf.Min(mate, m); else foe = Mathf.Min(foe, m); } foreach (var m in Laid()) any = Mathf.Min(any, Vector3.Distance(m, p));
                float s = foe - (any < 11 ? 200 : 0) - (matchTeams ? mate * .25f : 0) - Mathf.Max(0, p.y - 1) * 6 + Random.value * 12; if (s > bs) { bs = s; best = p; }
            }
            c.at = best + Vector3.up * .6f; c.yaw = Inward(best).eulerAngles.y;
        }
        static IEnumerable<Vector3> Laid() { foreach (var m in Mine.All) if (m) yield return m.transform.position; }

        /// <summary>A car that starts or comes back in an online match, the same on every machine.</summary>
        Vehicle PutCar(CarSpec c)
        {
            var T = GameTuning.I; bool me = c.human && c.owner == Net.Me; if (me) myTeam = c.team; var m = new Mods { damage = c.damage, recharge = c.recharge };
            var v = Vehicle.Spawn(T.vehicles[c.car], c.paint, c.at, Quaternion.Euler(0, c.yaw, 0), me ? "YOU" : c.name, me, m, c.hp, c.team, c.kit); Net.I.Enlist(v, c); if (c.human) Net.I.Dressed(v, c.owner); v.starter = c.gun; v.Give(c.gun, 1);
            if (me) { player = v; v.gameObject.AddComponent<PlayerDriver>(); } else if (v.Ours) { var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, new EnemyKind { name = v.driver, near = AIDriver.Near((Style)c.style), gun = true }); ai.style = (Style)c.style; ai.fireDelay = 3.2f - matchSkill * .7f; } return v;
        }
        public void PutBack(CarSpec c)
        {
            var s = Of(c.id); if (s == null || phase != Phase.Fight || s.v && s.v.Alive) return; var old = s.v;
            if (old) { vehicles.Remove(old); if (old.isPlayer) { old.isPlayer = false; foreach (var d in old.GetComponents<PlayerDriver>()) Destroy(d); foreach (var d in old.GetComponents<AIDriver>()) Destroy(d); foreach (var d in old.GetComponents<NearMiss>()) Destroy(d); } }
            var v = PutCar(c); vehicles.Add(v); s.v = v; s.spec = c; s.car = v.def.name; v.damageDealt = s.damage; v.kills = s.kills; v.Spare(2.5f); FX.Ring(v.transform.position, 14, c.human ? Net.SeatColor(c.owner) : Kit.Paper, .6f); FX.Dust(v.transform.position, 10, 1.6f); AudioMan.Play("crash", v.transform.position, .8f, 1, 80);
            if (v.isPlayer) { run.weapons[v.Signature] = 1; cam.target = v; cam.Snap(); HUD.I.Bind(v); HUD.Big("GO", .9f); AudioMan.UI("go"); }
        }

        /// <summary>Host only: has somebody won? -1: not yet.</summary>
        int Winner()
        {
            var r = Net.Rules; Standing top = null; int best = -1; bool tie = false;
            foreach (var s in roster) { int k = Wrecks(s); if (r.Target > 0 && k >= r.Target) return s.team; if (top != null && s.team == top.team) continue; if (k > best) { best = k; top = s; tie = false; } else if (k == best) { tie = true; if (Worth(s) > Worth(top)) top = s; } }
            return r.Minutes > 0 && matchTime >= r.Minutes * 60 && top != null && (!tie || matchTime >= r.Minutes * 60 + 60) ? top.team : -1; /* level at the bell: up to a minute more */
        }
        float Worth(Standing s) { float d = 0; foreach (var q in roster) if (q.team == s.team) d += (q.v && q.v.Alive ? q.v.damageDealt : q.damage) - q.deaths * 40; return d; }
        /// <summary>The order on the results page.</summary>
        void Rank(int winner)
        {
            if (Net.Rules.Scored || Net.Rules.Minutes > 0) { roster.Sort((a, b) => { int x = !matchTeams && a.team == winner ? 0 : 1, y = !matchTeams && b.team == winner ? 0 : 1; return x != y ? x - y : a.kills != b.kills ? b.kills - a.kills : a.deaths != b.deaths ? a.deaths - b.deaths : a.id - b.id; }); for (int i = 0; i < roster.Count; i++) roster[i].place = i + 1; }
        }
    }

    public partial class Menu
    {
        /// <summary>Host only: everything about a match that can be changed.</summary>
        void MatchPage()
        {
            New(Lobby); showroom = true; Deck.Fade(page, true, .8f, Vector2.zero, Vector2.one); var body = Body(MatchPage); var set = G.netRules; float w = view.x, k = Mathf.Min(1.1f, (view.y - BeamH - 130) / 720, (w - 60) / 1700); var box = Kit.Rect(body, "Rows", Kit.TL, new Vector2((w - 1700 * k) / 2, -BeamH - 24), new Vector2(10, 10)); box.localScale = new Vector3(k, k, 1);
            var about = Steel.Para(body, "", 28, 18, District.Rgb(0xE9E2D4), Kit.BL, new Vector2(40, 34), new Vector2(w - 700, 64), TextAnchor.MiddleLeft); Button first = null; int at = 0; int Wrap(int v, int n) { return (v % n + n) % n; }
            void Add(string name, string help, Func<string> val, Action<int> step)
            {
                float x = at / 7 * 860, y = -(at % 7) * 100; at++; Steel.Paint(box, name, 34, Kit.Paper, Kit.TL, new Vector2(x, y), new Vector2(300, 76), TextAnchor.MiddleLeft); Text t = null; Button Key(string s, float dx, float wide, int by) { return Steel.Btn(box, s, Kit.TL, new Vector2(x + dx, y), new Vector2(wide, 76), () => { step(by); Net.I.SendLobby(); foreach (var a in says) a(); about.text = help; }); }
                Key("<", 300, 70, -1).name = name + " less"; var b = Key(val(), 378, 384, 1); b.name = name; t = b.transform.Find("Label").GetComponent<Text>(); Key(">", 770, 70, 1).name = name + " more"; says.Add(() => { t.text = val(); t.transform.localScale = Vector3.one * Mathf.Min(1, 348 / Mathf.Max(1, t.preferredWidth)); }); b.gameObject.AddComponent<OnPick>().act = () => about.text = help; first = first ?? b;
            }
            says.Clear(); void Rule(int i) { Add(NetRules.All[i].name, NetRules.All[i].about + ".", () => set.Say(i), s => set.Step(i, s)); }
            Rule(NetRules.Lives); Rule(NetRules.Goal); Rule(NetRules.Time); Rule(NetRules.Wait); Rule(NetRules.Guns); Rule(NetRules.Rams); Rule(NetRules.Armor);
            Add("Arena", "Where you fight.", () => Arena.Names[G.matchArena], s => G.matchArena = Wrap(G.matchArena + s, Arena.ValeFound ? 5 : 4)); Rule(NetRules.Cars); Add("Computer skill", "How good the computer drivers are.", () => GameManager.Skill[G.matchSkill], s => G.matchSkill = Wrap(G.matchSkill + s, 3)); Rule(NetRules.Start); Rule(NetRules.Pads); Rule(NetRules.Danger); foreach (var a in says) a();
            Steel.Btn(body, "DEFAULTS", Kit.BR, new Vector2(-330, 24), new Vector2(270, 78), () => { for (int i = 0; i < NetRules.All.Length; i++) { set.pick[i] = (byte)NetRules.All[i].def; PlayerPrefs.SetInt("netset_" + NetRules.All[i].key, set.pick[i]); } Net.I.SendLobby(); Again(MatchPage, "DEFAULTS"); }); Steel.Btn(body, "DONE", Kit.BR, new Vector2(-36, 24), new Vector2(270, 78), Lobby, true);
            Beam(body, "MATCH SETTINGS", OnlineModes[G.onlineRule].name, 520); BeamEnd(body, Lobby, false); Focus(first);
        }
        readonly List<Action> says = new List<Action>();

        // ---- the garage between two cars
        RectTransform backPage; public bool BackOpen { get { return page && backPage == page; } }
        /// <summary>Wrecked: another car, or the same one, while the clock runs.</summary>
        public void BackPage()
        {
            New(null); backPage = page; Deck.Fade(page, true, .92f, Vector2.zero, new Vector2(1, .5f)); Deck.Fade(page, false, .7f, Vector2.zero, new Vector2(.4f, 1)); Deck.Fade(page, false, .7f, new Vector2(.64f, 0), Vector2.one, true); var body = Body(BackPage); float w = view.x; var T = GameTuning.I; int c = G.car; var d = T.vehicles[c]; Color cream = District.Rgb(0xE9E2D4); string sel = null;
            void Turn(string name, Action a) { G.picked = true; a(); Net.I.Changed(); Again(BackPage, name); }

            // the car itself on the crane, with its name
            float k = Mathf.Min(.86f, (view.y - BeamH - 200) / 700); var left = Kit.Rect(body, "Left", Kit.TL, new Vector2(20, -BeamH), new Vector2(10, 10)); left.localScale = new Vector3(k, k, 1); string id = PartMesh.Ride(d, GameTuning.Paint(G.paint), GameManager.MyKit(c), -1); var h = Thing(left, "Ride", 1, new Vector2(330, 0), new Vector2(10, 10), id, 430, new Vector2(0, -190), "menu_tag2", new Vector2(560, 250), new Vector2(0, -500), null);
            Steel.Paint(h.panel, d.name, 62, Kit.Gold, Kit.CC, new Vector2(0, 38), new Vector2(440, 68)); Steel.Para(h.panel, d.role + ". " + d.blurb, 25, 17, cream, Kit.CC, new Vector2(0, -34), new Vector2(440, 72), TextAnchor.MiddleCenter); if (Fresh) h.Drop(.02f);

            // what can be changed on it
            var right = Kit.Rect(body, "Right", Kit.TR, new Vector2(-24 - 460 * k, -BeamH - 16), new Vector2(10, 10)); right.pivot = Kit.TL; right.localScale = new Vector3(k, k, 1); float y = 0; int look = 0; void Row(string name, string val, Action a) { Steel.Strip(right, name, name, val, Kit.TL, new Vector2(0, y), new Vector2(460, 60), () => Turn(name, a), look++ % 3); y -= 72; }
            if (Net.Rules.pick[NetRules.Start] == 0) { if (Career.Exotics().Count > 0) Row("GUN", T.weapons[Career.Starter(c)].name, () => Career.NextStarter(c)); else { Steel.Paint(right, T.weapons[Career.Starter(c)].name, 32, Kit.Gold, Kit.TL, new Vector2(0, y), new Vector2(460, 60)); y -= 72; } }
            if (c < PackModel.Kit.Length) Row("BODY", GameManager.MyKit(c) >= 0 ? "DEADLOCK" : "ORIGINAL", () => PlayerPrefs.SetInt("kit" + c, GameManager.MyKit(c) >= 0 ? 0 : 1)); foreach (var kind in new[] { LootKind.Flame, LootKind.Topper }) { var own = Owned(kind); if (own.Count > 1) { int now = own.IndexOf(Loot.Fitted(kind)); var it = Loot.Find(kind, Loot.Fitted(kind)); Row(kind == LootKind.Flame ? "FLAME" : "TOPPER", it != null ? it.name : "NONE", () => Loot.Fit(kind, own[(now + 1) % own.Count])); } }
            var tins = Owned(LootKind.Paint); tins.RemoveAll(p => p < GameTuning.Paints.Length); if (tins.Count > 0) Row("SPECIAL PAINT", G.paint >= GameTuning.Paints.Length ? Loot.Find(LootKind.Paint, G.paint)?.name ?? "OFF" : "OFF", () => { int q = tins[(tins.IndexOf(G.paint) + 1) % tins.Count]; G.paint = q; PlayerPrefs.SetInt("paint" + c, q); }); y -= 8;
            for (int i = 0; i < GameTuning.Paints.Length; i++)
            {
                int q = i; var r = Kit.Rect(right, "PAINT" + i, Kit.TL, new Vector2(26 + i % 5 * 84, y - i / 5 * 78), new Vector2(76, 72)); Deck.Center(r); r.gameObject.AddComponent<Image>().color = Color.clear; var glow = Kit.Img(r, "Tex/fx_glow", Steel.A(Kit.Gold, 0), Kit.CC, Vector2.zero, new Vector2(150, 150)); if (i == G.paint) Kit.Img(r, "Tex/ui_disc", Kit.Gold, Kit.CC, Vector2.zero, new Vector2(88, 88)); Kit.Img(r, "Tex/menu_capring", Color.white, Kit.CC, Vector2.zero, new Vector2(90, 90)); Kit.Img(r, "Tex/menu_capw", GameTuning.Paints[i], Kit.CC, Vector2.zero, new Vector2(90, 90));
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); Turn("PAINT" + q, () => { G.paint = q; PlayerPrefs.SetInt("paint" + c, q); }); }); var f = r.gameObject.AddComponent<Lift>(); f.grow = .16f; f.tilt = 1; f.glow = glow; f.glowMost = .9f;
            }

            // every car you own, and the way back in
            var mine = new List<int>(); for (int i = 0; i < T.vehicles.Length; i++) if (GameManager.Unlocked(i)) mine.Add(i); const float Big = 216; float sw = Mathf.Min(200, (w - 58 - Big) / mine.Count); var rail = Kit.Rect(body, "Rail", Kit.BL, new Vector2(-300, 8), new Vector2(w - Big + 300, 50)).gameObject.AddComponent<RawImage>(); rail.texture = Assets.Tex("hud_rail"); rail.uvRect = new Rect(0, 0, (w - Big + 300) / 800, 1); rail.raycastTarget = false;
            for (int n = 0; n < mine.Count; n++)
            {
                int q = mine[n]; bool on = q == c; var r = Kit.Rect(body, "CAR" + q, Kit.BL, new Vector2(28 + n * sw, 8), new Vector2(sw - 4, 146)); Deck.Center(r); r.gameObject.AddComponent<Image>().color = Color.clear; var glow = Kit.Img(r, "Tex/fx_glow", Steel.A(on ? Kit.Gold : Kit.Amber, on ? .5f : 0), Kit.CC, new Vector2(0, 16), new Vector2(sw * 1.6f, 200)); float iw = Mathf.Min(sw * (on ? 1.16f : 1.02f), on ? 190 : 160); if (on) sel = r.name;
                var ic = Kit.Img(r, "Icons/car_" + q, on ? Color.white : new Color(.8f, .8f, .8f), Kit.BC, new Vector2(0, 38), new Vector2(iw, iw * .625f)); var nm = Steel.Paint(r, T.vehicles[q].name, 22, on ? Kit.Gold : Kit.Paper, Kit.BC, new Vector2(0, 11), new Vector2(sw - 14, 28)); var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioMan.UI("ui_ok", .5f); Turn("CAR" + q, () => { G.car = q; G.paint = PlayerPrefs.GetInt("paint" + q, GameTuning.StartPaint(q)); }); }); var f = r.gameObject.AddComponent<Lift>(); f.grow = .07f; f.glow = glow; f.Ink(ic, Color.white); f.Ink(nm, Kit.Gold);
            }
            var go = Steel.Key(body, "DRIVE", Kit.BR, new Vector2(-12, 8), Big - 4, () => G.driveNow = true, true); Beam(body, "WRECKED", "Pick what you come back with", 520); var me = G.MyRow; int max = Net.Rules.MaxLives; string lives = max == 0 || me == null ? "" : max - me.deaths == 1 ? "LAST LIFE" : max - me.deaths + " LIVES LEFT"; var count = Steel.Paint(body, "", 58, Kit.Paper, Kit.BC, new Vector2(0, 176), new Vector2(620, 70)); Steel.Paint(body, lives, 30, Kit.Gold, Kit.BC, new Vector2(0, 244), new Vector2(620, 36));
            void Tell() { float t = G.backAt - Time.time; bool ready = t <= 0; if (go.interactable != ready) { go.interactable = ready; if (ready && !G.driveNow) Focus(go); } count.text = ready ? "READY, " + Mathf.CeilToInt(Mathf.Max(0, 15 + t)) : "BACK IN " + Mathf.CeilToInt(t); }
            foreach (var b in body.GetComponentsInChildren<Button>()) if (b.name == sel) Focus(b); go.interactable = false; Tell(); page.gameObject.AddComponent<PageTick>().act = Tell;
        }
        static List<int> Owned(LootKind k) { var l = new List<int>(); foreach (var i in Loot.All) if (i.kind == k && i.Done) l.Add(i.id); if (!l.Contains(0) && k != LootKind.Paint) l.Insert(0, 0); return l; }
    }

    /// <summary>Who has how many wrecks, down the left side of the screen.</summary>
    public partial class HUD
    {
        RectTransform board; readonly Image[] boardChip = new Image[6]; readonly Text[] boardName = new Text[6], boardNum = new Text[6]; readonly Image[] boardRow = new Image[6]; float boardT; readonly List<Standing> order = new List<Standing>();
        void Board(GameManager gm, float dt)
        {
            bool on = Net.Fight && Net.Arcade && !Sight.On; if (board && board.gameObject.activeSelf != on) board.gameObject.SetActive(on); if (!on || (boardT -= dt) > 0) return; boardT = .25f;
            if (!board) { board = Kit.Rect(root, "Score", Kit.LC, new Vector2(26, 40), new Vector2(10, 10)); board.SetAsFirstSibling(); for (int i = 0; i < 6; i++) { boardRow[i] = Kit.Img(board, null, new Color(.05f, .045f, .04f, .66f), Kit.TL, new Vector2(0, -i * 38), new Vector2(270, 35)); var t = boardRow[i].transform; boardChip[i] = Kit.Img(t, null, Color.white, Kit.TL, Vector2.zero, new Vector2(7, 35)); boardName[i] = Kit.Txt(t, "", 23, Kit.Paper, Kit.TL, new Vector2(18, 0), new Vector2(178, 35), TextAnchor.MiddleLeft, true, true); boardNum[i] = Kit.Txt(t, "", 25, Kit.Paper, Kit.TL, new Vector2(160, 0), new Vector2(98, 35), TextAnchor.MiddleRight, true, true); } }
            order.Clear(); foreach (var s in gm.roster) if (!gm.matchTeams || !order.Exists(q => q.team == s.team)) order.Add(s); order.Sort((a, b) => { int x = gm.Wrecks(a), y = gm.Wrecks(b); return x != y ? y - x : a.id - b.id; }); int max = Net.Rules.MaxLives;
            board.anchoredPosition = new Vector2(26, gm.matchTeams && order.Count == 2 ? 236 : 120); for (int i = 0; i < 6; i++)
            {
                bool use = i < order.Count; boardRow[i].gameObject.SetActive(use); if (!use) continue; var s = order[i]; int lives = 0; foreach (var q in gm.roster) if (q == s || gm.matchTeams && q.team == s.team) lives += q.gone ? 0 : Mathf.Max(0, max - q.deaths); bool dead = max > 0 && lives == 0; bool us = gm.matchTeams ? s.team == gm.myTeam : s.you;
                boardChip[i].color = gm.matchTeams ? us ? Kit.Green : Kit.Red : s.human ? Net.SeatColor(s.owner) : Kit.Red; boardName[i].text = gm.matchTeams ? us ? "YOUR TEAM" : "THEIR TEAM" : s.name; boardName[i].color = boardNum[i].color = dead ? Steel.Dust : us ? Kit.Gold : Kit.Paper; boardNum[i].text = max > 0 ? gm.Wrecks(s) + "  <size=18>" + (dead ? "OUT" : lives + "UP") + "</size>" : gm.Wrecks(s).ToString();
            }
        }
    }
}
