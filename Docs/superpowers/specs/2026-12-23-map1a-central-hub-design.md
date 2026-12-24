# Map 1A — Moc Khe Central Hub Town Design Spec

**Date:** 2026-12-23
**Status:** Approved by user (`"đúng rồi hãy làm đi"`)

## Intent & Why
Expand `Map1A_MocKhe` from a compact `38 × 30` village into a grand, handcrafted **68 × 52 medieval-fantasy Central Hub Town** (`X = -34..33`, `Y = -26..25`, 64 PPU) where the player will explore distinct town districts, interact with NPCs, accept quests, and branch out into Chapter 1 combat maps (`Map1B_SwordGlade` East, `Map1C_TempleGate` North).

## Goals
- Expand Map 1A cleanly to **`68 × 52` tiles** (~3.1× area) with 6 cohesive medieval-fantasy districts connected by clear avenues, bridges, staircases, and water features.
- Create a dedicated 64px pixel-art landmark sheet (`Assets/Sprites/Environment/Chapter1/map1a_town_hub_extras_64px.png`) strictly matching `palette.py` (32px logical art upscaled 2× Nearest, zero baked oval shadows, exact `WIN_*` and `FLM_*` emissive colors) with 15 new medieval hub landmarks & props.
- Extract 10 clean transparent-background medieval NPC sprites (`Assets/Sprites/Characters/NPCs/map1a_village_npcs_64px.png`) from the existing `Nhan_vat_fantasy_64x64-Sheet.png` and place them at natural hub stations with foot colliders, Y-sort anchoring, cast shadows, and `isTrigger` interaction zones (ready for future dialogue/quest scripts without adding gameplay logic now).
- Preserve 100% of existing Map 1A visual fidelity & systems: 2D Orthographic 64 PPU, deterministic greedy-merged solid `BoxCollider2D` water/cliff colliders (never Unity 6 `CompositeCollider2D`), bridge railings, exact `ApplyExactYSortAnchors` (`opaMinY * scaleY`), random uniform tree scaling (`0.74x..1.28x`) with 1:1 synced shadows, `148°` dappled foliage & ground-hugger bush/rock shadows, animated water flow (rivers, waterfalls, lakes, plaza fountain), animated pixel fire + embers/smoke (Campfire + Blacksmith Forge), emissive amber windows & lanterns + `WarmGlowHalo` + `Light2DFlicker`, drifting cloud shadows, sun wash, and falling leaves.
- Preserve all cross-scene contracts: `Player_Aren` (swordless start in plaza), `Spawn_FromSouth`, `Spawn_FromMap1B`, `Spawn_FromMap1C`, `Portal_To_Map1B`, `Portal_To_Map1C` (gated by `VoidFog_PreSword`), `NPC_ElderElen`, `Interact_NoticeBoard`, `Interact_VillageWell`, `EnemySpawn_01..04`.

## Non-Goals & Anti-Goals
- Do NOT write dialogue UI, quest systems, shop menus, or new gameplay scripts.
- Do NOT switch away from 2D Orthographic 64 PPU pixel art.
- Do NOT modify `Map1B..1D`, `Packages/`, `ProjectSettings/`, `Assets/Settings/`, or the original `Nhan_vat_fantasy_64x64-Sheet.png`.
- Anti-goals: broken/gapped water or cliff colliders, walking through bridges/buildings, false-positive glowing thatch roofs, detached/misaligned shadows, empty barren stretches with no landmarks, or Unity console errors/warnings.

## Constraints
- Unity 6.3 LTS (`6000.3.30f1`), URP 2D, Linear color space (`m_ActiveColorSpace: 1`).
- Keep `Assets/Sprites/Environment/Chapter1/chapter1_moc_khe_village_64px.png` untouched; add new art in dedicated sheets (`map1a_town_hub_extras_64px.png` and `map1a_village_npcs_64px.png`).
- Keep all generator scripts and verification screenshots inside `C:\Users\pc\.gemini\antigravity\brain\57080881-fb1e-4b08-99c6-8c2da6843c4c\scratch\`.
- Scene must remain saved cleanly (`isDirty: false`) with `compilationFailed: false`, `consoleErrors: 0`, `consoleWarnings: 0`.

## Approaches Considered
1. **Reuse existing 107 village sprites only**: Fastest, 100% uniform art, but repeating the same 5 cottages across `68 × 52` tiles fails to read as an iconic RPG central hub.
2. **Expand to `68 × 52` + craft dedicated 64px medieval landmark sheet + clean NPC sheet (Selected)**: Delivers unmistakable Guild Hall, Tavern, Blacksmith Forge, Apothecary, Wizard Tower, Windmill, Plaza Fountain, Watchtowers, Village Gate, Market Stalls, and 10 town NPCs while maintaining exact 64px pixel-art & shader parity with existing village buildings.

## District Layout (`X = -34..33`, `Y = -26..25`)
1. **North Highland & Ancient Gate (`Y = 14..25`)**: North river (`Y = 14`), West cliff waterfall (`X = -22`) & East cascade (`X = 23`), 3-tier cliff (`Y = 15..17`), wood bridge (`X = -1..0, Y = 14`), stone stair (`Y = 15..17`), Ruined Gate Arch (`Y = 18.4`), `VoidFog_PreSword`, `Spawn_FromMap1C`, `Portal_To_Map1C`, dense varied-scale pine/oak forest.
2. **Grand Fountain Square & Guild/Tavern Promenade (`X = -8..7, Y = -5..12`)**: `12 × 10` cobble plaza (`X = -6..5, Y = -5..4`), central animated Stone Fountain `(0, -0.3)`, Quest Board `(-4.2, 3.6)`, Adventurers' Guild Hall `(-6.5, 5.8)` + Elder Elen, Oak & Hearth Tavern `(6.5, 5.8)` + outdoor tables + Innkeeper, royal lantern avenue North.
3. **West Arcane Grove, Apothecary & Spirit Lake (`X = -34..-9, Y = -2..12`)**: Wizard Tower `(-17.5, 6.2)`, West Spirit Lilypad Lake `(-21.5, 2.2)` + Wooden Dock `(-18.8, 2.2)`, Apothecary Shop `(-13.0, 2.5)` + herb garden + Alchemist, NW Tudor House `(-13.5, 8.2)`, open West deep forest (`X = -34..-23`).
4. **East Market Quarter, Blacksmith Forge & Map 1B Road (`X = 8..33, Y = -3..12`)**: Cobble Market Square (`X = 9..17, Y = 1..5`) with 4 varied stalls (red, green, apothecary, armory) + Merchant, Blacksmith Forge `(13.8, 7.2)` with live animated hearth fire/embers/smoke + Blacksmith, East river (`X = 23`), Stone Arch Bridge `(22.5, -0.5)` + East Guard, Ranger Scout `(26.5, 1.8)`, `Spawn_FromMap1B` `(26.5, 0.0)`, `Portal_To_Map1B` `(32.8, 0.0)`.
5. **SW Residential/Windmill & SE Terraced Farm (`X = -22..20, Y = -11..-4`)**: Windmill `(-18.5, -6.5)` + golden crops, SW Woodshed Cottage `(-11.5, -6.8)` + Dormer Cottage `(-14.5, -10.8)` + Villager; SE Thatch Cottage `(10.5, -6.2)` + Red Barn `(15.5, -6.2)` + fenced terraced fields + Farmer; low terraced cliff at `Y = -12` with South wood stair (`X = -1..0`) and SE waterfall pond step (`X = 23`).
6. **South Training Yard & Medieval Village Gate (`X = -34..33, Y = -26..-13`)**: Open combat/training yard (`X = -8..8, Y = -20..-14`) with animated Campfire + embers/smoke, weapon racks, dummies, barricades, `EnemySpawn_01..04`; SE Lilypad Pond `(23.5, -15.5)`; Medieval Village South Gate `(0, -23.2)` flanked by twin Watchtowers `(±4.0, -23.2)`, palisade fence, Guard Captain `(-2.1, -22.2)`, `Spawn_FromSouth` `(0, -24.2)`, `Entry_South_VillageGate` `(0, -25.4)`.
