using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>
    /// The hero role going round (Friends Are the Gang). Whoever wrecks the hero is the hero from then on, in their own car with their own upgrades, and the old hero joins the gang.
    /// The host's machine always runs the rivals, whoever is the hero. It names the next hero; every machine then builds the same car in the same place.
    /// Everybody sees the same damage reports, so every machine keeps the same score by itself.
    /// </summary>
    public partial class Net
    {
        /// <summary>A test picks who starts. -1: anybody.</summary>
        public static int First = -1; public static int Swaps; int hero; bool swapping; public static int HeroSlot { get { return I ? I.hero : 0; } }
        /// <summary>The old hero is wrecked and the next one has not landed yet. The fight waits.</summary>
        public static bool Swapping { get { return Villains && I.swapping; } }
        /// <summary>How many heroes may fall to the mech before it wins, how much of its armor it gets back each time, and the least armor a new hero starts with.</summary>
        public const int Lives = 3; public const float MechMend = .25f, Fresh = .6f; public const float PayFull = 40;
        public readonly int[] stops = new int[MaxPlayers], crowns = new int[MaxPlayers]; public readonly float[] hurt = new float[MaxPlayers]; readonly float[] life = new float[MaxPlayers]; int streak, falls; float owed;
        /// <summary>The longer one player stays the hero, the harder the gang hits back: 8% more armor and damage for each stop won in a row, up to 40%.</summary>
        public static float Grudge { get { return Villains ? 1 + .08f * Mathf.Min(5, I.streak) : 1; } }
        public int Points(int s) { return stops[s] * 100 + crowns[s] * 60 + Mathf.RoundToInt(hurt[s] * 50); }

        int FirstHero() { return players.Exists(p => p.slot == First) ? First : players[Random.Range(0, players.Count)].slot; }
        void RaceFresh() { Array.Clear(stops, 0, MaxPlayers); Array.Clear(crowns, 0, MaxPlayers); Array.Clear(hurt, 0, MaxPlayers); streak = falls = 0; owed = 0; swapping = false; }
        void SwapFresh() { swapping = false; Array.Clear(life, 0, MaxPlayers); for (int i = 0; i < 3; i++) trapMan[i] = -1; }
        public void StopWon() { stops[hero]++; streak++; }

        // ---- who did it
        readonly int[] trapMan = { -1, -1, -1 }; readonly float[] trapWhen = new float[3];
        void Trapper(int what, int s) { trapMan[what] = Mathf.Clamp(s, 0, MaxPlayers - 1); trapWhen[what] = Time.time; }
        /// <summary>The friend behind a hit: at the wheel of the car, or the one who set off that danger. -1: the computer.</summary>
        int Culprit(Vehicle by, string src)
        {
            if (by && by.pilot >= 0) return by.pilot; if (by) return -1; int k = src == Hazards.Shell ? Shells : src == Hazards.Ball ? Crane : src == Hazards.Gas ? Fire : -1; return k >= 0 && Time.time - trapWhen[k] < 12 ? trapMan[k] : -1;
        }
        /// <summary>Every hit on the hero, on every machine: who gets the credit, and scrap for ours.</summary>
        void Tally(Vehicle v, Vehicle by, float took, string src)
        {
            if (!Villains || !v.human || took <= 0) return; int s = Culprit(by, src); if (s < 0 || s == hero) return; float part = Mathf.Min(took, v.maxHealth) / v.maxHealth; hurt[s] += part; life[s] += part;
            if (s != slot) return; owed += part * PayFull; int n = Mathf.FloorToInt(owed); if (n > 0) { owed -= n; GameManager.I.AddScrap(n); }
        }

        // ---- the swap
        /// <summary>Host: the hero is wrecked. The friend who landed the blow is next; if the computer did, the one who did the most damage to this hero; failing that, whoever is furthest behind.</summary>
        public void HeroDown(Vehicle v, Vehicle by, string src)
        {
            if (!host || swapping) return; int old = v.owner == 0 && hero != 0 && !players.Exists(p => p.slot == hero) ? hero : v.owner; var l = players.FindAll(p => p.slot != old); if (l.Count == 0) return; /* nobody left to take over: the road ends */
            int s = Culprit(by, src), how = 1; if (s < 0 || !l.Exists(p => p.slot == s)) { how = 2; s = -1; foreach (var p in l) if (life[p.slot] > .02f && (s < 0 || life[p.slot] > life[s])) s = p.slot; } if (s < 0) { how = 0; s = Behind(l); }
            if (GameManager.I.run.finale && ++falls >= Lives) { SendLost(); return; } Name(s, old, how);
        }
        int Behind(List<NetPlayer> l) { int s = l[0].slot; foreach (var p in l) if (Points(p.slot) < Points(s)) s = p.slot; return s; }
        void Name(int s, int old, int how) { var at = fighting ? GameManager.I.Landing() : Vector3.zero; int left = Lives - falls; Begin(M.Heir); w.Byte(s); w.Byte(old); w.Byte(how); w.Byte(left); w.V3(at); All(); Crown(s, old, how, left, at); }
        /// <summary>Host: somebody left. If that was the hero, or the one about to be, the next in line takes over.</summary>
        void HeirLeft(int s) { if (!host || !Villains || s != hero || players.Count == 0) return; if (fighting && !swapping) foreach (var v in cars) if (v && v.human && v.Alive) return; Name(Behind(players), s, 0); }
        void Crown(int s, int old, int how, int left, Vector3 at)
        {
            hero = s; streak = 0; Swaps++; if (how > 0) crowns[s]++; Array.Clear(life, 0, MaxPlayers); var G = GameManager.I; if (fight != null) { var g = fight.rigs.Find(x => x.slot == old); if (g != null) { g.hp = Fresh; g.flats = g.panels = 0; } } if (old == slot && G.run != null && fighting) { G.run.hp = Fresh; G.run.flats = G.run.panels = 0; }
            if (!fighting || G.phase != GameManager.Phase.Fight && G.phase != GameManager.Phase.Intro) { if (G.phase == GameManager.Phase.Map && !fighting) Menu.I.Map(); return; } swapping = true; G.StartCoroutine(G.Swap(s, old, how, left, at));
        }
        /// <summary>The next hero has landed: the fight goes on.</summary>
        public void Swapped(int old)
        {
            swapping = false; if (!host) return; var G = GameManager.I; var b = G.enc ? G.enc.boss : null; if (!b || !b.Alive) return; if (G.run.finale) { b.Mend(b.maxHealth * MechMend); return; } if (b.pilot < 0) StartCoroutine(BossFor(b, old));
        }
        /// <summary>Lost to a boss somebody drove? Then the wheel of that boss is free, and the old hero gets it.</summary>
        IEnumerator BossFor(Vehicle b, int old) { yield return new WaitForSeconds(1.5f); if (fighting && b && b.Alive && b.pilot < 0 && !CarOf(old) && old != hero) Hand(b, new EnemyKind { name = "Boss", near = 15, gun = true }, old); }

        /// <summary>The hero picked a stop on the map.</summary>
        public void HeroPicks(int row, int col) { if (host) { PickNode(row, col); return; } Begin(M.PickAsk); w.Byte(row); w.Byte(col); All(); }
    }

    public partial class GameManager
    {
        /// <summary>Where the next hero lands: the emptiest of a handful of open spots.</summary>
        public Vector3 Landing()
        {
            var best = arena.nav.Nearest(arena.playerStart); float far = -1; for (int i = 0; i < 40; i++) { var q = i == 0 ? best : arena.nav.Random(); if (q.y > 1.5f) continue; float d = 70; foreach (var v in vehicles) if (v && v.Alive) d = Mathf.Min(d, Vector3.Distance(v.transform.position, q)); if (d > far) { far = d; best = q; } } return best + Vector3.up * .6f;
        }
        /// <summary>On every machine: the wreck burns, then the next hero drops in with their own car.</summary>
        public IEnumerator Swap(int s, int old, int how, int left, Vector3 at)
        {
            bool me = s == Net.Me, was = old == Net.Me; string name = Net.Hero, why = how == 1 ? (me ? "You wrecked the hero" : name + " wrecked the hero") : how == 2 ? (me ? "You did the most damage" : name + " did the most damage") : me ? "The hero is out" : name + " is next in line";
            if (me && Gang.I) Gang.I.Leave(); if (Gang.I) Gang.I.Tell(why); HUD.Big("", 0); HUD.Title(me ? "YOU ARE THE HERO" : name + " IS THE HERO", run.finale && Net.I.players.Count > 1 ? why + ". " + left + (left == 1 ? " CHANCE LEFT" : " CHANCES LEFT") : why); AudioMan.UI(me ? "win" : "lose");
            yield return new WaitForSeconds(1.4f); if (Net.Hosting && enc) enc.StartCoroutine(enc.Beacon(at, Net.SeatColor(s), 1.1f)); yield return new WaitForSeconds(1.2f);
            if (!Net.Villains || !Net.Fight || Net.HeroSlot != s || phase != Phase.Fight && phase != Phase.Intro) yield break; var g = Net.I.fight.rigs.Find(x => x.slot == s); if (g == null) yield break;
            var c = new Vector3(-at.x, 0, -at.z); g.hp = Mathf.Max(g.hp, Net.Fresh); Retire(); var v = RoadCar(g, at + Vector3.up * 5, Quaternion.LookRotation(c + Vector3.forward * .01f)); v.Guard(4); if (v.Ours) v.car.Body.linearVelocity = Vector3.down * 10;
            if (me) { if (Gang.I) Destroy(Gang.I); myTeam = 0; cam.target = v; cam.Snap(); HUD.Show(true); HUD.I.Bind(v); HUD.Title(enc.Title, enc.Brief); AudioMan.UI("go"); }
            else if (was || !Gang.I) { player = v; Gang.Fit(enc.gameObject, v, 3); } else Gang.I.NewHero(v);
            Net.I.Swapped(old);
        }
        /// <summary>Our own wreck is just a wreck now.</summary>
        void Retire() { foreach (var v in FindObjectsByType<Vehicle>(FindObjectsSortMode.None)) if (v && v.human && !v.Alive && v.isPlayer) { v.isPlayer = false; foreach (var d in v.GetComponents<PlayerDriver>()) { d.enabled = false; Destroy(d); } foreach (var a in v.GetComponents<AIDriver>()) { a.enabled = false; Destroy(a); } foreach (var n in v.GetComponents<NearMiss>()) Destroy(n); } }

        /// <summary>A wreck in this mode ends nothing: the hero passes the role on, and a friend of the gang goes back up.</summary>
        bool GangDeath(Vehicle v, Vehicle by, string src)
        {
            if (!Net.Villains) return false; if (v.human)
            {
                if (phase == Phase.Fight || phase == Phase.Intro) { if (v.isPlayer) { Highlights.Wrecked(v, by); HUD.Big("WRECKED", 2); AudioMan.UI("lose"); } else if (by != null && by.isPlayer) HUD.Kill(v); if (Net.Hosting) Net.I.HeroDown(v, by, src); } StartCoroutine(Forget(v)); return true;
            }
            if (!v.isPlayer || !Net.Foes) return false; if (phase == Phase.Fight) { HUD.Big("WRECKED", 2); AudioMan.UI("lose"); if (enc && by != null) enc.Killed(v); } StartCoroutine(Forget(v)); if (Gang.I) Gang.I.Down(); return true;
        }
        /// <summary>The hero won the stop. The gang gets a card each too: everybody builds a car for their own turn.</summary>
        bool GangCleared()
        {
            if (!Net.Villains) return false; Net.I.StopWon(); if (!Net.Foes) return false; foreach (var b in ScrapBit.All.ToArray()) b.Collect(); Net.I.FightOver(); run.time += matchTime; run.fights++; TargetRange.Clear(); phase = Phase.Choice; HUD.Show(false); bool boss = node.type == NodeType.Boss; if (boss && run.finale) { GangFinish(Net.HeroSlot); return true; }
            run.Heal(boss ? .6f : .08f); if (boss) run.flats = 0; Menu.I.Reward(Net.Hero + " GOT AWAY", "Bolt one on. You drive this car when you wreck the hero.", boss ? .62f : node.type == NodeType.Elite || node.type == NodeType.Range ? .3f : 0); return true;
        }
        /// <summary>winner: the hero who beat the mech, or -1 when the mech beat three of them.</summary>
        void GangFinish(int winner)
        {
            phase = Phase.Over; int rows = run.act * RunState.Rows + Mathf.Max(0, run.row), mine = Net.Me; bool win = winner == mine; chromeEarned = 30 + rows * 5 + Net.I.crowns[mine] * 5 + (win ? 120 : 0); Chrome += chromeEarned; Career.Add("chrome", chromeEarned); Career.Add("runs"); if (win) { Career.Raise("heat", MaxHeat); Career.Add("wins"); if (run.heat >= MaxHeat) PlayerPrefs.SetInt("maxheat", Mathf.Min(5, run.heat + 1)); }
            var l = new List<int>(); foreach (var p in Net.I.players) l.Add(p.slot); l.Sort((a, b) => a == winner ? -1 : b == winner ? 1 : Net.I.Points(b) != Net.I.Points(a) ? Net.I.Points(b).CompareTo(Net.I.Points(a)) : a.CompareTo(b)); var rank = new List<string[]>(); foreach (int s in l) rank.Add(new[] { Net.I.players.Find(p => p.slot == s).name, Net.I.stops[s].ToString(), Net.I.crowns[s].ToString(), Mathf.RoundToInt(Net.I.hurt[s] * 100) + "%", s.ToString() });
            string who = winner < 0 ? "" : Net.I.players.Find(p => p.slot == winner)?.name ?? "THE HERO"; HUD.Show(false); Net.I.RoadDone(); Menu.I.GangResults(win, who, rank);
        }
    }
    public partial class Vehicle { /// <summary>Nothing hurts it for this long.</summary>
        public void Guard(float seconds) { shield = Mathf.Max(shield, seconds); } }
    public partial class Gang { /// <summary>A line for whoever is looking down.</summary>
        public void Tell(string s) { if (above) { Note(Net.Hero + " IS THE HERO. " + s.ToUpper()); note = Time.time + 3.5f; } } }
    public partial class Menu
    {
        public void GangResults(bool win, string who, List<string[]> rank)
        {
            New(G.ShowMenu, .78f); var r = G.run; SteelHeader(page, win ? "YOU BEAT THE GAME" : who == "" ? "THE MECH WINS" : who + " BEAT THE GAME", who == "" ? "It wrecked " + Net.Lives + " heroes. Act " + (r.act + 1) + ", " + r.fights + " fights." : "The hero when the mech fell wins. The others are ranked by what they did.", 400);
            string[] h = { "DRIVER", "STOPS WON", "HEROES WRECKED", "DAMAGE TO HEROES" }; float[] x = { 190, 640, 900, 1220 }; for (int c = 0; c < 4; c++) Kit.Txt(page, h[c], 26, Kit.Amber, Kit.TL, new Vector2(x[c], -236), new Vector2(330, 40));
            for (int i = 0; i < rank.Count; i++) { float y = -282 - i * 56; var col = Net.SeatColor(int.Parse(rank[i][4])); Kit.Img(page, null, new Color(1, 1, 1, .07f), Kit.TL, new Vector2(110, y), new Vector2(1440, 50)); Kit.Txt(page, (i + 1).ToString(), 36, Kit.Amber, Kit.TL, new Vector2(130, y), new Vector2(50, 50), TextAnchor.MiddleLeft, true); for (int c = 0; c < 4; c++) Kit.Txt(page, rank[i][c], 36, c == 0 ? Color.Lerp(col, Color.white, .25f) : Kit.Paper, Kit.TL, new Vector2(x[c], y), new Vector2(430, 50), TextAnchor.MiddleLeft, true); }
            Kit.Txt(page, "+" + G.chromeEarned + " chrome", 36, Kit.Amber, Kit.TL, new Vector2(580, -552), new Vector2(500, 56), TextAnchor.MiddleLeft, true); RoadOver();
        }
    }
}
