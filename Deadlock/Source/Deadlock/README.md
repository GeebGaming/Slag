> **Native Unity baseline.** For the merged game use the **Deadlock → Merged game → Arena setup** editor menu. See START-HERE.txt and JAM-FIELDS.txt beside the project folder for the current controls and browser export.

# Deadlock · Unity 6.3 vehicular combat roguelite

This archive contains the **Unity source project** and build scripts. It has no prebuilt Unity player. One Web export serves both desktop and mobile. A separate Windows x64 export is available for offline play. Single-player free-for-all and team elimination use AI opponents.

## Build the native Windows game

1. Extract the full source ZIP to a writable folder. In Unity Hub on Windows, activate Unity 6000.3.31f1 with Windows x64 player support. The first package import requires an internet connection. This build does not require Web Build Support.
2. Close this project in the Editor, then double-click **Build-Windows.cmd** beside Assets, Packages and ProjectSettings. The script selects Windows, checks the scenes, input, render pipeline, vehicle models and content, then builds the game and verifies the x64 binaries, game data and runtime.
3. When File Explorer opens, double-click **Builds/Windows/Deadlock.exe**. Keep the whole Windows folder together, including UnityPlayer.dll, Deadlock_Data and the scripting runtime. Use Alt+F4 to quit.

If the build stops, check **Logs/Windows.log** for the first error. For a custom Editor location use the PowerShell example below with `Build-Windows.cmd`. You can also switch to Windows x64 in **File > Build Profiles** and select **Deadlock > Build Windows x64 player** in the Editor.

## Build the jam's browser version on Windows

1. Extract the entire ZIP to a writable folder. Keep Assets, Packages and ProjectSettings together in the Deadlock directory.
2. In Unity Hub, use an active license and install [Unity 6000.3.31f1](https://unity.com/releases/editor/whats-new/6000.3.31f1) with **Web Build Support**. First import needs network access to Unity Package Manager.
3. With this project closed in Unity, double-click **Build-Web.cmd** in the extracted directory. It selects Web, checks the project, runs Edit Mode and Play Mode tests and builds a release ZIP if the checks succeed. Allow time for package import and IL2CPP compilation.
4. Look for **Builds/Deadlock-Web.zip**. The launcher stops at the first failure. Inspect the newest file in Logs for the reason. A local check has to pass before the package is ready. Never send license keys, account tokens or credentials.

For a custom installation, run the following in PowerShell from the project folder.

```powershell
$env:UNITY_EDITOR = 'D:\Unity\6000.3.31f1\Editor\Unity.exe'
.\Build-Web.cmd
```

## Play inside Unity

In Hub, add the extracted Deadlock project. After import, select **File > Build Profiles** and switch to Windows or Web. Open **Assets/_Game/Scenes/Bootstrap.unity** and press Play. Cars, menus and city objects are built at runtime. The empty starting view in the Scene window is intentional.

**WASD** drives. **Shift** boosts. **Space** drifts. Aim with the mouse. Left and right clicks fire the main and fitted secondary weapon. On touch screens use the driving stick or GAS and REV, then FIRE, ALT, BOOST and DRIFT. Esc or II opens settings.

The first three vehicles are available immediately. Survive ten rounds, spend scrap between rounds and draft parts. A team can continue if your own vehicle is destroyed. Boss rounds are 5 and 10. Hit the red rear panel and get out of the warning ring. Permanent garage unlocks cost three tokens.

## Build and test separately

- The **Deadlock** Editor menu contains the foundation check, probe, preview tools, vehicle audit and development and production builds. Use the build launcher for the full sequence, including the test suites. Avoid saving the temporary city preview in the runtime Arena scene. The live city is generated separately.
- On macOS or Linux use `sh Build-Web.sh` with Python 3 available. Set UNITY_EDITOR to the absolute executable path for a non-default installation. The standalone `Validate-01` scripts only test project initialization.
- Serve Builds/Web over HTTP or HTTPS. From the project root, `python -m http.server 8080 --directory Builds/Web` serves a local copy. Visit http://localhost:8080 on that computer. Use a trusted LAN or HTTPS staging host for phones. Opening index.html as a file is insufficient.
- Keep all build folders and names intact on the host. Unity decompression fallback is enabled. Serve WebAssembly as application/wasm and apply the matching Content-Encoding only to content compressed in that format. Check the host's browser embed, sound and persistence.
- The [device checklist](Docs/Devices.md) and [submission fields](Docs/Submission.md) cover the remaining jam steps. The **source ZIP** is for development. Only the generated **Web ZIP** belongs on the jam page.

## Validation status

The source passed independent C# compilation against Unity's pinned assemblies, 6,737 managed assertions, asset reference checks and synthetic browser loader tests. The latter covered mouse and emulated touch. The test assembly definitions now use only Unity's implicit Test Runner dependencies. Unity's local licensing client reported no active license on the cloud machine, so real Editor import, Test Runner execution, native Windows and Web exports and hardware tests remain pending. The Windows command files have not run on Windows. The Linux launcher correctly stopped at the unavailable license.

See [Steps](Docs/Steps.md), [Tests](Docs/Tests.md), [Performance](Docs/Performance.md), [Balance](Docs/Balance.md), [Web shell](Docs/WebShell.md), [Development](Docs/Development.md) and [AI tools](Docs/AI-Tools.md).

## Working with the assets

Open Tools/Art/Bodies.blend in Blender to inspect the five newly created meshes. Tools/Art/build_cars.py is the procedural model source and rebuilds the scene and JSON mesh exports. Run it from the project root with Blender 4.3 in background mode. Back up hand edits first. The importer uses Unity +Z forward, +Y up, flat shading and a seven-color palette. The chassis supplies independent wheels, armor and turrets. Use the vehicle audit menu to check axes, bounds and pivots. Tools/Art/audio.py regenerates the WAV files with Python and NumPy. Players only need their browser.
