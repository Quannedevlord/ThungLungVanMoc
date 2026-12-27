# Map 1D Boss v2 — Asset Manifest & Pre-Asset Audit

> **Project:** `ThungLungVanMoc` (Unity `6000.3.30f1` / Unity 6.3 LTS, URP 2D, `PPU = 64`, New Input System, UGUI + `GameFontProvider`)
> **Boss Entity:** `Boss_Guardian` (`"Hộ Vệ Cổ Điện"` / Phase 2: `"Hộ Vệ Cổ Điện — Sương Rỗng Thức Tỉnh"`)
> **Config Asset:** `Assets/Resources/BossGuardianConfig.asset` (`guid: 79050722f0767cc4b8aad31e276b10cf`, script `BossGuardianConfig.cs`)
> **Scene:** `Assets/Scenes/Map1D_BossArena.unity` (builder: `Assets/Scripts/Editor/BuildMap1DEditor.cs`)
> **Source Folder (outside `Assets/`):** `Docs/boss/` — generated assets here stay strictly outside `Assets/` until manually imported and assigned in `BossGuardianConfig.asset`.

---

## (a) Scene, Scale & Palette Reference

### World Scale & Framing
| Reference | Value (Verified From Code) | Notes |
|---|---|---|
| Standard PPU | **`64`** | Project-wide pixel-art standard (`assetsPPU = 64` on `CameraFollow2D`) |
| Player `Aren` (`ArenSmooth`) | `96 × 96` px frame (`1.50u × 1.50u` canvas) @ `64 PPU`, feet pivot `(0.50, 19/96 ≈ 0.198)` | Visible silhouette ≈ `~0.9–1.0u` tall |
| Boss `VisualRoot` (`Body`) | `128 × 160` px (`2.00u × 2.50u` canvas) @ `64 PPU`, feet pivot `(0.50, 0.08)` | Visible silhouette `y=12..154px` (`≈ 2.22u` tall; `~2.4–2.5u` w/ horns/cloak; `~2.5–3×` Aren height), scaled by `visualScaleMultiplier` (`1.0`) |
| Boss Colliders | Solid foot `CircleCollider2D(r=0.72, off=(0, 0.28))`; Hurtbox `CapsuleCollider2D(size=(1.65, 2.35), off=(0, 1.05), isTrigger=true)` | `BossGuardianController.SetupPhysicsAndColliders()` |
| Expanded Arena Interior | **`28 × 22` world units** (`X = -13.5..14.5`, `Y = -10.5..11.5`), center `(0.5, 0.5)` | `ArenaScaleX = 28/19`, `ArenaScaleY = 22/13` |
| Key Landmarks | Boss Spawn `(0.5, 2.15)` (clamped if `> 2.45`), Player Spawn `(0.5, -5.85)`, South Dais/Portal `(0.5, -8.35)`, North Shrine `(0.5, 9.55)` | `BuildMap1DEditor.cs` & `BossGuardianController.Start()` |
| Camera Orthographic Size | `targetReferenceHeight = 540`, `assetsPPU = 64`, `zoom = max(1, screenH / 540)`: **1080p normal = `4.21875u`** (`halfH`), **1440p normal = `5.625u`**, Editor fallback = `6.0u` | `CameraFollow2D.cs`; bounds `min(-24, -20)` / `max(25, 20.5)` |
| Camera Zoom Multipliers | Normal: `1.00×` · Intro reveal: `0.92×` (`~3.88u` @ 1080p) · Phase Transition & Death: `0.84×` (`~3.54u` @ 1080p) | `BeginCinematicOverride(...)` |
| Light Pillar Headroom | `height = 28.0u` (Phase Transition, Target-Locked Burst, Death Sequence), `pivot = (0.5, 0.02)`, `topFade` starts at `ny = 0.90` (`+24.6u` above ground) | Exceeds top edge of viewport across 1080p/1440p/Free Aspect at all zooms |

### Palette Hex Codes (Exact From Code & Profile)
| Group | Element | Hex | Linear/RGB Reference |
|---|---|---|---|
| **Map 1D Scene & URP Volume** | Camera Abyss Background | `#13101A` | `rgb(19, 16, 26)` |
| | Global Light 2D (`0.58` intensity) | `#8A84B8` | `rgb(138, 132, 184)` |
| | Post-Process Vignette (`0.36`, smooth `0.50`) | `#10091A` | `rgb(16, 9, 26)` |
| | SplitToning Shadows / Highlights (`balance -16`) | `#5C598A` / `#87828A` | `(0.36, 0.35, 0.54)` / `(0.53, 0.51, 0.54)` |
| | Bloom (`Profile_Map1D_BossArena.asset`) | — | `threshold = 0.96`, `intensity = 0.52`, `scatter = 0.56`, `clamp = 4.5` |
| | ColorAdjustments | — | `postExposure = -0.04`, `contrast = 14`, `saturation = 6` |
| **Boss Phase 1** | Ink Outline | `#140F1F` | `(0.08, 0.06, 0.12)` |
| | Steel Dark / Mid / Highlight | `#38384D` / `#595C75` / `#8F94B3` | Armored sentinel plating |
| | Gold Trim | `#D1AD61` | `(0.82, 0.68, 0.38)` |
| | Core Glow / Core Hot (Eyes & Chest) | `#8FE0FF` / `#EBFAFF` | Cool cyan-ice core |
| | Cloak Dark / Mid / Hi / Trim | `#2E173D` / `#4D245C` / `#75387A` / `#C79E5C` | Royal plum tattered cloak |
| | Shield Iron / Gold / Ward | `#575C7A` / `#DBB361` / `#9EE0FF` | Front Tower Shield |
| | Halberd Shaft / Blade / Edge / Rune | `#523D38` / `#ADB8D6` / `#F2FAFF` / `#99E6FF` | Polearm |
| | Phase 1 Aura Light2D (`r=4.2`, `0.72±0.08`) | `#8F57F5` | `(0.56, 0.34, 0.96)` |
| **Boss Phase 2** | Steel Dark / Mid / Highlight | `#2E2440` / `#47365C` / `#755C94` | Void-corrupted armor |
| | Gold Trim (Corrupted Rose-Gold) | `#D685B8` | `(0.84, 0.52, 0.72)` |
| | Core Glow / Core Hot (Cracks & Eyes) | `#FF3D94` / `#FFD6F0` | Crimson-magenta void energy |
| | Scythe Shaft / Dark / Glow / Hot Edge | `#331F47` / `#52246B` / `#FF57A8` / `#FFE6F5` | Giant Void Scythe |
| | Tendrils Ink / Body / Core Vein | `#140A24` / `#471A61` / `#FF4DA3` | Void tendrils |
| | `Phase2Aura` Behind-Body Sprite (`α 0.22–0.36`) | `#AD248F` | `(0.68, 0.14, 0.56)` |
| | Phase 2 Aura Light2D (`r=4.6`, `0.68±0.10`) | `#D13380` | `(0.82, 0.20, 0.50)` |
| **Return Portal Seal** | Outer / Inner / Core Glyph | `#EB3D7A` / `#C247F5` / `#F2387A` | Compact seal on South Dais |
| | Purified Dissolve Flash | `#BFF5FF` / `#A6F2FF` | On Boss defeat |
| **Boss HP Bar HUD** | Phase 1 Fill / Border / Title | `#BD243D` / `#AD8A52` / `#FAEBC7` | Bottom-center Soulslike bar |
| | Phase 2 Fill / Border / Title | `#DB2470` / `#E0479E` / `#FFBCE6` | Locked through `DeathSequence` |
| | Ghost Bar (Normal / P2 Death) | `#F5C75C` / `#DB3D8F` | Delayed trailing drain |
| | 50% Marker / Trough / Flash | `#FFD66B` / `#140D1A` / `#FF70C7` | Transition diamond & flash |

---

## (b) Boss Multi-Part Hierarchy Table

Root `Boss_Guardian` carries `Rigidbody2D` (`mass = 120`, `gravityScale = 0`, `freezeRotation = true`), `SortingGroup(sortingLayer = "Y_Sorted", sortingOrder = 0)`, `BossGuardianController`.

| Object Name | Parent | `localPosition` | `localScale` | Sorting Layer | Order | Pivot | Default Facing | Runtime Flip / Rotation (P1 vs P2) |
|---|---|---|---|---|---|---|---|---|
| `GroundShadow` | `Boss_Guardian` | `(0, 0.04, 0)` | `(1.18, 1.0, 1)` | `GroundDetail` | `6` | `(0.5, 0.5)` | Omnidirectional | Static beneath feet; fades out during `DeathSequence` |
| `BossAuraLight` | `Boss_Guardian` | `(0, 1.10, 0)` | `(1, 1, 1)` | URP `Light2D` | — | — | Point | P1: `#8F57F5`, `r=4.2`, `0.72±0.08` · P2: `#D13380`, `r=4.6`, `0.68±0.10` |
| `VisualRoot` | `Boss_Guardian` | `(0, bobY, 0)` | `(±sc, sc, 1)` | Group child | — | Origin `(0,0)` | Right (`+X`) | `flipX` via negative X-scale when `_facingDir.x < -0.18f`; `bobY` P1 `0.04±0.03`, P2 `0.10±0.06` |
| `Phase2Aura` | `VisualRoot` | `(0, 1.10, 0)` | `(2.7–3.0, ×1.08, 1)` | `Y_Sorted` | `-1` | `(0.5, 0.5)` | Omnidirectional | Inactive in P1; active in P2 behind `Cloak`/`Body`, pulsing `α 0.22–0.36` (`3.4 rad/s`) |
| `Cloak` | `VisualRoot` | `(0, 0.06, 0)` | `(1, 1, 1)` | `Y_Sorted` | `0` | `(0.5, 0.08)` | Front | Z-sway: P1 `±2.6° @ 2.8 rad/s`, P2 `±5.5° @ 5.2 rad/s` |
| `TendrilRoot` | `VisualRoot` | `(0, 1.15, 0)` | `(1, 1, 1)` | Group child | — | Origin | Front | Inactive in P1; active in P2 |
| `Tendril_0..3` | `TendrilRoot` | `(±0.46, 0.05, 0)` | `(0.72, 0.82, 1)` | `Y_Sorted` | `1` | `(0.5, 0.08)` | Up (`+Y`) | Base Z angles `{54°, 26°, -26°, -54°}`, writhe `±14° @ 4.8 rad/s` (all strictly behind `Body`) |
| `Body` | `VisualRoot` | `(0, 0, 0)` | `(1, 1, 1)` | `Y_Sorted` | `2` | `(0.5, 0.08)` | Front/Right | Swaps `bodyPhase1Sprite` → `bodyPhase2Sprite` at transition climax (`1.15s`) |
| `WeaponPivot` | `VisualRoot` | `(0.78, 1.12, 0)` | `(1, 1, 1)` | Pivot | — | Grip | Right side | Idle Z: P1 `-12°±4°`, P2 `-22°±6°`; animated across swing/windup/thrust angles & `scaleMult 1.0–1.3` |
| `Weapon` | `WeaponPivot` | `(0, 0, 0)` | `(1, 1, 1)` | `Y_Sorted` | `3` | Halberd `(0.5, 0.22)` / Scythe `(0.38, 0.22)` | Blade `+Y` (`+X` curve on scythe) | Swaps `halberdSprite` → `scytheSprite` at transition climax |
| `ShieldPivot` | `VisualRoot` | `(-0.74, 1.00, 0)` | `(1, 1, 1)` | Pivot | — | Center | Left side | Active in P1 only (shatters & disabled at `1.15s`); lowers to `(-1.05, 0.72)`/`+24°` during Laser Thrust recovery |
| `Shield` | `ShieldPivot` | `(0, 0, 0)` | `(1, 1, 1)` | `Y_Sorted` | `4` | `(0.5, 0.5)` | Front | Shakes `±0.08u` when blocking front hits (`70%` DR, `124°` arc) |

---

## (c) All Sprite Slots in `BossGuardianConfig.cs`

**Pre-Asset Audit Result:** Every single slot in `BossGuardianConfig.cs` currently has value **`null`** in `Assets/Resources/BossGuardianConfig.asset`, cleanly falls back to its procedural texture at runtime, and overrides automatically without code edits once assigned.

| Section | C# Field Name | Type | Current Value | Procedural Fallback (px) | Recommended Real PNG (px @ PPU=64) | Aspect | Pivot & Facing | `sr.color` Modulation | Material / Blend / Bloom | Suggested Filename (`Docs/boss/`) |
|---|---|---|---|---|---|---|---|---|---|---|
| Multi-Part Character | `bodyPhase1Sprite` | `Sprite` | `null` (procedural) | `128×160` (`64 PPU`) | `128×160` (full-detail) | `4:5` | `(0.50, 0.08)` Bottom-Center · Front/Right | **Full-color art**; white default, tinted only on hit-flash & death fade | `Sprites-Default` (URP Lit optional) / Alpha / No Bloom | `boss_body_p1.png` |
| Multi-Part Character | `bodyPhase2Sprite` | `Sprite` | `null` (procedural) | `128×160` (`64 PPU`) | `128×160` | `4:5` | `(0.50, 0.08)` Bottom-Center · Front/Right | **Full-color art**; hit-flash & death fade only | `Sprites-Default` / Alpha / No Bloom | `boss_body_p2.png` |
| Multi-Part Character | `cloakSprite` | `Sprite` | `null` (procedural) | `128×152` (`64 PPU`) | `128×152` | `16:19` | `(0.50, 0.08)` Bottom-Center · Behind body | **Full-color art**; hit-flash & death fade only | `Sprites-Default` / Alpha / No Bloom | `boss_cloak.png` |
| Multi-Part Character | `towerShieldSprite` | `Sprite` | `null` (procedural) | `64×96` (`64 PPU`) | `64×96` | `2:3` | `(0.50, 0.50)` Center · Front-facing | **Full-color art**; hit-flash (cyan-white on block) | `Sprites-Default` / Alpha / No Bloom | `boss_tower_shield.png` |
| Multi-Part Character | `halberdSprite` | `Sprite` | `null` (procedural) | `48×144` (`64 PPU`) | `48×144` | `1:3` | `(0.50, 0.22)` Grip · **Blade pointing `+Y`** | **Full-color art**; hit-flash & death fade only | `Sprites-Default` / Alpha / No Bloom | `boss_halberd_p1.png` |
| Multi-Part Character | `scytheSprite` | `Sprite` | `null` (procedural) | `80×152` (`64 PPU`) | `80×152` | `10:19` | `(0.38, 0.22)` Grip · **Blade `+Y` curving `+X`** | **Full-color art**; hit-flash & death fade only | `Sprites-Default` / Alpha / No Bloom | `boss_scythe_p2.png` |
| Multi-Part Character | `tendrilOverlaySprite` | `Sprite` | `null` (procedural) | `64×128` (`64 PPU`) | `64×128` | `1:2` | `(0.50, 0.08)` Base · **Pointing `+Y`** | **Full-color art** (not in `_flashRenderers`) | `Sprites-Default` / Alpha / No Bloom | `boss_back_tendril_p2.png` |
| Telegraph & VFX | `vfxRuneRingSprite` | `Sprite` | `null` (procedural) | `128×128` (`128 PPU` = `1u` dia) | `128×128` (set `PPU = 128`) or `256×256` (`PPU = 256`) | `1:1` | `(0.50, 0.50)` Center · Flat circular (Z-rot) | **White/grayscale mask** — heavily tinted by code (crimson, magenta, violet, cyan) | `Sprites/Default` Unlit / Alpha / Selective Bloom | `vfx_boss_rune_ring.png` |
| Telegraph & VFX | `vfxLaserArrowSprite` | `Sprite` | `null` (procedural) | Beam `64×32` + Tip `48×32` (`Bilinear`) | `256×48` (`PPU = 256`) single arrow OR keep `null` for crisp 2-part beam+tip | `16:3` | `(0.00, 0.50)` Left-Center · **Pointing `+X`** | **White/light mask** — tinted crimson/rose (`RGB` clamped ≤ `0.90/0.78/0.86`) | `Sprites/Default` Unlit / Alpha / Clamped below Bloom blowout | `vfx_boss_laser_arrow.png` |
| Telegraph & VFX | `vfxCrescentArcSprite` | `Sprite` | `null` (procedural) | `128×128` (`64 PPU` = `1u` radius) | `128×128` (`PPU = 64`) | `1:1` | `(0.50, 0.50)` Center · **Crescent apex `+X`** | **Light/grayscale mask** — lerped `_core → _primary` | `Sprites/Default` Unlit / Alpha / Light Bloom | `vfx_boss_crescent_arc.png` |
| Telegraph & VFX | `vfxVoidTendrilSprite` | `Sprite` | `null` (procedural) | `96×160` (`160 PPU` = `1u` len, 2 variants) | `96×160` (`PPU = 160`) | `3:5` | `(0.50, 0.03)` Base · **Tip pointing `+Y`** | **Full-color art** (multiplied gently by `(0.96, 0.88, 0.98, α)`) | `Sprites/Default` Unlit / Alpha / No heavy Bloom | `vfx_boss_void_tendril.png` |
| Telegraph & VFX | `vfxCorruptedDecalSprite` | `Sprite` | `null` (procedural) | `96×96` (`96 PPU`, 3 noise variants) | `128×128` (`PPU = 128`) | `1:1` | `(0.50, 0.50)` Center · Random Z-rot | **Full-color art** (only alpha modulated `0..0.86`) | `Sprites/Default` Unlit / Alpha / No Bloom | `vfx_boss_corrupted_decal.png` |
| Telegraph & VFX | `vfxLightPillarSprite` | `Sprite` | `null` (procedural) | `96×256` (`96 PPU`, `Bilinear`, curved base) | `128×384` (`PPU = 128`, soft feathered edges, rounded base) | `1:3` | `(0.50, 0.02)` Bottom-Center · **Vertical `+Y`** | **White/soft gradient mask** — tinted by code (`RGB` clamped ≤ `0.86/0.76/0.86` outer, `0.92/0.84/0.92` core) | `Sprites/Default` Unlit / Alpha / Clamped below Bloom clip | `vfx_boss_light_pillar.png` |

> **Override Path Audit Notes (Important!):**
> - **Clean single-sprite override verified:** `bodyPhase1Sprite`, `bodyPhase2Sprite`, `cloakSprite`, `towerShieldSprite`, `halberdSprite`, `scytheSprite`, `tendrilOverlaySprite`, `vfxRuneRingSprite`, `vfxCrescentArcSprite`, `vfxVoidTendrilSprite`, `vfxCorruptedDecalSprite`, `vfxLightPillarSprite` (now ALSO honored inside `BossTargetRuneBurstRunner.Detonate` — fixed `cfg: null` bug in this pass!).
> - **`vfxLaserArrowSprite` note:** When assigned, `BossLaserArrowTelegraph` automatically switches to single-sprite mode (`_usingCustomSingleSprite = true`) and scales X/Y to `_length` and `targetW`. For crisp unstretched arrowheads across different lengths (`5.2u` vs `7.8u`), either author the arrowhead compact near the right edge or leave `null` to use the procedural 2-part `LaserLine` + uniform-scale `LaserTip`.
> - **`vfxVoidTendrilSprite` & `vfxCorruptedDecalSprite` note:** Single `Sprite` slots (not `Sprite[]`), so assigning 1 PNG replaces all procedural variants (decals still get random Z-rotation & slight X/Y scale variance).
> - **Procedural-only elements with NO `BossGuardianConfig` slot yet:**
>   1. `GroundShadow` (`BossGuardianVisualFactory.BuildGroundShadowSprite`, `96×48`)
>   2. `Phase2Aura` / `PillarBaseGlow` (`BossTelegraphVfx.BuildSoftAuraSprite`, `96×96`)
>   3. `RuneInnerFillSprite` (`96×96`, radial fill inside rune telegraphs)
>   4. `VoidSpearSprite` (`64×24`, launched 3-Spear Fan projectile)
>   5. `ShieldShardSprite` (`20×20`, shield-shatter burst pieces)
>   6. `ShockwaveDoubleSprite` (`128×128`, expanding ring on slams/death)
>   7. `SparkPixelSprite` (`8×8`, spark/impact burst dots)
>   8. `CurvedFanSectorSprite` (`128×128`, cached per `15°` arc wedge for Halberd/Scythe/Tendril telegraphs)
>   9. `BossArenaPortalGate` seal visuals (currently reuses `vfxRuneRingSprite`)
>   10. Optional Boss Portrait / Icon for UI (not currently used by `BossHealthBarHud`)
>   11. Map 1D Arena props/environment (`Assets/Sprites/Environment/Chapter1/Map1D_Upgraded/` — separate from Boss config)

---

## (d) All AudioClip Slots in `BossGuardianConfig.cs`

All 7 slots currently hold **`null`** in `Assets/Resources/BossGuardianConfig.asset` and fall back cleanly to `Chapter1AudioLibrary` via `GameAudioManager.PlayClipOneShot(...)` / `CrossfadeBgmTo(...)`.

| Section | C# Field Name | Type | Current Value | Gameplay Trigger Timing (Exact Code) | Rec. Duration / Loop | Volume & Pitch Randomization | Fallback (`Chapter1AudioLibrary`) | Suggested Filename (`Docs/boss/`) |
|---|---|---|---|---|---|---|---|---|
| Boss AudioClip Overrides | `sfxStep` | `AudioClip` | `null` (fallback) | Chase footstep timer: every `0.48s` (P1) / `0.36s` (P2) | `0.25–0.45s` · One-shot | `vol 0.45` · pitch `0.94–1.04` (fallback `0.68–0.78`) | `sfxStepStoneWalk[0]` | `sfx_boss_step.wav` |
| Boss AudioClip Overrides | `sfxHeavySlash` | `AudioClip` | `null` (fallback) | Active swing of Halberd Sweep, Laser Thrust launch, Spear Volley fire, Scythe Combo Hit 1 & Hit 2 | `0.35–0.70s` · One-shot | `vol 0.90–1.00` · pitch `0.94–1.04` | `sfxSlash3Heavy` / `sfxHitHeavy` | `sfx_boss_heavy_slash.wav` |
| Boss AudioClip Overrides | `sfxShieldBlock` | `AudioClip` | `null` (fallback) | Hit blocked by P1 front Tower Shield (`124°` arc, `70%` DR) | `0.25–0.45s` · One-shot | `vol 0.96` · pitch `0.94–1.04` | `sfxSkillGuardBlock` / `sfxHitHeavy` | `sfx_boss_shield_block.wav` |
| Boss AudioClip Overrides | `sfxPhaseTransform` | `AudioClip` | `null` (fallback) | Start of `PhaseTransition` (`50%` HP) and start of `DeathSequence` (`0` HP) | `1.1–2.0s` · One-shot | `vol 0.90–1.00` · pitch `0.94–1.04` | `sfxSkillLeapSlam` / `sfxHitHeavy` | `sfx_boss_phase_transform.wav` |
| Boss AudioClip Overrides | `sfxRuneSlam` | `AudioClip` | `null` (fallback) | Intro shockwave, Rune Circle Slam impact, Tendril Fan impact, Target-Locked Rune cast (`vol 0.72`) & detonation (`vol 0.96`), Phase Transition shield-shatter climax (`vol 1.00`) | `0.50–1.10s` · One-shot | `vol 0.72–1.00` · pitch `0.94–1.04` | `sfxSkillLeapSlam` / `sfxHitHeavy` | `sfx_boss_rune_slam.wav` |
| Boss AudioClip Overrides | `sfxDeath` | `AudioClip` | `null` (fallback) | `DeathSequence` climax (`1.35s` after 0 HP) with light pillar & shockwave | `1.4–2.4s` · One-shot | `vol 1.00` · pitch `0.94–1.04` | `sfxEnemyDeathDissolve` / `sfxHitHeavy` | `sfx_boss_death.wav` |
| Boss AudioClip Overrides | `bgmPhase2` | `AudioClip` | `null` (no swap) | Phase Transition climax (`1.15s`), `CrossfadeBgmTo(bgmPhase2, 1.4f)` | `60–120s` · Seamless **Loop** | Managed by `GameAudioManager` BGM slider | Keeps `bgmMap1DBossArena` playing | `bgm_boss_phase2.ogg` |

---

## (e) Asset Import & Auto-Wire Notes

- **DO NOT run `PixelArtSetupTool` (`1. Setup 64px & Slice JSON`).**
- **Character part PNGs** (`boss_*.png`):
  - `Texture Type`: `Sprite (2D and UI)` · `Sprite Mode`: `Single`
  - `Pixels Per Unit`: **`64`**
  - `Filter Mode`: **`Point (no filter)`**
  - `Compression`: **`None` (Uncompressed)**
  - `Generate Mip Maps`: **`false`** · `Wrap Mode`: `Clamp` · `NPOT Scale`: `None`
  - `Mesh Type`: **`Full Rect`**
  - `Pivot`: match Section (c) table exactly (`Custom` pivot for `halberd`, `scythe`, `body`, `cloak`, `tendril`).
- **Soft/Gradient VFX PNGs** (`vfx_boss_light_pillar.png`, `vfx_boss_laser_arrow.png`):
  - Use `Filter Mode: Bilinear` (recommended so gradients stay smooth at large vertical scales without stair-stepping under HDR Bloom), `Compression: None`, `Clamp`, `Full Rect`, and `PPU` matching the table above (`128` for `128×384` pillar, `256` for `256×48` laser arrow).
- **Crisp Pixel VFX PNGs** (`vfx_boss_rune_ring.png`, `vfx_boss_crescent_arc.png`, `vfx_boss_void_tendril.png`, `vfx_boss_corrupted_decal.png`):
  - `Filter Mode: Point`, `Compression: None`, `Clamp`, `Full Rect`, `PPU` matching Section (c) so unit world sizes align 1:1 with hitbox radii.
- **Audio** (`.wav` for SFX, `.ogg` / `.wav` for looping `bgmPhase2`):
  - SFX: `Decompress On Load`, mono preferred (`44.1 kHz`).
  - BGM: `Streaming` / `Compressed In Memory` (Vorbis), loop-trimmed cleanly.
- **Auto-Wire:** Assign imported assets directly into `Assets/Resources/BossGuardianConfig.asset` — zero code or scene rebuilds required!

---

## (f) Final Fix & Verification Log

### Targeted Fixes Applied This Pass
1. **Laser Thrust Straight Aim Telegraph (Eliminated Frame-0 Flash & Length Distortion)**
   - `Assets/Scripts/NPC/Boss/BossTelegraphVfx.cs`:
     - Split single-sprite `BuildLaserArrowSprite(192, 32)` into 2-part **`BuildLaserBeamBodySprite(64, 32)`** (`L591`, `FilterMode.Bilinear`, pivot `(0, 0.5)`) + **`BuildLaserArrowTipSprite(48, 32)`** (`L633`, `FilterMode.Bilinear`, pivot `(0.08, 0.5)`).
     - Upgraded **`BossLaserArrowTelegraph`** (`L1188`): `LaserLine` scales X cleanly to `shaftLen` without stretching `LaserTip` (uniform `1:1` scale `0.42–0.68u`), initializes frame 0 at `alpha = 0` with `0.08s` SmoothStep fade-in, and clamps RGB to `(<= 0.90, <= 0.78, <= 0.86)` so HDR Bloom (`threshold 0.96`) never inflates the beam into an oval blob.
     - Verified custom override `vfxLaserArrowSprite` still works cleanly via `_usingCustomSingleSprite` branch.
   - `Assets/Scripts/NPC/Boss/BossGuardianController.cs`:
     - `StartAttack → AttackType.LaserThrust` (`L803–L810`): matches 3-Spear Fan Volley's exact straight beam helper at `width = 0.56f`, `beamColor = (0.88, 0.22, 0.46, 0.86)` (gameplay thrust hitbox width `_config.laserThrustWidth = 1.18f` unchanged).
2. **Feathered Light Pillars (Phase Transition, Target-Locked Rune Burst & Death Sequence)**
   - `Assets/Scripts/NPC/Boss/BossTelegraphVfx.cs`:
     - Rebuilt **`BuildLightPillarSprite(96, 256)`** (`L879`) with **`FilterMode.Bilinear`**, symmetric cosine shimmer (removing asymmetric `x % 4` left-edge step), `Pow(1 - nx/0.92, 2.8) * Exp(-5.8 * nx^2)` reaching exact `0` before texture border, curved parabolic bottom fade (`botStart = nx^2 * 0.036`), `topFade` only in top `10%`, `pivot = (0.5, 0.02)`, and base RGB clamped to `(0.84..0.94, 0.46..0.86, 0.80..0.92)`.
     - Switched **`BuildSoftAuraSprite(96)`** (`L926`) to `FilterMode.Bilinear`.
     - Upgraded **`BossLightPillarRunner`** (`L1800`): clamped `dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f)` so spawn hitches never skip the `0.12s` SmoothStep alpha fade-in; added slender `PillarCore` (`0.36×` width, `Props_High` order `15`); moved `PillarBaseGlow` to `Props_High` order `16` (in front of ground seam); clamped wide-beam RGB to `(<= 0.86, <= 0.76, <= 0.86, <= 0.78)` and core RGB to `(<= 0.92, <= 0.84, <= 0.92, <= 0.74)` below Bloom clipping (`0.96`).
     - Passed `BossGuardianConfig cfg` into **`BossTargetRuneBurstRunner`** (`L1635`) so `Detonate()` (`L1611`) respects `vfxLightPillarSprite` override and uses `height = 28.0f`, `duration = 0.78f`, clamped `primaryColor = (0.84, 0.34, 0.68, 0.74)`.
     - Clamped `Time.unscaledDeltaTime` to `0.033f` in **`BossShockwaveRingRunner.Update()`** (`L1894`).
   - `Assets/Scripts/NPC/Boss/BossGuardianController.cs`:
     - Updated Phase Transition pillar (`L1346`) to `height = 28.0f`, `duration = 1.50f`, `primaryColor = (0.84, 0.34, 0.68, 0.76)`, `coreColor = (0.90, 0.74, 0.86, 0.82)`.
     - Updated Death Sequence pillar (`L1453`) to `height = 28.0f`, `duration = 1.80f`, `primaryColor = (0.84, 0.64, 0.88, 0.78)`, `coreColor = (0.92, 0.86, 0.94, 0.84)`.
3. **Strict Unity-Safe `??=` Cleanup**
   - `Assets/Scripts/NPC/Boss/BossGuardianVisualFactory.cs` (`L40–L92`) & `Assets/Scripts/NPC/Boss/BossTelegraphVfx.cs` (`L58–L165`): replaced static `Sprite` cache `??=` expressions with explicit `if (_field == null)` checks so ZERO `??`/`??=` remain on any `UnityEngine.Object` across `Assets/Scripts/NPC/Boss/`.

### Regression & Compliance Checks
- **`??` / `??=` grep across `Assets/Scripts/NPC/Boss/*.cs` + `BossHealthBarHud.cs`:** ONLY `BossGuardianController.cs:1655: _mpb ??= new MaterialPropertyBlock();` (plain C# class, non-`UnityEngine.Object`). **PASS.**
- **Obsolete / forbidden APIs (`FindObjectOfType`, `FindObjectsOfType`, `.velocity`, `TMPro`, `TextMeshPro`, `Input.GetKey`):** 0 code matches (only doc comment mention of "zero TextMeshPro"). **PASS.**
- **Forbidden scripts (`.py`/`.js`/`.sh`) inside `Assets/`:** 0 files. **PASS.**
- **Brace balance:** `BossArenaPortalGate.cs` (`28/28`), `BossGuardianConfig.cs` (`5/5`), `BossGuardianController.cs` (`216/216`), `BossGuardianVisualFactory.cs` (`50/50`), `BossTelegraphVfx.cs` (`203/203`), `BossHealthBarHud.cs` (`51/51`) — all `diff = 0`. **PASS.**
- **Unchanged working systems verified intact:**
  - `BossHealthBarHud.cs`: `IsPhase2 || _wasPhase2` locks Phase 2 title & palette through `DeathSequence`; `ForceHideImmediate()` resets on `sceneLoaded` and player death.
  - `BossArenaPortalGate.cs`: compact `VoidSeal_OuterRing`/`InnerRing`/`CoreGlyph` on `GroundDetail` with no tall vertical beam.
  - `ParticleSystem.velocityOverLifetime` axes: all 9 axes strictly on `TwoConstants`.
  - `Time.timeScale = 1f` safely restored on disable/destroy/ESC pause.
  - `PixelArtSetupTool`, unrelated scenes, `.mat` files, and `BuildMap1DEditor.cs` untouched in this pass.
- **Play Readiness:** Press **Play** directly after Unity finishes recompiling (no need to re-run `ThungLungVanMoc -> 5. Build Map 1D (Boss Arena)`).
