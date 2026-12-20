using UnityEngine;
using UnityEngine.Rendering;

namespace CrashCrew
{
	public class FX : MonoBehaviour
	{
		private static FX I;

		private ParticleSystem fire;

		private ParticleSystem smoke;

		private ParticleSystem spark;

		private ParticleSystem ring;

		private ParticleSystem dust;

		private ParticleSystem flash;

		private ParticleSystem tracer;

		private ParticleSystem chunk;

		private Light[] lights;

		private float[] lightTtl;

		private int nextLight;

		public static void Create()
		{
			if (I == null)
			{
				I = new GameObject("FX").AddComponent<FX>();
			}
		}

		private void Awake()
		{
			I = this;
			fire = Make("Fire", Assets.Fx("fx_smoke", add: true, 1.5f), 1500, 0.35f, 1.35f, 0f, new Color(1f, 0.72f, 0.3f), new Color(1f, 0.26f, 0.05f), new Color(0.3f, 0.04f, 0.01f));
			smoke = Make("Smoke", Assets.Fx("fx_smoke", add: false), 1500, 0.5f, 1.9f, -0.12f, Color.white, Color.white, Color.white);
			dust = Make("Dust", Assets.Fx("fx_smoke", add: false), 800, 0.5f, 2f, 0f, Color.white, Color.white, Color.white);
			flash = Make("Flash", Assets.Fx("fx_flash", add: true, 4f), 300, 1f, 0.6f, 0f, Color.white, Color.white, Color.white);
			ring = Make("Ring", Assets.Fx("fx_ring", add: true), 100, 0.15f, 1f, 0f, Color.white, Color.white, Color.white, ParticleSystemRenderMode.HorizontalBillboard);
			spark = Make("Spark", Assets.Fx("fx_spark", add: true, 4f), 2500, 1f, 0.3f, 1.1f, new Color(1f, 0.9f, 0.6f), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.25f, 0.05f), ParticleSystemRenderMode.Stretch);
			ParticleSystemRenderer component = spark.GetComponent<ParticleSystemRenderer>();
			component.lengthScale = 1f;
			component.velocityScale = 0.045f;
			tracer = Make("Tracer", Assets.Fx("fx_spark", add: true, 5f), 800, 1f, 1f, 0f, Color.white, Color.white, Color.white, ParticleSystemRenderMode.Stretch);
			ParticleSystemRenderer component2 = tracer.GetComponent<ParticleSystemRenderer>();
			component2.lengthScale = 1f;
			component2.velocityScale = 0.022f;
			chunk = Make("Chunk", Assets.Surface("", new Color(0.09f, 0.085f, 0.08f)), 600, 1f, 0.9f, 1.5f, Color.white, Color.white, Color.white, ParticleSystemRenderMode.Mesh);
			ParticleSystemRenderer component3 = chunk.GetComponent<ParticleSystemRenderer>();
			component3.mesh = Geo.Box(Vector3.one);
			component3.shadowCastingMode = ShadowCastingMode.On;
			ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = chunk.rotationOverLifetime;
			rotationOverLifetime.enabled = true;
			rotationOverLifetime.separateAxes = true;
			rotationOverLifetime.x = 6f;
			rotationOverLifetime.y = 4f;
			rotationOverLifetime.z = 5f;
			lights = new Light[6];
			lightTtl = new float[6];
			for (int i = 0; i < 6; i++)
			{
				Light light = new GameObject("FxLight").AddComponent<Light>();
				light.transform.SetParent(base.transform);
				light.type = LightType.Point;
				light.range = 24f;
				light.shadows = LightShadows.None;
				light.enabled = false;
				lights[i] = light;
			}
		}

		private ParticleSystem Make(string n, Material m, int max, float s0, float s1, float grav, Color a, Color b, Color c, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
		{
			GameObject gameObject = new GameObject(n);
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			ParticleSystem.MainModule main = particleSystem.main;
			main.maxParticles = max;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.gravityModifier = grav;
			main.startSpeed = 0f;
			main.startRotation3D = mode == ParticleSystemRenderMode.Mesh;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, s0, 0f, (s1 - s0) * 2.2f), new Keyframe(1f, s1, 0f, 0f)));
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = mode != ParticleSystemRenderMode.Mesh;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[3]
			{
				new GradientColorKey(a, 0f),
				new GradientColorKey(b, 0.4f),
				new GradientColorKey(c, 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0.85f, 0.35f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = gradient;
			ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = m;
			component.renderMode = mode;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.maxParticleSize = 3f;
			return particleSystem;
		}

		private static void Emit(ParticleSystem ps, Vector3 p, Vector3 v, float size, float life, Color c, bool spin = true)
		{
			ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
			{
				position = p,
				velocity = v,
				startSize = size,
				startLifetime = life,
				startColor = c
			};
			if (spin)
			{
				emitParams.rotation = Random.value * 360f;
			}
			ps.Emit(emitParams, 1);
		}

		private static void Flash(Vector3 p, Color c, float power, float range, float ttl)
		{
			int num = (I.nextLight = (I.nextLight + 1) % I.lights.Length);
			Light obj = I.lights[num];
			obj.transform.position = p + Vector3.up;
			obj.color = c;
			obj.intensity = power;
			obj.range = range;
			obj.enabled = true;
			I.lightTtl[num] = ttl;
		}

		private void Update()
		{
			for (int i = 0; i < lights.Length; i++)
			{
				if (lights[i].enabled)
				{
					lightTtl[i] -= Time.deltaTime;
					lights[i].intensity *= Mathf.Exp((0f - Time.deltaTime) * 9f);
					if (lightTtl[i] <= 0f)
					{
						lights[i].enabled = false;
					}
				}
			}
		}

		public static void Explosion(Vector3 p, float r, string sfx = "explosion", float vol = 1f)
		{
			if (I == null)
			{
				return;
			}
			float num = Mathf.Clamp(r / 6f, 0.3f, 2.4f);
			Emit(I.flash, p, Vector3.zero, r * 1.7f, 0.08f, new Color(1f, 0.8f, 0.5f));
			for (int i = 0; (float)i < 7f * num + 3f; i++)
			{
				Vector3 insideUnitSphere = Random.insideUnitSphere;
				insideUnitSphere.y = Mathf.Abs(insideUnitSphere.y);
				Emit(I.fire, p + insideUnitSphere * r * 0.25f, insideUnitSphere * r * 1.7f, r * Random.Range(0.35f, 0.7f), Random.Range(0.28f, 0.55f), Color.white);
			}
			for (int j = 0; (float)j < 7f * num + 2f; j++)
			{
				Vector3 insideUnitSphere2 = Random.insideUnitSphere;
				insideUnitSphere2.y = Mathf.Abs(insideUnitSphere2.y) + 0.4f;
				float num2 = Random.Range(0.1f, 0.24f);
				Emit(I.smoke, p + insideUnitSphere2 * r * 0.3f, insideUnitSphere2 * r * 0.7f, r * Random.Range(0.55f, 0.9f), Random.Range(1.1f, 2.3f), new Color(num2, num2 * 0.95f, num2 * 0.9f, 0.6f));
			}
			for (int k = 0; (float)k < 16f * num + 4f; k++)
			{
				Vector3 onUnitSphere = Random.onUnitSphere;
				onUnitSphere.y = Mathf.Abs(onUnitSphere.y);
				Emit(I.spark, p, onUnitSphere * Random.Range(9, 30), Random.Range(0.12f, 0.3f), Random.Range(0.3f, 0.9f), Color.white, spin: false);
			}
			if (r > 3.5f)
			{
				Emit(I.ring, p + Vector3.up * 0.3f, Vector3.zero, r * 2.3f, 0.34f, new Color(1f, 0.7f, 0.4f, 0.35f));
				for (int l = 0; (float)l < 7f * num; l++)
				{
					Vector3 onUnitSphere2 = Random.onUnitSphere;
					onUnitSphere2.y = Mathf.Abs(onUnitSphere2.y) + 0.6f;
					Chunk(p, onUnitSphere2 * Random.Range(5, 15));
				}
			}
			Flash(p, new Color(1f, 0.6f, 0.25f), 45f * num, 14f + r * 2.5f, 0.5f);
			if (sfx != null)
			{
				AudioMan.Play(sfx, p, vol, Random.Range(0.88f, 1.12f), 140f);
			}
			ChaseCamera.Shake(p, num * 0.9f);
		}

		private static void Chunk(Vector3 p, Vector3 v)
		{
			ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
			{
				position = p,
				velocity = v,
				startSize3D = new Vector3(Random.Range(0.1f, 0.5f), Random.Range(0.05f, 0.2f), Random.Range(0.1f, 0.5f)),
				startLifetime = Random.Range(0.9f, 1.8f),
				rotation3D = Random.insideUnitSphere * 180f,
				startColor = Color.white
			};
			I.chunk.Emit(emitParams, 1);
		}

		public static void Muzzle(Vector3 p, Vector3 dir, float size)
		{
			if (I == null)
			{
				return;
			}
			Emit(I.flash, p + dir * size * 0.25f, Vector3.zero, size * Random.Range(0.8f, 1.2f), 0.06f, new Color(1f, 0.8f, 0.45f));
			if (size > 1.5f)
			{
				for (int i = 0; i < 5; i++)
				{
					Emit(I.smoke, p, dir * Random.Range(2, 8) + Random.insideUnitSphere, size * 0.5f, Random.Range(0.4f, 0.9f), new Color(0.6f, 0.58f, 0.55f, 0.4f));
				}
				Flash(p, new Color(1f, 0.7f, 0.35f), 25f * size, 12f, 0.15f);
			}
		}

		public static void Tracer(Vector3 a, Vector3 b, Color c, float size = 0.28f)
		{
			if (!(I == null))
			{
				float num = Vector3.Distance(a, b);
				if (!(num < 1f))
				{
					Emit(I.tracer, a, (b - a) / num * 260f, size, num / 260f, c, spin: false);
				}
			}
		}

		public static void Bolt(Vector3 a, Vector3 b)
		{
			if (I == null)
			{
				return;
			}
			Vector3 vector = a;
			int num = 7;
			for (int i = 1; i <= num; i++)
			{
				Vector3 vector2 = Vector3.Lerp(a, b, (float)i / (float)num) + ((i < num) ? (Random.insideUnitSphere * 1.1f) : Vector3.zero);
				Vector3.Distance(vector, vector2);
				for (int j = 0; j < 4; j++)
				{
					Emit(I.spark, Vector3.Lerp(vector, vector2, (float)j / 4f), (vector2 - vector) * 2f, 0.45f, 0.2f, new Color(0.4f, 0.75f, 1f), spin: false);
				}
				vector = vector2;
			}
			Emit(I.flash, b, Vector3.zero, 3f, 0.1f, new Color(0.5f, 0.8f, 1f));
		}

		public static void Sparks(Vector3 p, Vector3 n, int count, float speed = 9f)
		{
			if (!(I == null))
			{
				for (int i = 0; i < count; i++)
				{
					Emit(I.spark, p, (n + Random.insideUnitSphere) * Random.Range(0.4f, 1f) * speed, Random.Range(0.08f, 0.18f), Random.Range(0.15f, 0.45f), Color.white, spin: false);
				}
			}
		}

		public static void Dust(Vector3 p, int count, float size)
		{
			if (!(I == null))
			{
				Color dustColor = Arena.DustColor;
				for (int i = 0; i < count; i++)
				{
					Vector3 insideUnitSphere = Random.insideUnitSphere;
					insideUnitSphere.y = Mathf.Abs(insideUnitSphere.y) * 0.4f;
					dustColor.a = 0.4f;
					Emit(I.dust, p + insideUnitSphere, insideUnitSphere * 5f, size * Random.Range(0.7f, 1.3f), Random.Range(0.5f, 1.1f), dustColor);
				}
			}
		}

		public static void TireSmoke(Vector3 p)
		{
			if (!(I == null))
			{
				Color c = Color.Lerp(Arena.DustColor, Color.white, 0.3f);
				c.a = 0.3f;
				Emit(I.dust, p + Random.insideUnitSphere * 0.2f, Vector3.up * 0.9f + Random.insideUnitSphere * 0.8f, Random.Range(0.9f, 1.6f), Random.Range(0.5f, 1.1f), c);
			}
		}

		public static void Smoke(Vector3 p, float size, float grey, float alpha, Vector3 v, float life = 1.1f)
		{
			if (I != null)
			{
				Emit(I.smoke, p, v + Random.insideUnitSphere * 0.5f, size, life * Random.Range(0.8f, 1.2f), new Color(grey, grey, grey, alpha));
			}
		}

		public static void Flame(Vector3 p, float size, Vector3 v, float life = 0.45f, bool blue = false)
		{
			if (I != null)
			{
				Emit(blue ? I.flash : I.fire, p, v + Random.insideUnitSphere * 0.6f, size, life * Random.Range(0.7f, 1.2f), blue ? new Color(0.35f, 0.65f, 1f) : Color.white);
			}
		}

		public static void Ring(Vector3 p, float size, Color c, float life = 0.5f)
		{
			if (I != null)
			{
				Emit(I.ring, p + Vector3.up * 0.25f, Vector3.zero, size, life, c);
			}
		}

		public static void Glow(Vector3 p, Color c, int n)
		{
			if (I != null)
			{
				for (int i = 0; i < n; i++)
				{
					Emit(I.spark, p + Random.insideUnitSphere * 1.4f, Vector3.up * Random.Range(3, 8), 0.25f, Random.Range(0.4f, 0.9f), c, spin: false);
				}
			}
		}

		public static void Clear()
		{
			if (I != null)
			{
				ParticleSystem[] componentsInChildren = I.GetComponentsInChildren<ParticleSystem>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Clear();
				}
			}
		}
	}
}
