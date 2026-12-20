using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class AIDriver : MonoBehaviour
	{
		private Vehicle v;

		private Vehicle enemy;

		private EnemyKind kind;

		private float think;

		private float repath;

		private float stuck;

		private float reverse;

		private float revSteer;

		private float special;

		private float mineT;

		private float strafe;

		private float totalStuck;

		private float scatter;

		private float aggression;

		private float seeT;

		private Vector3 goal;

		private bool goalPickup;

		private bool see;

		private readonly List<Vector3> path = new List<Vector3>();

		private int wp;

		private static float nextVolley;

		public float fireDelay = 3f;

		public void Init(Vehicle veh, EnemyKind k)
		{
			v = veh;
			kind = k;
			aggression = Random.Range(0.4f, 1f);
			special = Random.Range(2f, 5f);
			think = Random.value * 0.3f;
			strafe = ((!(Random.value < 0.5f)) ? 1 : (-1));
			mineT = Random.Range(4f, 9f);
			goal = base.transform.position;
			nextVolley = 0f;
		}

		private void Think()
		{
			float num = 1E+09f;
			float num2 = v.health / v.maxHealth;
			enemy = null;
			goalPickup = false;
			foreach (Vehicle vehicle in GameManager.I.vehicles)
			{
				if ((bool)vehicle && vehicle.Alive && vehicle.team != v.team)
				{
					float num3 = Vector3.Distance(vehicle.transform.position, base.transform.position);
					if (num3 < num)
					{
						num = num3;
						enemy = vehicle;
					}
				}
			}
			if (v.isPlayer)
			{
				Pickup pickup = null;
				float num4 = ((num2 < 0.5f) ? 120 : 30);
				foreach (Pickup item in Pickup.All)
				{
					if (item.Ready && (item.kind != PickupKind.Health || !(num2 > 0.75f)))
					{
						float num5 = Vector3.Distance(item.transform.position, base.transform.position);
						if (num5 < num4)
						{
							num4 = num5;
							pickup = item;
						}
					}
				}
				if (pickup != null)
				{
					goal = pickup.transform.position;
					goalPickup = true;
				}
				else
				{
					Destructible destructible = (GameManager.I.enc ? GameManager.I.enc.NearestDepot(base.transform.position) : null);
					if ((bool)destructible && (enemy == null || Random.value < 0.6f))
					{
						goal = destructible.transform.position;
					}
					else
					{
						Attack();
					}
				}
				int num6 = -1;
				for (int i = 0; i < 6; i++)
				{
					if (v.Charges(i) > 0 && (num6 < 0 || v.charge[i] > v.charge[num6]))
					{
						num6 = i;
					}
				}
				if (num6 >= 0 && v.Charges(v.current) == 0)
				{
					v.Select(num6);
				}
			}
			else
			{
				Attack();
			}
		}

		private void Attack()
		{
			if (enemy == null)
			{
				goal = GameManager.I.arena.nav.Random();
				return;
			}
			Vector3 vector = enemy.transform.position - base.transform.position;
			float magnitude = vector.magnitude;
			float num = ((kind != null) ? kind.near : 12f);
			Vector3 vector2 = enemy.transform.position + enemy.car.Body.linearVelocity * Mathf.Min(0.8f, magnitude / 40f);
			if (Random.value < 0.07f)
			{
				strafe = 0f - strafe;
			}
			if (num <= 0f || magnitude > num * 1.7f)
			{
				goal = vector2;
			}
			else
			{
				goal = enemy.transform.position - vector / magnitude * num * 0.8f + Vector3.Cross(Vector3.up, vector / magnitude) * strafe * (num + 8f);
			}
		}

		private void Update()
		{
			if (v == null)
			{
				return;
			}
			if (!GameManager.I.Fighting || !v.Alive)
			{
				v.car.cmd = default(DriveCommand);
				v.fireMg = false;
				return;
			}
			float deltaTime = Time.deltaTime;
			think -= deltaTime;
			repath -= deltaTime;
			if (think <= 0f)
			{
				think = 0.3f + Random.value * 0.2f;
				Think();
			}
			NavGrid nav = GameManager.I.arena.nav;
			Vector3 position = base.transform.position;
			Vector3 vector = goal;
			if (repath <= 0f)
			{
				repath = Random.Range(0.6f, 1f);
				if (nav.Clear(position, goal))
				{
					path.Clear();
				}
				else
				{
					nav.Path(position, goal, path);
					wp = 0;
				}
			}
			if (path.Count > 0)
			{
				while (wp < path.Count - 1 && Flat(path[wp] - position) < 6.5f)
				{
					wp++;
				}
				int index = wp;
				for (int num = Mathf.Min(path.Count - 1, wp + 4); num > wp; num--)
				{
					if (nav.Clear(position, path[num]))
					{
						index = num;
						break;
					}
				}
				vector = path[index];
			}
			Vector3 vector2 = base.transform.InverseTransformPoint(vector);
			float num2 = Mathf.Atan2(vector2.x, vector2.z) * 57.29578f;
			float num3 = Flat(vector - position);
			float forwardSpeed = v.car.ForwardSpeed;
			DriveCommand cmd = new DriveCommand
			{
				steer = Mathf.Clamp(num2 / 28f, -1f, 1f),
				throttle = 1f
			};
			foreach (Mine item in Mine.All)
			{
				Vector3 vector3 = base.transform.InverseTransformPoint(item.transform.position);
				if (vector3.z > 0f && vector3.z < 12f && Mathf.Abs(vector3.x) < 3f)
				{
					cmd.steer += ((vector3.x > 0f) ? (-0.4f) : 0.4f);
				}
			}
			foreach (Vehicle vehicle in GameManager.I.vehicles)
			{
				if ((bool)vehicle && !(vehicle == v) && vehicle.team == v.team && vehicle.Alive)
				{
					Vector3 vector4 = base.transform.InverseTransformPoint(vehicle.transform.position);
					if (vector4.z > -2f && vector4.z < 9f && Mathf.Abs(vector4.x) < 3.4f)
					{
						cmd.steer += ((vector4.x > 0f) ? (-0.45f) : 0.45f);
					}
				}
			}
			float num4 = Mathf.Abs(num2);
			if (num4 > 70f && forwardSpeed > 11f)
			{
				cmd.throttle = -0.25f;
				cmd.drift = num4 > 95f && forwardSpeed > 14f;
			}
			else if (num4 > 35f)
			{
				cmd.throttle = ((forwardSpeed > v.def.topSpeed * 0.6f) ? 0.2f : 0.85f);
			}
			if (num4 > 120f && num3 < 14f && forwardSpeed < 6f)
			{
				cmd.throttle = -1f;
				cmd.steer = 0f - cmd.steer;
			}
			cmd.turbo = (v.car.turbo > 25f && num4 < 9f && num3 > 14f && num3 < 45f && (kind == null || kind.near <= 0f || v.boss) && aggression > 0.5f) || (v.car.Boosting && v.car.turbo > 4f && num4 < 10f);
			if (reverse > 0f)
			{
				reverse -= deltaTime;
				cmd.throttle = -1f;
				cmd.steer = revSteer;
				cmd.turbo = (cmd.drift = false);
			}
			else if (Mathf.Abs(forwardSpeed) < 2.2f && Mathf.Abs(cmd.throttle) > 0.2f)
			{
				stuck += deltaTime;
				if (stuck > 0.8f)
				{
					stuck = 0f;
					totalStuck += 1f;
					reverse = Random.Range(0.7f, 1.3f);
					revSteer = ((Random.value < 0.75f) ? (0f - Mathf.Sign(num2)) : Mathf.Sign(num2));
					repath = 0f;
					if (totalStuck % 3f == 2f)
					{
						cmd.jump = true;
					}
				}
			}
			else
			{
				stuck = 0f;
				if (Mathf.Abs(forwardSpeed) > 8f)
				{
					totalStuck = Mathf.Max(0f, totalStuck - deltaTime * 0.5f);
				}
			}
			if (totalStuck > 5f || position.y < -8f)
			{
				totalStuck = 0f;
				v.car.Teleport(nav.Nearest(position + Random.insideUnitSphere * 12f) + Vector3.up * 1.5f, Quaternion.Euler(0f, Random.value * 360f, 0f));
			}
			cmd.steer = Mathf.Clamp(cmd.steer, -1f, 1f);
			v.car.cmd = cmd;
			Shoot(deltaTime);
		}

		private void Shoot(float dt)
		{
			v.target = enemy;
			v.fireMg = false;
			special -= dt;
			mineT -= dt;
			if (enemy == null || !enemy.Alive)
			{
				return;
			}
			Vector3 to = enemy.Center - v.Center;
			float magnitude = to.magnitude;
			float num = Vector3.Angle(base.transform.forward, to);
			seeT -= dt;
			if (kind != null && kind.bomb)
			{
				if (magnitude < 5.2f)
				{
					FX.Explosion(v.Center, 8f);
					Explode.Damage(v.Center, 8.5f, 62f * v.mods.damage, 9f, v, v, "Firecracker");
					v.SelfDestruct();
				}
				return;
			}
			if (seeT <= 0f)
			{
				seeT = 0.2f;
				see = !Physics.Linecast(v.Center + Vector3.up * 0.9f, enemy.Center + Vector3.up * 0.5f, Layers.World, QueryTriggerInteraction.Ignore);
				scatter = Random.value;
			}
			v.fireMg = v.hasGun && see && magnitude < 55f && num < 10f && (v.isPlayer || scatter < 0.65f);
			if (v.current < 0)
			{
				return;
			}
			WeaponDef weaponDef = GameTuning.I.weapons[v.current];
			bool flag = weaponDef.gravity > 0f || weaponDef.homing > 60f;
			if (special <= 0f && (v.isPlayer || v.boss || Time.time > nextVolley) && magnitude > weaponDef.aiMin && magnitude < weaponDef.aiMax && (see || (flag && magnitude < weaponDef.aiMax * 0.6f)) && (num < (float)(flag ? 75 : 40) || v.boss) && v.Charges(v.current) > 0 && v.FireSpecial())
			{
				special = (v.isPlayer ? 0.8f : (fireDelay * Random.Range(0.8f, 1.4f)));
				if (!v.isPlayer)
				{
					nextVolley = Time.time + 0.8f;
				}
			}
			if ((v.isPlayer || v.boss) && mineT <= 0f && v.mines > 0)
			{
				Vector3 vector = base.transform.InverseTransformPoint(enemy.transform.position);
				if (vector.z < -4f && vector.z > -28f && Mathf.Abs(vector.x) < 9f)
				{
					v.DropMine();
					mineT = (v.isPlayer ? 4 : 6);
				}
			}
		}

		private static float Flat(Vector3 d)
		{
			return new Vector2(d.x, d.z).magnitude;
		}
	}
}
