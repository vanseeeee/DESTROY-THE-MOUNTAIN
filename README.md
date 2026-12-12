# DESTROY THE MOUNTAIN

Unity 6.6 (6000.6.x) prototype for a first-person, fully destructible mountain game.

## Bootstrap
1. Open the clone with Unity 6000.6.0f1. Let Package Manager finish. Enable Input System Package (New) or Both in Player settings and restart if prompted.
2. For a fresh clone create a URP asset with a Universal Renderer (Assets > Create > Rendering). Assign it in Project Settings > Graphics as the default render pipeline. Check for Quality overrides and enable main light shadows.
3. Select **Tools > Destroy the Mountain > Create Prototype Scene**. Each run saves a new scene in Assets/Scenes. Press Play in the newly created scene.
4. Optional in Play Mode: **Tools > Destroy the Mountain > Test tunnel (Play Mode)**. Check Console for initial collision, a clear path after excavation and elapsed time. This stress test runs all digs in one frame.

Controls: WASD move, mouse look, Shift sprint, Space jump, left mouse button dig, Escape unlock pointer, left click lock pointer again.

## Prototype design
- Density-field terrain is split into chunks; each dig changes local samples and regenerates nearby surface meshes and mesh colliders.
- Marching tetrahedra is used for the *initial proof of concept*: smooth isosurface, no per-voxel GameObjects, no third-party plugin. Compare against Burst/Jobs marching cubes before shipping.
- Dig commands use world-space center and radius, enabling later authoritative host replay. Local implementation only; **networking is not included**.
- Small test dimensions are intentional for editor iteration. Expand only after profiling.

## Status
See `docs/PROGRESS.md` for implementation state and known limitations.
