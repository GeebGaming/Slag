using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class Mine : MonoBehaviour
	{
		public static readonly List<Mine> All = new List<Mine>();

		private Vehicle owner;

		private float born;

		private Vector3 vel;

		private bool landed;

		private Renderer lamp;

		private static readonly WeaponDef Bomblet = new WeaponDef
		{
			name = "Bomblet",
			damage = 18f,
			radius = 4.5f,
			gravity = 24f,
			force = 4f,
			life = 4f,
			sfx = ""
		};

		public static void Drop(Vehicle owner, Vector3 p)
		{
			GameObject gameObject = new GameObject("Mine");
			gameObject.transform.position = p;
			Mine mine = gameObject.AddComponent<Mine>();
			mine.owner = owner;
			mine.born = Time.time;
			mine.vel = owner.car.Body.linearVelocity * 0.3f;
			Geo.Obj("Base", Geo.Cylinder(0.75f, 0.28f, 12, 0.55f), Assets.Surface("hazard", Color.white, 0.3f), gameObject.transform, Vector3.up * 0.14f, Quaternion.identity);
			mine.lamp = Geo.Obj("Lamp", Geo.Cylinder(0.22f, 0.2f, 8), Assets.Surface("", new Color(1f, 0.15f, 0.08f), 0f, 0f, 5f), gameObject.transform, Vector3.up * 0.34f, Quaternion.identity).GetComponent<Renderer>();
			AudioMan.Play("mine", p, 0.7f);
		}

		private void OnEnable()
		{
			All.Add(this);
		}

		private void OnDisable()
		{
			All.Remove(this);
		}

		private void Update()
		{
			if (!landed)
			{
				vel += Vector3.down * 25f * Time.deltaTime;
				Vector3 vector = vel * Time.deltaTime;
				if (Physics.Raycast(base.transform.position + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 0.5f - Mathf.Min(0f, vector.y) + 0.05f, Layers.World, QueryTriggerInteraction.Ignore))
				{
					base.transform.position = hitInfo.point;
					base.transform.up = hitInfo.normal;
					landed = true;
				}
				else
				{
					base.transform.position += vector;
				}
			}
			float num = Time.time - born;
			lamp.enabled = Mathf.Repeat(num, 0.6f) < 0.3f;
			if (num > 45f)
			{
				Object.Destroy(base.gameObject);
			}
			else
			{
				if (num < 0.5f)
				{
					return;
				}
				foreach (Vehicle vehicle in GameManager.I.vehicles)
				{
					if ((bool)vehicle && vehicle.Alive && (!(vehicle == owner) || !(num < 2.5f)) && (!owner || !(vehicle != owner) || vehicle.team != owner.team) && (vehicle.transform.position - base.transform.position).sqrMagnitude < 9.61f)
					{
						Detonate();
						break;
					}
				}
			}
		}

		private void Detonate()
		{
			float num = (owner ? (owner.mods.damage * owner.mods.mineDamage) : 1f);
			FX.Explosion(base.transform.position + Vector3.up * 0.4f, 5.5f);
			Explode.Damage(base.transform.position + Vector3.up * 0.3f, 5.5f, GameTuning.I.mineDamage * num, 9f, owner, null, "Mine");
			if ((bool)owner)
			{
				for (int i = 0; i < owner.mods.mineCluster; i++)
				{
					float f = (float)i * 6.283f / (float)owner.mods.mineCluster;
					Projectile.Fire(owner, Bomblet, base.transform.position + Vector3.up, new Vector3(Mathf.Cos(f) * 9f, 13f, Mathf.Sin(f) * 9f), owner.mods.damage, null);
				}
			}
			Object.Destroy(base.gameObject);
		}
	}
}
