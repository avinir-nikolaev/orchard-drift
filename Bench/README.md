# Orchard Drift · render benchmark

![Throughput and working set charts](results.svg)

Unity 6000.6.3f1, Windows standalone release, GeForce RTX 3060, Intel Core i5-13400F. One run per resolution on a shared desktop. Background activity, graphics drivers and the saved orchard state can vary. The measurements are descriptive, with no claim of a statistically significant difference.

| Target | Throughput | P95 frame | Peak Unity allocations | Peak process working set |
| --- | ---: | ---: | ---: | ---: |
| [1280 × 720](720.csv) | 1,656 FPS | 0.927 ms | 180.06 MiB | [363.75 MiB](720-memory.csv) |
| [1920 × 1080](1080.csv) | 1,237 FPS | 1.143 ms | 180.00 MiB | [364.11 MiB](1080-memory.csv) |

## Method

[Trial.cs](../Assets/Trial.cs) renders the authored camera into a 24-bit depth render target. After 180 warmup frames the camera completes a 900-frame orbit with VSync off. Each sample includes the game loop, explicit render and one synchronous pixel readback. A final screenshot is written outside the timed interval. [Inspect the rendered frame](frame.png).

Throughput is 1000 divided by mean frame time in milliseconds. P95 uses nearest rank. These rates exclude display presentation and describe an offscreen desktop workload. They do not predict browser or mobile FPS.

Unity allocation samples use `Profiler.GetTotalAllocatedMemoryLong` during the measured interval. Working set samples use Windows `WorkingSet64` at roughly 50 ms intervals across the entire process, including startup and screenshot capture. The counters overlap and must not be added. Sampled peaks can miss short spikes.

## Reproduce

1. Use the Windows build target. Run Unity with `-batchmode -quit -projectPath <checkout> -buildTarget Win64 -executeMethod BuildIsland.Player`.
2. From the repository root run `pwsh -File Bench/run.ps1` to launch the sibling `native/Drift.exe` twice. This replaces the local CSV and hardware records.
3. Run `python Bench/report.py` to regenerate the SVG and print the new results. The checked-in table records the original run.

The chart uses fixed scales for direct comparison. If a faster system exceeds the FPS scale, adjust the bounds in the report script.
