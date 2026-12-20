using System;
using UnityEngine;

namespace CrashCrew
{
    public enum WeaponId { TwinGuns, RocketPods, Cannon, Mortar, Rotary, MissileRack, Flamer, Ripsaw, Tesla, Railgun, Singularity }

    [Serializable]
    public class VehicleDef
    {
        public string name = "Viper";
        public string role = "";
        [TextArea] public string blurb = "";
        [Tooltip("Hex material name in the Blender pack that paint jobs replace.")] public string hullHex = "e73329";
        public WeaponId weapon;
        public float armor = 200, topSpeed = 34, accel = 24, turn = 2.4f, mass = 1500, ram = 1;
        public int unlockCost;
    }

    [Serializable]
    public class WeaponDef
    {
        public string name = "", packGroup = "", sfx = "";
        [TextArea] public string blurb = "";
        public float damage = 10, radius = 3, interval = .1f, speed = 60, spread = 1, homing, gravity, force = 4, life = 4, recharge = 10, aiMin = 8, aiMax = 60;
        public int count = 1, bounces, ammoPickup = 2;
    }

    /// <summary>Every balance number in one asset. Edit Assets/CrashCrew/Resources/GameTuning in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Crash Crew/Game Tuning")]
    public class GameTuning : ScriptableObject
    {
        static GameTuning inst; static bool patched;
        public static GameTuning I
        {
            get
            {
                if (inst == null) { patched = false; inst = Resources.Load<GameTuning>("GameTuning"); }
                if (inst == null) inst = CreateInstance<GameTuning>();
                if (!patched) { patched = true; var l = new WeaponDef[Guns]; for (int i = 0; i < Guns; i++) l[i] = i < Base ? inst.weapons[i] : Exotic[i - Base]; inst.weapons = l; } // the saved asset only holds the first six
                return inst;
            }
        }

        /// <summary>Guns every player has, and the total with the ones milestones unlock.</summary>
        public const int Base = 6, Guns = 11;
        static readonly WeaponDef[] Exotic =
        {
            new WeaponDef { name = "FLAMETHROWER", sfx = "flame", damage = 2.5f, count = 60, interval = .04f, speed = 0, spread = 4, force = .1f, recharge = 9, aiMin = 0, aiMax = 21, blurb = "Short range, sets everything alight" },
            new WeaponDef { name = "RIPSAW", sfx = "saw", damage = 36, radius = 1, count = 3, interval = .3f, speed = 58, spread = 0, bounces = 7, force = 3, life = 5, recharge = 11, aiMin = 5, aiMax = 70, blurb = "Bouncing blades that take tires off" },
            new WeaponDef { name = "TESLA COIL", sfx = "zap", damage = 27, count = 4, interval = .17f, speed = 0, spread = 0, force = 1, recharge = 11, aiMin = 0, aiMax = 48, blurb = "Lightning jumps between rivals" },
            new WeaponDef { name = "RAILGUN", sfx = "rail", damage = 140, count = 1, interval = .1f, speed = 0, spread = 0, force = 11, recharge = 15, aiMin = 12, aiMax = 160, blurb = "Goes through everyone in line" },
            new WeaponDef { name = "SINGULARITY", sfx = "orb", damage = 125, radius = 14, count = 1, interval = .1f, speed = 32, spread = 0, gravity = 22, force = 16, recharge = 18, aiMin = 14, aiMax = 60, blurb = "Drags cars in, then detonates" },
        };

        [Header("World")]
        public float gravity = 22;
        public float pickupRespawn = 22;
        [Tooltip("Fraction of maximum armor.")] public float healthPickup = .2f;
        [Tooltip("Multiplies every car's armor. Raise for longer fights.")] public float armorScale = 1.6f;

        [Header("Machine gun (every car)")]
        public float mgDamage = 2.1f;
        public float mgInterval = .085f, mgRange = 95, mgHeat = .021f, mgCool = .34f;

        [Header("Mines")]
        public float mineDamage = 38;
        public int mineStart = 2, mineMax = 6;

        [Header("Ramming")]
        public float ramMinSpeed = 7;
        public float ramDamage = 1.5f;

        [Header("Turbo")]
        public float turboDrain = 26;
        public float turboRegen = 4.5f, turboSpeed = 1.42f, turboAccel = 1.9f;

        [Header("Signature weapon (matching car)")]
        public float signatureDamage = 1.15f;

        [Header("First-person turret")]
        [Tooltip("Damage multiplier for shots you aim yourself.")] public float mannedDamage = 1.3f;
        public float mouseAim = .11f, stickAim = 170;

        [Header("Slow motion")]
        [Tooltip("Game speed during a clean kill. 1 is normal.")] [Range(.05f, 1)] public float killSpeed = .22f;
        [Tooltip("Real seconds.")] public float killSeconds = 1.1f;
        [Range(.05f, 1)] public float dodgeSlow = .22f;
        public float dodgeTime = 1.8f, dodgeTurbo = 25;
        [Tooltip("Real seconds before it can happen again.")] public float slowCooldown = 5;
        [Tooltip("A kill is clean if the last hit took at least this share of the rival's full armor.")] public float cleanShare = .42f;
        [Tooltip("Or if an aimed roof-gun shot lands from at least this far, in metres.")] public float cleanRange = 55;

        [Header("Breakable parts")]
        [Tooltip("A tire comes off after its corner has taken this share of the car's full armor.")] public float tireShare = .24f;
        [Tooltip("Same, for fenders, hood and trunk. They hang loose at about half of this.")] public float panelShare = .13f;
        [Tooltip("Most tires a car can lose at once.")] public int maxRims = 2;
        [Tooltip("Top speed lost per bare rim.")] public float rimSlow = .09f;
        public float tireRespawn = 35;
        [Tooltip("Scrap per tire on the route map.")] public int tirePrice = 12;

        [Header("Rollovers and loose props")]
        [Tooltip("How much cars lean in corners. Above about .45 they tip over by themselves.")] public float bodyRoll = .2f;
        [Tooltip("Groups of cones, barriers, boxes, tires and cans per arena.")] public int propGroups = 15;

        [Header("Arena hazards")]
        [Tooltip("Seconds between wrecking ball attacks.")] public float ballEvery = 8;
        [Tooltip("Seconds the lane is marked before the ball swings.")] public float ballWarning = 1.4f;
        [Tooltip("Share of full armor lost to a hit.")] public float ballPlayer = .22f;
        public float ballRival = .5f;
        [Tooltip("Fire vents per arena.")] public int vents = 4;
        [Tooltip("Share of full armor lost, four times a second.")] public float ventPlayer = .018f;
        public float ventRival = .035f;

        [Header("Arenas")]
        [Tooltip("Half the width of a fight arena, in metres.")] public float arenaHalf = 110;
        [Tooltip("Share of the 5x5 board left as open ground.")] [Range(0, .9f)] public float openGround = .5f;

        [Header("Runs")]
        [Tooltip("Enemy armor and damage before depth scaling.")] public float enemyArmor = 1;
        public float enemyDamage = .19f;
        [Tooltip("Added per map row, so the last boss is 20 steps deep.")] public float armorPerRow = .085f, damagePerRow = .016f;
        public float armorPerHeat = .14f, damagePerHeat = .12f;
        public float budgetBase = 5, budgetPerRow = .95f;
        public int aliveBase = 3, aliveMax = 7;
        public float scrapPerCost = 4.5f;

        [Header("Deathmatch, by skill: rookie, veteran, maniac")]
        public float[] matchDamage = { .34f, .48f, .66f };
        public float[] matchArmor = { .8f, 1, 1.15f };

        [Header("Roof weapons")]
        [Tooltip("Let the player fire the roof weapon from the driving view (V, side mouse button or D-pad up) during runs too. Always on in deathmatch. Aiming it yourself still does more damage.")] public bool quickFireInRuns = false;
        [Tooltip("Damage multiplier for shooting a boss in its glowing rear panel.")] public float weakPoint = 1.8f;

        public VehicleDef[] vehicles =
        {
            new VehicleDef { name = "VIPER", role = "All-rounder", hullHex = "e73329", weapon = WeaponId.TwinGuns, armor = 190, topSpeed = 37, accel = 25, turn = 2.5f, mass = 1500, ram = 1f,
                blurb = "Fast, honest and mean. Twin autocannons that bounce rounds off walls." },
            new VehicleDef { name = "JACKAL", role = "Hit and run", hullHex = "f9ac13", weapon = WeaponId.RocketPods, armor = 160, topSpeed = 36, accel = 29, turn = 3.0f, mass = 1150, ram = 1.1f,
                blurb = "Tiny, twitchy, hard to pin down. Empties a full rocket pod in one breath." },
            new VehicleDef { name = "BULWARK", role = "Heavy hitter", hullHex = "3383dd", weapon = WeaponId.Cannon, armor = 250, topSpeed = 32, accel = 21, turn = 2.2f, mass = 2200, ram = 1.15f,
                blurb = "A van with a tank gun. One shot, one very large problem." },
            new VehicleDef { name = "OXIDE", role = "Area denial", hullHex = "ff6328", weapon = WeaponId.Mortar, armor = 270, topSpeed = 30, accel = 20, turn = 2.1f, mass = 2700, ram = 1.35f, unlockCost = 120,
                blurb = "Six wheels of rust. Lobs firebombs over cover and sets the floor alight." },
            new VehicleDef { name = "SPECTER", role = "Glass cannon", hullHex = "38d1b1", weapon = WeaponId.Rotary, armor = 150, topSpeed = 42, accel = 30, turn = 2.7f, mass = 1300, ram = .85f, unlockCost = 280,
                blurb = "The fastest thing in the yard. Its rotary gun shreds tires and slows prey." },
            new VehicleDef { name = "MASTODON", role = "Juggernaut", hullHex = "948650", weapon = WeaponId.MissileRack, armor = 320, topSpeed = 28, accel = 18, turn = 1.95f, mass = 3400, ram = 1.6f, unlockCost = 450,
                blurb = "Does not turn. Does not need to. Homing missiles handle the steering." },
        };

        public WeaponDef[] weapons =
        {
            new WeaponDef { name = "TWIN CANNONS", packGroup = "Twin guns", sfx = "twin", damage = 6.5f, radius = 2.2f, count = 14, interval = .075f, speed = 105, spread = .8f, bounces = 2, force = 1.2f, life = 1.6f, recharge = 9, aiMax = 60, blurb = "Ricochets off walls" },
            new WeaponDef { name = "ROCKET PODS", packGroup = "Rocket pods", sfx = "rocket", damage = 13, radius = 4.5f, count = 8, interval = .09f, speed = 62, spread = 2.6f, homing = 18, force = 4, life = 2.4f, recharge = 11, aiMax = 55, blurb = "Eight-rocket barrage" },
            new WeaponDef { name = "SIEGE CANNON", packGroup = "Cannon", sfx = "cannon", damage = 62, radius = 6.5f, count = 1, interval = .1f, speed = 135, spread = 0, force = 13, life = 2.2f, recharge = 12, aiMax = 90, blurb = "Massive direct hit" },
            new WeaponDef { name = "FIRE MORTAR", packGroup = "Mortar", sfx = "mortar", damage = 22, radius = 7, count = 3, interval = .28f, speed = 34, spread = 3, gravity = 22, force = 7, life = 6, recharge = 12, aiMin = 16, aiMax = 60, blurb = "Arcs over cover, leaves fire" },
            new WeaponDef { name = "SHREDDER", packGroup = "Rotary", sfx = "rotary", damage = 2.0f, radius = 0, count = 42, interval = .045f, speed = 0, spread = 1.4f, force = .2f, life = 70, recharge = 10, aiMax = 50, blurb = "Slows whatever it hits" },
            new WeaponDef { name = "HOMING RACK", packGroup = "Missile rack", sfx = "rocket", damage = 24, radius = 4.5f, count = 3, interval = .22f, speed = 50, spread = 8, homing = 130, force = 5, life = 5, recharge = 13, aiMin = 14, aiMax = 100, blurb = "Locks on and chases" },
        };

        public static readonly Color[] Paints =
        {
            Hex("e73329"), Hex("f9ac13"), Hex("3383dd"), Hex("ff6328"), Hex("38d1b1"), Hex("948650"), Hex("c43bd1"), Hex("f2f2ee"), Hex("3a3f47"), Hex("7fd13b"),
        };

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
