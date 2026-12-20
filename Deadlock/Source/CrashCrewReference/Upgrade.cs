using System;
using UnityEngine;

namespace CrashCrew
{
	public class Upgrade
	{
		public string id;

		public string name;

		public string text;

		public Rarity rarity;

		public int max = 3;

		public Action<Mods> apply;

		private const Rarity C = Rarity.Common;

		private const Rarity R = Rarity.Rare;

		private const Rarity E = Rarity.Epic;

		public static readonly Upgrade[] All = new Upgrade[34]
		{
			U(Rarity.Common, "plate", "BOILERPLATE", "+20% armor", delegate(Mods m)
			{
				m.armor += 0.2f;
			}, 5),
			U(Rarity.Common, "hot", "HOT LOADS", "+25% machine gun damage", delegate(Mods m)
			{
				m.mg += 0.25f;
			}, 5),
			U(Rarity.Common, "iron", "BIG IRON", "+20% weapon damage", delegate(Mods m)
			{
				m.special += 0.2f;
			}, 5),
			U(Rarity.Common, "hands", "QUICK HANDS", "Weapons recharge 25% faster", delegate(Mods m)
			{
				m.recharge += 0.25f;
			}, 4),
			U(Rarity.Common, "ram", "BATTERING RAM", "+40% ramming damage", delegate(Mods m)
			{
				m.ram += 0.4f;
			}, 4),
			U(Rarity.Common, "nitro", "NITROUS", "Turbo refills 75% faster", delegate(Mods m)
			{
				m.turbo += 0.75f;
			}),
			U(Rarity.Common, "tune", "TUNED ENGINE", "+10% top speed and acceleration", delegate(Mods m)
			{
				m.speed += 0.1f;
				m.accel += 0.1f;
			}),
			U(Rarity.Common, "spall", "SPALL LINER", "Take 10% less damage", delegate(Mods m)
			{
				m.taken *= 0.9f;
			}, 4),
			U(Rarity.Common, "mines", "MINE LAYER", "+2 mines every fight", delegate(Mods m)
			{
				m.mines += 2;
			}),
			U(Rarity.Common, "scope", "IRON SIGHTS", "+10% chance to deal double damage", delegate(Mods m)
			{
				m.crit += 0.1f;
			}, 5),
			U(Rarity.Common, "magnet", "JUNK MAGNET", "Pull scrap from twice as far, +15% scrap", delegate(Mods m)
			{
				m.magnet += 1f;
				m.scrap += 0.15f;
			}, 2),
			U(Rarity.Common, "weld", "FIELD WELDS", "Repair 5 armor per kill", delegate(Mods m)
			{
				m.healOnKill += 5f;
			}, 4),
			U(Rarity.Rare, "tracer", "INCENDIARY ROUNDS", "Machine gun has a 12% chance to set rivals on fire", delegate(Mods m)
			{
				m.burn += 0.12f;
			}),
			U(Rarity.Rare, "shock", "ARC CAPACITOR", "Machine gun hits can jump lightning to 3 rivals", delegate(Mods m)
			{
				m.shock += 0.09f;
			}),
			U(Rarity.Rare, "chill", "TIRE SPIKES", "Machine gun hits slow rivals", delegate(Mods m)
			{
				m.chill += 0.05f;
			}, 2),
			U(Rarity.Rare, "barrels", "EXTRA BARRELS", "Multi-shot weapons fire more rounds", delegate(Mods m)
			{
				m.extraShots++;
			}),
			U(Rarity.Rare, "trail", "SCORCHED TIRES", "Turbo leaves a trail of fire", delegate(Mods m)
			{
				m.trail += 1f;
			}, 2),
			U(Rarity.Rare, "blast", "VOLATILE WRECKS", "Rivals explode when wrecked, hurting others", delegate(Mods m)
			{
				m.blast += 26f;
			}),
			U(Rarity.Rare, "slam", "SUSPENSION BOMB", "Landing from a jump sends out a shockwave", delegate(Mods m)
			{
				m.slam += 30f;
			}),
			U(Rarity.Rare, "rhino", "RHINO PLATING", "Take 45% less damage during turbo", delegate(Mods m)
			{
				m.boostGuard *= 0.55f;
			}, 2),
			U(Rarity.Rare, "eater", "CAR EATER", "Ramming repairs 4 armor", delegate(Mods m)
			{
				m.ramHeal += 4f;
			}),
			U(Rarity.Rare, "barrier", "SHIELD CELL", "A 40-point shield that recharges out of combat", delegate(Mods m)
			{
				m.barrier += 40f;
			}),
			U(Rarity.Rare, "weldr", "SELF-WELDER", "Repair 1.5 armor per second when out of combat", delegate(Mods m)
			{
				m.regen += 1.5f;
			}, 2),
			U(Rarity.Rare, "cluster", "CLUSTER MINES", "Mines burst into 3 bomblets, +40% mine damage", delegate(Mods m)
			{
				m.mineCluster += 3;
				m.mineDamage += 0.4f;
			}, 2),
			U(Rarity.Rare, "spare", "SPARE MAGAZINE", "Every weapon holds one more charge", delegate(Mods m)
			{
				m.charges++;
			}, 2),
			U(Rarity.Rare, "dozer", "BLAST PLOW", "Ramming sets off an explosion", delegate(Mods m)
			{
				m.ramBlast += 22f;
			}),
			U(Rarity.Rare, "spite", "SPITE SPIKES", "Rivals that ram you take the damage back", delegate(Mods m)
			{
				m.thorns += 1f;
			}, 2),
			U(Rarity.Epic, "drone", "GUN DRONE", "A drone orbits your car and shoots rivals", delegate(Mods m)
			{
				m.drones++;
			}),
			U(Rarity.Epic, "echo", "ECHO CHAMBER", "30% chance a weapon fires without using a charge", delegate(Mods m)
			{
				m.freeShot += 0.3f;
			}, 2),
			U(Rarity.Epic, "leech", "OIL LEECH", "Repair 3% of all damage you deal", delegate(Mods m)
			{
				m.leech += 0.03f;
			}, 2),
			U(Rarity.Epic, "rage", "REDLINE", "Deal up to 80% more damage as armor drops", delegate(Mods m)
			{
				m.rage += 0.8f;
			}, 2),
			U(Rarity.Epic, "glass", "GLASS CHASSIS", "+60% damage, but 25% less armor", delegate(Mods m)
			{
				m.damage += 0.6f;
				m.armor *= 0.75f;
			}, 2),
			U(Rarity.Epic, "exec", "KILL SHOT", "+20% double damage chance, doubles become triples", delegate(Mods m)
			{
				m.crit += 0.2f;
				m.critMult += 1f;
			}, 1),
			U(Rarity.Epic, "titan", "TITAN FRAME", "+50% armor and ramming, 8% slower", delegate(Mods m)
			{
				m.armor += 0.5f;
				m.ram += 0.5f;
				m.speed -= 0.08f;
			}, 2)
		};

		private static Upgrade U(Rarity r, string id, string name, string text, Action<Mods> a, int max = 3)
		{
			return new Upgrade
			{
				rarity = r,
				id = id,
				name = name,
				text = text,
				apply = a,
				max = max
			};
		}

		public static Upgrade Get(string id)
		{
			Upgrade[] all = All;
			foreach (Upgrade upgrade in all)
			{
				if (upgrade.id == id)
				{
					return upgrade;
				}
			}
			return All[0];
		}

		public static Color Tint(Rarity r)
		{
			return r switch
			{
				Rarity.Rare => new Color(0.25f, 0.62f, 1f), 
				Rarity.Common => new Color(0.62f, 0.68f, 0.74f), 
				_ => new Color(1f, 0.62f, 0.1f), 
			};
		}
	}
}
