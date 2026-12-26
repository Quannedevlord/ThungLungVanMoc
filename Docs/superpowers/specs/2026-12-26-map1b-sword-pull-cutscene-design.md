# Map 1B Ancient Sword Pull Cutscene (2D Pixel Art)

**Date:** 2026-12-26  
**Status:** Approved by user  
**Scope:** Pure 2D Pixel Art ~7.5s automated cinematic cutscene when Aren draws the Ancient Sword at the Stone Altar on `Map1B_SwordGlade`, with Hold-to-Skip (`Space` / `ESC`) and airtight gameplay/quest/save logic.

---

## 1. Story & Gameplay Intent
- Grounded in *Thung Lũng Vân Mộc* Chapter 1 lore: Aren has **zero mana** in a magic-worshipping valley. Every mage in Mộc Khê was repelled when touching the ancestral sword; Aren's mana-less vessel is the only body that resonates cleanly with the blade of the Three Sacred Seals.
- Plays **strictly once** when `!PlayerProgressState.Instance.HasSword` and the player interacts (`[E]`) with `SwordAltarInteractable` on `Map1B_SwordGlade`. Never replays after loading a save where `HasSword == true`.
- Fixes the combat interruption risk: during the cutscene, Aren is **invulnerable**, player input/ESC/save menus are locked, all HUDs hide cleanly, enemies on Map 1B are **frozen/paused** during the ceremony, and any enemy standing near the dais is cleanly pushed outside the sacred ring by the Act 3 resonance shockwave so Aren is never cheap-shotted when control returns.

## 2. Four-Act Pure 2D Pixel Timeline (~7.5s, Auto-Paced + Hold-to-Skip)
- **Act 1 — Approach the Ancient Dais (`0.0s – 1.8s`)**
  - Smooth top/bottom **letterbox bars** (`104px` @ 1080p) + soft radial cinematic **vignette** fade in; all gameplay HUDs (`PlayerStatusHud`, `QuestTrackerHud`, `TimeOfDayHud`, prompts) hide cleanly.
  - Global 2D light gently dims (~`0.58×` ambient) while the cyan-gold Altar PointLight2D glows prominently.
  - Aren walks smoothly to the front-center dais mark `(altarX, altarY - 0.86)` facing UP toward the Ancient Sword; `CameraFollow2D` smoothly pans to the altar midpoint `(altarX, altarY + 0.35)` and zooms in gently (`~0.80×` ortho size).
  - Subtle bottom subtitle over the lower letterbox bar: *"Thanh Kiếm Cổ gia truyền... chưa một pháp sư nào ở Mộc Khê từng lay chuyển nổi."*
- **Act 2 — Tension & Unsealing (`1.8s – 3.9s`)**
  - Aren steps closer & grips the hilt (subtle pulling vibration on Aren's sprite + rising stone-unseal camera tremor + `GameAudioManager.PlayAltarSwordPull()` synced cleanly to the unseal climax!).
  - Rotating pixel rune magic circle expands across the octagonal stone dais; swirling cyan/gold motes spiral inward from around the glade into the sword; altar light surges upward.
  - Subtitle beat: *"Không bị đẩy lùi... Nó đang cộng hưởng với cơ thể không có ma lực này?!"*
- **Act 3 — Awakening Climax & Heroic Slash (`3.9s – 5.8s`)**
  - Brief crisp **hitstop** + white-gold screen flash (`0.22s` peak fade) + towering **2D Pixel Holy Light Pillar**, blazing 8-point starburst, dual concentric cyan/gold rune shockwaves, and 24 radiant starlight shards!
  - Pedestal swaps to empty sprite; Ancient Sword levitates gracefully in an arc trailing stardust down into Aren's hand.
  - Shockwave safely repels any Map 1B enemies within `5.5` units of the dais outward (keeping them unharmed or stunned outside the stone ring).
  - Sword unlocks visually on Aren (`AcquireAncientSword` + `SyncSwordVisual`), Aren turns forward-right and executes a crisp **heroic test slash** (`ArenChibiVisuals` swing + combat sword draw glint + sharp slash SFX!).
  - Centered medieval gold-trimmed **Awakening Title Banner** fades in gracefully:
    - **`KIẾM CỔ THỨC TỈNH`**
    - *Thanh Kiếm Của Ba Thánh Ấn*
- **Act 4 — Resolution & Return to Gameplay (`5.8s – 7.5s`)**
  - Holy pillar dissolves into rising golden pollen/embers; ambient light smoothly restores to the scene's live time-of-day brightness; altar light settles to peaceful post-pull dim glow (`0.18`).
  - Banner fades out; `CameraFollow2D` smoothly pans & zooms back to exact 64 PPU pixel-perfect follow on Aren; letterbox bars slide out; gameplay HUDs return; enemies unfreeze; Quest 1 step *"Rút Thanh Kiếm Cổ"* updates seamlessly & completion toast appears.
- **Hold-to-Skip (`Space` or `ESC` held `0.55s`)**:
  - Subtle bottom-right hint + gold progress fill (`[Giữ Space / ESC] Bỏ qua`).
  - Completing the hold smoothly fades out letterbox/vignette, immediately grants the Ancient Sword, updates pedestal & altar light, pushes nearby enemies back cleanly, snaps camera back to pixel-perfect follow, and returns full control with zero broken state!

## 3. Clean Architecture & Integration
- **`SwordPullCutsceneController.cs`** (`Assets/Scripts/Environment/`):
  - Self-contained runtime director spawned on demand by `SwordAltarInteractable.Interact(player)`.
  - Exposes `public static bool IsPlaying { get; }` and `public static bool RecentlyFinished { get; }` so every HUD, player controller, enemy controller, and ESC/Save menu cleanly respects cutscene state with one-line guards.
  - Builds its own crisp uGUI `Canvas` (`sortingOrder = 108`, `1920×1080` scaler) for letterbox bars, soft radial vignette, screen flash, subtitle text, medieval Awakening Banner, and Hold-to-Skip bar (destroyed cleanly on completion).
- **`CameraFollow2D.cs`**:
  - Add clean public cinematic override API (`BeginCinematicOverride(Vector3 focusWorldPos, float zoomMultiplier)`, `UpdateCinematicOverride(Vector3 focusWorldPos, float zoomMultiplier)`, `EndCinematicOverride()`) that smoothly interpolates position & ortho size while active, and returns to exact 64 PPU integer pixel-perfect lock when ended!
- **`ArenPlayerController.cs`**:
  - Add clean helper methods for cutscene choreography: `BeginCutsceneControl()`, `MoveCutsceneStep(Vector3 targetPos, float speed, Vector2 faceDir)`, `PlayCutsceneShowcaseSlash()`, `EndCutsceneControl()`, plus invulnerability & input suppression while `SwordPullCutsceneController.IsPlaying`.
- **`RpgEnemyController.cs`**:
  - Freeze AI/movement/attacks while `SwordPullCutsceneController.IsPlaying`, and expose `PushAwayFromCutsceneShockwave(Vector3 origin, float minSafeDistance)` so enemies near the altar are pushed clear!
- **HUD & Overlay Guards**:
  - Hide `PlayerStatusHud`, `QuestTrackerHud`, `TimeOfDayHud` while `SwordPullCutsceneController.IsPlaying`; block `EscMenuHud`, `SaveSlotMenuHud`, `DialogueBoxHud` toggles during cutscene.
