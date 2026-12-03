# Mist Isle Unity — Chapter One

## Current local checkpoint

Target: Unity **6.3 LTS / 6000.3.28f1**, URP **17.3.0**, Windows x64.

Open this Unity project directory in Unity Hub, then play `Assets/Scenes/CoastalCamp.unity`. The local **0.4.86** checkpoint is on `unity/design-pack-world`. Run `Builds/DesignPack/Windows-0.4.86/MistIsle.exe`, or extract `Builds/MistIsle-Unity-DesignPack-0.4.86-20261203.zip`. See [the map plan](Docs/MAP_DESIGN_EXECUTION.md) and [the chapter status](Docs/CHAPTER_ONE_STATUS.md).

The current implementation is a playable chapter prototype, not a production-complete release. It connects starter choice, six-member travel party, three active combatants, wild encounters, feeding/capture, campfire crafting, Watcher recovery/storage, XP/evolution, field-ability side paths, four seals, and the Observer's final awakening encounter.

- **Watcher** remains the camp's recovery and party-storage character. **拾光 / Shiguang** is a separate capture guide, with the approved champagne hair, goggles, yellow bow and scarf.
- The opening now starts at the arrival dock, with Watcher's welcome, Shiguang's introduction, individual companion meetings and a confirmed choice. Preparing food for a frightened stranded crab leads into a guided first feeding/capture and a return to Watcher. The companion travels with the player.
- The traveler and Shiguang use the original `pixel_people.png` artwork as 24 independent direction/animation frames. Traveler, Shiguang and Watcher share a **1.62-unit visible standing height**, measured from each facing's neutral pose rather than transparent canvas size. Each direction keeps one fixed scale and foot offset across its walk frames. Traveler/Shiguang play the authored three columns as **0 → 1 → 0 → 2**, with one `SpriteFrameAnimator.LateUpdate` animation clock. The original front/back steps are subtle and still need newly authored walking poses.
- Dialogue uses the approved high-resolution traveler and Shiguang paintings from `E:/Projects/美术设定/main_character_design_sketch.png` and `guide_character_design_sketch.png`. Their original paper backgrounds are retained as portrait cards to preserve the confirmed artwork; Watcher uses the approved repository portrait from `assets/characters/portraits/watcher_portrait.png`. These are separate from the world pixel actors. Source copies, crop coordinates and processing are recorded in `Docs/ART_IMPORT_MANIFEST.json`.
- The current world follows the supplied five-map design: M00 camp **64×48**, M01 junction **80×56**, M02 forest **96×72**, M03 two-wing ruins **112×80**, M04 lighthouse **80×64**; 16px tiles, PPU16 and one-unit cells. M01 branches freely into forest and ruins; three regional seals open the lighthouse approach. The historical eighteen-room builder remains solely for legacy regression/reference.
- Gathering has persistent real-time refresh; resting does not regenerate the economy. The camp shop buys surplus materials and sells food/capture supplies. Grass encounters can start through actual walking after the tutorial, with cooldown and breathing room; manual investigation remains available. Press **M** for the visited-region chart.
- Press **J** for companion records. Known entries show field abilities and feeding preferences. Read local signs to record habitat locations and highlight them on the chart. The partner center collection book opens the same journal.
- Shiguang teaches the first berry treat at the central campfire. After the lesson, gather berries and dew in the camp garden and press **E** at her guide desk or the drying shed to choose a bait recipe. Read the forest waterfall lookout notes to unlock spore treats, then combine one mist spore with one berry and one dew at either desk. Feeding a spore treat builds additional trust if the wild companion stays.
- A stone footpath curves from the camp's north stair to the traveler's cottage. The raised garden and the paths around the guide station share the same short grass. Sand and grass use separate point-sampled textures aligned in map space.
- Both sides of each nursery plot support planting and harvesting. Mature forest herbs can be used to tend companions traveling with you or resting at the center.
- Press **B** while exploring to browse the backpack. The campfire shows recipe outputs, ingredient icons and the amount held versus required for each ingredient.
- The western market connects to the wharf through a sand trail, loading awning and walkable deck. After the opening, the shop exchanges two shells and one resonance token for two pollen. The eastern timber banner marks the existing route out of camp.
- Tidewind's eastern ruins have a walkable masonry approach to the existing ruins crossing. The creek cache can be reached by either dry bypass. Clearing the eastern shortcut reveals a shorter stone stair and a crystal dust deposit that replenishes every 180 seconds. The lookout records both shortcuts and their bypasses on the chart.
- Past the timber bridge, the pale bank trail leads north to Glowglade and the broad slope-foot road leads east to the ruins. Read the wooden fork sign to copy both paths onto the chart. During capture preparation, the camp chart marks missing berries and dew at their real gathering locations.
- The capture lesson leads upstream along the west bank to the stranded crab, with regular high-grass interactions opening after the Watcher handoff. Glowglade's first route responds to whether a healthy root-capable companion is traveling, needs care, or resides in the companion center.
- Downstream of the spring, two cascades pass through separate rock terraces. A dry path on the east bank loops back to the north road, and reading the water-level stone records it on the chart.
- After the capture tutorial, both campfires let you add two or three portions of raw ingredients with the option to repeat an ingredient. A new combination randomly discovers a material and saves the ingredients and their quantities in the notebook. Berry glaze and tide salt unlock alternative food and capture-tool recipes. Sprout compost substitutes for one pollen and shortens forest herb growth to two minutes. The supply shop also buys all three.
- Exploration uses a fixed 5.6 orthographic camera size across map extents. Nearby landmarks gently bias the frame north. Authored reveals use their own framing and restore the exploration scale when they end or the player changes area.
- After earning three seals, the ruins chart marks the return to the north gate via the westbound ferry, with the conduit and south causeway shown while the ferry is out of service. The Tide court's rear arch frames the spillwall and a carved boat marks the ferry quay.
- Relighting the lighthouse opens the eastern return stair and lights stone lanterns from the summit down to the east turn. Continuous stonework joins the stair, the optional sea lookout, and the lower ascent. The compass chart follows the descent to the south exit.
- Coastal, forest and cliff grass use a shared point-sampled grass material with each region's palette. The unloading shelter, eastern ruin gateway, forest seal gate, Tide Temple and lighthouse lookout have individually aligned foundations or sprite sorting.
- The coastal landing uses an integrated timber ramp and wharf neck. The exposed rails and stone stair cheeks use thin collision edges, while the tread, landings, and turns stay open.
- Root bridges, water levels, conduits and the three-seal door change actual world state. M00 has a timber landing with flowing water beneath it, two wading shelves, continuous headland cliffs, stone stairs and contact shadows. M02 has the ancient grove tree, animated waterfall, stone lookout and walkable side stairs; restoring its root bridge adds a crossing while water continues flowing below. Gathering uses independent flowers/bushes, shells and crystals. M03 has a terraced Tide court, an animated northern seal gate and two optional interiors with records, harvests and discoverable charts. M04 has a white-stone colonnade, headland waterfalls and a summit ending reveal. Its live chart marks the return descent after victory. Several regional landmarks still need production work.
- M03 has a terraced tide temple forecourt, a working sluice, a crystal court built into the eastern cliffs and an inlaid bridge that rises when the conduit is powered. The southern causeway gives access to the archive in either branch order. Each guardian restores its own habitat or relay and opens a renewable gathering point.
- After both ruins trials, the two seals restore the three-arch causeway directly between the Tide and Crystal courts. The second trial briefly frames the bridge at normal exploration scale, and the chart records the new crossing. The northern route to the lighthouse still requires all three regional seals.
- The first lighthouse staircase meets a dressed stone switchback. The western branch follows warm lamps to the halfway hearth, where resting heals the party and registers the retreat checkpoint. The separate upper flight leads directly to the seal plaza.
- The tide sluice has three open stone bays, retaining walls and a walkable stair to the lowered bed. Trial valves show how direct discharge would flood the shell nursery and backflow would raise the landing waterline. Use the central diversion with a living Tide companion to expose the shell resource and power the ferry.
- The Crystal Archive has walkable entrance stairs, a west lending desk, an east specimen desk and an upper index flanked by recessed reference shelves. Read the specimen label and bring two crystal dust to the companion center for Prism Relay. Once per guardian battle, a trained companion can follow a different teammate's skill with a skill of another element in the same round to remove up to 12 extra guard.
- The Crystal Seal court has cut-stone tiers, bridge bearings and a serpent mosaic beneath the guardian. Its east-side restored prism provides renewable crystal dust, with its gathering status shown on the ruins chart after victory.
- The restored channel powers the ferry to the Tide Guardian's island. Lamps mark the occupied berth and pulse during travel. The chart follows the walk from the control station to the west quay and records the ferry's current berth. A nearby selected companion boards and rides beside the traveler. The Tide Seal opens the island's renewable shell bed.
- The Tide Seal trial telegraphs a wave that hits all deployed companions. Guarding, Harbor Ward or a successful bind can open a counterattack during the ebb. The Crystal Seal trial resists repeated elements. Alternate between elements, or defend to disperse the stored resonance and strengthen the next hit.
- M04 has cliff terraces, walkable stone stairs, a halfway recovery camp and five supply caches. Place the three regional seals at the plaza, then open the sliding shutters at the arch. The Observer moves from the fourth trial to the summit. The final victory relights the tower, grants the chapter rewards and opens the eastern return stairs.
- Rest at the M04 halfway fire to register a recovery point for an Observer defeat. The camp can also cook a single meal from one wild berry and one dew, granting experience and bond to one selected companion.
- Climb the western cloister stairs, read the old inscription and spend one crystal dust to reconnect the signal marker. Its light and chart state persist. The recovered offshore calls appear in the homecoming reply or its local copy.
- Repair the root bridge to gather renewable dew from the woodland spring. The Forest Seal opens the south return stair into the guardian court. Explore the western clearing behind the stone arch to mark its route and find the optional cache. Its restored record unlocks forest herbs at the companion center. A mature plot gives a selected companion experience and bond, with one pollen retained to sow the next crop.
- The ancient grove stands over a root-bound slate terrace with a walkable central stair. Repairing the root bridge raises a second root span west of the grove. It crosses a ravine to the waterfall lookout and lets you loop back down the original western steps. The chart marks the new connection and tracks the lookout's renewable spores.
- At the waterfall lookout, two animated drops flow through a sheltered basin and past the original west stairs. A stone terrace with a low railing is supported by the slate cliffs. The lookout record explains that its two pollen portions, together with dew, sow one herb plot once the nursery method has been learned.
- The leeward trail below the Tidewind lookout has a supply post. Bring back dew sampled on the slope for camp currency and a first-order pollen reward. Battle victories and captures display experience, bond, level gains and evolutions for each participant.
- After the first capture report, register the stone wayfinder in person in each exterior region. The tall obelisks are set on walkable terraces, with region-specific crystal illumination for registered sites. The chart returns you to the original safe foot position. The lighthouse wayfinder requires the three regional seals.
- Return travel remembers an approach position for each exit. Loading or returning checks the player's capsule footprint and safely falls back when a saved position overlaps changed terrain. Maps are composed at runtime; a persistent manual-edit/bake/reload workflow has not been implemented.
- The traveler answers an unanswered sea rescue notice; guardians test responsible restoration of roots, water and messages. Readable archive/patrol records explain the Observer's protection protocol. Earning the Forest Seal restores visible seedlings and unlocks regenerating medicinal flowers; Watcher, Shiguang and the camp notice respond to earned progress. Other regions still need distinct visible aftermath.
- Battle switching offers every reserve companion and fainted deployed slot, with an explicit action cost. Root control leaves the opponent a response window between binds; Verdant healing and damage still work during recovery.
- The eighteen collectible forms include three starters, three evolved forms and twelve wild creatures. Six newly added wild designs remain candidates awaiting art approval. The four guardians are 花冠鹿灵, 断潮蟹王, **棱晶蛇王** and 回响观测者. Per user confirmation, 棱晶蛇王 retains the previously approved crystal guardian artwork and stable `crystal-warden` id; the Observer remains the fourth trial and the same character's final phase.
- Chapter length, production animation, complete narrative pacing and final balance still need player testing. A 60–90 minute playthrough has not been established.

| Controls | Action |
|---|---|
| WASD / arrow keys | Four-direction movement |
| E | Interact with the nearest visible reachable target |
| E / Space / Enter | Advance dialogue |
| A / D or left / right, then Enter | Inspect and confirm a companion on the choice screen |
| Esc on the companion choice screen | Return to the courtyard and meet another companion |
| Tab | Party and deployment |
| B | Backpack / return to exploration |
| J | Creature journal |
| M | Visited-region map / return to exploration |
| F5 | Save |
| Esc | Close a menu / open party while exploring |

The traveler answers a request for help that never received a reply. Follow Watcher and Shiguang, choose a willing companion, prepare food and help the injured crab beside M01's stream. Then choose the forest or ruins first, restore their systems and seek their guardians' recognition. The three seals carry those responses to the lighthouse; the fourth trial precedes the Observer's final phase. During the telegraphed silence, call the starter, then command the final counter yourself. The current battle skills, reserve-selection UI and long-term balance still require further work.

Unity saves live in `Application.persistentDataPath/UnityChapter/chapter-01.json` and use **schema 4 / mapContentVersion 1**. Saving aboard the M03 ferry records the last dry departure position. Safe arrivals handle obsolete coordinates. Schema 1/2/3 parties, inventory, seals and opening checkpoints continue to load with migration. Exact pre-migration files are stored in `.before-map-v1.*.history` archives alongside normal backups. The C edition uses its own `mist_isle_save.dat`.

Editor commands: `Mist Isle > Build Chapter One Content`, `Import Approved Art`, `Validate Imported Art`, and `Build Windows Playable`. Content generation preserves an existing entrance scene and authored data. Generated sprite outputs come from the isolated `Assets/Art` inputs; original C assets and `E:/Projects/美术设定` stay untouched.

Run `powershell -File Tools/Verify-Unity.ps1 -BuildWindows` to verify an isolated project copy. Add `-VisualReplay` to run normal Editor Play Mode and capture the opening's UI with the application's own frame capture. This replay uses session commands and explicit placement; physical keyboard/mouse playthrough remains a separate check. The tool retains the copy, logs, NUnit reports and captures for inspection. See `Docs/CHAPTER_ONE_STATUS.md` for current verification and remaining work.

0.4.7 builds the camp blueprint's northwest lookout and open stone stair route. The traveler hut has a furnished interior with a voyage log and nautical chart, which renders the live scene. The southwest reef cache contains starter supplies. Standalone art adds depth to the Tidewind deck, the forest trial court, ruin masonry and the lighthouse gate. The dock, parts of the shoreline and the remaining map compositions still require further work against the blueprints.

In 0.4.8, report the first capture to Watcher, then enter the companion center at the storage shed. The adjoining 32×25 courtyard has three nursery plots, storage, healing, training and a collection register. Plant a berry with dew, return after two minutes, and use the pollen to train Harbor Ward. New captures can go to the center when the traveling party is full. The first arrival reveals the courtyard and adds it to the nautical chart.

0.4.9 uses the supplied `MistIsle_Character_Sprites_v1_0` for the traveler and Shiguang, with the original rects and foot pivots. In the party panel, choose exactly one follower with **设为跟随**. This choice is saved separately from battle deployment. All eighteen collectible forms have dedicated map pixels; six candidate designs use one painted pose per direction while the twelve approved forms use directional walk frames.

This is the new production line for 雾屿回响 / Mist Isle. The C + raylib v3.0.1 course edition remains frozen and is not replaced by this project.

## Engine baseline
- Unity 6 LTS
- 2D URP, orthographic camera
- C# gameplay/domain layer
- Rigidbody2D + authored Collider2D/CompositeCollider2D for world collision
- Tilemap for ground, navigation hints and large-scale level layout
- Cinemachine for camera follow and room transitions after the first playable slice
- ScriptableObjects for creature species, items, recipes, encounters and skills
- JSON save data with explicit schema migration

Open this folder in Unity Hub after installing Unity 6 LTS with Windows build support. Allow Package Manager to resolve packages before opening scenes.

The original foundation has been extended into the playable chapter flow above. The historical slice targets below remain reference scope; the current development target is the first full chapter.

## Design constraints
- Preserve Mist Isle's identity: misty coastal fantasy, warm campfire hub, lighthouse mystery, three original starter companions and their field abilities.
- Do not copy Pokémon names, UI, creature designs, capture devices, animations, music or exact battle presentation. Creature collection is a genre reference, not content to copy.
- Total collection target: 12 species in the first vertical slice, 18–24 for the first full public chapter.
- Collection capacity: six creatures in the travel roster. Up to three may be deployed together in the current multi-companion battle style; reserve creatures can be switched in at explicit turn costs.
- Build larger connected regions from reusable screens/rooms, not one enormous empty map.
- Every important building uses authored PolygonCollider2D/CompositeCollider2D geometry. Never infer collision solely from sprite dimensions or a single grid cell.
- Keep the v3.0.1 course build and its save files untouched.

## Historical slice scope
1. Coastal camp hub with the capture guide and campfire crafting.
2. Multi-screen coastal route with resource gathering and two wild species.
3. Glowglade region with a field-ability puzzle and guardian.
4. Tidal ruin region with a second guardian and distinct traversal mechanic.
5. Lighthouse approach unlocked by the forest, tide and crystal seals, followed by the Observer's fourth seal and final phase.
6. A 20–30 minute first-playthrough loop with meaningful starter choice, capture, crafting, party composition and one evolved companion.

The frozen course edition is the v3.0.1 release in the parent repository. See the root README for its download.
