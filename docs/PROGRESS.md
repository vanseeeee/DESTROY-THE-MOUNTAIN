# Development progress

## Stage 1 — started
- [x] Repository initialized; Unity 6.6 / URP package manifest added.
- [x] Code for a first-person movement prototype.
- [x] Density-based, chunked destructible mountain with smooth surface extraction (marching tetrahedra).
- [x] Runtime mesh and collider regeneration, local dig operations.
- [x] Unity Editor menu command for generating a test scene.
- [ ] Unity Editor compilation and Play Mode verification (must run locally).
- [ ] Review the pickaxe, animation, lighting and impact effects in Play Mode.
- [ ] Profiling and async chunk regeneration.
- [ ] Multiplayer prototype and save/load.

## Known limitations
- Main-thread generation and collider rebuilding; expect noticeable spikes at scale.
- Temporary unoptimized mesh with duplicated vertices. No terrain LOD or persistence yet.
- No network replication, despite host-friendly command format.
- Uses the new Input System. See README for first-run URP setup.
- Keep mountain transform unrotated at unit scale for this first test.
- Terrain's top and sides are meshed, but floor is represented by a flat section of the valley collision mesh. Trees and grass are visual only.
- Full project has not been compiled or run in Unity by ChatGPT.

## Stage 1 — ridgeline iteration
- [x] Three overlapping peaks, rounded foothills, slope tint and rock strata in world space.
- [x] Shared bounded density grid with a gradient halo. Default 83 × 63 × 83 floats (~1.66 MiB). Keep dimensions, spacing and seed fixed at runtime.
- [x] Skip uniform cells and reuse tetrahedron scratch arrays. Neighbor chunks refresh normals when edits reach the gradient stencil.
- [x] Added Play Mode tunnel check. Pending execution in Unity, along with shader import and visual review.
- [x] Temporary .NET 8 harness with substitute vector, noise and mesh APIs verified empty outer edges, eight rebuilds at a chunk corner and a continuous tunnel after 28 digs. No Unity timing or physics conclusions.

### Multiplayer direction
Keep marching tetrahedra provisional. The host should validate reach and tool cooldown, assign a sequence number and broadcast accepted DigCommands in order. A joining client needs grid settings, seed, generator version, a snapshot of changed sample values and commands after the snapshot sequence. Compare chunk checksums and repair mismatches from host samples because floating point and noise may differ across platforms. The mesh and collider remain local derivatives. None of the transport, snapshot or validation logic ships in this iteration.

## Stage 1 — valley and pickaxe feedback
- [x] Editor tool creates a URP profile if needed, a rolling valley floor, trail, clustered fir meshes, wind-driven grass and a sky with moving clouds. Regenerate the scene to apply.
- [x] Broader linear density band on steep cliffs, quieter rock bands, gravel under the mountain. Plants stay outside the default footprint.
- [x] Pickaxe wind-up, contact-only camera impulse (Impact Motion = 0 disables it), debris, dust and three original synthesized mono impacts. Checked WAV duration, format and peak levels.
- [x] Off-engine geometry checks with substitute noise passed on the updated mesh. Checked triangle area, upward ground winding, plant clearance, chunk-corner rebuilds and a through tunnel. [Preview renders](previews/README.md) use approximate shading.
- [ ] Run both editor checks, reopen the saved scene, verify vegetation sub-assets, audio, shader variants and F9 capture in Unity 6000.6.0f1. Profile dig spikes in a Windows player before increasing mountain resolution.
