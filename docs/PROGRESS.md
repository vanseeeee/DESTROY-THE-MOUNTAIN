# Development progress

## Stage 1 — started
- [x] Repository initialized; Unity 6.6 / URP package manifest added.
- [x] Code for a first-person movement prototype.
- [x] Density-based, chunked destructible mountain with smooth surface extraction (marching tetrahedra).
- [x] Runtime mesh and collider regeneration, local dig operations.
- [x] Unity Editor menu command for generating a test scene.
- [ ] Unity Editor compilation and Play Mode verification (must run locally).
- [ ] Visual polish, pickaxe model/animation/impact VFX.
- [ ] Profiling and async chunk regeneration.
- [ ] Multiplayer prototype and save/load.

## Known limitations
- Main-thread generation and collider rebuilding; expect noticeable spikes at scale.
- Temporary unoptimized mesh with duplicated vertices. No terrain LOD or persistence yet.
- No network replication, despite host-friendly command format.
- Prototype input uses legacy Input Manager. Under Player Settings > Active Input Handling select **Both** or **Input Manager (Old)** if needed.
- Keep mountain transform unrotated at unit scale for this first test.
- Terrain's top and sides are meshed, but floor is represented by a separate plane.
- Full project has not been compiled or run in Unity by ChatGPT; only source code has been committed.
