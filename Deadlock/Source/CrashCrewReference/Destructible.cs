using UnityEngine;

namespace CrashCrew
{
	public class Destructible : MonoBehaviour
	{
		public float hp = 12f;

		public float maxHp = 12f;

		public bool explosive;

		public bool depot;

		public Color dust = Color.grey;

		private bool dead;

		private Vehicle by;

		public void Hit(float d, Vehicle who)
		{
			if (!dead && (!depot || (!(who == null) && who.isPlayer && GameManager.I.Fighting)))
			{
				if (depot)
				{
					HUD.Depot(this);
				}
				hp -= d;
				by = who;
				if (hp <= 0f)
				{
					dead = true;
					Invoke("Pop", explosive ? Random.Range(0.04f, 0.18f) : 0f);
				}
			}
		}

		private void Pop()
		{
			Vector3 p = base.transform.position + Vector3.up * 0.6f;
			Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			if (depot)
			{
				FX.Explosion(p, 11f, "explosion_big");
				Explode.Damage(p, 11f, 45f, 10f, by, null, "Fuel depot");
				GameManager.I.enc.DepotDown(this);
			}
			else if (explosive)
			{
				FX.Explosion(p, 7.5f);
				Explode.Damage(p, 8f, 34f, 9f, by, null, "Barrel");
			}
			else
			{
				FX.Dust(p, 10, 1.6f);
				FX.Explosion(p, 1.2f, null);
				AudioMan.Play("crash", p, 0.5f, 1.3f);
			}
			Object.Destroy(base.gameObject);
		}

		private void OnCollisionEnter(Collision c)
		{
			if ((bool)c.rigidbody && c.relativeVelocity.magnitude > 5f)
			{
				Hit(depot ? 25 : (explosive ? 4 : 99), c.rigidbody.GetComponent<Vehicle>());
			}
		}
	}
}
