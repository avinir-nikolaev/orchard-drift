# Orchard Drift

[**Play the WebGL build**](https://avinir-nikolaev.github.io/orchard-drift/) · [Frame timings and memory](Bench/) · [Growth model](Assets/Core/Orchard.cs)

A tiny 3D orchard on a tidal island. Pick ripe fruit, rotate around the windmill and come back later to see the trees grow. A full season takes 90 seconds.

![Time-lapse of six apple trees growing in the Unity scene](Docs~/growth.gif)

*Unity scene capture with a simulated clock. The preview compresses 90 seconds of growth into five seconds.*

| Input | Action |
| --- | --- |
| Click the left half or press Space | Harvest ripe trees |
| Click the right half or press T | Add 30 seconds of simulated growth |
| Drag horizontally | Orbit the island |

Harvest a tree, close the tab and reopen it after 90 seconds in the same browser profile. A returning player sees the elapsed time. Progress uses local storage and can be lost if site data is cleared.

## Dependency injection

[Island](Assets/Island.cs) is the composition root. It connects the scene to a plain C# simulation through constructor injection. The same simulation runs in three environments.

| Consumer | Clock | Storage |
| --- | --- | --- |
| Player | UTC seconds | JSON in PlayerPrefs |
| Editor capture | Scripted clock | Fresh orchard, no writes |
| [Tests](Checks~/Program.cs) | Controllable fake | Snapshot copies in memory |

Each tree stops growing when ripe. Harvesting resets only those trees. Forward clock jumps contribute at most eight hours per update, with growth capped at one season. Rolling the clock back pauses growth until the previous timestamp is reached. Local saves assume a trusted player. Invalid snapshots are rejected.

The [scene](Assets/Drift.unity) contains the camera, labels, foliage, sails and boats. The [coast shader](Assets/Coast.shader) combines a depth-like colour gradient, wave interference and a shoreline band. Runtime code updates the authored objects.

## Performance

![Measured Windows Player throughput and memory](Bench/results.svg)

The benchmark renders into a texture with synchronous GPU readback. It measures throughput without display presentation. See the [method and raw data](Bench/) before comparing results.

## Run locally

Open the repository with Unity 6000.6.3f1, open `Assets/Drift.unity` and press Play. No scene generation step is required. Run `dotnet run --project Checks~ -c Release` with .NET 10 to check clock rollback, persistence, preview isolation, harvest and invalid snapshots.

[Avinir Nikolaev](https://github.com/avinir-nikolaev) · [More projects](https://avinir-nikolaev-unity.devotedfluke8.chatgpt.site/)
