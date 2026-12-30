# Thung Lũng Vạn Mộc — `PROJECT_CONTEXT.md`

> **AI-Agent-Grade Technical Handoff** — Generated directly from live disk state on `2026-12-30` (branch `feat/boss-guardian-v2`, HEAD `8112815`). Strictly outside `Assets/`. Every file path, identifier, formula, coordinate, asset value, and menu item below was verified from actual project files; anything not line-by-line inspected is explicitly marked `[Unverified]` or `TBD`.

---

## 1. Project Snapshot & Build Environment

| Property | Value |
|---|---|
| **Project / Game** | Thung Lũng Vạn Mộc (`ThungLungVanMoc`) |
| **Unity Version** | Unity 6.3 LTS — `6000.3.30f1` |
| **Render Pipeline** | URP 2D (`com.unity.render-pipelines.universal: 17.3.0`), `CustomAxis (0,1,0)` Y-sorting (`Assets/Settings/Renderer2D.asset`) |
| **Input System** | New Input System **ONLY** (`com.unity.inputsystem: 1.20.1`, `activeInputHandler: 1`). Input asset: `Assets/Settings/InputSystem_Actions.inputactions` |
| **UI Framework** | UGUI (`com.unity.ugui: 2.0.0`) + `GameFontProvider` (`CrispUiText` 2× FreeType supersampling). **NO TextMeshPro (`TMPro`)** |
| **Key Packages (`Packages/manifest.json`)** | `2d.animation: 13.0.6`, `2d.aseprite: 3.0.2`, `2d.psdimporter: 12.0.2`, `2d.sprite: 1.0.0`, `2d.spriteshape: 13.0.0`, `2d.tilemap: 1.0.0`, `2d.tilemap.extras: 6.0.3`, `2d.tooling: 1.0.4`, `inputsystem: 1.20.1`, `render-pipelines.universal: 17.3.0`, `timeline: 1.8.13`, `ugui: 2.0.0`, `modules.audio`, `physics2d`, `particlesystem`, `tilemap`, `video`, `jsonserialize` |
| **Resolution & PPU** | Reference `1920×1080` (`ScaleWithScreenSize`, `matchWidthOrHeight: 0.5`). Chapter 1 maps/chars/props/sheets: **PPU = 64** (`FilterMode.Point`, `Uncompressed`, no mipmaps, `FullRect`). Skill VFX & `EnvironmentFX`: **PPU = 32**. Procedural UI 9-slice sprites: **PPU = 100** (icons `24px`/`32px` `Point`) |
| **Target Platform** | Windows Standalone / Editor (`DX12` confirmed in Editor window) |
| **Git State (read-only)** | Branch `feat/boss-guardian-v2`, HEAD `8112815` (`chore(merge): resolve Map1A and UI conflicts with feat/boss-guardian-v2`) + uncommitted Chapter 1 Master Upgrade & Root-Cause Bugfix Pass |
| **Chapter 1 Status** | Feature-complete demo & exploration ready: `MainMenu` → `Map1A` (Village Hub w/ 4 Stardew/Moonlighter-grade `Interiors_V2` cutaway interiors [33 pixel-art PNGs, animated hearths/cauldron/sconces, ToD window light shafts], 7 enlarged non-enterable houses w/ `LockedDoorInteractable` + front wooden signboards, dynamic Elder Hall trophy/lore showcase w/ golden twinkle, single-slot progressive Clint-style Forge w/ `+1→+2` Masterwork reveal, Inn `2.4s` sunrise micro-cutscene to `06:00`, Village Well secret, 10 3-stage reactive NPCs, Alchemy/Pouch, 4 East Market Stalls, Day/Night, dual-deck ambience crossfade, Training Dummy DPS pill, Intro Cutscene) → `Map1B` (5-stage Sword Glade trial, Sword Pull Cutscene, seamless wide-field `Chiến Lang Hắc Sương` surprise-cutscene mini-boss w/ 7-clip 2D direwolf audio + BGM ducking + exclusive full 78-frame `set_moc_khe_guardian` armor drop, 2 hidden chests) → `Map1C` (Temple Gate, Mira's Diary, 4 Seal Clusters w/ shard burst & energy arc to North Gate, CrystalEye/MistSlime/AlphaWolf, 2 hidden chests, Pre-Boss Campfire, deduplicated North Gate → `Map1D`) → `Map1D` (2-Phase Boss Guardian dropping `mat_guardian_core` + `mat_guardian_shard`, SOLE `Chapter2PortalGate` & Clear Card) |

---

## 2. Non-Negotiable Rules, Protected Paths & Past Bug Patterns

### Hard Engineering Constraints (ZERO EXCEPTIONS)
1. **Unity 6.3 LTS APIs only:** `FindFirstObjectByType` / `FindObjectsByType`, `Rigidbody2D.linearVelocity`, `ContactFilter2D.noFilter`, `spritePixelsPerUnit` (NOT obsolete `spritePixelsToUnits`).
2. **NO `??` or `??=` on `UnityEngine.Object`:** Unity fake-null bypasses C# `??` on destroyed/missing components. Always use explicit `if (obj == null)` / `obj != null` / `TryGetComponent(out var c)`.
3. **New Input System ONLY:** Strictly NO legacy `UnityEngine.Input` (`Input.GetKey`, `GetAxis`, etc.). Use `Keyboard.current`, `Mouse.current`, `InputAction`, and `InputSystemUIInputModule`.
4. **UGUI + `GameFontProvider` ONLY:** Strictly NO `TMPro` / `TextMeshPro`.
5. **NO scripts (`.py`, `.js`, `.sh`) inside `Assets/`:** Put offline helpers under `Docs/`.
6. **ParticleSystem safety:** In every procedural `ParticleSystem`, ALWAYS call `ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);` BEFORE modifying `main.duration` / `main.loop` / `main.startLifetime` (prevents Unity 6's *"Setting the duration when system is still playing is not supported"* error!). In every `VelocityOverLifetimeModule`, set **ALL 9 axes** (`x, y, z`, `orbitalX/Y/Z`, `orbitalOffsetX/Y/Z`) to `ParticleSystem.MinMaxCurve(min, max)` (`TwoConstants`) to prevent Unity's 999+ curve-mode console spam.
7. **MaterialPropertyBlock safety:** Always lazy-init (`if (_mpb == null) _mpb = new MaterialPropertyBlock();`) and null-check `Renderer` before EVERY `GetPropertyBlock` / `SetPropertyBlock`.
8. **NO `git commit` / `git push` / `git reset` / `git checkout` unprompted.**
9. **Exact `[MenuItem]` labels:** Keep existing menu labels verbatim (NO suffixes, strictly idempotent).
10. **NEVER run `PixelArtSetupTool` (`ThungLungVanMoc/1. Setup 64px && Slice JSON`) casually** — it globally reconfigures importers under `Assets/Sprites/`.

### Protected Paths (DO NOT Modify/Overwrite Unless Explicitly Requested)
- `Assets/Sprites/Boss/Map1D/`
- `Assets/Audio/Boss/Map1D/`
- `Assets/Resources/BossGuardianConfig.asset` (Boss AI, timings, stats, animations)
- `Docs/Ref/` (visual reference sheets only — never import into `Assets/`)
- `ProjectSettings/EditorBuildSettings.asset`
- `Assets/Prefabs/Enemies/Enemy_CrystalEye.prefab` base combat stats
- Aren's approved sprite sheets under `Assets/Sprites/Characters/ArenSmooth/`

### Real Lessons Learned & Bug Patterns Already Fixed
- **Modal soft-locks:** Always attach `GraphicRaycaster` to interactive overlay `Canvas`, enforce **ONE** `EventSystem` with `InputSystemUIInputModule`, set `raycastTarget = false` on ALL decorative borders/frames/icons/dividers/shadows/text, call `Button.onClick.RemoveAllListeners()` before `AddListener(...)`, never disable the `UI` action map, and use `Time.unscaledDeltaTime` + `WaitForSecondsRealtime` when `Time.timeScale == 0f`.
- **`Time.timeScale` & hitstop safety:** Always restore `Time.timeScale = 1f` on close, `OnDisable`, `OnDestroy`, `OnApplicationQuit`, and `sceneLoaded`. `CombatFeelManager.Update()` checks `IsAnyModalOrCutscenePaused()` before unpausing hitstop so it never overwrites a pause menu's `Time.timeScale = 0f`.
- **`VerticalLayoutGroup` wood-border bleed:** Sliced wood frames behind spaced layout children bleed carved borders through gaps. Place an opaque `#2C1E14` `InnerWalnutBacking` (`LayoutElement.ignoreLayout = true`, `SetAsFirstSibling()`) inset inside the carved frame.
- **Scroll modals opening mid-list:** Call `Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(content); scrollRect.StopMovement(); scrollRect.verticalNormalizedPosition = 1f;` and repeat for 2 frames (`_pendingScrollResetFrames = 2`).
- **Runtime greeting/font fading:** Synthetic `FontStyle.Italic` on `Roboto-Medium` (`UiBodyFont`) thins small dark text on bright parchment; use `GameFontProvider.UiBoldFont`, `FontStyle.Normal`, explicit `#3D2A1A` (`alpha = 1f`).
- **Forge weapon fallback icon:** `PlayerProgressState.UnlockedWeaponSprite` is runtime-only (not serialized in JSON), so loading directly into `Map1A` left it `null`; `Map1AEconomyHud` now uses a bespoke `24×24` `Point`-filtered pixel Ancient Sword icon (`_sprSwordIcon`).
- **Safe `MaxHP` clamping:** Inside `RecalculateTalentModifiers()`, clamp `_currentHp` ONLY if `_currentHp > MaxHP` (never reset or auto-heal HP when buffs expire or non-HP gear changes). Route potion healing through `Heal(int)`.
- **Post-close grace i-frames:** Grant `0.35s–0.45s` brief i-frames when closing shop/ESC/ClearCard modals so enemies never cheap-shot Aren on resume.
- **Unity `??` & `CompositeCollider2D` quirks:** `BuildMap1AEditor.SyncCompositeColliders` replaces Unity 6 `CompositeCollider2D` (which silently dropped water/cliff tiles) with greedy merged `BoxCollider2D` cells.

---

## 3. Repository & `Assets/` Directory Map

```text
ThungLungVanMoc/
  PROJECT_CONTEXT.md             # This AI handoff (outside Assets/)
  Docs/
    Ref/                         # Read-only reference PNGs (aren_moc_khe_guardian_sprint_roll_sheet, crystal_eye_sheet_ref, guardian_statue_ref)
    superpowers/specs/           # Design specs (campfire-save-slots, chapter1-npc-quests, map1b-sword-pull-cutscene)
  Assets/
    _Game/
      Resources/                 # ArenChibiResources.asset, UiThemeConfig.asset
      Shaders/                   # 34 custom HLSL/URP 2D shaders (shadows, water, fog, fire, Map1B/1C/1D VFX)
    Animations/Chapter1/         # AnimatorControllers & .anim clips (Slime, Wolf, Boss, Brazier, SwordPull, Portal) [Unverified exact count]
    Audio/
      Ambience/                  # 4 seamless Mono 44.1kHz loops (fireplace_hearth, cauldron_simmer, village_day, village_night)
      Boss/Map1D/                # 6 protected Boss .wav clips (death, heavy_slash, phase_transform, rune_slam, shield_block, step)
      Enemies/MiniBoss_ShadowFang/ # 7 direwolf Mono 44.1kHz WAVs (intro_howl, howl_phase2, growl, bite_snarl, claw_slash, pounce_slam, mist_dash)
      Music/                     # 6 .ogg BGM (MainMenu, Map1A Day/Night, Map1B, Map1C, Map1D)
      SFX/Combat/                # 15 .wav (slashes, draw/sheathe, altar pull, hits, hurt, 5 skill SFX)
      SFX/Enemy/                 # 3 .wav (dissolve, wolf, wisp)
      SFX/Movement/              # dash + 6 legacy footsteps + Footsteps/{Grass,Stone,Wood}/ (24 surface WAVs)
      SFX/UI/                    # 11 .wav (menu open/close, tab, click, skill up/refund/equip, slider tick, error, save, teleport)
      SFX/World/                 # 12 world foley Mono 44.1kHz WAVs (anvil_forge, anvil_masterwork, potion_sip, food_crunch, tea_chime, coin_clink, chest_open, lock_rattle, prop_break_wood, well_wish, inn_morning, page_turn)
    Fonts/                       # dearpix-1-94.otf, Roboto-Black/Bold/Medium.ttf
    Materials/                   # ArenChibi/, Atmosphere/, FX/, Map1B_Upgraded/, Map1C_Upgraded/, Map1D_Upgraded/, Shadows/
    Prefabs/
      Chapter1/                  # Boss_Guardian, Monster_CorruptedWolf, Monster_ForestSlime, Prop_TempleBrazier, VFX_SwordPull, VFX_TeleportPortal
      Enemies/                   # Enemy_CrystalEye.prefab (reusable Ch.2-ready ranged mob)
      Environment/               # Windmill_Animated.prefab
      Player/                    # Player_Aren.prefab
    Resources/                   # BossGuardianConfig, Chapter1AudioLibrary, GameEnemyConfig, GameFontConfig, GamePlayerConfig,
                                 # ItemDatabase, Map1BSwordGladeAssetLibrary, Map1CAssetLibrary, SkillVfxLibrary
    Scenes/                      # MainMenu, Map1A_MocKhe, Map1B_SwordGlade, Map1C_TempleGate, Map1D_BossArena, SampleScene
    ScriptableObjects/
      Items/                     # 23 ItemDefinitionSO assets (4 acc, 1 armor set, 6 consumables, 8 materials/relics incl. mat_guardian_shard, 4 readable Lore)
      Recipes/                   # 3 active Forge CraftingRecipeSOs in ItemDatabase.asset (sword +1/+2, acc_guardian_pendant; legacy recipe_set_guardian.asset unreferenced)
    Scripts/                     # 132 .cs files (indexed in full in Section 5)
      Core/ (19) | Editor/ (16) | Environment/ (34) | Environment/Map1B/ (5) | Environment/Map1C/ (7)
      NPC/ (8) | NPC/Boss/ (7) | NPC/CrystalEye/ (2) | NPC/MiniBoss/ (5) | NPC/Variants/ (2)
      Player/ (6) | Systems/Items/ (6) | UI/ (15)
    Settings/                    # Renderer2D.asset, UniversalRP.asset, DefaultVolumeProfile.asset, InputSystem_Actions.inputactions
    Sprites/
      Characters/                # Aren/, ArenChibi/, ArenSmooth/, Chapter1/, NPCs/ (map1a_village_npcs_64px.png)
      Enemies/                   # CrystalEye/ & MiniBoss_ShadowFang/
      Environment/               # Buildings/MocKhe/ (facades, signs, legacy interiors + Interiors_V2/ [33 crisp pixel-art PNGs: 4 room shells, 5 VFX/anim sheets, 24 furniture/clutter props]), Chapter1/, Checkpoints/, EnvironmentFX/, Props/
      Items/                     # 24 crisp Point-filtered PNG icons (23 items incl. mat_guardian_shard + item_gold_coin.png)
      Player/Armors/MocKhe/      # aren_moc_khe_guardian_smooth_sheet.png (1536x288, 48 frames) & aren_moc_khe_guardian_sprint_roll_sheet.png (960x288, 30 frames) @ 96x96 PPU=64
      Map1B/ | Map1C/            # Dedicated upgraded tile/prop/statue/VFX art
      UI/                        # Character, Inventory, MainMenu, Map, Panels, Quests, Skills, Slots, System, Tabs, Talents
      VFX/Skills/                # 18 skill VFX + crit/lifesteal spark PNGs
    Tilemaps/                    # MocKheVillage64/, MocKheSwordGlade64/, MocKheTempleGate64/
    Video/                       # ThungLungVanMoc_MainMenu_Loop.mp4 (4,970,007 bytes)
```

---

## 4. Scenes, Build Order & World Coordinate Map

### `ProjectSettings/EditorBuildSettings.asset` Order
| # | Enabled | Scene Path | Role |
|---:|:---:|---|---|
| 0 | Yes | `Assets/Scenes/MainMenu.unity` | Video BG, Settings, Continue (4-slot picker), New Game |
| 1 | Yes | `Assets/Scenes/Map1A_MocKhe.unity` | Safe village hub (`68×52` tiles, `X=-34..33, Y=-26..25`), Day/Night cycle, free Shift sprint |
| 2 | Yes | `Assets/Scenes/Map1B_SwordGlade.unity` | 5-stage Sword Glade trial, Ancient Sword Pull Cutscene, Day/Night cycle |
| 3 | Yes | `Assets/Scenes/Map1C_TempleGate.unity` | Corrupted Temple Gate (`46×34` tiles, `X=-23..23, Y=-17..17`), 4 Seal Clusters, Pre-Boss campfire |
| 4 | Yes | `Assets/Scenes/Map1D_BossArena.unity` | Floating Boss Sanctum (`28×22` playable floor `X=-13.5..14.5, Y=-10.5..11.5`), Ch.2 Gate |
| 5 | Yes | `Assets/Scenes/SampleScene.unity` | Legacy Unity template scene (still enabled in build list) |

### Cross-Scene Portals & Spawns (`1A ↔ 1B ↔ 1C ↔ 1D → Ch.2`)
- **Map 1A Portals/Spawns:** `Spawn_FromSouth (0,-24.2)`, `Spawn_FromMap1B (26.5,0)`, `Spawn_FromMap1C (0,18.2)`, `Spawn_Checkpoint_Map1A (-2.4,-3.75)`, `Portal_To_Map1B (32.8,0)` → `Map1B_SwordGlade/Spawn_FromMap1A`, `Portal_To_Map1C (0,24.4)` → `Map1C_TempleGate/Spawn_FromSouth` (requires sword).
- **Map 1B Portals/Spawns:** `Spawn_FromMap1A (-14.6,-1.5)`, `Spawn_Checkpoint_Map1B (-10.8,-2.77)` (campfire `(-10.8,-1.95)`), `Portal_To_Map1A (-17.4,-1.5)` → `Map1A/Spawn_FromMap1B`, `Interact_SwordAltar` (Sword Altar center `(8.5,2.55)`).
- **Map 1C Anchors/Landmarks:** `PrepCampfirePos (3.35,-10.85)` (`Spawn_Checkpoint_Map1C (3.35,-11.67)`), `MiraBackpackPos (-0.85,-11.45)`, `MiraJournalPos (-0.10,-11.75)`, `TeleportDaisCenterPos (0.5,-0.5)` (`Map1D` return target via `Map1CReturnSpawnAnchor`), `GuardianStatueFootPos (4.10,-1.30)`, `NorthGatePos (0.5,7.0)` (`Map1CNorthBossGateInteractable` transitions cleanly into `Map1D_BossArena` / `Spawn_FromMap1C` — post-Boss prompt `[E] Vào Điện Cổ (Đã thanh tẩy)`; **NO duplicate `Chapter2PortalGate` in `Map1C`**!), `SouthGatePos (0.5,-9.2)`, `WestPoolPos (-13.2,-1.8)`, `EastPoolPos (13.8,-1.8)`, `BlossomGrovePos (17.6,4.0)`.
- **Map 1C 4 Seal Clusters (`SealClusterPositions`):** `0: (-13.4,-5.6)` West Pond | `1: (14.0,-5.6)` East Pond | `2: (16.6,3.9)` NE Blossom Grove | `3: (-12.6,3.3)` NW Trũng Sương Cổ (2-wave ambush).
- **Map 1D Anchors:** `BossSpawnPos (0.5,2.15)`, `Shrine_North_Boss` (north edge; **SOLE** `Chapter2PortalGate` auto-attaches at `Shrine_North_Boss + (0,-1.25)` or fallback `(0.5,8.20)` via `BossArenaPortalGate`), South Teleport Dais returns to `Map1C_TempleGate`.

### `Map1A_MocKhe` Exact NPC, Stall, Building, Interior & Prop Coordinates (`BuildMap1AEditor.cs`)
| GameObject Name | `(x, y)` | Attached Gameplay Script(s) / Role |
|---|---|---|
| `GuildHall_MocKhe_NW` / `Door_To_ElderHall` | `(-7.25, 5.95)` / `(-7.25, 5.80)` | `ext_elder_library` facade + `BuildingDoorPortal` → `Chamber_ElderHall (215, 0)` (quests/lore showcase) |
| `Tavern_OakAndHearth_NE` / `Door_To_Inn` | `(7.25, 5.95)` / `(7.25, 5.80)` | `ext_tavern_inn` facade + `BuildingDoorPortal` → `Chamber_Inn (180, 0)` |
| `Blacksmith_Forge_E` / `Door_To_Blacksmith` | `(13.85, 8.20)` / `(13.01, 8.05)` | `ext_blacksmith_hall` + outdoor smelter `(18.15, 8.25)` & quench barrel `(17.30, 7.10)` + `BuildingDoorPortal` → `Chamber_Blacksmith (110, 0)` |
| `Apothecary_Shop_W` / `Door_To_Apothecary` | `(-13.80, 2.40)` / `(-13.80, 2.25)` | `ext_apothecary_house` + `Herb_DryingRack (-17.25, 1.55)` + `BuildingDoorPortal` → `Chamber_Apothecary (145, 0)` |
| `NPC_ElderElen` *(indoors)* | `(219.20, 1.68)` | `VillageNpcInteractable` (`ElderElen`, main Q1/Q2; `!`/`?` mirrored on `Door_To_ElderHall`) |
| `NPC_Innkeeper` *(indoors)* | `(182.20, 1.70)` | `VillageNpcInteractable` (`Innkeeper`, Maren rest `15g` → `06:00 Sáng` + 100% HP/ST + 3-stage lore) |
| `NPC_Blacksmith` *(indoors)* | `(110.00, 1.24)` | `VillageNpcInteractable` (`Blacksmith`, Bram single-slot Forge menu) |
| `NPC_Alchemist` *(indoors)* | `(145.90, 1.24)` | `VillageNpcInteractable` (`Alchemist`, Lyra Alchemy + Pouch upgrade + Q; `!`/`?` mirrored on `Door_To_Apothecary`) |
| `NPC_Merchant` | `(14.00, 2.55)` | `VillageNpcInteractable` (`Merchant`, 6-choice Market Action Menu, 3-stage lore) |
| `NPC_GuardCaptain` | `(-1.65, -20.20)` | `VillageNpcInteractable` (`GuardCaptain`, Wolf Hunt side quest) |
| `NPC_GuardEast` | `(21.20, -1.35)` | `VillageNpcInteractable` (`GuardEast`, 3-stage lore + Đài Kiếm anomaly hint) |
| `NPC_RangerScout` | `(26.20, 1.55)` | `VillageNpcInteractable` (`RangerScout`, `q_side_altar_anomaly` `Dấu Hiệu Lạ Ở Đài Kiếm`, 3-stage lore) |
| `NPC_Farmer` | `(13.00, -6.65)` | `VillageNpcInteractable` (`Farmer`, 3-stage lore + Windmill chest clue) |
| `NPC_Villager` | `(-9.50, -6.55)` | `VillageNpcInteractable` (`Villager`, 3-stage lore + Well & Elder Hall clues) |
| `Enlarged Non-Enterable Houses (7)` | NW `(-13.0, 8.4)` / `(-17.45, 6.85)`, SW `(-17.85, -5.85)` / `(-11.15, -5.65)` / `(-13.55, -10.55)`, SE `(10.2, -5.65)` / `(16.25, -5.65)` | Harmonized Stardew-scale facades (`ext_house_tudor_nw`, `ext_wizard_tower_w`, `ext_windmill_sw`, `ext_house_thatch_sw`, `ext_house_dormer_sw`, `ext_house_cottage_se`, `ext_barn_red_se`) + `LockedDoorInteractable` (`[E] Cửa bị khóa`, lock-rattle SFX, padlock proximity badge) + wooden front signboards (`sign_forge/apothecary/inn/elder/house_locked/barn_locked`) |
| `Stall_Armory_E` (Blue) | `(11.40, 3.75)` | `Map1AMarketStallInteractable` (`Food` → `BuyFood` — Sạp Ẩm Thực) |
| `Stall_Apothecary_E` (Purple) | `(16.60, 3.75)` | `Map1AMarketStallInteractable` (`Relics` → `BuyRelics` — Sạp Cổ Vật & Tinh Thể) |
| `Stall_Market_Green_E` (Green) | `(11.40, 1.35)` | `Map1AMarketStallInteractable` (`Potions` → `BuyPotions` — Sạp Dược Phẩm) |
| `Stall_Market_Red_E` (Red) | `(16.60, 1.35)` | `Map1AMarketStallInteractable` (`Sell` → `SellMarket` — Tạp Hóa & Thu Mua) |
| `Campfire_South` | `(-2.40, -3.20)` | `CheckpointInteractable` (`cp_map1a_village`), `CampfireEmbersFX`, `Light2DFlicker` |
| `Interact_NoticeBoard` | `(-4.20, 2.65)` | `StoryClueInteractable` (`VillageNoticeBoard`) |
| `Interact_VillageWell` | `(0.00, -0.55)` | `VillageWellInteractable` (wish `5g` once → `+45g` + `1× Trà` + bubbles/chime + Windmill clue) |
| `TreasureChest_chest_1a_windmill` | `(-19.55, -4.85)` | `TreasureChestInteractable` (`chest_1a_windmill`, `65g`, Bread + `lore_valley_chronicle`) |
| `TrainingDummy_South` / `_2` | Training yard (South) | `TrainingDummyTarget` (rolling `3.0s` `DPS: XX` pill, fades `2.5s` after hit; NO lifesteal/drops) |

**Additional Curated Exploration Secrets (`Map1B` / `Map1C`):**
- Chests in `Map1B`: `chest_1b_grove_west (-8.8, 4.55)`, `chest_1b_altar_back (9.85, 5.45)` (`lore_sword_oath`). Chests in `Map1C`: `chest_1c_blossom_secret (18.55, 4.75)` (`lore_mira_note_2`), `chest_1c_mist_hollow (-16.8, 4.65)` (`lore_temple_seal`).
- Seamless Wide-Field Mini-Boss in `Map1B`: `MiniBoss_ShadowFang` (`miniboss_1b_shadow_fang` — `Chiến Lang Hắc Sương`), dormant until `HasSword && Map1BCleared` + Sylvi's `q_side_altar_anomaly` active + Aren approaches `Đài Kiếm (8.5, 2.55)` within `4.1u`. Seals the wide open glade (`center (2.60,-0.85), size (21.2,10.6)`) + `Portal_To_Map1A` via runtime `Map1BMistBarrier` walls (NO cramped alcove, NO leash reset; player death cleanly resets arena/minions/boss for a `~1.05s` retry entry). Victory dissolves all barriers forever, advances Sylvi's quest, and drops **1-time `set_moc_khe_guardian`** (exclusive source; `+150g` if already owned) **+ unsellable `acc_shadow_fang_ring` + `1× mat_alpha_pelt` + `180g` + `200 EXP`**.

---

## 5. Complete Codebase Architecture Index (**132 `.cs` Files**)

### 5.1 Core, Save, Audio, Feel & Quests (`Assets/Scripts/Core/` — 19 files)
| File | Types / Base | Key API / Fields / Callers |
|---|---|---|
| `ArenChibiResources.cs` | `ArenChibiResources : ScriptableObject` | Holds slash smears, thrust streak, sword/scabbard sprites, contact shadow, flash/slash mats; loaded from `ArenChibiResources` by `CombatFeelManager` |
| `CameraFollow2D.cs` | `CameraFollow2D : MonoBehaviour` | `followSpeed=18`, `assetsPPU=64`, `WorldBoundsMin`, `WorldBoundsMax`, pixel-snapped `HandleBeginCameraRendering` + `CombatFeelManager.CurrentShakeOffset`; `BeginCinematicOverride(pos, zoom, speed)`, `SnapCinematicOverride`, `UpdateCinematicOverride`, `EndCinematicOverride`, `SnapEndCinematicOverride`, `ConfigureBounds(min, max)`, `SnapToTargetImmediate()` |
| `Chapter1AudioLibrary.cs` | `UiSfxId` (11), `AmbienceId` (4), `WorldSfxId` (12), `FootstepSurface` (`Grass/Stone/Wood`), `Chapter1AudioLibrary : ScriptableObject` | `GetUiClip(UiSfxId)`, `GetAmbienceClip(AmbienceId)`, `GetWorldSfxClip(WorldSfxId)`; BGM (6), Ambience loops (4), World Foley (12), Combat (15), EnemyDeath (3), Dash, Surface footsteps (24), UI (11) |
| `Chapter1QuestDriver.cs` | `Chapter1QuestDriver : MonoBehaviour` | `Instance`, `SyncRetroactiveProgress()`, `NotifyEnemyDefeated(RpgEnemyController)`, `NotifyStoryClueInspected(StoryClueKind)`, `NotifyShadowFangEncounterStarted()`, `NotifyShadowFangDefeated()`, `ResetSessionClues()`; bridges quests ↔ sword/clues/enemies/mini-boss/boss |
| `CheckpointManager.cs` | `CheckpointDefinition`, `CheckpointManager : MonoBehaviour` (`Order(-60)`) | `Definitions[3]`, `SceneCheckpoints`, `IsPlayerInCombat()`, `ActiveStandingCheckpoint`, `IsSafeToManualSave()`, `ResolveDeathRespawnTarget(scene, stats)`, `RestAtCheckpoint(cp)`, `RespawnRegularEnemiesInActiveScene()`, `TryTeleportToCheckpoint(id)`, `ResetForFreshSave()`. Owns post-load spawn coroutine |
| `CombatFeelManager.cs` | `CombatFeelManager : MonoBehaviour` | `Instance`, `CurrentShakeOffset`, `defaultHitstop=0.032f`, `heavyHitstop=0.044f`, `comboDecaySeconds=1.8f`; `TriggerHitstop(isHeavy, customDur)` (guarded by `IsAnyModalOrCutscenePaused()`), `TriggerCameraShake(dir, intensity, dur)`, `RegisterCombatHit(target, pos, dmg, isBoss, isCrit)` (**individual floating damage popup above EACH hit target's collider** [`Normal` warm-white `#FFF6E0` / `Crit` gold-orange `#FFD24C` `!` punch `1.35→1.0`] + strictly **ONE** compact shared `xN HIT` badge upper-right of Aren; merged cumulative total removed!), `ResolveSwordSlashColors(swordLvl, out body, out core)` (5-chapter tier table: `+0..+1` Cyan-Blue | `+2..+3` Emerald-Forest Green `#34D97B`/`#A8FFC4` | `+4..+5` Moon-Amber | `+6..+7` Astral Violet | `+8..+9` Solar Crimson | `+10` Sacred Gold-Jade), `SpawnSlashArc`, `SpawnThrustStreak`, `SpawnAfterimage`, `SpawnDustBurst`, `SpawnHitSparks` |
| `GameAudioManager.cs` | `GameAudioManager : MonoBehaviour` | `Instance`, `MasterVolume/BgmVolume/SfxVolume/IsMuted`, `SetMaster/Bgm/SfxVolume(float)`, `ApplySettingsMix`, `DuckBgmTemporary(factor, dur)` & `ClearBgmDuckImmediate()`, `SetIndoorAudioContext(bool, FootstepSurface, string roomId)` (`0.64f` indoor BGM soften + `Wood`/`Stone` footstep override + seamless `1.2s` dual-deck ambience crossfade between `amb_fireplace_hearth`, `amb_cauldron_simmer`, `amb_village_day`, `amb_village_night`), `CrossfadeBgmTo(clip, dur)` (`sceneCrossfade=1.35s`, `dayNight=2.20s`), `PlayFootstep(isSprint, worldPos)`, `PlayCombatHit(isHeavyOrCrit)`, `PlaySlash`, `PlayDash`, `PlaySwordDraw/AltarSwordPull/Sheathe`, `PlayArenHurt`, `PlaySkillSfx(id, isSec)`, `PlayEnemyDeath`, `PlayUiSfx(UiSfxId)`, `PlayWorldSfx(WorldSfxId, vol, pitchMin, pitchMax)` (real `.wav` world/foley clips), `PlayConsumableSfx(ItemDefinitionSO)` (plays `sfx_potion_sip`/`sfx_food_crunch`/`sfx_tea_chime` w/ procedural fallback), `PlayUiHover/Click/Back()` |
| `GameEnemyConfig.cs` | `GameEnemyConfig : ScriptableObject` | `LoadPrefab(EnemyArchetype)` (`Resources/GameEnemyConfig`) |
| `GameFontConfig.cs` | `GameFontConfig`, `GameFontProvider` | `DisplayFont`, `PrimaryFont`, `UiBoldFont` (`Roboto-Bold`), `UiBodyFont` (`Roboto-Medium`), `ApplyToTextMesh(TextMesh)` |
| `GamePlayerConfig.cs` | `GamePlayerConfig : ScriptableObject` | `LoadPlayerPrefab()` (`Resources/GamePlayerConfig`) |
| `GameSaveSystem.cs` | `GameSaveSystem`, `SaveData` | Facade to multi-slot `SaveSystem`: `HasSaveData()`, `IsGameplayScene(name)`, `GetMapDisplayName(name)`, `PrepareNewGameState()`, `PrepareLoadSlotState(slot, out scene)`, `LoadSlotIntoGameplay(slot, toast)`, `PrepareContinueState(out scene)`, `SaveCurrentProgress()` (explicit no-op; manual saves happen at campfires / economy actions if slot exists) |
| `GameSettingsManager.cs` | `GameDisplayMode`, `GameSettingsManager`, `GameSettingsFocusWatcher` | `PlayerPrefs` (`TLVM_Set_*`); `ScreenShakeMultiplier`, `ShowDamageNumbers`, `ShowClockHud`, `MuteWhenUnfocused`, `OnSettingsChanged` |
| `GameTimeOfDayManager.cs` | `TimePeriod` (`Sang/Trua/Chieu/Toi`), `GameTimeOfDayManager` | `realSecondsPerFullDay=360f`, `F5–F8`/`F9` hotkeys, `IsIndoors` + `SetIndoors(bool)` (neutral warm indoor light, zeros night wash indoors), active only on `Map1A`/`Map1B`; pauses during `Map1B`/`Map1C` trials/cutscenes; drives `GlobalLight2D`, shadows, runtime cloud/sun mats, lanterns, lakes |
| `Map1CReturnSpawnAnchor.cs` | `Map1CReturnSpawnAnchor` | Return redirect `Map1D → Map1C` dead-center on Teleport Dais; `ClearReturnRedirect()` |
| `PickupOrb.cs` | `PickupOrbType`, `PickupOrb` | `Spawn(type, pos, amount)` — HP/EXP orbs (`~0.36u` scale reference for `WorldLootPickup`) |
| `QuestSystem.cs` | `QuestCategory`, `QuestObjectiveData`, `QuestEntryData`, `QuestSystem` | `Instance`, `TrackedQuestId`, `IsTrackedManuallyPinned`, `OnQuestsChanged`; `GetSortedQuests(out dividerIdx)` (4-tier: pinned → active main → active side → completed), `SetTrackedQuest(id, playSfx)`, `AcceptQuest`, `AdvanceObjective`, `SetObjectiveCompleted`, `CompleteQuestWithExp`, `IsReadyToTurnIn`, `ExportQuests`, `LoadQuests`, `ClearAllQuests` |
| `SaveSystem.cs` | `SkillRankSaveEntry`, `GameSaveData` (`v4`), `SaveSlotSummary`, `SaveSystem` | 4 atomic slots (`save_slot_1..4.json`) + legacy `save_slot0.json` migration; `ActiveSlotIndex`, `SuppressAutoLoadOnAwake`, `HasSlot`, `HasAnySave`, `GetMostRecentSlotIndex`, `GetAllSlotSummaries`, `SaveToSlot`, `Save`, `LoadSlot`, `Load`, `TryLoadSlotInto`, `DeleteSlot/CurrentSave/AllSaves` |
| `ScenePortalTrigger.cs` | `ScenePortalTrigger : IPlayerInteractable` | Cross-scene portal + `requireSwordUnlocked` Sương Rỗng toast |
| `SkillVfxLibrary.cs` | `SkillVfxLibrary : ScriptableObject` | `LoadOptional()` (`Resources/SkillVfxLibrary`), 18 pixel VFX sprites |

### 5.2 Player, Combat, Skills & Stats (`Assets/Scripts/Player/` — 6 files)
| File | Types / Base | Key API / Formulas / Callers |
|---|---|---|
| `ArenPlayerController.cs` | `ArenPlayerController : MonoBehaviour` | `Instance`, `event OnActiveSkillRequested`, `moveSpeed=4.0`, `sprintMult=1.4`, `dashSpeed=7.2`, `dashDur=0.30`, `dashIFrames=0.24`, `comboStepWindow=1.5`, 3-hit combo (`0.21u`/`0.21u`/`0.48u` lunge; Hit 3 `1.45×` mult); `ExternalAttackLocked`, `ExternalMovementAndRollLocked`, `StopImmediateMovement()`, `OnCustomDeathHandler`, `TakeDamageWithIFrames`, `GrantInvulnerability(s)`, `ReviveInPlace`, cutscene helpers, `SyncSwordVisual`, `Map1AEconomyHud.IsPointerOverNearbyWorldShop()`, world `[E]` prompt `OnGUI` fallback for doors/well/gallery |
| `ArenSkillController.cs` | `ArenSkillController : MonoBehaviour` | Executes 5 active skills (`Q/R/C`) via `SkillCatalog`; `TryCastSlot(idx)`, `TryDamageColliderOnce(...)`, `ClearAllSkillState(resetCD)`, `IsBlockingMovement`, `HasSkillIFrames`, `IsGuardActive`, `ActiveGuardDamageReduction`, `OnGuardAbsorbedHit()`, `SpawnCritSparkVfx`, `SpawnLifestealSparkVfx` |
| `ArenChibiVisuals.cs` | `ArenChibiVisuals`, `SwingPhase` | 78-frame `ArenSmooth` anim, sword/scabbard layering, `SyncEquippedArmorVisuals` (loads full `48`-frame `overrideSprites` + `30`-frame `overrideSprintRollSprites` by direct grid index `dirRow * 16 + col` / `dirRow * 10 + col` w/ `ValidateSpriteArrayComplete()` loud `Debug.LogError` if incomplete; silent `GetOrCreateEmeraldCloakTexture()` cloak-only fallback permanently removed; clears stale tint/MPB on swap; restores default `ArenSmooth` instantly on unequip), `SetVisualAlpha`, `SetTint`, `SetSkillVisualOffset`, `TriggerAttackSwing`, `CancelActiveAttackForRoll`, `SpawnDashAfterimage`, `TriggerFootstepDust` |
| `ArenHybridEquipment.cs` | `ArenHybridEquipment`, `FrameSocket` *(global ns)* | Legacy modular socket fallback (`ApplyFrame`) |
| `PlayerProgressState.cs` | `IPlayerInteractable`, `PlayerProgressState : MonoBehaviour` | **Central Persistent State:** `MaxSkillRank=5`, `MaxAncientSwordLevel=10`, `MaxPotionPouchTier=5`, `MaxUnlockedPotionPouchTierCh1=2`, `FixedFoodCarryCap=5`, `DefaultMaxLevel=50`. **Formulas:** `MaxHP = baseMaxHP(100) + (Lv-1)*5 + bonusMaxHp + gearMaxHp`; `ATK = (baseAtk(15) + (Lv-1)*1 + AncientSwordAtkTable[lvl] + gearAtk) * (1 + bonusAtkPct)`; `EXP = Round(100 * 1.15^(Lv-1))`; `SkillResetCost = 20 * Lv`. **API:** `RecalculateTalentModifiers()` (deterministic reset, zero drift, safe HP clamp), `AddGold/TrySpendGold`, `AddItem/RemoveItem/GetItemCount`, `EquipItem/UnequipItem/UnequipSlot`, `SetQuickSlotItem/CycleNextQuickSlotPotion`, `TryUseConsumable` (out-of-combat & full-HP/Stam guards, independent Potion/Food buffs), `TryResetAllSkillsAndTalents`, `GetPotionPouchCap/GetMaxCarryLimit/GetNextPotionPouchCost/TryUpgradePotionPouch`, `TotalPlaySeconds` (ticks only in gameplay when `Time.timeScale > 0`), `ApplyBloodbladeLifesteal`, `ExportSaveData/ApplyLoadedSaveData/ResetForFreshSave` |
| `SkillCatalog.cs` | `SkillCatalog` (static) | Single Source of Truth for 5 Active & 6 Passive Rank `1..5` specs; `BaseCritDamageMultiplier=1.32f`, `MaxCombinedDamageReduction=0.80f`, `RollDamage(...)`, `FormatActiveSummary`, `FormatPassiveSummary` |

### 5.3 Items, Inventory, Loot & Crafting (`Assets/Scripts/Systems/Items/` — 6 files)
| File | Types / Base | Key API / Rules |
|---|---|---|
| `ItemTypes.cs` | `ItemCategory`, `EquipSlot`, `ConsumableGroup`, `ItemRarity`, `ItemStackSave`, `RecipeIngredient`, `ActiveBuffState`, `ItemUiHelpers` | `GetRarityColor(rarity, onLight)`, `GetRarityFrameTint`, `GetRarityLabel`, `GetTypeBadgeText` |
| `ItemDefinitionSO.cs` | `ItemDefinitionSO : ScriptableObject` | `IsQuickSlotEligible` (`Consumable && Potion && allowQuickSlot`), `IsUnsellableEffective` (`unsellable || Quest || Relic`), `BuildCompactEffectText()`, `useCloakTint`, `cloakTintColor`, `overrideSprites`, `overrideAnimator` (non-destructive ArmorSet swap hooks!) |
| `CraftingRecipeSO.cs` | `CraftingRecipeSO : ScriptableObject` | `recipeId`, `displayName`, `isSwordUpgrade`, `targetSwordLevel`, `resultItemId`, `goldCost`, `bonusAtkGrant`, `ingredients[]` |
| `ItemDatabaseSO.cs` | `ItemDatabaseSO : ScriptableObject` | `Instance` (`Resources/ItemDatabase`), `GetItemStatic(id)`, `GetItem(id)`, `GetRecipe(id)`, `goldCoinIcon`, `items[]`, `recipes[]` |
| `EnemyLootSystem.cs` | `EnemyLootSystem` (static) | `GrantLootForEnemyDefeat(RpgEnemyController)` — converts drops to `WorldLootPickup` coins & items; Boss drops 1× `mat_guardian_core` + 1× `mat_guardian_shard` + 6-coin `300g` shower (`autoCollectOnExit: true`) |
| `WorldLootPickup.cs` | `WorldLootKind`, `WorldLootPickup : MonoBehaviour` | Arc/bounce + `Physics2D` clamp, `0.28s` grace, `2.60u` magnet; dynamic scale from `sprite.bounds.size` (Gold `0.30u`, item `0.38u`, Relic `0.46u`); rarity halos; streak chime pitch; `CollectAllGuaranteedPickupsImmediately()` on `sceneUnloaded` |

### 5.4 UI Menus, HUDs & Economy (`Assets/Scripts/UI/` — 15 files)
| File | Types / Base | Key API / Notes |
|---|---|---|
| `Map1AEconomyHud.cs` | `MarketPanelKind`, `ShopOfferDef`, `Map1AEconomyHud` | Crafted walnut/parchment NPC Action Menus & 6 modals (`1080×728`, `sortingOrder = 108`). **Clint-style SINGLE-SLOT progressive Forge** (`MarketPanelKind.Forge`): Row 0 swaps in-place `+0→+1` → `+1→+2` → locked Ch.2 `+2→+3`; `recipe_set_guardian` removed (Mini-Boss drop only); Row 1 `Dây Chuyền Cổ Điện`; bottom tooltip auto-syncs to row 0/hover/click + UI anvil sparks + `sfx_anvil_forge.wav`. Forging `+1→+2` triggers `~1.8s` **Masterwork Reveal** (`sfx_anvil_masterwork.wav`, double emerald-gold spark bursts, `0.88x` zoom-in, non-blocking `"KIẾM CỔ +2 · KIẾM KHÍ XANH LỤC"` banner, Bram quote). **Inn Rest (`TryInnRest(15)`)**: `-15g` anytime, `~2.4s` unscaled **Sunrise Micro-Cutscene** (BGM duck + cozy fade → `sfx_inn_morning.wav` + `"Sáng hôm sau · 06:00"` parchment subtitle + `TriggerRoomSunriseFlourish(2.2f)` + warm golden wash → `06:00 Sáng`, `RestoreFull()`, `BreakableProp.ResetAllInActiveScene()`, auto-save) |
| `EscMenuHud.cs` | `EscMenuTab` (6), `MapPinData`, `ChapterMapData`, `EscMenuHud` | 6-tab pause UI (`sortingOrder=100`, Toast `sortingOrder=150`): `NHÂN VẬT` (3-slot Gear + 3+3 skills), `KỸ NĂNG` (Gold-gated reset), `TÚI ĐỒ` (5 filters, hidden EquipSlot chip, `SL: X/Y (ĐÃ ĐẦY)`, `PlayConsumableSfx`), `NHIỆM VỤ` (4-tier sort, pin `F`/double-click, crisp walnut `Loại:` badge pill displaying `Nhiệm vụ chính` `#F2CA6B` / `Nhiệm vụ phụ` `#8CC9C0` + ` · ✓ Đã hoàn thành`), `BẢN ĐỒ` (`world_map_ch1` + 2×3 `Map1A_LandmarkStrip` with 6 color-coded village landmarks), `HỆ THỐNG` (sliders, Save Slots). `IsMenuOpen`, `OpenToTab`, `OpenInventoryFiltered`, `ShowToast`, `ShowLootToast`, `TriggerTransitionFade` |
| `PlayerStatusHud.cs` | `PlayerStatusHud` | Top-left HP/Stamina/EXP + `[Q][R][C]` skills + rotating `[1]/[Z]/Scroll` Potion Quick-Slot (with amber `FullCapDot` & `#F7D97E` count when at cap) + independent Potion/Food buff chips + bottom-right loot toast + **Low-HP pulsing wine-crimson screen-edge vignette (`HP < 25%`, `raycastTarget = false`)** (`sortingOrder = 52`). Calls `PlayConsumableSfx` |
| `TimeOfDayHud.cs` | `TimeOfDayHud` | Top-right clock (`sortingOrder = 50`). Hotkey hint (`F5-F8 đổi giờ · F9 dừng`) gated strictly inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD` (compact `252×56` in release!) |
| `QuestTrackerHud.cs` | `QuestTrackerHud` | Collapsible right-side live tracker (`NHIỆM VỤ PHỤ` `#8CC9C0`, wrapped dynamic height) |
| `DialogueBoxHud.cs` | `DialogueSession`, `DialogueBoxHud` | Typewriter wood/gold NPC dialogue overlay (`IsDialogueOpen`, `RecentlyClosed`) |
| `SaveSlotMenuHud.cs` | `SaveSlotMenuMode`, `SaveSlotMenuHud` | Reusable Campfire Rest & 4-slot Save/Load/Delete modal (`OpenCampfireMenu`, `OpenSlotPicker`) |
| `BossHealthBarHud.cs` | `BossHealthBarHud` | Bottom-center Boss HP bar (locks Phase 2 title during death fade; clears on `sceneLoaded`) |
| `MainMenuController.cs` | `MainMenuScreenState`, `MainMenuController` | Title screen stack, Settings, 4-slot Continue picker, New Game |
| `MainMenuVideoBackground.cs` | `MainMenuVideoBackground` | Plays `Assets/Video/ThungLungVanMoc_MainMenu_Loop.mp4` |
| `MenuButtonStyleFX.cs` | `MenuButtonStyleFX` | Main Menu button hover/press polish |
| `CrispUiText.cs` | `CrispUiText : Text` | 2× FreeType supersampled UGUI `Text` (cap `<= 160px` atlas) |
| `PixelTextSpacing.cs` | `PixelTextSpacing : BaseMeshEffect` | Character/word spacing modifier |
| `UiThemeConfig.cs` | `UiThemeConfig : ScriptableObject` | Sprite & campfire material slots (`_Game/Resources/UiThemeConfig`) |
| `MinimapHud.cs` | `MinimapHud` | Retired stub (self-destructs on `Awake`; no corner minimap) |

### 5.5 NPCs, Enemies, Variants & Boss (`Assets/Scripts/NPC/` — 24 files)
- **`Assets/Scripts/NPC/` (8):** `VillageNpcInteractable.cs` (10 NPCs, 3-stage reactive dialogue, `Innkeeper` cozy rest menu, `RangerScout` `q_side_ancient_echoes`, `GetDoorForwardMarkerCode()` doorway quest forwarding, pixel bronze anvil on Bram & sage flask on Lyra), `Map1AMarketStallInteractable.cs`, `RpgEnemyController.cs`, `EnemyCombatJuice.cs`, `EnemyOverheadHealthBar.cs`, `EnemyVfxFactory.cs`, `RandomEnemySpawner.cs`, `BossGuardianSpawnMarker.cs`.
- **`Assets/Scripts/NPC/MiniBoss/` (5):** `ShadowFangAssetLibrary.cs` (7 direwolf `.wav` slots + 6 legacy aliases, 13/13 non-null in YAML), `ShadowFangMiniBossController.cs` (`MiniBossId = "miniboss_1b_shadow_fang"`, guaranteed 2D `spatialBlend = 0f` + `ignoreListenerPause = true`, BGM duck `0.34x`/`0.35x` restored on death/disable/destroy/unload, explicit `bodyRenderer.enabled = true` & `Y_Sorted` `sortingOrder = 2`), `ShadowFangMiniBossHud.cs`, `ShadowFangProjectile.cs`, `ShadowFangVisuals.cs`.
- **`Assets/Scripts/NPC/Variants/` (2):** `MistSlimeVariant.cs`, `AlphaWolfVariant.cs`.
- **`Assets/Scripts/NPC/CrystalEye/` (2):** `CrystalEyeEnemyBehavior.cs`, `CrystalEyeProjectile.cs`.
- **`Assets/Scripts/NPC/Boss/` (7 — PROTECTED gameplay):** `BossGuardianConfig.cs`, `BossGuardianController.cs`, `BossGuardianVisualFactory.cs`, `BossProceduralAnimator.cs`, `BossTelegraphVfx.cs`, `BossCutsceneHud.cs`, `BossArenaPortalGate.cs`.

### 5.6 World, Atmosphere, Cutscenes & Map-Specific Scripts (`Assets/Scripts/Environment/` — 46 files)
- **`Assets/Scripts/Environment/` (34):** `InteriorWindowLightBeam.cs` (`InteriorWindowLightBeam` synced to `GameTimeOfDayManager` + `TriggerSunriseFlourish`; `InteriorSpriteLoopAnimator` for 4-frame hearths/cauldron & 2-frame wall sconces), `LockedDoorInteractable.cs` (`[E]` + Click locked-door handler on 7 non-enterable `Map1A` buildings w/ proximity padlock icon & `sfx_lock_rattle.wav`), `InteriorRoomController.cs` (`GalleryArtifactInteractable` w/ golden twinkle burst + `PageTurn`/`TeaChime` SFX, `TriggerRoomSunriseFlourish`, `~0.25s` black fade, `#0B090D` bg swap, `IsIndoors` lighting/pollen & indoor room ambience IDs, Elder Hall gallery showcase), `BuildingDoorPortal.cs` (`ConfigureEntrance/ConfigureExit`, `[E]` + Click + south step-out trigger w/ `0.45s` grace, doorway `!`/`?`/`◆` forwarding), `VillageWellInteractable.cs` (`5g` wish → `+45g` + `1× Trà` + water bubbles + `sfx_well_wish.wav`), `TreasureChestInteractable.cs` (`sfx_chest_open.wav`), `BreakableProp.cs` (`ResetAllInActiveScene`, `sfx_prop_break_wood.wav`), `Chapter2PortalGate.cs` (SOLE Ch.2 gate in `Map1D_BossArena`; Ch.1 Clear Card showing `Rương ẩn X/5`, `Mini-Boss ẩn X/1`, `Cổ văn đã tìm X/4`, `Thời gian chơi` at `sortingOrder = 135`), `VillageAmbientMotesFX.cs`, `TrainingDummyTarget.cs`, `CheckpointInteractable.cs`, `CampfireEmbersFX.cs`, `Light2DFlicker.cs`, `IntroCutsceneController.cs`, `SwordAltarInteractable.cs`, `SwordPullCutsceneController.cs`, `SwordPullCeremonyVfx.cs`, `TeleportPedestalInteractable.cs`, `StoryClueInteractable.cs`, `VoidFogPreSwordGate.cs`, `GladeAmbientParticlesFX.cs`, `CorruptedAmbientParticlesFX.cs`, `ArenaAmbientParticlesFX.cs`, `TreeCanopyLeafDropper.cs`, `SpiritLakeController.cs`, `LakeWaterReflector.cs`, `LakeFishController.cs`, `WindmillBladesRotator.cs`, `MapShadowController.cs`, `ProjectedSpriteShadow.cs`, `ContactShadowElement.cs`, `Map1CFlameAnimator.cs`, `Map1DFlameAnimator.cs`, `Map1DFloatingShard.cs`.
- **`Assets/Scripts/Environment/Map1B/` (5):** `Map1BSwordGladeAssetLibrary.cs`, `Map1BSwordGladeController.cs`, `Map1BSwordGladeHud.cs`, `Map1BMistBarrier.cs`, `Map1BTelegraphVfx.cs`.
- **`Assets/Scripts/Environment/Map1C/` (7):** `Map1CAssetLibrary.cs`, `Map1CTempleGateController.cs`, `Map1CTempleGateHud.cs`, `Map1CSealCluster.cs` (ward shards, 2-wave ambush, crystal break shake/hitstop + flying violet shards + parabolic `Map1CSealEnergyArc` glowing energy streak arcing to North Gate `(0.5, 7.2)`), `Map1CAltarSealCage.cs`, `Map1CGuardianStatueInteractable.cs`, `Map1CNorthBossGateInteractable.cs` (post-Boss prompt `[E] Vào Điện Cổ (Đã thanh tẩy)` → transitions cleanly to `Map1D_BossArena`, ZERO duplicate `Chapter2PortalGate`).

### 5.7 Editor Builders & Tools (`Assets/Scripts/Editor/` — 16 files)
Full exact `[MenuItem]` table in Section 10. Files: `ArenChibiSetupEditor.cs`, `ArenSetupEditor.cs`, `BossAssetImporterEditor.cs`, `BuildMainMenuEditor.cs`, `BuildMap1AEditor.cs`, `BuildMap1BEditor.cs`, `BuildMap1CEditor.cs`, `BuildMap1DEditor.cs`, `Chapter1AudioSetupEditor.cs`, `GameFontSetupEditor.cs`, `ItemDatabaseSetupEditor.cs`, `Map1BSwordGladeSetupEditor.cs`, `MapShadowBuilderHelper.cs`, `PixelArtSetupTool.cs`, `SkillVfxAssetPostprocessor.cs`, `UiThemeSetupEditor.cs`.

---

## 6. Save Schema & Migration Contract (`GameSaveData` — `version = 4`)

- **Path:** `Application.persistentDataPath/save_slot_{1..4}.json` (atomic `.tmp` → replace). Legacy `save_slot0.json` auto-migrates once into Slot 1 (`EnsureLegacyMigrated()`).
- **Save Triggers:** Manual save at Campfire Checkpoints (`SaveSlotMenuHud`); auto-save into `ActiveSlotIndex` (ONLY if slot already exists!) on Skill Reset, Forge/Alchemy/Market buy/sell, Pouch upgrade, and `Chapter2PortalGate` interaction. New Game NEVER deletes existing slots.

| Field | Type | Default | Meaning / Migration / Guard |
|---|---|---|---|
| `version` | `int` | `3` (written `4`) | Format version |
| `slotIndex` | `int` | `1` | `1..4` |
| `hasSword` | `bool` | `false` | Ancient Sword unlocked (`Map 1B`) |
| `map1bCleared` | `bool` | `false` | Fallback `|| hasSword` |
| `map1cMiraDiaryFound` | `bool` | `false` | Mira's diary inspected |
| `map1cSealsBroken` | `bool[4]` | `new bool[4]` | Normalized to length `4` on load |
| `map1cAllSealsBroken` | `bool` | `false` | Fallback `|| brokenCount >= 4` |
| `map1cNorthGateCutscenePlayed` | `bool` | `false` | Prevents replay |
| `chapter1Cleared` | `bool` | `false` | Fallback `|| defeatedBossIds.Contains("boss_guardian_map1d")`; set by `Chapter2PortalGate` |
| `level` | `int` | `1` | Clamped `1..maxLevel (50)` |
| `currentExp` | `int` | `0` | `0` if max level |
| `unspentSkillPoints` | `int` | `0` | Active skill pool (`+1/level`) |
| `unspentTalentPoints` | `int` | `0` | Passive talent pool (`v<2` backfill: `(Lv-1) - spentTalent`) |
| `currentHP` | `int` | `100` | Clamped `1..MaxHP` (or `MaxHP` if `<=0`) |
| `lastCheckpointId` | `string` | `cp_map1a_village` | Validated against `unlockedCheckpointIds` |
| `unlockedCheckpointIds` | `List<string>` | `[]` | Always ensures `cp_map1a_village` |
| `defeatedBossIds` | `List<string>` | `[]` | Persists `boss_guardian_map1d` |
| `lastSavedIsoUtc` | `string` | `""` | ISO-8601 roundtrip UTC |
| `sceneName` / `locationDisplayName` | `string` | `Map1A_MocKhe` / `Làng Mộc Khê` | Slot-card metadata |
| `activeQuestTitle` | `string` | `""` | Slot-card preview |
| `timeHours` | `float` | `11.5f` | Day/Night hour restored on load |
| `defeatedMonsters` | `int` | `0` | Total kills |
| `skillRanks` | `List<SkillRankSaveEntry>` | `[]` | `{skillId, rank}` clamped `0..5` |
| `equippedActiveSkillIds` | `List<string>` | `[]` | `3` active slots (`rank >= 1` required) |
| `equippedPassiveTalentIds` | `List<string>` | `[]` | `3` passive slots (`equippedPassiveSkillIds` legacy fallback) |
| `acceptedQuests` | `List<QuestEntryData>` | `[]` | Full quest list & objectives |
| `trackedQuestId` | `string` | `""` | Active tracked/pinned quest |
| `trackedQuestManuallyPinned` | `bool` | `false` | If `false`, auto-prefers active Main Quest |
| `inventoryItemIds` | `List<string>` | `[]` | Legacy ignored cleanly |
| `inventoryItems` | `List<ItemStackSave>` | `[]` | `{itemId, quantity}` |
| `gold` | `int` | `0` | Clamped `>= 0` |
| `ancientSwordLevel` | `int` | `0` | Clamped `0..10` |
| `equippedArmorSetId` / `Accessory1Id` / `Accessory2Id` | `string` | `""` | Sanitized against owned count (no single-copy dupe in PK1+PK2!) |
| `quickSlotItemId` | `string` | `""` | Must pass `IsQuickSlotEligible` |
| `bossMap1DCoreGranted` | `bool` | `false` | Old-save catch-up grants `1× mat_guardian_core + 300g` ONCE if Boss dead & flag false |
| `bossMap1DShardGranted` | `bool` | `false` | Old-save catch-up grants `1× mat_guardian_shard` ONCE on load if Boss dead & flag false |
| `starterItemsGranted` | `bool` | `false` | Old-save catch-up grants `2 HP + 1 Stam + 1 Bread` (+`30g` if `v<4 && gold<=0`) ONCE if 0 potions owned |
| `potionPouchTier` | `int` | `0` | Clamped `0..5`. **Over-cap old saves NEVER delete items** (shows `(4/3)` + `ĐÃ ĐẦY`) |
| `totalPlaySeconds` | `float` | `0f` | Gameplay runtime seconds (NaN/`<0` clamped to `0`); displayed on Ch.1 Clear Card |
| `openedChestIds` | `List<string>` | `[]` | Opened treasure chests (`5` total across Map1A–1C) |
| `defeatedMiniBossIds` | `List<string>` | `[]` | Defeated mini-bosses (`miniboss_1b_shadow_fang`) |
| `discoveredLoreIds` | `List<string>` | `[]` | Read Lore scrolls (`4` total; feeds Elder Hall showcase & `q_side_ancient_echoes`) |
| `villageWellSecretClaimed` | `bool` | `false` | Locks the `Map1A` Village Well secret after first 5g wish |

---

## 7. Complete Game Data Catalogs (Exact Asset & Code Values)

### 7.1 Items (`Assets/ScriptableObjects/Items/` — 23 `ItemDefinitionSO` Assets)
All icons live at `Assets/Sprites/Items/{itemId}.png` (`32×32`, `Point`, Uncompressed; plus `item_gold_coin.png`).

| `itemId` | Display Name | Category / Slot / Group | Quick? | OutOfCombat? | Rarity | Buy / Sell | Unsell | Carry Cap | Exact Stats / Effects |
|---|---|---|:---:|:---:|---|---|---|---|---|
| `set_moc_khe_guardian` | Bộ Hộ Vệ Mộc Khê | Equipment / `ArmorSet` | — | — | Uncommon | `0 / 100` | No | 1 | `+45 HP`, `+15 ST`, `+7% DR`, `+0.05x ASPD`, full 48-frame `overrideSprites` + 30-frame `overrideSprintRollSprites` (`useCloakTint=0`, 0 nulls) |
| `acc_moc_khe_charm` | Bùa Mộc Khê | Equipment / `Accessory` | — | — | Common | `110 / 50` | No | 1 (shop) | `+20 HP`, `+4% DR` |
| `acc_crystal_ring` | Nhẫn Tinh Thể | Equipment / `Accessory` | — | — | Uncommon | `160 / 72` | No | 2 (shop) | `+5 ATK`, `+5% Crit` |
| `acc_shadow_fang_ring` | Nhẫn Nanh Hắc Sương | Equipment / `Accessory` | — | — | Rare | `0 / 0` | **Yes** | 1 | `+8 ATK`, `+7% Crit`, `+2.2 ST/s` (drop from `miniboss_1b_shadow_fang`) |
| `acc_guardian_pendant` | Dây Chuyền Cổ Điện | Equipment / `Accessory` | — | — | Relic | `0 / 0` | **Yes** | 1 | `+25 HP`, `+10% ATK`, `+6% Crit` |
| `con_hp_potion_1` | Bình Máu I | Consumable / `Potion` | **Yes** | No | Common | `35 / 16` | No | Pouch `3..8` | Hồi `35% HP`, CD `2.5s` |
| `con_stamina_potion_1` | Bình Stamina | Consumable / `Potion` | **Yes** | No | Common | `25 / 11` | No | Pouch `3..8` | Hồi `65% ST`, CD `1.5s` |
| `con_atk_tonic` | Thuốc Cường Lực | Consumable / `Potion` | **Yes** | No | Uncommon | `60 / 27` | No | Pouch `2..6` | `+20% ATK`, `+8% Crit` trong `30s`, CD `2s` |
| `con_ward_tonic` | Thuốc Hộ Thể | Consumable / `Potion` | **Yes** | No | Uncommon | `60 / 27` | No | Pouch `2..6` | `+15% DR` trong `30s`, CD `2s` |
| `con_village_bread` | Bánh Mì Nóng | Consumable / `Food` | No | **Yes** | Common | `18 / 8` | No | Fixed `5` | Hồi `25% HP`, CD `3s` (ngoài giao tranh) |
| `con_moc_khe_tea` | Trà Mộc Khê | Consumable / `Food` | No | No | Common | `30 / 14` | No | Fixed `5` | `+15% Hồi ST`, `+10% Vàng rơi` trong `180s`, CD `2s` |
| `mat_slime_gel` | Dịch Slime | Material | — | — | Common | `0 / 6` | No | 99 | Drop from Slimes |
| `mat_mist_gel` | Dịch Sương Tinh Khiết | Material | — | — | Uncommon | `0 / 14` | No | 99 | Drop from Mist Slimes |
| `mat_wolf_fang` | Nanh Sói | Material | — | — | Common | `0 / 10` | No | 99 | Drop from Wolves |
| `mat_alpha_pelt` | Da Sói Đầu Đàn | Material | — | — | Uncommon | `0 / 28` | No | 99 | Drop from Alpha Wolves |
| `mat_crystal_shard` | Mảnh Tinh Thể Sương | Material | — | — | Uncommon | `0 / 16` | No | 99 | Drop from CrystalEye |
| `mat_crystal_core` | Lõi Tinh Thể Tím | Material | — | — | Rare | `0 / 40` | No | 99 | Drop from CrystalEye |
| `mat_guardian_core` | Lõi Cổ Điện | Material / Relic | — | — | Relic | `0 / 0` | **Yes** | 1 | Guaranteed 1× Boss drop (`Map1D`) |
| `mat_guardian_shard` | Mảnh Lõi Cổ Điện | Material / Relic | — | — | Relic | `0 / 0` | **Yes** | 99 | Guaranteed 1× Boss drop (`Map1D`); used for `Kiếm Cổ +1 → +2` |
| `lore_valley_chronicle` | Biên Niên Thung Lũng | Quest / Lore | — | — | Common | `0 / 0` | **Yes** | 1 | Readable scroll (`chest_1a_windmill`) |
| `lore_sword_oath` | Lời Thề Kiếm Cổ | Quest / Lore | — | — | Uncommon | `0 / 0` | **Yes** | 1 | Readable scroll (`chest_1b_altar_back`) |
| `lore_mira_note_2` | Mẩu Giấy Ướt Của Mira | Quest / Lore | — | — | Uncommon | `0 / 0` | **Yes** | 1 | Readable scroll (`chest_1c_blossom_secret`) |
| `lore_temple_seal` | Mảnh Văn Bia Cổ Điện | Quest / Lore | — | — | Rare | `0 / 0` | **Yes** | 1 | Readable scroll (`chest_1c_mist_hollow`) |

*(Note: Icons are bespoke crisp `32×32` `Point`-filtered pixel assets generated via `ItemDatabaseSetupEditor`; `set_moc_khe_guardian` swaps ALL 78 Aren frames [`48` idle/walk/attack/dash + `30` sprint/roll] with full bronze/steel/emerald armor!)*

### 7.2 Crafting, Forge, Alchemy, `Túi Dược Phẩm` & Market Stalls
- **`Kiếm Cổ` Bonus ATK Table (`AncientSwordAtkTable` in `PlayerProgressState.cs` — 2 Tiers per Chapter):**
  - `+0: 0 | +1: 8 | +2: 18 | +3: 28 | +4: 39 | +5: 51 | +6: 64 | +7: 78 | +8: 93 | +9: 109 | +10: 126`
- **Active Forge Recipes (`ItemDatabase.asset` — 3 active `CraftingRecipeSO`, single progressive Sword slot):**
  - `recipe_sword_1` (**Kiếm Cổ +0 → +1**): `80g` + `3 mat_slime_gel` + `4 mat_wolf_fang` + `3 mat_crystal_shard` (`+8 ATK`, cyan-blue slash)
  - `recipe_sword_2` (**Kiếm Cổ +1 → +2**, replaces `+0→+1` in-place): `180g` + `1 mat_guardian_shard` + `1 mat_alpha_pelt` + `2 mat_mist_gel` + `4 mat_crystal_shard` (`+10 ATK`, total `+18 ATK`, shifts slash arc/thrust/sparks → **emerald-forest green `#34D97B` / `#A8FFC4`**)
  - `recipe_acc_guardian_pendant` (**Dây Chuyền Cổ Điện**): `180g` + `1 mat_guardian_core` + `2 mat_crystal_core`
  - *(Removed from Forge: `Bộ Hộ Vệ Mộc Khê` now drops exclusively from `Chiến Lang Hắc Sương` in `Map1B`!)*
  - Locked teaser row (at `>= +2`): `Kiếm Cổ +2 → +3` — *"Cần nguyên liệu Chương 2 — Rừng Thì Thầm"*
- **Lyra Alchemy (`Map1AEconomyHud.AlchemyRecipes`):**
  - `con_hp_potion_1`: `15g` + `2 mat_slime_gel`
  - `con_stamina_potion_1`: `12g` + `1 mat_slime_gel` + `1 mat_wolf_fang`
  - `con_atk_tonic`: `30g` + `1 mat_mist_gel` + `1 mat_crystal_shard`
  - `con_ward_tonic`: `30g` + `1 mat_mist_gel` + `1 mat_wolf_fang`
- **`Túi Dược Phẩm` Upgrade Table (`PlayerProgressState.PotionCapTable`):**
  - Tier `0` (Default): HP `3` / Stam `3` / Atk `2` / Ward `2`
  - Tier `1` (Ch.1 Early): HP `4` / Stam `4` / Atk `3` / Ward `3` — Cost `0→1`: `80g` + `4 mat_slime_gel` + `3 mat_wolf_fang`
  - Tier `2` (Ch.1 Late): HP `5` / Stam `5` / Atk `3` / Ward `3` — Cost `1→2`: `160g` + `1 mat_alpha_pelt` + `2 mat_mist_gel` + `2 mat_crystal_shard`
  - Tier `3–5` (Future Ch.2–5, locked teaser row at Tier 2): `6/6/4/4` → `7/7/5/5` → `8/8/6/6`
  - Food (`con_village_bread`, `con_moc_khe_tea`): Fixed cap `5` each.
- **East Market Stalls (`Map1AEconomyHud.cs`):**
  - **Sạp Ẩm Thực (Blue):** Bread `18g`, Tea `30g` (cap `5`)
  - **Sạp Dược Phẩm (Green):** HP `35g`, Stam `25g`, Atk `60g`, Ward `60g` (pouch cap)
  - **Sạp Cổ Vật & Tinh Thể (Purple):** Charm `110g` (max 1), Crystal Ring `160g` (max 2), locked Ch.2 teaser
  - **Tạp Hóa & Thu Mua (Red):** Sells owned non-Relic/non-Quest/non-equipped stacks (`Bán 1` / `Bán hết (×N)`, confirmation modal for Rare/Equipment)

### 7.3 Enemies & Loot Tables (`EnemyLootSystem.cs`)
| Archetype / Variant | Gold Drop | Item Drops | Notes |
|---|---|---|---|
| `ForestSlime` (normal) | `4–7g` (1 coin) | `mat_slime_gel` (`70%`) | `Map1B` / weak slime |
| `MistSlime` (`Map1C` / HP≥80) | `6–10g` (2 coins) | `mat_slime_gel` (`65%`), `mat_mist_gel` (`35%`) | Spawns mist puddle |
| `CorruptedWolf` (normal) | `9–14g` (1 coin) | `mat_wolf_fang` (`65%`) | Lunge telegraph |
| `AlphaWolf` (HP≥200 / `"Alpha"`) | `40–55g` (3 coins) | `mat_wolf_fang` (`1–2`, `100%`), `mat_alpha_pelt` (`100%`) | Elite variant |
| `CrystalEye` (`Enemy_CrystalEye.prefab`) | `12–18g` (2 coins) | `mat_crystal_shard` (`70%`), `mat_crystal_core` (`20%`) | Reusable ranged orb mob |
| `BossGuardian` (`Map1D`, protected) | `300g` (6 coins) | `mat_guardian_core` + `mat_guardian_shard` (`100%`, 1× each, `autoCollectOnExit`) | 2-phase Soulslike boss |

### 7.4 Leveling, Active Skills & Passive Talents (`SkillCatalog.cs`)
- `maxLevel = 50`, `EXP(Lv) = Round(100 * 1.15^(Lv-1))`, `+1 SkillPt` + `+1 TalentPt` + `+5 MaxHP` + `+1 ATK` per level. Skill Reset cost: `20 * level` Gold.
- **5 Active Skills (Ranks `1..5`, equipped `Q/R/C`):** `skill_piercing_dash` (20 ST, CD 4.6→3.0s, 140→240%), `skill_whirlwind` (24 ST, CD 5.6→4.0s, 3×50→4×68%), `skill_leap_slash` (26 ST, CD 6.5→4.5s, 180→300%), `skill_guard` (18 ST, CD 8.5→5.7s, DR 35→63%, 2.5→4.5s), `skill_sword_wave` (20 ST, CD 4.2→2.6s, 125→205%, pierce 2→4).
- **6 Passive Talents (Ranks `1..5`, max 3 equipped):** `talent_strength` (+6→30% ATK), `talent_precision` (+4→20% Crit, +8→40% CritDMG), `talent_agility` (+6→30% ASPD, +3→15% Move), `talent_serenity` (+10→50 MaxST, +5→25/s regen), `talent_fortitude` (+15→75 MaxHP, +5→25% DR), `talent_bloodblade` (4→12% real-enemy lifesteal, +4→20% HP Orb).

### 7.5 Quests & Story Graph (`QuestSystem.cs`)
| `questId` | Title | Cat | Giver | Objectives → Reward |
|---|---|---|---|---|
| `q_ch1_awakening` | Lời Kêu Cứu Của Mộc Khê | Main (2★) | Elen | Reach `Map1B` → Pull sword → Kill 3 mobs → Report to Elen (`+80 EXP`) |
| `q_ch1_temple_seals` | Phá Vỡ 4 Ấn Tinh Thể | Main (4★) | Map1C driver | Clue in `Map1C` → Break 4 Seal Clusters → Kill Boss (`+420 EXP`) |
| `q_ch1_temple_boss` | Dấu Vết Mira & Đài Thờ Cổ | Main (4★) | Elen | Enter `Map1C` → Backpack → Journal → Beat Boss → Ch.2 Gate (`+220 EXP`) |
| `q_side_wolf_hunt` | Truy Quét Sói Tha Hóa | Side (2★) | Garrick (post-sword) | Kill 4 Wolves → Report (`+100 EXP`) |
| `q_side_blight_samples` | Mẫu Tinh Thể Sương Rỗng | Side (2★) | Lyra (post-sword) | 3 blight samples → Report (`+80 EXP`) |
| `q_side_altar_anomaly` | Dấu Hiệu Lạ Ở Đài Kiếm | Side (3★) | Sylvi (post-sword) | Investigate `Đài Kiếm` (`Map1B`) → Defeat `Chiến Lang Hắc Sương` → Report (`+150g`, `+180 EXP`, `+1 con_ward_tonic` or Gold equiv). Legacy incomplete `q_side_ancient_echoes` auto-migrates on load; completed archive preserved cleanly! |
- `trackedQuestId`: If `trackedQuestManuallyPinned == false`, always auto-selects first active Main Quest over Side Quests.

---

## 8. Input Map, UI Architecture & Visual Design Tokens

### Keybind Table (New Input System ONLY)
| Action | Key(s) |
|---|---|
| Move / Menu Tab Switch | `WASD` / `Arrow Keys` / `Gamepad Left Stick` (`A/D` switches ESC tabs) |
| Sprint | `Left Shift` / `Right Shift` (free in `Map1A`) |
| Basic Attack (3-hit) | `Left Click` / `J` / `Gamepad West` |
| Interact / Pin Quest | `E` / `F` / `Gamepad South` (`F` / double-click pins quest) |
| Dodge Roll | `Space` / `Gamepad East` (`25 ST`, `0.24s` i-frames, `0.55s` CD) |
| Active Skills | `Q` (Slot 0), `R` (Slot 1), `C` (Slot 2) |
| Quick-Use Potion / Cycle | `1` (use), `Z` / `Mouse Wheel` (cycle owned Potions) |
| Pause / ESC Menu | `Esc` |
| Dev Time-of-Day Test | `F5` Sáng, `F6` Trưa, `F7` Chiều, `F8` Tối, `F9` Pause (HUD hint Editor/Dev only!) |

### Canvas `sortingOrder` Stack
`50` `TimeOfDayHud` → `52` `PlayerStatusHud` (includes `LowHP_Vignette` behind plaque/slots) → `55` `CampfirePrompt_HUD_Canvas` → `100` `EscMenuHud` → `108` `Map1AEconomyHud` (Action Menus, Forge, Alchemy, Market Stalls, Sell Confirm) → `120` `Map1CTempleGateHud` modals → `135` `Chapter2PortalGate` Clear Card (`HOÀN THÀNH CHƯƠNG 1`) → `150` `Toast_HUD_Canvas` (top-most banner).

### Design Tokens & Palette
- **Fonts (`GameFontProvider`):** `DisplayFont` (`dearpix-1-94.otf`), `UiBoldFont` (`Roboto-Bold.ttf`), `UiBodyFont` (`Roboto-Medium.ttf`) rasterized at 2× via `CrispUiText`.
- **Colors:** Walnut Backing `#2C1E14`, Outer Frame `#332114`, Parchment Cream `#F0E1BE`, Header/Greeting Ink `#3D2A1A`, Antique Gold `#F7D97E` / `#F2CA6B`, Subtitle `#DCCBB0`, Effect Text `#EFE2CB`, Footer `#CBB99C`, Side Quest Jade `#8CC9C0`, Ingredient Met `#A6E0B4` (bg dark sage), Ingredient Short `#FFB0A6` (bg muted crimson), Rarity: Common cream / Uncommon green / Rare violet / Relic gold.

---

## 9. Sprites, Shaders, VFX, Audio & Video Specs

- **Aren Default Sheets (`Assets/Sprites/Characters/ArenSmooth/`):** `aren_smooth_sheet.png` (**`1536×288`**, `16×3` grid @ `96×96`, PPU=64: `idle4 + run6 + attack4 + dash2` × 3 dirs, 5 isolated slate-teal mantle colors `#1A2B36..#567E91`), `aren_sprint_roll_sheet.png` (`960×288`, `10×3` @ `96×96`, PPU=64: 6 sprint + 4 roll × 3 dirs), `aren_sword_poses.png`, `aren_scabbard.png`, `aren_thrust_streak.png`.
- **`set_moc_khe_guardian` Armor Sheet Status:** Icon `Assets/Sprites/Items/set_moc_khe_guardian.png` + BOTH full armor sheets derived from canonical `Docs/Ref/aren_moc_khe_guardian_sprint_roll_sheet.png`: `Assets/Sprites/Player/Armors/MocKhe/aren_moc_khe_guardian_smooth_sheet.png` (`1536×288`, `48/48` non-null `overrideSprites` in YAML) and `Assets/Sprites/Player/Armors/MocKhe/aren_moc_khe_guardian_sprint_roll_sheet.png` (`960×288`, `30/30` non-null `overrideSprintRollSprites` in YAML, patched col 7 tucked hair dome). Silent `GetOrCreateEmeraldCloakTexture()` cloak-only fallback permanently removed; instant clean restore to default `ArenSmooth` on unequip.
- **`Map1A` Cutaway Interiors (`Interiors_V2`):** 33 pixel-art PNGs under `Assets/Sprites/Environment/Buildings/MocKhe/Interiors_V2/` (`int_v2_room_{blacksmith,apothecary,inn,elder_hall}` shells, 5 anim/VFX sheets [`light_shaft`, `soft_shadow`, 4-frame `hearth_fire_anim`, 4-frame `cauldron_anim`, 2-frame `sconce_flame`], 24 custom furniture/clutter props). All 4 chambers use live `InteriorWindowLightBeam` shafts synced to `GameTimeOfDayManager` (zero baked light trapezoids, zero stray anvil in Blacksmith firepit, Inn Guest-Room nook partitioned in SE corner away from bar counter, zero shelf piercing windows).
- **VFX & World Scale:** `WorldLootPickup` matched to `PickupOrb` (`Gold 0.30u`, normal item `0.38u`, Relic `0.46u`). `Kiếm Cổ` tier-indexed slash palette (`CombatFeelManager.ResolveSwordSlashColors`): `+0..+1` cyan-blue → `+2..+3` vibrant emerald-forest green (`#34D97B` body / `#A8FFC4` bright core) → `+4..+5` moon-amber → `+6..+7` astral violet → `+8..+9` solar crimson → `+10` sacred gold-jade. `VillageAmbientMotesFX`: `Map1A` daylight pollen (fades out at night) + night Spirit Lake fireflies + `Map1B` west-path fireflies. `BuildMap1AEditor`: Forge flame, chimney smoke, ember particles, flickering market lanterns.
- **Shaders:** `34` `.shader` files in `Assets/_Game/Shaders/`.
- **Audio:** 6 BGM `.ogg` (Streaming Vorbis, dual-deck crossfade + BGM ducking), **4 Seamless Ambience Loop WAVs** (`CompressedInMemory`/Vorbis/Mono, dual-deck `1.2s` crossfade: `amb_fireplace_hearth`, `amb_cauldron_simmer`, `amb_village_day`, `amb_village_night`), **7 Shadow Fang Direwolf WAVs** (`DecompressOnLoad`/PCM/Mono, 2D playback, `13/13` non-null in `ShadowFangAssetLibrary.asset`), **12 World Foley WAVs** (`DecompressOnLoad`/PCM/Mono: `sfx_anvil_forge`, `sfx_anvil_masterwork`, `sfx_potion_sip`, `sfx_food_crunch`, `sfx_tea_chime`, `sfx_coin_clink`, `sfx_chest_open`, `sfx_lock_rattle`, `sfx_prop_break_wood`, `sfx_well_wish`, `sfx_inn_morning`, `sfx_page_turn`), 15 Combat WAVs, 3 Enemy Death WAVs, 24 Surface Footstep WAVs (`Grass/Stone/Wood`), 11 UI WAVs (PCM Mono). Procedural clips remain strictly as safe runtime fallbacks.
- **Video Status (`Assets/Video/ThungLungVanMoc_MainMenu_Loop.mp4`, 4.97 MB):** `ffmpeg` is **NOT installed** on PATH on this machine. Video left untouched; harmless Unity WMF warning `Color primaries 0 is unknown` remains. Re-encode manually (outside `Assets/` backup first):
  ```powershell
  Copy-Item "Assets\Video\ThungLungVanMoc_MainMenu_Loop.mp4" "Docs\MainMenu_Loop_backup.mp4"; ffmpeg -i "Docs\MainMenu_Loop_backup.mp4" -c:v libx264 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -movflags +faststart -c:a copy "Assets\Video\ThungLungVanMoc_MainMenu_Loop.mp4"
  ```

---

## 10. Editor `[MenuItem]` Builders & Tooling Table

| Exact `[MenuItem]` Label | Script Path | Purpose |
|---|---|---|
| `ThungLungVanMoc/0. Build Main Menu Scene` | `Assets/Scripts/Editor/BuildMainMenuEditor.cs` | Rebuilds `MainMenu.unity` |
| `ThungLungVanMoc/1. Setup 64px && Slice JSON` | `Assets/Scripts/Editor/PixelArtSetupTool.cs` | **Global slicer — avoid unless re-slicing raw sheets** |
| `ThungLungVanMoc/2. Build Map 1A (Moc Khe)` | `Assets/Scripts/Editor/BuildMap1AEditor.cs` | Rebuilds `Map1A_MocKhe.unity` (idempotent) |
| `ThungLungVanMoc/3. Build Map 1B (Sword Glade)` | `Assets/Scripts/Editor/BuildMap1BEditor.cs` | Rebuilds upgraded `Map1B_SwordGlade.unity` (chained) |
| `ThungLungVanMoc/4. Build Map 1C (Temple Gate)` | `Assets/Scripts/Editor/BuildMap1CEditor.cs` | Rebuilds `Map1C_TempleGate.unity` |
| `ThungLungVanMoc/5. Build Map 1D (Boss Arena)` | `Assets/Scripts/Editor/BuildMap1DEditor.cs` | Rebuilds `Map1D_BossArena.unity` |
| `ThungLungVanMoc/6. Setup Chapter 1 Audio (BGM & SFX)` | `Assets/Scripts/Editor/Chapter1AudioSetupEditor.cs` | Configures AudioImporters & `Chapter1AudioLibrary.asset` |
| `ThungLungVanMoc/Audio & UI/Sync Game Fonts (Roboto Crisp)` | `Assets/Scripts/Editor/GameFontSetupEditor.cs` | Syncs `GameFontConfig.asset` |
| `ThungLungVanMoc/Setup Player Aren (Smooth)` | `Assets/Scripts/Editor/ArenChibiSetupEditor.cs` | Slices `ArenSmooth` & updates `Player_Aren.prefab` |
| `ThungLungVanMoc/Setup Phase 1 Item Database` | `Assets/Scripts/Editor/ItemDatabaseSetupEditor.cs` | Rebuilds 23 ItemSOs, 3 active Forge RecipeSOs, 24 icons, `ShadowFangAssetLibrary`, `ItemDatabase.asset` |
| `ThungLungVanMoc/Setup Phase 1 UI Theme & Sprites` | `Assets/Scripts/Editor/UiThemeSetupEditor.cs` | Wires `UiThemeConfig.asset` |
| `ThungLungVanMoc/Import & Wire Map1D Boss Assets` | `Assets/Scripts/Editor/BossAssetImporterEditor.cs` | Protected Map 1D Boss importer |
| `Tools/ThungLungVanMoc/Setup Map 1B Sword Glade Trial` | `Assets/Scripts/Editor/Map1BSwordGladeSetupEditor.cs` | Map 1B trial library/config |
| `Tools/ThungLungVanMoc/Sync Skill VFX & Audio Libraries` | `Assets/Scripts/Editor/SkillVfxAssetPostprocessor.cs` | Syncs skill VFX/SFX libraries |
| `Tools/ThungLungVanMoc/Test Grant +5 Levels (Dev Only)` | `Assets/Scripts/Editor/SkillVfxAssetPostprocessor.cs` | Dev cheat |

---

## 11. Known Issues, Placeholders & Tech Debt

- **Pre-Rendered World/Ambience/Mini-Boss Audio (RESOLVED):** All 23 synthesized 16-bit 44.1 kHz Mono `.wav` assets (7 `MiniBoss_ShadowFang` direwolf clips, 4 seamless `Ambience` loops, 12 `SFX/World` foley clips) are imported and wired with zero nulls in `ShadowFangAssetLibrary.asset` (`13/13`) and `Chapter1AudioLibrary.asset` (`4/4` ambience + `12/12` world foley). Procedural generators remain strictly as safe runtime fallbacks.
- **Full 78-Frame `set_moc_khe_guardian` Armor Set (RESOLVED):** Both `overrideSprites` (`48/48` non-null) and `overrideSprintRollSprites` (`30/30` non-null) are wired in `set_moc_khe_guardian.asset`; `ArenChibiVisuals.GetOrCreateEmeraldCloakTexture()` silent cloak-only fallback was permanently deleted.
- **Procedural UI Icons:** `Map1AEconomyHud` draws crisp `24×24` `Point`-filtered pixel icons in code for the `Túi Dược Phẩm` pouch and `Kiếm Cổ` sword upgrade slot (replace easily once dedicated PNGs exist under `Assets/Sprites/Items/`).
- **Video Color Warning:** `ThungLungVanMoc_MainMenu_Loop.mp4` awaits manual BT.709 `ffmpeg` re-encode (command in Section 9).
- **Verified Headless Batchmode Builds (2× Idempotent Passes):** ALL 5 exact `[MenuItem]` builders — `Chapter1AudioSetupEditor.RunSetupAudio`, `ItemDatabaseSetupEditor.SetupDatabase` (`23` items, `3` recipes), `BuildMap1AEditor.BuildMap1A` (`338` Y-sorted baselines, `352` cast shadows), `BuildMap1BEditor.BuildMap1B` (`204` cast shadows, `controllers=1, Cameras=1, AudioListeners=1`), and `BuildMap1CEditor.BuildMap1C` (`157` cast shadows) — passed **2 consecutive full passes** with **ExitCode `0`, 0 CS errors, 0 CS warnings**. Open Unity for final live Play Mode verification.

---

## 12. Chapter 2 (`Rừng Thì Thầm`) Expansion Guide

1. **Create & Register Scene:** Build `Assets/Scenes/Map2A_WhisperingForest.unity` (`PPU=64`, `CameraFollow2D`, `GlobalLight2D`, `GameTimeOfDayManager`, `GameAudioManager`, `Spawn_FromChapter1`) and add to `ProjectSettings/EditorBuildSettings.asset`. `Chapter2PortalGate` in `Map1D_BossArena` checks `Application.CanStreamedLevelBeLoaded("Map2A_WhisperingForest")` and automatically transitions instead of showing the Ch.1 Clear Card once added!
2. **Add Chapter 2 Checkpoint:** Append `cp_map2a_*` to `CheckpointManager.Definitions` and add matching `MapPinData` in `EscMenuHud.Chapter1Map` (or introduce `Chapter2Map`).
3. **Unlock `Kiếm Cổ +3/+4`:** Add `CraftingRecipeSO` entries (`isSwordUpgrade=true, targetSwordLevel=3/4`) in `ItemDatabase.asset`; `AncientSwordAtkTable` already scales to `+10` (`+126 ATK`) and `CombatFeelManager.ResolveSwordSlashColors` already defines Chapter 2–5 blade color tiers! Remove or update the locked teaser row in `Map1AEconomyHud.PopulateForgeRows`.
4. **Unlock `Túi Dược Phẩm` Tier 3..5:** Update `MaxUnlockedPotionPouchTierCh1` / `GetNextPotionPouchCost` in `PlayerProgressState.cs` (`PotionCapTable` already defines Tiers `3: 6/6/4/4`, `4: 7/7/5/5`, `5: 8/8/6/6`!).
5. **New Equipment & Cloak/Sprite Swap:** Create `ItemDefinitionSO` assets under `Assets/ScriptableObjects/Items/`, register in `ItemDatabase.asset`, wire `overrideSprites` / `overrideAnimator` into `ArenChibiVisuals` when swapping `ArmorSet`.
6. **New Enemies & Drops:** Drop `Assets/Prefabs/Enemies/Enemy_CrystalEye.prefab` directly into Map 2 rooms; add new `EnemyArchetype` entries and drop branches in `EnemyLootSystem.cs`.
7. **New Quests & Market Unlocks:** Register templates via `QuestSystem.RegisterQuestTemplate(...)`; replace the locked Ch.2 teaser in `Map1AEconomyHud.RelicOffers`.
8. **Audio:** Add `bgmMap2A*` clip to `Chapter1AudioLibrary` (or new `Chapter2AudioLibrary`) and extend `GameAudioManager.ResolveBgmForScene`.
