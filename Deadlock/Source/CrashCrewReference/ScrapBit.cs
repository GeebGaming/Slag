using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class ScrapBit : MonoBehaviour
	{
		public static readonly List<ScrapBit> All = new List<ScrapBit>();

		private static Mesh mesh;

		private int value;

		private Vector3 vel;

		private float t;

		private bool landed;

		public static bool Vacuum;

		public static void Burst(Vector3 p, int total)
		{
			if (mesh == null)
			{
				mesh = Geo.Cylinder(0.34f, 0.16f, 6);
			}
			int num = Mathf.Clamp(total / 2, 1, 14);
			for (int i = 0; i < num; i++)
			{
				ScrapBit scrapBit = Geo.Obj("Scrap", mesh, Assets.Surface("", new Color(1f, 0.66f, 0.12f), 0.4f, 0f, 1.6f), null, p + Vector3.up, Random.rotation).AddComponent<ScrapBit>();
				scrapBit.value = total / num + ((i < total % num) ? 1 : 0);
				Vector2 vector = Random.insideUnitCircle * 7f;
				scrapBit.vel = new Vector3(vector.x, Random.Range(6f, 11f), vector.y);
			}
		}

		private void OnEnable()
		{
			All.Add(this);
		}

		private void OnDisable()
		{
			All.Remove(this);
		}

		public void Collect()
		{
			GameManager.I.AddScrap(value);
			Object.Destroy(base.gameObject);
		}

		private void Update()
		{
			Vehicle player = GameManager.I.player;
			t += Time.deltaTime;
			base.transform.Rotate(90f * Time.deltaTime, 200f * Time.deltaTime, 0f);
			if (!player || !player.Alive)
			{
				return;
			}
			Vector3 vector = player.Center - base.transform.position;
			float magnitude = vector.magnitude;
			if (t > 0.5f && (Vacuum || magnitude < 11f * player.mods.magnet))
			{
				base.transform.position += vector / magnitude * Mathf.Min(magnitude, (18f + t * 10f + player.car.Body.linearVelocity.magnitude) * Time.deltaTime);
				if (magnitude < 2f)
				{
					GameManager.I.AddScrap(value);
					Object.Destroy(base.gameObject);
				}
			}
			else if (!landed)
			{
				vel += Vector3.down * 24f * Time.deltaTime;
				Vector3 vector2 = vel * Time.deltaTime;
				if (vel.y < 0f && Physics.Raycast(base.transform.position, Vector3.down, out var hitInfo, 0.4f - vector2.y, Layers.World, QueryTriggerInteraction.Ignore))
				{
					base.transform.position = hitInfo.point + Vector3.up * 0.4f;
					landed = true;
				}
				else
				{
					base.transform.position += vector2;
				}
				if (base.transform.position.y < -5f)
				{
					Object.Destroy(base.gameObject);
				}
			}
		}
	}
}
