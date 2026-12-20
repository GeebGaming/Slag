using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CrashCrew
{
	public class GameManager : MonoBehaviour
	{
		public enum Phase
		{
			Menu,
			Map,
			Intro,
			Fight,
			Cleared,
			Choice,
			Over
		}

		public static GameManager I;

		public Phase phase;

		public Arena arena;

		public Encounter enc;

		public readonly List<Vehicle> vehicles = new List<Vehicle>();

		public Vehicle player;

		public ChaseCamera cam;

		public RunState run;

		public MapNode[,] map;

		public MapNode node;

		public int car;

		public int paint;

		public int heat;

		public int chromeEarned;

		public bool paused;

		public float matchTime;

		private GameObject stageCar;

		public bool Fighting => phase == Phase.Fight;

		public static int Chrome
		{
			get
			{
				return PlayerPrefs.GetInt("chrome", 0);
			}
			set
			{
				PlayerPrefs.SetInt("chrome", value);
			}
		}

		public static int MaxHeat => PlayerPrefs.GetInt("maxheat", 0);

		public int EnemiesAlive
		{
			get
			{
				int num = 0;
				foreach (Vehicle vehicle in vehicles)
				{
					if ((bool)vehicle && !vehicle.isPlayer && vehicle.Alive)
					{
						num++;
					}
				}
				return num;
			}
		}

		public static bool Unlocked(int i)
		{
			if (GameTuning.I.vehicles[i].unlockCost != 0)
			{
				return PlayerPrefs.GetInt("car" + i, 0) == 1;
			}
			return true;
		}

		public static bool Buy(int i)
		{
			int unlockCost = GameTuning.I.vehicles[i].unlockCost;
			if (Chrome < unlockCost)
			{
				return false;
			}
			Chrome -= unlockCost;
			PlayerPrefs.SetInt("car" + i, 1);
			PlayerPrefs.Save();
			return true;
		}

		private void Awake()
		{
			if (I != null && I != this)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			I = this;
			Application.targetFrameRate = -1;
			Layers.Setup();
			UnityEngine.Random.InitState(Environment.TickCount);
			GameObject gameObject = new GameObject("Main Camera")
			{
				tag = "MainCamera"
			};
			Camera camera = gameObject.AddComponent<Camera>();
			camera.nearClipPlane = 0.2f;
			camera.farClipPlane = 600f;
			gameObject.AddComponent<AudioListener>();
			cam = gameObject.AddComponent<ChaseCamera>();
			UniversalAdditionalCameraData universalAdditionalCameraData = camera.GetUniversalAdditionalCameraData();
			universalAdditionalCameraData.renderPostProcessing = true;
			universalAdditionalCameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			if ((bool)UniversalRenderPipeline.asset)
			{
				UniversalRenderPipeline.asset.shadowDistance = 120f;
			}
			Post();
			FX.Create();
			AudioMan.Create();
			HUD.Create();
			Menu.Create();
			car = PlayerPrefs.GetInt("lastCar", 0);
			if (!Unlocked(car))
			{
				car = 0;
			}
			paint = PlayerPrefs.GetInt("paint" + car, car);
		}

		private void Start()
		{
			ShowMenu();
		}

		private void Post()
		{
			Volume volume = new GameObject("Post").AddComponent<Volume>();
			volume.isGlobal = true;
			volume.priority = 10f;
			VolumeProfile volumeProfile = (volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>());
			Bloom bloom = volumeProfile.Add<Bloom>(overrides: true);
			bloom.intensity.value = 0.75f;
			bloom.threshold.value = 1.05f;
			bloom.scatter.value = 0.62f;
			volumeProfile.Add<Tonemapping>(overrides: true).mode.value = TonemappingMode.ACES;
			ColorAdjustments colorAdjustments = volumeProfile.Add<ColorAdjustments>(overrides: true);
			colorAdjustments.postExposure.value = 0.35f;
			colorAdjustments.contrast.value = 8f;
			colorAdjustments.saturation.value = 4f;
			Vignette vignette = volumeProfile.Add<Vignette>(overrides: true);
			vignette.intensity.value = 0.24f;
			vignette.smoothness.value = 0.5f;
		}

		public void ShowMenu()
		{
			StopAllCoroutines();
			Pause(on: false);
			phase = Phase.Menu;
			run = null;
			Clear();
			if (arena == null || arena.id != 0 || arena.stage == Vector3.zero)
			{
				DropArena();
				SetArena(Arena.Build(0));
			}
			cam.target = null;
			HUD.Show(on: false);
			AudioMan.Music("music_menu");
			ShowCar();
			Menu.I.Main();
		}

		public void ShowCar()
		{
			if ((bool)stageCar)
			{
				UnityEngine.Object.Destroy(stageCar);
			}
			if (phase == Phase.Menu)
			{
				VehicleDef obj = GameTuning.I.vehicles[car];
				stageCar = new GameObject("Showroom");
				stageCar.transform.position = arena.stage;
				Material mat = PackModel.Mat(obj.hullHex, GameTuning.Paints[paint]);
				Transform transform = new GameObject("Spin").transform;
				transform.SetParent(stageCar.transform, worldPositionStays: false);
				transform.localPosition = Vector3.up * 0.5f;
				transform.localRotation = Quaternion.Euler(0f, 205f, 0f);
				PackModel.BuildWeapon(parent: PackModel.BuildVehicle(obj, transform, mat).socket, id: obj.weapon, mat: mat);
				Geo.Obj("Disc", Geo.Cylinder(5f, 0.5f, 48), Assets.Surface("metal", new Color(0.3f, 0.32f, 0.35f), 0.5f, 0.4f), stageCar.transform, Vector3.up * 0.25f, Quaternion.identity);
				Geo.Obj("Rim", Geo.Cylinder(5.12f, 0.3f, 48), Assets.Surface("", new Color(1f, 0.62f, 0.12f), 0f, 0f, 2.2f), stageCar.transform, Vector3.up * 0.2f, Quaternion.identity);
			}
		}

		private void SetArena(Arena a)
		{
			arena = a;
		}

		private void DropArena()
		{
			if ((bool)arena)
			{
				UnityEngine.Object.DestroyImmediate(arena.gameObject);
			}
			arena = null;
		}

		private void Clear()
		{
			foreach (Vehicle vehicle in vehicles)
			{
				if ((bool)vehicle)
				{
					UnityEngine.Object.Destroy(vehicle.gameObject);
				}
			}
			vehicles.Clear();
			player = null;
			if ((bool)enc)
			{
				UnityEngine.Object.Destroy(enc.gameObject);
			}
			enc = null;
			ScrapBit.Vacuum = false;
			ScrapBit[] array = ScrapBit.All.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				UnityEngine.Object.Destroy(array[i].gameObject);
			}
			if ((bool)stageCar)
			{
				UnityEngine.Object.Destroy(stageCar);
			}
			Projectile[] array2 = UnityEngine.Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
			for (int i = 0; i < array2.Length; i++)
			{
				UnityEngine.Object.Destroy(array2[i].gameObject);
			}
			FirePatch[] array3 = UnityEngine.Object.FindObjectsByType<FirePatch>(FindObjectsSortMode.None);
			for (int i = 0; i < array3.Length; i++)
			{
				UnityEngine.Object.Destroy(array3[i].gameObject);
			}
			Mine[] array4 = Mine.All.ToArray();
			for (int i = 0; i < array4.Length; i++)
			{
				UnityEngine.Object.Destroy(array4[i].gameObject);
			}
			FX.Clear();
		}

		public void NewRun(int seed, bool daily)
		{
			run = new RunState
			{
				seed = seed,
				car = car,
				paint = paint,
				heat = heat,
				daily = daily,
				scrap = 25
			};
			run.weapons[(int)GameTuning.I.vehicles[car].weapon] = 1;
			PlayerPrefs.SetInt("lastCar", car);
			map = run.Map();
			OpenMap();
		}

		public void Continue()
		{
			run = RunState.Load();
			if (run == null)
			{
				ShowMenu();
				return;
			}
			map = run.Map();
			OpenMap();
		}

		public void OpenMap()
		{
			phase = Phase.Map;
			Time.timeScale = 1f;
			Time.fixedDeltaTime = 0.02f;
			run.Save();
			HUD.Show(on: false);
			if ((bool)stageCar)
			{
				UnityEngine.Object.Destroy(stageCar);
			}
			AudioMan.Music("music_menu");
			Menu.I.Map();
		}

		public bool CanEnter(MapNode n)
		{
			if (n.row != run.row + 1)
			{
				return false;
			}
			if (run.row >= 0)
			{
				return map[run.row, run.col].next.Contains(n.col);
			}
			return true;
		}

		public void Enter(MapNode n)
		{
			node = n;
			run.row = n.row;
			run.col = n.col;
			run.path.Add(n.col);
			run.rerolls = 0;
			switch (n.type)
			{
			case NodeType.Event:
				phase = Phase.Choice;
				Menu.I.Event(PickEvent());
				break;
			case NodeType.Shop:
				phase = Phase.Choice;
				Menu.I.Shop();
				break;
			case NodeType.Repair:
				phase = Phase.Choice;
				Menu.I.Repair();
				break;
			case NodeType.Crate:
				phase = Phase.Choice;
				run.scrap += 15;
				Menu.I.Reward("SUPPLY CRATE", "Take one. You also pocket 15 scrap.", 0.35f);
				break;
			default:
				BeginFight();
				break;
			}
		}

		private RoadEvent PickEvent()
		{
			System.Random random = run.Rng(31);
			if (run.seen.Count >= RoadEvent.All.Length)
			{
				run.seen.Clear();
			}
			int num;
			do
			{
				num = random.Next(RoadEvent.All.Length);
			}
			while (run.seen.Contains(num));
			run.seen.Add(num);
			return RoadEvent.All[num];
		}

		private void BeginFight()
		{
			StopAllCoroutines();
			Time.timeScale = 1f;
			Clear();
			phase = Phase.Intro;
			matchTime = 0f;
			GameTuning i = GameTuning.I;
			bool num = node.type == NodeType.Boss;
			DropArena();
			System.Random random = run.Rng(5);
			if (num)
			{
				SetArena(Arena.Build(run.act));
				arena.playerStart = new Vector3(0f, 0f, (0f - arena.half) * 0.62f);
			}
			else
			{
				for (int j = 0; j < 4; j++)
				{
					DropArena();
					SetArena(Arena.Generate(run.act, random.Next(1048576)));
					if (arena.nav.Reachable > 330)
					{
						break;
					}
				}
			}
			arena.SpawnPickups();
			Vector3 vector = arena.nav.Nearest(arena.playerStart);
			Mods mods = run.Build();
			float maxHealth = run.MaxHealth;
			player = Vehicle.Spawn(i.vehicles[run.car], GameTuning.Paints[run.paint], vector + Vector3.up * 0.6f, Quaternion.LookRotation(new Vector3(0f - vector.x, 0f, 0f - vector.z) + Vector3.forward * 0.01f), "YOU", player: true, mods, maxHealth, 0);
			player.health = maxHealth * run.hp;
			player.RefreshPlates();
			int weapon = (int)player.def.weapon;
			if (run.weapons[weapon] > 0)
			{
				player.Give(weapon, run.weapons[weapon]);
			}
			for (int k = 0; k < 6; k++)
			{
				if (k != weapon && run.weapons[k] > 0)
				{
					player.Give(k, run.weapons[k]);
				}
			}
			player.gameObject.AddComponent<PlayerDriver>();
			vehicles.Add(player);
			enc = Encounter.Create(this, node.type);
			cam.target = player;
			cam.Snap();
			Menu.I.Hide();
			HUD.Show(on: true);
			HUD.I.Bind(player);
			AudioMan.Music("music_battle");
			StartCoroutine(Intro());
		}

		private IEnumerator Intro()
		{
			HUD.Title(enc.Title, enc.Brief);
			yield return new WaitForSeconds(2.1f);
			HUD.Big("WRECK 'EM", 0.9f);
			AudioMan.UI("go");
			phase = Phase.Fight;
		}

		public void AddScrap(int n)
		{
			if (run != null)
			{
				run.scrap += n;
				HUD.ScrapTick();
			}
		}

		public void OnDeath(Vehicle v, Vehicle by, string src)
		{
			if (v.isPlayer)
			{
				HUD.Feed((by != null) ? by.driver : "YOU", (by != null) ? src : "wrecked yourself", (by != null) ? "YOU" : "", mine: false, me: true);
				StartCoroutine(Wrecked((by != null) ? (by.driver + ", " + src.ToLower()) : "your own explosives"));
				return;
			}
			if ((bool)enc && by != null)
			{
				enc.Killed(v);
				run.kills++;
				if (v.elite || v.boss)
				{
					HUD.Toast(v.driver + " WRECKED", new Color(1f, 0.72f, 0.2f));
				}
			}
			StartCoroutine(Forget(v));
		}

		private IEnumerator Forget(Vehicle v)
		{
			yield return new WaitForSeconds(2f);
			vehicles.Remove(v);
		}

		public void Cleared()
		{
			if (phase == Phase.Fight)
			{
				StartCoroutine(ClearedRoutine());
			}
		}

		private IEnumerator ClearedRoutine()
		{
			phase = Phase.Cleared;
			ScrapBit.Vacuum = true;
			HUD.Big((node.type == NodeType.Boss) ? "BOSS WRECKED" : "CLEARED", 2.2f);
			AudioMan.UI("win");
			Time.timeScale = 0.35f;
			Time.fixedDeltaTime = 0.007f;
			yield return new WaitForSecondsRealtime(0.9f);
			Time.timeScale = 1f;
			Time.fixedDeltaTime = 0.02f;
			yield return new WaitForSeconds(1.9f);
			ScrapBit[] array = ScrapBit.All.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Collect();
			}
			run.hp = Mathf.Max(0.02f, player.health / player.maxHealth);
			run.time += matchTime;
			run.fights++;
			phase = Phase.Choice;
			HUD.Show(on: false);
			if (node.type == NodeType.Boss && run.act == 2)
			{
				Finish(win: true, "");
			}
			else if (node.type == NodeType.Boss)
			{
				run.Heal(0.6f);
				run.scrap += 40;
				Menu.I.Reward(EnemyKind.BossName[run.act] + " IS SCRAP", "Pick a trophy. 60% armor repaired, +40 scrap.", 0.62f);
			}
			else if (node.type == NodeType.Elite)
			{
				Menu.I.Reward("ELITE WRECKED", "Pick one. Elites carry better parts.", 0.3f);
			}
			else
			{
				run.Heal(0.08f);
				Menu.I.Reward("FIGHT WON", "Field repair: +8% armor. Now bolt on one upgrade.", 0f);
			}
		}

		public void Leave()
		{
			if (node.type == NodeType.Boss)
			{
				run.act++;
				run.row = -1;
				run.col = 2;
				run.path.Clear();
				map = run.Map();
			}
			OpenMap();
		}

		private IEnumerator Wrecked(string by)
		{
			if (phase == Phase.Fight)
			{
				phase = Phase.Over;
				HUD.Big("WRECKED", 2.4f);
				AudioMan.UI("lose");
				Time.timeScale = 0.28f;
				Time.fixedDeltaTime = 0.0056f;
				yield return new WaitForSecondsRealtime(1.5f);
				Time.timeScale = 1f;
				Time.fixedDeltaTime = 0.02f;
				yield return new WaitForSeconds(1.4f);
				run.time += matchTime;
				Finish(win: false, by);
			}
		}

		private void Finish(bool win, string by)
		{
			phase = Phase.Over;
			int num = run.act * 7 + Mathf.Max(0, run.row);
			chromeEarned = Mathf.RoundToInt((float)(num * 6 + run.act * 40 + run.kills + (win ? 200 : 0)) * (1f + 0.2f * (float)run.heat));
			Chrome += chromeEarned;
			if (win && run.heat >= MaxHeat)
			{
				PlayerPrefs.SetInt("maxheat", Mathf.Min(5, run.heat + 1));
			}
			if (num > PlayerPrefs.GetInt("best", 0))
			{
				PlayerPrefs.SetInt("best", num);
			}
			RunState.Delete();
			HUD.Show(on: false);
			Menu.I.Results(win, by);
		}

		public void Abandon()
		{
			Pause(on: false);
			if (phase != Phase.Over)
			{
				Finish(win: false, "cold feet");
			}
		}

		public void Pause(bool on)
		{
			paused = on;
			Time.timeScale = ((!on) ? 1 : 0);
			AudioListener.pause = on;
			if (!on)
			{
				Time.fixedDeltaTime = 0.02f;
			}
		}

		private void Update()
		{
			GameInput.Poll();
			if (Fighting)
			{
				matchTime += Time.deltaTime;
			}
			if ((phase == Phase.Fight || phase == Phase.Intro) && GameInput.PauseDown)
			{
				if (paused)
				{
					Menu.I.Resume();
				}
				else
				{
					Pause(on: true);
					Menu.I.PauseScreen();
				}
			}
			int num;
			int visible;
			if (phase == Phase.Fight || phase == Phase.Intro || phase == Phase.Cleared)
			{
				num = (paused ? 1 : 0);
				if (num == 0)
				{
					visible = 0;
					goto IL_008f;
				}
			}
			else
			{
				num = 1;
			}
			visible = ((!GameInput.GamepadActive) ? 1 : 0);
			goto IL_008f;
			IL_008f:
			Cursor.visible = (byte)visible != 0;
			Cursor.lockState = ((num == 0) ? CursorLockMode.Locked : CursorLockMode.None);
			if (phase == Phase.Menu && (bool)stageCar)
			{
				stageCar.transform.GetChild(0).Rotate(0f, 14f * Time.deltaTime, 0f);
				Transform obj = cam.transform;
				Vector3 vector = arena.stage + new Vector3(-2.7f, 1.7f, 0f);
				Vector3 vector2 = arena.stage + new Vector3(-1.6f + Mathf.Sin(Time.time * 0.13f) * 0.8f, 3.1f, -10.4f);
				obj.SetPositionAndRotation(vector2, Quaternion.LookRotation(vector - vector2));
				cam.cam.fieldOfView = 46f;
			}
			foreach (Vehicle vehicle in vehicles)
			{
				if ((bool)vehicle && vehicle.Alive && vehicle.transform.position.y < -15f)
				{
					vehicle.car.Teleport(arena.nav.Nearest(vehicle.transform.position) + Vector3.up * 2f, Quaternion.identity);
				}
			}
		}

		private void OnApplicationFocus(bool f)
		{
			if (!f && phase == Phase.Fight && !paused && !Application.isEditor)
			{
				Pause(on: true);
				Menu.I.PauseScreen();
			}
		}
	}
}
