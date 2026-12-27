# Thung Lũng Vạn Mộc — `PROJECT_CONTEXT.md`

> Read-only technical handoff generated from live disk state on `2026-12-27` (HEAD `0a69799`). Every path, class, enum, scene, keybinding, and API below was verified directly from source files. Items not directly confirmable from disk are marked `[Unverified]`.

---

## 1. Project Snapshot & Tech Stack

- **Game Title:** Thung Lũng Vạn Mộc (`ProjectSettings.asset` still has default `productName: My project`, `companyName: DefaultCompany`, `bundleVersion: 1.0`).
- **Unity Version:** `6000.3.30f1` (`2fdaaa454674`) — Unity 6.3 LTS (`ProjectSettings/ProjectVersion.txt`).
- **Render Pipeline:** URP 2D (`com.unity.render-pipelines.universal: 17.3.0`), `Assets/Settings/Renderer2D.asset` configured with:
  - `m_TransparencySortMode: 3` (`CustomAxis`)
  - `m_TransparencySortAxis: {x: 0, y: 1, z: 0}` (Y-sorting)
  - `m_LightRenderTextureScale: 0.5`, `m_UseDepthStencilBuffer: 1`
- **Input System:** New Input System **ONLY** (`activeInputHandler: 1` in `ProjectSettings/ProjectSettings.asset`, `com.unity.inputsystem: 1.20.1`). Input asset: `Assets/Settings/InputSystem_Actions.inputactions`.
- **UI Framework:** UGUI (`com.unity.ugui: 2.0.0`, `Canvas` + `Text` + `Image` + `Button` + `Slider` + `InputSystemUIInputModule`). **No TextMeshPro**; fonts are served via `GameFontProvider` (`Roboto-Black/Bold/Medium.ttf`, `dearpix-1-94.otf`). Legacy `OnGUI` remains in 3 scripts (`ScenePortalTrigger`, `SwordAltarInteractable`, `TeleportPedestalInteractable`).
- **Key Packages (`Packages/manifest.json`):**
  - 2D: `com.unity.2d.animation: 13.0.6`, `com.unity.2d.aseprite: 3.0.2`, `com.unity.2d.psdimporter: 12.0.2`, `com.unity.2d.sprite: 1.0.0`, `com.unity.2d.spriteshape: 13.0.0`, `com.unity.2d.tilemap: 1.0.0`, `com.unity.2d.tilemap.extras: 6.0.3`, `com.unity.2d.tooling: 1.0.4`
  - Rendering/Core: `com.unity.render-pipelines.universal: 17.3.0`, `com.unity.timeline: 1.8.13`, `com.unity.ugui: 2.0.0`, `com.unity.inputsystem: 1.20.1`
  - Modules of note: `audio`, `physics2d`, `particlesystem`, `tilemap`, `video`, `jsonserialize`, `imgui`, `uielements`
- **Pixel-Art / PPU Conventions:**
  - `FilterMode.Point`, `Uncompressed`, `mipmapEnabled = false`, `SpriteMeshType.FullRect`, `Clamp`.
  - Chapter 1 64px maps/characters/props/anim strips (`MocKheVillage64`, `MocKheSwordGlade64`, `MocKheTempleGate64`, `Map1B/1C/1D_Upgraded`, `ArenSmooth`): **PPU = 64**.
  - `EnvironmentFX`, legacy 32px sheets, and `Assets/Sprites/VFX/Skills/`: **PPU = 32**.
  - Procedural / UI 9-slice sprites (`EscMenuHud`, `PlayerStatusHud`, `UiThemeSetupEditor`): typically **PPU = 100**.
  - Default resolution: `1920x1080` (`defaultScreenWidth` / `defaultScreenHeight`).
- **Git Branch:** `wip/aren-ui-skills-dec25` (tracking `origin/wip/aren-ui-skills-dec25`).
- **Last 10 Commits (`git log -n 10 --oneline`):**
  ```text
  0a69799 cutscene lay kiem
  6b77a02 quest + model npc + save theo o
  55b0555 sua lai quai
  f77898c fix menu
  aacad62 merge: pull Main Menu & updated SFX from v2-local-aren
  3c6660d wip: ESC UI, pixel campfires, audio SFX, skills Q/R/C
  6f2d4af scene main menu, sua lai sound sfx
  669783b Resolve Map1D conflict and commit Chapter 1 audio/map updates
  b77cbdb wip: local roll + step 1-2 + ui rework
  e7d70cf them SFX
  ```

---

## 2. Project Directory Map

```text
Assets/
  _Game/
    Art.zip
    Resources/
      ArenChibiResources.asset
      UiThemeConfig.asset
    Shaders/                     # 33 custom HLSL/URP 2D shaders (shadows, water, fire, fog, Map1B/1C/1D VFX)
  Animations/
    Chapter1/                    # 6 AnimatorControllers + 18 .anim clips (Slime, Wolf, Boss, Brazier, SwordPull, Portal)
  Audio/
    Music/                       # 6 .ogg BGM (MainMenu, Map1A Day/Night, Map1B, Map1C, Map1D)
    SFX/
      Combat/                    # 15 .wav (slash 1-3, draw/sheathe, altar pull, hit 1-2/heavy, hurt, 5 skill SFX)
      Enemy/                     # 3 .wav (dissolve, wolf, wisp)
      Movement/                  # dash + legacy walk/sprint + Footsteps/{Grass,Stone,Wood}/ (24 surface WAVs)
      UI/                        # 11 .wav (menu open/close, tab, click, skill up/refund/equip, tick, error, save, tp)
  Fonts/                         # dearpix-1-94.otf, Roboto-Black.ttf, Roboto-Bold.ttf, Roboto-Medium.ttf
  Materials/
    ArenChibi/                   # LitFlash, WhiteFlash, Slash, Particles
    Atmosphere/                  # Map1A CloudShadows & SunAtmosphere
    FX/                          # Campfire embers/smoke, fire flame, glow halos, falling leaves, lit window
    Map1B_Upgraded/              # 13 materials (shadows, calm clouds/sun, sway, shrine shimmer, wisps)
    Map1C_Upgraded/              # 23 materials + Profile_Map1C_Corrupted.asset (VolumeProfile)
    Map1D_Upgraded/              # 16 materials + Profile_Map1D_BossArena.asset [Unverified exact count]
    Shadows/                     # Map1A cast/contact shadow materials
  Prefabs/
    Chapter1/                    # Boss_Guardian, Monster_CorruptedWolf, Monster_ForestSlime, Prop_TempleBrazier,
                                 # VFX_SwordPull, VFX_TeleportPortal
    Player/                      # Player_Aren.prefab
  Resources/                     # Chapter1AudioLibrary, GameEnemyConfig, GameFontConfig, GamePlayerConfig, SkillVfxLibrary
  Scenes/                        # MainMenu, Map1A_MocKhe, Map1B_SwordGlade, Map1C_TempleGate, Map1D_BossArena, SampleScene
  Scripts/
    Core/                        # 19 scripts (audio, multi-slot save, settings, checkpoint, quest/driver, camera, combat feel, portals, configs)
    Editor/                      # 13 scripts (map/menu builders, pixel slicer, audio/font/UI setup, postprocessor)
    Environment/                 # 23 scripts (campfires, checkpoints, dummies, story clues, sword cutscene, water, shadows, ambient FX)
    NPC/                         # 7 scripts (enemy AI, spawner, VFX factory, overhead HP bar, hit juice, village NPCs, boss marker)
    Player/                      # 6 scripts (ArenPlayerController, ArenSkillController, SkillCatalog, PlayerProgressState, visuals)
    UI/                          # 14 scripts (MainMenu, EscMenuHud, SaveSlotMenuHud, DialogueBoxHud, QuestTrackerHud, status/boss/clock HUDs)
  Settings/                      # Renderer2D.asset, UniversalRP.asset, DefaultVolumeProfile.asset, InputSystem_Actions
  Sprites/
    Characters/                  # Aren, ArenChibi, ArenSmooth, Chapter1 (enemies/boss), NPCs (redrawn map1a_village_npcs_64px.png)
    Environment/                 # Backgrounds, Chapter1 (village/glade/temple + Map1B/1C/1D_Upgraded), Checkpoints, EnvironmentFX
    Tilesets/                    # [Unverified inner layout]
    UI/                          # Character, Inventory, Map, Panels, Quests, Skills, Slots, System, Tabs, Talents
    VFX/Skills/                  # 18 custom pixel-art PNGs for 5 active skills + crit/lifesteal sparks
  Tilemaps/
    MocKheVillage64/             # Tile_*.asset for Map 1A
    MocKheSwordGlade64/          # Tile_*.asset for Map 1B
    MocKheTempleGate64/          # Tile_*.asset for Map 1C
  Video/
    ThungLungVanMoc_MainMenu_Loop.mp4
Docs/
  superpowers/specs/             # 3 design specs: campfire-save-slots, chapter1-npc-quests, map1b-sword-pull-cutscene
```

---

## 3. Scenes, Build Settings & Runtime Flow

### Build List (`ProjectSettings/EditorBuildSettings.asset`)
| # | Enabled | Path | Role |
|---:|:---:|---|---|
| 0 | Yes | `Assets/Scenes/MainMenu.unity` | Title screen with looping MP4 background, Settings, Continue / New Game |
| 1 | Yes | `Assets/Scenes/Map1A_MocKhe.unity` | Safe village hub (Day/Night cycle, free Shift sprint, Training Yard dummies, village campfire) |
| 2 | Yes | `Assets/Scenes/Map1B_SwordGlade.unity` | Ancient Sword Glade (Sword Altar unlock, RandomEnemySpawner, glade campfire) |
| 3 | Yes | `Assets/Scenes/Map1C_TempleGate.unity` | Corrupted Temple Gate (pre-Boss campfire `cp_map1c_preboss`, Teleport Pedestal to 1D) |
| 4 | Yes | `Assets/Scenes/Map1D_BossArena.unity` | Boss Arena (`Boss_Guardian`, Boss HP bar, return portal to `Map1C`) |
| 5 | Yes | `Assets/Scenes/SampleScene.unity` | Default Unity template scene (still enabled in build settings) |

### High-Level Flow
- **Entry:** `MainMenu.unity` → `"Chơi mới"` (`GameSaveSystem.PrepareNewGameState()` starts a clean in-memory run **without wiping** any existing save slots; destroys existing `Player_Aren`, resets `PlayerProgressState`, `CheckpointManager`, `QuestSystem`, sets `SaveSystem.SuppressAutoLoadOnAwake`, sets time to `11.5h`) → loads `Map1A_MocKhe`.
- **Continue:** `MainMenu.unity` → `"Tiếp tục"` (enabled whenever `SaveSystem.HasAnySave()` is true) opens `SaveSlotMenuHud` in `MainMenuLoad` mode to pick from Slots `1..4` (`GameSaveSystem.LoadSlotIntoGameplay(...)` / `PrepareLoadSlotState(...)`).
- **Map Transitions:** `ScenePortalTrigger` (1A ↔ 1B ↔ 1C) sets `PendingSpawnMarker`; if `requireSwordUnlocked && !HasSword`, shows toast warning about Sương Rỗng blocking the North Gate (throttled `3.2s`) instead of silently failing. `TeleportPedestalInteractable` (1C → 1D, return via `Map1CReturnSpawnAnchor`).
- **Map1A / Map1C Scene Updates (`6b77a02`):** `Map1A_MocKhe.unity` wires `Interact_NoticeBoard` (`StoryClueKind.VillageNoticeBoard`) and redrawn 10-NPC village cast (`VillageNpcInteractable`); `Map1C_TempleGate.unity` wires `Interact_MiraBackpack` and `Interact_JournalPage` (`StoryClueInteractable`).
- **Map1B Sword Pull Cutscene (`0a69799`):** Interacting (`[E]`) with `SwordAltarInteractable` when `!HasSword` triggers `SwordPullCutsceneController.Play(...)` (~7.5s, 4-act pure 2D pixel cutscene with Hold-to-Skip `Space`/`ESC` `0.55s`, `CameraFollow2D` cinematic pan/zoom override, frozen enemies repelled safely by shockwave, and all gameplay HUDs hidden).
- **Death & Respawn:** `ArenPlayerController.TriggerDeath()` clears skill buffs/cooldowns → after `deathLockDuration` (`0.80s`), `CheckpointManager.ResolveDeathRespawnTarget(...)` sends Aren to `cp_map1c_preboss` if dying inside `Map1D_BossArena`, else to `LastCheckpointId`. Clears `Map1CReturnSpawnAnchor` so return redirects never override death respawn.

### Persistent (`DontDestroyOnLoad`) Singletons & Lifecycle
| Script | Bootstrap | Behavior |
|---|---|---|
| `PlayerProgressState` | Lazy `Instance` | Persists stats, sword unlock, level/EXP, skill/talent ranks, equipped `3+3` slots, checkpoints, defeated bosses. Respects `SaveSystem.SuppressAutoLoadOnAwake` so New Game isn't overwritten. |
| `ArenPlayerController` | Placed / `GamePlayerConfig` | `DontDestroyOnLoad`; **self-destructs** when `MainMenu` loads (`sceneLoaded`). Exposes cutscene choreography helpers (`BeginCutsceneControl()`, `MoveCutsceneStep()`, `PlayCutsceneShowcaseSlash()`, `EndCutsceneControl()`). |
| `CheckpointManager` | `AfterSceneLoad` (`[DefaultExecutionOrder(-60)]`) | Ensures scene checkpoint exists, owns post-load campfire spawn placement coroutine, resets `Chapter1QuestDriver.ResetSessionClues()` on fresh save. |
| `QuestSystem` | Lazy `Instance` | Holds accepted quests, templates, and objective tracking; supports retroactive sync (`IsReadyToTurnIn()`, `GetPrimaryTrackedQuest()`). |
| `Chapter1QuestDriver` | Auto-init / Lazy | Syncs Chapter 1 quest progress across `sceneLoaded`, `OnSwordAcquired`, enemy defeats, and `StoryClueInteractable` inspections. |
| `GameAudioManager` | Scene / Lazy | Dual-deck BGM crossfade + SFX voice pool + UI SFX voice (`ignoreListenerPause = true`). |
| `GameSettingsManager` | `BeforeSceneLoad` | Spawns `GameSettingsFocusWatcher` (`DDOL`) for mute-when-unfocused. |
| `GameTimeOfDayManager` | Placed in scene | `DDOL`; active only on cycle scenes (Map1A/1B). |
| `CombatFeelManager` | Lazy `Instance` | Hitstop (`Time.timeScale`), camera shake, dust/spark particles, combo readout. |
| `EscMenuHud` | `AfterSceneLoad` | 6-tab pause/menu canvas (`sortingOrder = 100`) + top-most `Toast_HUD_Canvas` (`sortingOrder = 150`). |
| `SaveSlotMenuHud` | Lazy / Auto | Reusable Campfire Rest Menu & 4-slot Save/Load/Delete overlay (`IsMenuOpen`, `RecentlyClosed`). |
| `DialogueBoxHud` | Lazy / Auto | Fantasy NPC dialogue overlay with typewriter effect (`IsDialogueOpen`, `RecentlyClosed`). |
| `QuestTrackerHud` | Lazy / Auto | Right-side live quest objective tracker below `TimeOfDayHud` (collapsible). |
| `PlayerStatusHud` | `AfterSceneLoad` | Top-left HP/Stamina/EXP + `[Q][R][C]` skill bar (`sortingOrder = 52`). Auto-hides on `MainMenu`, `EscMenuHud.IsMenuOpen`, or `SwordPullCutsceneController.IsPlaying`. |
| `BossHealthBarHud` | `AfterSceneLoad` | Bottom-center Boss HP bar (visible only when a living `isBoss` enemy is active). |
| `CheckpointInteractable` | Per-scene | Shares a static `DDOL` `[CampfirePrompt_HUD_Canvas]` (`sortingOrder = 55`). |

---

## 4. Core Systems Architecture

### Player, Controls, Combat, Skills & Talents
- **Controls (New Input System in `ArenPlayerController.BuildInputActions()`):**
  - Move: `WASD` / `Arrow Keys` / `Gamepad Left Stick`
  - Sprint: `Left Shift` / `Right Shift` (free inside `Map1A_MocKhe`; drains `10/s` Stamina in combat maps)
  - Basic Attack (3-hit combo): `Left Click` / `J` / `Gamepad West` (blocked when pointer is over UGUI or `EscMenuHud.IsMenuOpen`; requires `HasSword`)
  - Interact: `E` / `F` / `Gamepad South`
  - Dodge Roll: `Space` / `Gamepad East` (costs `25` Stamina, `dashIFrames = 0.24s`, `dashCooldown = 0.55s`, cancels attack Follow-Through)
  - Active Skills: `Q` (Slot 0), `R` (Slot 1), `C` (Slot 2)
  - ESC Menu: `Esc` toggle; `A`/`D` & `Left`/`Right` switch tabs
  - Time-of-Day quick test: `F5`–`F8` period switch, `F9` pause/resume (shown on `TimeOfDayHud`)
- **Base Stats & Progression (`PlayerProgressState.cs`):**
  - `baseMaxHP = 100` (`+5/level`), `baseAtk = 15` (`+1/level`), `baseCritChance = 0.06f`, `BaseCritDamageMultiplier = 1.32f`.
  - `maxStamina = 100`, `staminaRegenPerSec = 42`, `staminaRegenDelay = 0.65s`, `exhaustRecoverThreshold = 20`.
  - `maxLevel = 30`, `expBaseRequired = 100`, `expGrowthFactor = 1.15`. Each level grants `+1 unspentSkillPoints` and `+1 unspentTalentPoints` (dual independent pools). **No passive HP regen.**
  - Combined damage reduction capped at `MaxCombinedDamageReduction = 0.80f` (`MaxPassiveDamageReduction = 0.65f`).
- **5 Active Skills (`SkillCatalog.cs` + `ArenSkillController.cs`, single source of truth for UI & combat, Ranks `1..5`):**
  - `skill_piercing_dash` (**Đâm Xuyên**): `20` Stam, CD `4.6→3.0s`, `140%→240% ATK`, dash `3.2→4.0u`, `0.18s` i-frames, pierces corridor once/target.
  - `skill_whirlwind` (**Chém Xoáy**): `24` Stam, CD `5.6→4.0s`, `3×50%→4×68% ATK` (R4+ = 4 hits), R `1.63→1.95u`, `55%` move drift, radial knockback.
  - `skill_leap_slash` (**Nhảy Chém**): `26` Stam, CD `6.5→4.5s`, `180%→300% ATK`, leap `2.55→3.15u` (`0.30s`), AoE slam R `1.75→2.15u`.
  - `skill_guard` (**Hộ Thể**): `18` Stam, CD `8.5→5.7s`, DR `35%→63%`, knockback immunity, duration `2.5→4.5s`.
  - `skill_sword_wave` (**Sóng Kiếm**): `20` Stam, CD `4.2→2.6s`, `125%→205% ATK`, pierces `2→4` targets, range `6.4→8.8u`, stops on solid walls.
  - Aims toward cursor world position (New Input System pointer inside screen bounds), falling back to move/facing vector. Hits both `RpgEnemyController` and `TrainingDummyTarget`.
- **6 Passive Talents (`SkillCatalog.cs`, ONLY `equippedPassiveTalentIds[0..2]` apply, Ranks `1..5`):**
  - `talent_strength` (**Sức Mạnh**): `+6%→+30% ATK`
  - `talent_precision` (**Sắc Bén**): `+4%→+20% Crit Chance`, `+8%→+40% Crit DMG`
  - `talent_agility` (**Nhanh Nhẹn**): `+6%→+30% ASPD`, `+3%→+15% Move Speed`
  - `talent_serenity` (**Bình Tâm**): `+10→+50 Max Stamina`, `+5→+25/s Regen`
  - `talent_fortitude` (**Kiên Cường**): `+15→+75 Max HP`, `+5%→+25% DR` (clamps `CurrentHp <= MaxHP`, no free-heal exploit)
  - `talent_bloodblade` (**Huyết Kiếm**): `4%→12%` lifesteal on **real enemies only** (not training dummies), `+4%→+20% HP Orb drop`

### Progression, Checkpoints & Multi-Slot Save/Load System (4 Slots)
- **Unified 4-Slot JSON Save System (`SaveSystem.cs`, `version = 3`):**
  - Stores 4 manual slots (`save_slot_1.json` .. `save_slot_4.json`) under `Application.persistentDataPath` with atomic temp-file writes.
  - **Legacy migration:** `EnsureLegacyMigrated()` automatically migrates legacy `save_slot0.json` into Slot 1 (`save_slot_1.json`) if Slot 1 does not yet exist.
  - `GameSaveData` (v3) adds slot-card metadata (`slotIndex`, `sceneName`, `locationDisplayName`, `activeQuestTitle`, `timeHours`, `defeatedMonsters`) alongside skills/talents, checkpoints, defeated bosses, and `acceptedQuests`.
  - Tracks `ActiveSlotIndex`, `SuppressAutoLoadOnAwake`, and `GetMostRecentSlotIndex()` + `SaveSlotSummary`.
  - `GameSaveSystem.cs` delegates `HasSaveData()`, `PrepareNewGameState()`, `PrepareLoadSlotState()`, and `LoadSlotIntoGameplay()` to multi-slot `SaveSystem`. **New Game does NOT delete existing save slots.**
- **Campfire Rest & Slot UI (`CheckpointManager.cs`, `CheckpointInteractable.cs`, `SaveSlotMenuHud.cs`):**
  - 3 checkpoints: `cp_map1a_village` (**Làng Mộc Khê**), `cp_map1b_glade` (**Kiếm Tràng**), `cp_map1c_preboss` (**Cổng Đền**, `isPreBossCheckpoint = true`).
  - Prompt pill: `"[E] Nghỉ, Lưu / Tải & Dịch chuyển"` (unlocked) / `"[E] Đốt lửa trại & Nghỉ"` (unlit). Guards against `EscMenuHud.IsMenuOpen`, `SaveSlotMenuHud.IsMenuOpen`, `SaveSlotMenuHud.RecentlyClosed`, and `DialogueBoxHud.IsDialogueOpen`.
  - Pressing `[E]` heals full, respawns regular scene enemies, unlocks/sets last checkpoint, plays `UiSfxId.Campfire_Save`, and opens `SaveSlotMenuHud.OpenCampfireMenu(cp)` with 4 choices: **Lưu Tiến Trình**, **Tải Tiến Trình**, **Bản Đồ & Dịch Chuyển** (opens `EscMenuTab.Map`), **Rời Khỏi [ESC]**.
  - `SaveSlotMenuHud` (`SaveSlotMenuMode`: Campfire / Save / Load / MainMenuLoad) is reused by Campfires, `MainMenuController` (`"Tiếp tục"`), and `EscMenuHud` (`Hệ Thống` → Load/Manage Slots). Includes overwrite/load/delete confirmation sub-modal.
- **Spawn Priority (`ArenPlayerController.MoveToPendingSpawnIfNeeded`):**
  1. `PendingCheckpointId` (handled by `CheckpointManager` coroutine after 1 frame)
  2. `HasPendingSpawnPosition` (`PendingSpawnPosition` from `GameSaveSystem` fallback)
  3. `PendingSpawnMarker` (portal marker name)
  4. `_useRespawnWorldPos` (fresh start reset)

### UI & HUD System
- **`MainMenuController.cs`:** Screen stack (`Main`, `Settings` [Audio/Display/Gameplay], `ConfirmNewGame`), looping MP4 background. `"Tiếp tục"` opens `SaveSlotMenuHud` 4-slot Load picker; `"Chơi mới"` starts cleanly without wiping existing save slots.
- **`SaveSlotMenuHud.cs`:** Unified Campfire Menu & 4-slot Save/Load/Delete overlay (`IsMenuOpen`, `RecentlyClosed`, `CurrentMode`).
- **`DialogueBoxHud.cs`:** Fantasy wood/gold NPC dialogue box with enlarged pixel portrait, typewriter effect, `[E]`/`Space`/Click advance, and quest Accept/Turn-in action buttons (`IsDialogueOpen`, `RecentlyClosed`).
- **`QuestTrackerHud.cs`:** Collapsible right-side live quest objective tracker below `TimeOfDayHud` (`IsCollapsed`, `SetCollapsed()`, `ToggleCollapsed()`). Hides on `EscMenuHud`, `MainMenu`, and cutscene.
- **`EscMenuHud.cs`:** 6 tabs (`EscMenuTab`):
  - `0: NHÂN VẬT` (profile, 2×4 live stat grid, 6 equipment filter shortcuts, 3+3 skill/talent slots)
  - `1: KỸ NĂNG` (5 active circles, 6 passive squares, action popup for Nâng Cấp / Hoàn Điểm / Trang Bị)
  - `2: TÚI ĐỒ` (9 category filters, 3 sorts — empty placeholder pending item system)
  - `3: NHIỆM VỤ` (quest journal wired to `QuestSystem`)
  - `4: BẢN ĐỒ` (illustrated `world_map_ch1`, progress tracker, flame pins, proximity-gated teleport)
  - `5: HỆ THỐNG` (Màn Hình / Âm Thanh capsule sliders / Điều Khiển / Thoát Game + **Tải / Quản Lý Ô Lưu** opening `SaveSlotMenuHud`)
  - Static flags: `EscMenuHud.IsMenuOpen`, `EscMenuHud.OnMenuVisibilityChanged`. Pauses gameplay (`Time.timeScale = 0f`).
- **HUD Widgets:**
  - `PlayerStatusHud`: Top-left plaque (Level, HP, Stamina, EXP) + `[Q][R][C]` skill bar (`sortingOrder = 52`). Auto-hides on `MainMenu`, `EscMenuHud.IsMenuOpen`, and `SwordPullCutsceneController.IsPlaying`.
  - `TimeOfDayHud`: Top-right clock badge; visible when `mgr.IsActiveOnCurrentScene && !EscMenuHud.IsMenuOpen && !SaveSlotMenuHud.IsMenuOpen && !SwordPullCutsceneController.IsPlaying && GameSettingsManager.ShowClockHud`.
  - `BossHealthBarHud`: Bottom-center bar during living Boss encounters; hides on `EscMenuHud.IsMenuOpen`.
  - `MinimapHud`: **Retired stub** (destroys itself on `Awake`; no corner minimap or RenderTexture).

### Audio, VFX, Lighting & Time of Day
- **`GameAudioManager.cs`:**
  - Dual-deck BGM crossfade (`MainMenu` uses `bgmMap1ADay`; `Map1A` crossfades Day/Night based on `TimePeriod.Toi`).
  - Surface-aware footsteps (`FootstepSurface.Grass / Stone / Wood`) cached once per scene from `Tilemap_Plaza` and bridge/pier/stairs/dais `SpriteRenderer` bounds.
  - Pooled SFX voices (`sfxPoolSize = 8`) + dedicated `UI_SFX_Voice` (`ignoreListenerPause = true`).
  - **Both** UI SFX APIs exist post-merge: `PlayUiSfx(UiSfxId)` (11 WAVs in `Assets/Audio/SFX/UI/` + normalized runtime fallbacks) and `PlayUiHover() / PlayUiClick() / PlayUiBack()` (procedural tones used by Main Menu).
  - Skill SFX router: `PlaySkillSfx(skillId, isSecondaryImpact)`.
- **`GameSettingsManager.cs`:** Central `PlayerPrefs` keys (`TLVM_Set_*`) for Master/BGM/SFX/Mute/MuteUnfocused, DisplayMode/Resolution/VSync/FPS/Quality, ScreenShake/ShowDamageNumbers/ShowClockHud.
- **`GameTimeOfDayManager.cs`:** Drives `TimePeriod` (`Sang`, `Trua`, `Chieu`, `Toi`), lighting tints, and window/lantern glow.
- **VFX & Shaders:** `SkillVfxLibrary.asset` holds 18 pixel-art sprites from `Assets/Sprites/VFX/Skills/`. `CombatFeelManager` manages hitstop (`0.032s` / `0.040s` unscaled), directional camera shake, slash smears, dust/spark particles (`TwoConstants` on all 9 velocity axes), and world-space combo damage popups.

### World, Enemies, Bosses, NPCs, Quests & Cutscenes
- **Enemies (`RpgEnemyController.cs`):** `EnemyArchetype` (`ForestSlime`, `CorruptedWolf`, `BossGuardian`). Supports HP/EXP orb drops (`PickupOrb`), respawn-at-home on campfire rest, boss defeated persistence (`boss_guardian_map1d`), overhead HP bars (`EnemyOverheadHealthBar`), telegraphs & attack VFX (`EnemyVfxFactory`), hit-flash/recoil (`EnemyCombatJuice`), and cutscene freeze + `PushAwayFromCutsceneShockwave(...)`.
- **Dynamic Spawner (`RandomEnemySpawner.cs`):** Used on `Map1B` and `Map1C` with preset rects, obstacle clearance, avoid points (player/checkpoint/interactables), and summon rift VFX.
- **Training Dummies (`TrainingDummyTarget.cs`):** Auto-attaches at runtime to `TrainingDummy_*` objects in `Map1A_MocKhe` (`TrainingDummy_South`, `TrainingDummy_South_2`). Never dies, never grants lifesteal.
- **Chapter 1 Village NPCs (`VillageNpcInteractable.cs` + redrawn `map1a_village_npcs_64px.png`):** 10 cohesive pixel-art villagers (`ElderElen`, `Blacksmith`, `Innkeeper`, `Merchant`, `Alchemist`, `GuardCaptain`, `GuardEast`, `RangerScout`, `Farmer`, `Villager`) with breathing motion, auto-facing toward Aren, floating nameplates, and overhead quest markers (`!` yellow, `?` yellow turn-in, `?` gray in-progress).
- **Chapter 1 Quest Line (`Chapter1QuestDriver.cs` + `QuestSystem.cs` + `StoryClueInteractable.cs`):**
  - Main 1 — `q_ch1_awakening` (**Lời Kêu Cứu Của Mộc Khê**, Elder Elen): Reach `Map1B`, pull Ancient Sword, defeat 3 corrupted enemies, report to Elen (`+80 EXP`).
  - Main 2 — `q_ch1_temple_boss` (**Dấu Vết Mira & Đài Thờ Cổ**, Elder Elen): Reach `Map1C`, inspect `Interact_MiraBackpack` & `Interact_JournalPage` (`StoryClueInteractable`), defeat `Boss_Guardian` (`Map1D`), report to Elen (`+220 EXP`).
  - Side 1 — `q_side_wolf_hunt` (**Truy Quét Sói Tha Hóa**, Garrick, post-sword): Defeat 4 Corrupted Wolves (`+100 EXP`).
  - Side 2 — `q_side_blight_samples` (**Mẫu Tinh Thể Sương Rỗng**, Lyra, post-sword): Collect 3 blight samples from slimes/corrupted foes (`+80 EXP`).
  - Retroactive sync (`SyncRetroactiveProgress()`) prevents soft-locks if objectives are completed out of order.
- **Map1B Sword-Pull Cutscene (`SwordPullCutsceneController.cs` + `SwordAltarInteractable.cs` + `SwordPullCeremonyVfx.cs`):**
  - ~7.5s 4-act pure 2D pixel cinematic when pulling the Ancient Sword for the first time (`!HasSword`): Act 1 approach/letterbox/zoom → Act 2 pull tension/rune circle/inward motes → Act 3 hitstop/white-gold flash/holy light pillar/enemy shockwave pushback/heroic test slash/Awakening banner (`KIẾM CỔ THỨC TỈNH`) → Act 4 dissolve/restore.
  - Hold `Space` or `ESC` (`0.55s`) to skip cleanly. Exposes `IsPlaying` & `RecentlyFinished` guards used across HUDs, menus, player, and enemies.
- **Other Interactables:** `CheckpointInteractable`, `TeleportPedestalInteractable` (`Map1C` ↔ `Map1D`), `VoidFogPreSwordGate`, `ScenePortalTrigger`.
- **Inventory/Items:** UI tab exists in `EscMenuHud`, runtime item storage/pickup database is not yet implemented (`inventoryItemIds` & `gold` fields exist in `GameSaveData`).

---

## 5. Complete Script Index (82 `.cs` Files)

### `Assets/Scripts/Core/` (19 files)
| File Path | Main Class/Enum | Responsibility | Key Public API / Events / Dependencies |
|---|---|---|---|
| `Assets/Scripts/Core/ArenChibiResources.cs` | `ArenChibiResources : ScriptableObject` | Combat VFX/sword pose asset refs | Sprite/Material fields loaded by `CombatFeelManager` |
| `Assets/Scripts/Core/CameraFollow2D.cs` | `CameraFollow2D : MonoBehaviour` | Smooth pixel-safe camera follow + bounds + shake + cutscene override | `BeginCinematicOverride()`, `UpdateCinematicOverride()`, `EndCinematicOverride()`, `SnapEndCinematicOverride()`, `ConfigureBounds()`, `SnapToTargetImmediate()` |
| `Assets/Scripts/Core/Chapter1AudioLibrary.cs` | `UiSfxId`, `FootstepSurface`, `Chapter1AudioLibrary` | Audio clip registry SO | `GetUiClip(UiSfxId)`, BGM/Combat/Skill/Footstep/UI clip fields |
| `Assets/Scripts/Core/Chapter1QuestDriver.cs` | `Chapter1QuestDriver` | Syncs Chapter 1 quest objectives from world events | `Instance`, `SyncRetroactiveProgress()`, `NotifyEnemyDefeated()`, `NotifyStoryClueInspected()`, `ResetSessionClues()` |
| `Assets/Scripts/Core/CheckpointManager.cs` | `CheckpointDefinition`, `CheckpointManager` | Persistent checkpoint registry & spawn handoff | `Definitions[]`, `ActiveStandingCheckpoint`, `RestAtCheckpoint()` (opens `SaveSlotMenuHud`), `TryTeleportToCheckpoint()`, `ResolveDeathRespawnTarget()` |
| `Assets/Scripts/Core/CombatFeelManager.cs` | `CombatFeelManager` | Hitstop, shake, slash smears, particles, combo text | `Instance`, `CurrentShakeOffset`, `TriggerHitstop()`, `TriggerCameraShake()`, `RegisterCombatHit()`, `SpawnSlashArc()`, `SpawnThrustStreak()`, `SpawnDustBurst()`, `SpawnHitSparks()` |
| `Assets/Scripts/Core/GameAudioManager.cs` | `GameAudioManager` | Dual-deck BGM, surface footsteps, SFX & UI audio | `Instance`, `ApplySettingsMix()`, `SetMaster/Bgm/SfxVolume()`, `PlayFootstep()`, `PlaySlash()`, `PlayCombatHit()`, `PlaySkillSfx()`, `PlayUiSfx(UiSfxId)`, `PlayUiHover/Click/Back()` |
| `Assets/Scripts/Core/GameEnemyConfig.cs` | `GameEnemyConfig : ScriptableObject` | Resources-backed enemy prefab registry | `LoadPrefab(EnemyArchetype)` |
| `Assets/Scripts/Core/GameFontConfig.cs` | `GameFontConfig`, `GameFontProvider` | Centralized font registry (Roboto / dearpix) | `DisplayFont`, `PrimaryFont`, `UiBoldFont`, `UiBodyFont`, `ApplyToTextMesh()` |
| `Assets/Scripts/Core/GamePlayerConfig.cs` | `GamePlayerConfig : ScriptableObject` | Resources-backed `Player_Aren` prefab ref | `LoadPlayerPrefab()` |
| `Assets/Scripts/Core/GameSaveSystem.cs` | `GameSaveSystem`, `SaveData` | Bridge delegating New Game / Continue / Slot Load to multi-slot `SaveSystem` | `HasSaveData()`, `PrepareNewGameState()`, `PrepareLoadSlotState()`, `LoadSlotIntoGameplay()`, `PrepareContinueState()`, `SaveCurrentProgress()` |
| `Assets/Scripts/Core/GameSettingsManager.cs` | `GameDisplayMode`, `GameSettingsManager`, `GameSettingsFocusWatcher` | Persistent audio/display/gameplay settings | `EnsureInitialized()`, `SetAudio()`, `SetDisplay()`, `SetGameplay()`, `ResetToDefaults()`, `OnSettingsChanged` |
| `Assets/Scripts/Core/GameTimeOfDayManager.cs` | `TimePeriod`, `GameTimeOfDayManager` | Day/Night cycle & lighting tints | `Instance`, `CurrentPeriod`, `TimeHours`, `IsActiveOnCurrentScene`, `SetTimeHours()`, `SetPaused()` |
| `Assets/Scripts/Core/Map1CReturnSpawnAnchor.cs` | `Map1CReturnSpawnAnchor` | Return spawn redirect from Map 1D → 1C | `ClearReturnRedirect()` |
| `Assets/Scripts/Core/PickupOrb.cs` | `PickupOrbType`, `PickupOrb` | Runtime pixel-art HP/EXP pickup orbs | `Spawn(PickupOrbType, Vector3, int)` |
| `Assets/Scripts/Core/QuestSystem.cs` | `QuestCategory`, `QuestObjectiveData`, `QuestEntryData`, `QuestSystem` | Quest tracker, templates, turn-in checks | `Instance`, `AcceptedQuests`, `RegisterQuestTemplate()`, `IsQuestActive()`, `IsReadyToTurnIn()`, `GetPrimaryTrackedQuest()`, `AcceptQuest()`, `AcceptCustomQuest()` |
| `Assets/Scripts/Core/SaveSystem.cs` | `SkillRankSaveEntry`, `GameSaveData`, `SaveSlotSummary`, `SaveSystem` | Multi-slot (1–4) atomic JSON save (`save_slot_1..4.json`) + legacy migration | `ActiveSlotIndex`, `SuppressAutoLoadOnAwake`, `HasSlot()`, `HasAnySave()`, `GetMostRecentSlotIndex()`, `EnsureLegacyMigrated()`, `Save()`, `Load()`, `DeleteCurrentSave()` |
| `Assets/Scripts/Core/ScenePortalTrigger.cs` | `ScenePortalTrigger : IPlayerInteractable` | Cross-scene portal trigger + locked Sương Rỗng toast | `CanInteract()`, `Interact()` |
| `Assets/Scripts/Core/SkillVfxLibrary.cs` | `SkillVfxLibrary : ScriptableObject` | Holds 18 custom skill VFX sprites | `LoadOptional()` (`Resources/SkillVfxLibrary`) |

### `Assets/Scripts/Player/` (6 files)
| File Path | Main Class/Enum | Responsibility | Key Public API / Events / Dependencies |
|---|---|---|---|
| `Assets/Scripts/Player/ArenChibiVisuals.cs` | `ArenChibiVisuals`, `SwingPhase` | 78-frame smooth sprite animation, sword/scabbard layering, swing timeline | `IsSmoothActive`, `CurrentSwingPhase`, `SetSkillVisualOffset()`, `TriggerAttackSwing()`, `CancelActiveAttackForRoll()`, `UpdateClassicCombatVisuals()` |
| `Assets/Scripts/Player/ArenHybridEquipment.cs` | `ArenHybridEquipment`, `FrameSocket` *(global ns)* | Legacy modular socket equipment renderer | `ApplyFrame()`, `equippedWeaponSprite`, `equippedSlashFxSprite` |
| `Assets/Scripts/Player/ArenPlayerController.cs` | `ArenPlayerController` | Movement, sprint, roll, 3-hit combo, damage/death/respawn, input | `Instance`, `OnActiveSkillRequested`, `BaseAttackDamage`, `Skills`, `TakeDamage()`, `ResolveAimDirection()`, `TryTriggerActiveSkillSlot()`, `ClearInstanceReference()` |
| `Assets/Scripts/Player/ArenSkillController.cs` | `ArenSkillController` | Real combat execution & VFX for 5 active skills + shared hit pipeline | `TryCastSlot()`, `ApplyCombatHit()`, `TryDamageColliderOnce()`, `ClearAllSkillState()`, `IsGuardActive`, `ActiveGuardDamageReduction`, `OnGuardAbsorbedHit()` |
| `Assets/Scripts/Player/PlayerProgressState.cs` | `IPlayerInteractable`, `PlayerProgressState` | Single persistent stats/skills/checkpoint/boss state | `Instance`, `MaxHP`, `CurrentHp`, `MaxStamina`, `TotalBaseAttack`, `UpgradeSkill()`, `RefundSkill()`, `EquipSkillToSlot()`, `RecalculateTalentModifiers()`, `ApplyBloodbladeLifesteal()`, `ExportSaveData()` |
| `Assets/Scripts/Player/SkillCatalog.cs` | `SkillCatalog` | Single Source of Truth for 5 active & 6 passive Rank 1..5 formulas | `GetActiveSpec()`, `GetPassiveSpec()`, `FormatActiveSummary()`, `FormatPassiveSummary()`, `RollDamage()` |

### `Assets/Scripts/NPC/` (7 files)
| File Path | Main Class/Enum | Responsibility | Key Public API / Events / Dependencies |
|---|---|---|---|
| `Assets/Scripts/NPC/BossGuardianSpawnMarker.cs` | `BossGuardianSpawnMarker` | Scene marker for Boss spawn position | Marker MonoBehaviour |
| `Assets/Scripts/NPC/EnemyCombatJuice.cs` | `EnemyCombatJuice` | White→red hit flash, scale recoil, death beat | `TriggerHit()`, `TriggerDeathBeat()`; lazy-init `MaterialPropertyBlock` |
| `Assets/Scripts/NPC/EnemyOverheadHealthBar.cs` | `EnemyOverheadHealthBar` | World-space HP bar above non-boss enemies | Auto-initializes via `RuntimeInitializeOnLoadMethod` |
| `Assets/Scripts/NPC/EnemyVfxFactory.cs` | `EnemyTelegraphShape`, `EnemyVfxFactory`, telegraph/VFX runners | Procedural telegraphs, summon rifts, slime/wolf/boss attack VFX | Auto-init static factory |
| `Assets/Scripts/NPC/RandomEnemySpawner.cs` | `RandomEnemySpawner` | Zone-based validated enemy spawning on 1B/1C | `ConfigureForMap1B()`, `ConfigureForMap1C()`, `ActiveAliveCount`, `ActiveEnemies` |
| `Assets/Scripts/NPC/RpgEnemyController.cs` | `EnemyArchetype`, `RpgEnemyController` | AI, combat, drops, respawn, boss persistence, cutscene freeze/pushback | `IsBoss`, `IsDead`, `BossId`, `TakeDamage()`, `RespawnAtHome()`, `ConfigurePreset()`, `PushAwayFromCutsceneShockwave()` |
| `Assets/Scripts/NPC/VillageNpcInteractable.cs` | `VillageNpcId`, `VillageNpcInteractable : IPlayerInteractable` | 10 Map1A village NPCs (quest markers, auto-face, breathing, dialogue) | `ResolvedId`, `Configure()`, `CanInteract()`, `GetInteractPrompt()`, `Interact()` |

### `Assets/Scripts/UI/` (14 files)
| File Path | Main Class/Enum | Responsibility | Key Public API / Events / Dependencies |
|---|---|---|---|
| `Assets/Scripts/UI/BossHealthBarHud.cs` | `BossHealthBarHud` | Bottom-center Boss HP bar | Auto-bootstraps, hides when `EscMenuHud.IsMenuOpen` |
| `Assets/Scripts/UI/CrispUiText.cs` | `CrispUiText : Text` | Crisp pixel/Roboto UI text helper | Inherits `UnityEngine.UI.Text` |
| `Assets/Scripts/UI/DialogueBoxHud.cs` | `DialogueSession`, `DialogueBoxHud` | Fantasy wood/gold NPC dialogue overlay + typewriter | `IsDialogueOpen`, `RecentlyClosed`, `Instance`, `Show()`, `CloseIfOpen()` |
| `Assets/Scripts/UI/EscMenuHud.cs` | `EscMenuTab`, `EscMenuHud`, `MapPinData`, `ChapterMapData` | 6-tab pause/menu UI, capsule audio sliders, SaveSlot hook, top-most toast, fade overlay | `IsMenuOpen`, `OnMenuVisibilityChanged`, `OpenToTab()`, `CloseMenu()`, `ShowToast()`, `HideToastImmediate()`, `TriggerTransitionFade()` |
| `Assets/Scripts/UI/MainMenuController.cs` | `MainMenuScreenState`, `MainMenuController` | MainMenu screen stack, Settings tabs, 4-slot Continue picker | Wires `GameSettingsManager`, `GameSaveSystem`, `SaveSlotMenuHud`, `MainMenuVideoBackground` |
| `Assets/Scripts/UI/MainMenuVideoBackground.cs` | `MainMenuVideoBackground` | Looping MP4 video background player | Plays `Assets/Video/ThungLungVanMoc_MainMenu_Loop.mp4` |
| `Assets/Scripts/UI/MenuButtonStyleFX.cs` | `MenuButtonStyleFX` | Hover/press visual & SFX polish for menu buttons | Calls `GameAudioManager.PlayUiHover/Click` |
| `Assets/Scripts/UI/MinimapHud.cs` | `MinimapHud` | Retired stub (destroys itself on `Awake`) | Null/empty static properties for legacy refs |
| `Assets/Scripts/UI/PixelTextSpacing.cs` | `PixelTextSpacing : BaseMeshEffect` | Character/word spacing modifier for UGUI `Text` | `Configure(charSpacing, wordSpacing)` |
| `Assets/Scripts/UI/PlayerStatusHud.cs` | `PlayerStatusHud` | Top-left HP/Stamina/EXP + `[Q][R][C]` skill bar | `Instance`, `SetSkillCooldown()`, `RefreshEquippedSkills()`, `FlashSkillUnavailable()`; hides during cutscene |
| `Assets/Scripts/UI/QuestTrackerHud.cs` | `QuestTrackerHud` | Collapsible right-side live quest objective HUD | `Instance`, `IsCollapsed`, `SetCollapsed()`, `ToggleCollapsed()` |
| `Assets/Scripts/UI/SaveSlotMenuHud.cs` | `SaveSlotMenuMode`, `SaveSlotMenuHud` | Unified Campfire Menu & 4-slot Save/Load/Delete overlay | `IsMenuOpen`, `RecentlyClosed`, `CurrentMode`, `Instance`, `OpenCampfireMenu()`, `OpenSlotPicker()`, `CloseAll()` |
| `Assets/Scripts/UI/TimeOfDayHud.cs` | `TimeOfDayHud` | Top-right clock badge (`Sáng/Trưa/Chiều/Tối`) | Respects `!EscMenuHud.IsMenuOpen && !SaveSlotMenuHud.IsMenuOpen && !SwordPullCutsceneController.IsPlaying && ShowClockHud` |
| `Assets/Scripts/UI/UiThemeConfig.cs` | `UiThemeConfig : ScriptableObject` | Sprite & campfire material slots for ESC Menu | `LoadOptional()`, `GetTabIcon()`, `GetSkillIcon()`, `GetFilterIcon()` |

### `Assets/Scripts/Environment/` (23 files)
| File Path | Main Class/Enum | Responsibility | Key Public API / Events / Dependencies |
|---|---|---|---|
| `Assets/Scripts/Environment/ArenaAmbientParticlesFX.cs` | `ArenaAmbientParticlesFX` | Map 1D ambient abyss particles | MonoBehaviour |
| `Assets/Scripts/Environment/CampfireEmbersFX.cs` | `CampfireEmbersFX` | Campfire ember & smoke `ParticleSystem` wrapper | `SetEmitting()`, `SetSmokeSystem()` |
| `Assets/Scripts/Environment/CheckpointInteractable.cs` | `CheckpointInteractable : IPlayerInteractable` | Unified pixel-art campfire checkpoint + centered UGUI `[E]` pill | `Configure()`, `RefreshVisualState()`, `SpawnWorldPosition`, `IsPlayerInsideTrigger` |
| `Assets/Scripts/Environment/ContactShadowElement.cs` | `ContactShadowElement` | Ground contact shadow helper | MonoBehaviour |
| `Assets/Scripts/Environment/CorruptedAmbientParticlesFX.cs` | `CorruptedAmbientParticlesFX` | Map 1C corrupted spores/particles | MonoBehaviour |
| `Assets/Scripts/Environment/GladeAmbientParticlesFX.cs` | `GladeAmbientParticlesFX` | Map 1B glade wisps/pollen particles | MonoBehaviour |
| `Assets/Scripts/Environment/LakeFishController.cs` | `LakeFishController`, `FishAgent` | Animated fish swimming in Map 1A lake | MonoBehaviour |
| `Assets/Scripts/Environment/LakeWaterReflector.cs` | `LakeWaterReflector`, `StaticReflectionBinding` | Planar/static sprite reflection on Spirit Lake | MonoBehaviour |
| `Assets/Scripts/Environment/Light2DFlicker.cs` | `Light2DFlicker` | URP `Light2D` organic flicker | `Configure(...)` |
| `Assets/Scripts/Environment/Map1CFlameAnimator.cs` | `Map1CFlameAnimator` | Map 1C brazier flame animation | MonoBehaviour |
| `Assets/Scripts/Environment/Map1DFlameAnimator.cs` | `Map1DFlameAnimator` | Map 1D brazier flame animation | MonoBehaviour |
| `Assets/Scripts/Environment/Map1DFloatingShard.cs` | `Map1DFloatingShard` | Map 1D floating abyss shard bob | MonoBehaviour |
| `Assets/Scripts/Environment/MapShadowController.cs` | `MapShadowController` | Per-scene directional shadow shader controller | `castShadowMaterial` |
| `Assets/Scripts/Environment/ProjectedSpriteShadow.cs` | `ProjectedSpriteShadow` | Projected pixel shadow renderer | `Configure()`, `RefreshProperties()` |
| `Assets/Scripts/Environment/SpiritLakeController.cs` | `SpiritLakeController` | Map 1A spirit lake animation/ripples | MonoBehaviour |
| `Assets/Scripts/Environment/StoryClueInteractable.cs` | `StoryClueKind`, `StoryClueInteractable : IPlayerInteractable` | Inspectable clues (`VillageNoticeBoard`, `MiraBackpack`, `MiraJournalPage`) | `Configure()`, `CanInteract()`, `GetInteractPrompt()`, `Interact()` |
| `Assets/Scripts/Environment/SwordAltarInteractable.cs` | `SwordAltarInteractable : IPlayerInteractable` | Map 1B Ancient Sword pedestal; launches cutscene if `!HasSword` | `SetSwordPulledVisual()`, invokes `SwordPullCutsceneController.Play()` |
| `Assets/Scripts/Environment/SwordPullCeremonyVfx.cs` | `SwordPullCeremonyVfx`, `CombatDrawGlintRunner` | Sword pull burst & draw glint VFX | Auto-init |
| `Assets/Scripts/Environment/SwordPullCutsceneController.cs` | `SwordPullCutsceneController` | 4-act 2D pixel sword-pull cutscene (~7.5s) + Hold-to-Skip | `IsPlaying`, `RecentlyFinished`, `ActiveInstance`, `Play()`, `ForceSkipImmediate()` |
| `Assets/Scripts/Environment/TeleportPedestalInteractable.cs` | `TeleportPedestalInteractable : IPlayerInteractable` | Map 1C ↔ 1D teleport dais + legacy `OnGUI` prompt | `CanInteract()`, `Interact()` |
| `Assets/Scripts/Environment/TrainingDummyTarget.cs` | `TrainingDummyTarget` | Auto-attached hittable dummy for `Map1A` | `AttachToSceneDummies()`, `TakeDummyDamage()` |
| `Assets/Scripts/Environment/TreeCanopyLeafDropper.cs` | `TreeCanopyLeafDropper` | Falling leaf VFX from canopies | MonoBehaviour |
| `Assets/Scripts/Environment/VoidFogPreSwordGate.cs` | `VoidFogPreSwordGate` | Blocks passage before `HasSword` | Subscribes to `OnSwordAcquired` |

### `Assets/Scripts/Editor/` (13 files)
| File Path | Main Class/Enum | Responsibility | Key Menu Item(s) |
|---|---|---|---|
| `Assets/Scripts/Editor/ArenChibiSetupEditor.cs` | `ArenChibiSetupEditor` | Slices `ArenSmooth` sheets & updates `Player_Aren.prefab` | `ThungLungVanMoc/Setup Player Aren (Smooth)` |
| `Assets/Scripts/Editor/ArenSetupEditor.cs` | `ArenSetupEditor` | Legacy modular Aren setup helper | *(no MenuItem)* |
| `Assets/Scripts/Editor/BuildMainMenuEditor.cs` | `BuildMainMenuEditor` | Builds `MainMenu.unity` | `ThungLungVanMoc/0. Build Main Menu Scene` |
| `Assets/Scripts/Editor/BuildMap1AEditor.cs` | `BuildMap1AEditor` | Rebuilds `Map1A_MocKhe.unity` (wires `Interact_NoticeBoard` `StoryClueInteractable`) | `ThungLungVanMoc/2. Build Map 1A (Moc Khe)` |
| `Assets/Scripts/Editor/BuildMap1BEditor.cs` | `BuildMap1BEditor` | Rebuilds `Map1B_SwordGlade.unity` (1652 lines) | `ThungLungVanMoc/3. Build Map 1B (Sword Glade)` |
| `Assets/Scripts/Editor/BuildMap1CEditor.cs` | `BuildMap1CEditor` | Rebuilds `Map1C_TempleGate.unity` (wires `MiraBackpack` & `JournalPage` clues) | `ThungLungVanMoc/4. Build Map 1C (Temple Gate)` |
| `Assets/Scripts/Editor/BuildMap1DEditor.cs` | `BuildMap1DEditor` | Rebuilds `Map1D_BossArena.unity` (1700 lines) | `ThungLungVanMoc/5. Build Map 1D (Boss Arena)` |
| `Assets/Scripts/Editor/Chapter1AudioSetupEditor.cs` | `Chapter1AudioSetupEditor` | Configures BGM/SFX AudioImporters & wires `Chapter1AudioLibrary.asset` | `ThungLungVanMoc/6. Setup Chapter 1 Audio (BGM & SFX)` |
| `Assets/Scripts/Editor/GameFontSetupEditor.cs` | `GameFontSetupEditor` | Wires `GameFontConfig.asset` (Roboto Crisp) | `ThungLungVanMoc/Audio & UI/Sync Game Fonts (Roboto Crisp)` |
| `Assets/Scripts/Editor/MapShadowBuilderHelper.cs` | `MapShadowPreset`, `MapShadowBuilderHelper` | Shared helper for cast/contact shadow materials | *(no MenuItem)* |
| `Assets/Scripts/Editor/PixelArtSetupTool.cs` | `PixelArtSetupTool` | **DANGER:** global `Assets/Sprites/` importer + JSON slicer + Tile/Anim export | `ThungLungVanMoc/1. Setup 64px && Slice JSON` |
| `Assets/Scripts/Editor/SkillVfxAssetPostprocessor.cs` | `SkillVfxAssetPostprocessor : AssetPostprocessor` | Auto-imports `Assets/Sprites/VFX/Skills/` (PPU=32, Point) & syncs skill SFX/VFX SOs | `Tools/ThungLungVanMoc/Sync Skill VFX & Audio Libraries`, `Tools/ThungLungVanMoc/Test Grant +5 Levels (Dev Only)` |
| `Assets/Scripts/Editor/UiThemeSetupEditor.cs` | `UiThemeSetupEditor` | Configures UI PNG importers & wires `UiThemeConfig.asset` | `ThungLungVanMoc/Setup Phase 1 UI Theme & Sprites` |

---

## 6. Key Data Assets, Resources & Project Config

- **`Assets/Resources/` (runtime `Resources.Load`):**
  - `Chapter1AudioLibrary.asset` — BGM, combat, skill (5), enemy death, movement/surface footsteps (Grass/Stone/Wood), UI SFX (11)
  - `GameEnemyConfig.asset` — `Monster_ForestSlime`, `Monster_CorruptedWolf`, `Boss_Guardian` prefabs
  - `GameFontConfig.asset` — `dearpix-1-94.otf` / `Roboto-Black/Bold/Medium.ttf`
  - `GamePlayerConfig.asset` — `Player_Aren.prefab`
  - `SkillVfxLibrary.asset` — 18 skill & passive spark PNG sprites
- **`Assets/_Game/Resources/` (also auto-loaded by `Resources.Load`):**
  - `ArenChibiResources.asset` — slash smears, thrust streak, sword/scabbard poses, contact shadow, flash/slash materials
  - `UiThemeConfig.asset` — 66 UI/map/skill/talent sprites + Map1A campfire flame/glow/embers/smoke materials
- **Key Prefabs:** `Assets/Prefabs/Player/Player_Aren.prefab`, `Assets/Prefabs/Chapter1/{Boss_Guardian, Monster_CorruptedWolf, Monster_ForestSlime, Prop_TempleBrazier, VFX_SwordPull, VFX_TeleportPortal}.prefab`.
- **Video:** `Assets/Video/ThungLungVanMoc_MainMenu_Loop.mp4`.
- **Design Specs (`Docs/superpowers/specs/`):**
  - `2026-12-26-campfire-save-slots-design.md` — 4-slot manual campfire save/load design
  - `2026-12-26-chapter1-npc-quests-design.md` — 10 redrawn NPCs & Chapter 1 quest chain
  - `2026-12-26-map1b-sword-pull-cutscene-design.md` — 4-act pure 2D pixel sword-pull cutscene
- **NPC Sprite Sheet:** `Assets/Sprites/Characters/NPCs/map1a_village_npcs_64px.png` (redrawn in `6b77a02`, 10× `64×64` cohesive villagers, same slice names/GUIDs).
- **Volume Profiles:** `Assets/Materials/Map1C_Upgraded/Profile_Map1C_Corrupted.asset`, `Assets/Materials/Map1D_Upgraded/Profile_Map1D_BossArena.asset`, `Assets/Settings/DefaultVolumeProfile.asset`.
- **Tags / Layers / Sorting Layers (`ProjectSettings/TagManager.asset`):**
  - **Tags:** *(none defined)*
  - **Layers:** `0: Default`, `1: TransparentFX`, `2: Ignore Raycast`, `4: Water`, `5: UI`
  - **Sorting Layers (back → front):** `Default` → `Ground` → `GroundDetail` → `Water` → `Props_Low` → `Y_Sorted` → `Props_High` → `Canopy` → `AtmosphereFX`

---

## 7. Editor Tools, AssetPostprocessors & Danger Zones

- **Menu Items:** Listed in full in Section 5 (`Assets/Scripts/Editor/`).
- **Only `AssetPostprocessor`:** `SkillVfxAssetPostprocessor.cs` — scoped strictly to `Assets/Sprites/VFX/Skills/*.png` (`PPU = 32`, `Point`, `Uncompressed`, `FullRect`, no mipmaps) and `Assets/Audio/SFX/Combat/SFX_Skill_*.wav` (mono, PCM, `DecompressOnLoad`). Also runs `delayCall` on domain reload to keep `SkillVfxLibrary.asset` & `Chapter1AudioLibrary.asset` in sync.
- **Danger Zones / Fragile Files:**
  1. **`PixelArtSetupTool.cs` (`1. Setup 64px && Slice JSON`):** Scans **all** PNGs recursively under `Assets/Sprites/` and overwrites `.png.meta` to `PPU = 32, Point, FullRect` for anything not in its hardcoded 64px whitelist — **will clobber** `ArenSmooth`, `ArenChibi`, `Map1B/1C/1D_Upgraded` (PPU 64 → 32 = 2× giant sprites!), `EnvironmentFX` particle textures, and all `Assets/Sprites/UI/**` metas. Also regenerates `.controller` YAML fileIDs in `Assets/Animations/Chapter1/`. **Do not run** unless intentionally re-slicing base sheets.
  2. **`BuildMap1A..1DEditor.cs` & `BuildMainMenuEditor.cs`:** Full scene regenerators. Re-running wipes manual Inspector/scene tweaks.
  3. **Auto-dirty `.mat` files:** Shadow materials in `Assets/Materials/Shadows/` and `Assets/Materials/Map1B_Upgraded/` frequently dirty in Editor (currently 6 modified `.mat` files in `git status -sb`).
  4. **Scene YAML merge conflicts:** Large `.unity` files (`Map1A`–`1D`, `MainMenu`) are high-risk merge hotspots. Never hand-edit unless strictly necessary.

---

## 8. Current State, Known Warnings & Tech Debt

- **Working Tree (`git status -sb`):**
  ```text
  ## wip/aren-ui-skills-dec25...origin/wip/aren-ui-skills-dec25
   M ProjectSettings/EditorBuildSettings.asset
  ?? PROJECT_CONTEXT.md
  ```
- **Resolved in `6b77a02` & `0a69799`:**
  - Single-slot save replaced by unified 4-slot `SaveSystem` (`save_slot_1..4.json` with auto-migration from `save_slot0.json`); `GameSaveSystem` now delegates to `SaveSystem` and New Game preserves existing slots.
  - Chapter 1 NPC dialogue, story clues, and quest chain (`q_ch1_awakening`, `q_ch1_temple_boss`, `q_side_wolf_hunt`, `q_side_blight_samples`) are now wired end-to-end.
  - North Gate locked hint toast added in `ScenePortalTrigger.cs` when `!HasSword`.
  - Map 1B sword pull now plays a full 4-act cutscene with enemy freeze & shockwave pushback.
- **Remaining Tech Debt / Known Items:**
  - **Dual Volume Prefs Keys:** `GameAudioManager` reads `Audio_MasterVol/BgmVol/SfxVol` (used by `EscMenuHud`), while `GameSettingsManager` persists `TLVM_Set_MasterVol/BgmVol/SfxVol` (used by `MainMenuController`).
  - **Dual UI SFX APIs:** `GameAudioManager.PlayUiSfx(UiSfxId)` (11 handcrafted WAVs) coexists with `PlayUiHover()/PlayUiClick()/PlayUiBack()` (procedural tones for Main Menu).
  - **Inventory (`TÚI ĐỒ`):** Tab UI exists with 9 filters; no runtime item/equipment data model yet (`inventoryItemIds` & `gold` reserved in `GameSaveData`).
  - **Build Settings / Legacy:** `SampleScene.unity` still enabled in `EditorBuildSettings.asset`. Legacy `OnGUI()` prompts remain in `ScenePortalTrigger`, `SwordAltarInteractable`, `TeleportPedestalInteractable`. `ArenSetupEditor.cs` is legacy; `MinimapHud.cs` is a retired stub.
  - **Editor Auto-Dirty:** Shadow `.mat` files remain a recurring Editor dirty hotspot even though clean at HEAD `0a69799`.

---

## 9. Rules for Future AI Prompts

- **Namespaces:** `ThungLungVanMoc.Player`, `ThungLungVanMoc.Systems`, `ThungLungVanMoc.UI`, `ThungLungVanMoc.CombatFeel`, `ThungLungVanMoc.EditorTools` (`ArenHybridEquipment` is global — preserve it).
- **Unity 6.3 LTS APIs Only:**
  - Use `FindFirstObjectByType` / `FindObjectsByType` (never `FindObjectOfType`).
  - Use `Rigidbody2D.linearVelocity` (never `velocity`).
  - Use `Collider2D.compositeOperation = Collider2D.CompositeOperation.Merge` (never `usedByComposite`).
  - Slice sprites with `UnityEditor.U2D.Sprites` (`ISpriteEditorDataProvider`), never `TextureImporter.spritesheet`.
- **Input & UI Rules:** New Input System (`UnityEngine.InputSystem`) **only**. UGUI `Canvas` + `GameFontProvider` (**no TMP**, no new corner minimap/RenderTexture). Guard attacks/skills against `EscMenuHud.IsMenuOpen`, `Time.timeScale == 0`, and `EventSystem.current.IsPointerOverGameObject()`.
- **Shader / Particle Safety:**
  - Lazy-init `_mpb ??= new MaterialPropertyBlock();` + null-check `Renderer` before every `GetPropertyBlock`/`SetPropertyBlock`.
  - In every `ParticleSystem.VelocityOverLifetimeModule`, keep `x/y/z` (plus orbital axes) on the same curve mode (`TwoConstants`).
  - Always restore `Time.timeScale = 1f` safely on exit/death/menu close/interrupt.
- **Asset Protection Guardrails:**
  - Never run `PixelArtSetupTool` (`1. Setup 64px && Slice JSON`) blindly; never clobber `PPU = 64` sheets or `Assets/Sprites/UI/**` metas.
  - Keep `SkillCatalog.cs` as the Single Source of Truth for skill/talent combat math and `EscMenuHud` descriptions.
  - Do not commit/edit unrelated auto-dirtied `.mat` files or `Map1A–1D` scenes unless explicitly requested.
  - Keep zero stray `.py`/`.js`/`.sh` generator scripts inside `Assets/`.
