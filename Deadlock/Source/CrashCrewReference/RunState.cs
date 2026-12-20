using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	[Serializable]
	public class RunState
	{
		public const int Acts = 3;

		public const int Rows = 7;

		public const int Cols = 5;

		public const int MaxWeapons = 3;

		public int seed;

		public int car;

		public int paint;

		public int heat;

		public int act;

		public int row = -1;

		public int col = 2;

		public int scrap;

		public int kills;

		public int fights;

		public int rerolls;

		public float hp = 1f;

		public float time;

		public bool daily;

		public bool bet;

		public List<string> ups = new List<string>();

		public int[] weapons = new int[6];

		public List<int> path = new List<int>();

		public List<int> seen = new List<int>();

		public int Depth => act * 7 + Mathf.Max(0, row);

		public int WeaponCount
		{
			get
			{
				int num = 0;
				int[] array = weapons;
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i] > 0)
					{
						num++;
					}
				}
				return num;
			}
		}

		public float MaxHealth => GameTuning.I.vehicles[car].armor * GameTuning.I.armorScale * Build().armor;

		public int Count(string id)
		{
			int num = 0;
			foreach (string up in ups)
			{
				if (up == id)
				{
					num++;
				}
			}
			return num;
		}

		public Mods Build()
		{
			Mods mods = new Mods();
			foreach (string up in ups)
			{
				Upgrade.Get(up).apply(mods);
			}
			mods.speed = Mathf.Max(0.6f, mods.speed);
			return mods;
		}

		public System.Random Rng(int salt)
		{
			int num = ((seed * 486187739 + act) * 486187739 + row * 7 + col) * 486187739 + salt;
			int num2 = (num ^ (num >> 13)) * 1540483477;
			return new System.Random(num2 ^ (num2 >> 15));
		}

		public void Take(Offer o)
		{
			if (o.up != null)
			{
				ups.Add(o.up.id);
			}
			else
			{
				weapons[o.weapon]++;
			}
		}

		public void Heal(float f)
		{
			hp = Mathf.Clamp(hp + f, 0.05f, 1f);
		}

		public List<Offer> Offers(int count, int salt, float luck, bool weaponFirst = false)
		{
			System.Random random = Rng(salt);
			List<Offer> list = new List<Offer>();
			luck += Build().luck;
			for (int i = 0; list.Count < count && i < 400; i++)
			{
				Offer offer;
				if ((weaponFirst && list.Count == 0) || random.NextDouble() < 0.17)
				{
					int num = random.Next(6);
					if (weapons[num] >= 4 || (weapons[num] == 0 && WeaponCount >= 3))
					{
						continue;
					}
					offer = new Offer
					{
						weapon = num
					};
				}
				else
				{
					double num2 = random.NextDouble() + (double)luck;
					Rarity rarity = ((num2 > 1.03 - (double)act * 0.03) ? Rarity.Epic : ((num2 > 0.68 - (double)act * 0.05) ? Rarity.Rare : Rarity.Common));
					Upgrade upgrade = Upgrade.All[random.Next(Upgrade.All.Length)];
					if (upgrade.rarity != rarity || Count(upgrade.id) >= upgrade.max)
					{
						if (i < 300)
						{
							i++;
						}
						if (upgrade.rarity != rarity || Count(upgrade.id) >= upgrade.max)
						{
							continue;
						}
					}
					offer = new Offer
					{
						up = upgrade
					};
				}
				bool flag = false;
				foreach (Offer item in list)
				{
					if (item.up == offer.up && item.weapon == offer.weapon)
					{
						flag = true;
					}
				}
				if (!flag)
				{
					offer.price = Mathf.RoundToInt((float)((offer.up == null) ? 70 : ((offer.up.rarity == Rarity.Common) ? 40 : ((offer.up.rarity == Rarity.Rare) ? 70 : 120))) * (1f + (float)act * 0.25f) * (0.9f + (float)random.NextDouble() * 0.25f));
					list.Add(offer);
				}
			}
			return list;
		}

		private static bool Below(MapNode[,] g, int y, int c, NodeType t)
		{
			for (int i = 0; i < 5; i++)
			{
				MapNode mapNode = g[y - 1, i];
				if (mapNode != null && mapNode.type == t && mapNode.next.Contains(c))
				{
					return true;
				}
			}
			return false;
		}

		public MapNode[,] Map()
		{
			int num = row;
			int num2 = col;
			row = 0;
			col = 0;
			System.Random random = Rng(9001);
			row = num;
			col = num2;
			MapNode[,] array = new MapNode[7, 5];
			for (int i = 0; i < 5; i++)
			{
				int num3 = ((i < 3) ? (i * 2) : random.Next(5));
				for (int j = 0; j < 6; j++)
				{
					if (array[j, num3] == null)
					{
						array[j, num3] = new MapNode
						{
							row = j,
							col = num3
						};
					}
					int num4 = ((j == 5) ? 2 : Mathf.Clamp(num3 + random.Next(-1, 2), 0, 4));
					if (j < 5 && num4 != num3 && array[j, num4] != null && array[j, num4].next.Contains(num3))
					{
						num4 = num3;
					}
					if (!array[j, num3].next.Contains(num4))
					{
						array[j, num3].next.Add(num4);
					}
					num3 = num4;
				}
			}
			array[6, 2] = new MapNode
			{
				row = 6,
				col = 2,
				type = NodeType.Boss
			};
			for (int k = 0; k < 6; k++)
			{
				for (int l = 0; l < 5; l++)
				{
					if (array[k, l] != null)
					{
						double num5 = random.NextDouble();
						NodeType type = k switch
						{
							0 => NodeType.Fight, 
							5 => (l % 2 == 0) ? NodeType.Repair : NodeType.Shop, 
							_ => (!(num5 < 0.44)) ? ((!(num5 < 0.6)) ? ((num5 < 0.82) ? NodeType.Event : ((num5 < 0.92) ? NodeType.Shop : NodeType.Crate)) : ((k >= 2 && !Below(array, k, l, NodeType.Elite)) ? NodeType.Elite : NodeType.Fight)) : NodeType.Fight, 
						};
						array[k, l].type = type;
					}
				}
			}
			return array;
		}

		public void Save()
		{
			PlayerPrefs.SetString("run", JsonUtility.ToJson(this));
			PlayerPrefs.Save();
		}

		public static RunState Load()
		{
			string text = PlayerPrefs.GetString("run", "");
			if (text.Length < 5)
			{
				return null;
			}
			try
			{
				RunState runState = JsonUtility.FromJson<RunState>(text);
				return (runState != null && runState.weapons != null && runState.weapons.Length == 6) ? runState : null;
			}
			catch
			{
				return null;
			}
		}

		public static void Delete()
		{
			PlayerPrefs.DeleteKey("run");
			PlayerPrefs.Save();
		}
	}
}
