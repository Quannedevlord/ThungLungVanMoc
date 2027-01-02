# Thảo Nguyên Anh Đào (*Map_SakuraSanctuary*) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the large, peaceful fantasy sanctuary scene `Map_SakuraSanctuary.unity` (`84 × 62`) featuring blooming sakura groves, wildflower meadows, transparent Koi reflection lake with arched wooden bridge, fantasy cloud-sea cliff overlook with `[E] Ngồi ngắm cảnh`, wind-blown falling petals/leaves settling on the ground, soft sunbeams, full Day/Night cycle, and seamless portals from `Map1A_MocKhe` & Campfire fast-travel.

**Architecture:** Dedicated bespoke pixel-art sheets (`64 PPU` environment/props/vista + `32 PPU` VFX) generated offline in `scratch/` and imported cleanly via `BuildSakuraSanctuaryEditor.cs`; modular runtime controllers under `Assets/Scripts/SakuraSanctuary/` (`SakuraPetalWindController`, `ScenicViewpointInteractable`, `SakuraFantasyVistaParallax`, `SakuraSanctuaryAtmosphere`); minimal surgical registrations in `GameTimeOfDayManager`, `GameAudioManager`, `CheckpointManager`, `ArenPlayerController`, and non-destructive portal wiring into `Map1A_MocKhe` & `Map2D_AncientTreeArena`.

**Tech Stack:** Unity 6.3 LTS (`6000.3.30f1`), URP 2D, C#, UGUI + `GameFontProvider`, New Input System, Python Pillow (offline 64/32 PPU pixel art generation).

**Spec:** `docs/superpowers/specs/2027-01-02-sakura-meadow-sanctuary-design.md`

## Global Constraints
- Unity 6.3 LTS APIs only (`FindFirstObjectByType`, `Rigidbody2D.linearVelocity`, `spritePixelsPerUnit`).
- Pure UGUI + `GameFontProvider` (`CrispUiText`), ZERO TextMeshPro, ZERO `OnGUI`, New Input System ONLY.
- 64 PPU (`Point`, `Uncompressed`, `FullRect`, no mipmaps) for tiles/props/trees/vista; 32 PPU for VFX; NEVER run `PixelArtSetupTool` in bulk.
- ZERO runtime `AddComponent<Light2D>()`; all `ParticleSystem.VelocityOverLifetimeModule` axes set to `TwoConstants` after `Stop(true, StopEmittingAndClear)`.
- Non-destructive edits to `Map1A_MocKhe.unity` & `Map2D_AncientTreeArena.unity`; zero edits to protected Boss/Chapter 1 combat paths; zero unprompted git commits.

## Review Focus
- **Bridge & lake colliders:** Player must walk smoothly across the arched wooden bridge over the reflective lake without ever clipping into water or getting snagged on bridge rails.
- **Viewpoint sit/exit safety:** Pressing `[E]` at a bench/overlook must pause movement cleanly, pan/zoom camera out smoothly, and restore normal camera/input cleanly on `[E]`/`[Space]`/`[ESC]`/`WASD` or scene change (`Time.timeScale` never stuck, `CameraFollow2D` always restored).
- **Zero console errors across Time-of-Day transitions:** Switching `F5/F6/F7/F8` (`Sáng / Trưa / Chiều / Tối`) updates global light, shadows, water moonlight reflection, vista sky tint, lanterns, and fireflies with zero null refs or shader warnings.
- **Settling petals memory & sorting:** Ground-settled petals must use a fixed-size pool (zero unbounded spawns), sort cleanly on `GroundDetail` beneath Aren/trees, and fade smoothly.
- **Round-trip portal navigation:** Entering `Map_SakuraSanctuary` from `Map1A_MocKhe` and returning back places Aren on clean ground outside trigger loops, and Campfire checkpoint `cp_sakura_sanctuary` saves/teleports cleanly.

---

### Task 1: Bespoke 64-PPU & 32-PPU Sakura Sanctuary Pixel Art Assets

**Files:**
- Create (scratch generator): `<scratch>/generate_sakura_sanctuary_art.py`
- Create: `Assets/Sprites/Environment/SakuraSanctuary/sakura_tiles_64px.png` (`512×512`, 64 PPU — lush meadow grass variants, wildflower tufts, blossom-dusted grass, warm cream-stone pebble paths, carved cliff-edge & stone overlook balcony tiles, terrace masonry)
- Create: `Assets/Sprites/Environment/SakuraSanctuary/sakura_trees_64px.png` (`1024×512`, 64 PPU — grand weeping sakura ancient tree, medium lush sakura tree, young pastel sakura tree, pale white-pink Yoshino sakura, sunlit emerald meadow tree, sakura blossom shrubs, wildflower clusters)
- Create: `Assets/Sprites/Environment/SakuraSanctuary/sakura_props_64px.png` (`1024×512`, 64 PPU — walk-through blossom wooden torii arch, arched cedar garden bridge with rails & lanterns, mossy stone lantern, wooden park bench & swing seat, hanging glass wind chime post, carved scenic stone telescope/railing overlook posts, picnic blanket & tea set, blossom waystone portal dais)
- Create: `Assets/Sprites/Environment/SakuraSanctuary/sakura_vista_64px.png` (`1024×512`, 64 PPU — soft fantasy sky gradient backdrop, distant misty mountain spires, floating fantasy island silhouette with waterfall, drifting soft cloud-sea layer A & B)
- Create: `Assets/Sprites/Environment/SakuraSanctuary/sakura_vfx_32px.png` (`256×128`, 32 PPU — straight-alpha sakura petals A/B/C, emerald-gold meadow leaves A/B, floating petal cluster on water, soft warm firefly glow orb, diagonal silky sunbeam dust mote)

- [ ] **Step 1:** Write `<scratch>/generate_sakura_sanctuary_art.py` using disciplined limited fantasy pastel palettes (hue-shifted shading, clean pixel silhouettes, straight-alpha VFX) and run it to generate all 5 PNG sheets.
- [ ] **Step 2:** Visually inspect all 5 generated PNGs via `read_file` to verify crisp silhouettes, clean transparency, cohesive fantasy warmth, and zero visual glitches.

---

### Task 2: Runtime Sanctuary Controllers & Engine Integrations

**Files:**
- Create: `Assets/Scripts/SakuraSanctuary/SakuraSanctuaryConstants.cs`
- Create: `Assets/Scripts/SakuraSanctuary/SakuraPetalWindController.cs`
- Create: `Assets/Scripts/SakuraSanctuary/ScenicViewpointInteractable.cs`
- Create: `Assets/Scripts/SakuraSanctuary/SakuraFantasyVistaParallax.cs`
- Create: `Assets/Scripts/SakuraSanctuary/SakuraSanctuaryAtmosphere.cs`
- Modify: `Assets/Scripts/Core/GameTimeOfDayManager.cs` (activate ToD on `Map_SakuraSanctuary`)
- Modify: `Assets/Scripts/Core/GameAudioManager.cs` (peaceful Day/Night BGM & ambience routing for `Map_SakuraSanctuary`)
- Modify: `Assets/Scripts/Core/CheckpointManager.cs` (register `cp_sakura_sanctuary` checkpoint)
- Modify: `Assets/Scripts/Player/ArenPlayerController.cs` (pause movement cleanly while `ScenicViewpointInteractable.IsViewing`)

**Interfaces:**
- `SakuraSanctuaryConstants`: `SceneName = "Map_SakuraSanctuary"`, `CheckpointId = "cp_sakura_sanctuary"`, spawn marker constants (`SpawnFromMap1A`, `SpawnFromMap2D`, `SpawnCheckpoint`).
- `SakuraPetalWindController.Configure(Sprite[] petalSprites, Sprite[] leafSprites, Vector2 worldBoundsMin, Vector2 worldBoundsMax)` — runs fixed-pool (`~70` airborne + `~90` ground-settled) fluttering petals & leaves with dynamic wind gusts that gracefully land on the ground, rest, and fade.
- `ScenicViewpointInteractable.Configure(string title, string subtitle, Vector3 seatPos, Vector3 cameraFocusOffset, float zoomOutMultiplier)` — `[E] Ngồi ngắm cảnh`, smooth camera glide & serene UGUI title card (pure UGUI + `GameFontProvider`, New Input System exit on `E/Space/ESC/WASD`).
- `SakuraFantasyVistaParallax.Configure(SpriteRenderer skySr, SpriteRenderer farMountainsSr, SpriteRenderer floatingIslesSr, SpriteRenderer[] cloudLayers)` — slow parallax + drifting clouds + smooth ToD sky tinting (Morning blush-gold / Noon cerulean / Sunset coral-gold / Night starry indigo).
- `SakuraSanctuaryAtmosphere.Configure(SpriteRenderer[] sunbeamSrs, ParticleSystem firefliesPs, Light2D[] lanternLights, SpriteRenderer[] lanternHalos)` — breathes soft sunbeams by day and awakens warm lantern halos & golden fireflies at sunset/night.

- [ ] **Step 1:** Create the 5 scripts under `Assets/Scripts/SakuraSanctuary/`.
- [ ] **Step 2:** Wire `Map_SakuraSanctuary` into `GameTimeOfDayManager.cs`, `GameAudioManager.cs`, `CheckpointManager.cs`, and `ArenPlayerController.cs`.
- [ ] **Step 3:** Compile via Unity Pipeline (`script recompile`) and confirm `compilationFailed: false`, `consoleErrors: 0`.

---

### Task 3: Scene Builder (`BuildSakuraSanctuaryEditor.cs`), Scene Generation & Non-Destructive World Portals

**Files:**
- Create: `Assets/Scripts/Editor/BuildSakuraSanctuaryEditor.cs` (`[MenuItem("ThungLungVanMoc/Sakura Sanctuary/Build Map Sakura Sanctuary")]` + `[MenuItem("ThungLungVanMoc/Sakura Sanctuary/Wire Map1A & Map2D Portals")]`)
- Create (generated): `Assets/Scenes/Map_SakuraSanctuary.unity`
- Create (generated): `Assets/Materials/SakuraSanctuary/*`, `Assets/Tilemaps/SakuraSanctuary/*`
- Modify (additive, non-destructive): `Assets/Scenes/Map1A_MocKhe.unity` (adds `SakuraSanctuary_EntranceGate` + `Spawn_FromSakuraSanctuary` on open western meadow)
- Modify (additive, non-destructive): `Assets/Scenes/Map2D_AncientTreeArena.unity` (adds serene Sakura Waystone beside post-boss campfire inside `NorthChapter3PortalRoot` so it reveals on Boss 2 victory without touching `Portal_To_Map3A`)
- Modify: `ProjectSettings/EditorBuildSettings.asset` (append `Assets/Scenes/Map_SakuraSanctuary.unity` enabled via EditorBuildSettings API)

- [ ] **Step 1:** Implement `BuildSakuraSanctuaryEditor.cs` with crisp 64/32 PPU slicing, 84×62 organic map layout (4 scenic zones: Sakura Grove, Wildflower Meadow & Swings/Chimes, Transparent Reflective Koi Lake & Arched Cedar Bridge, Northern Fantasy Cloud-Sea Cliff Overlook), realistic shadows (`MapShadowController`), wind-swaying foliage (`Sprite-Lit-FoliageSway`), `Dynamic_Sun_Atmosphere`, `Dynamic_Cloud_Shadows`, soft god-rays, Campfire `cp_sakura_sanctuary`, 3 interactive `[E] Ngồi ngắm cảnh` viewpoints, and return portal to `Map1A_MocKhe`.
- [ ] **Step 2:** Recompile cleanly and execute `BuildSakuraSanctuaryEditor.BuildSakuraSanctuary()` + `WireWorldPortals()` via Unity Pipeline `script eval`.
- [ ] **Step 3:** Confirm zero errors in Unity Console and scene added cleanly to `EditorBuildSettings`.

---

### Task 4: Live Play Mode Visual & Functional Verification

- [ ] **Step 1:** Enter Play Mode on `Map_SakuraSanctuary`, confirm `Time.frameCount` advancing (`job wait`), zero console errors (`console get --since <cursor> --level error`).
- [ ] **Step 2:** Visually inspect live renders across all 4 zones + Day (`Sáng`), Sunset (`Chiều`), and Night (`Tối` with fireflies & moonlight reflection on Koi lake), plus verify falling & ground-settled petals, `[E] Ngồi ngắm cảnh` camera glide & exit, bridge walkability, and `Map1A <-> Map_SakuraSanctuary` portal transition.
- [ ] **Step 3:** Fix any visual/layout polish found during live inspection, stop Play Mode, restore `runInBackground = false` & `auto_tick = false`, delete temporary `Temp/verify_*.png` captures, and confirm `consoleErrors: 0`.
