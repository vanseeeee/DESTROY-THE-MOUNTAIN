# DESTROY THE MOUNTAIN

Unity 6.6 (6000.6.x) prototype for a first-person, fully destructible mountain game.

## Bootstrap
1. Open the clone with Unity 6000.6.0f1. Let Package Manager finish. Enable Input System Package (New) or Both in Player settings and restart if prompted.
2. Select **Tools > Destroy the Mountain > Create Prototype Scene**. With no active pipeline, this creates a Universal Renderer, a URP asset and sets it as the project default. Existing URP settings stay in place. Each run saves a new scene and a baked valley asset in Assets/Scenes. **Generate a new scene after updating from the small prototype.** Its old spawn and ground no longer fit the mountain.
3. Run **Tools > Destroy the Mountain > Test valley geometry** to check winding, triangles and the excavation footprint. Press Play in the new scene. F9 in the Game view requests a PNG in the project's Screenshots folder.
4. Optional in Play Mode: **Tools > Destroy the Mountain > Test tunnel (Play Mode)**. Check Console for initial collision, a clear path after excavation and elapsed time. This stress test builds a second mountain and runs 451 digs in one frame. Expect a pause.

Controls: WASD move, mouse look, Shift sprint, Space jump, left mouse button dig, Escape unlock pointer, left click lock pointer again.

## Prototype design
- Density-field terrain is split into chunks; each dig changes local samples and regenerates nearby surface meshes and mesh colliders.
- Surface nets extract shared vertices from a 1008 × 612 × 1008 m field. The initial height map is sampled at 1.5 m intervals. Signed 24³ pages store local changes, including caves and overhangs.
- Dig commands use world-space center and radius, enabling later authoritative host replay. Local implementation only; **networking is not included**.
- The first-person pickaxe is the only equipment implemented. Completion time is not balanced. Generation and collider cooking are synchronous.

## Status
See `docs/PROGRESS.md` for implementation state and known limitations.

## Preview
[Offline geometry renders](docs/previews/README.md) show the trail, valley and tunnel. The temporary renderer approximates noise and lighting. Unity captures are pending.
