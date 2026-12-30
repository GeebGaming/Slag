using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>A bad part: something wrong with the car that stays until it is pulled off. A run carries at most RunState.MaxBad of them, and never two alike.</summary>
    public class BadPart
    {
        public string id, name, text; public Action<Mods> apply;
        static BadPart B(string id, string name, string text, Action<Mods> a) { return new BadPart { id = id, name = name, text = text, apply = a }; }
        public static readonly BadPart[] All =
        {
            B("bad_axle", "BENT AXLE", "The car pulls to one side", m => m.bent = .055f),
            B("bad_tank", "LEAKY TANK", "Turbo refills half as fast", m => m.turbo *= .5f),
            B("bad_loader", "JAMMED LOADER", "Roof guns recharge 30% slower", m => m.recharge *= .7f),
            B("bad_frame", "RUSTED FRAME", "20% less armor", m => m.armor *= .8f),
            B("bad_tires", "BALD TIRES", "Less grip, and tires pop sooner", m => { m.grip = .55f; m.tire *= .6f; }),
            B("bad_wires", "BAD WIRING", "Machine gun overheats 50% faster", m => m.mgHeat *= 1.5f),
            B("bad_muffler", "LOUD MUFFLER", "Bigger gangs turn up", m => m.loud = true),
            B("bad_tracker", "TRACKER", "Artillery keeps finding you", m => m.tracked = true),
            B("bad_line", "SPLIT FUEL LINE", "Armor slowly drops to half in a fight", m => m.bleed = .004f),
            B("bad_debt", "OLD DEBT", "35% less scrap", m => m.scrap *= .65f),
        };
        /// <summary>Null when there is no bad part with this id.</summary>
        public static BadPart Get(string id) { foreach (var b in All) if (b.id == id) return b; return null; }
        /// <summary>How many cars in this fight have a loud muffler. Online that is everybody's.</summary>
        public static bool Loud(RunState r) { const string id = "bad_muffler"; if (!Net.Road) return r.curses.Contains(id); var f = Net.I.fight; if (f != null) foreach (var g in f.rigs) if (g.bad.Contains(id)) return true; return false; }
    }

    public partial class RunState
    {
        public const int MaxBad = 3;
        /// <summary>A bad part this car does not have yet, or null when there is no room for another.</summary>
        public BadPart RollBad(System.Random r, List<string> not = null)
        {
            if (curses.Count >= MaxBad) return null; var l = new List<BadPart>(); foreach (var b in BadPart.All) if (!curses.Contains(b.id) && (not == null || !not.Contains(b.id))) l.Add(b); return l.Count == 0 ? null : l[r.Next(l.Count)];
        }
        public bool AddBad(BadPart b) { if (b == null || curses.Count >= MaxBad || curses.Contains(b.id)) return false; curses.Add(b.id); return true; }
        /// <summary>Pulls one off and says which. The oldest when no id is given.</summary>
        public BadPart PullBad(string id = null) { if (curses.Count == 0) return null; if (id == null) id = curses[0]; return curses.Remove(id) ? BadPart.Get(id) : null; }
        public string BadNames { get { string s = ""; foreach (var c in curses) { var b = BadPart.Get(c); if (b != null) s += (s == "" ? "" : ", ") + b.name; } return s; } }
        /// <summary>What a workshop asks to pull off one bad part.</summary>
        public int PullPrice { get { return 40 + act * 10; } }

        /// <summary>The black market's stock: strong parts, each with a bad part bolted to it. A car that has no room for more junk pays in scrap instead.</summary>
        public List<Offer> Contraband()
        {
            var all = Offers(12, 900, .42f); var l = all.FindAll(o => o.Rarity != Rarity.Common); foreach (var o in all) if (l.Count < 3 && !l.Contains(o)) l.Add(o); if (l.Count > 3) l.RemoveRange(3, l.Count - 3); var r = Rng(901 + Net.Me * 7919); var used = new List<string>(); foreach (var o in l) { o.bad = RollBad(r, used); if (o.bad != null) used.Add(o.bad.id); o.price = o.bad != null ? 0 : Mathf.RoundToInt(o.price * 1.4f); } return l;
        }
    }

    public partial class RoadEvent
    {
        static string Bad(RunState s, System.Random r, BadPart b = null)
        {
            if (b != null && s.curses.Contains(b.id) || b == null) b = s.RollBad(r); if (b != null && s.AddBad(b)) return "Now you are stuck with a bad part: " + b.name + ". " + b.text + ".";
            s.Heal(-.12f); return "There is no room left for more junk on this car, so it tears off 12% armor instead.";
        }
        static string Lose(RunState s, System.Random r) { if (s.ups.Count == 0) { s.Heal(-.15f); return "There was nothing to lose but 15% armor."; } int i = r.Next(s.ups.Count); var u = Upgrade.Get(s.ups[i]); s.ups.RemoveAt(i); return "You lost " + u.name + "."; }
        static string Pull(RunState s, string id = null) { var b = s.PullBad(id); return b == null ? "" : b.name + " is gone."; }

        /// <summary>The stops added with the longer road. Every label says what it costs and what the odds are.</summary>
        static RoadEvent[] More()
        {
            return new[]
            {
                new RoadEvent { title = "SABOTEUR", text = "Somebody was under your car while you slept. Half the bolts are loose, and there's a note on the dash: PAY UP.", choices = new[] {
                    Ch("Pay 45 scrap. He puts the bolts back.", (s, r) => { s.scrap -= 45; return "He tips his hat. He even cleaned the windshield."; }, s => s.scrap >= 45), Ch("Chase him down. Lose 15% armor.", (s, r) => { s.Heal(-.15f); s.scrap += 30; return "You run him off the road and take his wallet. +30 scrap."; }), Ch("Ignore the note. Get a bad part.", (s, r) => "Two miles later you hear it. " + Bad(s, r)) } },
                new RoadEvent { title = "LOT THIRTEEN", text = "\"Sold as seen!\" yells the auctioneer. Under the tarp is something big. Something under it is also dripping.", choices = new[] {
                    Ch("Buy it for 30 scrap. Rare upgrade, 1 in 3 has a bad part too.", (s, r) => { s.scrap -= 30; string g = Give(s, r, Rarity.Rare); return r.NextDouble() < 1 / 3.0 ? g + " " + Bad(s, r) : g + " And nothing else was wrong with it."; }, s => s.scrap >= 30), Ch("Steal it while he counts. Rare upgrade and a bad part.", (s, r) => Give(s, r, Rarity.Rare) + " " + Bad(s, r)), Ch("Walk away.", (s, r) => "The next bidder's car catches fire on the way out.") } },
                new RoadEvent { title = "THE SURGEON", text = "A woman in a welding mask points at your car with a bone saw. \"I take out what's sick. Now and then I take out what isn't.\"", choices = new[] {
                    Ch("Have one bad part cut out. Lose 10% armor.", (s, r) => { s.Heal(-.1f); return Pull(s) + " She keeps it in a jar."; }, s => s.curses.Count > 0), Ch("Have every bad part cut out. Lose a random upgrade.", (s, r) => { int n = s.curses.Count; s.curses.Clear(); return (n == 1 ? "The bad part is gone. " : "All " + n + " bad parts are gone. ") + Lose(s, r); }, s => s.curses.Count > 0 && s.ups.Count > 0), Ch("Sell her a random upgrade for 80 scrap.", (s, r) => { s.scrap += 80; return "She doesn't say what it's for. " + Lose(s, r) + " +80 scrap."; }, s => s.ups.Count > 0), Ch("Leave quickly.", (s, r) => "She waves the saw goodbye.") } },
                new RoadEvent { title = "THE EMPTY HEARSE", text = "A black hearse idles at the crossroads. Nobody is in it. On the driver's seat sits the best part you've seen all year.", choices = new[] {
                    Ch("Take it. An epic upgrade and a bad part.", (s, r) => Give(s, r, Rarity.Epic) + " The hearse's horn sounds once. " + Bad(s, r)), Ch("Take only the hubcaps. +35 scrap.", (s, r) => { s.scrap += 35; return "The headlights follow you down the road."; }), Ch("Drive on and don't look back.", (s, r) => "You look back. It's gone.") } },
                new RoadEvent { title = "LUG NUT DICE", text = "An old man rattles five lug nuts in a tin cup. \"Odd or even, driver? I never cheat before noon.\"", choices = new[] {
                    Ch("Bet 40 scrap. Half the time you win 90 back.", (s, r) => { s.scrap -= 40; if (r.NextDouble() < .5) { s.scrap += 90; return "Even! He counts out 90 scrap, very slowly."; } return "Odd. Your 40 scrap goes into the cup."; }, s => s.scrap >= 40), Ch("Bet a random upgrade. Half the time you get an epic one.", (s, r) => { if (r.NextDouble() < .5) return "Even! " + Give(s, r, Rarity.Epic); return "Odd. " + Lose(s, r); }, s => s.ups.Count > 0), Ch("Keep your hands on the wheel.", (s, r) => "\"Smart,\" he says, and rolls five sixes. They're lug nuts. They have six sides.") } },
                new RoadEvent { title = "SINKHOLE", text = "The road ahead drops away with a groan. It's getting wider while you look at it.", choices = new[] {
                    Ch("Floor it. 2 in 3 you clear it, or lose 22% armor.", (s, r) => { if (r.NextDouble() < 2 / 3.0) return "All four wheels land. Two of them on road."; s.Heal(-.22f); return "Not quite. The far edge takes 22% of your armor."; }), Ch("Lighten the car: throw out a random upgrade.", (s, r) => Lose(s, r) + " You sail over with a yard to spare.", s => s.ups.Count > 0), Ch("Crawl around the edge. Lose 25 scrap out the back.", (s, r) => { s.scrap -= 25; return "You hear every coin hit the bottom."; }, s => s.scrap >= 25) } },
                new RoadEvent { title = "THE CLAW", text = "A crane as tall as a church swings over the road and its magnet hums. Your car starts to lift.", choices = new[] {
                    Ch("Let it have a random upgrade.", (s, r) => "Bolts pop one by one. " + Lose(s, r), s => s.ups.Count > 0), Ch("Open the trunk. Lose half your scrap.", (s, r) => { int n = s.scrap / 2; s.scrap -= n; return "A glittering cloud of " + n + " scrap flies up and away."; }, s => s.scrap >= 20), Ch("Ram the crane. Lose 20% armor, +60 scrap.", (s, r) => { s.Heal(-.2f); s.scrap += 60; return "It folds in half. You help yourself to 60 scrap."; }) } },
                new RoadEvent { title = "ROADSIDE PREACHER", text = "He stands on a burnt-out bus and blesses every car that passes. \"Repent! And check your oil!\"", choices = new[] {
                    Ch("Be blessed. One bad part falls off, or repair 12%.", (s, r) => { if (s.curses.Count > 0) return Pull(s) + " Praise be."; s.Heal(.12f); return "Your car had no sins to confess. It does feel better, though."; }), Ch("Rob the collection plate. +70 scrap and a bad part.", (s, r) => { s.scrap += 70; return "Thunder, on a clear day. " + Bad(s, r); }) } },
                new RoadEvent { title = "TEST PILOT WANTED", text = "Three engineers in singed lab coats hold up a prototype. \"It works,\" says the first. \"Mostly,\" says the second. The third says nothing. The third is on fire.", choices = new[] {
                    Ch("Try the prototype. 2 in 3 an epic upgrade, or a bad part.", (s, r) => r.NextDouble() < 2 / 3.0 ? "It works! " + Give(s, r, Rarity.Epic) : "It doesn't. " + Bad(s, r)), Ch("Ask for something tested. A common upgrade.", (s, r) => Give(s, r, Rarity.Common)) } },
                new RoadEvent { title = "FRESH PILEUP", text = "Twelve cars in one ditch, still ticking as they cool. Whoever did this may come back.", choices = new[] {
                    Ch("Grab what's loose. +30 scrap.", (s, r) => { s.scrap += 30; return "In and out before the dust settles."; }), Ch("Dig for something good. Rare upgrade, half the time lose 20% armor.", (s, r) => { string g = Give(s, r, Rarity.Rare); if (r.NextDouble() < .5) { s.Heal(-.2f); return g + " They came back. You lost 20% armor getting out."; } return g + " Nobody came."; }) } },
                new RoadEvent { title = "CHOP SHOP", text = "\"We buy, we sell, we don't ask,\" says the sign. It used to be a road sign. It used to be your road sign.", choices = new[] {
                    Ch("Sell a random upgrade for 75 scrap.", (s, r) => { s.scrap += 75; return Lose(s, r) + " +75 scrap."; }, s => s.ups.Count > 0), Ch("Pay 30 scrap to have a bad part pulled.", (s, r) => { s.scrap -= 30; return Pull(s) + " They throw it on the pile with the others."; }, s => s.curses.Count > 0 && s.scrap >= 30), Ch("Buy a mystery box for 25. 2 in 3 common, 1 in 3 rare.", (s, r) => { s.scrap -= 25; return Give(s, r, r.NextDouble() < 1 / 3.0 ? Rarity.Rare : Rarity.Common); }, s => s.scrap >= 25), Ch("Leave.", (s, r) => "You count your wheels on the way out. Four. Good.") } },
                new RoadEvent { title = "BLACK RAIN", text = "The clouds are the wrong color. The first drop lands on your hood and eats straight through it.", choices = new[] {
                    Ch("Drive through it. Get a RUSTED FRAME.", (s, r) => { s.scrap += 20; return "You find 20 scrap in a puddle, so there's that. " + Bad(s, r, BadPart.Get("bad_frame")); }), Ch("Buy a tarp from a man selling tarps. 35 scrap.", (s, r) => { s.scrap -= 35; return "He controls the tarps. You suspect he controls the rain."; }, s => s.scrap >= 35), Ch("Wait in a cave. Something in there takes a random upgrade.", (s, r) => Lose(s, r) + " You hear it humming happily in the dark.", s => s.ups.Count > 0) } },
            };
        }
        static RoadEvent[] Join(RoadEvent[] a, RoadEvent[] b) { var l = new List<RoadEvent>(a); l.AddRange(b); return l.ToArray(); }
    }
}
