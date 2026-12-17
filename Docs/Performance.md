# Performance runs

Build the Debug solution first. Set `GODOT` to the executable for Godot 4.8 .NET and run from the repository root.

```sh
dotnet build Riplax.sln
for n in 10 50 100
do
    "$GODOT" --headless --path . --fixed-fps 60 Tests/Performance.tscn -- "$n"
done
```

## Local sample

Apple M5, macOS, Godot 4.8 stable .NET, .NET SDK 10.0.100, Debug assembly. Each row is one run in a fresh process. The demo starts with three actors and adds a mix of ground patrols and flyers up to the stated total. The player remains stationary with extra health. Gizmos are off.

| Enemies | Mean interval | 95th percentile | Main-thread managed bytes per interval |
|---:|---:|---:|---:|
| 10 | 0.251 ms | 0.297 ms | 1,283 |
| 50 | 1.644 ms | 1.909 ms | 12,863 |
| 100 | 3.946 ms | 4.669 ms | 32,653 |

[Performance.cs](../Tests/Performance.cs) warms up for 120 physics frames and measures 600 successive wall-clock intervals between physics callbacks. Fixed FPS sets the simulation step. The timings include headless engine work, physics, navigation, animations, scripts and scheduling. Managed bytes use `GC.GetAllocatedBytesForCurrentThread()` and exclude native and worker allocations. The harness does not isolate AI time or measure rendering, GPU cost, battery life or Steam Deck performance.

## A* check

[Tests.cs](../Tests/Tests.cs) repeats a route 100 times through an 18 × 4 × 18 grid after one warm-up. The initial 3D port took 211,205 microseconds and allocated 4,707,200 managed bytes. The first run with the corrected priority queue, cost relaxation, corner checks and reused path took 65,505 microseconds with zero measured managed bytes. These are individual runs. The cost and corner rules also changed, so the searches can visit different nodes.

Re-run these checks on the target device and representative levels. Avoidance density, cell count, path length, CPU load and actor state can all affect the result.
