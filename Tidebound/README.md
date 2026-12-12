# Tidebound · co-op harbour

[**Download for Windows x64**](https://github.com/avinir-nikolaev/orchard-drift/releases/tag/tidebound-v1.0.0) · [Controls](Quickstart.txt) · [Raw data](comparison.csv) · [Per-run metrics](runs.md)

![Tidebound Windows player showing both boats and eight trading stations](frame.png)

Two players race the tide to deliver fruit. The red and white skiffs share one warehouse, one timer and a chain multiplier. Send both boats to the same ripe beacon and only one gets the cargo. Visit separate stations to stock up for the next order.

## Play a round

Extract the full archive and start `Tidebound.exe`. Lagoon starts in shared-keyboard mode. A second player is optional. Press **R** to restart or **Tab** to switch routes.

| Crew | Sail | Load or deliver |
| --- | --- | --- |
| Red | A / D | E |
| White | Left / Right | Space |

On Lagoon, try **D → E → A → E** on the red boat with a short pause between commands. Pick up a red apple, return to the white dock and unload. A lime beacon supplies pears and a purple beacon supplies plums. A dim beacon is regrowing, and a black beacon is closed during a storm.

- **Lagoon** asks for eight orders in 120 seconds. **Gale** rearranges the piers and asks for twelve in 90 seconds.
- Either dock accepts any fruit. Unrequested fruit stays in the warehouse until its order comes up.
- Consecutive orders earn up to 5× points. A missed deadline breaks the chain. Both skiffs move faster after the third successful order.
- A storm closes one station for the last five seconds of each 15-second cycle. Both players can plan around it.

### Two processes

Press **H** to host and **J** in a second instance on the same machine. Switch to local play with **L**. For separate PCs, follow the [private IPv4 instructions](Quickstart.txt). Only use trusted networks. This prototype has one guest slot and no authentication, encryption, public relay or matchmaking. Host and guest were verified on the same PC over TCP loopback. Separate physical machines were not tested.

## Architecture

```mermaid
flowchart LR
  Routes[Local Addressables] --> Rules[Route rules]
  Rules --> Host[Host simulation at 20 Hz]
  Keyboard[Red input] --> Host
  Guest[White input] -->|one-byte intent| Host
  Host -->|state snapshot| Client[Guest view]
  Host --> View[Host view]
  School[ECS density grid] --> Fish[Instanced fish]
```

- [Voyage](../Assets/Core/Voyage.cs) owns cargo, score, timing, alternating contested pickups and round outcomes. It has no Unity dependency.
- [HarbourLink](../Assets/HarbourLink.cs) sends commands to the host and bounded, length-prefixed snapshots back. The host alone advances contracts. A missing guest pauses the host. Rejoining uses the latest host state. This design favours simplicity over latency hiding.
- [Tidebound](../Assets/Tidebound.cs) loads two JSON assets from local Addressables bundles, validates them, releases the handles and connects the authored scene to the simulation. No content server is required.
- [Shoal](../Assets/Shoal.cs) runs a dedicated Entities world. A single job counts neighbours from a read-only snapshot and advances 2,048 swimmers. Every fourth swimmer is drawn as an instance whose size responds to local density. The school is cosmetic and independent of authoritative scoring.
- [TideBuilder](../Assets/Editor/TideBuilder.cs) contains editor-only authoring and build methods. The [saved scene](../Assets/Tidebound.unity) already includes the camera and HUD.

## Before and after

![Measured grid versus all-pairs comparison](results.svg)

| Pooled metric | All pairs | Spatial grid |
| --- | ---: | ---: |
| ECS median | 21.566 ms | 0.437 ms |
| ECS P95 | 23.666 ms | 0.578 ms |
| Median including offscreen render | 24.675 ms | 2.121 ms |
| P95 including offscreen render | 27.574 ms | 4.006 ms |
| Peak Unity allocated memory | 268.220 MiB | 268.157 MiB |

The baseline visits all 2,048 swimmers for every query. The grid buckets swimmers into 32 × 32 cells, each one search radius wide. A swimmer can only have neighbours in its own cell or the eight adjacent cells. Both variants use the same exact integer distance test. A dense cluster in a single cell can still degrade to quadratic work.

**Scope.** The 49.33× ratio applies to median ECS time for this seed on this machine. The memory difference was negligible. The grid also improved render-inclusive timings, with visible variation between runs. These measurements do not predict display FPS or network latency.

**Protocol.** Windows x64, Unity 6000.6.3f1, Core i5-13400F, RTX 3060, Direct3D 12, 1280 × 720 offscreen. Same player, fixed seed, single job, fixed camera and idle game state. Six runs in AB–BA–AB order, each with 40 warmup and 240 timed steps. A is all pairs and B is grid. ECS timing includes the query snapshot, neighbour search, motion and component writeback. The inclusive timer also covers presentation, explicit render and synchronous pixel readback. It excludes display presentation, test assertions and file writes. Peak memory samples come from Unity's allocation counter in the same process. P95 uses nearest rank.

**Correctness.** The runner compared all 2,048 per-entity counts on all 280 steps in runs two through six against run one. All 2,867,200 comparisons matched. The network smoke test started two Windows processes, loaded both Addressables routes and exercised four accepted actions per player. Both reported 100 points and one apple in storage. The [simulation checks](../Checks~/VoyageChecks.cs) also replay 64 seeded rounds across the two shipped routes.

## Reproduce

1. Open the repository root in Unity 6000.6.3f1. Allow Package Manager to resolve the locked dependencies. Select Windows x64. Open `Assets/Tidebound.unity` for Play mode. The original solo game remains in `Assets/Drift.unity`.
2. Close the editor and run the following from the repository root in PowerShell. Adjust the editor path for your installation. Build output goes into the sibling `tide-player` directory. The verifier replaces local CSV and frame captures.

```powershell
dotnet run --project Checks~ -c Release
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe'
& $unity -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -executeMethod TideBuilder.Player -logFile "$PWD/Logs/build.log" | Out-Null
pwsh -File Tidebound/verify.ps1
python Tidebound/report.py
```

[Player benchmark](../Assets/ShoalTrial.cs) · [Verification script](verify.ps1) · [Chart generator](report.py)

GitHub Actions runs the .NET simulation checks. The graphics and loopback tests require the standalone Windows player.
