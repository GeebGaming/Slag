using System.Collections.Generic;
using UnityEngine;

namespace CrashCrew
{
	public static class Assets
	{
		private static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();

		private static readonly Dictionary<string, Material> surf = new Dictionary<string, Material>();

		private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

		public static Font Display => Get<Font>("Fonts/Anton");

		public static Font Body => Get<Font>("Fonts/BigShoulders");

		public static Material Lit
		{
			get
			{
				Material material = Get<Material>("Materials/Lit");
				if (!(material != null))
				{
					return new Material(Shader.Find("Universal Render Pipeline/Lit"));
				}
				return material;
			}
		}

		public static Material LitEmissive
		{
			get
			{
				Material material = Get<Material>("Materials/LitEmissive");
				if (material != null)
				{
					return material;
				}
				material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
				material.EnableKeyword("_EMISSION");
				return material;
			}
		}

		private static T Get<T>(string path) where T : Object
		{
			string key = typeof(T).Name + path;
			if (cache.TryGetValue(key, out var value) && value != null)
			{
				return (T)value;
			}
			T val = Resources.Load<T>(path);
			cache[key] = val;
			return val;
		}

		public static Texture2D Tex(string n)
		{
			return Get<Texture2D>("Tex/" + n);
		}

		public static AudioClip Sfx(string n)
		{
			return Get<AudioClip>("Sfx/" + n);
		}

		public static Material Surface(string tex, Color tint, float smooth = 0.15f, float metal = 0f, float emission = 0f)
		{
			string key = tex + tint.ToString() + smooth + metal + emission;
			if (surf.TryGetValue(key, out var value) && value != null)
			{
				return value;
			}
			value = new Material((emission > 0f) ? LitEmissive : Lit)
			{
				name = tex
			};
			if (!string.IsNullOrEmpty(tex))
			{
				value.SetTexture("_BaseMap", Tex(tex));
			}
			value.SetColor("_BaseColor", tint);
			value.SetFloat("_Smoothness", smooth);
			value.SetFloat("_Metallic", metal);
			if (emission > 0f)
			{
				Texture2D texture2D = (string.IsNullOrEmpty(tex) ? null : Tex(tex + "_em"));
				value.SetTexture("_EmissionMap", texture2D);
				value.SetColor("_EmissionColor", ((texture2D != null) ? Color.white : tint) * emission);
				if (texture2D == null)
				{
					value.SetColor("_BaseColor", tint * 0.35f);
				}
			}
			value.enableInstancing = true;
			surf[key] = value;
			return value;
		}

		public static Material Fx(string tex, bool add, float gain = 2f)
		{
			string text = "fx" + tex + add + gain;
			if (surf.TryGetValue(text, out var value) && value != null)
			{
				return value;
			}
			value = new Material(Get<Shader>(add ? "Shaders/FxAdd" : "Shaders/FxAlpha"))
			{
				name = text,
				mainTexture = Tex(tex)
			};
			if (add)
			{
				value.SetFloat("_Gain", gain);
			}
			surf[text] = value;
			return value;
		}

		public static Material Beam(Color c)
		{
			string key = "beam" + c;
			if (surf.TryGetValue(key, out var value) && value != null)
			{
				return value;
			}
			value = new Material(Get<Shader>("Shaders/Beam"));
			value.SetColor("_Color", c);
			surf[key] = value;
			return value;
		}

		public static Sprite Spr(string path, float border = 0f)
		{
			if (sprites.TryGetValue(path, out var value) && value != null)
			{
				return value;
			}
			Texture2D texture2D = Get<Texture2D>(path);
			if (texture2D == null)
			{
				return null;
			}
			value = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, Vector4.one * border);
			sprites[path] = value;
			return value;
		}
	}
}
