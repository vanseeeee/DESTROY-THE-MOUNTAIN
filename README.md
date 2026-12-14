# DESTROY THE MOUNTAIN

Unity 6.6 (6000.6.x) prototype for a first-person, fully destructible mountain game.

## как запустить

1. скачай [zip ветки prototype/ridgeline](https://github.com/vanseeeee/DESTROY-THE-MOUNTAIN/archive/refs/heads/prototype/ridgeline.zip) и распакуй. в Unity Hub добавь папку с Assets, Packages и ProjectSettings. открой в Unity 6000.6.0f1.
2. дождись импорта. если редактор предложит включить новый ввод, согласись и перезапусти его. вручную это **Edit → Project Settings → Player → Other Settings → Active Input Handling → Both**.
3. нажми **Tools → Destroy the Mountain → Play Prototype**. при первом запуске редактор создаст сцену и подготовит гору. это может занять время. в главном меню нажми Enter.
4. для отдельной игры выйди из Play Mode и нажми **Tools → Destroy the Mountain → Build Windows x64**. нужен модуль сборки под Windows. при успехе откроется папка с файлом `Builds/Windows-<дата-время>/DestroyTheMountain.exe`. для переноса на другой компьютер копируй всю папку сборки.

в архиве с исходниками готового exe нет. если команды не появились после импорта, открой **Window → General → Console** и проверь первую красную ошибку.

## Bootstrap and checks

1. Open the clone with Unity 6000.6.0f1. Let Package Manager finish. Enable Input System Package (New) or Both in Player settings and restart if prompted.
2. **Play Prototype** and **Build Windows x64** use the open prototype or reopen the last generated scene by GUID. With neither available they create one. **Create Prototype Scene** explicitly regenerates the scene and baked assets under Assets/Scenes with unique paths. With no active pipeline the generator creates and selects a URP asset. Windows builds include only the selected prototype and leave the build profile scene list unchanged.
3. Run **Tools > Destroy the Mountain > Test valley geometry** to check winding, triangles and the excavation footprint. Press Play in the new scene and select Играть or Продолжить (Enter) before running Play Mode tests. F9 in the Game view requests a PNG in the project's Screenshots folder.
4. For a temporary mountain with no save slot, use **Tools > Destroy the Mountain > Test mining and trade (Play Mode)**. This checks repeated hits, capacity, sale, a pickaxe upgrade and a strike on an actual crystal facet.
5. Optional in Play Mode: **Tools > Destroy the Mountain > Test tunnel (Play Mode)**. Check Console for initial collision, a clear path after excavation and elapsed time. This stress test builds a second mountain and runs 451 digs in one frame. Expect a pause.

Controls include WASD move, mouse look, Shift sprint, Space jump, left mouse button dig, Escape pause or resume. Escape closes an open inventory first.

## Title screen and pause

Regenerate once with **Tools > Destroy the Mountain > Create Prototype Scene** to wire the [title screen](docs/previews/README.md). Older scenes keep direct entry. The camera orbits the live terrain while the collision observer stays at spawn. A restored world shows Продолжить with the excavated percentage. Loading a backup displays a read-only warning. There is no destructive reset. Кооператив is a disabled development label.

Press Esc on foot or while driving to pause. Настройки adjusts volume, mouse sensitivity on foot and in the cab, gameplay FOV and title camera motion. Готово or Esc returns to the previous menu and stores preferences locally. Enter resumes play. Выйти из игры stops Play Mode in the editor and quits the standalone player.

## Trailhead scenery

Regenerate the prototype scene once to bake the layered trees, wind-driven lupines and gravel along the [trail to the station](docs/previews/README.md). The Strata shader adds weathering, sediment bands and a lower snow line without changing the saved density field. The tool bar alone works in existing station scenes. Ground and shop retain mesh collision. Decorative plants and stones are visual only and grouped by tile. Grass vertex alpha controls wind from fixed roots through flexible midpoints to tips. Use **Test valley geometry** to check the baked data. Check grass movement, soft shadows and frame time in Unity with the active URP quality settings.

## Hand tools

New worlds start with the pickaxe. At the station press E and click **Инструменты**. Buy the jackhammer for 950 coins, then the auger for 4,800. Both prices are editable on Destructible Mountain → Balance. Purchases equip immediately. The wheel skips locked tools. Existing station scenes work without regeneration. Hold the left mouse button to work. Scroll in either direction or use the number keys outside the inventory. Opening the panel cancels the pending strike and stops motor audio.

| Slot | Tool | Base behavior |
| --- | --- | --- |
| 1 | Pickaxe | Contact at 55% of the 0.27 s swing |
| 2 | Jackhammer | 0.16 s period, 16% wider radius and 20% higher strength |
| 3 | Hand auger | 0.115 s period, 28% wider radius, 40% higher strength and 0.72 m forward offset |

The existing radius, strength and speed upgrades apply to all three. The bottom-center toolbar shows the three tools above their number keys. The raised mint slot marks the active tool. **Tools > Destroy the Mountain > Test hand tools** checks generated geometry, resources, timing and selection. In Play Mode, try switching mid-swing, approaching a wall, releasing the mouse and opening the station while a motor is running.

## Mining and trade

Create a fresh prototype scene for the station, new HUD and inventory. Older scenes without a station retain unrestricted digging. Follow the path toward the mountain. The counter with crossed picks and a yellow flag is on the right, near (5, 1, -444).

| Input | Action |
| --- | --- |
| Tab | Inspect the backpack anywhere |
| E | Open or close trade within 5.5 m of the counter |
| R | Sell the entire pack in the station panel |
| 1 / 2 / 3 | Buy an upgrade on Улучшения, or buy/equip a tool on Инструменты |
| Esc | Close the panel |
| F5 | Save terrain, money, cargo, upgrades and tools |

Click an illustrated card at the station or use its number key. The card briefly displays the purchased item and its total stats, then previews the next tier. Prices, sale totals and balances show the amount followed by a coin. The inventory, equipment and coin artwork live in `Assets/Resources/Station`.

Look for single glowing crystals on the slopes and freshly dug walls. Aim at any visible facet within 5 m. The green reticle shows the mineral and its sale price per unit. A strike applies the normal mining operation at the base and emits fragments at the contact point. The notification lists the amount of the targeted mineral and the total yield for this strike. Each pocket can display one marker per mineral per chunk. Only the terrain has collision. Rare shallow samples now yield iron or gold. Diamond and purple crystal still require depth.

MountainBake v4 caches terrain, surface outcrops and their targeting data. A scene with an older cache builds both at runtime until you use **Tools > Destroy the Mountain > Create Prototype Scene** to prepare a new scene. This can slow down startup in older scenes. Excavation saves and the existing inventory remain compatible. Newly exposed ore is reconstructed from the edited field and seed.

One newly emptied solid sample grants one inventory unit. At pack levels 0–2, a swing that would exceed capacity is rejected before changing the terrain. At level 3, a strike filling or exceeding capacity automatically sells the entire load including that strike at full station prices. Partial loads can still be sold at the counter. This works in existing saves without a format change. Higher overburden unlocks richer ore. Inspect **Destructible Mountain → Balance** to adjust the seven sale prices, initial pack size and three price lists. Default pack capacity is 180. Each upgrade track has three levels. A head level adds 22% of base radius and 25% of base strength, a speed level adds 40% of base swing frequency, and a pack level doubles capacity.

| Upgrade | Level 1 | Level 2 | Level 3 |
| --- | ---: | ---: | ---: |
| Head | 240 | 4,600 | 32,000 |
| Speed | 180 | 3,200 | 24,000 |
| Pack | 160 | 1,250 | 5,400 |

These are defaults for newly generated scenes. Existing scenes retain serialized prices. To adopt these prices, update the three cost arrays under Balance or generate a new prototype scene. Save files track levels independently of prices.

## Drill crawler

Generate a new scene once with **Tools > Destroy the Mountain > Create Prototype Scene**. The drive-through garage is to the left of the shop at (-10, 0, -440). Owning the hand auger and the level 3 backpack unlocks the crawler. There is no separate fee. See [garage, cutter and cabin previews](docs/previews/README.md).

| Input | Action |
| --- | --- |
| F near the chassis | Board or dismount. Leave space on either side or behind the crawler. |
| W / S and A / D | Drive and steer. Mouse movement looks around the cab. |
| Space | Brake in the cab |
| 1 / 2 / 3 in cab | Mechanical cutter / laser at 0.1% removed / annihilator at 1% |
| Hold left mouse | Drill straight ahead or aim a powered module with the camera at rock within 32 m |
| Q on foot | With crawler unlocked, aim at rock within 18 m to launch one of two automatic drills |
| L | Toggle forward work lights. They follow the chassis while looking around. |
| Hold H | Show driving controls after the six-second hint disappears. |
| Hold G for two seconds in the seat | Return with the crawler to the garage if stuck. |
| G on foot by the empty garage | Recall a distant crawler. Stand clear of the parking spot. |

Regenerate an older crawler scene once to install the new cockpit. The center display reads horizontal speed in km/h. The left needle tracks cutter spin and the right needle tracks backpack fill. The track levers show driver input. Holding G shows the return countdown above the windshield.

Regenerate the scene to fit the telescoping spindle. Hold left mouse in slot 1 to extend the cutter from 4.64 to 6.05 m ahead of the chassis center. The module bar shows extension. The head retracts after contact and advances again while held. Older scenes keep a fixed head until regenerated. Test crawler geometry checks tip reach and rod overlap.

The cutter feeds 11 m radius operations through the same inventory, automatic sale and excavation journal as hand tools. The capsule controller approximates the chassis. The visual nose can overlap rock. Both tracks animate in one mesh. Four ground probes tilt the visual frame. Multiplayer vehicle control is pending.

Regenerate once to install the spiral cutter, moving belts, interchangeable modules and automatic drills. The laser makes 13 m cuts every 0.32 s and the annihilator makes 26 m cuts every 1.65 s. Automatic drills run up to 16 cuts along the launch direction and stop after three consecutive misses. DTM4 retains the resulting cuts and earnings. The selected module and jobs in flight reset on load.

Run **Test crawler geometry** and **Test hand tools** from the project menu. In Play Mode check boarding, the garage exit, drilling against a slope, full-pack payout and dismounting in a confined space. Save, relaunch and check the parked position, then recall it from the garage.

## Local excavation saves

New prototype scenes restore the mountain automatically on Play. F5 saves excavation and trade changes together. Autosave runs every 60 seconds and when leaving Play Mode. The upper-right readout shows excavated volume and mountain completion. DTM4 adds the parked crawler position and heading. Players load on foot. DTM3 includes tool ownership and selection. DTM2 retains backpack, money and upgrades. DTM1 retains excavations with empty cargo. Both older formats keep all three tools unlocked and select the pickaxe. DTM1–3 saves start the crawler at the garage. Older builds cannot read DTM4. Player position is not persisted. Menu preferences are stored separately in PlayerPrefs.

Each seed shares one slot across scenes in the same project. Files live under `Application.persistentDataPath` as `mountain-42.dtm` for the default seed. The previous revision is kept as `.dtm.bak`. If loading fails, saving is disabled for that session and the game attempts to open the backup. To recover, exit Play Mode, move the damaged file aside and copy the backup to the original name. For a fresh world move both files aside while stopped.

To check the round trip, dig a tunnel, note the volume, press F5, then stop and restart Play Mode. Compare the readout and entrance. The temporary tunnel stress test is isolated from the save slot.

## Prototype design
- Density-field terrain is split into chunks; each dig changes local samples and regenerates nearby surface meshes and mesh colliders.
- Surface nets extract shared vertices from a 1008 × 612 × 1008 m field. The initial height map is sampled at 1.5 m intervals. Signed 24³ pages store local changes, including caves and overhangs.
- Dig commands use world-space center and radius, enabling later authoritative host replay. Local implementation only; **networking is not included**.
- Three handheld tools and a piloted crawler use the same local mining and save path. Two automatic drills can also mine locally. Completion time is not balanced. The initial surface is baked when the editor creates the scene. Chunk object creation, save replay, dig updates and collider cooking still run on the main thread.

## Status
See `docs/PROGRESS.md` for implementation state and known limitations.

## Preview
[Hand tool motion and sound preview](docs/previews/tools.mp4) · [Offline geometry renders](docs/previews/README.md) show the depot, trading panel, ore, valley and fixed-camera sequence of fresh cuts. The temporary renderer approximates noise and lighting. Unity captures are pending.
