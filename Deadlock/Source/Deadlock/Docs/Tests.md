# Test inventory

The managed assertion harness ran outside Unity using the Editor's .NET runtime and Web player reference modules. It exercises production methods for graph clearance, movement, input combinations, hit points, draft eligibility, cooldowns, stats, purchases, team grids, persistence normalization and navigation. It uses 100 seeded sequences of ten rounds for state checks, with synthetic damage events. These are not rendered matches and do not invoke PhysX.

In the Unity Test Runner, Edit Mode covers the managed assertions plus Unity resource loading and a JSON round-trip. Play Mode loads the menu, starts a solo run, forces eliminations, resolves upgrade selections, enters the garage, advances to the next round, returns to the menu and repeats for team mode. The tests do not overwrite saved profiles.

The standalone Web player, Editor support, Play Mode and Edit Mode **sources** compiled separately with warnings as errors. The initial release-only check reported two unused development counters. Those fields are now conditional on a development or Editor build. Executing either Unity Test Runner suite requires an activated Editor. The local launchers are documented in the README.
