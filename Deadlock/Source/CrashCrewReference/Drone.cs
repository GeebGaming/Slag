using UnityEngine;

namespace CrashCrew
{
	public class Drone : MonoBehaviour
	{
		private Vehicle owner;

		private int index;

		private float next;

		private Transform gun;

		public static void Create(Vehicle v, int i)
		{
			GameObject gameObject = new GameObject("Drone");
			gameObject.transform.position = v.transform.position + Vector3.up * 4f;
			Drone drone = gameObject.AddComponent<Drone>();
			drone.owner = v;
			drone.index = i;
			Geo.Obj(mat: Assets.Surface("metal", new Color(0.95f, 0.62f, 0.15f), 0.4f, 0.2f), name: "b", mesh: Geo.Cylinder(0.5f, 0.28f, 8, 0.3f), parent: gameObject.transform, pos: Vector3.zero, rot: Quaternion.identity);
			Geo.Obj("e", Geo.Cylinder(0.16f, 0.2f, 8), Assets.Surface("", new Color(0.3f, 0.8f, 1f), 0f, 0f, 4f), gameObject.transform, Vector3.up * 0.2f, Quaternion.identity);
			drone.gun = Geo.Obj("g", Geo.Box(new Vector3(0.14f, 0.14f, 0.9f)), Assets.Surface("metal", new Color(0.2f, 0.22f, 0.25f)), gameObject.transform, Vector3.down * 0.15f, Quaternion.identity).transform;
		}

		private void Update()
		{
			if (!owner || !owner.Alive)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			float f = Time.time * 1.6f + (float)index * 2.1f;
			Vector3 b = owner.transform.position + new Vector3(Mathf.Cos(f) * 3.2f, owner.rig.bounds.max.y + 2.2f + Mathf.Sin(Time.time * 3f + (float)index) * 0.25f, Mathf.Sin(f) * 3.2f);
			base.transform.position = Vector3.Lerp(base.transform.position, b, Time.deltaTime * 14f);
			Vehicle vehicle = null;
			float num = 42f;
			foreach (Vehicle vehicle3 in GameManager.I.vehicles)
			{
				if ((bool)vehicle3 && vehicle3.Alive && vehicle3.team != owner.team)
				{
					float num2 = Vector3.Distance(vehicle3.Center, base.transform.position);
					if (num2 < num)
					{
						num = num2;
						vehicle = vehicle3;
					}
				}
			}
			if (vehicle == null || !GameManager.I.Fighting)
			{
				return;
			}
			Vector3 normalized = (vehicle.Center - base.transform.position).normalized;
			gun.rotation = Quaternion.LookRotation(normalized);
			if (Time.time < next)
			{
				return;
			}
			next = Time.time + 0.24f;
			if (Vehicle.Trace(base.transform.position, normalized, 46f, 0.25f, owner, out var best))
			{
				Vehicle vehicle2 = (best.rigidbody ? best.rigidbody.GetComponent<Vehicle>() : null);
				if (!(vehicle2 == null))
				{
					vehicle2.Damage(4.5f * owner.mods.damage, owner, best.point, "Gun drone");
					FX.Tracer(base.transform.position, best.point, new Color(0.5f, 0.85f, 1f));
					FX.Sparks(best.point, best.normal, 2);
					AudioMan.Play("mg", base.transform.position, 0.16f, 1.5f, 50f);
				}
			}
		}
	}
}
