using System;
using UnityEngine;

namespace CrashCrew
{
	public class Vehicle : MonoBehaviour
	{
		public VehicleDef def;

		public VehicleRig rig;

		public CarController car;

		public Mods mods = new Mods();

		public string driver;

		public bool isPlayer;

		public bool boss;

		public bool elite;

		public bool ranged = true;

		public bool hasGun = true;

		public int team;

		public float barrier;

		public float worth = 1f;

		public string affix = "";

		public Color color;

		public float health;

		public float maxHealth;

		public int kills;

		public float damageDealt;

		public Vehicle lastAttacker;

		public float lastHitTime = -99f;

		public int[] level = new int[6];

		public float[] charge = new float[6];

		public int current = -1;

		public int mines;

		public float heat;

		public bool overheated;

		public Vehicle target;

		public Vector3? aimPoint;

		[NonSerialized]
		public bool fireMg;

		[NonSerialized]
		public bool manned;

		[NonSerialized]
		public float aimYaw;

		[NonSerialized]
		public float aimPitch;

		[NonSerialized]
		public Vector3 aimHit;

		public Vehicle lockOn;

		public float kick;

		private WeaponRig weapon;

		private Material mat;

		private AudioSource engine;

		private AudioSource skid;

		private AudioSource boost;

		private float mgNext;

		private float specNext;

		private float ramNext;

		private float burn;

		private float burnTick;

		private float smokeTick;

		private float spinSpeed;

		private float shield;

		private Vehicle burner;

		private int mgSide;

		private int queued;

		private int shotIndex;

		private WeaponId queuedId;

		private float queueNext;

		private float queuedMult;

		private Vector3 recoil;

		private int platesLost;

		private float trailT;

		public float burnPower = 1f;

		private static readonly RaycastHit[] hits = new RaycastHit[24];

		public bool Alive => health > 0f;

		public int Signature => (int)def.weapon;

		public Vector3 Center => base.transform.position + base.transform.up * (rig.bounds.center.y * 0.9f);

		public bool HasTurret => weapon != null;

		public Quaternion AimRotation => Quaternion.Euler(aimPitch, aimYaw, 0f);

		public Vector3 Eye
		{
			get
			{
				Quaternion quaternion = Quaternion.Euler(aimPitch * 0.6f, aimYaw, 0f);
				Vector3 vector = ((weapon.id == WeaponId.Mortar) ? new Vector3(0.62f, 0.95f, -0.35f) : ((weapon.id == WeaponId.Cannon) ? new Vector3(0f, 0.84f, -0.55f) : ((weapon.id == WeaponId.TwinGuns) ? new Vector3(0f, 0.78f, -0.5f) : ((weapon.id == WeaponId.Rotary) ? new Vector3(0f, 0.92f, -0.45f) : new Vector3(0f, 0.86f, -0.75f)))));
				return rig.socket.position + quaternion * vector;
			}
		}

		public int MaxCharge(int i)
		{
			return 2 + mods.charges + ((level[i] >= 2) ? 1 : 0);
		}

		public int Charges(int i)
		{
			if (i >= 0 && level[i] != 0)
			{
				return Mathf.FloorToInt(charge[i] + 0.001f);
			}
			return 0;
		}

		public void Give(int w, int lv)
		{
			level[w] = lv;
			charge[w] = 1.5f;
			if (current < 0)
			{
				current = w;
				Mount(w);
			}
		}

		public static Vehicle Spawn(VehicleDef def, Color paint, Vector3 pos, Quaternion rot, string driver, bool player, Mods mods, float hp, int team)
		{
			GameObject gameObject = new GameObject(def.name + (player ? " (Player)" : ""))
			{
				layer = 8
			};
			gameObject.transform.SetPositionAndRotation(pos, rot);
			Vehicle vehicle = gameObject.AddComponent<Vehicle>();
			vehicle.def = def;
			vehicle.driver = driver;
			vehicle.isPlayer = player;
			vehicle.color = paint;
			vehicle.mods = mods;
			vehicle.team = team;
			vehicle.mat = PackModel.Mat(def.hullHex, paint);
			vehicle.rig = PackModel.BuildVehicle(def, gameObject.transform, vehicle.mat);
			Bounds bounds = vehicle.rig.bounds;
			float num = 0.5f;
			PhysicsMaterial sharedMaterial = new PhysicsMaterial("Car")
			{
				dynamicFriction = 0.05f,
				staticFriction = 0.05f,
				bounciness = 0.15f,
				frictionCombine = PhysicsMaterialCombine.Minimum
			};
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			float num2 = Mathf.Lerp(bounds.min.y, bounds.max.y, 0.55f);
			boxCollider.center = new Vector3(0f, (num + num2) * 0.5f, bounds.center.z + 0.15f);
			boxCollider.size = new Vector3(bounds.size.x * 0.98f, num2 - num, bounds.size.z + 0.35f);
			boxCollider.sharedMaterial = sharedMaterial;
			BoxCollider boxCollider2 = gameObject.AddComponent<BoxCollider>();
			boxCollider2.center = new Vector3(0f, (num2 + bounds.max.y) * 0.5f, bounds.center.z);
			boxCollider2.size = new Vector3(bounds.size.x * 0.8f, bounds.max.y - num2, bounds.size.z * 0.5f);
			boxCollider2.sharedMaterial = sharedMaterial;
			gameObject.AddComponent<Rigidbody>();
			vehicle.car = gameObject.AddComponent<CarController>();
			vehicle.car.Init(def, vehicle.rig);
			vehicle.car.speedMult = mods.speed;
			vehicle.car.accelMult = mods.accel;
			vehicle.car.turboMult = mods.turbo;
			vehicle.maxHealth = (vehicle.health = hp);
			vehicle.barrier = mods.barrier;
			vehicle.mines = GameTuning.I.mineStart + mods.mines;
			if (!player)
			{
				vehicle.car.turbo = 20f;
			}
			for (int i = 0; i < mods.drones; i++)
			{
				Drone.Create(vehicle, i);
			}
			vehicle.engine = AudioMan.Loop(gameObject, "engine", 55f);
			vehicle.skid = AudioMan.Loop(gameObject, "skid", 45f);
			vehicle.boost = AudioMan.Loop(gameObject, "turbo");
			vehicle.shield = 0.5f;
			return vehicle;
		}

		private void Mount(int w)
		{
			if (weapon != null)
			{
				UnityEngine.Object.Destroy(weapon.root.gameObject);
			}
			if (w < 0)
			{
				weapon = null;
				return;
			}
			VehicleDef vehicleDef = GameTuning.I.vehicles[w];
			weapon = PackModel.BuildWeapon((WeaponId)w, rig.socket, (w == Signature) ? mat : PackModel.Mat(vehicleDef.hullHex, GameTuning.Hex(vehicleDef.hullHex)));
			rig.renderers = rig.root.GetComponentsInChildren<Renderer>(includeInactive: true);
		}

		public void Select(int w)
		{
			if (w >= 0 && level[w] != 0 && w != current && queued <= 0)
			{
				current = w;
				Mount(w);
				if (isPlayer)
				{
					AudioMan.UI("ui_move", 0.5f);
				}
			}
		}

		public void Cycle(int dir)
		{
			if (current < 0)
			{
				return;
			}
			for (int i = 1; i <= 6; i++)
			{
				int num = ((current + dir * i) % 6 + 6) % 6;
				if (level[num] > 0)
				{
					Select(num);
					break;
				}
			}
		}

		private void Update()
		{
			if (!Alive || car.Body == null)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			shield -= deltaTime;
			GameTuning i = GameTuning.I;
			if (mods.regen > 0f && Time.time - lastHitTime > 5f)
			{
				health = Mathf.Min(maxHealth, health + mods.regen * deltaTime);
			}
			for (int j = 0; j < 6; j++)
			{
				if (level[j] > 0)
				{
					charge[j] = Mathf.Min(MaxCharge(j), charge[j] + deltaTime * mods.recharge / i.weapons[j].recharge);
				}
			}
			if (mods.barrier > 0f && Time.time - lastHitTime > 4f)
			{
				barrier = Mathf.Min(mods.barrier, barrier + deltaTime * 14f);
			}
			if (mods.trail > 0f && car.Boosting && car.Grounded && (trailT -= deltaTime) <= 0f)
			{
				trailT = 0.16f;
				FirePatch.Create(base.transform.TransformPoint(0f, 0.5f, rig.bounds.min.z - 1f), this, 2.2f, 2.4f, mods.trail);
			}
			heat = Mathf.Max(0f, heat - i.mgCool * deltaTime * ((fireMg && !overheated) ? 0.25f : 1f));
			if (overheated && heat < 0.25f)
			{
				overheated = false;
			}
			if (burn > 0f)
			{
				burn -= deltaTime;
				burnTick -= deltaTime;
				FX.Flame(Center + UnityEngine.Random.insideUnitSphere, 1.1f, Vector3.up * 2f);
				if (burnTick <= 0f)
				{
					burnTick = 0.4f;
					Damage(3.2f * burnPower, burner, Center, "Fire", feedback: false);
					if (!Alive)
					{
						return;
					}
				}
			}
			float num = health / maxHealth;
			smokeTick -= deltaTime;
			if (num < 0.5f && smokeTick <= 0f)
			{
				smokeTick = Mathf.Lerp(0.05f, 0.16f, num * 2f);
				Vector3 p = base.transform.TransformPoint(0f, rig.bounds.max.y * 0.62f, rig.bounds.max.z * 0.6f);
				FX.Smoke(p, 1.1f, (num < 0.25f) ? 0.08f : 0.35f, 0.5f, Vector3.up * 2.2f + car.Body.linearVelocity * 0.25f);
				if (num < 0.22f)
				{
					FX.Flame(p, 0.9f, Vector3.up * 2f + car.Body.linearVelocity * 0.5f);
				}
			}
			if (car.Boosting)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					if (UnityEngine.Random.value < deltaTime * 55f)
					{
						FX.Flame(base.transform.TransformPoint((float)k * rig.bounds.extents.x * 0.5f, 0.62f, rig.bounds.min.z - 0.1f), 0.7f, car.Body.linearVelocity * 0.75f - base.transform.forward * 7f, 0.12f, blue: true);
					}
				}
			}
			AimTurret(deltaTime);
			MachineGun();
			if (queued > 0 && Time.time >= queueNext)
			{
				FireQueued();
			}
			float num2 = Mathf.Abs(car.ForwardSpeed) / car.TopSpeed;
			float num3 = num2 * 3.2f;
			float num4 = num3 - Mathf.Floor(Mathf.Min(num3, 2.99f));
			float num5 = 0.55f + num2 * 0.55f + num4 * 0.35f + (car.Grounded ? 0f : 0.25f);
			engine.pitch = Mathf.Lerp(engine.pitch, num5 * Mathf.Lerp(1.2f, 0.8f, Mathf.InverseLerp(1100f, 3400f, def.mass)), deltaTime * 8f);
			engine.volume = (isPlayer ? 0.24f : 0.32f) + Mathf.Abs(car.cmd.throttle) * 0.14f;
			skid.volume = Mathf.MoveTowards(skid.volume, car.Skidding ? 0.26f : 0f, deltaTime * 2f);
			boost.volume = Mathf.MoveTowards(boost.volume, car.Boosting ? 0.5f : 0f, deltaTime * 4f);
		}

		private void AimTurret(float dt)
		{
			if (weapon == null)
			{
				return;
			}
			kick = Mathf.Lerp(kick, 0f, dt * 8f);
			if (manned)
			{
				Quaternion to = Quaternion.LookRotation(aimHit - weapon.root.position, base.transform.up);
				if (weapon.id == WeaponId.Mortar)
				{
					to = Quaternion.LookRotation(Vector3.ProjectOnPlane(aimHit - weapon.root.position, base.transform.up), base.transform.up);
				}
				weapon.root.rotation = Quaternion.RotateTowards(weapon.root.rotation, to, dt * 900f);
				recoil = Vector3.Lerp(recoil, Vector3.zero, dt * 9f);
				weapon.root.localPosition = weapon.root.localRotation * recoil;
				Spin(dt);
				return;
			}
			Vector3 direction = base.transform.forward;
			if (target != null && target.Alive)
			{
				direction = target.Center - weapon.root.position;
			}
			else if (aimPoint.HasValue)
			{
				direction = aimPoint.Value - weapon.root.position;
			}
			Vector3 vector = base.transform.InverseTransformDirection(direction);
			float y = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
			Quaternion to2 = Quaternion.Euler(Mathf.Clamp((weapon.id == WeaponId.Mortar) ? 0f : ((0f - Mathf.Atan2(vector.y, new Vector2(vector.x, vector.z).magnitude)) * 57.29578f), -25f, 8f), y, 0f);
			weapon.root.localRotation = Quaternion.RotateTowards(weapon.root.localRotation, to2, dt * 420f);
			recoil = Vector3.Lerp(recoil, Vector3.zero, dt * 9f);
			weapon.root.localPosition = weapon.root.localRotation * recoil;
			Spin(dt);
		}

		private void Spin(float dt)
		{
			if ((bool)weapon.spinner)
			{
				spinSpeed = Mathf.MoveTowards(spinSpeed, (queued > 0) ? 1600 : 0, dt * 3000f);
				weapon.spinner.Rotate(0f, 0f, spinSpeed * dt, Space.Self);
			}
		}

		private void MachineGun()
		{
			GameTuning i = GameTuning.I;
			if (!fireMg || !hasGun || overheated || Time.time < mgNext)
			{
				return;
			}
			mgNext = Time.time + i.mgInterval;
			heat += i.mgHeat;
			if (heat >= 1f)
			{
				heat = 1f;
				overheated = true;
				if (isPlayer)
				{
					AudioMan.UI("empty");
				}
			}
			mgSide = -mgSide;
			if (mgSide == 0)
			{
				mgSide = 1;
			}
			Vector3 vector = base.transform.TransformPoint((float)mgSide * rig.bounds.extents.x * 0.62f, Mathf.Lerp(rig.bounds.min.y, rig.bounds.max.y, 0.42f), rig.bounds.max.z + 0.2f);
			Vector3 vector2 = AimAssist(vector, 11f, i.mgRange);
			vector2 = Quaternion.Euler(UnityEngine.Random.insideUnitSphere * 0.9f) * vector2;
			Hitscan(vector, vector2, i.mgRange, i.mgDamage * mods.mg * mods.damage, "Machine gun", (team == 0) ? new Color(1f, 0.85f, 0.5f) : new Color(1f, 0.4f, 0.3f), mods.chill, gun: true);
			FX.Muzzle(vector, base.transform.forward, 0.9f);
			AudioMan.Play("mg", vector, isPlayer ? 0.32f : 0.38f, UnityEngine.Random.Range(0.94f, 1.08f), 70f);
		}

		private Vector3 AimAssist(Vector3 from, float cone, float range)
		{
			if (target != null && target.Alive)
			{
				Vector3 to = target.Center + target.car.Body.linearVelocity * 0.02f - from;
				if (to.magnitude < range && Vector3.Angle(base.transform.forward, to) < cone + 60f / Mathf.Max(4f, to.magnitude))
				{
					return to.normalized;
				}
			}
			return Vector3.Slerp(base.transform.forward, Vector3.ProjectOnPlane(base.transform.forward, Vector3.up).normalized, 0.3f);
		}

		public static bool Trace(Vector3 from, Vector3 dir, float dist, float radius, Vehicle self, out RaycastHit best)
		{
			int num = ((radius > 0f) ? Physics.SphereCastNonAlloc(from, radius, dir, hits, dist, Layers.Shootable, QueryTriggerInteraction.Ignore) : Physics.RaycastNonAlloc(from, dir, hits, dist, Layers.Shootable, QueryTriggerInteraction.Ignore));
			best = default(RaycastHit);
			float num2 = float.MaxValue;
			bool flag = false;
			for (int i = 0; i < num; i++)
			{
				if (!(hits[i].distance >= num2) && (!(self != null) || !(hits[i].rigidbody == self.car.Body)))
				{
					best = hits[i];
					num2 = hits[i].distance;
					flag = true;
				}
			}
			if (flag && best.distance == 0f && best.point == Vector3.zero)
			{
				best.point = from;
				best.normal = -dir;
			}
			return flag;
		}

		private void Hitscan(Vector3 m, Vector3 dir, float range, float dmg, string src, Color c, float slow, bool gun = false)
		{
			Vector3 vector = m - dir * Mathf.Min(1.5f, rig.bounds.extents.z);
			Vector3 b = m + dir * range;
			if (Trace(vector, dir, range, 0.28f, this, out var best))
			{
				b = best.point;
				Vehicle vehicle = (best.rigidbody ? best.rigidbody.GetComponent<Vehicle>() : null);
				if (vehicle != null)
				{
					vehicle.Damage(dmg, this, best.point, src);
					if (gun && vehicle.team != team)
					{
						Proc(vehicle, dmg);
					}
					vehicle.car.slow = Mathf.Min(0.75f, vehicle.car.slow + slow * 0.1f);
					if (isPlayer)
					{
						AudioMan.UI("hit", 0.22f);
					}
				}
				else
				{
					Destructible componentInParent = best.collider.GetComponentInParent<Destructible>();
					if ((bool)componentInParent)
					{
						componentInParent.Hit(dmg, this);
					}
				}
				FX.Sparks(best.point, best.normal, vehicle ? 4 : 2);
			}
			FX.Tracer(m, b, c);
		}

		private void Proc(Vehicle v, float dmg)
		{
			if (mods.burn > 0f && UnityEngine.Random.value < mods.burn)
			{
				v.Ignite(this, 2.4f);
			}
			if (mods.shock <= 0f || UnityEngine.Random.value > mods.shock)
			{
				return;
			}
			Vector3 center = v.Center;
			int num = 0;
			Vehicle[] array = GameManager.I.vehicles.ToArray();
			foreach (Vehicle vehicle in array)
			{
				if ((bool)vehicle && vehicle.Alive && vehicle.team != team && num <= 3 && !(Vector3.Distance(vehicle.Center, center) > 22f))
				{
					num++;
					FX.Bolt(center, vehicle.Center);
					vehicle.Damage(9f * mods.mg * mods.damage, this, vehicle.Center, "Arc");
				}
			}
			AudioMan.Play("hit", center, 0.7f, 0.6f);
		}

		public bool FireSpecial()
		{
			if (queued > 0 || Time.time < specNext || !Alive || current < 0)
			{
				return false;
			}
			if (Charges(current) <= 0)
			{
				if (isPlayer)
				{
					AudioMan.UI("empty");
					specNext = Time.time + 0.35f;
					for (int i = 1; i < 6; i++)
					{
						if (Charges((current + i) % 6) > 0)
						{
							Select((current + i) % 6);
							break;
						}
					}
				}
				return false;
			}
			if (UnityEngine.Random.value >= mods.freeShot)
			{
				charge[current] -= 1f;
			}
			WeaponDef weaponDef = GameTuning.I.weapons[current];
			queuedId = (WeaponId)current;
			queued = weaponDef.count + ((weaponDef.count > 1) ? Mathf.RoundToInt((float)mods.extraShots * Mathf.Max(1f, (float)weaponDef.count / 6f)) : 0);
			shotIndex = 0;
			queueNext = Time.time + ((queuedId == WeaponId.Rotary) ? 0.25f : 0f);
			queuedMult = ((current == Signature && team == 0) ? GameTuning.I.signatureDamage : 1f) * mods.special * mods.damage * (1f + 0.35f * (float)(level[current] - 1)) * (manned ? GameTuning.I.mannedDamage : 1f);
			specNext = Time.time + 0.45f;
			return true;
		}

		private void FireQueued()
		{
			WeaponDef weaponDef = GameTuning.I.weapons[(int)queuedId];
			queued--;
			queueNext = Time.time + weaponDef.interval;
			int num = shotIndex++;
			Vector3 vector = weapon.Muzzle(num);
			float range = weaponDef.aiMax + (float)(manned ? 60 : 25);
			Vehicle vehicle = (manned ? null : target);
			Vehicle vehicle2 = (manned ? lockOn : target);
			Vector3 vector2 = ((vehicle != null && vehicle.Alive) ? vehicle.Center : (manned ? aimHit : (aimPoint ?? (base.transform.position + base.transform.forward * 38f))));
			if (queuedId == WeaponId.Mortar)
			{
				if (vehicle != null && vehicle.Alive)
				{
					vector2 += vehicle.car.Body.linearVelocity * 0.9f;
				}
				vector2 += UnityEngine.Random.insideUnitSphere * weaponDef.spread * num * (manned ? 0.45f : 0.8f);
				vector2.y = Mathf.Min(vector2.y, base.transform.position.y + 8f);
				Vector3 vector3 = vector2 - vector;
				float y = vector3.y;
				vector3.y = 0f;
				float num2 = Mathf.Clamp(vector3.magnitude / weaponDef.speed, 0.9f, 2.2f);
				Vector3 vel = vector3 / num2 + Vector3.up * (y / num2 + 0.5f * weaponDef.gravity * num2);
				Projectile.Fire(this, weaponDef, vector, vel, queuedMult, null);
				FX.Muzzle(vector, vel.normalized, 2.4f);
			}
			else
			{
				Vector3 vel = ((vehicle != null && vehicle.Alive) ? (vector2 - vector) : (manned ? (aimHit - vector) : weapon.root.forward));
				if (vehicle != null && weaponDef.homing < 60f && weaponDef.speed > 0f)
				{
					vel += vehicle.car.Body.linearVelocity * (vel.magnitude / weaponDef.speed) * 0.8f;
				}
				vel = Quaternion.Euler(UnityEngine.Random.insideUnitSphere * weaponDef.spread * (manned ? 0.55f : 1f)) * vel.normalized;
				if (queuedId == WeaponId.Rotary)
				{
					Hitscan(vector, vel, range, weaponDef.damage * queuedMult, weaponDef.name, new Color(0.5f, 1f, 0.85f), 1.1f);
					FX.Muzzle(vector, vel, 1.2f);
				}
				else
				{
					if (queuedId == WeaponId.MissileRack)
					{
						vel = (vel + Vector3.up * 0.45f + base.transform.right * (num % 2 * 2 - 1) * 0.4f).normalized;
					}
					Projectile.Fire(this, weaponDef, vector, vel * weaponDef.speed, queuedMult, (weaponDef.homing > 0f) ? vehicle2 : null);
					FX.Muzzle(vector, vel, (queuedId == WeaponId.Cannon) ? 4.2f : 1.5f);
				}
			}
			bool flag = queuedId == WeaponId.Cannon;
			recoil = new Vector3(0f, 0f, flag ? (-0.6f) : ((queuedId == WeaponId.Mortar) ? (-0.25f) : (-0.1f)));
			if (manned)
			{
				kick += (flag ? 5.5f : ((queuedId == WeaponId.Mortar) ? 3f : ((queuedId == WeaponId.Rotary) ? 0.28f : 1f)));
				kick = Mathf.Min(kick, 7f);
			}
			if (flag)
			{
				car.Body.AddForce(-base.transform.forward * 4f, ForceMode.VelocityChange);
				if (isPlayer)
				{
					ChaseCamera.Kick(0.75f);
				}
			}
			AudioMan.Play(weaponDef.sfx, vector, (weaponDef.count > 20) ? 0.34f : (flag ? 1f : 0.6f), UnityEngine.Random.Range(0.93f, 1.07f), flag ? 140 : 90);
		}

		public bool DropMine()
		{
			if (mines <= 0 || !Alive)
			{
				return false;
			}
			mines--;
			Mine.Drop(this, base.transform.TransformPoint(0f, 0.6f, rig.bounds.min.z - 1.4f));
			return true;
		}

		public void Ignite(Vehicle by, float seconds)
		{
			if (Alive && (by == null || by == this || by.team != team))
			{
				burn = Mathf.Max(burn, seconds);
				burner = by;
			}
		}

		public void Damage(float dmg, Vehicle by, Vector3 point, string source, bool feedback = true)
		{
			if (!Alive || shield > 0f || GameManager.I == null || !GameManager.I.Fighting || (by != null && by != this && by.team == team))
			{
				return;
			}
			bool crit = false;
			if (by != null && by != this)
			{
				if (by.mods.rage > 0f)
				{
					dmg *= 1f + by.mods.rage * (1f - by.health / by.maxHealth);
				}
				if (by.mods.crit > 0f && UnityEngine.Random.value < by.mods.crit)
				{
					dmg *= by.mods.critMult;
					crit = true;
				}
			}
			if (car.Boosting)
			{
				dmg *= mods.boostGuard;
			}
			dmg *= mods.taken;
			if (barrier > 0f)
			{
				float num = Mathf.Min(barrier, dmg);
				barrier -= num;
				dmg -= num;
				lastHitTime = Time.time;
				FX.Ring(Center, 5f, new Color(0.3f, 0.65f, 1f, 0.6f), 0.25f);
				if (dmg <= 0f)
				{
					return;
				}
			}
			float num2 = health;
			health = Mathf.Max(0f, health - dmg);
			lastHitTime = Time.time;
			if (by != null && by != this)
			{
				lastAttacker = by;
				by.damageDealt += num2 - health;
				if (by.mods.leech > 0f)
				{
					by.Mend((num2 - health) * by.mods.leech);
				}
			}
			if (isPlayer && feedback)
			{
				HUD.Hurt(dmg, (by != null) ? by.transform.position : point);
				if (dmg > 8f)
				{
					ChaseCamera.Kick(Mathf.Min(0.7f, dmg * 0.02f));
				}
			}
			if (by != null && by.isPlayer && by != this)
			{
				HUD.DamageDealt(this, num2 - health, point, crit);
			}
			UpdatePlates(by);
			if (health <= 0f)
			{
				Die(by, source);
			}
		}

		public void Mend(float a)
		{
			if (Alive)
			{
				health = Mathf.Min(maxHealth, health + a);
			}
		}

		public void SelfDestruct()
		{
			if (Alive)
			{
				health = 0f;
				Die(null, "wrecked");
			}
		}

		public void Landed(float air)
		{
			if (!(mods.slam <= 0f) && !(air < 0.55f) && GameManager.I.Fighting)
			{
				FX.Ring(base.transform.position, 20f, new Color(1f, 0.7f, 0.3f, 0.8f), 0.4f);
				FX.Dust(base.transform.position, 18, 2.4f);
				AudioMan.Play("mortar", base.transform.position, 0.9f, 0.7f);
				ChaseCamera.Kick(0.5f);
				Explode.Damage(base.transform.position, 9f, mods.slam * mods.damage, 6f, this, this, "Shockwave");
			}
		}

		public void Heal(float a)
		{
			if (Alive)
			{
				health = Mathf.Min(maxHealth, health + a);
				burn = 0f;
				UpdatePlates(null);
			}
		}

		public void RefreshPlates()
		{
			float num = health / maxHealth;
			int num2 = ((!(num > 0.82f)) ? ((num > 0.64f) ? 1 : ((num > 0.48f) ? 2 : ((num > 0.34f) ? 3 : ((num > 0.18f) ? 4 : 5)))) : 0);
			while (platesLost < num2)
			{
				((platesLost < 4) ? rig.plates[(platesLost % 2 == 0) ? (platesLost / 2) : (2 + platesLost / 2)] : rig.ram).gameObject.SetActive(value: false);
				platesLost++;
			}
		}

		private void UpdatePlates(Vehicle by)
		{
			float num = health / maxHealth;
			int num2 = ((!(num > 0.82f)) ? ((num > 0.64f) ? 1 : ((num > 0.48f) ? 2 : ((num > 0.34f) ? 3 : ((num > 0.18f) ? 4 : 5)))) : 0);
			while (platesLost < num2)
			{
				Shed((platesLost < 4) ? rig.plates[(platesLost % 2 == 0) ? (platesLost / 2) : (2 + platesLost / 2)] : rig.ram);
				platesLost++;
			}
			while (platesLost > num2)
			{
				platesLost--;
				((platesLost < 4) ? rig.plates[(platesLost % 2 == 0) ? (platesLost / 2) : (2 + platesLost / 2)] : rig.ram).gameObject.SetActive(value: true);
			}
		}

		private void Shed(Transform part)
		{
			if (part.gameObject.activeSelf)
			{
				part.gameObject.SetActive(value: false);
				Debris(part, car.Body.linearVelocity * 0.7f + (part.position - Center).normalized * 6f + Vector3.up * 5f);
				FX.Sparks(part.position, Vector3.up, 10, 12f);
				AudioMan.Play("bounce", part.position, 0.8f, UnityEngine.Random.Range(0.8f, 1.1f));
			}
		}

		private static void Debris(Transform src, Vector3 vel)
		{
			MeshFilter component = src.GetComponent<MeshFilter>();
			if (!(component == null) && !(component.sharedMesh == null))
			{
				GameObject obj = new GameObject("Debris");
				obj.layer = 9;
				obj.transform.SetPositionAndRotation(src.position, src.rotation);
				obj.AddComponent<MeshFilter>().sharedMesh = component.sharedMesh;
				obj.AddComponent<MeshRenderer>().sharedMaterial = src.GetComponent<MeshRenderer>().sharedMaterial;
				BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
				boxCollider.center = component.sharedMesh.bounds.center;
				boxCollider.size = component.sharedMesh.bounds.size;
				Rigidbody rigidbody = obj.AddComponent<Rigidbody>();
				rigidbody.mass = 20f;
				rigidbody.linearVelocity = vel;
				rigidbody.angularVelocity = UnityEngine.Random.insideUnitSphere * 12f;
				UnityEngine.Object.Destroy(obj, UnityEngine.Random.Range(5f, 8f));
			}
		}

		private void Die(Vehicle by, string source)
		{
			health = 0f;
			fireMg = (manned = false);
			queued = 0;
			car.cmd = default(DriveCommand);
			engine.Stop();
			skid.Stop();
			boost.Stop();
			FX.Explosion(Center, boss ? 11f : 7.5f, "explosion_big");
			foreach (Transform wheel in rig.wheels)
			{
				Debris(wheel, car.Body.linearVelocity * 0.5f + (wheel.position - Center).normalized * 8f + Vector3.up * UnityEngine.Random.Range(5, 10));
				wheel.gameObject.SetActive(value: false);
			}
			foreach (Transform plate in rig.plates)
			{
				if (plate.gameObject.activeSelf)
				{
					plate.gameObject.SetActive(value: false);
					Debris(plate, UnityEngine.Random.onUnitSphere * 8f + Vector3.up * 6f);
				}
			}
			Material sharedMaterial = PackModel.Mat(def.hullHex, color, wreck: true);
			Renderer[] componentsInChildren = rig.root.GetComponentsInChildren<Renderer>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].sharedMaterial = sharedMaterial;
			}
			car.Body.AddForce(Vector3.up * 9f, ForceMode.VelocityChange);
			car.Body.AddTorque(UnityEngine.Random.onUnitSphere * 5f, ForceMode.VelocityChange);
			car.enabled = false;
			BoxCollider[] components = GetComponents<BoxCollider>();
			for (int i = 0; i < components.Length; i++)
			{
				components[i].sharedMaterial = null;
			}
			car.Body.linearDamping = 0.5f;
			base.gameObject.AddComponent<Wreck>();
			if (by == this)
			{
				by = null;
			}
			if (by != null)
			{
				by.kills++;
				by.Mend(by.mods.healOnKill);
				if (by.mods.blast > 0f)
				{
					Explode.Damage(Center, 9f, by.mods.blast * by.mods.damage, 5f, by, this, "Wreck");
				}
			}
			GameManager.I.OnDeath(this, by, source);
		}

		private void OnCollisionEnter(Collision c)
		{
			if (!Alive || c.rigidbody == null)
			{
				if (Alive && c.relativeVelocity.magnitude > 11f)
				{
					AudioMan.Play("crash", c.GetContact(0).point, Mathf.Clamp01(c.relativeVelocity.magnitude / 40f), UnityEngine.Random.Range(0.9f, 1.1f));
					FX.Sparks(c.GetContact(0).point, c.GetContact(0).normal, 8, 10f);
					if (isPlayer)
					{
						ChaseCamera.Kick(0.3f);
					}
				}
				return;
			}
			Vehicle component = c.rigidbody.GetComponent<Vehicle>();
			if (component == null || !component.Alive || component.team == team || Time.time < ramNext)
			{
				return;
			}
			GameTuning i = GameTuning.I;
			Vector3 normalized = (component.Center - Center).normalized;
			Vector3 point = c.GetContact(0).point;
			float magnitude = c.relativeVelocity.magnitude;
			float num = Vector3.Dot(car.PrevVelocity, normalized);
			float num2 = Vector3.Dot(base.transform.forward, normalized);
			if (!(num < i.ramMinSpeed) && !(num2 < 0.45f))
			{
				ramNext = Time.time + 0.55f;
				bool activeSelf = rig.ram.gameObject.activeSelf;
				float num3 = (num - i.ramMinSpeed * 0.5f) * i.ramDamage * Mathf.Clamp(Mathf.Sqrt(def.mass / component.def.mass), 0.6f, 1.6f) * def.ram * mods.ram * (activeSelf ? 1f : 0.6f) * (car.Boosting ? 1.3f : 1f);
				component.Damage(num3 * mods.damage, this, point, "Ramming");
				if (component.mods.thorns > 0f)
				{
					Damage(num3 * component.mods.thorns * 1.2f, component, point, "Spite");
				}
				if (mods.ramHeal > 0f)
				{
					Mend(mods.ramHeal);
				}
				if (mods.ramBlast > 0f)
				{
					FX.Explosion(point, 4f);
					Explode.Damage(point, 7f, mods.ramBlast * mods.damage, 6f, this, this, "Blast plow");
				}
				component.car.Body.AddForce((normalized + Vector3.up * 0.35f) * Mathf.Min(9f, num * 0.25f), ForceMode.VelocityChange);
				FX.Sparks(point, Vector3.up, 24, 16f);
				AudioMan.Play("crash", point, Mathf.Clamp01(magnitude / 28f), UnityEngine.Random.Range(0.85f, 1.1f), 120f);
				if (isPlayer || component.isPlayer)
				{
					ChaseCamera.Kick(Mathf.Clamp01(num / 35f));
				}
			}
		}
	}
}
