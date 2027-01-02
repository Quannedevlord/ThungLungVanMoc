# Thảo Nguyên Anh Đào (*Map_SakuraSanctuary*) — Design Spec

**Date:** 2027-01-02
**Scene:** `Assets/Scenes/Map_SakuraSanctuary.unity`
**Status:** Approved by user ("được đúng ý tôi làm đi")

## 1. Intent & Why
Provide a large, purely peaceful fantasy sanctuary map where players can wander, breathe, and take in scenic vistas after intense combat stretches in Chapters 1 and 2. No enemies, no hazards, no combat pressure — only soft sunlit atmosphere, blooming sakura groves, lush wildflower meadows, transparent reflective water with swimming Koi, fluttering petals & leaves that genuinely settle onto the ground, and a high cliff overlook revealing a drifting sea of clouds and distant fantasy peaks.

## 2. Goals, Non-Goals & Anti-Goals
- **Goals:**
  - Large explorable map (`84 × 62` tiles, world `X: [-42, 42]`, `Y: [-31, 31]`) with 4 seamless, organic scenic zones:
    1. **Rừng Anh Đào Nở Rộ (West & North-West):** Multi-scale ancient sakura trees (varied scales `0.78×–1.42×`) with wind-swaying pink-ivory canopies, moss-draped stone lanterns, wooden fantasy torii/blossom arches (walk-through pillars!), wooden bridge & petal-dusted pebble trails.
    2. **Đồng Cỏ Xanh & Đồi Hoa Dại (Center & East):** Lush rolling wildflower meadow dotted with pastel daisies, lavender, buttercups, wooden swings/benches beneath giant blossom trees, hanging wind chimes with gentle ambient chime, and a peaceful resting Campfire (`cp_sakura_sanctuary`).
    3. **Hồ Gương Anh Đào & Cầu Gỗ (South-East):** Transparent reflective crystal lake (`SpiritLakeController` + `LakeWaterReflector` + `LakeFishController`) showing sandy bed, pebbles, swaying aquatic plants, 8 animated Koi/goldfish/minnows, floating lotus pads & pink petals, real-time reflection of Aren/trees/moonlight, crossed by an arched red-cedar wooden footbridge lined with warm glowing paper lanterns (with exact rail colliders so Aren walks across cleanly without walking into water).
    4. **Đài Vọng Cảnh Vách Đá Fantasy (North Peak Overlook):** Elevated carved stone overlook balcony protruding over a sweeping multi-layer parallax fantasy vista (drifting sea of clouds, distant floating/misty mountain silhouettes, twin distant waterfalls, warm horizon sky glow synced with time-of-day) + **`[E] Ngồi ngắm cảnh`** interactive viewpoint spots (`ScenicViewpointInteractable`) where Aren rests calmly while the camera glides smoothly outward (`zoom = 1.24×`) and pans gently toward the panorama, hiding intrusive HUD prompts while enjoying the view.
  - **Falling Petals & Leaves that Settle on the Ground:** Dedicated `SakuraPetalWindController` combining wind-gusting airborne 32-PPU pixel sakura petals & sunlit meadow leaves with a lightweight pooled ground-settling layer — petals flutter down along curved wind arcs, land softly on the grass/stone/water, rest visibly for several seconds, then fade gently away so the ground always feels alive without leaking GameObjects.
  - **Soft Sunbeams & Full Day/Night Harmony:** Warm dappled sunlight shafts filtering gently through foliage, subtle drifting cloud shadows, soft 148° cast shadows (`PixelProjectedShadow`), full `GameTimeOfDayManager` support (`Sáng / Trưa / Chiều hoàng hôn hồng vàng / Tối trăng sao` with `F5–F9` hotkeys), plus night fireflies & warm stone/paper lantern glows turning on automatically at dusk/night.
  - **Zero-friction World Connections:**
    - Blossom Archway portal on `Map1A_MocKhe` (open western meadow edge, non-destructive wiring) leading straight into `Map_SakuraSanctuary` (no boss gate required), plus return blossom gate inside `Map_SakuraSanctuary` back to `Map1A_MocKhe`.
    - Campfire Checkpoint `cp_sakura_sanctuary` ("Thảo Nguyên Anh Đào") registered in `CheckpointManager` for 4-slot Save/Load & fast-travel.
    - Optional serene Sakura Waystone placed beside `Map2D_AncientTreeArena`'s post-boss campfire (revealed on Boss 2 victory) without altering `Portal_To_Map3A`.
  - **Peaceful Audio:** Uses `GameAudioManager` with smooth Day/Night serene BGM (`bgmMap1ADay` / `bgmMap1ANight`, or dedicated gentle loop) + `VillageDay` / `VillageNight` nature ambience, plus gentle wind-chime / breeze tones at interactive benches & shrines.
- **Non-Goals:** No monsters, no combat quests, no loot chests/grinding loops, no modifications to Chapter 1/2 gameplay or Boss 1/2.
- **Anti-Goals:**
  - Flat repetitive tile grids or uniform copy-pasted trees of identical size.
  - Dark oppressive edges/vignettes or murky overlays.
  - Broken collisions (walking into lake water, stuck on bridge rails, unable to walk under arches, or falling off cliff overlook).
  - Any `TMPro`, legacy `UnityEngine.Input`, runtime `AddComponent<Light2D>()`, or ParticleSystem curve-mode console spam.

## 3. Technical Constraints (Inherited from `PROJECT_CONTEXT.md`)
- Unity 6.3 LTS (`6000.3.30f1`), URP 2D, `CustomAxis (0,1,0)` Y-sorting.
- Pure **UGUI** + `GameFontProvider` (`CrispUiText`), **New Input System ONLY**.
- Pixel art **64 PPU** (`FilterMode.Point`, `Uncompressed`, `FullRect`, no mipmaps) for tiles/props/trees/architecture; **32 PPU** for VFX (`sakura_vfx_32px.png`). Never run `PixelArtSetupTool` in bulk.
- Unity 6 safe `ParticleSystem` (`Stop(true, StopEmittingAndClear)` before editing `main`; all 9 `VelocityOverLifetime` axes `TwoConstants`) and **ZERO runtime `AddComponent<Light2D>()`**.
- Non-destructive `Map1A` / `Map2D` portal hookups — never rebuild or overwrite user edits in `Map1A_MocKhe.unity` or `Map2D_AncientTreeArena.unity`.
- All new files live cleanly under dedicated folders:
  - `Assets/Scripts/SakuraSanctuary/`
  - `Assets/Scripts/Editor/BuildSakuraSanctuaryEditor.cs`
  - `Assets/Sprites/Environment/SakuraSanctuary/`
  - `Assets/Materials/SakuraSanctuary/`
  - `Assets/Tilemaps/SakuraSanctuary/`

## 4. Approaches Considered
1. **Approach A — Dedicated Bespoke 64-PPU Sakura Pixel Art + Reused Engine Pillars (Selected):** Generate a bespoke, cohesive pixel-art asset suite (sakura trees, wildflower meadow tiles, blossom torii & wooden arch bridge, stone/paper lanterns, benches/swing, wind chimes, fantasy cliff vista layers, and 32-PPU petal/leaf/firefly VFX) and combine them with the project's proven `SpiritLakeController`, `GameTimeOfDayManager`, `MapShadowController`, `Sprite-Lit-FoliageSway`, and `CheckpointInteractable`. Best visual unity, zero bloat, fast iteration, crisp 64 PPU pixel art.
2. **Approach B — Re-tint Chapter 1 Oak Trees Pink:** Too visually repetitive; leaves look like recolored oaks rather than layered drooping cherry blossoms, and lacks a true fantasy cliff overlook vista. Rejected.
3. **Approach C — 3D/HD-2D Tilted Perspective Scene:** Breaks the user's explicit revert to crisp top-down 64 PPU 2D pixel art and mismatches Aren & Chapter 1/2 scenes. Rejected.
