# Synced Crystal Water & 4-Period Day/Night Time System Design Spec

**Date:** 2026-12-24
**Status:** Approved by user (`"đúng ý tôi làm đi"`)

## Intent & Why
Unify every freshwater body across `Map1A_MocKhe` (North River, West Spirit Stream, East River, 4 Waterfalls, Plaza Fountain, and SE Lilypad Pond) so they share the exact crystal-clear, pebbly-riverbed, reflective aesthetic of `SpiritLake_West_Crystal`, and introduce a smooth 4-period Day/Night time system (**Sáng / Trưa / Chiều / Tối**) synced across outdoor maps (`Map1A_MocKhe` & `Map1B_SwordGlade`) with a compact medieval HUD clock and instant-jump hotkeys.

## Goals
- Upgrade `Sprite-Lit-WaterFlow.shader` so rivers, streams, waterfalls, and the Plaza Fountain show a pixel-snapped sunlit sandy/pebbly submerged riverbed through translucent aqua water matching `SpiritLake_West_Crystal`, and respond seamlessly to global sunset (`_GlobalSunsetAmount`) and moonlit night (`_GlobalNightAmount`) uniforms.
- Upgrade `Sprite-Crystal-LakeSurface.shader` to add warm golden-amber sunset reflections (`_GlobalSunsetAmount`) alongside daytime crystal water and moonlit starry night.
- Upgrade `Lake_Lilypad_SE` (`Map1A` SE farm) into `SpiritLake_SE_Crystal` (`5 × 4` tiles @ 64 PPU, `Assets/Sprites/Environment/Chapter1/map1a_spirit_pond_se_64px.png`): layered translucent pond bed (sand, gravel, stones), swaying underwater seaweed, 3 swimming pixel fish, `SpriteMask`-clipped shoreline & `Player_Aren` reflections, floating lilypads/lotus, gapless `PolygonCollider2D`, and `SpiritLakeController`.
- Create `GameTimeOfDayManager` (`Assets/Scripts/Core/GameTimeOfDayManager.cs`) persisting across scenes (`DontDestroyOnLoad`) with a smooth 24h cycle (`360s` = 6 real min/day, starting at `11.5h` Trưa) driving 4 named periods (**Sáng 05:30–10:30**, **Trưa 10:30–15:30**, **Chiều 15:30–19:00**, **Tối 19:00–05:30**) on `Map1A_MocKhe` & `Map1B_SwordGlade` (preserving fixed twilight/boss lighting on `Map1C_TempleGate` & `Map1D_BossArena`).
- Synchronize 5 atmosphere layers with the clock: `Global Light 2D`, `MapShadowController` (sun azimuth, length, tint, opacity), Cloud & Sun atmosphere overlays, lanterns/lit windows/`WarmGlowHalo` (`Light2DFlicker` scaling up at Dusk/Night while Campfire & Forge stay blazing 24/7), and all water shaders + `SpiritLakeController`s.
- Add compact medieval pixel-framed top-right HUD clock (`Assets/Scripts/UI/TimeOfDayHud.cs`) showing period icon + Vietnamese label (*Sáng / Trưa / Chiều / Tối*) + `HH:MM` + `[F5-F8]` hotkeys (`F5`=Sáng, `F6`=Trưa, `F7`=Chiều, `F8`=Tối, `F9`=Pause/Resume).

## Non-Goals & Anti-Goals
- Do NOT alter `Map1C_TempleGate`'s dark corrupted blight pools or `Map1C`/`Map1D`'s fixed boss/temple atmosphere.
- Do NOT add gameplay mechanics tied to time (NPC schedules, sleeping, fishing, enemy night spawns).
- Do NOT modify `Packages/`, `ProjectSettings/`, `chapter1_moc_khe_village_64px.png`, or `map1a_town_hub_extras_64px.png`.
- Anti-goals: color seams where rivers enter crystal lakes, pitch-black unplayable night, bright sunlit shadows at midnight, flickering/fighting `Light2DFlicker` vs time-of-day scaling, or Unity console errors/warnings.

## Constraints
- Unity 6.3 LTS (`6000.3.30f1`), URP 2D, Linear color space, New Input System (`UnityEngine.InputSystem.Keyboard`).
- Zero extra cameras or RenderTextures.
- Both `Map1A_MocKhe.unity` and `Map1B_SwordGlade.unity` remain cleanly saved (`isDirty: false`) with `0` console errors and `0` console warnings.
