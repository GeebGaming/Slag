CRASH CREW   /   UNITY GAMEPLAY REFERENCE

These 49 C# files were recovered with ILSpyCmd 9.1 from the Assembly-CSharp.dll
in your team's New folder.zip. They represent the supplied Crash Crew Windows
player before the Deadlock gameplay changes. The original names of some local
variables, comments and editor-only code were unavailable in the built player.

Where to start
  GameTuning.cs                         Car, weapon, pickup and enemy settings
  CarController.cs, ChaseCamera.cs      Driving, jump, turbo and original views
  GameInput.cs, PlayerDriver.cs         Keyboard, mouse and gamepad controls
  Arena.cs                              Salvage, Pier, Downtown and seeded maps
  Vehicle.cs, Projectile.cs, Mine.cs    Weapons, damage and collision handling
  Encounter.cs, EnemyKind.cs            Objective rules, waves and bosses
  RunState.cs, Upgrade.cs, RoadEvent.cs Branching routes, upgrades and events
  GameManager.cs, HUD.cs, Menu.cs       Scene startup, run transitions and UI

Verification
  All 49 files compiled together as a C# 9 class library with Roslyn 4.11
  against the supplied player's managed Unity and package assemblies. That
  check excluded the original Assembly-CSharp.dll. The compiler reported no
  errors, six unused or unassigned fields, and one deprecated enum name
  (LineAlignment.Local). The original logic is preserved for comparison.
  The first 33 numeric settings in the player's GameTuning asset matched the
  defaults in GameTuning.cs.

Limits
  This folder is a code reference. Its contents alone cannot launch the
  original game. It has no Unity scene, ProjectSettings, package manifest,
  asset import metadata, or Resources bundle. Running this code directly in
  Unity would also require URP, the Input System, Unity UI, the CrashCrewPack
  model data, shaders, textures, fonts and audio. Layers.cs expects vehicles,
  debris and blockers on layers 8, 9 and 10. The recovered code has not been
  play-tested in the Unity Editor. Keep it outside your Deadlock Assets folder
  unless intentionally porting a specific system.
