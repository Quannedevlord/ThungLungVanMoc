# Multi-Slot Campfire Save & Load System (4 Save Slots)

**Date:** 2026-12-26  
**Status:** Approved by user  
**Scope:** Multi-slot JSON save storage + Campfire Rest Menu + Unified 4-Slot Save/Load Overlay integrated with Campfires, Main Menu, and ESC System menu.

---

## 1. Intent & Goals
- Replace the single-file auto-save (`save_slot0.json`) with a **4-slot manual save/load system** (`Ô 1` – `Ô 4`) so players can freely pick any slot to **Save** (empty or overwrite with confirmation), **Load**, or **Delete**.
- Preserve the authentic RPG rule: **Saving is performed at Campfire Checkpoints**, while **Loading (and Deleting)** is available from **Campfires**, **Main Menu ("Tiếp tục")**, and **ESC → Hệ Thống**.
- **New Game ("Chơi mới")** starts a clean in-memory run **without wiping** any existing save slots; players pick which slot to save into once they rest at a campfire.
- Automatically migrate/recognize legacy `save_slot0.json` into **Slot 1** (`save_slot_1.json`) if Slot 1 does not yet exist so existing progress is never lost.

## 2. Approaches Considered
1. **Unified Reusable Overlay (`SaveSlotMenuHud`) + Campfire Choice Hub (Chosen):**
   - A single persistent, medieval wood/gold framed Canvas (`SaveSlotMenuHud`) renders both the **Campfire Menu** (`Lưu Tiến Trình` / `Tải Tiến Trình` / `Bản Đồ & Dịch Chuyển` / `Đóng`) and the **4-Slot Save/Load Picker** (`Save`, `Load`, `MainMenuLoad` modes) with overwrite/load/delete confirmation modal.
   - Reused seamlessly from Campfires (`CheckpointManager`), Main Menu (`MainMenuController`), and `EscMenuHud` (Hệ Thống tab) — zero duplicated UI logic and guaranteed visual consistency across scenes.
2. **Separate UIs inside `MainMenu.unity` and `EscMenuHud.cs` (Rejected):**
   - Would duplicate slot-card rendering, confirmation dialogs, and formatting across two completely different scene/HUD hierarchies and risk drift.

## 3. Data & Persistence Design
- `SaveSystem` supports `SlotCount = 4` (1-indexed: slots `1..4` stored as `save_slot_1.json` … `save_slot_4.json` under `Application.persistentDataPath`).
- Legacy migration: on startup/scan, if `save_slot0.json` exists and `save_slot_1.json` does not, copy/migrate it into `save_slot_1.json` (and clean up legacy file cleanly after verifying write).
- Extend `GameSaveData` (version 3, backward compatible with v1/v2) with rich slot-card metadata:
  - `slotIndex` (1..4)
  - `sceneName` (e.g. `Map1A_MocKhe`)
  - `locationDisplayName` (e.g. `Làng Mộc Khê`, `Kiếm Tràng`, `Cổng Đền`)
  - `activeQuestTitle` (primary active quest title or Chapter 1 status)
  - `timeHours` (in-game clock hour for `Sáng / Trưa / Chiều / Tối` + `HH:MM`)
  - `defeatedMonsters`
- Track `ActiveSlotIndex` (last saved or loaded slot, default `1` when none) + `GetMostRecentSlotIndex()` so UI highlights the latest slot automatically.
- Remove silent `PlayerPrefs` quick-save overwrites on scene transition/sword pickup from replacing manual campfire slots; `GameSaveSystem` delegates `HasSaveData()`, `PrepareNewGameState()`, and `LoadSlotIntoGame(int slotIndex, out string targetScene)` directly to multi-slot `SaveSystem`.
- Fix `PlayerProgressState.Awake()` so entering Play Mode directly inside a gameplay scene in the Editor does NOT silently overwrite a clean New Game or blindly load slot 0 — instead only auto-load if launched outside MainMenu *and* not explicitly marked as a fresh new-game session.

## 4. UX & Visual Architecture
- **Campfire `[E]` Flow (`CheckpointManager.RestAtCheckpoint`)**:
  1. Unlocks campfire, restores full HP/Stamina, respawns regular enemies in scene, plays campfire sound.
  2. Opens `SaveSlotMenuHud.OpenCampfireMenu(cp)` (locks movement/combat cleanly & pauses world gracefully while open):
     - Header: Campfire icon/title + location name (e.g., *Lửa Trại — Làng Mộc Khê*) + `"Đã hồi phục toàn bộ Sinh lực & Thể lực"`.
     - 4 crisp medieval buttons: **Lưu Tiến Trình**, **Tải Tiến Trình**, **Bản Đồ & Dịch Chuyển** (switches cleanly to `EscMenuHud.OpenToTab(EscMenuTab.Map)`), **Rời Khỏi [ESC]**.
- **4-Slot Picker Panel (`Save` / `Load` mode)**:
  - 4 horizontal stacked medieval cards (`Ô Lưu 1` .. `Ô Lưu 4`) matching `EscMenuHud` & `DialogueBoxHud` dark walnut + gold border + Roboto typography.
  - Each occupied card displays:
    - Slot badge (`Ô 1` + `"Gần nhất"` tag if most recent)
    - Location & Level (`Làng Mộc Khê · Lv 3 · Kiếm Cổ`)
    - Active Quest summary (`Nhiệm vụ: Dấu Vết Mira & Đài Thờ Cổ` or `Chưa nhận nhiệm vụ`)
    - In-game Time (`Trưa 12:15`) + Real timestamp (`26/12/2026 22:55`)
    - Action buttons on right: **Lưu / Ghi Đè** (in Save mode) or **Tải** (in Load mode) + compact **Xóa** button.
  - Empty slot card: clean subtle `"— Ô Lưu Trống —"` + **Lưu Vào Ô Này** (in Save mode) or disabled state (in Load mode).
  - Confirmation sub-modal before **Ghi đè ô cũ**, **Tải ô (mất tiến trình chưa lưu)**, or **Xóa ô lưu**.
- **Main Menu (`MainMenuController`)**:
  - `"Tiếp tục"` button enabled whenever `SaveSystem.HasAnySave()` is true; subtitle shows count & most recent slot summary (e.g., `"Ô 1 · Làng Mộc Khê · Lv 2"`). Clicking opens `SaveSlotMenuHud.OpenMainMenuLoad(onSlotSelected)`!
  - `"Chơi mới"` starts a fresh adventure directly **without** showing a "delete your save?" warning and **without** deleting any save slots!
- **ESC Menu (`EscMenuHud` → `Hệ Thống` → `Thoát Game` / `Lưu & Tải`)**:
  - Shows active/last saved slot info + button **"Tải / Quản Lý Ô Lưu"** opening `SaveSlotMenuHud` in Load/Delete mode (while preserving the rule that Saving is only allowed at Campfires).
- **Input & Guard Integration**:
  - `SaveSlotMenuHud.IsMenuOpen` & `SaveSlotMenuHud.RecentlyClosed` integrated into `ArenPlayerController`, `EscMenuHud`, `DialogueBoxHud`, `QuestTrackerHud`, `TimeOfDayHud`, `CheckpointInteractable`, `VillageNpcInteractable`, and `StoryClueInteractable`.

## 5. Verification Plan
- Automated & visual Play Mode verification:
  1. Campfire `[E]` opens Campfire Menu (HP/Stamina restored, no forced blind overwrite).
  2. Save into Slot 1 and Slot 3 with distinct game states (different level/sword/quests/location), confirm overwrite prompt on Slot 1, confirm Slot 2 stays empty.
  3. Visual captures of: Campfire Menu, 4-Slot Save Picker, Overwrite Confirmation Modal, Main Menu → "Tiếp tục" 4-Slot Load Picker, and ESC → Hệ Thống Load flow.
  4. Load Slot 3 vs Load Slot 1 and assert exact HP, Level, EXP, Sword state, Quests, Scene, and Campfire spawn position restore cleanly.
  5. Test New Game preserves all existing slots; test Delete Slot removes only that slot file; restore/clean up test save files afterward; verify 0 Console errors & 0 warnings.
