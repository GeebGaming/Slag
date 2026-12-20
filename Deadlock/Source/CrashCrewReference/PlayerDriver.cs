using UnityEngine;

namespace CrashCrew
{
	public class PlayerDriver : MonoBehaviour
	{
		private Vehicle v;

		private float steer;

		private float scan;

		private bool want;

		private GameObject marker;

		private void Awake()
		{
			v = GetComponent<Vehicle>();
		}

		private void Update()
		{
			if (!GameManager.I.Fighting || !v.Alive || !(Time.timeScale > 0f))
			{
				if (Time.timeScale > 0f)
				{
					v.manned = (want = false);
					Mark(on: false);
				}
				v.car.cmd = default(DriveCommand);
				v.fireMg = false;
				return;
			}
			steer = Mathf.MoveTowards(steer, GameInput.Steer, Time.deltaTime * (float)((Mathf.Abs(GameInput.Steer) < 0.1f) ? 9 : 6));
			v.car.cmd = new DriveCommand
			{
				throttle = GameInput.Throttle,
				steer = steer,
				drift = GameInput.Drift,
				turbo = GameInput.Turbo,
				jump = GameInput.Jump
			};
			Turret();
			v.fireMg = GameInput.Gun && !v.manned;
			if (v.manned && GameInput.Gun)
			{
				v.FireSpecial();
			}
			if (GameInput.MineDown)
			{
				v.DropMine();
			}
			int cycle = GameInput.Cycle;
			if (cycle != 0)
			{
				v.Cycle(cycle);
			}
			int slot = GameInput.Slot;
			if (slot >= 0)
			{
				for (int i = 0; i < 6; i++)
				{
					if (v.level[i] > 0 && slot-- == 0)
					{
						v.Select(i);
						break;
					}
				}
			}
			if ((bool)ChaseCamera.I)
			{
				ChaseCamera.I.lookBack = GameInput.LookBack && !v.manned;
			}
			scan -= Time.deltaTime;
			if (scan <= 0f)
			{
				scan = 0.08f;
				v.target = Find(v);
			}
		}

		private void Turret()
		{
			want = ((!GameInput.ToggleTurret) ? GameInput.Turret : (GameInput.TurretDown ? (!want) : want));
			bool flag = want && v.HasTurret;
			if (flag && !v.manned)
			{
				Vector3 vector = ((v.target != null && v.target.Alive) ? (v.target.Center - v.Eye) : Vector3.ProjectOnPlane(v.transform.forward, Vector3.up));
				v.aimYaw = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
				v.aimPitch = Mathf.Clamp((0f - Mathf.Atan2(vector.y, new Vector2(vector.x, vector.z).magnitude)) * 57.29578f, -50f, 30f);
				vector = v.Eye;
				AudioMan.UI("ui_move", 0.5f);
			}
			v.manned = flag;
			if (!flag)
			{
				v.lockOn = null;
				Mark(on: false);
				return;
			}
			Vector2 vector2 = GameInput.Aim * (ChaseCamera.I.cam.fieldOfView / 62f);
			v.aimYaw += vector2.x;
			v.aimPitch = Mathf.Clamp(v.aimPitch - vector2.y, -55f, 32f);
			UpdateAim();
		}

		public void UpdateAim()
		{
			Vector3 eye = v.Eye;
			Vector3 vector = v.AimRotation * Vector3.forward;
			WeaponDef obj = GameTuning.I.weapons[v.current];
			bool flag = obj.gravity > 0f;
			float num = (flag ? 72 : 150);
			v.aimHit = (Vehicle.Trace(eye, vector, num, 0f, v, out var best) ? best.point : (eye + vector * num));
			if ((v.aimHit - eye).magnitude < 3f)
			{
				v.aimHit = eye + vector * 3f;
			}
			if (flag && Physics.Raycast(v.aimHit + Vector3.up * 0.5f - vector * 0.3f, Vector3.down, out var hitInfo, 60f, Layers.World, QueryTriggerInteraction.Ignore))
			{
				v.aimHit = hitInfo.point;
			}
			v.lockOn = null;
			float num2 = ((obj.homing > 60f) ? 14 : 7);
			if (obj.homing > 0f)
			{
				foreach (Vehicle vehicle in GameManager.I.vehicles)
				{
					if ((bool)vehicle && vehicle.Alive && vehicle.team != v.team)
					{
						Vector3 to = vehicle.Center - eye;
						float num3 = Vector3.Angle(vector, to);
						if (num3 < num2 && to.magnitude < 130f && !Physics.Linecast(eye, vehicle.Center + Vector3.up * 0.5f, Layers.World, QueryTriggerInteraction.Ignore))
						{
							num2 = num3;
							v.lockOn = vehicle;
						}
					}
				}
			}
			Mark(flag);
			if (flag)
			{
				marker.transform.position = v.aimHit + Vector3.up * 0.15f;
			}
		}

		private void Mark(bool on)
		{
			if (on && !marker)
			{
				marker = Geo.Obj("Landing", Geo.Cylinder(GameTuning.I.weapons[3].radius, 0.06f, 32), Assets.Beam(new Color(1f, 0.6f, 0.15f)), null, Vector3.zero, Quaternion.identity);
			}
			if ((bool)marker)
			{
				marker.SetActive(on);
			}
		}

		private void OnDestroy()
		{
			if ((bool)marker)
			{
				Object.Destroy(marker);
			}
		}

		public static Vehicle Find(Vehicle v)
		{
			Vehicle result = null;
			float num = 1E+09f;
			Vector3 forward = v.transform.forward;
			forward.y *= 0.3f;
			foreach (Vehicle vehicle in GameManager.I.vehicles)
			{
				if (!vehicle || vehicle == v || !vehicle.Alive || vehicle.team == v.team)
				{
					continue;
				}
				Vector3 vector = vehicle.Center - v.Center;
				float magnitude = vector.magnitude;
				if (magnitude > 115f)
				{
					continue;
				}
				Vector3 to = vector;
				to.y *= 0.3f;
				float num2 = Vector3.Angle(forward, to);
				if (!(num2 > 48f))
				{
					float num3 = num2 * 1.5f + magnitude * 0.55f - (float)((vehicle == v.target) ? 14 : 0);
					if (!(num3 >= num) && !Physics.Linecast(v.Center + Vector3.up * 0.8f, vehicle.Center + Vector3.up * 0.5f, Layers.World, QueryTriggerInteraction.Ignore))
					{
						num = num3;
						result = vehicle;
					}
				}
			}
			return result;
		}
	}
}
