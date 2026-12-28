# Slag Bowl

A car combat roguelike for PC, built from `CrashCrew.blend`. Unity 6000.3.10f1, URP.

## Play

1. Open the project in Unity.
2. Open `Assets/SlagBowl/SlagBowl.unity`.
3. Press Play.

To make a standalone game, use **Slag Bowl > Build Windows player** in the menu bar. It writes to `Builds/Windows`.

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Drive, steer | WASD or arrows | RT, LT, left stick |
| Machine gun | Left click or J | RB |
| Man the roof gun (first person) | Hold right click or K | Hold LB |
| Aim and fire the roof gun | Mouse, left click | Right stick, RB |
| Fire the roof gun while driving (deathmatch) | V or side mouse button | D-pad up |
| Change weapon | Q, E, wheel, 1-6 | D-pad left, right |
| Mine | F | Y |
| Turbo | Left Shift | A |
| Drift | Space | X |
| Jump | C | B |
| Look back | R or middle click | Right stick click |
| Pause | Esc | Start |

## How a run works

Three acts, each a branching map of seven stops ending in a boss. Wreck all three and Magnus Vance comes for you himself in a mech, THE MELTER: a short scene, then the last fight. You have one life, and damage carries over.
Roof weapons only fire from the first-person gun view. You can keep driving while you aim.
Chrome, earned at the end of every run, unlocks cars. Winning unlocks higher Heat.

The earlier last-car-standing version is saved in `Backups/derby-version-scripts.zip`.

## Deathmatch

Last car rolling wins, free for all or two teams, 4 to 8 cars, in any of four arenas. Rivals fight each other.
Weapon pads give you the weapon they show. Your own car's weapon recharges; weapons you pick up only refill from pads.
Runs also have a "Last car rolling" fight type with the same rules of engagement.

Bosses take extra damage in the glowing rear panel and have a shockwave attack: leave the ring or get behind cover.

The scripts from before the Deadlock merge are in `Backups/before-deadlock-merge.zip`.

## Guns you earn

Five guns unlock through lifetime milestones, tracked on the **Arsenal** page of the main menu: Flamethrower (3 runs), Ripsaw (50 wrecks), Tesla Coil (a boss), Railgun (10 clean kills), Singularity (5 bosses).
Once unlocked they appear in run rewards and on deathmatch pads, and **Swap gun** in the garage makes one your starting gun. Milestones are in `Guns.cs` (`Career.All`); gun numbers are at the top of `GameTuning.cs`.

The Railgun charges for a moment (0.8 s) before each shot leaves, and holds 2 shots at level 1, 4 at level 2 and 6 from level 3. Both are in `GameTuning.cs` (`railCharge`, `railShots`).

## Builds

Most upgrade cards belong to one or two of seven builds: Bullet Storm, Wrecking Ball, Sideways, Dirty Tricks, Heavy Arsenal, Air Show and Last Legs. Three cards from a build unlock its first bonus, six the second; extra copies count.
Reward cards show how far along a build is, and lean a little toward builds you have started. The **Builds** page (route map and pause menu) lists every bonus.

Everything is in `Builds.cs`: which cards belong where, the numbers and the bonuses. Check it with **Slag Bowl > Test Builds**.

## Paints, flames, toppers and the rest

The **Arsenal** page also holds things to earn beyond the guns. They all live in one list, `Loot.All` in `Loot.cs`; each has a milestone or a chrome price.

- **Paint** (10): special finishes such as Chrome, Molten and Solid Gold. Fitted per car.
- **Flames** (6 besides standard blue): the color of the boost, on every car.
- **Toppers** (8): something that rides on the car, such as a traffic cone or a crown.
- **Head starts** (6): one bonus at the start of every run. Not in daily or co-op runs.
- **Cards** (6): new upgrades that join the ones offered in runs. Not in daily runs.
- **KINGPIN**: Magnus Vance's limo, for winning a run. It can't be bought.

Earned things show on the results page. To check them in Play mode, call `LootTest.Hold` first and `LootTest.Release` last, so the real save is put back.

## Drift track and wooden boxes

Every generated fight arena has a looping drift track (`ArenaTrack.cs`), a different shape per seed. It is laid before anything else, and hills, modules, zones, lamps, the crane and vents keep off it. `trackWidth` in GameTuning sets the width; 0 removes it. Deathmatch arenas and the Green Vale have none.
Wooden boxes burst on contact without slowing a car (`Destructible.Plow`). Boxes the player breaks can hold scrap, ammo or armor: `boxArmor`, `boxAmmo`, `boxScrap`, `boxMend`, `boxScrapMax`.
Checks: `TrackTest.Plan 1,5`, `TrackTest.Shot map,seed` and `TrackTest.Boxes x` outside Play mode; `TrackTest.Lap map,seed` in Play mode.

## The secret

SPOILER. About three fights in ten (never bosses) hide a mossy standing stone far from where you start. Drive up to it and the next fight happens in the Green Vale, once per run. Wake all five stones there for 60 scrap, full armor and new tires. After the first visit the Vale is also a deathmatch arena.
To look at it right away: `call SlagBowl.EditorTools.LookPreview.Shot arena,4,7,vale.jpg` in the DevBridge, or set the PlayerPrefs key `vale` to 1.

## Slow motion

Two things trigger it, with a 5 second cooldown. It can be turned off in Settings.
- **Clean kill:** one hit that takes 42% or more of a rival's full armor, a roof-gun kill from beyond 55 m, a kill while airborne, or two kills at once. Fire and drone kills don't count.
- **Close call:** a rival is driving at you, under 0.75 s from impact, and you get clear. The camera swings out to the side to show both cars, then returns before time does. It also gives 25 turbo.

The numbers are under "Slow motion" in GameTuning. The Quick Reflexes upgrade makes it last longer.

## Damage, rollovers and hazards

- **Tires** come off after a corner takes about 24% of the car's full armor (at most two per car). A bare rim is slower, lower and pulls to one side. A tire pickup replaces all of them, a health pickup replaces one, and the route map sells them for 12 scrap each. Missing tires and panels carry over between fights.
- **Fenders, hood and trunk** hang loose, then fall off. Big hits dent the body.
- **Rollovers:** hard side hits put cars on their roof. C or gamepad B flips you back, and it happens by itself after 4 seconds.
- **Wrecking ball:** a crane in every arena picks a random car, marks a red lane, then swings through it twice. **Fire vents** glow before they erupt. Rivals try to avoid both.
- **Loose props** (cones, barriers, boxes, tires, cans) never block bullets or pathfinding.
- **Rearview Cam** is an upgrade, always offered after the first fight of a run. Deathmatch always has it.

The numbers are under "Breakable parts", "Rollovers and loose props" and "Arena hazards" in GameTuning.

## Lighting

`Lighting.cs` holds eight setups. Salvage Yard has golden hour, high noon and dust storm; Pier 13 has moonlight and foggy dawn; Downtown has sunset and neon night; Deadlock City has city lights.
Each fight picks one from its seed. Headlights, lamp beams and wet roads switch on with the darker ones.

## Change the balance

Select `Assets/SlagBowl/Resources/GameTuning` and edit it in the Inspector. It holds every car, weapon, AI and pickup number.
**Slag Bowl > Reset tuning to defaults** puts the original values back.

## Where things are

| File in `Assets/SlagBowl/Scripts` | What it does |
|---|---|
| `GameManager` | Run flow: map, fights, rewards, results |
| `Match` | Deathmatch rules, rival personalities, Deadlock City |
| `Run` | Map generation, upgrades, road events, enemy types, save data |
| `Builds` | The seven builds, their bonuses and the Builds page |
| `Encounter` | Fight objectives, enemy spawns, bosses |
| `Vehicle` | Health, armor plates, weapons, ramming, death |
| `MachineGun` | The base machine gun and the upgrades that change how it fires. Numbers are under "Machine gun upgrades" in GameTuning; check with Slag Bowl > Test Machine Gun Upgrades |
| `CarController` | Car physics |
| `Combat` | Projectiles, mines, fire, barrels, pickups |
| `Drivers` | Player input and AI |
| `NavGrid` | AI pathfinding, built from the arena at load |
| `District` | The look: solid-color buildings, barriers, containers and streets, ported from Deadlock |
| `Match` | Deathmatch mode and the Deadlock City arena |
| `Arena` | Procedural arenas for every fight. Size and openness are `arenaHalf` and `openGround` in GameTuning |
| `PackModel` | Loads the Blender pack meshes and paints them |
| `Lighting` | Times of day, light beams, slow motion and dodge detection |
| `Parts` | Tires, body panels and dents |
| `Hazards`, `Props` | Wrecking ball, fire vents, loose objects, rear-view camera |
| `Landscape`, `Vale` | Mountains, skylines and set pieces around each arena, and the hidden level |
| `Guns` | Unlockable guns, milestones |
| `GunShapes` | The models of all 14 roof guns, built from smooth curves |
| `FX`, `UI`, `Menu`, `Geo` | Effects, audio, camera, HUD, menus, mesh helpers |
| `Sight` | Green gun-camera screen, car highlights, targeting terminal |
| `Tethers` | Wrecking Flail upgrade (chain and spiked ball) and the Harpooner enemy's harpoon cable |
| `Heli` | Gatling and missile helicopters for acts 2 and 3 |
| `DevTest` | Editor-only automated play tests |

The vehicle meshes live in `Resources/SlagBowlPack.bytes`, converted from the .blend file. If you change the .blend, that file has to be converted again.
**Slag Bowl > Export vehicles as prefabs** writes normal prefabs if you want to edit them in Unity.

`Assets/DevBridge` and the `DevBridge` folder were used for automated testing. You can delete both.

## The look

Shapes are simple, but light behaves realistically. The `Surface` shader adds asphalt, dirt and concrete grain, grime, puddles and car-paint reflections to every solid object. `surf_*.png` holds that grain. `Sky` draws scattered sunlight and clouds, and `FxPuff` draws soft smoke and fire.
Each arena photographs itself once at load so paint and wet roads reflect the real surroundings. Colors go through filmic (ACES) tone mapping.
Brightness, sun, haze and clouds for each time of day are in `Lighting.cs`. Anti-aliasing (4x MSAA) and shadow quality are in `Assets/Settings/PC_RPAsset`. Lower those first if a PC struggles.

`District` bakes the pieces for each arena into a few meshes. **Slag Bowl > Render look previews** saves pictures of all four arenas to `DevBridge` without pressing Play.
Rivals, bosses and parked cars use Deadlock's five bodies (`Resources/Bodies`). In the garage, the **Body** button swaps your own car between its original body and a Deadlock one.

Backups from before each big change are in `Backups`. `before-gun-redesign` has the old gun code and icons. `before-guns-landscapes.zip` is the version before these guns, landscapes and the dial. `before-realistic-lighting.zip` has the colorful look, `before-damage-physics.zip` is from before breakable parts and hazards, `before-lighting.zip` is from before slow motion, and `before-graphics-overhaul.zip` has the original look.

## Licences

- Fonts: Anton and Big Shoulders, SIL Open Font License. Licence files are next to the fonts.
- Textures, sound effects and music were generated for this project.
- Car bodies and the city style come from Deadlock. Its notes say they are original work made with OpenAI Codex.
- Steam asks you to disclose AI-generated content on the store page. This project contains some.
