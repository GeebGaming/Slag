# Deadlock / Overdrive

This folder contains the playable merge. Both the browser ZIP and the Windows player use the same standalone WebGL 2 page, generated from the JavaScript modules in `src`. Open `dist/index.html` in a desktop browser for a quick test, or serve `dist` over HTTP for phone testing.

## Run and rebuild

Run these commands in this folder with Node.js and npm installed. The prebuilt game works offline. The first dependency install needs Internet access.

```sh
npm ci
npm test
npm run build
```

The build embeds Three.js, the Deadlock vehicle meshes, game data, sounds, fonts, styles and notices. Zip the two files inside `dist` at the root of your browser submission. See `windows/README.md` to regenerate the Windows player. To update an existing extracted Windows copy, close the app and copy the rebuilt `index.html` and `Notices.txt` into `resources/app`.

Use `node build.mjs --test` only for local tests. It makes a separate `qa.html` with a test interface. The release omits it. Running `export_data.py` again is optional and only needed to regenerate the catalogs after changing the original Unity resources.

## Tuning the merge

| Change | Where to edit |
| --- | --- |
| Default course, camera, signature weapons, starting inventory and bot budgets | `src/progression.js` |
| Street grid, scrapyard, ramps, wall height, ceiling and spawn lanes | `src/arena.js` |
| Ramp markings, shipping containers, horizon, roads and industrial buildings | `src/arenaArt.js`, `src/city.js` |
| Acceleration, grip, powerslide, jump impulse, airborne thrust, flips and surface contact | `src/flight.js` |
| Chase response, target tracking, hood placement, rear view, occlusion and radar | `src/world.js` |
| Weapons, AI, impacts, armor, landing shockwaves, reinforcements and loot | `src/combat.js` |
| Explosive tanks, supply crates, vans, objective placement and damage | `src/props.js` |
| Gold rings and airtime | `src/stunts.js` |
| Vehicle assembly, rocket trails, armor visuals and effects | `src/models.js` |
| Run transitions, round checkpoint, mission timers, input, HUD, credits | `src/main.js`, `src/controls.js`, `src/interface.js`, `src/style.css` |

The physics step is 1/120 s. A powered jump allows one more jump or dodge for 1.35 s. Driving off a ramp keeps the spare move until landing. W held across takeoff stays neutral for pitch until released. Air boost follows the car's nose. Recoveries have an eight-second cooldown in battle.

The compact city is 152 m across. Standard is 204 m and large is 300 m. The top-left Arena button shows a live plan. Select another arena between battles from the route screen. The editor's Hybrid and Park names correspond to Junction and Stunt Park in game.

## Campaign

Choose Last Car or Last Team. Win a derby by eliminating every rival. Hold Out requires one survivor until the timer expires. In Demolition, destroy three marked fuel depots by shooting, ramming or jumping onto them. Enemy reinforcements can replace wrecks every six seconds. Boss rounds 5 and 10 offer a promoter bet for a stronger boss and twice the scrap. Hit the red back plate and jump the warning pulse. In team mode, surviving allies can carry a round. These are offline AI battles.

Manual primary fire gets a 30% bonus and a chassis's signature secondary gets 15%. Landing after 0.55 s in the air sends a shockwave with a cooldown. A gold ring gives 8 scrap and refills boost during combat. Parts reset on defeat. Garage unlocks and tokens carry forward in local browser storage. A checkpoint records the start of each battle. The desktop app, different browser origins and exported presets can have separate saves. Blocking browser storage limits progress to the current session.

## Controls

See the in-game How to Play page and the accompanying submission fields. In Free Drive all vehicles are available for practice, including the locked SUV and Hauler. You cannot earn campaign currency there. The game has no paid features.
