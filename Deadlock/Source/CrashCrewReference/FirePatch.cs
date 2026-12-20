using UnityEngine;

namespace CrashCrew
{
	public class FirePatch : MonoBehaviour
	{
		private Vehicle owner;

		private float t = 5.5f;

		private float tick;

		private float fx;

		private float R = 4.6f;

		private float power = 1f;

		public static void Create(Vector3 p, Vehicle owner, float radius = 4.6f, float life = 5.5f, float power = 1f)
		{
			if (Physics.Raycast(p + Vector3.up, Vector3.down, out var hitInfo, 14f, Layers.World, QueryTriggerInteraction.Ignore))
			{
				p = hitInfo.point;
			}
			FirePatch firePatch = new GameObject("Fire").AddComponent<FirePatch>();
			firePatch.transform.position = p;
			firePatch.owner = owner;
			firePatch.R = radius;
			firePatch.t = life;
			firePatch.power = power;
		}

		private void Update()
		{
			t -= Time.deltaTime;
			tick -= Time.deltaTime;
			fx -= Time.deltaTime;
			while (fx <= 0f)
			{
				fx += 0.1f / R;
				Vector2 vector = Random.insideUnitCircle * R;
				FX.Flame(base.transform.position + new Vector3(vector.x, 0.3f, vector.y), Random.Range(1f, 2.1f), Vector3.up * 3f, 0.5f);
			}
			if (tick <= 0f)
			{
				tick = 0.3f;
				foreach (Vehicle vehicle in GameManager.I.vehicles)
				{
					if ((bool)vehicle && vehicle.Alive && (vehicle.transform.position - base.transform.position).sqrMagnitude < R * R * 1.2f && (!(vehicle == owner) || !(R < 4f)))
					{
						vehicle.Ignite(owner, (vehicle == owner) ? 0.5f : 1.6f);
						if ((bool)owner && vehicle != owner)
						{
							vehicle.burnPower = power;
						}
					}
				}
			}
			if (t <= 0f)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
