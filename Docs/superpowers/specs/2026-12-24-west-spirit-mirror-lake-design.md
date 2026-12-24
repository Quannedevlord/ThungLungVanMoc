# Map 1A — West Crystal Spirit Mirror Lake Design Spec

**Date:** 2026-12-24
**Status:** Approved by user (`"thực hiện theo cách A"`)

## Intent & Why
Replace the small `3 × 3` `Lake_Spirit_West` pond on the west side of `Map1A_MocKhe` with an expansive, crystal-clear **`11 × 7` medieval-fantasy Spirit Mirror Lake** (`X = -29.5 .. -18.5`, `Y = 1.7 .. 8.7`, 64 PPU) where players can peer through translucent rippling water at a detailed submerged lakebed (earth, sand rim, gravel, stones, swaying aquatic weeds), watch a school of pixel-art fish swim underneath lilypads and the wooden pier, see live rippling reflections of nearby trees/buildings and `Player_Aren`, and trigger a shimmering moonlight + starlight night reflection via an Inspector/API `NightAmount (0..1)` parameter ready for a future Day/Night cycle.

## Goals
- Expand the West Spirit Lake to **`11 × 7` tiles** (`704 × 448` px @ 64 PPU) seamlessly fed by the West Spirit Stream (`X = -22`) from the north and draining south under `Bridge_Stone_West` (`-21.5, 0.0`).
- Build a dedicated 64px pixel-art lake sheet (`Assets/Sprites/Environment/Chapter1/map1a_spirit_lake_64px.png`) matching `palette.py` (32px logical art upscaled 2× Nearest): organic `11 × 7` transparent-edge lakebed with layered earth/sand/gravel/stones, matching `11 × 7` water-depth & shore-foam mask, swaying underwater seaweed sprites, submerged stone/pebble clusters, 3 swimming fish species (2 frames each), and floating lilypad/lotus props.
- Render crystal-clear depth in 5 clean passes strictly inside `Water` sorting orders `0..4` (`0` = lakebed, `1` = underwater seaweed + swimming fish + fish bed shadows, `2` = `SpriteMask`-clipped live upside-down rippled reflections of shoreline props & `Player_Aren`, `3` = translucent water surface with shallow-to-deep transparency, sun caustics, shore foam, and night moonlight/starlight reflection, `4` = floating lilypads/lotus) with `Pier_SpiritLake_W` on `Props_Low` order `4`.
- Implement **Approach A** for night moonlight: preserve Map 1A's existing bright daytime lighting (`Global Light 2D` untouched), expose `nightAmount (0..1)` on `SpiritLakeController` (live editable in Inspector in both Edit & Play Mode, plus `SetNightAmount(float)` API and `_GlobalNightAmount` support for future Day/Night integration).
- Provide gapless `PolygonCollider2D` water collision around the entire lake shoreline while keeping `Pier_SpiritLake_W` deck walkable out over the water so `Player_Aren` can stand on the pier and see his live reflection directly beneath him.

## Non-Goals & Anti-Goals
- Do NOT add a full Day/Night cycle or change Map 1A's default daytime `Global Light 2D` lighting.
- Do NOT add fishing gameplay, fish catching UI, or swimming mechanics.
- Do NOT modify `Map1B..1D`, `chapter1_moc_khe_village_64px.png`, `map1a_town_hub_extras_64px.png`, `Packages/`, or `ProjectSettings/`.
- Anti-goals: reflections leaking onto grass outside the water boundary, opaque blue water hiding the lakebed/fish, fish swimming onto land, player walking into water or blocked from walking onto the pier, blurry non-pixel-snapped ripples, or Unity console errors/warnings.

## Constraints
- Unity 6.3 LTS (`6000.3.30f1`), URP 2D, Linear color space, 2D Orthographic 64 PPU.
- No extra reflection cameras or RenderTextures (preserve 60+ fps lightweight URP 2D rendering).
- Keep all generator scripts and verification screenshots inside `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\`.
- Scene must remain saved cleanly (`isDirty: false`) with `compilationFailed: false`, `consoleErrors: 0`, `consoleWarnings: 0`.

## Approaches Considered
1. **Secondary Reflection Camera + RenderTexture**: Renders `Y_Sorted` into a flipped RT. Rejected because top-down 2D has no single horizontal horizon plane — tall north-bank trees, east-dock posts, and a moving player at varying Y coordinates cannot align foot-to-reflection simultaneously, and it doubles URP 2D lighting cost.
2. **Per-Object Pivot-Mirrored Sprite Reflections + `SpriteMask` + Layered Crystal Water Shaders (Selected)**: Exact foot-to-waterline alignment at every Y coordinate around the shore & pier, pixel-crisp 32px-snapped ripple distortion, zero bleed outside the lake via `SpriteMask`, near-zero GPU cost, and native support for live `Player_Aren` animation sync.

## Architecture Decisions
- **Lake Placement**: Center `(-24.0, 5.2)`, spanning `X = -29.5..-18.5`, `Y = 1.7..8.7`; north inlet mouth at `X = -21.5, Y = 8.7` joining `Tilemap_Water_V` (`y = 9..13`); south outlet cove at `X = -21.5, Y = 1.7` joining `Tilemap_Water_V` (`y = 1`) → `Bridge_Stone_West` (`-21.5, 0.0`). `Pier_SpiritLake_W` at `(-19.15, 3.35)` extending onto the eastern water edge.
- **Shaders** (`Assets/_Game/Shaders/`):
  - `Sprite-Lake-UnderwaterSway.shader` (`ThungLungVanMoc/2D/LakeUnderwaterSway`)
  - `Sprite-Water-Reflection.shader` (`ThungLungVanMoc/2D/WaterReflection`)
  - `Sprite-Crystal-LakeSurface.shader` (`ThungLungVanMoc/2D/CrystalLakeSurface`)
- **Runtime Scripts** (`Assets/Scripts/Environment/`):
  - `SpiritLakeController.cs` — manages `nightAmount (0..1)` & moonlight reflection parameters in Edit/Play mode.
  - `LakeWaterReflector.cs` — mirrors nearby shoreline `Y_Sorted` sprites and live `Player_Aren` (`ArenChibiVisuals.smoothBodySR` / fallback body renderers) inside `SpriteMask`.
  - `LakeFishController.cs` — drives 2-frame animated fish swimming smoothly inside an inset shoreline boundary with gentle turns, pauses, and soft bed shadows.
- **Builder Integration**: Wired directly into `BuildMap1AEditor.cs` and `MapShadowBuilderHelper.cs` (skipping cast shadows on lakebed/surface/underwater/fish/reflection sprites) so rebuilding Map 1A reproduces the complete lake deterministically.
