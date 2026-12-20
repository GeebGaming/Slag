using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrashCrew
{
	public class Arena : MonoBehaviour
	{
		public static readonly string[] Names = new string[3] { "SALVAGE YARD", "PIER 13", "DOWNTOWN" };

		public static Color DustColor = new Color(0.7f, 0.58f, 0.45f);

		public NavGrid nav;

		public float half;

		public int id;

		public Vector3 stage;

		private System.Random rnd;

		private static readonly Color[] Cans = new Color[6]
		{
			new Color(0.86f, 0.27f, 0.2f),
			new Color(0.2f, 0.48f, 0.75f),
			new Color(0.93f, 0.66f, 0.18f),
			new Color(0.25f, 0.6f, 0.48f),
			new Color(0.9f, 0.88f, 0.82f),
			new Color(0.85f, 0.42f, 0.16f)
		};

		private Material concrete;

		private Material asphalt;

		private Material ground;

		private Material metal;

		private Material hazard;

		private Material dark;

		private Material steel;

		private readonly List<(PickupKind, WeaponId, Vector3)> picks = new List<(PickupKind, WeaponId, Vector3)>();

		public Vector3 playerStart;

		public static Arena Build(int id)
		{
			Arena arena = new GameObject("Arena " + Names[id]).AddComponent<Arena>();
			arena.id = id;
			arena.rnd = new System.Random(40 + id);
			arena.Mats();
			switch (id)
			{
			case 0:
				arena.Salvage();
				break;
			case 1:
				arena.Pier();
				break;
			default:
				arena.Downtown();
				break;
			}
			return arena.Done();
		}

		private Arena Done()
		{
			Physics.SyncTransforms();
			nav = new NavGrid(half);
			DynamicGI.UpdateEnvironment();
			return this;
		}

		private void Mats()
		{
			concrete = Assets.Surface("concrete", (id == 1) ? new Color(0.62f, 0.66f, 0.74f) : new Color(0.82f, 0.79f, 0.73f));
			asphalt = Assets.Surface("asphalt", new Color(0.68f, 0.68f, 0.7f), (id == 1) ? 0.45f : 0.2f);
			ground = Assets.Surface("ground", new Color(0.74f, 0.64f, 0.53f), 0.05f);
			metal = Assets.Surface("metal", new Color(0.62f, 0.66f, 0.7f), 0.45f, 0.4f);
			hazard = Assets.Surface("hazard", Color.white, 0.25f);
			dark = Assets.Surface("metal", new Color(0.25f, 0.27f, 0.3f), 0.4f, 0.3f);
			steel = Assets.Surface("metal", new Color(0.95f, 0.62f, 0.15f), 0.35f, 0.1f);
		}

		private GameObject B(float x, float y, float z, float sx, float sy, float sz, Material m, float yaw = 0f, bool solid = true)
		{
			GameObject gameObject = Geo.Obj("Box", Geo.Box(new Vector3(sx, sy, sz), (m.name == "facade") ? 22 : 5), m, base.transform, new Vector3(x, y + sy / 2f, z), Quaternion.Euler(0f, yaw, 0f));
			if (solid)
			{
				gameObject.AddComponent<BoxCollider>().size = new Vector3(sx, sy, sz);
			}
			return gameObject;
		}

		private GameObject R(float x, float y, float z, float w, float h, float len, float yaw, Material m)
		{
			Mesh mesh = Geo.Ramp(new Vector3(w, h, len));
			GameObject gameObject = Geo.Obj("Ramp", mesh, m, base.transform, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
			MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
			meshCollider.sharedMesh = mesh;
			meshCollider.convex = true;
			float num = Mathf.Atan2(h, len) * 57.29578f;
			Geo.Obj("Lip", Geo.Box(new Vector3(w, 0.03f, 0.7f)), hazard, gameObject.transform, new Vector3(0f, h - Mathf.Tan(num * (MathF.PI / 180f)) * 0.4f + 0.02f, len / 2f - 0.4f), Quaternion.Euler(0f - num, 0f, 0f));
			return gameObject;
		}

		private GameObject C(float x, float y, float z, float r, float h, Material m, float top = -1f, bool solid = true, int seg = 20)
		{
			Mesh mesh = Geo.Cylinder(r, h, seg, top);
			GameObject gameObject = Geo.Obj("Cyl", mesh, m, base.transform, new Vector3(x, y + h / 2f, z), Quaternion.identity);
			if (solid)
			{
				MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
				meshCollider.sharedMesh = mesh;
				meshCollider.convex = true;
			}
			return gameObject;
		}

		private void Can(float x, float y, float z, float yaw, int color = -1)
		{
			Color tint = Cans[(color < 0) ? rnd.Next(Cans.Length) : color];
			if (id == 1)
			{
				tint *= 0.85f;
			}
			tint.a = 1f;
			B(x, y, z, 3.2f, 3.2f, 12f, Assets.Surface("corrugated", tint, 0.3f, 0.15f), yaw);
		}

		private void Barrel(float x, float z, float y = 0f)
		{
			GameObject gameObject = C(x, y, z, 0.5f, 1.35f, Assets.Surface("metal", new Color(0.85f, 0.16f, 0.1f), 0.5f, 0.2f), -1f, solid: true, 12);
			gameObject.name = "Barrel";
			Geo.Obj("Band", Geo.Cylinder(0.52f, 0.3f, 12), hazard, gameObject.transform, Vector3.zero, Quaternion.identity);
			Destructible destructible = gameObject.AddComponent<Destructible>();
			destructible.explosive = true;
			destructible.hp = 8f;
		}

		private void Barrels(float x, float z, int n, float y = 0f)
		{
			for (int i = 0; i < n; i++)
			{
				float f = (float)i * 2.2f;
				Barrel(x + Mathf.Cos(f) * ((i == 0) ? 0f : 1.25f), z + Mathf.Sin(f) * ((i == 0) ? 0f : 1.25f), y);
			}
		}

		private void Crate(float x, float z, float y = 0f, float s = 1.7f)
		{
			GameObject gameObject = B(x, y, z, s, s, s, Assets.Surface("ground", new Color(0.62f, 0.42f, 0.24f)), rnd.Next(90));
			gameObject.name = "Crate";
			Geo.Obj("Rim", Geo.Box(new Vector3(s * 1.04f, s * 0.14f, s * 1.04f)), Assets.Surface("ground", new Color(0.42f, 0.27f, 0.15f)), gameObject.transform, Vector3.zero, Quaternion.identity);
			gameObject.AddComponent<Destructible>().hp = 3f;
		}

		private void Junk(int car, float x, float y, float z, Vector3 euler)
		{
			VehicleDef vehicleDef = GameTuning.I.vehicles[car];
			GameObject gameObject = new GameObject("Junk");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(euler));
			float num = 0.3f + (float)rnd.NextDouble() * 0.3f;
			VehicleRig vehicleRig = PackModel.BuildVehicle(vehicleDef, gameObject.transform, PackModel.Mat(vehicleDef.hullHex, new Color(0.42f * num * 2f, 0.26f * num * 2f, 0.16f * num * 2f), rnd.Next(3) == 0));
			if (rnd.Next(2) == 0)
			{
				foreach (Transform wheel in vehicleRig.wheels)
				{
					wheel.gameObject.SetActive(value: false);
				}
			}
			vehicleRig.ram.gameObject.SetActive(value: false);
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			boxCollider.center = vehicleRig.bounds.center;
			boxCollider.size = vehicleRig.bounds.size;
		}

		private void Lamp(float x, float z, Color c, float h = 9f, float power = 900f, float range = 34f)
		{
			B(x, 0f, z, 0.35f, h, 0.35f, dark);
			GameObject gameObject = B(x, h, z, 1.8f, 0.25f, 1.8f, Assets.Surface("", c, 0f, 0f, 4f), 0f, solid: false);
			Light light = new GameObject("Light").AddComponent<Light>();
			light.transform.SetParent(gameObject.transform, worldPositionStays: false);
			light.transform.localPosition = Vector3.down * 0.6f;
			light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			light.type = LightType.Spot;
			light.spotAngle = 135f;
			light.innerSpotAngle = 60f;
			light.color = c;
			light.intensity = power;
			light.range = range;
			light.shadows = LightShadows.None;
		}

		private void Walls(float h, Material m, Material trim)
		{
			for (int i = 0; i < 4; i++)
			{
				Quaternion quaternion = Quaternion.Euler(0f, i * 90, 0f);
				Vector3 vector = quaternion * new Vector3(0f, 0f, half + 1f);
				bool flag = i % 2 == 1;
				B(vector.x, 0f, vector.z, flag ? 2f : (half * 2f + 4f), h, flag ? (half * 2f + 4f) : 2f, m);
				Vector3 vector2 = quaternion * new Vector3(0f, 0f, half - 0.06f);
				B(vector2.x, 0.9f, vector2.z, flag ? 0.1f : (half * 2f), 0.8f, flag ? (half * 2f) : 0.1f, trim, 0f, solid: false);
				GameObject obj = new GameObject("Blocker");
				obj.layer = 10;
				obj.transform.SetParent(base.transform, worldPositionStays: false);
				obj.transform.position = quaternion * new Vector3(0f, 30f, half + 1.5f);
				obj.transform.rotation = quaternion;
				obj.AddComponent<BoxCollider>().size = new Vector3(half * 2f + 10f, 60f, 3f);
			}
		}

		private void P(PickupKind k, float x, float z, WeaponId w = WeaponId.TwinGuns)
		{
			picks.Add((k, w, new Vector3(x, 0f, z)));
		}

		public void SpawnPickups()
		{
			foreach (var (k, w, p) in picks)
			{
				Pickup.Create(k, w, p).transform.SetParent(base.transform, worldPositionStays: true);
			}
		}

		private void Sky(Color top, Color mid, Color bot, Vector3 sunEuler, Color sun, float sunI, float fog, Color amb, float stars = 0f, float shadow = 0.85f)
		{
			Light light = new GameObject("Sun").AddComponent<Light>();
			light.transform.SetParent(base.transform);
			light.type = LightType.Directional;
			light.transform.rotation = Quaternion.Euler(sunEuler);
			light.color = sun;
			light.intensity = sunI;
			light.shadows = LightShadows.Soft;
			light.shadowStrength = shadow;
			RenderSettings.sun = light;
			Material material = new Material(Resources.Load<Shader>("Shaders/Sky"));
			material.SetColor("_Top", top);
			material.SetColor("_Mid", mid);
			material.SetColor("_Bot", bot);
			material.SetColor("_SunCol", sun * Mathf.Min(1f, sunI));
			material.SetVector("_SunDir", -light.transform.forward);
			material.SetFloat("_Stars", stars);
			RenderSettings.skybox = material;
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = Color.Lerp(mid, bot, 0.25f);
			RenderSettings.fogDensity = fog;
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = amb * 1.5f;
			RenderSettings.ambientEquatorColor = amb * 1.2f;
			RenderSettings.ambientGroundColor = amb * 0.8f;
			RenderSettings.reflectionIntensity = 0.7f;
		}

		private void SalvageEnv()
		{
			if (half == 0f)
			{
				half = 72f;
			}
			DustColor = new Color(0.78f, 0.6f, 0.42f);
			Sky(new Color(0.27f, 0.5f, 0.74f), new Color(0.93f, 0.79f, 0.62f), new Color(0.5f, 0.4f, 0.31f), new Vector3(38f, -52f, 0f), new Color(1f, 0.9f, 0.76f), 2f, 0.0042f, new Color(0.52f, 0.5f, 0.52f));
			B(0f, -2f, 0f, 420f, 2f, 420f, ground);
			Walls(5f, Assets.Surface("corrugated", new Color(0.62f, 0.42f, 0.3f), 0.2f, 0.1f), hazard);
			for (int i = 0; i < 26; i++)
			{
				float f = (float)i / 26f * 6.283f;
				float num = 95 + rnd.Next(35);
				if (i % 3 == 0)
				{
					float num2 = 6 + rnd.Next(6);
					C(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num, num2 * 2f, num2, ground, num2 * 0.5f, solid: false, 9);
					continue;
				}
				for (int j = 0; j < 1 + rnd.Next(4); j++)
				{
					Can(Mathf.Cos(f) * num, (float)j * 3.2f, Mathf.Sin(f) * num, rnd.Next(4) * 45);
				}
			}
		}

		private void Salvage()
		{
			SalvageEnv();
			B(0f, 0f, 0f, 24f, 4f, 24f, concrete);
			for (int i = 0; i < 4; i++)
			{
				Vector3 vector = Quaternion.Euler(0f, i * 90, 0f) * new Vector3(0f, 0f, -19f);
				R(vector.x, 0f, vector.z, 10f, 4f, 14f, i * 90, metal);
			}
			B(0f, 4f, 0f, 3.4f, 22f, 3.4f, steel);
			B(0f, 23f, 8f, 2.2f, 2.2f, 44f, steel);
			B(0f, 25.2f, 0f, 4.4f, 3f, 4.4f, dark);
			B(0f, 12f, 26f, 0.25f, 11f, 0.25f, dark, 0f, solid: false);
			Junk(2, 0f, 9.4f, 26f, new Vector3(0f, 35f, 8f));
			B(0f, 22f, -12f, 4.5f, 3.4f, 4.5f, concrete);
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = 0; k < 2; k++)
				{
					Can((float)j * (44f + (float)k * 3.2f), 0f, -14f, 0f);
					Can((float)j * (44f + (float)k * 3.2f), 0f, 14f, 0f);
				}
				R((float)j * 45.6f, 0f, -27f, 6.4f, 3.2f, 14f, 0f, metal);
				R((float)j * 45.6f, 0f, 27f, 6.4f, 3.2f, 14f, 180f, metal);
				Can(j * 26, 0f, -46f, 90f);
				Can(j * 26, 0f, -53f, 90f);
				Can(j * 26, 3.2f, -53f, 90f);
				Can(j * 40, 0f, -53f, 90f);
				Can(j * 26, 0f, 46f, 90f);
				Can(j * 26, 0f, 53f, 90f);
				Can(j * 40, 0f, 53f, 90f);
				Can(j * 40, 3.2f, 53f, 90f);
				Can(j * 62, 0f, 48f, 20 * j);
				Can(j * 62, 0f, -44f, -15 * j);
				R(0f, 0f, (float)j * 66.5f, 34f, 5f, 11f, (j <= 0) ? 180 : 0, ground);
				Barrels(j * 20, 22f, 4);
				Barrels(j * 33, -34f, 4);
				Barrels(j * 60, 0f, 3);
				Barrels(j * 12, -52f, 3);
				Barrels(j * 34, 36f, 3);
				Barrels(j * 9, 9f, 2, 4f);
				for (int l = 0; l < 4; l++)
				{
					Crate(j * (30 + l * 2), 2 + l % 2 * 2);
				}
			}
			Junk(3, -60f, 0f, 24f, new Vector3(0f, 40f, 0f));
			Junk(0, -59f, 2.2f, 24f, new Vector3(6f, 120f, 5f));
			Junk(5, 60f, 0f, 25f, new Vector3(0f, -30f, 0f));
			Junk(4, 60f, 2.2f, 26f, new Vector3(-5f, 60f, 4f));
			Junk(1, 30f, 1.9f, -24f, new Vector3(0f, 20f, 180f));
			Junk(4, -30f, 0f, 24f, new Vector3(0f, 75f, 0f));
			Junk(2, 62f, 0f, -24f, new Vector3(0f, 15f, 0f));
			Junk(5, -62f, 0f, -22f, new Vector3(0f, 100f, 0f));
			P(PickupKind.Health, 8f, -8f);
			P(PickupKind.Health, -58f, 58f);
			P(PickupKind.Health, 58f, -58f);
			P(PickupKind.Turbo, 0f, 46f);
			P(PickupKind.Turbo, 0f, -46f);
			P(PickupKind.Mines, -8f, 8f);
			P(PickupKind.Mines, 54f, 36f);
			P(PickupKind.Weapon, 45.6f, 14f, WeaponId.Cannon);
			P(PickupKind.Weapon, -45.6f, -14f, WeaponId.MissileRack);
			P(PickupKind.Weapon, 33f, -44f, WeaponId.Mortar);
			P(PickupKind.Weapon, -33f, 44f, WeaponId.RocketPods);
			P(PickupKind.Weapon, 33f, 44f);
			P(PickupKind.Weapon, -33f, -44f, WeaponId.Rotary);
			P(PickupKind.Weapon, 24f, 0f, WeaponId.RocketPods);
			P(PickupKind.Weapon, -24f, 0f);
			stage = new Vector3(0f, 0f, -50f);
		}

		private void PierEnv()
		{
			if (half == 0f)
			{
				half = 76f;
			}
			DustColor = new Color(0.42f, 0.46f, 0.55f);
			Sky(new Color(0.05f, 0.09f, 0.2f), new Color(0.27f, 0.38f, 0.54f), new Color(0.06f, 0.09f, 0.15f), new Vector3(42f, 140f, 0f), new Color(0.68f, 0.8f, 1f), 1.9f, 0.0045f, new Color(0.36f, 0.43f, 0.56f), 1.2f, 0.65f);
			B(0f, -3f, 0f, half * 2f + 6f, 3f, half * 2f + 6f, asphalt);
			B(0f, -4f, 0f, 700f, 0.5f, 700f, Assets.Surface("", new Color(0.02f, 0.05f, 0.09f), 0.93f, 0.1f), 0f, solid: false);
			Walls(3.5f, concrete, hazard);
			for (int i = 0; i < 9; i++)
			{
				float x = -160 + i * 40;
				float sy = 20 + rnd.Next(45);
				B(x, -4f, 190 + rnd.Next(40), 26f, sy, 22f, Assets.Surface("facade", new Color(0.2f, 0.23f, 0.3f), 0.2f, 0f, 2.2f), 0f, solid: false);
			}
		}

		private void Pier()
		{
			PierEnv();
			Color color = new Color(1f, 0.8f, 0.5f);
			Color color2 = new Color(0.45f, 0.85f, 1f);
			for (int i = -1; i <= 1; i += 2)
			{
				B(i * 46, 0f, 0f, 26f, 5f, 84f, concrete);
				R(i * 46, 0f, -51f, 12f, 5f, 18f, 0f, metal);
				R(i * 46, 0f, 51f, 12f, 5f, 18f, 180f, metal);
				R(i * 25, 0f, 24f, 10f, 5f, 16f, (i > 0) ? 90 : (-90), metal);
				R(i * 25, 0f, -24f, 10f, 5f, 16f, (i > 0) ? 90 : (-90), metal);
				B((float)i * 33.4f, 5f, 11f, 0.6f, 1f, 12f, steel);
				B((float)i * 33.4f, 5f, -11f, 0.6f, 1f, 12f, steel);
				Can(i * 52, 5f, 14f, 0f);
				Can(i * 52, 8.2f, 14f, 0f);
				Can(i * 52, 5f, -16f, 0f);
				Can(i * 42, 5f, 32f, 90f);
				Can(i * 42, 5f, -32f, 90f);
				for (int j = 0; j < 3; j++)
				{
					Can(i * 9, 0f, 34f + (float)j * 3.2f, 90f);
					Can(i * 9, 0f, -34f - (float)j * 3.2f, 90f);
				}
				Can(i * 9, 3.2f, 37.2f, 90f);
				Can(i * 9, 3.2f, -37.2f, 90f);
				Lamp((float)i * 34.5f, 41f, color, 14f);
				Lamp((float)i * 34.5f, -41f, color2, 14f);
				Lamp(i * 16, 12f, color2, 9f, 600f);
				Lamp(i * 16, -12f, color, 9f, 600f);
				Lamp(i * 58, 0f, (i > 0) ? color : color2, 14f);
				Barrels(i * 14, 2f, 3);
				Barrels(i * 20, 60f, 4);
				Barrels(i * 20, -60f, 4);
				Barrels(i * 64, 30f, 3);
				Barrels(i * 64, -30f, 3);
				Barrels(i * 55, 2f, 3, 5f);
				Barrels(i * 28, 8f, 3);
				for (int k = 0; k < 4; k++)
				{
					Crate((float)(i * 24) + (float)k * 1.9f, 46 * i + k % 2);
				}
				for (int l = -1; l <= 1; l += 2)
				{
					B(i * 68, 0f, l * 9, 1.6f, 26f, 1.6f, steel);
					B(i * 68, 24f, l * 9, 2f, 2f, 2f, dark);
				}
				B(i * 68, 26f, 0f, 2f, 2.4f, 24f, steel);
				B(i * 52, 28f, 0f, 46f, 2.2f, 2.2f, steel, 0f, solid: false);
				B(i * 46, 16f, 0f, 0.2f, 12f, 0.2f, dark, 0f, solid: false);
			}
			B(0f, 4f, 0f, 66f, 1f, 11f, metal);
			for (int m = -1; m <= 1; m += 2)
			{
				B(0f, 5f, (float)m * 5.2f, 62f, 0.9f, 0.5f, steel);
				B(m * 11, 0f, 4.2f, 1.2f, 4f, 1.2f, concrete);
				B(m * 11, 0f, -4.2f, 1.2f, 4f, 1.2f, concrete);
			}
			R(0f, 0f, 66f, 26f, 4f, 12f, 0f, concrete);
			R(0f, 0f, -66f, 26f, 4f, 12f, 180f, concrete);
			P(PickupKind.Health, 0f, 0f);
			P(PickupKind.Health, 68f, 62f);
			P(PickupKind.Health, -68f, -62f);
			P(PickupKind.Turbo, 0f, 22f);
			P(PickupKind.Turbo, 0f, -22f);
			P(PickupKind.Mines, 68f, -55f);
			P(PickupKind.Mines, -68f, 55f);
			P(PickupKind.Weapon, 40f, 0f, WeaponId.Cannon);
			P(PickupKind.Weapon, -40f, 0f, WeaponId.MissileRack);
			P(PickupKind.Weapon, 0f, 52f, WeaponId.Rotary);
			P(PickupKind.Weapon, 0f, -52f, WeaponId.Mortar);
			P(PickupKind.Weapon, 24f, 14f);
			P(PickupKind.Weapon, -24f, -14f, WeaponId.RocketPods);
			P(PickupKind.Weapon, 46f, 24f, WeaponId.RocketPods);
			P(PickupKind.Weapon, -46f, -24f, WeaponId.Mortar);
			stage = new Vector3(0f, 0f, -54f);
		}

		private void Block(float x, float z, float w, float d, float h, Color tint)
		{
			B(x, 0f, z, w + 5f, 0.14f, d + 5f, concrete, 0f, solid: false);
			B(x, 0f, z, w, h, d, Assets.Surface("facade", tint, 0.25f, 0f, 1.3f));
			B(x, 0f, z, w + 0.5f, 3.6f, d + 0.5f, dark);
			B(x, h, z, w + 1f, 0.8f, d + 1f, concrete, 0f, solid: false);
			B(x + w * 0.2f, h, z - d * 0.1f, w * 0.3f, 3f, d * 0.3f, metal, 0f, solid: false);
			B(x, 3.6f, z, w + 1.6f, 0.35f, d + 1.6f, Assets.Surface("", new Color(0.9f, 0.35f, 0.2f)), 0f, solid: false);
		}

		private void DowntownEnv()
		{
			if (half == 0f)
			{
				half = 78f;
			}
			DustColor = new Color(0.6f, 0.58f, 0.58f);
			Sky(new Color(0.22f, 0.25f, 0.5f), new Color(1f, 0.55f, 0.42f), new Color(0.28f, 0.2f, 0.26f), new Vector3(31f, 38f, 0f), new Color(1f, 0.74f, 0.56f), 2.3f, 0.005f, new Color(0.6f, 0.54f, 0.62f), 0.2f);
			B(0f, -2f, 0f, 420f, 2f, 420f, asphalt);
			Walls(4f, concrete, hazard);
			for (int i = 0; i < 30; i++)
			{
				float f = (float)i / 30f * 6.283f;
				float num = 112 + rnd.Next(40);
				float num2 = 0.45f + (float)rnd.NextDouble() * 0.3f;
				B(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num, 22f, 18 + rnd.Next(48), 22f, Assets.Surface("facade", new Color(num2, num2 * 0.9f, num2), 0.2f, 0f, 1.3f), 0f, solid: false);
			}
		}

		private void Downtown()
		{
			DowntownEnv();
			Material m = Assets.Surface("", new Color(0.9f, 0.82f, 0.55f));
			Material m2 = Assets.Surface("", new Color(0.85f, 0.85f, 0.85f));
			for (int i = -9; i <= 9; i++)
			{
				if (Mathf.Abs(i) >= 2)
				{
					B(0f, 0f, i * 8, 0.3f, 0.02f, 4f, m, 0f, solid: false);
					B(i * 8, 0f, 0f, 4f, 0.02f, 0.3f, m, 0f, solid: false);
					B(64f, 0f, i * 8, 0.3f, 0.02f, 4f, m, 0f, solid: false);
					B(-64f, 0f, i * 8, 0.3f, 0.02f, 4f, m, 0f, solid: false);
				}
			}
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -3; k <= 3; k++)
				{
					B((float)k * 1.9f, 0f, j * 18, 1f, 0.02f, 4f, m2, 0f, solid: false);
					B(j * 18, 0f, (float)k * 1.9f, 4f, 0.02f, 1f, m2, 0f, solid: false);
				}
			}
			Block(40f, 40f, 22f, 22f, 28f, new Color(0.75f, 0.55f, 0.48f));
			Block(-40f, 40f, 22f, 22f, 38f, new Color(0.55f, 0.62f, 0.72f));
			Block(-40f, -40f, 22f, 22f, 24f, new Color(0.8f, 0.72f, 0.58f));
			Block(40f, -40f, 22f, 22f, 33f, new Color(0.6f, 0.58f, 0.66f));
			for (int l = -1; l <= 1; l += 2)
			{
				B(l * 40, 0f, 12f, 20f, 5f, 11f, Assets.Surface("concrete", new Color(0.8f, 0.62f, 0.5f)));
				R(l * 40, 0f, -1.5f, 8f, 5f, 16f, 0f, metal);
				B((float)l * 13.5f, 0f, l * 48, 9f, 5f, 26f, Assets.Surface("concrete", new Color(0.62f, 0.68f, 0.72f)));
				R((float)l * 13.5f, 0f, l * 28, 8f, 5f, 14f, (l <= 0) ? 180 : 0, metal);
				R((float)l * 13.5f, 0f, l * 68, 8f, 5f, 14f, (l > 0) ? 180 : 0, metal);
				Lamp(l * 18, 18f, new Color(1f, 0.75f, 0.45f), 9f, 420f);
				Lamp(l * 18, -18f, new Color(1f, 0.75f, 0.45f), 9f, 420f);
				Lamp(l * 57, 30f, new Color(1f, 0.45f, 0.65f), 9f, 420f);
				Lamp(l * 57, -30f, new Color(0.45f, 0.8f, 1f), 9f, 420f);
				Barrels(l * 25, 25f, 3);
				Barrels(l * 25, -25f, 3);
				Barrels(l * 72, 0f, 3);
				Barrels(l * 47, 14f, 3, 5f);
				Barrels(-l * 10, l * 60, 4);
				Junk((l <= 0) ? 4 : 0, l * 71, 0f, 24f, new Vector3(0f, 8f, 0f));
				Junk((l <= 0) ? 1 : 2, l * 22, 0f, -56f, new Vector3(0f, 95f, 0f));
				Junk(3, -l * 24, 0f, l * 60, new Vector3(0f, 40f, 0f));
				for (int n = 0; n < 5; n++)
				{
					Crate((float)(l * 71) + (float)(n % 2) * 1.9f - 1f, -50f + (float)n * 1.8f);
				}
			}
			C(0f, 0f, 0f, 7f, 1.6f, concrete);
			C(0f, 1.6f, 0f, 3f, 5f, metal, 2.2f);
			Junk(5, 0f, 6.7f, 0f, new Vector3(-24f, 30f, 0f));
			C(0f, 0f, 0f, 7.4f, 0.5f, hazard, -1f, solid: false);
			P(PickupKind.Health, 0f, 13f);
			P(PickupKind.Health, 68f, 68f);
			P(PickupKind.Health, -68f, -68f);
			P(PickupKind.Turbo, 26f, 0f);
			P(PickupKind.Turbo, -26f, 0f);
			P(PickupKind.Mines, 68f, -66f);
			P(PickupKind.Mines, -68f, 66f);
			P(PickupKind.Weapon, 36f, 14f, WeaponId.Cannon);
			P(PickupKind.Weapon, -36f, 14f, WeaponId.MissileRack);
			P(PickupKind.Weapon, 13.5f, 48f, WeaponId.Mortar);
			P(PickupKind.Weapon, -13.5f, -48f, WeaponId.Rotary);
			P(PickupKind.Weapon, 0f, -30f, WeaponId.RocketPods);
			P(PickupKind.Weapon, 0f, 32f);
			P(PickupKind.Weapon, 64f, -22f, WeaponId.RocketPods);
			P(PickupKind.Weapon, -64f, -22f);
			stage = new Vector3(0f, 0f, -22f);
		}

		public static Arena Generate(int biome, int seed)
		{
			Arena arena = new GameObject("Arena " + Names[biome] + " #" + seed).AddComponent<Arena>();
			arena.id = biome;
			arena.rnd = new System.Random(seed);
			arena.half = 60 + arena.rnd.Next(3) * 3;
			arena.Mats();
			switch (biome)
			{
			case 0:
				arena.SalvageEnv();
				break;
			case 1:
				arena.PierEnv();
				break;
			default:
				arena.DowntownEnv();
				break;
			}
			arena.Deal();
			return arena.Done();
		}

		private void Deal()
		{
			float num = (half - 11f) / 2f;
			bool[,] array = new bool[5, 5];
			int num2 = rnd.Next(4);
			int num3 = rnd.Next(2) * 4;
			int num4 = 1 + rnd.Next(3);
			array[num4, num3] = true;
			playerStart = new Vector3((float)(num4 - 2) * num, 0f, (float)(num3 - 2) * num);
			Module(Centre(), 0f, 0f, rnd.Next(4) * 90);
			array[2, 2] = true;
			int num5 = -1;
			for (int i = 0; i < 5; i++)
			{
				for (int j = 0; j < 5; j++)
				{
					if (!array[i, j])
					{
						int num6;
						do
						{
							num6 = Pick();
						}
						while (num6 == num5);
						num5 = num6;
						int num7 = rnd.Next(4) * 90;
						array[i, j] = true;
						Module(num6, (float)(i - 2) * num, (float)(j - 2) * num, num7);
						int num8 = num2 switch
						{
							1 => i, 
							0 => 4 - i, 
							_ => 4 - i, 
						};
						int num9 = ((num2 == 0) ? j : (4 - j));
						if (num2 != 3 && !array[num8, num9])
						{
							array[num8, num9] = true;
							Module(num6, (float)(num8 - 2) * num, (float)(num9 - 2) * num, num2 switch
							{
								0 => (num7 % 180 == 90) ? (num7 + 180) : num7, 
								2 => num7 + 180, 
								_ => (num7 % 180 == 0) ? (num7 + 180) : num7, 
							});
						}
					}
				}
			}
			for (int k = 0; k < 4; k++)
			{
				if (rnd.Next(2) == 0)
				{
					Vector3 vector = Quaternion.Euler(0f, k * 90, 0f) * new Vector3((rnd.Next(3) - 1) * 16, 0f, half - 5f);
					R(vector.x, 0f, vector.z, 20f, 4f, 10f, k * 90, (id == 0) ? ground : concrete);
				}
			}
			if (id > 0)
			{
				for (int l = 0; l < 6; l++)
				{
					float f = (float)l / 6f * 6.283f + 0.4f;
					Lamp(Mathf.Cos(f) * num * 1.5f, Mathf.Sin(f) * num * 1.5f, (l % 2 == 0) ? new Color(1f, 0.78f, 0.48f) : ((id == 1) ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 0.5f, 0.65f)), 11f, 800f);
				}
			}
			List<Vector3> list = new List<Vector3>();
			for (int m = 0; m < 60; m++)
			{
				if (list.Count >= 5)
				{
					break;
				}
				Vector3 vector2 = new Vector3((float)(rnd.NextDouble() * 2.0 - 1.0) * (half - 8f), 0f, (float)(rnd.NextDouble() * 2.0 - 1.0) * (half - 8f));
				bool flag = (vector2 - playerStart).magnitude > 18f;
				foreach (Vector3 item in list)
				{
					if ((item - vector2).magnitude < 34f)
					{
						flag = false;
					}
				}
				if (flag)
				{
					list.Add(vector2);
				}
			}
			for (int n = 0; n < list.Count; n++)
			{
				P(n switch
				{
					2 => PickupKind.Mines, 
					1 => PickupKind.Turbo, 
					0 => PickupKind.Health, 
					_ => PickupKind.Weapon, 
				}, list[n].x, list[n].z, (WeaponId)rnd.Next(6));
			}
		}

		private int Centre()
		{
			return (new int[3][]
			{
				new int[4] { 3, 3, 8, 1 },
				new int[4] { 3, 9, 1, 8 },
				new int[4] { 10, 3, 7, 10 }
			})[id][rnd.Next(4)];
		}

		private int Pick()
		{
			return (new int[3][]
			{
				new int[10] { 0, 0, 1, 1, 2, 3, 4, 4, 5, 6 },
				new int[10] { 0, 0, 1, 2, 2, 3, 5, 6, 9, 1 },
				new int[10] { 0, 0, 10, 10, 7, 7, 5, 3, 4, 6 }
			})[id][rnd.Next(10)];
		}

		private void Module(int m, float x, float z, float yaw)
		{
			Quaternion q = Quaternion.Euler(0f, yaw, 0f);
			switch (m)
			{
			case 0:
			{
				Br(rnd.Next(7) - 3, rnd.Next(7) - 3, 3 + rnd.Next(2));
				for (int i = 0; i < 3; i++)
				{
					Cr(-5 + i * 2, 5f);
				}
				break;
			}
			case 1:
				Cn(-1.6f, 0f, 3f, 0f);
				Cn(1.6f, 0f, 3f, 0f);
				Ramp(0f, 0f, -7.5f, 6.4f, 3.2f, 9f, 0f);
				Br(5f, 6f, 2);
				break;
			case 2:
				Cn(-4f, 0f, 0f, 0f);
				Cn(-4f, 3.2f, 0f, 0f);
				Cn(3.6f, 0f, -4.4f, 90f);
				if (rnd.Next(2) == 0)
				{
					Cn(3.6f, 3.2f, -4.4f, 90f);
				}
				Br(2f, 3f, 2);
				break;
			case 3:
				Box(0f, 0f, 0f, 10f, 3f, 10f, concrete);
				Ramp(0f, 0f, -8.5f, 8f, 3f, 7f, 0f);
				Ramp(0f, 0f, 8.5f, 8f, 3f, 7f, 180f);
				Br(3.6f, 3.6f, 2, 3f);
				break;
			case 4:
				Jk(0f, 0f, 0f, new Vector3(0f, 30f, 0f));
				Jk(0.6f, 2.1f, 0.5f, new Vector3(5f, 110f, 4f));
				Jk(5.5f, 0f, -2f, new Vector3(0f, -50f, 0f));
				Br(-5f, 2f, 3);
				break;
			case 5:
				Ramp(0f, 0f, -5f, 8f, 2.6f, 9f, 0f);
				Ramp(0f, 0f, 8.5f, 8f, 2.6f, 7f, 180f);
				Br(0f, 2.4f, 3);
				break;
			case 6:
				Box(-5f, 0f, 0f, 1.2f, 2.6f, 12f, concrete);
				Box(5f, 0f, 2f, 1.2f, 2.6f, 10f, concrete);
				Cr(0f, 5f);
				Cr(2f, 5f);
				Cr(-2f, 5f);
				Br(0f, -4f, 2);
				break;
			case 7:
				Box(0f, 0f, 2f, 12f, 4f, 10f, Assets.Surface("concrete", new Color(0.8f, 0.62f, 0.5f)));
				Ramp(0f, 0f, -8f, 8f, 4f, 10f, 0f);
				Br(-4.5f, 5f, 2, 4f);
				break;
			case 8:
				Box(0f, 0f, 0f, 3f, 24f, 3f, steel);
				Box(0f, 22f, 7f, 2f, 2f, 28f, steel);
				Box(0f, 13f, 19f, 0.2f, 9f, 0.2f, dark);
				Jk(0f, 10.6f, 19f, new Vector3(0f, 25f, 6f));
				Br(5f, 4f, 3);
				Br(-5f, -4f, 3);
				break;
			case 9:
				Box(-7f, 0f, 5f, 1.4f, 18f, 1.4f, steel);
				Box(7f, 0f, 5f, 1.4f, 18f, 1.4f, steel);
				Box(-7f, 0f, -5f, 1.4f, 18f, 1.4f, steel);
				Box(7f, 0f, -5f, 1.4f, 18f, 1.4f, steel);
				Box(0f, 18f, 5f, 18f, 1.6f, 1.6f, steel);
				Box(0f, 18f, -5f, 18f, 1.6f, 1.6f, steel);
				Cn(0f, 0f, 0f, 0f);
				break;
			default:
				Block(x, z, 13f, 13f, 16 + rnd.Next(5) * 5, new Color(0.55f + (float)rnd.Next(4) * 0.08f, 0.55f + (float)rnd.Next(3) * 0.06f, 0.6f));
				break;
			}
			void Box(float lx, float y, float lz, float w, float h, float l, Material mat)
			{
				Vector3 vector = W(lx, lz);
				B(vector.x, y, vector.z, w, h, l, mat, yaw);
			}
			void Br(float lx, float lz, int n, float y = 0f)
			{
				Vector3 vector = W(lx, lz);
				Barrels(vector.x, vector.z, n, y);
			}
			void Cn(float lx, float y, float lz, float ry)
			{
				Vector3 vector = W(lx, lz);
				Can(vector.x, y, vector.z, yaw + ry);
			}
			void Cr(float lx, float lz)
			{
				Vector3 vector = W(lx, lz);
				Crate(vector.x, vector.z);
			}
			void Jk(float lx, float y, float lz, Vector3 e)
			{
				Vector3 vector = W(lx, lz);
				Junk(rnd.Next(6), vector.x, y, vector.z, e + Vector3.up * yaw);
			}
			void Ramp(float lx, float y, float lz, float w, float h, float l, float ry)
			{
				Vector3 vector = W(lx, lz);
				R(vector.x, y, vector.z, w, h, l, yaw + ry, metal);
			}
			Vector3 W(float lx, float lz)
			{
				return new Vector3(x, 0f, z) + q * new Vector3(lx, 0f, lz);
			}
		}
	}
}
