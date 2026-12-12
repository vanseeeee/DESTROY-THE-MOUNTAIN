# DESTROY THE MOUNTAIN

Unity 6.6 (6000.6.x) prototype for a first-person, fully destructible mountain game.

## Bootstrap
1. Open the clone with Unity 6000.6.0f1. Let Package Manager finish. Enable Input System Package (New) or Both in Player settings and restart if prompted.
2. Select **Tools > Destroy the Mountain > Create Prototype Scene**. With no active pipeline, this creates a Universal Renderer, a URP asset and sets it as the project default. Existing URP settings stay in place. **Create a fresh scene for this revision** to wire up the player, local saves and prepared terrain. The editor generates the valley, height map and base meshes in Assets/Scenes. This can take time and disk space. Reuse this scene on subsequent runs.
3. Run **Tools > Destroy the Mountain > Test valley geometry** to check winding, triangles and the excavation footprint. Press Play in the new scene. F9 in the Game view requests a PNG in the project's Screenshots folder.
4. Optional in Play Mode: **Tools > Destroy the Mountain > Test tunnel (Play Mode)**. Check Console for initial collision, a clear path after excavation and elapsed time. This stress test builds a second mountain and runs 451 digs in one frame. Expect a pause.

Controls: WASD move, mouse look, Shift sprint, Space jump, left mouse button dig, Escape unlock pointer, left click lock pointer again.

## Local excavation saves

New prototype scenes restore the mountain automatically on Play. F5 saves changed rock immediately. Autosave runs every 60 seconds and when leaving Play Mode. The bottom-left readout includes restored excavation volume. Player position, settings and future economy data are outside this first save format.

Each seed shares one slot across scenes in the same project. Files live under `Application.persistentDataPath` as `mountain-42.dtm` for the default seed. The previous revision is kept as `.dtm.bak`. If loading fails, saving is disabled for that session and the game attempts to open the backup. To recover, exit Play Mode, move the damaged file aside and copy the backup to the original name. For a fresh world move both files aside while stopped.

To check the round trip, dig a tunnel, note the volume, press F5, then stop and restart Play Mode. Compare the readout and entrance. The temporary tunnel stress test is isolated from the save slot.

## Prototype design
- Density-field terrain is split into chunks; each dig changes local samples and regenerates nearby surface meshes and mesh colliders.
- Surface nets extract shared vertices from a 1008 × 612 × 1008 m field. The initial height map is sampled at 1.5 m intervals. Signed 24³ pages store local changes, including caves and overhangs.
- Dig commands use world-space center and radius, enabling later authoritative host replay. Local implementation only; **networking is not included**.
- The first-person pickaxe is the only equipment implemented. Completion time is not balanced. The initial surface is baked when the editor creates the scene. Chunk object creation, save replay, dig updates and collider cooking still run on the main thread.

## Status
See `docs/PROGRESS.md` for implementation state and known limitations.

## Preview
[Offline geometry renders](docs/previews/README.md) show the trail, valley, tunnel and a fixed-camera sequence of fresh cuts. The temporary renderer approximates noise and lighting. Unity captures are pending.
