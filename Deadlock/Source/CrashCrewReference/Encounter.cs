using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class Encounter : MonoBehaviour
	{
		public Goal goal;

		public NodeType type;

		public float timer;

		public float budget;

		public float startBudget;

		public readonly List<Destructible> depots = new List<Destructible>();

		public Vehicle boss;

		private GameManager G;

		private RunState run;

		private System.Random rnd;

		private float next;

		private float pool;

		private int pending;

		private int elites;

		private bool done;

		private bool bet;

		private int depth;

		private bool bossSpawned;

		private int phase;

		private float ability = 5f;

		private float swap = 4f;

		public float Cap
		{
			get
			{
				GameTuning i = GameTuning.I;
				return Mathf.Min(i.aliveMax, i.aliveBase + depth / 4 + ((goal == Goal.HoldOut) ? 1 : 0) + (bet ? 1 : 0));
			}
		}

		public string Title
		{
			get
			{
				if (goal != Goal.Boss)
				{
					if (goal != Goal.WipeOut)
					{
						if (goal != Goal.HoldOut)
						{
							return "DEMOLITION";
						}
						return "HOLD OUT";
					}
					if (type != NodeType.Elite)
					{
						return "WIPE THEM OUT";
					}
					return "ELITE HUNT";
				}
				return EnemyKind.BossName[run.act];
			}
		}

		public string Brief
		{
			get
			{
				if (goal != Goal.Boss)
				{
					if (goal != Goal.WipeOut)
					{
						if (goal != Goal.HoldOut)
						{
							return "Destroy the fuel depots. The gang won't stop coming";
						}
						return "Survive until the timer runs out";
					}
					return "Wreck the whole gang";
				}
				return "Wreck the boss to clear the act";
			}
		}

		public string Status
		{
			get
			{
				if (goal != Goal.Boss)
				{
					if (goal != Goal.HoldOut)
					{
						if (goal != Goal.Demolition)
						{
							return Left + ((Left == 1) ? " RIVAL LEFT" : " RIVALS LEFT");
						}
						return depots.Count + ((depots.Count == 1) ? " DEPOT LEFT" : " DEPOTS LEFT");
					}
					return "SURVIVE  " + Mathf.CeilToInt(Mathf.Max(0f, timer));
				}
				return "WRECK THE BOSS";
			}
		}

		private int Left => G.EnemiesAlive + pending + elites + Mathf.CeilToInt(Mathf.Max(0f, budget) / AvgCost);

		private float AvgCost
		{
			get
			{
				float num = 0f;
				int num2 = 0;
				EnemyKind[] all = EnemyKind.All;
				foreach (EnemyKind enemyKind in all)
				{
					if (enemyKind.minDepth <= depth)
					{
						num += enemyKind.cost;
						num2++;
					}
				}
				return num / (float)num2;
			}
		}

		public static Encounter Create(GameManager g, NodeType type)
		{
			Encounter encounter = new GameObject("Encounter").AddComponent<Encounter>();
			encounter.G = g;
			encounter.run = g.run;
			encounter.type = type;
			encounter.rnd = g.run.Rng(77);
			encounter.depth = g.run.Depth;
			encounter.bet = g.run.bet;
			g.run.bet = false;
			GameTuning i = GameTuning.I;
			double num = encounter.rnd.NextDouble();
			encounter.goal = ((type == NodeType.Boss) ? Goal.Boss : ((type != NodeType.Elite && encounter.depth != 0 && !(num < 0.5)) ? ((num < 0.75) ? Goal.HoldOut : Goal.Demolition) : Goal.WipeOut));
			encounter.budget = (i.budgetBase + i.budgetPerRow * (float)encounter.depth) * (encounter.bet ? 1.35f : 1f) * (1f + 0.08f * (float)encounter.run.heat);
			encounter.startBudget = encounter.budget;
			encounter.pool = encounter.budget * i.scrapPerCost * (float)((!encounter.bet) ? 1 : 2);
			encounter.elites = ((type == NodeType.Elite) ? (1 + g.run.act / 2) : (encounter.bet ? 1 : 0));
			encounter.timer = 45 + g.run.act * 8;
			if (encounter.goal == Goal.Demolition)
			{
				encounter.PlaceDepots();
			}
			if (type == NodeType.Elite)
			{
				encounter.budget *= 0.6f;
			}
			return encounter;
		}

		private void PlaceDepots()
		{
			for (int i = 0; i < 3; i++)
			{
				Vector3 position = Vector3.zero;
				float num = -1f;
				for (int j = 0; j < 24; j++)
				{
					Vector3 vector = G.arena.nav.Random();
					float num2 = Vector3.Distance(vector, G.arena.playerStart);
					foreach (Destructible depot in depots)
					{
						num2 = Mathf.Min(num2, Vector3.Distance(vector, depot.transform.position));
					}
					if (num2 > num)
					{
						num = num2;
						position = vector;
					}
				}
				GameObject gameObject = new GameObject("Depot");
				gameObject.transform.SetParent(G.arena.transform, worldPositionStays: false);
				gameObject.transform.position = position;
				Material mat = Assets.Surface("metal", new Color(0.9f, 0.2f, 0.12f), 0.5f, 0.2f);
				Mesh mesh = Geo.Cylinder(1.7f, 4.4f, 18);
				Geo.Obj("Tank", mesh, mat, gameObject.transform, Vector3.up * 2.2f, Quaternion.identity);
				Geo.Obj("Band", Geo.Cylinder(1.74f, 0.8f, 18), Assets.Surface("hazard", Color.white), gameObject.transform, Vector3.up * 2.4f, Quaternion.identity);
				Geo.Obj("Cap", Geo.Cylinder(1.7f, 0.6f, 18, 0.6f), mat, gameObject.transform, Vector3.up * 4.7f, Quaternion.identity);
				Geo.Obj("Lamp", Geo.Cylinder(0.3f, 0.5f, 8), Assets.Surface("", new Color(1f, 0.2f, 0.1f), 0f, 0f, 5f), gameObject.transform, Vector3.up * 5.2f, Quaternion.identity);
				CapsuleCollider capsuleCollider = gameObject.AddComponent<CapsuleCollider>();
				capsuleCollider.center = Vector3.up * 2.2f;
				capsuleCollider.radius = 1.7f;
				capsuleCollider.height = 5f;
				Destructible destructible = gameObject.AddComponent<Destructible>();
				destructible.depot = true;
				destructible.hp = (destructible.maxHp = 130f * (1f + (float)depth * 0.07f));
				depots.Add(destructible);
			}
		}

		public Destructible NearestDepot(Vector3 p)
		{
			Destructible result = null;
			float num = 1E+09f;
			foreach (Destructible depot in depots)
			{
				if ((bool)depot && (depot.transform.position - p).sqrMagnitude < num)
				{
					num = (depot.transform.position - p).sqrMagnitude;
					result = depot;
				}
			}
			return result;
		}

		public void DepotDown(Destructible d)
		{
			depots.Remove(d);
			HUD.Toast((depots.Count == 0) ? "ALL DEPOTS DOWN" : "DEPOT DOWN", new Color(1f, 0.6f, 0.2f));
			ScrapBit.Burst(d.transform.position, 6 + run.act * 3);
		}

		private void Update()
		{
			if (!G.Fighting || done)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			next -= deltaTime;
			if (goal == Goal.HoldOut)
			{
				timer -= deltaTime;
			}
			bool num;
			if (goal != Goal.Boss)
			{
				if (goal != Goal.HoldOut)
				{
					if (goal != Goal.Demolition)
					{
						if (!(budget <= 0f) || elites > 0 || pending != 0)
						{
							goto IL_0152;
						}
						num = G.EnemiesAlive == 0;
					}
					else
					{
						num = depots.Count == 0;
					}
				}
				else
				{
					num = timer <= 0f;
				}
			}
			else
			{
				if (boss == null && pending == 0 && bossSpawned)
				{
					goto IL_00f1;
				}
				if (!(boss != null))
				{
					goto IL_0152;
				}
				num = !boss.Alive;
			}
			if (num)
			{
				goto IL_00f1;
			}
			goto IL_0152;
			IL_0152:
			if (goal == Goal.Boss)
			{
				if (!bossSpawned)
				{
					SpawnBoss();
				}
				return;
			}
			int num2 = G.EnemiesAlive + pending;
			bool flag = goal != Goal.WipeOut;
			if (!(next > 0f) && !((float)num2 >= Cap) && (flag || !(budget <= 0f) || elites > 0))
			{
				next = (flag ? Mathf.Lerp(2.6f, 1.3f, (float)depth / 20f) : ((num2 < 2) ? 0.35f : 1.5f));
				bool flag2 = elites > 0 && (budget < startBudget * 0.5f || type == NodeType.Elite);
				if (flag2)
				{
					elites--;
				}
				EnemyKind enemyKind = Pick();
				if (!flag2 && !flag)
				{
					budget -= enemyKind.cost;
				}
				StartCoroutine(Drop(enemyKind, flag2));
			}
			return;
			IL_00f1:
			done = true;
			Vehicle[] array = G.vehicles.ToArray();
			foreach (Vehicle vehicle in array)
			{
				if ((bool)vehicle && !vehicle.isPlayer && vehicle.Alive)
				{
					vehicle.SelfDestruct();
				}
			}
			G.Cleared();
		}

		private EnemyKind Pick()
		{
			float num = ((goal == Goal.WipeOut) ? (Mathf.Max(1f, budget) + 1f) : 99f);
			for (int i = 0; i < 60; i++)
			{
				EnemyKind enemyKind = EnemyKind.All[rnd.Next(EnemyKind.All.Length)];
				if (enemyKind.minDepth <= depth && !(enemyKind.cost > num) && (!(enemyKind.cost <= 1.5f) || !(rnd.NextDouble() < (double)((float)depth * 0.03f))))
				{
					return enemyKind;
				}
			}
			return EnemyKind.All[0];
		}

		private Vector3 Spot(float min, float max)
		{
			Vector3 position = G.player.transform.position;
			Vector3 result = G.arena.nav.Random();
			for (int i = 0; i < 30; i++)
			{
				Vector3 vector = G.arena.nav.Random();
				float num = Vector3.Distance(position, vector);
				bool flag = true;
				foreach (Vehicle vehicle in G.vehicles)
				{
					if ((bool)vehicle && Vector3.Distance(vehicle.transform.position, vector) < 8f)
					{
						flag = false;
					}
				}
				if (flag && num > min && num < max)
				{
					return vector;
				}
				result = vector;
			}
			return result;
		}

		public IEnumerator Drop(EnemyKind k, bool elite)
		{
			pending++;
			Vector3 p = Spot(26f, 62f);
			yield return Beacon(p, elite ? new Color(1f, 0.25f, 0.9f) : new Color(1f, 0.35f, 0.2f), 1.1f);
			pending--;
			if (G.Fighting && !done)
			{
				GameTuning i = GameTuning.I;
				string text = (elite ? EnemyKind.Affix[rnd.Next(EnemyKind.Affix.Length)] : "");
				Mods mods = new Mods
				{
					damage = (i.enemyDamage + i.damagePerRow * (float)depth) * (1f + i.damagePerHeat * (float)run.heat) * k.dmg * (elite ? 1.3f : 1f),
					speed = k.speed,
					recharge = 0.8f + (float)depth * 0.02f
				};
				float num = k.hp * i.enemyArmor * (1f + i.armorPerRow * (float)depth) * (1f + i.armorPerHeat * (float)run.heat) * (elite ? 2.6f : 1f);
				switch (text)
				{
				case "ARMORED":
					mods.taken = 0.62f;
					break;
				case "FRENZIED":
					mods.speed *= 1.18f;
					mods.accel = 1.3f;
					mods.recharge *= 2f;
					break;
				case "BLAZING":
					mods.trail = 1f;
					mods.burn = 0.08f;
					mods.turbo = 4f;
					break;
				case "MENDING":
					mods.regen = num * 0.04f;
					break;
				}
				Vehicle vehicle = Make(i.vehicles[k.car], GameTuning.Paints[elite ? 6 : k.paint], p, elite ? (text + " " + k.name.ToUpper()) : k.name, mods, num);
				vehicle.elite = elite;
				vehicle.affix = text;
				vehicle.hasGun = k.gun || elite;
				vehicle.worth = k.cost * (float)((!elite) ? 1 : 3);
				if (k.weapon >= 0)
				{
					vehicle.Give(k.weapon, 1);
				}
				else if (elite)
				{
					vehicle.Give((int)vehicle.def.weapon, 1);
				}
				AIDriver aIDriver = vehicle.gameObject.AddComponent<AIDriver>();
				aIDriver.Init(vehicle, k);
				aIDriver.fireDelay = Mathf.Lerp(4.2f, 2.2f, (float)depth / 20f) * ((text == "FRENZIED") ? 0.5f : 1f);
			}
		}

		private Vehicle Make(VehicleDef d, Color c, Vector3 p, string name, Mods m, float hp)
		{
			Vector3 vector = G.player.transform.position - p;
			vector.y = 0f;
			Vehicle vehicle = Vehicle.Spawn(d, c, p + Vector3.up * 6f, Quaternion.LookRotation((vector.sqrMagnitude < 1f) ? Vector3.forward : vector), name, player: false, m, hp, 1);
			vehicle.car.Body.linearVelocity = Vector3.down * 12f;
			G.vehicles.Add(vehicle);
			return vehicle;
		}

		private IEnumerator Beacon(Vector3 p, Color c, float time)
		{
			GameObject go = Geo.Obj("Beacon", Geo.Cylinder(1.6f, 30f, 16), Assets.Beam(c), null, p + Vector3.up * 15f, Quaternion.identity);
			AudioMan.Play("lock", p, 0.5f, 0.8f);
			for (float t = 0f; t < time; t += 0.28f)
			{
				FX.Ring(p, 9f, c, 0.4f);
				go.transform.localScale = new Vector3(1f - t / time * 0.7f, 1f, 1f - t / time * 0.7f);
				yield return new WaitForSeconds(0.28f);
			}
			UnityEngine.Object.Destroy(go);
			FX.Dust(p, 8, 2f);
		}

		private void SpawnBoss()
		{
			bossSpawned = true;
			int act = run.act;
			GameTuning i = GameTuning.I;
			Mods m = new Mods
			{
				damage = (i.enemyDamage * 1.25f + i.damagePerRow * (float)depth) * (1f + i.damagePerHeat * (float)run.heat),
				recharge = 1.5f,
				speed = 1.12f,
				accel = 1.2f,
				ram = 1.4f,
				turbo = 2f,
				mines = 20
			};
			float hp = EnemyKind.BossHp[act] * (1f + i.armorPerHeat * (float)run.heat);
			boss = Make(i.vehicles[EnemyKind.BossCar[act]], GameTuning.Paints[8], Spot(40f, 80f), EnemyKind.BossName[act], m, hp);
			boss.boss = true;
			boss.worth = 12 + act * 6;
			int[] array = (new int[3][]
			{
				new int[2] { 3, 1 },
				new int[3] { 2, 0, 1 },
				new int[3] { 5, 4, 3 }
			})[act];
			foreach (int w in array)
			{
				boss.Give(w, 1);
			}
			AIDriver aIDriver = boss.gameObject.AddComponent<AIDriver>();
			aIDriver.Init(boss, new EnemyKind
			{
				name = "Boss",
				near = 15f,
				gun = true
			});
			aIDriver.fireDelay = 1.8f - (float)act * 0.25f;
			StartCoroutine(Brain());
		}

		private IEnumerator Brain()
		{
			while ((bool)boss && boss.Alive && !done)
			{
				yield return null;
				if (!G.Fighting)
				{
					continue;
				}
				float num = boss.health / boss.maxHealth;
				ability -= Time.deltaTime;
				swap -= Time.deltaTime;
				if (swap <= 0f)
				{
					swap = 4f;
					boss.Cycle(1);
				}
				if (phase < 3 && num < 0.75f - (float)phase * 0.25f)
				{
					phase++;
					HUD.Toast(EnemyKind.BossName[run.act] + " CALLS FOR BACKUP", new Color(1f, 0.3f, 0.2f));
					for (int i = 0; i < 2 + (run.act + phase) / 3; i++)
					{
						StartCoroutine(Drop(Pick(), elite: false));
					}
				}
				if (!(ability <= 0f) || G.EnemiesAlive <= 0)
				{
					continue;
				}
				ability = Mathf.Lerp(6f, 9f, num);
				int n = 4 + run.act * 2 + phase;
				for (int j = 0; j < n; j++)
				{
					if (!G.player.Alive)
					{
						break;
					}
					Vehicle player = G.player;
					Vector2 vector = ((j == 0) ? Vector2.zero : (UnityEngine.Random.insideUnitCircle * 15f));
					StartCoroutine(Strike(player.transform.position + player.car.Body.linearVelocity * 0.85f + new Vector3(vector.x, 0f, vector.y), 5.5f, 55f * boss.mods.damage));
					yield return new WaitForSeconds(0.16f);
				}
			}
		}

		private IEnumerator Strike(Vector3 p, float r, float dmg)
		{
			if (Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var hitInfo, 80f, Layers.World, QueryTriggerInteraction.Ignore))
			{
				p = hitInfo.point;
				GameObject disc = Geo.Obj("Strike", Geo.Cylinder(r, 0.06f, 28), Assets.Beam(new Color(1f, 0.12f, 0.05f)), null, p + Vector3.up * 0.12f, Quaternion.identity);
				for (float t = 0f; t < 1.15f; t += Time.deltaTime)
				{
					disc.transform.localScale = new Vector3(t / 1.15f, 1f, t / 1.15f);
					yield return null;
				}
				UnityEngine.Object.Destroy(disc);
				if (G.Fighting)
				{
					FX.Explosion(p + Vector3.up * 0.5f, r * 1.1f);
					Explode.Damage(p + Vector3.up * 0.5f, r, dmg, 7f, boss, boss, "Artillery");
				}
			}
		}

		public void Killed(Vehicle v)
		{
			float num = v.worth * GameTuning.I.scrapPerCost * (float)((!bet) ? 1 : 2);
			float num2 = ((goal == Goal.WipeOut || v.elite || v.boss) ? num : Mathf.Min(num, pool));
			pool -= num2;
			int num3 = Mathf.RoundToInt(num2 * G.player.mods.scrap * UnityEngine.Random.Range(0.85f, 1.15f));
			if (num3 > 0)
			{
				ScrapBit.Burst(v.Center, num3);
			}
			if (v.elite || UnityEngine.Random.value < 0.06f)
			{
				Pickup.Create(PickupKind.Health, WeaponId.TwinGuns, v.transform.position).transform.SetParent(G.arena.transform, worldPositionStays: true);
			}
		}
	}
}
