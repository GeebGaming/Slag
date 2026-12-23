# Mobile + PC in the browser (itch.io WebGL) — plan and status

**Status (2026-12-21):** steps 1–3 are built and compile cleanly. They are not tested on a phone or in Play mode yet. Step 4, the build, waits for the WebGL module.
Backups of the touched files: `Backups/before-mobile-webgl.zip` and `Backups/before-mobile-touch.zip`.

**Done**
- `Scripts/TouchControls.cs`:
  - Touch controls: a floating stick plus FIRE, TURBO, DRIFT, JUMP, ROOF, MISSILE, MINE, SWAP and pause. They feed `GameInput`, so keyboard and gamepad are unchanged.
  - The controls show on phones, or once the screen is touched, and only while fighting. They stay inside the safe area.
  - On touch, the ROOF button fires the roof weapon at the nearest target.
  - A "turn your phone sideways" card covers the screen on phones held upright.
  - `Perf.Low`: phones use the Mobile quality level and a 60 fps cap.
- Limits when `Perf.Low` is on:
  - The mirror redraws every 4th frame at half size.
  - The reflection capture is 64 px.
  - No SMAA, and the shadow distance is 55.
  - Debris is halved and clears out faster.
- The co-op menu button is hidden on phones.
- The intro skip also accepts a screen tap.
- `DevTest` screenshots don't write to disk in WebGL.
- WebGL player settings: Brotli with the decompression fallback on, 256 MB initial memory, 1024 MB maximum.
- To preview the layout, use Crash Crew → Preview Touch Controls. It writes `DevBridge/touch_layout.jpg`.

## What the check found

- **Unity version:** 6000.3.10f1. **WebGL Build Support is not installed for this version.** It is only installed for 6000.7.1f1. Android Build Support (with OpenJDK, SDK and NDK) is installed for 6000.3.10f1.
  - To install it: Unity Hub → Installs → 6000.3.10f1 → ⚙ → Add modules → WebGL Build Support.
- **Input:** the new Input System package (1.18). Almost all controls already go through one static hub, `GameInput` in `Drivers.cs`. It has Throttle, Steer, Drift, Turbo, Jump, Gun, Turret, Aim, Special, PredatorDown, MineDown, Cycle and PauseDown.
  - A few places read the keyboard directly: menus, the admin panel, the intro skip, and co-op.
  - The menus already create an EventSystem with InputSystemUIInputModule, so uGUI buttons work with touch.
- **Rendering:** URP 17.3. Two quality tiers already exist, "Mobile" (`Settings/Mobile_RPAsset`) and "PC" (`Settings/PC_RPAsset`). **WebGL currently defaults to the Mobile tier**, desktop browsers included.
- **WebGL player settings right now:**
  - Compression is Brotli, but the decompression fallback is **off**.
  - Initial memory is 32 MB, maximum is 2048 MB, growth mode is geometric.
- **Code that wouldn't work in a browser:**
  - The game itself uses no threads, no Process and no System.Speech.
  - Saves use PlayerPrefs.
  - The car pack loads from a TextAsset through a MemoryStream, which is fine.
  - The only disk writes are `DevTest.cs` (a dev screenshot helper) and the editor-only test tools.

## Phone performance risks (worst first)

1. **Rear-view mirror:** a second camera renders every other frame (Props.cs, `Mirror`).
2. **Reflection cubemap:** a live cubemap render, 6 faces per update (Lighting.cs).
3. **Lights:** 22 places in the code create real lights (headlights, light cones, explosions, the intro).
4. **Post effects:** bloom, color grading and SMAA on the main camera.
5. **Shadows:** on in both tiers, with the shadow distance set to 160 in `GameManager.Awake`.
6. **Physics and debris:** physics props and debris count and lifetime.
7. **Draw calls:** many separate arena pieces. Static batching or merging would help.

## The plan

### 1. Shared input and touch controls

`GameInput` stays the one place controls are read. A new `TouchControls` overlay feeds it: each property ORs in its touch value.

Phone layout, landscape, inside the safe area:

| Where | Control | Notes |
|---|---|---|
| Left thumb | Floating stick | Steer with x, throttle and brake with y, small dead zone. |
| Right | **FIRE** (big) | Machine gun, plus the roof weapon's quick fire. |
| Right | **TURBO** | Boost. |
| Right | **DRIFT** | Hold to drift. |
| Right | **JUMP** | A second tap with the stick held in a direction does a flip, the same as on PC. |
| Right | **AIM** (toggle) | Mans the roof gun. Dragging on empty screen space then aims it, and scopes work as a toggle. |
| Top right | **MINE**, **MISSILE** (Predator), **SWAP** | Small buttons. |
| Top center | **PAUSE** | |

- **Aiming on phones:** the target finder that already exists (`PlayerDriver.Find`) gives auto-aim. Tap-to-target is optional.
- **When the controls show:** on phones, or whenever a touch is seen. They hide again when a gamepad is used.
- **Menus and intro skip:** menu buttons get bigger tap targets, and the intro skip also accepts a screen tap.
- **Co-op split-screen:** hidden on phones.

### 2. Mobile quality tier

- **Choosing the tier at start:** phones (`Application.isMobilePlatform`, which also reports true for phone browsers in WebGL) get the Mobile tier. Desktop browsers get the PC tier.
- **Mobile tier settings:**
  - Frame cap of 60 and a render scale of about 0.8.
  - SMAA off.
  - A short sun-only shadow, about 55 m.
  - At most 4 additional lights (URP `maxAdditionalLightsCount`).
  - Mirror rendered every 4th frame at half resolution.
  - Reflection cubemap rendered once and then frozen.
  - Debris count and lifetime halved.
  - Bloom off or cheap.

### 3. Browser and phone fixes

- **Landscape:** a "turn your phone sideways" overlay when the phone is held upright, and a fullscreen button on phones.
- **Audio:** browsers start sound only after the first tap. Unity resumes audio on the first user gesture, and the first menu tap counts as one.
- **Loading:** use the WebGL template's loading bar.
- **Dev screenshot helper:** exclude `DevTest.cs`'s disk writes from WebGL builds with `#if !UNITY_WEBGL`.
- **Player settings:** Brotli with the decompression fallback **on**. Initial memory about 256 MB, maximum 1024 MB (iPhone Safari tabs crash at about 1–1.5 GB).

### 4. Build

Once the WebGL module is installed: switch the build target to WebGL and build to `Builds/WebGL`. Then upload that folder, zipped, to an itch.io **draft** page with "This file will be played in the browser" ticked and the viewport set to 1280×720 with fullscreen allowed. Test on a desktop browser and on a real phone.
