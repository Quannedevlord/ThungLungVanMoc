# Map 1A — Moc Khe Central Hub Town Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Expand `Map1A_MocKhe.unity` into a `68 × 52` medieval-fantasy Central Hub Town with 6 distinct districts, 15 new handcrafted 64px architectural/prop sprites, 10 clean hub NPCs with interaction triggers, and full lighting/shadow/water/fire/particle/collider parity.

**Architecture:** Generate two new 64px sprite sheets via Python (`map1a_town_hub_extras_64px.png` reusing `scratch/map1a_rework/palette.py` and `map1a_village_npcs_64px.png` extracted cleanly from `Nhan_vat_fantasy_64x64-Sheet.png`), slice them automatically inside `BuildMap1AEditor.cs`, rebuild `Map1A_MocKhe.unity` at `68 × 52` with deterministic greedy-merged solid tile colliders, tight per-landmark hitboxes, exact Y-sort ground anchoring, emissive fire/window glows, random-scaled trees, and verify every district, collider, portal, and shader live in Unity Play Mode.

**Tech Stack:** Unity 6.3 LTS (`6000.3.30f1`), URP 2D (Linear color space), HLSL 2D shaders, C# Editor Builder (`BuildMap1AEditor.cs`), Python 3 + Pillow (PIL).

**Spec:** [2026-12-23-map1a-central-hub-design.md](file:///d:/ThungLungVanMoc/docs/superpowers/specs/2026-12-23-map1a-central-hub-design.md)

## Global Constraints
- Keep `Map1A_MocKhe` in 2D Orthographic mode (`64 PPU`, `1 tile = 1 world unit`).
- Never use Unity 6 `CompositeCollider2D` on water/cliff tilemaps; keep deterministic greedy-merged solid `BoxCollider2D` generation (`SyncCompositeColliders`).
- Never modify `Map1B..1D`, `Packages/`, `ProjectSettings/`, `Assets/Settings/`, `chapter1_moc_khe_village_64px.png`, or `Nhan_vat_fantasy_64x64-Sheet.png`.
- All new building windows must use exact `WIN_CORE`/`WIN_GLOW`/`WIN_AMB` RGB swatches (and forge fire must use `FLM_CORE`/`FLM_MID`/`FLM_OUT`) with zero baked oval shadows and zero false-positive roof/wall swatch overlap.
- Keep scratch generators and screenshots strictly in `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\`.
- Final scene `Assets/Scenes/Map1A_MocKhe.unity` must be saved cleanly (`isDirty: false`) with `compilationFailed: false`, `consoleErrors: 0`, `consoleWarnings: 0`.

## Review Focus
- **Water/cliff walkthrough leaks**: expanded rivers (`Y = 14`, `X = 23`), West Spirit Lake, SE Lilypad Lake, and `Y = -12` terraced cliff must block Aren everywhere except bridges/stairs (verified by physics ray/point-overlap probes in Task 5).
- **Village gate & archway walkability**: `village_gate_wood_3x3` and `gate_arch_ruined_north` must use twin side-pillar colliders (never a single solid box across the road) so Aren walks straight through both gates (verified in Task 5).
- **Emissive swatch false positives on new roofs/plaster/wood**: new landmark roofs/stone/wood must never match `WIN_CORE`/`WIN_GLOW`/`WIN_AMB` within Linear→sRGB distance `0.042` (verified automatically by Python swatch audit in Task 1 and Play Mode visual check in Task 5).
- **Atmosphere & camera coverage across `68 × 52`**: `CameraFollow2D` bounds, `Dynamic_Cloud_Shadows`, `Dynamic_Sun_Atmosphere`, `VoidFog_PreBoss` corners, and `WorldBounds_Colliders` must span the full `[-34..33, -26..25]` grid without clipped cloud edges or invisible mid-map walls (verified in Task 4 & 5).
- **Cross-scene portal & spawn contracts**: `Spawn_FromSouth`, `Spawn_FromMap1B`, `Spawn_FromMap1C`, `Portal_To_Map1B`, `Portal_To_Map1C`, `VoidFog_PreSword`, `NPC_ElderElen`, `Interact_NoticeBoard`, `Interact_VillageWell`, `EnemySpawn_01..04`, and swordless `Player_Aren` must all exist at walkable coordinates with exact names (verified in Task 5).

---

### File Structure
- **Create (scratch art generator):** `scratch/map1a_hub_art/build_hub_sheets.py` — generates both 64px sprite sheets (`map1a_town_hub_extras_64px.png` + `map1a_village_npcs_64px.png`), emits `hub_sprite_metrics.json` (exact slice rects, opaque bottom offsets, lit-window & flame local coordinates, tight hitbox measurements), and runs an automated emissive-swatch false-positive audit.
- **Create (Unity art assets):**
  - `Assets/Sprites/Environment/Chapter1/map1a_town_hub_extras_64px.png` (15 medieval hub landmarks & props at 64 PPU).
  - `Assets/Sprites/Characters/NPCs/map1a_village_npcs_64px.png` (10 crisp transparent-background medieval NPCs at 64 PPU).
- **Modify:** `Assets/Scripts/Editor/BuildMap1AEditor.cs` — add auto-slicing for both new sheets, expand map grid to `68 × 52`, rebuild terrain/water/cliffs, build all 6 districts with landmarks + 10 NPCs + glowing windows/forge/fountain + varied-scale forests + full-map atmosphere/bounds/portals.
- **Modify (if needed for fountain/dock/flowerbed shadow rules):** `Assets/Scripts/Editor/MapShadowBuilderHelper.cs` — classify `flowerbed_` as `isGroundHugger` and skip `wood_pier_dock_` from casting underwater cast shadows (if dock sits over water).

---

### Task 1: Generate & Audit 64px Medieval Hub Landmarks & Clean NPC Sprite Sheets

**Files:**
- Create: `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\map1a_hub_art\build_hub_sheets.py`
- Create: `d:\ThungLungVanMoc\Assets\Sprites\Environment\Chapter1\map1a_town_hub_extras_64px.png`
- Create: `d:\ThungLungVanMoc\Assets\Sprites\Characters\NPCs\map1a_village_npcs_64px.png`
- Output: `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\map1a_hub_art\hub_sprite_metrics.json`

**Interfaces:**
- Consumes: `scratch/map1a_rework/palette.py`, `scratch/map1a_rework/pixel_ops.py`, `Assets/Sprites/Characters/NPCs/Nhan_vat_fantasy_64x64-Sheet.png`.
- Produces:
  - `map1a_town_hub_extras_64px.png` containing exact sprite names: `guild_hall_medieval_4x4`, `tavern_inn_4x4`, `blacksmith_forge_4x3`, `apothecary_shop_3x3`, `wizard_tower_3x4`, `windmill_tower_3x4`, `watchtower_wood_2x3`, `village_gate_wood_3x3`, `fountain_plaza_stone_2x2`, `guild_quest_board_2x2`, `stall_apothecary_2x2`, `stall_armory_2x2`, `tavern_table_set_2x1`, `flowerbed_stone_2x1`, `wood_pier_dock_2x2`.
  - `map1a_village_npcs_64px.png` containing 10 `64×64` sprites: `npc_elder_elen`, `npc_blacksmith`, `npc_innkeeper`, `npc_merchant`, `npc_alchemist`, `npc_guard_captain`, `npc_guard_east`, `npc_ranger_scout`, `npc_farmer`, `npc_villager`.
  - `hub_sprite_metrics.json` reporting exact Unity slice rects (bottom-left origin), solid ground offsets, exact window/lantern/flame cluster offsets `(ux, uy)` for `ApplyFireAndWindowGlows`, and zero non-window false-positive swatch pixels.

- [ ] **Step 1: Write `build_hub_sheets.py` with all 15 medieval landmarks + 10 flood-fill cleaned NPC sprites + automated swatch/bounds validator**
  - Reuse `palette.py` and `pixel_ops.py` (32px logical grid upscaled 2× Nearest to 64px/tile, top-left warm sunlight, bottom-right cool shadow, dark grounding rim, zero baked translucent ovals).
  - Add muted slate-blue roof ramp (`SL_HI..SL_OUT`) strictly disjoint from `WIN_*` and `FLM_*` for `wizard_tower_3x4` and `apothecary_shop_3x3`.
  - Include automated post-draw check: every pixel within sRGB Euclidean distance `< 0.05` of `WIN_CORE`/`WIN_GLOW`/`WIN_AMB` must belong exclusively to intended window/lantern/potion-display boxes; `blacksmith_forge_4x3` flame pixels must match `IsFlamePixel` exclusively inside the hearth opening; every NPC border pixel must have `alpha == 0`.
- [ ] **Step 2: Run `python build_hub_sheets.py` and verify 0 validator errors**
  - Expected: both PNGs saved, `hub_sprite_metrics.json` written, `false_positive_window_pixels == 0`, `npc_opaque_border_pixels == 0`.
- [ ] **Step 3: Visually inspect both generated PNGs with `read_file` at high resolution**
  - Verify silhouette clarity, roofs, windows, forge hearth, fountain basin, archways, and clean alpha cutouts on all 10 NPCs; iterate immediately if any sprite looks flat, muddy, or noisy before moving to Task 2.

---

### Task 2: Wire New Sheet Slicers & Shadow Classification

**Files:**
- Modify: `d:\ThungLungVanMoc\Assets\Scripts\Editor\BuildMap1AEditor.cs`
- Modify: `d:\ThungLungVanMoc\Assets\Scripts\Editor\MapShadowBuilderHelper.cs`

**Interfaces:**
- Consumes: slice rect tables from Task 1 (`hub_sprite_metrics.json`).
- Produces:
  - `EnsureHubExtrasSliced()` & `EnsureVillageNpcsSliced()` in `BuildMap1AEditor.cs` (idempotent `ISpriteEditorDataProvider` 64 PPU Point Uncompressed slicing preserving existing GUIDs on re-run), loaded into `_sprites` inside `LoadAllSprites()`.
  - `MapShadowBuilderHelper.cs`: `flowerbed_` treated as `isGroundHugger` (opacity `0.72f`); `wood_pier_dock_` added to `SkipPrefixes` so wooden piers floating over lake water do not cast distorted shadows onto the water surface.

- [ ] **Step 1: Update `MapShadowBuilderHelper.cs`**
  - Add `"wood_pier_dock_"` to `SkipPrefixes`, add `spLower.StartsWith("flowerbed_")` to `isGroundHugger` and `ComputePerCategoryOpacity` (`0.72f`).
- [ ] **Step 2: Add `HubExtrasPath`, `VillageNpcsPath`, `EnsureHubExtrasSliced()`, and `EnsureVillageNpcsSliced()` to `BuildMap1AEditor.cs` and load both in `LoadAllSprites()`**
  - Keep `PineExtrasPath` and `chapter1_moc_khe_village_64px.png` loading untouched.
- [ ] **Step 3: Trigger Unity asset refresh & recompile; verify `compilationFailed: false`, `errors: []`**

---

### Task 3: Expand Map 1A Terrain, Water Network, Cliffs & Solid Colliders to `68 × 52`

**Files:**
- Modify: `d:\ThungLungVanMoc\Assets\Scripts\Editor\BuildMap1AEditor.cs` (`MinX..MaxY`, `SetupCameraAndLighting`, `BuildTilemaps`, `SyncCompositeColliders`)

**Interfaces:**
- Consumes: existing 64px village tile assets (`Assets/Tilemaps/MocKheVillage64/`).
- Produces: `68 × 52` tilemap layout (`MinX = -34, MaxX = 33, MinY = -26, MaxY = 25`) with:
  - Grand Cobblestone Plaza (`X = -6..5, Y = -5..4`), North Guild/Tavern Promenade cobble pads, and East Market Cobblestone Square (`X = 9..17, Y = 1..5`).
  - Seamless auto-tiled dirt road network connecting South Gate (`Y = -26`) → South Training Yard → Plaza → North Bridge/Gate (`Y = 25`), West Arcane/Apothecary lane (`X = -22..-7`), East Market/Bridge/Map 1B road (`X = 6..33`), and SW/SE residential/farm lanes (`Y = -8`).
  - Continuous water system: North River (`Y = 14, X = -34..22`, visual-only under North Bridge `X = -1..0`), West Waterfall (`X = -22, Y = 14..17`), East Cascade (`X = 23, Y = 14..17`), East River (`X = 23, Y = -26..14`, visual-only under East Stone Bridge `Y = -1..0`), SE Waterfall Pond Step (`Y = -12`), SE Lilypad Lake (`(23.5, -15.5)`), and West Spirit Lilypad Lake (`(-21.5, 2.2)`).
  - Tall North Cliff (`Y = 15..17`, gap for stone stair `X = -1..0`) and Low South Terraced Cliff (`Y = -12`, gaps for wood stair `X = -1..0` and SE waterfall step `X = 23`), all backed by greedy-merged solid `BoxCollider2D`s via `SyncCompositeColliders`.
  - Expanded `CameraFollow2D` bounds (`[-34.0, -26.0]` to `[34.0, 26.0]`).

- [ ] **Step 1: Update `MinX = -34, MaxX = 33, MinY = -26, MaxY = 25` and `CameraFollow2D` bounds**
- [ ] **Step 2: Rewrite `BuildTilemaps()` for the `68 × 52` 6-district layout**
  - Verify every water tile under bridges sits on `Tilemap_WaterVisual_H/V` (no collider) and every other water/cliff tile sits on `Tilemap_Water_H/V` / `Tilemap_Cliffs` (solid greedy-merged `BoxCollider2D`s).
- [ ] **Step 3: Keep `SyncCompositeColliders()` intact and ensure `ApplyWaterFlowMaterials()` binds `Tilemap_Water*`, all waterfalls, both lakes, and `Fountain_Plaza_Center`**

---

### Task 4: Populate All 6 Districts, 10 Hub NPCs, Emissive Glows, Forests & Atmosphere

**Files:**
- Modify: `d:\ThungLungVanMoc\Assets\Scripts\Editor\BuildMap1AEditor.cs` (`BuildBuildingsPlazaAndStructures`, `BuildNatureAndForest`, `BuildCombatYardProps`, `BuildSubtleShadowsAndSunbeams`, `BuildAtmosphereAndVoidFog`, `BuildInteractablesAndSpawns`, `ApplyFireAndWindowGlows`, `BuildFallingLeaves`)

**Interfaces:**
- Consumes: exact landmark hitboxes & window/flame local offsets from Task 1 (`hub_sprite_metrics.json`) and tile geometry from Task 3.
- Produces:
  - **Buildings & Landmarks (`02_Buildings_And_Structures`)**:
    - Bridges (`Bridge_Wood_North`, `Bridge_Stone_East`) with solid railing `BoxCollider2D`s; staircases (`Stair_Stone_North`, `Stair_Wood_South`); waterfalls & lakes (with water-neck collider plugs on SE lake + circular collider on West Spirit Lake & dock walkway).
    - Plaza & Promenade: `Fountain_Plaza_Center`, `Guild_Quest_Board`, `GuildHall_MocKhe_NW`, `Tavern_OakAndHearth_NE`, 2 `Tavern_Table_*`, 4 `Plaza_Flowerbed_*`, benches, banners, lanterns.
    - West Arcane Quarter: `WizardTower_West`, `Apothecary_Shop_W`, `House_Tudor_Red_NW`, `Lake_Spirit_West`, `Pier_SpiritLake_W`, fenced herb plots, wisps.
    - East Market & Forge: `Blacksmith_Forge_E`, `Stall_Apothecary_E`, `Stall_Armory_E`, `Stall_Market_Red_E`, `Stall_Market_Green_E`, carts, crates, barrels, weapon rack, anvil props, signpost.
    - SW Village/Windmill & SE Terraced Farm: `Windmill_SW`, `House_Thatch_Woodshed_SW`, `House_Dormer_Red_SW`, `House_Cottage_Thatch_SE`, `Barn_Gambrel_Red_SE`, fenced carrot & cabbage fields.
    - South Village Gate: `VillageGate_South_Arch` (twin side-pillar colliders ONLY — center road wide open!), `Watchtower_South_L`, `Watchtower_South_R`, flanking wooden palisade fences, lanterns, banners.
  - **Forests & Nature (`03_Nature_And_Forest`)**: dense multi-species varied-scale (`0.74x..1.28x`) forests across West (`X = -33..-23`), North Plateau (`Y = 18..24`), East (`X = 26..32`), and SW/SE borders, plus bushes, rocks, fallen logs, stumps, and glowing wisps.
  - **South Combat/Training Yard (`04_CombatYard_Props`)**: `Campfire_South`, weapon racks, training dummies, spiked barricades, cart, rocks, bushes.
  - **Shadows & Full-Map Atmosphere (`05_Canopy_And_Shadows`, `06_Atmosphere_And_VoidFog`)**:
    - Scale `Dynamic_Cloud_Shadows` and `Dynamic_Sun_Atmosphere` to `(80f, 64f, 1f)` centered at `(-0.5f, -0.5f, 0f)`.
    - Move `VoidFog_PreSword` cleanly inside North Gate `(0.0f, 20.4f)` and `VoidFog_PreBoss` subtle corner vignettes to `(±30.5f, ±22.5f)`.
    - Bump `TreeCanopyLeafDropper` pool (`maxLeaves = 72, prewarmCount = 34`) via `SerializedObject`.
    - `ApplyFireAndWindowGlows()`: wire `Mat_FireFlame_Map1A` + `WarmGlowHalo` + `CampfireEmbersFX` (embers + soft smoke) + flickering `Light2D` to BOTH `Campfire_South` AND `Blacksmith_Forge_E`; wire `Mat_LitWindow_Map1A` + `WarmGlowHalo` + warm `Light2D` pools to all lit windows across all cottages, Guild Hall, Tavern, Apothecary, Wizard Tower, Windmill, Quest Board lantern, and all medieval hanging lanterns.
  - **10 Hub NPCs + Preserved Portals/Spawns/Bounds (`07_Interactables_And_Spawns`)**:
    - Instantiate 10 visual NPCs (`Y_Sorted`, tight foot collider, `ProjectedSpriteShadow`, child `isTrigger` zone): `NPC_ElderElen`, `NPC_Blacksmith`, `NPC_Innkeeper`, `NPC_Merchant`, `NPC_Alchemist`, `NPC_GuardCaptain`, `NPC_GuardEast`, `NPC_RangerScout`, `NPC_Farmer`, `NPC_Villager`.
    - Preserve exact marker/trigger names: `Player_Aren` (swordless at `(0.0, -3.2)`), `Spawn_FromSouth`, `Spawn_FromMap1B`, `Spawn_FromMap1C`, `Interact_NoticeBoard`, `Interact_VillageWell` (or fountain), `Trigger_VoidFog_PreSword_Hint`, `EnemySpawn_01..04`, `Entry_South_VillageGate`, `Portal_To_Map1B`, `Portal_To_Map1C`.
    - Expand `WorldBounds_Colliders` cleanly to `X = ±34.2`, `Y = +26.0 / -26.5` (leaving exact North/East/South portal gaps).

- [ ] **Step 1: Update `BuildBuildingsPlazaAndStructures()` with all 6 districts' structures & tight colliders**
- [ ] **Step 2: Update `BuildNatureAndForest()`, `BuildCombatYardProps()`, `BuildSubtleShadowsAndSunbeams()`, and `BuildAtmosphereAndVoidFog()`**
- [ ] **Step 3: Update `BuildInteractablesAndSpawns()` (10 NPCs + preserved spawns/portals/bounds) and `ApplyFireAndWindowGlows()` (forge fire + campfire + all landmark windows & lanterns)**

---

### Task 5: Compile, Rebuild, Automated Physics/Shadow Audit & Multi-District Play Mode Visual Verification

**Files:**
- Create (scratch): `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\VerifyMap1AHub.cs`

**Interfaces:**
- Consumes: updated `BuildMap1AEditor.cs` and both new 64px sprite sheets.
- Produces: clean saved `Assets/Scenes/Map1A_MocKhe.unity` (`isDirty: false`) + automated verification report + 6 Play Mode district screenshots visually inspected via `read_file`.

- [ ] **Step 1: Refresh & recompile Unity scripts; verify `compilationFailed: false`, `errors: []`**
- [ ] **Step 2: Rebuild `Map1A_MocKhe.unity` via `VerifyMap1AHub.cs` and run automated audits**
  - Verify `missingSprites == 0`, `consoleErrors == 0`, `consoleWarnings == 0`, `isDirty == false`.
  - Verify every `ProjectedSpriteShadow` has `posMisaligned == 0` and `scaleMisaligned == 0`.
  - Verify all 10 NPCs exist, have non-null sprites, foot colliders, and `isTrigger` zones.
  - Verify all preserved cross-scene portals/spawns exist (`Spawn_FromSouth`, `Spawn_FromMap1B`, `Spawn_FromMap1C`, `Portal_To_Map1B`, `Portal_To_Map1C`, `VoidFog_PreSword`, `Player_Aren` without weapon).
  - Run `Physics2D.OverlapBox` probes: all bridges, stairs, South Village Gate center, North Gate center (when fog disabled), and plazas return `OPEN`; all rivers, lakes, cliffs, and building footprints return `BLOCKED`.
- [ ] **Step 3: Enter Play Mode and capture 6 screenshots covering the entire `68 × 52` hub**
  - `hub_plaza_guild_tavern.png` (Grand Fountain Square, Guild Hall, Tavern, Quest Board, Elder Elen, Innkeeper, Aren)
  - `hub_west_arcane_lake.png` (Wizard Tower, Apothecary, Spirit Lake, Pier, Alchemist)
  - `hub_east_market_forge.png` (Market Stalls, Blacksmith Forge animated fire/embers, Stone Bridge, Merchant, Blacksmith, East Guard)
  - `hub_sw_windmill_village.png` (Windmill, SW Cottages, Villager, West Forest)
  - `hub_se_farm_pond.png` (Terraced Farm, Barn, Waterfall Step, SE Lilypad Lake, Farmer)
  - `hub_south_yard_gate.png` (Training Yard, Campfire flame/embers, Twin Watchtowers, Village South Gate, Guard Captain)
- [ ] **Step 4: Visually inspect ALL 6 Play Mode screenshots with `read_file` and fix any visual/layout/glow/shadow defects before stopping Play Mode and confirming `isDirty: false` & `0` console errors/warnings**
