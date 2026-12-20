using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrashCrew
{
	public static class PackModel
	{
		private class Part
		{
			public string name;

			public Vector3 pivot;

			public Mesh mesh;
		}

		private static Dictionary<string, List<Part>> groups;

		private static string[] colors;

		private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

		private static string Str(BinaryReader r)
		{
			return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
		}

		private static void Load()
		{
			if (groups != null && groups["Viper"][0].mesh != null)
			{
				return;
			}
			groups = new Dictionary<string, List<Part>>();
			mats.Clear();
			using BinaryReader binaryReader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("CrashCrewPack").bytes));
			binaryReader.ReadInt32();
			colors = new string[binaryReader.ReadInt32()];
			for (int i = 0; i < colors.Length; i++)
			{
				colors[i] = Str(binaryReader);
			}
			int num = binaryReader.ReadInt32();
			for (int j = 0; j < num; j++)
			{
				string text = Str(binaryReader);
				string text2 = Str(binaryReader);
				Part part = new Part
				{
					name = text2,
					pivot = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle())
				};
				int num2 = binaryReader.ReadInt32();
				int num3 = binaryReader.ReadInt32();
				Vector3[] array = new Vector3[num2];
				Vector3[] array2 = new Vector3[num2];
				Vector2[] array3 = new Vector2[num2];
				int[] array4 = new int[num3];
				for (int k = 0; k < num2; k++)
				{
					array[k] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
					array2[k] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
					array3[k] = new Vector2(((float)binaryReader.ReadInt32() + 0.5f) / 16f, 0.5f);
				}
				for (int l = 0; l < num3; l++)
				{
					array4[l] = binaryReader.ReadInt32();
				}
				if (num2 > 0)
				{
					Mesh mesh = new Mesh
					{
						name = text + "_" + text2
					};
					if (num2 > 65000)
					{
						mesh.indexFormat = IndexFormat.UInt32;
					}
					mesh.vertices = array;
					mesh.normals = array2;
					mesh.uv = array3;
					mesh.triangles = array4;
					mesh.RecalculateBounds();
					part.mesh = mesh;
				}
				if (!groups.TryGetValue(text, out var value))
				{
					value = (groups[text] = new List<Part>());
				}
				value.Add(part);
			}
		}

		private static string Title(string s)
		{
			return s.Substring(0, 1).ToUpper() + s.Substring(1).ToLower();
		}

		public static Material Mat(string hullHex, Color paint, bool wreck = false)
		{
			Load();
			string text = hullHex + ColorUtility.ToHtmlStringRGB(paint) + wreck;
			if (mats.TryGetValue(text, out var value) && value != null)
			{
				return value;
			}
			Texture2D texture2D = new Texture2D(16, 1, TextureFormat.RGBA32, mipChain: false)
			{
				filterMode = FilterMode.Point,
				wrapMode = TextureWrapMode.Clamp
			};
			Texture2D texture2D2 = new Texture2D(16, 1, TextureFormat.RGBA32, mipChain: false)
			{
				filterMode = FilterMode.Point,
				wrapMode = TextureWrapMode.Clamp
			};
			for (int i = 0; i < 16; i++)
			{
				Color color = Color.black;
				Color color2 = Color.black;
				if (i < colors.Length)
				{
					color = ((colors[i] == hullHex) ? paint : GameTuning.Hex(colors[i]));
					if (colors[i] == "ffda85" || colors[i] == "ff3311")
					{
						color2 = color;
					}
					if (wreck)
					{
						color = Color.Lerp(color * 0.12f, new Color(0.07f, 0.06f, 0.055f), 0.6f);
						color.a = 1f;
						color2 = Color.black;
					}
				}
				texture2D.SetPixel(i, 0, color);
				texture2D2.SetPixel(i, 0, color2);
			}
			texture2D.Apply();
			texture2D2.Apply();
			value = new Material(Assets.LitEmissive)
			{
				name = "Car_" + text
			};
			value.SetTexture("_BaseMap", texture2D);
			value.SetColor("_BaseColor", Color.white);
			value.SetTexture("_EmissionMap", texture2D2);
			value.SetColor("_EmissionColor", Color.white * 2.6f);
			value.SetFloat("_Smoothness", wreck ? 0.15f : 0.62f);
			value.SetFloat("_Metallic", wreck ? 0f : 0.12f);
			mats[text] = value;
			return value;
		}

		private static Transform Make(Part p, Transform parent, Material mat)
		{
			GameObject gameObject = new GameObject(p.name);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = p.pivot;
			if (p.mesh != null)
			{
				gameObject.AddComponent<MeshFilter>().sharedMesh = p.mesh;
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
			}
			return gameObject.transform;
		}

		public static WeaponRig BuildWeapon(WeaponId id, Transform parent, Material mat)
		{
			Load();
			WeaponRig weaponRig = new WeaponRig
			{
				id = id,
				root = new GameObject("Weapon_" + id).transform
			};
			weaponRig.root.SetParent(parent, worldPositionStays: false);
			foreach (Part item in groups[GameTuning.I.weapons[(int)id].packGroup])
			{
				Transform transform = Make(item, weaponRig.root, mat);
				if (item.name.StartsWith("Elevation"))
				{
					weaponRig.elevations.Add(transform);
				}
				if (item.name == "Spinner")
				{
					weaponRig.spinner = transform;
				}
			}
			return weaponRig;
		}

		public static VehicleRig BuildVehicle(VehicleDef def, Transform parent, Material mat)
		{
			Load();
			VehicleRig vehicleRig = new VehicleRig
			{
				root = new GameObject("Model").transform,
				material = mat
			};
			vehicleRig.root.SetParent(parent, worldPositionStays: false);
			vehicleRig.body = new GameObject("Chassis").transform;
			vehicleRig.body.SetParent(vehicleRig.root, worldPositionStays: false);
			foreach (Part item in groups[Title(def.name)])
			{
				bool flag = item.name.StartsWith("Wheel");
				Transform transform = Make(item, flag ? vehicleRig.root : vehicleRig.body, mat);
				if (flag)
				{
					vehicleRig.wheels.Add(transform);
					vehicleRig.pivots.Add(item.pivot);
					vehicleRig.radii.Add(item.mesh.bounds.extents.y);
				}
				else if (item.name == "RoofSocket")
				{
					vehicleRig.socket = transform;
				}
				else if (item.name == "Armor_Ram")
				{
					vehicleRig.ram = transform;
				}
				else if (item.name.StartsWith("Armor_Side"))
				{
					vehicleRig.plates.Add(transform);
				}
				else if (item.name == "Body")
				{
					vehicleRig.bounds = item.mesh.bounds;
				}
			}
			vehicleRig.renderers = vehicleRig.root.GetComponentsInChildren<Renderer>();
			return vehicleRig;
		}
	}
}
