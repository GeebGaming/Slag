using UnityEngine;

namespace CrashCrew
{
	[CreateAssetMenu(menuName = "Crash Crew/Game Tuning")]
	public class GameTuning : ScriptableObject
	{
		private static GameTuning inst;

		[Header("World")]
		public float gravity = 22f;

		public float pickupRespawn = 22f;

		[Tooltip("Fraction of maximum armor.")]
		public float healthPickup = 0.2f;

		[Tooltip("Multiplies every car's armor. Raise for longer fights.")]
		public float armorScale = 1.6f;

		[Header("Machine gun (every car)")]
		public float mgDamage = 2.1f;

		public float mgInterval = 0.085f;

		public float mgRange = 75f;

		public float mgHeat = 0.021f;

		public float mgCool = 0.34f;

		[Header("Mines")]
		public float mineDamage = 38f;

		public int mineStart = 2;

		public int mineMax = 6;

		[Header("Ramming")]
		public float ramMinSpeed = 7f;

		public float ramDamage = 1.5f;

		[Header("Turbo")]
		public float turboDrain = 26f;

		public float turboRegen = 4.5f;

		public float turboSpeed = 1.42f;

		public float turboAccel = 1.9f;

		[Header("Signature weapon (matching car)")]
		public float signatureDamage = 1.15f;

		[Header("First-person turret")]
		[Tooltip("Damage multiplier for shots you aim yourself.")]
		public float mannedDamage = 1.3f;

		public float mouseAim = 0.11f;

		public float stickAim = 170f;

		[Header("Runs")]
		[Tooltip("Enemy armor and damage before depth scaling.")]
		public float enemyArmor = 1f;

		public float enemyDamage = 0.19f;

		[Tooltip("Added per map row, so the last boss is 20 steps deep.")]
		public float armorPerRow = 0.085f;

		[Tooltip("Added per map row, so the last boss is 20 steps deep.")]
		public float damagePerRow = 0.016f;

		public float armorPerHeat = 0.14f;

		public float damagePerHeat = 0.12f;

		public float budgetBase = 5f;

		public float budgetPerRow = 0.95f;

		public int aliveBase = 3;

		public int aliveMax = 7;

		public float scrapPerCost = 4.5f;

		public VehicleDef[] vehicles = new VehicleDef[6]
		{
			new VehicleDef
			{
				name = "VIPER",
				role = "All-rounder",
				hullHex = "e73329",
				weapon = WeaponId.TwinGuns,
				armor = 190f,
				topSpeed = 37f,
				accel = 25f,
				turn = 2.5f,
				mass = 1500f,
				ram = 1f,
				blurb = "Fast, honest and mean. Twin autocannons that bounce rounds off walls."
			},
			new VehicleDef
			{
				name = "JACKAL",
				role = "Hit and run",
				hullHex = "f9ac13",
				weapon = WeaponId.RocketPods,
				armor = 160f,
				topSpeed = 36f,
				accel = 29f,
				turn = 3f,
				mass = 1150f,
				ram = 1.1f,
				blurb = "Tiny, twitchy, hard to pin down. Empties a full rocket pod in one breath."
			},
			new VehicleDef
			{
				name = "BULWARK",
				role = "Heavy hitter",
				hullHex = "3383dd",
				weapon = WeaponId.Cannon,
				armor = 250f,
				topSpeed = 32f,
				accel = 21f,
				turn = 2.2f,
				mass = 2200f,
				ram = 1.15f,
				blurb = "A van with a tank gun. One shot, one very large problem."
			},
			new VehicleDef
			{
				name = "OXIDE",
				role = "Area denial",
				hullHex = "ff6328",
				weapon = WeaponId.Mortar,
				armor = 270f,
				topSpeed = 30f,
				accel = 20f,
				turn = 2.1f,
				mass = 2700f,
				ram = 1.35f,
				unlockCost = 120,
				blurb = "Six wheels of rust. Lobs firebombs over cover and sets the floor alight."
			},
			new VehicleDef
			{
				name = "SPECTER",
				role = "Glass cannon",
				hullHex = "38d1b1",
				weapon = WeaponId.Rotary,
				armor = 150f,
				topSpeed = 42f,
				accel = 30f,
				turn = 2.7f,
				mass = 1300f,
				ram = 0.85f,
				unlockCost = 280,
				blurb = "The fastest thing in the yard. Its rotary gun shreds tires and slows prey."
			},
			new VehicleDef
			{
				name = "MASTODON",
				role = "Juggernaut",
				hullHex = "948650",
				weapon = WeaponId.MissileRack,
				armor = 320f,
				topSpeed = 28f,
				accel = 18f,
				turn = 1.95f,
				mass = 3400f,
				ram = 1.6f,
				unlockCost = 450,
				blurb = "Does not turn. Does not need to. Homing missiles handle the steering."
			}
		};

		public WeaponDef[] weapons = new WeaponDef[6]
		{
			new WeaponDef
			{
				name = "TWIN CANNONS",
				packGroup = "Twin guns",
				sfx = "twin",
				damage = 6.5f,
				radius = 2.2f,
				count = 14,
				interval = 0.075f,
				speed = 105f,
				spread = 0.8f,
				bounces = 2,
				force = 1.2f,
				life = 1.6f,
				recharge = 9f,
				aiMax = 60f,
				blurb = "Ricochets off walls"
			},
			new WeaponDef
			{
				name = "ROCKET PODS",
				packGroup = "Rocket pods",
				sfx = "rocket",
				damage = 13f,
				radius = 4.5f,
				count = 8,
				interval = 0.09f,
				speed = 62f,
				spread = 2.6f,
				homing = 18f,
				force = 4f,
				life = 2.4f,
				recharge = 11f,
				aiMax = 55f,
				blurb = "Eight-rocket barrage"
			},
			new WeaponDef
			{
				name = "SIEGE CANNON",
				packGroup = "Cannon",
				sfx = "cannon",
				damage = 62f,
				radius = 6.5f,
				count = 1,
				interval = 0.1f,
				speed = 135f,
				spread = 0f,
				force = 13f,
				life = 2.2f,
				recharge = 12f,
				aiMax = 90f,
				blurb = "Massive direct hit"
			},
			new WeaponDef
			{
				name = "FIRE MORTAR",
				packGroup = "Mortar",
				sfx = "mortar",
				damage = 22f,
				radius = 7f,
				count = 3,
				interval = 0.28f,
				speed = 34f,
				spread = 3f,
				gravity = 22f,
				force = 7f,
				life = 6f,
				recharge = 12f,
				aiMin = 16f,
				aiMax = 60f,
				blurb = "Arcs over cover, leaves fire"
			},
			new WeaponDef
			{
				name = "SHREDDER",
				packGroup = "Rotary",
				sfx = "rotary",
				damage = 2f,
				radius = 0f,
				count = 42,
				interval = 0.045f,
				speed = 0f,
				spread = 1.4f,
				force = 0.2f,
				life = 70f,
				recharge = 10f,
				aiMax = 50f,
				blurb = "Slows whatever it hits"
			},
			new WeaponDef
			{
				name = "HOMING RACK",
				packGroup = "Missile rack",
				sfx = "rocket",
				damage = 24f,
				radius = 4.5f,
				count = 3,
				interval = 0.22f,
				speed = 50f,
				spread = 8f,
				homing = 130f,
				force = 5f,
				life = 5f,
				recharge = 13f,
				aiMin = 14f,
				aiMax = 100f,
				blurb = "Locks on and chases"
			}
		};

		public static readonly Color[] Paints = new Color[10]
		{
			Hex("e73329"),
			Hex("f9ac13"),
			Hex("3383dd"),
			Hex("ff6328"),
			Hex("38d1b1"),
			Hex("948650"),
			Hex("c43bd1"),
			Hex("f2f2ee"),
			Hex("3a3f47"),
			Hex("7fd13b")
		};

		public static GameTuning I
		{
			get
			{
				if (inst == null)
				{
					inst = Resources.Load<GameTuning>("GameTuning");
				}
				if (inst == null)
				{
					inst = ScriptableObject.CreateInstance<GameTuning>();
				}
				return inst;
			}
		}

		public static Color Hex(string h)
		{
			ColorUtility.TryParseHtmlString("#" + h, out var color);
			return color;
		}
	}
}
