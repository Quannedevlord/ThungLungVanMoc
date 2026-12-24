# West Crystal Spirit Mirror Lake Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Expand Map 1A's West Spirit Lake into a crystal-clear `11 × 7` pixel-art mirror lake with visible submerged lakebed (earth, gravel, rocks, swaying seaweed), swimming animated fish, `SpriteMask`-clipped real-time reflections of shoreline assets & `Player_Aren`, and an Inspector/API-ready night moonlight reflection mode (`nightAmount 0..1`).

**Architecture:** Four layered URP 2D passes inside the `Water` sorting layer (`0` lakebed → `1` swaying seaweed & swimming fish → `2` `SpriteMask`-clipped pivot-mirrored sprite reflections → `3` translucent shallow-to-deep crystal water surface with caustics, shore foam, and night moonlight shimmer → `4` floating lilypads/lotus), topped by walkable `Pier_SpiritLake_W` on `Props_Low` order `4`. Three focused custom URP 2D shaders and three compact MonoBehaviours integrate deterministically into `BuildMap1AEditor.cs`.

**Tech Stack:** Unity 6.3 LTS (`6000.3.30f1`), URP 2D, HLSL (`Core2D.hlsl` / `Lit2DCommon.hlsl`), C#, Python Pillow (64px pixel-art generator).

**Spec:** [2026-12-24-west-spirit-mirror-lake-design.md](file:///d:/ThungLungVanMoc/docs/superpowers/specs/2026-12-24-west-spirit-mirror-lake-design.md)

## Global Constraints
- Unity 6.3 LTS (`6000.3.30f1`), URP 2D, Linear color space, 2D Orthographic 64 PPU.
- Preserve Map 1A's daytime `Global Light 2D` untouched (Approach A: `nightAmount = 0` by default, live-testable `0..1` via Inspector/API).
- No extra reflection cameras or RenderTextures.
- Do NOT modify `Map1B..1D`, `chapter1_moc_khe_village_64px.png`, `map1a_town_hub_extras_64px.png`, `Packages/`, or `ProjectSettings/`.
- Keep all generator scripts, verification C# runners, and screenshots inside `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\`.
- Scene must end saved (`isDirty: false`) with `compilationFailed: false`, `consoleErrors: 0`, `consoleWarnings: 0`.

## Review Focus
1. **Reflection bleed onto grass or pier deck**: Every reflection `SpriteRenderer` MUST use `SpriteMaskInteraction.VisibleInsideMask` clipped strictly to the interior water mask (`spirit_lake_mask_11x7`), and sort at `Water` order `2` (strictly below `Pier_SpiritLake_W` on `Props_Low` order `4` and `Player_Aren` on `Y_Sorted`). Verified in Task 5 visual & component audit.
2. **Player_Aren reflection alignment & live animation sync**: When Aren stands on `Pier_SpiritLake_W` or walks along the north/east shore, his mirrored reflection must track `ArenChibiVisuals.smoothBodySR` (and fallback body parts) live in `LateUpdate()` with exact foot-to-waterline contact and zero stale duplicate renderers. Verified in Task 5 Play Mode pier-standing screenshot + runtime audit.
3. **Opaque or overly dark water hiding lakebed/fish**: Shallow rim alpha must stay `~0.22–0.30` and deep center `~0.42–0.50` so submerged dirt, gravel, rocks, swaying weeds, and swimming fish remain clearly readable in daytime AND softly visible in moonlight night preview. Verified in Task 5 daytime + night (`nightAmount = 1.0`) screenshots.
4. **Fish swimming outside water bounds or freezing**: Fish swim bounds must derive strictly from the interior water ellipse (inset `0.85u` from shoreline) with smooth curved steering and 2-frame tail wiggle so no fish ever clips onto land or stalls. Verified in Task 5 Play Mode multi-frame fish position & bounds check.
5. **Shoreline collider gaps or blocked wooden pier**: `PolygonCollider2D` around the `11 × 7` shoreline + north/south stream necks must block water entry everywhere while keeping the full wooden pier deck (`X = -19.9..-18.4, Y = 3.2..4.4`) and `Bridge_Stone_West` (`-21.5, 0.0`) 100% walkable. Verified in Task 5 `Physics2D.OverlapBoxAll` audit.

---

### Task 1: Generate 64px Crystal Spirit Lake Sprite Sheet & Metrics

**Files:**
- Create: `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\map1a_lake_art\build_spirit_lake_sheet.py`
- Create: `Assets/Sprites/Environment/Chapter1/map1a_spirit_lake_64px.png`
- Create: `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\map1a_lake_art\spirit_lake_metrics.json`

**Interfaces:**
- Produces: `Assets/Sprites/Environment/Chapter1/map1a_spirit_lake_64px.png` (`1408 × 576`, 64 PPU, Point filter, FullRect) containing:
  - `spirit_lake_bed_11x7` (`704 × 448` @ `(0, 128)`, pivot `Center (0.5, 0.5)`) — organic `11 × 7` shoreline grass lip + sandy mud rim + earthy/silty depth lakebed + embedded gravel, small pebbles, and sunken river stones + north inlet (`X = -21.5`) & south outlet (`X = -21.5`) mouths.
  - `spirit_lake_mask_11x7` (`704 × 448` @ `(704, 128)`, pivot `Center (0.5, 0.5)`) — exact interior water silhouette encoding `R = normalized depth (0..1)`, `G = shoreline foam proximity (0..1)`, `B = water flow channel mask`, `A = 255 inside water, 0 outside`.
  - Bottom prop strip (`Y = 0..128`): `lake_seaweed_tall` (`64×64`), `lake_seaweed_short` (`64×64`), `lake_pebble_cluster` (`64×64`), `lake_submerged_rock` (`64×64`), `lake_lilypad_big` (`64×64`), `lake_lilypad_lotus` (`64×64`), `fish_koi_orange_0`, `fish_koi_orange_1`, `fish_koi_gold_0`, `fish_koi_gold_1`, `fish_minnow_silver_0`, `fish_minnow_silver_1` (each `64×64`, facing `+X`, pivot `Center`), `lake_fish_shadow` (`64×64`, soft dark pixel oval).
  - `spirit_lake_metrics.json`: exact `unity_rect` entries, exact `polygon_collider_points` (in local world units relative to lake center `(-24.0, 5.2)`, notched cleanly around `Pier_SpiritLake_W` so pier deck is walkable!), and interior `fish_swim_bounds` polygon.

- [ ] **Step 1: Write `build_spirit_lake_sheet.py` using `palette.py` ramps**
  Draw at 32px/tile logical resolution (`352 × 224` per `11 × 7` layer) and upscale 2× Nearest to `704 × 448`. Verify zero stray opaque pixels outside the organic lake bank, exact inlet/outlet alignment at logical `x = 256` (`localX = +2.5` → world `X = -21.5`), and export exact simplified `polygon_collider_points` to JSON.
- [ ] **Step 2: Run generator and visually inspect the generated sheet with `read_file`**
  Run: `python "C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\map1a_lake_art\build_spirit_lake_sheet.py"`
  Expected: Exits 0, writes `map1a_spirit_lake_64px.png` (`1408 × 576`) and `spirit_lake_metrics.json`; visual inspection confirms crisp shoreline, rich earthy/pebbly lakebed, sharp mask, distinct fish & seaweed sprites.

---

### Task 2: Author 3 URP 2D Crystal Lake Shaders

**Files:**
- Create: `Assets/_Game/Shaders/Sprite-Lake-UnderwaterSway.shader`
- Create: `Assets/_Game/Shaders/Sprite-Water-Reflection.shader`
- Create: `Assets/_Game/Shaders/Sprite-Crystal-LakeSurface.shader`

**Interfaces:**
- Produces shaders:
  - `ThungLungVanMoc/2D/LakeUnderwaterSway`: URP 2D Lit sprite shader with root-pinned gentle underwater sway (`_SwayAmp`, `_SwaySpeed`, `_PixelScale = 32`, `_UnderwaterTint`), snapped to logical 32px grid.
  - `ThungLungVanMoc/2D/WaterReflection`: URP 2D transparent reflection shader (`Blend SrcAlpha OneMinusSrcAlpha`, `ZWrite Off`, `Cull Off`, stencil/SpriteMask compatible via standard Unity `SpriteRenderer` `MaskInteraction`!) with 32px-quantized horizontal sine ripple UV distortion (`_RippleAmp`, `_RippleFreq`, `_RippleSpeed`), vertical fade away from pivot baseline (`_FadeStart`, `_FadeEnd`, `_SpriteUVRect`), cool water tint (`_ReflectionTint`), `_ReflectionOpacity`, and `_NightAmount` moonlight tint shift.
  - `ThungLungVanMoc/2D/CrystalLakeSurface`: URP 2D Lit translucent water surface shader sampling `spirit_lake_mask_11x7` (`R = depth`, `G = shore foam`, `B = stream flow`, `A = interior mask`):
    - Shallow (`_ShallowColor`, alpha `~0.24`) → Deep (`_DeepColor`, alpha `~0.46`) blend so bed/pebbles/seaweed/fish stay clearly readable.
    - Animated pixel-snapped underwater sun caustics (`_CausticStrength`), shoreline white foam waves (`_FoamStrength`), concentric surface sparkles (`_ShimmerStrength`).
    - Built-in **Night Moonlight Reflection** (`_NightAmount` `0..1`, also combining `max(_NightAmount, _GlobalNightAmount)`): shifts water to cool midnight indigo (`_NightShallowColor`, `_NightDeepColor`), dims sun caustics, and renders a crisp pixel-snapped **crescent moon reflection + rippling silver-gold moonlight path + twinkling stars** (`_MoonCenter`, `_MoonRadius`, `_MoonColor`, `_MoonlightStrength`).

- [ ] **Step 1: Write `Sprite-Lake-UnderwaterSway.shader`**
  Keep `_MainTex_TexelSize` outside `CBUFFER_START(UnityPerMaterial)` for SRP Batcher safety.
- [ ] **Step 2: Write `Sprite-Water-Reflection.shader`**
  Support `SpriteMask` stencil testing automatically (do NOT override `Stencil` block with conflicting values; Unity's `SpriteRenderer` drives stencil state when `MaskInteraction = VisibleInsideMask` — verify in Unity 6 URP 2D!). Note: in URP 2D, `SpriteRenderer` `MaskInteraction` works automatically on shaders with `Tags { "CanUseSpriteAtlas"="True" "Queue"="Transparent" }` and standard `SpriteRenderer` material pipeline WITHOUT custom `Stencil` blocks! Double-check against URP 2D `Sprite-Lit-Default` / `Sprite-Unlit-Default` shader behavior during verification.
- [ ] **Step 3: Write `Sprite-Crystal-LakeSurface.shader`**
  Implement shallow-to-deep translucent water, caustics, shore foam, and `_NightAmount` moonlight/starlight reflection cleanly in both `Universal2D` (lit) and `UniversalForward` passes.

---

### Task 3: Author 3 Lightweight Lake Runtime Scripts

**Files:**
- Create: `Assets/Scripts/Environment/SpiritLakeController.cs`
- Create: `Assets/Scripts/Environment/LakeWaterReflector.cs`
- Create: `Assets/Scripts/Environment/LakeFishController.cs`

**Interfaces:**
- `SpiritLakeController` (`namespace ThungLungVanMoc.Systems`, `[ExecuteAlways]`):
  - Serialized fields: `surfaceRenderer`, `waterSurfaceMaterial`, `reflectionMaterial`, `nightAmount` (`[Range(0f, 1f)]`, default `0f`), `moonlightStrength` (`1.0f`), `moonWorldOffset` (`Vector2`).
  - Public API: `void SetNightAmount(float value)` (clamps `0..1`, pushes `_NightAmount`, `_MoonlightStrength`, `_MoonCenter` via `MaterialPropertyBlock` on `surfaceRenderer` and updates `reflectionMaterial` / `LakeWaterReflector` MPBs so toggling in Inspector works live in Edit & Play Mode without dirtying shared material assets!).
- `LakeWaterReflector` (`namespace ThungLungVanMoc.Systems`, `[ExecuteAlways]`):
  - Serialized fields: `lakeCenter`, `lakeHalfExtents`, `reflectionMargin` (`3.8f`), `reflectionMaterial`, `reflectionOpacity` (`0.50f`), `verticalSquash` (`0.84f`), `waterSortingLayer = "Water"`, `waterSortingOrder = 2`, `nightAmount` (`0f`).
  - Public API: `void Configure(...)`, `void RebuildStaticReflections()`, `void SetNightAmount(float value)`.
  - Behavior:
    - Finds nearby shoreline `Y_Sorted` visuals (excluding `_CastShadow*`, `wisp` handled gently, `Lake_*`, `SpiritLake_*`) whose ground baseline lies within `lakeCenter ± (lakeHalfExtents + reflectionMargin)` and mirrors each around its exact ground baseline (`root.position.y` when `SortingGroup` + `_Visual` exists, else `sr.bounds.min.y`) into a `_Reflections` child container with `maskInteraction = SpriteMaskInteraction.VisibleInsideMask`, `flipY = true` / negative Y scale, and `_SpriteUVRect` MPB.
    - In `LateUpdate()` (Play Mode + Edit Mode): finds `Player_Aren` (via `ArenChibiVisuals` -> `smoothBodySR` if active, else active `BodyParts` renderers) and nearby `NPC_*`, syncing live position, current animation `sprite`, `flipX`, and smooth proximity opacity so Aren's live reflection appears clearly when approaching the shoreline or walking onto `Pier_SpiritLake_W`!
- `LakeFishController` (`namespace ThungLungVanMoc.Systems`):
  - Serialized fields: `fishEntries` (struct array: `Transform fishTransform`, `SpriteRenderer bodySR`, `SpriteRenderer shadowSR`, `Sprite frame0`, `Sprite frame1`, `Vector2 swimCenter`, `Vector2 swimRadii`, `float speed`, `float phase`, `float depthScale`), `nightVisibilityMultiplier`.
  - Behavior: Drives each fish smoothly along drifting figure-8 / curved Lissajous patrol paths strictly clamped inside `(swimCenter, swimRadii)` (guaranteed well inside water mask!), rotates gently along travel vector (`flipX` + subtle banking rotation), toggles `frame0`/`frame1` tail wiggle proportional to speed (faster on darting bursts, slower when coasting), and offsets `shadowSR` slightly down-right on the lakebed (`+0.12, -0.14`) so fish visibly float *above* the gravel bottom!

- [ ] **Step 1: Write `SpiritLakeController.cs`**
- [ ] **Step 2: Write `LakeWaterReflector.cs`**
- [ ] **Step 3: Write `LakeFishController.cs`**

---

### Task 4: Wire Crystal Spirit Lake into `BuildMap1AEditor.cs` & `MapShadowBuilderHelper.cs`

**Files:**
- Modify: `Assets/Scripts/Editor/MapShadowBuilderHelper.cs`
- Modify: `Assets/Scripts/Editor/BuildMap1AEditor.cs`

**Interfaces:**
- Consumes: `map1a_spirit_lake_64px.png` sprites, 3 lake shaders, `SpiritLakeController`, `LakeWaterReflector`, `LakeFishController`.
- Produces: Complete deterministic `SpiritLake_West_Crystal` assembly inside `Map1A_MocKhe.unity` on every rebuild via `BuildMap1AEditor.BuildMap1A()`.

- [ ] **Step 1: Update `MapShadowBuilderHelper.cs`**
  Add `"spirit_lake_"`, `"lake_seaweed_"`, `"lake_pebble_"`, `"lake_submerged_"`, `"lake_lilypad_"`, `"fish_"`, `"lake_fish_shadow"` to `SkipPrefixes` so cast shadows are never attached to underwater/water-surface/fish sprites.
- [ ] **Step 2: Add `SpiritLakePath` & `EnsureSpiritLakeSliced()` in `BuildMap1AEditor.cs`**
  Reuse `EnsureMultiSheetSliced(...)` to slice all 15 sprites from `Assets/Sprites/Environment/Chapter1/map1a_spirit_lake_64px.png` (64 PPU, Point, FullRect, exact pivots) and load them in `LoadAllSprites()`.
- [ ] **Step 3: Update West Stream, Road, Pier, Wizard Tower, Shoreline Trees, and `BuildSpiritMirrorLake(...)` in `BuildMap1AEditor.cs`**
  - Update `BuildTilemaps()`: West Stream `X = -22` runs `y = 9..13` (north inlet into lake at `Y = 8.7`) and `y = MinY..1` (south outlet from lake at `Y = 1.7` under `Bridge_Stone_West` at `Y = 0`), skipping `y = 2..8` behind the lake! Extend east pier approach dirt pad `FillDirtRect(-18, 0, -17, 3)` so the road leads right onto `Pier_SpiritLake_W` at `(-19.15, 3.35)`.
  - Nudge `WizardTower_West` to `(-17.2f, 6.85f)` and `West_Bench_Lake` to `(-17.3f, 1.25f)` so they frame the lake & pier cleanly.
  - Clear `West_Deep_Forest` trees inside the lake footprint (`((x + 24.0)/6.6)^2 + ((y - 5.2)/4.5)^2 < 1.0`) and place scenic shoreline pines/oaks/birches along the north & west shore (`(-28.4, 8.3)`, `(-26.2, 9.2)`, `(-23.6, 9.3)`, `(-19.6, 9.4)`, `(-29.8, 6.2)`, `(-29.5, 3.4)`) specifically positioned to cast crisp reflections into the lake!
  - Replace old `Lake_Spirit_West` with `BuildSpiritMirrorLake(...)`:
    - Root `SpiritLake_West_Crystal` at `(-24.0f, 5.2f, 0f)` with `PolygonCollider2D` (exact metrics polygon notched cleanly around `Pier_SpiritLake_W` + north/south stream collar colliders) + `SpiritLakeController` (`nightAmount = 0f`) + `LakeWaterReflector` + `LakeFishController`.
    - Child `SpiritLake_Bed` (`Water` order `0`), `SpiritLake_Mask` (`SpriteMask` using `spirit_lake_mask_11x7`), `SpiritLake_Surface` (`Water` order `3`, `Mat_CrystalLakeSurface_Map1A`), 12 underwater swaying seaweed & submerged stone/pebble clusters (`Water` order `1`), 7 swimming fish (3 orange koi, 2 gold koi, 2 silver minnows, each with bed shadow, `Water` order `1`), and 5 floating lilypads/lotus (`Water` order `4`).
  - Run `lakeReflector.RebuildStaticReflections()` AFTER `ApplyExactYSortAnchors` & `AttachCastShadowsToSceneProps` so every shoreline tree/tower/lantern/pier gets exact baseline-mirrored reflections baked cleanly into the saved scene!

---

### Task 5: Compile, Rebuild, Automated Audits & Day + Night Play Mode Visual Verification

**Files:**
- Modify: `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\VerifyMap1AHub.cs`

- [ ] **Step 1: Refresh assets & recompile in Unity Editor**
  Run `unity command asset refresh` + `unity command script recompile` → verify `status: completed, failed: false, errors: []`.
- [ ] **Step 2: Extend `VerifyMap1AHub.cs` & run `RebuildAndAudit()`**
  - Verify `isDirty == false`, `missingSprites == 0`, `misaligned == 0`, `npcsOk == 10/10`, `SpiritLake_West_Crystal` present with `SpriteMask`, `LakeWaterReflector` (`staticReflections >= 6`), `LakeFishController` (`fishCount == 7`), `SpiritLakeController` (`nightAmount == 0f`).
  - Physics probes:
    - **OPEN**: `Pier_Deck_Mid` `(-19.2, 3.8)`, `Pier_Deck_Tip` `(-19.75, 3.8)`, `Bridge_Stone_West` `(-21.5, 0.0)`, `Lake_EastShore_Path` `(-17.8, 3.5)`, `Lake_NorthShore_Walk` `(-24.0, 9.1)`.
    - **BLOCKED**: `Lake_Center` `(-24.0, 5.2)`, `Lake_WestBay` `(-27.2, 5.2)`, `Lake_NorthInlet` `(-21.5, 8.2)`, `Lake_SouthOutlet` `(-21.5, 2.2)`, `Lake_NearPier_Water` `(-20.8, 3.8)`.
  Expected: `AUDIT=PASS`.
- [ ] **Step 3: Capture 3 dedicated Play Mode lake verification screenshots + inspect via `read_file`**
  1. `lake_day_overview.png` — Daytime crystal-clear lake overview (`(-23.5, 5.0)`, `ortho = 5.4`): verify visible sandy/earthy bed, gravel, rocks, swaying weeds, swimming fish, shoreline tree/tower reflections strictly clipped inside water, zero leaks onto grass.
  2. `lake_day_aren_pier.png` — Move `Player_Aren` onto `Pier_SpiritLake_W` `(-19.4, 3.85)` during Play Mode, close-up (`(-21.5, 4.2)`, `ortho = 3.8`): verify Aren's live mirrored rippling reflection beneath the pier + fish swimming nearby + Aren standing cleanly *on top* of the pier. Also verify fish positions moved between `t=0.5s` and `t=2.5s` while staying strictly inside water!
  3. `lake_night_moonlight.png` — Temporarily call `lakeCtrl.SetNightAmount(1.0f)` in Play Mode (never saving scene!) and capture `(-23.5, 5.0)`, `ortho = 5.4`: verify shimmering crescent moon reflection, dancing moonlight ripple trail, twinkling stars, and cool indigo night water!
- [ ] **Step 4: Fix any visual defects discovered in Step 3, stop Play Mode cleanly, restore `run_in_background` & `auto_tick`, and confirm `isDirty: false`, `consoleErrors: 0`, `consoleWarnings: 0`.**
