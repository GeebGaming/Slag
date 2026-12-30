using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>The online deathmatch: the host works out who drives what and where, everyone builds it, and the host calls the winner.</summary>
    public partial class GameManager
    {
        /// <summary>The side the person at this machine is on. Always 0 outside online games.</summary>
        [System.NonSerialized] public int myTeam, onlineRule, onlineGrit = 1; /* 0 free for all, 1 two teams, 2 the players against the rivals, 3 the co-op run */ bool ending, keepNet; float lonely;

        /// <summary>Out of the arena but still together: back to the lobby.</summary>
        public void OnlineLobby() { if (Net.I) { Net.I.FightOver(); Net.I.RoadDone(); } keepNet = true; ShowMenu(); Menu.I.OnlinePage(); }

        /// <summary>Host only. People first, then computer drivers up to the number of cars chosen.</summary>
        public void HostOnline()
        {
            var N = Net.I; if (!Net.Hosting) return; if (onlineRule >= 3) { HostRoad(); return; } var T = GameTuning.I; int people = N.players.Count, total = Mathf.Max(onlineRule == 2 ? people * 2 : people, Mathf.Max(2, (int)netRules[NetRules.Cars])); /* us against them: never fewer rivals than players */ matchTeams = onlineRule > 0; var f = new NetFight { seed = Random.Range(1, 99999999), arena = matchArena, skill = matchSkill, teams = matchTeams, rules = netRules.Copy(), exotics = Career.Exotics() };
            // the start points need the arena's floor plan, so the host builds the arena here and everyone (the host too) again from the seed
            StopAllCoroutines(); Time.timeScale = 1; Clear(); DropArena(); SetArena(Arena.Build(matchArena)); var spots = Spots(total); var names = new List<string>(Drivers); int prev = -1, first = 0, last = total;
            for (int i = 0; i < total; i++)
            {
                var c = new CarSpec { id = i, at = spots[i] + Vector3.up * .6f, yaw = Inward(spots[i]).eulerAngles.y, damage = 1, recharge = 1 }; int seat = i < people ? i : -1;
                if (matchTeams) { c.team = onlineRule == 2 ? (seat >= 0 ? 0 : 1) : i % 2; int k = c.team == 0 ? first++ : --last; /* one side fills the start points from the front, the other from the back */ c.at = spots[k] + Vector3.up * .6f; c.yaw = Inward(spots[k]).eulerAngles.y; } else c.team = i;
                if (seat >= 0) { var p = N.players[seat]; c.owner = p.slot; c.human = true; c.car = p.car; c.kit = p.kit; c.gun = p.gun; c.paint = p.paint; c.name = p.name; c.hp = T.vehicles[p.car].armor * T.armorScale; }
                else
                {
                    int v = Random.Range(0, T.vehicles.Length); if (v == prev) v = (v + 1) % T.vehicles.Length; prev = v; int n = Random.Range(0, names.Count); c.name = names[n]; names.RemoveAt(n); c.car = v; c.kit = v < PackModel.Kit.Length ? PackModel.Kit[v] : -1; c.paint = GameTuning.Paints[matchTeams ? (c.team == 0 ? 2 : 0) : i % 8];
                    c.damage = T.matchDamage[matchSkill]; c.recharge = .9f + matchSkill * .15f; c.hp = T.vehicles[v].armor * T.armorScale * T.matchArmor[matchSkill]; c.gun = matchSkill > 0 && Random.value < .12f * matchSkill ? Random.Range(GameTuning.Base, GameTuning.Guns) : (int)T.vehicles[v].weapon; c.style = Random.Range(0, 4);
                }
                c.hp *= netRules[NetRules.Armor]; c.gun = netRules.Gun(c.gun); f.cars.Add(c);
            }
            N.StartFight(f);
        }

        /// <summary>Builds the fight the host described. Everything that has to match comes from the seed or the description.</summary>
        public void BuildOnline(NetFight f)
        {
            StopAllCoroutines(); paused = false; AudioListener.pause = false; Time.timeScale = 1; Time.fixedDeltaTime = .02f; Clear(); Highlights.Reset(); match = true; matchArena = f.arena; matchSkill = f.skill; matchTeams = f.teams; phase = Phase.Intro; matchTime = 0; chromeEarned = 0; ending = false; lonely = 0; Picking = false; roster.Clear(); var T = GameTuning.I;
            KeepOwn(); run = new RunState { seed = f.seed, car = car, paint = paint }; node = new MapNode { type = NodeType.Fight }; DropArena(); Random.InitState(f.seed); SetArena(Arena.Build(f.arena)); Random.InitState(f.seed); Pickup.All.Clear(); arena.SpawnPickups(); arena.SpawnExtras(); Strip(f.rules); Random.InitState(System.Environment.TickCount); Jumbotron.Build(arena);
            foreach (var c in f.cars)
            {
                var v = PutCar(c); Enlist(v); var s = roster[roster.Count - 1]; s.id = c.id; s.owner = c.owner; s.human = c.human; s.spec = c; if (c.human && !s.you) s.name = c.name;
            }
            if (player) run.weapons[player.Signature] = 1; enc = Encounter.CreateMatch(this); cam.target = player; cam.Snap(); Menu.I.Hide(); HUD.Show(true); HUD.I.Bind(player); AudioMan.Music(Song(f.arena)); Highlights.Fight(arena); HUD.Title(enc.Title, "Waiting for everyone");
        }
        /// <summary>Everyone has built the arena: count down.</summary>
        public void OnlineGo() { StartCoroutine(match ? MatchIntro() : Intro()); }

        /// <summary>You are out, the others fight on: watch them.</summary>
        IEnumerator Spectate(Vehicle by)
        {
            HUD.Big("WRECKED", 2); AudioMan.UI("lose"); yield return new WaitForSeconds(2.4f); Vehicle on = by;
            while (Net.Fight && phase == Phase.Fight) { if (!on || !on.Alive) { on = null; foreach (var v in vehicles) if (v && v.Alive && (!on || v.human && !on.human)) on = v; } if (on && cam.target != on) { cam.target = on; cam.Snap(); HUD.Toast("WATCHING " + on.driver.ToUpper(), Kit.Blue); } yield return new WaitForSeconds(.25f); }
        }

        /// <summary>Host only, every frame: one side left, or nobody.</summary>
        void OnlineRules()
        {
            if (!match) { RoadRules(); return; } if (!Net.Hosting || !Net.Fight || ending || phase != Phase.Fight) return; int side = -1; bool two = false; foreach (var v in vehicles) if (v && v.Alive) { if (side >= 0 && v.team != side) two = true; side = v.team; }
            foreach (var s in roster) if (Left(s) && (!s.v || !s.v.Alive)) { if (side >= 0 && s.team != side) two = true; side = s.team; } int won = Winner(); if (won >= 0) { ending = true; Net.I.SendEnd(won); return; }
            if (two) { lonely = 0; return; } lonely += Time.deltaTime; if (lonely > .8f) { ending = true; Net.I.SendEnd(side < 0 ? 255 : side); } /* a moment's grace, for two cars that wreck each other */
        }
        public void OnlineEnd(int team) { StopAllCoroutines(); if (Picking) { Picking = false; if (Menu.I.BackOpen) Menu.I.Hide(); HUD.Show(true); } winner = team; StartCoroutine(OnlineOver(team == myTeam)); }
        int winner; public string Champion { get { foreach (var s in roster) if (s.team == winner) return s.name; return "NOBODY"; } }
        /// <summary>Takes away what the host switched off, on every machine alike.</summary>
        void Strip(NetRules r)
        {
            int p = r.pick[NetRules.Pads]; foreach (var q in Pickup.All.ToArray()) if (p == 3 || p == 1 && (q.kind == PickupKind.Weapon || q.kind == PickupKind.Mines) || p == 2 && q.kind == PickupKind.Health) q.gameObject.SetActive(false);
            if (r[NetRules.Danger] == 0) { if (WreckingBall.I) WreckingBall.I.enabled = false; foreach (var v in Vent.All.ToArray()) v.enabled = false; }
        }
        IEnumerator OnlineOver(bool win)
        {
            phase = Phase.Cleared; HUD.Big(win ? (matchTeams ? "YOUR TEAM WINS" : Net.Arcade ? "YOU WIN" : "LAST ONE ROLLING") : Net.Arcade ? (matchTeams ? "THEIR TEAM WINS" : Champion.ToUpper() + " WINS") : "FIGHT OVER", 2.2f); AudioMan.UI(win ? "win" : "lose"); yield return new WaitForSeconds(2.8f); if (Net.I) Net.I.FightOver(); FinishMatch(win);
        }
    }
}
