# Initial balance pass

These are design settings and numerical checks. They are not playtest results.

- At 45 m/s of closing speed a stock Hauler could deal 148 points to a 95 HP Buggy. The first hit is now limited to 80% of base hull before resistances. This keeps high-speed impacts dangerous and gives a healthy target a chance to counter. A damaged car can still die in one hit.
- Shotgun pellet damage drops from 6 to 5. The estimated close-range ceiling drops from 55 to 46 damage per second. At long range the gun has no benefit beyond its 42 m reach.
- The first intermission offers a secondary weapon and a plate if the driver lacks them. Other slots use weighted random draws. A player still chooses only one item per reward.
- A win pays 25 scrap, enough for a 50 HP repair at 18 or a common part at 20. Collect drops to buy rarer parts. A lost run preserves the token award and permanent unlocks. A no-progress manual exit awards no tokens.
- Copied templates, source models and the controlled tests have no bearing on actual FPS or match length. Playtest round length, time to first enemy, mobile handling and each class's win rate on the intended devices.

Run `python Tools/balance.py` with PyYAML to reproduce the estimates. These use full pellet contact and ignore range falloff within each gun's reach.

~~~text
Boss 5 before modifiers: 315 HP
Boss 10 before modifiers: 425 HP
Steady raw DPS ceilings at fixed timestep, all pellets hit, no armor, no pickups
Cyclone       47.7
Grenade       40.9
MachineGun    30.0
Mine          28.7
Rocket        27.2
Shotgun       46.1
Effective HP and vs. 45m/s normal-speed front impact, no armor upgrades
targets: Muscle Buggy Pickup SUV Hauler
Muscle   135.9 76 74 64 58 48
Buggy     97.9 50 65 42 39 35
Pickup   170.5 92 74 87 79 65
SUV      205.9 92 74 86 78 64
Hauler   256.2 92 74 106 108 89
Validated ten round budgets, six guns, five classes and both boss definitions.
Fresh profile level first raw draw secondary odds: 32/748 = 4.28% before guarantees
Fresh profile shop first raw draw secondary odds: 32/724 = 4.42% before guarantees
~~~
