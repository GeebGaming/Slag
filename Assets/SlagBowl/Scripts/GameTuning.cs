using System;
using UnityEngine;

namespace SlagBowl
{
    public enum GroundStyle { Flat, Gentle, FlatMiddleHillyEdges, Wild, Tiers }

    /// <summary>How one map type's fight floor is shaped: noise hills, hand-made set pieces and scattered cover.</summary>
    [System.Serializable]
    public class GroundRecipe
    {
        public string map = "";
        [Tooltip("Flat = the old flat floor. Gentle = low, long rolls. Flat middle, hilly edges = open centre, hills toward the walls. Wild = big hills and valleys everywhere. Tiers = gentle rolls plus raised flat decks joined by wide ramps, with drop-offs to jump off.")] public GroundStyle style = GroundStyle.Tiers;
        [Tooltip("Multiplies the style's hill height. 0 flattens it, 1.5 is half again as tall.")] [Range(0, 2)] public float intensity = 1;
        [Tooltip("Metres across a typical hill. Bigger = broader, smoother hills.")] public float hillSize = 52;
        [Tooltip("0 = round rolling hills, 1 = sharp ridges and jump lips.")] [Range(0, 1)] public float ridges = .45f;
        [Tooltip("Steepest slope the ground may have, in degrees. Cars climb about 30 comfortably.")] [Range(10, 40)] public float maxSlope = 27;
        [Tooltip("How much noise-clustered junk and cover is scattered over the ground.")] [Range(0, 1)] public float scatter = .5f;
        [Tooltip("Tiers style: how many raised decks, and the height range of a deck in metres.")] public int tierCount = 4; public float tierMin = 3.5f, tierMax = 7.5f;
        [Tooltip("Tiers style: steepest ramp up onto a deck, in degrees, and ramp width in metres.")] [Range(8, 25)] public float rampSlope = 17; public float rampWidth = 12;
        [Tooltip("Share of the board's building spots given to hand-made set pieces (prefabs in Resources/SetPieces) instead of the built-in modules.")] [Range(0, 1)] public float setPieces = .4f;
        public GroundRecipe() { }
        public GroundRecipe(string m) { map = m; }
        /// <summary>Tallest hill in metres, and the share of the arena radius kept flat in the middle.</summary>
        public float Height { get { return intensity * (style == GroundStyle.Wild ? 9 : style == GroundStyle.FlatMiddleHillyEdges ? 6.5f : style == GroundStyle.Gentle || style == GroundStyle.Tiers ? 1.3f : 0); } }
        public float FlatMiddle { get { return style == GroundStyle.Wild ? .06f : style == GroundStyle.FlatMiddleHillyEdges ? .5f : .25f; } }
        /// <summary>Gentle and Tiers roll over long distances so there is room to get up to speed.</summary>
        public bool Long { get { return style == GroundStyle.Gentle || style == GroundStyle.Tiers; } }
    }

    public enum WeaponId { TwinGuns, RocketPods, Cannon, Mortar, Rotary, MissileRack, Flamer, Ripsaw, Tesla, Railgun, Singularity, Laser, NailGun, TowHook }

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
        [Tooltip("Career count that unlocks the car instead of chrome (wins = beating a whole run). Empty for none.")] public string earn = "";
        [Tooltip("Built-in perk: air, drift, plow or nitro (see CarController and Vehicle). Empty for none.")] public string perk = "";
        [Tooltip("Paint job the car starts with (index into the paint list); -1 uses the car's own slot.")] public int paint = -1;
        [TextArea] public string perkText = "";
    }

    [Serializable]
    public class WeaponDef
    {
        public string name = "", packGroup = "", sfx = "";
        [TextArea] public string blurb = "";
        public float damage = 10, radius = 3, interval = .1f, speed = 60, spread = 1, homing, gravity, force = 4, life = 4, recharge = 10, aiMin = 8, aiMax = 60;
        public int count = 1, bounces, ammoPickup = 2;
    }

    /// <summary>Every balance number in one asset. Edit Assets/SlagBowl/Resources/GameTuning in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Slag Bowl/Game Tuning")]
    public class GameTuning : ScriptableObject
    {
        static GameTuning inst; static bool patched;
        public static GameTuning I
        {
            get
            {
                if (inst == null) { patched = false; inst = Resources.Load<GameTuning>("GameTuning"); }
                if (inst == null) inst = CreateInstance<GameTuning>();
                if (!patched) { patched = true; var l = new WeaponDef[Guns]; for (int i = 0; i < Guns; i++) l[i] = i < Base ? inst.weapons[i] : Exotic[i - Base]; inst.weapons = l; if (inst.vehicles.Length < Cars) { var c = new VehicleDef[Cars]; for (int i = 0; i < Cars; i++) c[i] = i < inst.vehicles.Length ? inst.vehicles[i] : Extra[i - (Cars - Extra.Length)]; inst.vehicles = c; } } // the saved asset only holds the first six
                return inst;
            }
        }

        /// <summary>Guns every player has, and the total with the ones milestones unlock.</summary>
        public const int Base = 6, Guns = 14;
        /// <summary>Cars in the garage: the six in the saved asset and the five built in code (CustomCars.cs).</summary>
        public const int Cars = 11;
        /// <summary>The paint a car has before the player picks one.</summary>
        public static int StartPaint(int car) { var v = I.vehicles; int p = car < v.Length ? v[car].paint : -1; return p >= 0 ? p : car % Paints.Length; }
        static readonly VehicleDef[] Extra =
        {
            new VehicleDef { name = "SKIPJACK", role = "Air ace", hullHex = "e73329", paint = 9, weapon = WeaponId.NailGun, armor = 140, topSpeed = 38, accel = 31, turn = 2.9f, mass = 1000, ram = .8f, unlockCost = 160, perk = "air",
                blurb = "A roll cage with an engine bolted on. Spends more time in the air than on the ground.", perkText = "HANG TIME: stronger double jump, 30% faster flips, steers in the air, trick boosts last 50% longer" },
            new VehicleDef { name = "RONIN", role = "Drift king", hullHex = "e73329", paint = 6, weapon = WeaponId.Laser, armor = 175, topSpeed = 39, accel = 27, turn = 2.65f, mass = 1350, ram = .95f, unlockCost = 240, perk = "drift",
                blurb = "Low, wide and always sideways. Holds a laser on you through the whole corner.", perkText = "DRIFT TUNED: drift boosts charge 40% faster and chain one link further (x4)" },
            new VehicleDef { name = "DOZER", role = "Bulldozer", hullHex = "e73329", paint = 1, weapon = WeaponId.TowHook, armor = 300, topSpeed = 29, accel = 19, turn = 2.0f, mass = 3000, ram = 1.5f, unlockCost = 340, perk = "plow",
                blurb = "Six wheels and a blade. Hooks you, drags you in, and pushes you through a wall.", perkText = "PLOW BLADE: takes 40% less ramming damage, can't be rolled by a side hit, launches barrels" },
            new VehicleDef { name = "FURNACE", role = "Hot rod", hullHex = "e73329", paint = 8, weapon = WeaponId.Flamer, armor = 210, topSpeed = 40, accel = 22, turn = 2.2f, mass = 1700, ram = 1.15f, unlockCost = 400, perk = "nitro",
                blurb = "A bare V8 with a car around it. Slow off the line, terrifying flat out.", perkText = "NITRO: turbo refills 60% faster and boosts 12% harder" },
            new VehicleDef { name = "KINGPIN", role = "Boss limo", hullHex = "e73329", paint = 8, weapon = WeaponId.Railgun, armor = 260, topSpeed = 38, accel = 23, turn = 2.1f, mass = 2500, ram = 1.25f, earn = "wins", perk = "rich",
                blurb = "Magnus Vance's own limousine, railgun included. He won't be needing it.", perkText = "HUSH MONEY: wrecked rivals drop 30% more scrap in runs" },
        };
        static readonly WeaponDef[] Exotic =
        {
            new WeaponDef { name = "FLAMETHROWER", sfx = "flame", damage = 2.5f, count = 60, interval = .04f, speed = 0, spread = 4, force = .1f, recharge = 9, aiMin = 0, aiMax = 21, blurb = "Short range, sets everything alight" },
            new WeaponDef { name = "RIPSAW", sfx = "saw", damage = 36, radius = 1, count = 3, interval = .3f, speed = 58, spread = 0, bounces = 7, force = 3, life = 5, recharge = 11, aiMin = 5, aiMax = 70, blurb = "Bouncing blades that take tires off" },
            new WeaponDef { name = "TESLA COIL", sfx = "zap", damage = 27, count = 4, interval = .17f, speed = 0, spread = 0, force = 1, recharge = 11, aiMin = 0, aiMax = 48, blurb = "Lightning jumps between rivals" },
            new WeaponDef { name = "RAILGUN", sfx = "rail", damage = 140, count = 1, interval = .1f, speed = 0, spread = 0, force = 11, recharge = 15, aiMin = 12, aiMax = 160, blurb = "Goes through everyone in line" },
            new WeaponDef { name = "SINGULARITY", sfx = "orb", damage = 125, radius = 14, count = 1, interval = .1f, speed = 32, spread = 0, gravity = 22, force = 16, recharge = 18, aiMin = 14, aiMax = 60, blurb = "Drags cars in, then detonates" },
            new WeaponDef { name = "LASER", sfx = "zap", damage = 1.6f, count = 70, interval = .05f, speed = 0, spread = 0, force = 0, recharge = 10, aiMin = 0, aiMax = 120, blurb = "One unbroken beam. Burns hotter the longer it stays on one target" },
            new WeaponDef { name = "NAIL GUN", sfx = "mg", damage = 3.4f, count = 40, interval = .055f, speed = 0, spread = 1.3f, force = .2f, recharge = 9, aiMin = 0, aiMax = 85, blurb = "Nails punch through into a second car and chew tires" },
            new WeaponDef { name = "TOW HOOK", sfx = "whoosh", damage = 16, count = 1, interval = .1f, speed = 0, spread = 0, force = 0, life = 1.8f, recharge = 8, aiMin = 8, aiMax = 55, blurb = "Hooks a rival and reels it in" },
        };

        [Header("World")]
        public float gravity = 22;
        public float pickupRespawn = 22;
        [Tooltip("Fraction of maximum armor.")] public float healthPickup = .2f;
        [Tooltip("Multiplies every car's armor. Raise for longer fights.")] public float armorScale = 1.6f;

        [Header("Machine gun (every car)")]
        public float mgDamage = 2.1f;
        public float mgInterval = .085f, mgRange = 95, mgHeat = .021f, mgCool = .34f;

        [Header("Machine gun upgrades")]
        [Tooltip("Scatter Shot: damage of the middle bullet, of the ones beside it, and of those with a second copy.")] public float mgFanMiddle = .8f; public float mgFanSide = .5f; public float mgFanSide2 = .4f; [Tooltip("Degrees between the bullets of a fan.")] public float mgFanAngle = 5;
        [Tooltip("Damage a bullet keeps each time it goes through a car or off a wall.")] public float mgOnward = .8f; [Tooltip("How far a bullet flies after a bounce, and how far off it looks for a rival.")] public float mgBounceRange = 45;
        [Tooltip("Gatling Motor: seconds to reach full speed, and the heat per bullet at full speed.")] public float mgSpinUp = 1.6f; public float mgSpinHeat = .6f;
        [Tooltip("Explosive Tips: one bullet in this many explodes, and with a second copy.")] public int mgBoomEvery = 12; public int mgBoomEvery2 = 7; public float mgBoomDamage = 13, mgBoomRadius = 4;

        [Header("Mines")]
        public float mineDamage = 38;
        public int mineStart = 2, mineMax = 6;

        [Header("Ramming")]
        public float ramMinSpeed = 7;
        public float ramDamage = 1.5f;

        [Header("Turbo")]
        public float turboDrain = 26;
        [Tooltip("Turbo (out of 100) per second that comes back by itself. For players only while the turbo button is up; drifting is the fast way.")] public float turboRegen = 4.5f; public float turboSpeed = 1.42f, turboAccel = 1.9f;

        [Header("Drift and mini-turbos (player)")]
        [Tooltip("Slower than this the drift button is just a handbrake.")] public float driftMinSpeed = 9;
        [Tooltip("Drift charge needed for each spark tier: yellow, orange, red.")] public float driftTier1 = .7f, driftTier2 = 1.5f, driftTier3 = 2.5f;
        [Tooltip("Charge per second, and the extra per second while steering into the turn.")] public float driftCharge = .8f, driftChargeSteer = .6f;
        [Tooltip("How hard a committed drift keeps turning when the stick is neutral, as a share of the car's turn rate.")] public float driftHold = .55f;
        [Tooltip("How quickly the direction of travel catches up with the nose in a committed drift. The slide angle settles near turn rate / this, so higher = smaller angle.")] public float driftFollow = 4.5f;
        [Tooltip("Turn rate multiplier during a committed drift.")] public float driftTurn = 1.15f;
        [Tooltip("Closing speed (m/s) from which a ram counts as a big one: heavier crash sound and a split-second freeze.")] public float heavyRam = 21; [Tooltip("Longest freeze on a big ram, in real seconds.")] public float ramFreeze = .11f;
        [Tooltip("Turbo (out of 100) a yellow, orange and red drift puts back in the player's tank.")] public float driftRefill1 = 10, driftRefill2 = 22, driftRefill3 = 35;
        [Tooltip("Seconds of boost for a yellow, orange and red mini-turbo.")] public float mini1 = .55f, mini2 = .95f, mini3 = 1.4f;
        [Tooltip("Speed kick (m/s) on release for each tier.")] public float miniKick1 = 3, miniKick2 = 5, miniKick3 = 7.5f;
        [Tooltip("Top speed multiplier while a mini-turbo burns.")] public float miniSpeed = 1.22f;
        [Tooltip("Seconds after a mini-turbo in which a new drift keeps the chain going.")] public float chainWindow = .6f;
        [Tooltip("Extra boost per link of a chain, up to the cap.")] public float chainBonus = .15f; public int chainMax = 3;
        [Tooltip("No mix of turbo, mini-turbo and chain can push top speed past this multiple.")] public float boostCap = 1.5f;

        [Header("Double jump and flips (player)")]
        [Tooltip("Upward speed of the straight double jump, and of a flip.")] public float doubleJump = 10, flipJump = 7.5f;
        [Tooltip("Speed (m/s) a flip throws the car the way the stick points, and what a double jump without the stick adds along the way it is moving.")] public float flipPush = 13, hopPush = 5;
        [Tooltip("Seconds it takes to roll back onto the wheels, and how long the player may lie there before it happens by itself.")] public float rightTime = .45f, rightWait = 1.2f;
        [Tooltip("Seconds a flip or barrel roll takes.")] public float flipTime = .55f;
        [Tooltip("Land within this many degrees of upright after a flip for a trick boost.")] public float trickAngle = 35;
        [Tooltip("Seconds of boost and speed kick for a clean trick landing.")] public float trickBoost = .7f, trickKick = 4;

        [Header("Target range (run node)")]
        [Tooltip("Seconds on the clock in a target range.")] public float rangeTime = 50;
        [Tooltip("How many targets a range sets up.")] public int rangeTargets = 12;
        [Tooltip("Chance each act's map has one target range (never more than one).")] [Range(0, 1)] public float rangeChance = .75f;
        [Tooltip("Rarity luck of the prize for hitting every target (boss trophies use .62).")] public float rangeLuck = .62f;
        [Tooltip("Scrap per target hit when the clock runs out first.")] public int rangeScrap = 4;
        [Tooltip("Hit points of one target.")] public float rangeTargetHp = 6;

        [Header("Signature weapon (matching car)")]
        public float signatureDamage = 1.15f;

        [Header("First-person turret")]
        [Tooltip("Damage multiplier for shots you aim yourself.")] public float mannedDamage = 1.3f;
        [Tooltip("Seconds the camera takes to move into and out of the gun seat (eased both ways).")] public float adsBlendTime = .2f;
        [Tooltip("How far below the crosshair the top of the gun sits, as a share of the half screen height (0.4 keeps the gun in the bottom 30% of the picture).")] public float adsClear = .4f;
        [Tooltip("Least height in metres of the aim camera above the top of the gun.")] public float adsLift = .3f;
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
        [Tooltip("Half the width of a fight arena, in metres. This is the dial for bigger or smaller maps.")] public float arenaHalf = 200;
        [Tooltip("Busy zones in a full-size fight arena: blocks of containers, ramps, wrecks and fire vents between the modules. 0 turns them off.")] [Range(0, 18)] public int arenaZones = 8;
        [Tooltip("Width in metres of the drift track that loops through every fight arena. 0 leaves it out.")] [Range(0, 26)] public float trackWidth = 17;
        [Tooltip("How much dust, litter, embers and other moving air the arenas have. 0 turns all of the scenery that moves with the wind off.")] [Range(0, 2)] public float atmosphere = 1;
        [Tooltip("Loudness of the background sound of a place (wind, sea, traffic) and of the crowd.")] [Range(0, 1)] public float ambienceVolume = .32f, crowdVolume = .34f;
        [Tooltip("Chance that a wooden box the player breaks holds armor, ammo or scrap. The rest are empty.")] [Range(0, 1)] public float boxArmor = .1f, boxAmmo = .12f, boxScrap = .4f;
        [Tooltip("Share of full armor one box repairs.")] public float boxMend = .06f;
        [Tooltip("Most scrap boxes can give in one fight.")] public int boxScrapMax = 30;
        [Tooltip("How much wider the hand-built deathmatch arenas are than their original layout. The extra ring gets cover, ramps and pickups.")] [Range(1.4f, 1.8f)] public float classicGrow = 1.5f;
        [Tooltip("Half the width of the Green Vale, in metres.")] public float valeHalf = 165;
        [Header("Laser, tow hook and trick upgrades")]
        [Tooltip("Laser: highest damage multiplier, seconds on one target to reach it, and how long the beam can slip off before the heat resets.")] public float laserMaxMult = 4.5f, laserRampTime = 2.5f, laserGrace = .2f;
        [Tooltip("Laser beam brightness cap (keeps bloom sane).")] public float laserGlowCap = 6;
        [Tooltip("Railgun: seconds it charges after the trigger is pulled before the shot goes off.")] public float railCharge = .8f;
        [Tooltip("Railgun: shots it can hold at level 1, 2, and 3 or higher.")] public int[] railShots = { 2, 4, 6 };
        [Tooltip("Tow Hook reel-in strength (m/s gained per second).")] public float harpoonPull = 30;
        [Tooltip("Spark Grinder reach behind the car, metres.")] public float sparkReach = 5.5f;
        [Tooltip("Most crates and barrels per arena that are loose physics props (the rest stay bolted down).")] public int looseProps = 70;
        [Tooltip("Fight floor shape per map type: salvage yard, pier 13, downtown.")] public GroundRecipe[] grounds = { new GroundRecipe("SALVAGE YARD"), new GroundRecipe("PIER 13") { hillSize = 60, ridges = .3f }, new GroundRecipe("DOWNTOWN") { hillSize = 46, ridges = .55f, scatter = .35f } };
        [Tooltip("Share of the 5x5 board left as open ground.")] [Range(0, .9f)] public float openGround = .5f;

        [Header("Oil and sludge trails")]
        [Tooltip("The tank: seconds one full tank pours, seconds an empty one takes to refill, and how full it must be to start pouring (0 to 1).")] public float trailPour = 5, trailRefill = 12, trailStart = .25f;
        [Tooltip("Longest trail on the ground in metres, how wide it is, and the seconds a piece lasts.")] public float trailReach = 160, trailWidth = 2.7f, trailLife = 18;
        [Tooltip("Oil: grip and steering left while on it, and the seconds a rival keeps sliding after leaving it.")] public float oilGrip = .16f, oilSlip = .7f;
        [Tooltip("Lit oil: seconds each piece burns and how fast flames run along it (m/s).")] public float oilBurn = 5.5f, oilSpread = 38;
        [Tooltip("Lit oil: burn damage compared with ordinary fire (8 a second), and how long a rival burns after touching it.")] public float oilFire = 1.8f, oilFireTime = 2.6f;
        [Tooltip("Sludge: armor lost a second per copy, and how long the poison lasts after leaving it.")] public float sludgeDamage = 11, sludgeTime = 3.2f;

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
        [Tooltip("Roof guns that fire this many shots or more per charge (twin cannons, shredder, flamethrower) only spray while the trigger is held, and letting go keeps the rest of the charge.")] public int streamShots = 12;
        [Tooltip("Shortest burst a quick tap of a stream gun fires.")] public int streamTap = 6;
        [Header("Keeping crowded fights readable")]
        [Tooltip("While the car is thrown about, the camera holds its view and backs off instead of spinning with the car.")] public bool steadyCamera = true;
        [Tooltip("Outlines through blast smoke, the boss tag, and arrows for rivals out of view.")] public bool standout = true;
        [Tooltip("After a big push on the player's car, further ones within this many seconds are cut to this share. Damage is not changed.")] public float braceTime = 1.6f, repeatPush = .55f;
        [Tooltip("Most backup cars around a boss at once. The rest he calls wait until one is wrecked.")] public int bossGuards = 3;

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

        /// <summary>A paint by number: the ten everyone has, then the special ones from Loot.</summary>
        public static Color Paint(int i) { if (i >= 0 && i < Paints.Length) return Paints[i]; var l = Loot.Find(LootKind.Paint, i); return l != null ? l.tint : Paints[0]; }
        public struct Finish { public float shine, metal; public Color glow; }
        static readonly System.Collections.Generic.Dictionary<string, Finish> finishes = new System.Collections.Generic.Dictionary<string, Finish>
        {
            { "C01028", new Finish { shine = .88f, metal = .52f } }, { "16265E", new Finish { shine = .88f, metal = .52f } }, { "E9E4F5", new Finish { shine = .89f, metal = .3f } }, { "FF3FA0", new Finish { shine = .87f, metal = .15f } }, { "C9745A", new Finish { shine = .86f, metal = .6f } },
            { "15171A", new Finish { shine = .1f } }, { "D9DEE4", new Finish { shine = .89f, metal = .75f } }, { "9DFF1F", new Finish { shine = .7f, glow = new Color(.2f, .42f, .02f) } }, { "3B1C14", new Finish { shine = .45f, glow = new Color(.2f, .036f, .003f) } }, { "FFC23D", new Finish { shine = .88f, metal = .6f } },
        };
        /// <summary>Special paints are recognised by their exact color, so replays, wrecks and every other place that only knows a car's color get the right finish too.</summary>
        public static bool Special(Color c, out Finish f) { return finishes.TryGetValue(ColorUtility.ToHtmlStringRGB(c), out f); }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
