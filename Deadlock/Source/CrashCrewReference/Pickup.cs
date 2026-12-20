using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public class Pickup : MonoBehaviour
	{
		public static readonly List<Pickup> All = new List<Pickup>();

		public PickupKind kind;

		public WeaponId weapon;

		private float respawn;

		private Transform vis;

		private Color color;

		private Renderer ring;

		public bool Ready => respawn <= 0f;

		public static Pickup Create(PickupKind k, WeaponId w, Vector3 p)
		{
			if (Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var hitInfo, 80f, Layers.World, QueryTriggerInteraction.Ignore))
			{
				p = hitInfo.point;
			}
			GameObject obj = new GameObject("Pickup " + k);
			obj.transform.position = p;
			Pickup pickup = obj.AddComponent<Pickup>();
			pickup.kind = k;
			pickup.weapon = w;
			pickup.Build();
			return pickup;
		}

		private void OnEnable()
		{
			All.Add(this);
		}

		private void OnDisable()
		{
			All.Remove(this);
		}

		private static Material Glow(Color c, float e)
		{
			return Assets.Surface("", c, 0.3f, 0f, e);
		}

		private void Build()
		{
			color = ((kind == PickupKind.Health) ? new Color(0.25f, 1f, 0.4f) : ((kind == PickupKind.Turbo) ? new Color(0.3f, 0.65f, 1f) : ((kind == PickupKind.Mines) ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.72f, 0.2f))));
			ring = Geo.Obj("Pad", Geo.Cylinder(1.5f, 0.08f, 24), Glow(color, 1.5f), base.transform, Vector3.up * 0.05f, Quaternion.identity).GetComponent<Renderer>();
			Geo.Obj("PadIn", Geo.Cylinder(1.25f, 0.1f, 24), Assets.Surface("", new Color(0.06f, 0.06f, 0.07f)), base.transform, Vector3.up * 0.055f, Quaternion.identity);
			vis = new GameObject("Vis").transform;
			vis.SetParent(base.transform, worldPositionStays: false);
			vis.localPosition = Vector3.up * 1.3f;
			Material mat = Glow(color, 1.1f);
			if (kind == PickupKind.Weapon)
			{
				VehicleDef vehicleDef = GameTuning.I.vehicles[(int)weapon];
				WeaponRig weaponRig = PackModel.BuildWeapon(weapon, vis, PackModel.Mat(vehicleDef.hullHex, GameTuning.Hex(vehicleDef.hullHex)));
				weaponRig.root.localScale = Vector3.one * 1.25f;
				weaponRig.root.localPosition = new Vector3(0f, -0.3f, -0.4f);
			}
			else if (kind == PickupKind.Health)
			{
				Geo.Obj("a", Geo.Box(new Vector3(1.3f, 0.42f, 0.42f)), mat, vis, Vector3.zero, Quaternion.identity);
				Geo.Obj("b", Geo.Box(new Vector3(0.42f, 1.3f, 0.42f)), mat, vis, Vector3.zero, Quaternion.identity);
			}
			else if (kind == PickupKind.Turbo)
			{
				for (int i = 0; i < 2; i++)
				{
					Geo.Obj("c", Geo.Cylinder(0.3f, 1.1f, 12), mat, vis, new Vector3((float)i * 0.7f - 0.35f, 0f, 0f), Quaternion.identity);
					Geo.Obj("t", Geo.Cylinder(0.3f, 0.3f, 12, 0.1f), Assets.Surface("metal", Color.white, 0.5f, 0.5f), vis, new Vector3((float)i * 0.7f - 0.35f, 0.7f, 0f), Quaternion.identity);
				}
			}
			else
			{
				Geo.Obj("m", Geo.Cylinder(0.7f, 0.3f, 12, 0.5f), Assets.Surface("hazard", Color.white), vis, Vector3.zero, Quaternion.Euler(25f, 0f, 0f));
				Geo.Obj("l", Geo.Cylinder(0.2f, 0.5f, 8), mat, vis, Vector3.zero, Quaternion.Euler(25f, 0f, 0f));
			}
			Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Object.Destroy(componentsInChildren[j]);
			}
		}

		private void Update()
		{
			if (respawn > 0f)
			{
				respawn -= Time.deltaTime;
				if (respawn <= 0f)
				{
					vis.gameObject.SetActive(value: true);
					ring.enabled = true;
					FX.Glow(base.transform.position, color, 8);
				}
				return;
			}
			vis.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
			vis.localPosition = Vector3.up * (1.35f + Mathf.Sin(Time.time * 2.2f + base.transform.position.x) * 0.18f);
			foreach (Vehicle vehicle in GameManager.I.vehicles)
			{
				if ((bool)vehicle && vehicle.Alive && vehicle.isPlayer && !((vehicle.Center - (base.transform.position + Vector3.up)).sqrMagnitude > 10.240001f) && (kind != PickupKind.Health || !(vehicle.health >= vehicle.maxHealth * 0.98f)) && (kind != PickupKind.Turbo || !(vehicle.car.turbo > 92f)) && (kind != PickupKind.Mines || vehicle.mines < GameTuning.I.mineMax))
				{
					Take(vehicle);
					break;
				}
			}
		}

		private void Take(Vehicle v)
		{
			GameTuning i = GameTuning.I;
			string text = "";
			switch (kind)
			{
			case PickupKind.Health:
				v.Heal(v.maxHealth * i.healthPickup);
				text = "REPAIRED";
				break;
			case PickupKind.Turbo:
				v.car.turbo = 100f;
				text = "TURBO FULL";
				break;
			case PickupKind.Mines:
				v.mines = Mathf.Min(i.mineMax, v.mines + 2);
				text = "+2 MINES";
				break;
			default:
			{
				for (int j = 0; j < 6; j++)
				{
					if (v.level[j] > 0)
					{
						v.charge[j] = Mathf.Min(v.MaxCharge(j), v.charge[j] + 1f);
					}
				}
				text = "WEAPONS CHARGED";
				break;
			}
			}
			if (v.isPlayer)
			{
				HUD.Toast(text, color);
				AudioMan.UI((kind == PickupKind.Health) ? "health" : "pickup");
			}
			else
			{
				AudioMan.Play("pickup", base.transform.position, 0.3f, 1f, 40f);
			}
			FX.Glow(base.transform.position, color, 14);
			FX.Ring(base.transform.position, 6f, color);
			respawn = ((kind == PickupKind.Health) ? 9999f : i.pickupRespawn);
			vis.gameObject.SetActive(value: false);
			ring.enabled = false;
		}
	}
}
