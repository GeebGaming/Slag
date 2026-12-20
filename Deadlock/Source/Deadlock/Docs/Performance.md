# Managed navigation benchmark

The test in Tools/RouteBench.cs runs 1,500 route requests on the default graph per iteration. It reports wall time and per-thread managed allocation deltas. The measurements below use the bundled .NET 6 runtime with real Web player module references on this Linux workspace. They do not measure Unity graphics, physics, WebAssembly, memory use in a browser, or a device frame rate.

The nearest-node search now checks visibility for the closest node first. It scans other sightlines only if the closest node is obstructed. The route checksum stayed the same, and every tested road configuration remained connected.

| 1,500 queries | Before | After |
| --- | --- | --- |
| Median of five trials | 396.86 ms | 20.82 ms |
| Managed thread allocation after warmup | 0 bytes | 0 bytes |
| Accumulated path length in nodes across all five runs | 56,070 | 56,070 |

The initial Web quality preset uses 80% rendering scale. High drops back to Eco after three slow three-second intervals below 28 FPS. Runtime limits include 48 projectiles, 48 tracers, 72 skid marks, 36 pickups, 12 simultaneous one-shot audio voices and 220 or 550 particles. The maximum simulation catch-up interval is 120 ms. Run a Development Build on hardware to collect FPS and allocation logs, especially in rounds 7–9. Targets remain 30 FPS on mobile and 60 FPS on desktop.

## Road sweep

For every combination of eight block pitches and eleven road widths, paths were checked from the first road node to all others, along with eight spawn positions. Every directed edge was sampled at 101 points with 2.584 m clearance.

~~~text
23 42
28 42
20 42
18 42
16 42
p42 bad paths:0 narrow edges:0/3256 spawn err:0
p45 bad paths:0 narrow edges:0/3256 spawn err:0
p50 bad paths:0 narrow edges:0/3256 spawn err:0
p56 bad paths:0 narrow edges:0/3256 spawn err:0
p60 bad paths:0 narrow edges:0/3256 spawn err:0
p70 bad paths:0 narrow edges:0/3344 spawn err:0
p80 bad paths:0 narrow edges:0/3344 spawn err:0
p90 bad paths:0 narrow edges:0/3344 spawn err:0
~~~
