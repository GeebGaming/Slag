using System;

namespace CrashCrew
{
	public class RoadEvent
	{
		public string title;

		public string text;

		public Choice[] choices;

		public static readonly RoadEvent[] All = new RoadEvent[7]
		{
			new RoadEvent
			{
				title = "STRANDED HAULER",
				text = "A cargo truck sits jackknifed across the road. The driver waves you down. Its trailer is still full.",
				choices = new Choice[3]
				{
					Ch("Tow him out. Lose 30 scrap, he'll owe you.", delegate(RunState s, Random r)
					{
						s.scrap -= 30;
						return Give(s, r, Rarity.Rare);
					}, (RunState s) => s.scrap >= 30),
					Ch("Rob him. He's armed: lose 12% armor.", delegate(RunState s, Random r)
					{
						s.Heal(-0.12f);
						s.scrap += 70;
						return "He got three shots off. You got 70 scrap.";
					}),
					Ch("Drive past.", (RunState s, Random r) => "You keep your eyes on the road.")
				}
			},
			new RoadEvent
			{
				title = "BACK-ALLEY MECHANIC",
				text = "\"Give me something off that car,\" she says, \"and I'll bolt on something better. No refunds.\"",
				choices = new Choice[3]
				{
					Ch("Trade a random upgrade for a better one.", delegate(RunState s, Random r)
					{
						int index = r.Next(s.ups.Count);
						Upgrade upgrade = Upgrade.Get(s.ups[index]);
						s.ups.RemoveAt(index);
						return "She pulls off " + upgrade.name + ". " + Give(s, r, (upgrade.rarity == Rarity.Common) ? Rarity.Rare : Rarity.Epic);
					}, (RunState s) => s.ups.Count > 0),
					Ch("Pay 25 scrap for a patch job. Repair 20%.", delegate(RunState s, Random r)
					{
						s.scrap -= 25;
						s.Heal(0.2f);
						return "Ugly, but it holds.";
					}, (RunState s) => s.scrap >= 25),
					Ch("Leave.", (RunState s, Random r) => "She shrugs and goes back to welding.")
				}
			},
			new RoadEvent
			{
				title = "TOLL BOOTH",
				text = "Somebody built a toll booth out of three buses and a cannon. The sign says forty scrap.",
				choices = new Choice[2]
				{
					Ch("Pay 40 scrap. They repair 15% as thanks.", delegate(RunState s, Random r)
					{
						s.scrap -= 40;
						s.Heal(0.15f);
						return "A receipt, even. Very professional.";
					}, (RunState s) => s.scrap >= 40),
					Ch("Ram straight through. Lose 15% armor.", delegate(RunState s, Random r)
					{
						s.Heal(-0.15f);
						s.scrap += 55;
						return "The cash box lands on your hood. +55 scrap.";
					})
				}
			},
			new RoadEvent
			{
				title = "FIGHT PROMOTER",
				text = "A man in a torn tuxedo leans into your window. \"The crowd wants blood. I can make the next one worth your while.\"",
				choices = new Choice[2]
				{
					Ch("Take the bet. Next fight is harder, with double scrap.", delegate(RunState s, Random r)
					{
						s.bet = true;
						return "\"Beautiful. Break a leg. Ideally somebody else's.\"";
					}),
					Ch("Take his tip money instead. +20 scrap.", delegate(RunState s, Random r)
					{
						s.scrap += 20;
						return "He looks disappointed in you.";
					})
				}
			},
			new RoadEvent
			{
				title = "WEAPONS CACHE",
				text = "Behind a collapsed wall you find a crate stenciled PROPERTY OF THE LANDLORD. It's ticking.",
				choices = new Choice[2]
				{
					Ch("Crack it open. Half the time it blows up for 15% armor.", delegate(RunState s, Random r)
					{
						bool flag = r.NextDouble() < 0.5;
						if (flag)
						{
							s.Heal(-0.15f);
						}
						for (int i = 0; i < 60; i++)
						{
							int num = r.Next(6);
							if (s.weapons[num] < 4 && (s.weapons[num] != 0 || s.WeaponCount < 3))
							{
								s.weapons[num]++;
								return (flag ? "It blows up in your face, but " : "The ticking was a wristwatch. ") + GameTuning.I.weapons[num].name + ((s.weapons[num] > 1) ? " levels up." : " is yours.");
							}
						}
						s.scrap += 80;
						return "Only spare parts. +80 scrap.";
					}),
					Ch("Not a chance.", (RunState s, Random r) => "It's still ticking as you pull away.")
				}
			},
			new RoadEvent
			{
				title = "SCRAP SHRINE",
				text = "Hundreds of hubcaps hang from a dead tree. People leave an offering for luck. The last one left a working engine.",
				choices = new Choice[3]
				{
					Ch("Offer 50 scrap.", delegate(RunState s, Random r)
					{
						s.scrap -= 50;
						return Give(s, r, (!(r.NextDouble() < 0.35)) ? Rarity.Rare : Rarity.Epic);
					}, (RunState s) => s.scrap >= 50),
					Ch("Offer blood. Lose 20% armor.", delegate(RunState s, Random r)
					{
						s.Heal(-0.2f);
						return Give(s, r, (!(r.NextDouble() < 0.25)) ? Rarity.Rare : Rarity.Epic);
					}, (RunState s) => s.hp > 0.25f),
					Ch("Take some hubcaps. +25 scrap.", delegate(RunState s, Random r)
					{
						s.scrap += 25;
						return "They clink at you accusingly.";
					})
				}
			},
			new RoadEvent
			{
				title = "ABANDONED GARAGE",
				text = "The lights still work, and so does the lift. You have time to do one thing properly.",
				choices = new Choice[3]
				{
					Ch("Repair 30% armor.", delegate(RunState s, Random r)
					{
						s.Heal(0.3f);
						return "Good as almost new.";
					}),
					Ch("Strip it for parts. A common upgrade.", (RunState s, Random r) => Give(s, r, Rarity.Common)),
					Ch("Sell the lift. +45 scrap.", delegate(RunState s, Random r)
					{
						s.scrap += 45;
						return "Somebody is going to be furious.";
					})
				}
			}
		};

		private static Choice Ch(string l, Func<RunState, Random, string> a, Func<RunState, bool> can = null)
		{
			return new Choice
			{
				label = l,
				act = a,
				can = can
			};
		}

		private static string Give(RunState s, Random r, Rarity q)
		{
			for (int i = 0; i < 300; i++)
			{
				Upgrade upgrade = Upgrade.All[r.Next(Upgrade.All.Length)];
				if (upgrade.rarity == q && s.Count(upgrade.id) < upgrade.max)
				{
					s.ups.Add(upgrade.id);
					return "You got " + upgrade.name + ". " + upgrade.text + ".";
				}
			}
			s.scrap += 60;
			return "Nothing useful left, so you sold it for 60 scrap.";
		}
	}
}
