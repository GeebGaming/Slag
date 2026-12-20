using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrashCrew
{
	public class Projectile : MonoBehaviour
	{
		private Vehicle owner;

		private Vehicle target;

		private WeaponDef w;

		private Vector3 vel;

		private float mult;

		private float born;

		private float trail;

		private int bounces;

		private static Mesh shell;

		private static Mesh rocket;

		public static void Fire(Vehicle owner, WeaponDef w, Vector3 pos, Vector3 vel, float mult, Vehicle target)
		{
			if (shell == null)
			{
				shell = Geo.Cylinder(0.5f, 1f, 8);
				rocket = Geo.Cylinder(0.5f, 1f, 8, 0.25f);
			}
			GameObject gameObject = new GameObject("Projectile");
			gameObject.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vel));
			Projectile projectile = gameObject.AddComponent<Projectile>();
			projectile.owner = owner;
			projectile.w = w;
			projectile.vel = vel;
			projectile.mult = mult;
			projectile.target = target;
			projectile.born = Time.time;
			projectile.bounces = w.bounces;
			bool flag = w.sfx == "rocket";
			bool flag2 = w.gravity > 0f || w.damage > 50f;
			GameObject obj = new GameObject("Vis");
			obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
			obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			obj.transform.localScale = (flag2 ? new Vector3(0.42f, 0.7f, 0.42f) : (flag ? new Vector3(0.2f, 0.8f, 0.2f) : new Vector3(0.13f, 1.3f, 0.13f)));
			obj.AddComponent<MeshFilter>().sharedMesh = (flag ? rocket : shell);
			obj.AddComponent<MeshRenderer>().sharedMaterial = (flag ? Assets.Surface("", new Color(0.8f, 0.2f, 0.12f)) : (flag2 ? Assets.Surface("", new Color(0.12f, 0.12f, 0.12f)) : Assets.Surface("", new Color(1f, 0.75f, 0.3f), 0f, 0f, 5f)));
			if (flag || flag2)
			{
				TrailRenderer trailRenderer = gameObject.AddComponent<TrailRenderer>();
				trailRenderer.time = (flag ? 0.28f : 0.2f);
				trailRenderer.startWidth = 0.34f;
				trailRenderer.endWidth = 0f;
				trailRenderer.sharedMaterial = Assets.Fx("fx_scorch_line", add: true, 3f);
				trailRenderer.startColor = new Color(1f, 0.65f, 0.25f, 0.9f);
				trailRenderer.endColor = new Color(1f, 0.2f, 0.05f, 0f);
				trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
			}
		}

		private void FixedUpdate()
		{
			float fixedDeltaTime = Time.fixedDeltaTime;
			float num = Time.time - born;
			if (num > w.life)
			{
				Boom(base.transform.position, null);
				return;
			}
			if (w.gravity > 0f)
			{
				vel += Vector3.down * w.gravity * fixedDeltaTime;
			}
			if (w.homing > 0f && target != null && target.Alive && num > 0.16f)
			{
				Vector3 vector = target.Center + target.car.Body.linearVelocity * 0.12f - base.transform.position;
				float num2 = w.homing * Mathf.Clamp01((num - 0.16f) * 3f) * fixedDeltaTime;
				vel = Vector3.RotateTowards(vel, vector.normalized * vel.magnitude, num2 * (MathF.PI / 180f), 0f);
			}
			float num3 = vel.magnitude * fixedDeltaTime;
			Vector3 position = base.transform.position;
			Vector3 normalized = vel.normalized;
			float num4 = ((num < fixedDeltaTime * 1.5f) ? 1.2f : 0f);
			if (Vehicle.Trace(position - normalized * num4, normalized, num3 + num4, 0.16f, (num < 0.5f || w.bounces == 0) ? owner : null, out var best))
			{
				Vehicle vehicle = (best.rigidbody ? best.rigidbody.GetComponent<Vehicle>() : null);
				if ((vehicle == null && bounces > 0 && best.normal.y < 0.7f) || (vehicle == null && bounces > 0 && Vector3.Dot(normalized, best.normal) > -0.5f))
				{
					bounces--;
					vel = Vector3.Reflect(vel, best.normal);
					base.transform.position = best.point + best.normal * 0.25f;
					FX.Sparks(best.point, best.normal, 6, 12f);
					AudioMan.Play("bounce", best.point, 0.25f, UnityEngine.Random.Range(1.2f, 1.6f), 50f);
					Destructible componentInParent = best.collider.GetComponentInParent<Destructible>();
					if ((bool)componentInParent)
					{
						componentInParent.Hit(w.damage * mult, owner);
					}
				}
				else
				{
					Boom(best.point + best.normal * 0.2f, vehicle, best.collider.GetComponentInParent<Destructible>());
				}
			}
			else
			{
				base.transform.position = position + vel * fixedDeltaTime;
				base.transform.rotation = Quaternion.LookRotation(vel);
				trail -= fixedDeltaTime;
				if (w.sfx == "rocket" && trail <= 0f)
				{
					trail = 0.025f;
					FX.Smoke(base.transform.position, 0.55f, 0.55f, 0.35f, -normalized * 2f, 0.6f);
				}
			}
		}

		private void Boom(Vector3 p, Vehicle direct, Destructible prop = null)
		{
			if (w.radius > 3f)
			{
				FX.Explosion(p, w.radius * ((w.damage > 50f) ? 1.15f : 0.85f), "explosion", Mathf.Clamp(w.damage / 40f, 0.45f, 1f));
			}
			else
			{
				FX.Explosion(p, 1.3f, null);
				AudioMan.Play("crash", p, 0.25f, UnityEngine.Random.Range(1.3f, 1.7f), 60f);
			}
			Explode.Damage(p, w.radius, w.damage * mult, w.force, owner, null, w.name, direct);
			if (w.gravity > 0f && w.damage > 20f)
			{
				FirePatch.Create(p, owner, 4.6f, 5.5f, owner ? owner.mods.special : 1f);
				if ((bool)direct)
				{
					direct.Ignite(owner, 2.5f);
				}
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
