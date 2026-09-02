# Headless benchmark for Spreading Devastation

Measures the cost of the spread loop on a dedicated server with no players, so two builds
of the mod can be compared on the identical world.

`SDBench` is a tiny server-side mod. On world load it force-loads an 11x11 chunk region
around the map center, seeds 12 devastated chunks (4 mostly water, 4 land, 4 shoreline)
the same way `/dv chunk` does, sets the mod's speed multiplier, and then writes one CSV
row per second: the mod's own tick timing (`/dv chunk perf` numbers), process CPU time,
allocation rate, GC counts, chunk count and blocks converted. It shuts the server down
when the run is over. Everything in the mod under test is reached by reflection, so the
same driver works against any build.

## Setup (once)

1. `dotnet build -c Release` in `SDBench`, copy `bin/SDBench.dll` and `modinfo.json` into
   `data/Mods/SDBench/`.
2. Generate a server config: `VintagestoryServer.exe --dataPath <bench>/data --genconfig`,
   then set `Port` to something unused, `PassTimeWhenEmpty` to true (the mod's chunk
   spread timers use the calendar), and a fixed `WorldConfig.Seed`.
3. `bash run.sh prepare` generates the region and saves the pristine world.

`run.sh` expects the game in `%APPDATA%\Vintagestory` and keeps its data next to itself.

## Runs

- `bash run.sh bench <label> <mod zip> [speed] [seconds]` restores the pristine world and
  runs one build. Speed 20 is the mod's cap (what a temporal storm reaches at default
  config); speed 1 is nominal.
- `bash run.sh restart <label> <mod zip>` starts from the post-run save (about 100
  devastated chunks, no new seeds) to measure the frontier rebuild a world load pays.
- `python compare.py data/sdbench-A.csv data/sdbench-B.csv A B` prints the comparison.

## 1.4.4 vs 1.5.0 (speed 20, 150 s, same seed and seeds)

| metric | 1.4.4 | 1.5.0 |
|---|---|---|
| blocks converted per second | 3919 | 3918 |
| mod time per second (avg) | 108 ms | 45 ms |
| worst single tick | 773 ms | 82 ms |
| process CPU per second | 137 ms | 70 ms |
| allocations per second | 27 MB | 4.8 MB |
| gen-0 collections in 150 s | 226 | 39 |

Throughput is unchanged by design: the per-tick budgets (12 chunk spreads, 10 x speed
blocks per chunk) define the spread rate and were not touched. Only the cost of each unit
of work dropped.

## 1.4.4 vs 1.5.0 (speed 1, 120 s)

| metric | 1.4.4 | 1.5.0 |
|---|---|---|
| blocks converted per second | 251 | 251 |
| mod time per second (avg / p95) | 5.1 / 12.6 ms | 2.9 / 4.4 ms |
| worst single tick | 38.5 ms | 30.4 ms |
| allocations per second | 1.29 MB | 0.76 MB |

## Restart scenario (101 saved devastated chunks, no seeds, speed 1, 40 s)

| metric | 1.4.4 | 1.5.0 |
|---|---|---|
| mod time per second (avg / p95) | 11.1 / 34.7 ms | 8.5 / 29.7 ms |
| worst single tick | 56.9 ms | 59.8 ms |
| allocations per second | 3.19 MB | 0.92 MB |

On this world the on-load frontier rebuild was never the dominant cost in either build
(the worst tick is the same in both); the difference is that 1.5.0 spreads that rebuild
over several ticks within a 12 ms budget instead of doing every loaded chunk in one tick.

## Compare within one session only

Machine load moved the same 1.4.4 build from 108 ms to 375 ms of mod time per second
between a morning and an afternoon run (Zoom and other services active later). Always
rerun the baseline next to the candidate; only ratios from adjacent runs mean anything.
Afternoon pair, identical conditions: 1.5.0 final vs 1.4.4 = 0.44x mod time, 0.38x p95,
0.52x worst tick, 0.55x CPU, 0.18x allocations, throughput +3%.

## Sea chunk churn

Before the frontier reach fixes, the ocean-heavy seed set produced stuck-chunk warnings
and unrepairable chunks within one 150 s run (rusted sea chunks top out just under the
1000-block shortcut and every builder counted the unreachable seabed as work). After the
fixes: zero stuck, zero unrepairable across four consecutive runs, and with debug logging
on, no thorough scan even fires during the run.
