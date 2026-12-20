using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public static class Explode
	{
		private static readonly Collider[] cols = new Collider[64];

		private static readonly HashSet<Object> seen = new HashSet<Object>();

		public static void Damage(Vector3 p, float radius, float dmg, float force, Vehicle owner, Vehicle skip, string source, Vehicle direct = null)
		{
			int num = Physics.OverlapSphereNonAlloc(p, radius, cols, Layers.Shootable, QueryTriggerInteraction.Ignore);
			List<(Vehicle, float)> list = new List<(Vehicle, float)>();
			List<Destructible> list2 = new List<Destructible>();
			seen.Clear();
			for (int i = 0; i < num; i++)
			{
				Rigidbody attachedRigidbody = cols[i].attachedRigidbody;
				Vehicle vehicle = (attachedRigidbody ? attachedRigidbody.GetComponent<Vehicle>() : null);
				if (vehicle != null)
				{
					if (vehicle != skip && seen.Add(vehicle))
					{
						list.Add((vehicle, Vector3.Distance(p, cols[i].ClosestPoint(p))));
					}
					continue;
				}
				Destructible componentInParent = cols[i].GetComponentInParent<Destructible>();
				if (componentInParent != null && seen.Add(componentInParent))
				{
					list2.Add(componentInParent);
				}
			}
			foreach (var item3 in list)
			{
				Vehicle item = item3.Item1;
				float item2 = item3.Item2;
				float num2 = ((item == direct) ? 1f : Mathf.Lerp(1f, 0.3f, item2 / radius));
				if (item == owner)
				{
					num2 *= 0.3f;
				}
				if ((bool)item.car.Body && item.Alive)
				{
					item.car.Body.AddForce(((item.Center - p).normalized + Vector3.up * 0.55f) * force * num2 * Mathf.Clamp(1600f / item.def.mass, 0.5f, 1.3f), ForceMode.VelocityChange);
					item.car.Body.AddTorque(Random.onUnitSphere * force * num2 * 0.25f, ForceMode.VelocityChange);
				}
				item.Damage(dmg * num2, owner, p, source);
			}
			foreach (Destructible item4 in list2)
			{
				if ((bool)item4)
				{
					item4.Hit(dmg, owner);
				}
			}
		}
	}
}
