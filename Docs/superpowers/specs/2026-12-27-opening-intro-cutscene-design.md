# Opening World & Backstory Intro Cutscene (New Game)

**Date:** 2026-12-27  
**Status:** Approved by user  
**Scope:** Two-part opening cutscene played once when starting a **New Game** ("Chơi mới" → `Map1A_MocKhe`), combining a player-paced 3-slide Pixel Art Storybook Prologue with a seamless in-engine 2D Map 1A Village arrival sequence and Hold-to-Skip (`ESC`).

---

## 1. Story & Gameplay Intent
- Introduces the exact worldbuilding and character backstory from *Thung Lũng Vân Mộc* before the player takes control:
  1. **Thế giới Thung Lũng Vân Mộc & Cội Tâm Mạch** (era of magic powered by Three Sacred Seals: Root, Water, Wind).
  2. **Thảm họa Sương Rỗng & Đại Phong Ấn của Edran** (sealing the World Tree saved the valley once, yet drained natural magic and is now cracking).
  3. **Aren & Mira** (Aren's mana-less birth and years of pure sword training; genius mage sister Mira missing for a month investigating the Great Seal).
  4. **In-Engine Arrival on Map 1A**: Camera sweeps from Central Plaza down to the South Village Gate as unarmed Aren walks home through the wooden gate into Làng Mộc Khê under the **`CHƯƠNG 1 — NGÔI LÀNG BỊ LÃNG QUÊN`** banner.
- **Trigger & Replay Rules**:
  - Plays strictly on **New Game** (`GameSaveSystem.PrepareNewGameState()` sets `IntroCutsceneController.PendingForNewGame = true`).
  - **Never** plays when clicking **Tiếp tục** / loading any save slot (`PrepareLoadSlotState()` clears `PendingForNewGame = false`), nor when revisiting `Map1A_MocKhe` from Map 1B/1C.
  - Zero 1-frame gameplay flash on scene load (full black curtain active from frame 0 of `Map1A_MocKhe`).

## 2. Two-Part Structure
### Part 1 — 3-Slide Pixel Art Storybook (Player-Paced `[Space / E / Enter / Click]`)
- Assets in `Assets/Resources/IntroCutscene/`:
  - `intro_slide1_world_tree.png`
  - `intro_slide2_great_seal.png`
  - `intro_slide3_aren_mira.png`
- Rendered inside a crisp 16:9 letterboxed cinema frame (`1920×1080` CanvasScaler, `sortingOrder = 109`) with slow Ken Burns zoom (`1.00× → 1.07×`), drifting pixel light motes, smooth `0.55s` crossfades, medieval gold-trimmed narration bar at bottom (`24px` Roboto, fast typewriter + instant-reveal on first press + advance on second press), and top-right **`[Giữ ESC] Bỏ qua`** (`0.55s` hold).

### Part 2 — Seamless In-Engine 2D Map 1A Arrival (~9.2s)
- Places Aren at South Village Gate entry `(0.0, -25.2)` facing UP (unarmed).
- `0.0s – 2.8s`: Black curtain fades out over live sunlit `Map1A_MocKhe` as 2D `CameraFollow2D` glides smoothly from Central Plaza `(0, -2.0)` southward down the road to the South Village Gate `(0, -21.0)`.
- `2.6s – 5.2s`: Aren walks cleanly through the Wooden Village Gate `(0, -25.2) → (0, -21.2)` with walk frames & footsteps while medieval banner **`CHƯƠNG 1 — NGÔI LÀNG BỊ LÃNG QUÊN`** (*◆ Làng Mộc Khê ◆*) unfolds above.
- `4.6s – 8.2s` (`3.6s` spacious reading window): Bottom letterbox subtitle (`25px` bold Roboto):
  `Aren: "Cuối cùng cũng về tới Mộc Khê... Làng có gì đó rất lạ, lại còn màn sương đen phía Bắc. Phải lên Quảng Trường gặp Trưởng làng Elen hỏi tin chị Mira ngay!"`
- `8.2s – 9.2s`: Letterbox opens, camera smoothly returns to 64 PPU pixel-perfect lock on Aren, HUDs (`PlayerStatusHud`, `QuestTrackerHud`, `TimeOfDayHud`) appear, and player takes full control right inside the South Village Gate.

## 3. Verification Plan
- Verify all 3 generated pixel art slides visually (crisp fantasy pixel art, zero garbled text, 16:9).
- Play Mode verification from `MainMenu → Chơi mới → Map1A_MocKhe`:
  - Capture Slides 1, 2, 3, Part 2 Map 1A Arrival + Chapter 1 Banner + Aren Subtitle, and Post-Cutscene gameplay state.
  - Verify `[Space]` reveal & advance, Hold-to-Skip (`ForceSkipImmediate`), HUD hiding/restoration, non-replay on Save Load (`Tiếp tục`), and `0` console errors.
