# DESTROY THE MOUNTAIN

Unity 6.6 (6000.6.x) prototype for a first-person, fully destructible mountain game.

For the latest playable version with LAN co-op, [download prototype/ridgeline](https://github.com/vanseeeee/DESTROY-THE-MOUNTAIN/archive/refs/heads/prototype/ridgeline.zip) and follow its README. The instructions below cover the early single-player prototype on main.

## Bootstrap
1. In Unity Hub, create a **Universal 3D (URP)** project using Unity 6.6.
2. Copy this repository's `Assets` and `Packages` contents into the project (or clone this repository and open it in Unity Hub).
3. Once scripts compile, select **Tools > Destroy the Mountain > Create Prototype Scene**.
4. Open `Assets/Scenes/Prototype.unity` and press Play.

Controls: WASD move, mouse look, Shift sprint, Space jump, left mouse button dig, Escape unlock pointer, left click lock pointer again.

## Prototype design
- Density-field terrain is split into chunks; each dig changes local samples and regenerates nearby surface meshes and mesh colliders.
- Marching tetrahedra is used for the *initial proof of concept*: smooth isosurface, no per-voxel GameObjects, no third-party plugin. Compare against Burst/Jobs marching cubes before shipping.
- Dig commands use world-space center and radius, enabling later authoritative host replay. Local implementation only; **networking is not included**.
- Small test dimensions are intentional for editor iteration. Expand only after profiling.

## Status
See `docs/PROGRESS.md` for implementation state and known limitations.
