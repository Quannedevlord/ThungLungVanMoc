# Synced Crystal Water & 4-Period Day/Night Implementation Plan

> **For agentic workers:** Executing inline (Native) task-by-task with verification gates.

**Goal:** Synchronize all Map 1A freshwater bodies (rivers, streams, waterfalls, Plaza Fountain, upgraded SE Crystal Pond) to match the crystal-clear Spirit Mirror Lake look, and add a smooth 4-period Day/Night time system (**Sáng / Trưa / Chiều / Tối**) synced across Map 1A & Map 1B with a sleek medieval HUD clock and `F5–F9` test hotkeys.

**Spec:** [2026-12-24-synced-water-and-daynight-design.md](file:///d:/ThungLungVanMoc/docs/superpowers/specs/2026-12-24-synced-water-and-daynight-design.md)

## Review Focus
1. **Seamless river-to-lake color & bed transition**: North River, West Stream, East River, and both Crystal Lakes must match hue, translucency, riverbed pebbles, sunset warmth, and moonlit indigo across all 4 periods without harsh edge seams.
2. **Readable atmospheric night (Tối)**: Global light (`~0.38` indigo) must feel unmistakably night while paths, trees, NPCs, moonlit water, and boosted warm amber lanterns/windows/Forge/Campfire stay crystal readable.
3. **No `Light2DFlicker` fighting or washed-out fires**: Campfire and Blacksmith Forge lights stay warm & bright across all 4 periods (`isAlwaysLitFire = true`), while lanterns & window lights dim cleanly at Noon (`~0.35x`) and glow vividly at Sunset/Night (`1.2x → 1.65x`).
4. **SE Crystal Pond bounds & colliders**: Upgraded `5 × 4` `SpiritLake_SE_Crystal` at `(23.5, -15.0)` must seal seamlessly against East River (`y = -13` & `y = -18`) with `PolygonCollider2D`, 3 swimming fish strictly in-bounds, and `SpriteMask`-clipped reflections.
5. **Map 1B outdoor sync & Map 1C/1D isolation**: `GameTimeOfDayManager` smoothly drives `Map1A` & `Map1B` and resets global night/sunset uniforms to `0` on `Map1C`/`Map1D` so temple twilight & boss arena stay untouched.

---

### Task 1: Generate 64px SE Crystal Pond Art Sheet (`5 × 4`)
- Create `scratch\map1a_lake_art\build_se_pond_sheet.py` -> outputs `Assets/Sprites/Environment/Chapter1/map1a_spirit_pond_se_64px.png` (`640 × 256`, 2 sprites: `spirit_pond_se_bed_5x4` & `spirit_pond_se_mask_5x4`, 64 PPU, Point, FullRect) + `se_pond_metrics.json` (inlet/outlet aligned at center `x = 80`, exact 32-point `polygon_collider_points`).
- Visually inspect `map1a_spirit_pond_se_64px.png` with `read_file`.

### Task 2: Upgrade Water & Glow Shaders for Crystal Riverbeds + 4 Time Periods
- Modify `Assets/_Game/Shaders/Sprite-Lit-WaterFlow.shader`: add `_CrystalBedStrength`, procedural 32px pixel-snapped sandy/pebbly riverbed visible through translucent crystal water (matching Spirit Lake palette!), directional caustics, delicate 1–2px diamond sparkles, and global `_GlobalSunsetAmount` + `_GlobalNightAmount` moonlight & twinkling stars!
- Modify `Assets/_Game/Shaders/Sprite-Crystal-LakeSurface.shader`: add global `_GlobalSunsetAmount` golden-amber sunset shimmer on water ripples & shoreline glow.
- Modify `Assets/_Game/Shaders/WarmGlowHalo.shader`: add optional `_GlobalHaloNightBoost` / `Light2DFlicker` compatibility so window/lantern halos brighten warmly at Dusk & Night while keeping Fire halos (`_IgnoreTimeBoost = 1`) blazing 24/7.
- Modify `Assets/Scripts/Environment/Light2DFlicker.cs`: add `isAlwaysLitFire` and `SetTimeScale(float)` so `GameTimeOfDayManager` scales lantern/window lights cleanly without fighting flicker.

### Task 3: Author `GameTimeOfDayManager.cs` & `TimeOfDayHud.cs`
- Create `Assets/Scripts/Core/GameTimeOfDayManager.cs`: persistent singleton (`DontDestroyOnLoad`), 24h smooth clock (`360s/day`, starts `11.5f` Trưa), 4 periods (`Sang`, `Trua`, `Chieu`, `Toi`), `F5–F8` instant jump + `F9` pause toggle via `UnityEngine.InputSystem.Keyboard`, scene auto-binding (`Global Light 2D`, `MapShadowController`, Cloud/Sun overlays, `SpiritLakeController`s, `Light2DFlicker`s, `Warm_Glow_Halos`), global shader uniforms (`_GlobalNightAmount`, `_GlobalSunsetAmount`, `_GlobalMorningAmount`), outdoor scene whitelist (`Map1A_MocKhe`, `Map1B_SwordGlade`).
- Create `Assets/Scripts/UI/TimeOfDayHud.cs`: crisp self-contained medieval pixel-framed HUD badge in top-right corner (`ScreenSpaceOverlay`, procedural pixel-art icons for Sáng/Trưa/Chiều/Tối, Vietnamese period label, `HH:MM`, `[F5-F8]` hint, clickable period buttons optional/non-intrusive).

### Task 4: Wire Synced Water, SE Crystal Pond & Time Manager into `BuildMap1AEditor.cs` & `BuildMap1BEditor.cs`
- Update `BuildMap1AEditor.cs`:
  - Slice & load `map1a_spirit_pond_se_64px.png` (`EnsureSePondSliced()`).
  - Align East River around `SpiritLake_SE_Crystal` (`center = (23.5, -15.0)`, spanning `Y = -17.0 .. -13.0`; East River runs `y = -13..13` and `y = MinY..-18`).
  - Replace `Lake_Lilypad_SE` with `BuildSeCrystalPond(...)` (`5 × 4` bed, `SpriteMask`, `Mat_CrystalLakeSurface_SE`, 4 swaying seaweeds, 3 swimming fish + bed shadows, 3 floating lilypads/lotus, `LakeWaterReflector`, `SpiritLakeController`, gapless `PolygonCollider2D` + stream necks).
  - Bake ALL `LakeWaterReflector` instances in the scene (both West Lake AND SE Pond!).
  - Tag `Campfire_PointLight2D` and `Forge_PointLight2D` with `isAlwaysLitFire = true` (and `Mat_GlowFire_Map1A` with `_IgnoreTimeBoost = 1`).
  - Place `Game_TimeOfDay_System` (`GameTimeOfDayManager` + `TimeOfDayHud`) in `Map1A_MocKhe` and `Map1B_SwordGlade`!
- Update `BuildMap1BEditor.cs`: add `Game_TimeOfDay_System` (`GameTimeOfDayManager` + `TimeOfDayHud`) so launching Map 1B directly also runs the 4-period cycle & HUD!

### Task 5: Compile, Rebuild Map 1A & 1B, Automated Audits & 4-Period Play Mode Visual Verification
- Recompile (`0` errors/warnings), rebuild both `Map1A_MocKhe.unity` and `Map1B_SwordGlade.unity`, run full physics/shadow/NPC/2-lake/HUD audit (`AUDIT=PASS`).
- Capture & visually inspect **5 Play Mode screenshots** via `read_file`:
  1. `tod_sang_plaza_river.png` — **Sáng (07:00)** showing morning warmth, long eastern shadows, crystal North River & Plaza Fountain + HUD badge!
  2. `tod_trua_se_pond.png` — **Trưa (12:00)** showing upgraded **SE Crystal Pond** (clear sandy/pebbly bed, seaweed, 3 swimming fish, reflections, seamless East River join) + HUD badge!
  3. `tod_chieu_west_lake.png` — **Chiều (17:15)** showing golden-amber sunset light, long sunset shadows, warm golden sunset shimmer across West Crystal Lake & West Stream, lanterns lighting up + HUD badge!
  4. `tod_toi_town_plaza.png` — **Tối (22:30)** showing moonlit indigo town square, radiant glowing lanterns/windows/Forge, moonlit Plaza Fountain & East River + HUD badge!
  5. `tod_toi_west_lake.png` — **Tối (22:30)** showing moonlit West Crystal Lake (crescent moon + stars + tree/Aren reflections + glowing Wizard Tower windows) + HUD badge!
- Fix any visual defects, stop Play Mode cleanly, confirm `isDirty: false` and `0` console errors/warnings.
