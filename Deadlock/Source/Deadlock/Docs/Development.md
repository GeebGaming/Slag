# Development log

## 01 · Project initialization · 2026-12-20

Created a new Unity project for the jam in an empty workspace. The working folder is Deadlock. One Web build will serve both desktop and mobile browsers. No native mobile application, payment flow or account system is planned. The project does not use earlier vehicle files.

The project pins Unity 6.3 LTS 6000.3.31f1. URP provides the rendering configuration. The new Input System and TextMeshPro provide the input and UI foundation. Web uses the mobile rendering preset. Bootstrap, MainMenu and Arena are separate scenes in build order.

### Configuration

| Setting | Value |
| --- | --- |
| Initial Web canvas | 960 × 540 |
| Mobile URP | 0.8 render scale, HDR off, 512 px main shadow atlas, 32 m shadow distance, single cascade, additional lights off |
| Input | New Input System, UI actions for pointer movement, touch and click |
| Text | TextMeshPro essentials and Liberation Sans SDF |
| Layer 8 | Ground |
| Layer 9 | Cover |
| Layer 10 | Vehicle |
| Layer 11 | Projectile |
| Layer 12 | Pickup |
| Layer 13 | Wreck |
| Layer 14 | Decoration |

Vehicles and projectiles collide with cover. Pickups interact only with vehicles. Projectiles ignore one another. Decorations have no physics contacts. The three initial scenes each have a camera, a light and no vehicle. The validation launchers select Web because the active platform is a local Editor setting.

### Source provenance

The base settings, default UI input map and scene structure were adapted from Unity's Universal 3D blank template 17.1.0. The UI resource files are Unity's TMP Essential Resources from uGUI 2.0.0. The relevant Unity license notices are included in this folder. Font and sprite credits are under Assets/TextMesh Pro. Unused legacy volume entries and obsolete probe debugging references were removed after matching serialized GUIDs against installed package metadata.

## 02–55 · Development and verification

All stages were implemented in order with source-level validation. The package has separate records for managed tests, browser frame tests, balancing, performance and actual device work. The cloud Editor reported no local license after a sign-in retry. Its full import, Play Mode and Web build remain unconfirmed. The release launcher runs the real checks again before packaging.

- 02–07 added a Web probe, UI shell, boot sequence, district and road graph. Test coverage includes 88 road configurations.
- 08–16 added chassis, steering and combat. A sustained acceleration test exposed a speed limit bug. The current model limits powered acceleration and reduces overspeed after boost. Cars face along open streets at spawn.
- 17–25 added ballistics, pooled explosives and bot tactics. Friendly fire is off. Obstacles block shots and blast damage.
- 26–40 added run and round lifetimes, XP, armor, 41 parts, one evolution, two bosses, repair shops and saved blueprints. Team spawn indices are tested on all four grid sizes. Bot front plates now climb with budget as well as random perk drops.
- 41–46 connected menus, touch controls, HUD, minimap, upgrades, settings and results. The shared canvas scales around safe areas. The PC and mobile views share one player.
- 47–50 added five original Blender meshes, shared geometry for interchangeable add-ons, grouped district details, particles and synthesized audio. All 14 original audio assets are loaded through pooled AudioSources. Volume controls mix in code. There is no AudioMixer asset dependency.
- 51–55 added the balance and navigation checks, Unity test suites, host template checks, production packaging and submission draft. The Editor rejected the cloud launch before scene import. No browser game has been hosted, tested on hardware or submitted.

## Known limits

This is a local single-player game. Bot allies fill team slots. There is one layout with deterministic building variation. Only the profile and settings survive a browser reload. The point-in-time source checks do not measure real Unity frame rate or driving feel. A browser-appropriate difficulty curve and touch usability still need playtesting. No team roster or submission settings are configured on any jam website.
