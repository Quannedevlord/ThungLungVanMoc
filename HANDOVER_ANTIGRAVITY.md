# HANDOVER_ANTIGRAVITY — ThungLungVanMoc

Read-only audit snapshot generated `2026-12-22`, updated `2026-12-23` after `ArenSmooth` redraw, single menu cleanup, and merge with `v1` (`update bong cay + random size cay`).

> **Status Note (`2026-12-23`):** `ArenSmooth` redraw + single `Setup Player Aren (Smooth)` menu cleanup are committed (`7466843`) and merged with `v1` (`a62e7ce` — `update bong cay + random size cay`) at `fdd0ff2`. Working tree on `v1` is clean except for untracked `HANDOVER_ANTIGRAVITY.md`.

## 1. Actual Git State
- **Current branch:** `v1` *(clean merge state — `thu-aren-chibi` merged with `v1`)*.
- **Latest commits (`git log --oneline -n 4`):**
  - `fdd0ff2 Merge branch 'v1' into thu-aren-chibi`
  - `7466843 Nang cap animation Aren smooth + combat feel`
  - `a62e7ce update bong cay + random size cay`
  - `330e476 updata`
- **`git status -s` (`1` entry — untracked only):**
  - `?? HANDOVER_ANTIGRAVITY.md`
- **Important:** Do NOT commit `HANDOVER_ANTIGRAVITY.md` unless explicitly requested. All code, prefab, scene, and asset changes from `ArenSmooth`, combat feel, and `v1` tree shadow/size updates are already committed on `v1`.

## 2. Project & Technical Guardrails (DO NOT BREAK)
- **Engine / Rendering:** Unity `6.3 LTS (6000.3.30f1)`, URP 2D (`Assets/Settings/Renderer2D.asset`), Y-sort `CustomAxis (0, 1, 0)`.
- **Pixel-art import standard (new/smooth assets):** `PPU = 64`, `FilterMode.Point`, `TextureImporterCompression.Uncompressed`, `mipmapEnabled = false`, `SpriteMeshType.FullRect`. Keep URP 2D **Sprite-Lit** material on the player character (NOT Unlit) so `Map1A–1D` lighting/sunbeams apply.
- **Unity 6 / VFX / Safety Guardrails:**
  - Always lazy-init `if (_mpb == null) _mpb = new MaterialPropertyBlock();` + null-check `Renderer` before every `GetPropertyBlock`/`SetPropertyBlock`.
  - In EVERY `ParticleSystem.VelocityOverLifetimeModule`, set ALL 9 axes (`x/y/z`, `orbitalX/Y/Z`, `orbitalOffsetX/Y/Z`) to the exact same `ParticleSystemCurveMode` (`TwoConstants`: `new ParticleSystem.MinMaxCurve(min, max)`).
  - Always restore `Time.timeScale = 1f` safely on hitstop end, `OnDisable`, `OnDestroy`, `OnApplicationQuit`, and `SubsystemRegistration`.
  - Slice sheets using `UnityEditor.U2D.Sprites` (`ISpriteEditorDataProvider` + `SpriteRect` + `spriteID = GUID.Generate()`, preserving existing GUIDs). Never use `TextureImporter.spritesheet`.
  - Use `FindFirstObjectByType`, `linearVelocity`, `CompositeOperation.Merge`.
- **Strict Preservation:** NEVER overwrite or delete `aren_base_body_96x96.png` (or `aren_base_body_02_body_96x96.png`), and NEVER modify `Map1A_MocKhe`, `Map1B_SwordGlade`, `Map1C_TempleGate`, `Map1D_BossArena` scenes, lighting, or shared URP assets (`Assets/Settings/*`).
- **Editor lock:** Check `Temp/UnityLockfile` before running any batchmode Unity (was `True` in prior session — do not launch batchmode while Editor is open).

## 3. Current Code, Menus & Sprite Facts (Verified From Disk)

### Existing `[MenuItem]` Entries Under `ThungLungVanMoc/`
| Menu Item | File & Line | Priority | Note |
|---|---|---|---|
| `1. Setup 64px && Slice JSON` | `Assets/_Game/Scripts/Editor/PixelArtSetupTool.cs:73` | 1 | Map asset slicing |
| `2. Setup && Slice Player Aren` | `Assets/_Game/Scripts/Editor/ArenSetupEditor.cs:40` | 2 | **Character #1** (collides with Map 1A priority `2`) |
| `2. Build Map 1A (Moc Khe)` | `Assets/_Game/Scripts/Editor/BuildMap1AEditor.cs:47` | 2 | Do NOT touch |
| `3. Build Map 1B (Sword Glade)` | `Assets/_Game/Scripts/Editor/BuildMap1BEditor.cs:86` | 3 | Do NOT touch |
| `4. Build Map 1C (Temple Gate)` | `Assets/_Game/Scripts/Editor/BuildMap1CEditor.cs:132` | 4 | Do NOT touch |
| `5. Build Map 1D (Boss Arena)` | `Assets/_Game/Scripts/Editor/BuildMap1DEditor.cs:119` | 5 | Do NOT touch |
| `Setup Aren Classic Combat (Revert Chibi)` | `Assets/_Game/Scripts/Editor/ArenChibiSetupEditor.cs:52` | 6 | **Character #2** (duplicate) |
| `Setup Chibi Aren Visuals (Optional Toggle)` | `Assets/_Game/Scripts/Editor/ArenChibiSetupEditor.cs:58` | 7 | **Character #3** (duplicate) |

Other Editor scripts in `Assets/_Game/Scripts/Editor/`: `MapShadowBuilderHelper.cs`.

### Script Wiring (Safe Refactor Reference)
- **`Player_Aren.prefab`** (`Assets/_Game/Prefabs/Player/Player_Aren.prefab`): root `localScale = (0.5, 0.5, 1)`, `CapsuleCollider2D`, `Rigidbody2D`, `ArenHybridEquipment`, `ArenPlayerController`, child `BodyParts` (`SortingGroup` on `Y_Sorted`) containing `Body` (with `ProjectedSpriteShadow` + `_CastShadow`), `Boots`, `Armor`, `Hair`, `Hat`, `Weapon`, `SlashFX`. Currently has **NO** `ArenChibiVisuals` or `ChibiVisualRoot` serialized on disk.
- **`ArenPlayerController.cs`**:
  - `Awake()` auto-adds `ArenChibiVisuals` with `useChibiVisual = false` if missing.
  - Checks `PlayerProgressState.Instance.HasSword` (unlocked via `SwordAltarInteractable.Interact()` calling `AcquireAncientSword(unlockWeapon, weaponSlashFxSprite)` and `ConfigureUnlockRewardSprites(...)`; subscribes to `OnSwordAcquired`).
  - 4-hit alternating combo (`_activeComboStep = 0..3`, `_currentSwingHeavy = (step == 3)`, late-hold input buffer `<= 0.12s`).
  - Drives `_equipment.ApplyFrame(...)` then `_chibiVisuals.UpdateClassicCombatVisuals(...)`, firing `PerformSwordSweepHit()` strictly on `HasReachedSnapActive` locked to `_currentAttackDir`.
- **`ArenChibiVisuals.cs`** (`Assets/_Game/Scripts/CombatFeel/ArenChibiVisuals.cs`):
  - Default `useChibiVisual = false` (classic upright `aren_base_body_96x96` mode).
  - Subtle `1–2px` pixel-snapped vertical bob (`classicWalkBobPixels = 1.5`), oval contact shadow (`contactShadowAlpha = 0.62`, runtime fallback via `CombatFeelManager.GetContactShadowSprite()`), small footstep dust puffs.
  - Overrides `ArenHybridEquipment.weaponSR` directly onto per-direction hand anchors (`handOffsetDown/Right/Left/Up`), suppresses `slashFxSR`, tucks weapon to back/hip after `resheathDelay = 0.36s` (strictly hidden while `!HasSword`).
  - 3-phase timing: `windupDuration = 0.075s` (`+0.012s` finisher) → `snapActiveDuration = 0.060s` (spawns pixel crescent smear) → `followThroughHoldDuration = 0.140s`.
  - Combo angles: `0` low horizontal sweep, `1` overhead vertical chop, `2` reverse diagonal slash, `3` wider finishing sweep (`1.18×`).
- **`CombatFeelManager.cs`**:
  - Singleton (`DontDestroyOnLoad`), loads `Resources/ArenChibiResources` (`ArenChibiResources.cs`).
  - Micro hitstop (`0.032s` / `0.040s`), damped directional shake (`CurrentShakeOffset`, read by `CameraFollow2D.cs`), dust/spark `ParticleSystem`s (all 9 velocity axes `TwoConstants`), pixel slash smears, world-space **cumulative combo total + small faded individual hit numbers + compact `N HITS!` popup** (no corner `OnGUI`).
- **`EnemyCombatJuice.cs`**: Called from `RpgEnemyController.TakeDamage(...)`. Crisp white-then-solid-red hit flash (`0.025s` white → solid crimson-red `(0.98, 0.14, 0.14)`, `0.10s`–`0.115s` total) via `ArenChibiLitFlash.shader`, lazy `_mpb`, restores `sharedMaterial` safely on end/disable/destroy, tight recoil, hit sparks, knockback dust puff.
- **`ArenChibiResources.cs`** (`Assets/_Game/Resources/ArenChibiResources.asset`): holds `slashArcSprite`, `slashSmearWideSprite`, `slashSmearHeavySprite`, `scabbardSprite`, `contactShadowSprite`, `vfxParticlesTexture`, `chibiLitFlashMaterial`, `whiteFlashMaterial`, `slashMaterial`, `particlesMaterial`. *(Keep non-chibi slash/flash/particle/shadow assets wired or re-homed cleanly before removing anything inside `ArenChibi/`.)*
- **`ArenHybridEquipment.cs`**: Expects 48-frame arrays (`shadow`, `body`, `hair`, `boots`, `armor`, `holySealOverlay`) and `Sockets[0..47]`.

### Verified Sprite Facts (`aren_base_body_96x96.png` & `aren_modular_master_96x96.json`)
- **Canvas & Grid:** `4608 × 96` (`48` frames @ `96 × 96`, `PPU = 32` → root scale `0.50` = `64 PPU` in world), `filterMode = 0` (`Point`), `spriteMode = 2` (`Multiple`), default `textureCompression = 0` (`Uncompressed`; a secondary platform block in `.meta` shows `textureCompression: 1`), `maxTextureSize = 8192` in platform override.
- **Pivot:** Aseprite slice `"aren_96x96"` at `(48, 77)` top-left = Unity `(0.5, 19/96)` bottom-center feet.
- **Exact `frameTags` (no Unity `.anim`/Animator controller — code-driven in `ArenPlayerController`):**
  - `idle_down` `0..3` | `idle_side` `4..7` *(flipX for Left)* | `idle_up` `8..11` (170 ms)
  - `walk_down` `12..15` | `walk_side` `16..19` | `walk_up` `20..23` (120 ms)
  - `attack_down` `24..27` | `attack_side` `28..31` | `attack_up` `32..35`
  - `dash_down` `36..37` | `dash_side` `38..39` | `dash_up` `40..41`
  - `parry_down` `42..43` | `parry_side` `44..45` | `parry_up` `46..47`
- **No `Assets/_Game/Animations/` folder** exists.
- **`Assets/_Game/Art/Characters/Aren/`:**
  - Root: `aren_modular_master_96x96.png` + `.json` (8 layers: `01_shadow`, `02_weapon_ancient_back`, `03_body_base`, `04_boots_sandals_default`, `05_armor_orange_gi_default`, `07_hair_black`, `09_weapon_ancient_front`, `10_fx_ancient`).
  - `modular_slots/` (14 PNGs): `aren_base_body_96x96.png`, `equip_armor_{knight_steel,orange_gi,paladin_plate}_96x96.png`, `equip_boots_{iron_greaves,leather,sandals}_96x96.png`, `equip_hat_{bandana,hood,iron_helm}_96x96.png`, `equip_overlay_holy_seal_96x96.png`, `equip_weapon_{ancient_sword,iron_broadsword,resonant_sword}_96x96.png`.
  - `hybrid_socket_system/`: `aren_hats_3dir_96x96.png/.json`, `aren_weapons_single_32px.png/.json`.
  - `png_strips/` (referenced by `ArenSetupEditor.cs`): `aren_base_body_02_body_96x96.png`, `aren_base_body_03_hair_black_96x96.png`, `equip_boots_leather_96x96.png`, `equip_armor_orange_gi_96x96.png`, `hybrid_hats_3dir_96x96.png`, `hybrid_weapons_single_32px.png`, weapon back/front/fx strips.
  - **No `.ase` source file exists for Aren.**
- **`Assets/_Game/Art/Characters/ArenChibi/`:** `ArenChibiLitFlash.shader`, `ArenChibiSlashSmear.shader`, `aren_chibi_contact_shadow.png`, `aren_chibi_scabbard.png`, `aren_chibi_sheet_64px.png`, `aren_chibi_slash_arc.png`, `aren_chibi_sword.png`, `aren_chibi_vfx_particles.png`, `aren_slash_smear_heavy.png`, `aren_slash_smear_wide.png`, `Materials/Mat_ArenChibi_{LitFlash,Particles,Slash,WhiteFlash}.mat`.
- **`ArtSource/Chapter1/` (only these 4 `.ase` files — NO Aren `.ase`):**
  - `chapter1_moc_khe_sword_glade_64px.ase`
  - `chapter1_monster_corrupted_wolf_64x64.ase`
  - `chapter1_monster_forest_slime_64x64.ase`
  - `chapter1_sword_pull_vfx_64x64.ase`
- **`Assets/_Game/Art/Characters/NPCs/`:** `Nhan_vat_fantasy_64x64-Sheet.png/.json`.

## 4. History & Direction Decided
- **Rejected:** Minimalist Chibi Aren redesign (clashed with painterly `Map1A–1D` pixel-art style).
- **Decided direction:** Classic 3/4 pixel-art ARPG style (*Secrets of Grindea* feel) keeping original Aren identity: upright stance, hand-anchored 3-phase swing, alternating 4-hit angles, crisp white/icy-cyan crescent smear, solid red enemy hit-flash, cumulative combo damage + compact `N HITS!` popup.
- **Current pain points:**
  1. Movement looks stiff/sliding because `aren_base_body_96x96.png` (and modular strips) only has `4` walk frames per direction and the upper body reads frozen.
  2. `3` duplicate character setup menu buttons clutter `ThungLungVanMoc/` (and `ArenSetupEditor.cs:40` shares priority `2` with `2. Build Map 1A`).

## 5. Exact Next Task for Secondary Account (Copy-Ready Scope)
- **Task A — Single Menu Button & Safe Chibi Cleanup:**
  - Remove duplicate character setup menu items (`ArenSetupEditor.cs:40`, `ArenChibiSetupEditor.cs:52`, `ArenChibiSetupEditor.cs:58`) and expose ONLY ONE: `ThungLungVanMoc/Setup Player Aren (Smooth)` (priority `6`, no collision with `2. Build Map 1A`).
  - Safely strip unused Chibi-only branches/sprites/assets while keeping shared combat VFX (`ArenChibiLitFlash.shader`, `ArenChibiSlashSmear.shader`, slash smears, contact shadow, particles — or move cleanly with updated refs in `ArenChibiResources.asset`) so 0 dangling refs or Missing Scripts occur.
- **Task B — Template-Based Multi-Frame Sheet:**
  - Generate `Assets/_Game/Art/Characters/ArenSmooth/aren_smooth_sheet.png` built strictly FROM the exact pixels of `aren_base_body_96x96.png` (and/or composited modular default `body + boots + orange_gi + hair` — confirm which source keeps full Aren outfit without redrawing from scratch; NO chibi!):
    - `4` idle breathing frames + `6`-frame ARPG run cycle (`Contact A -> Down -> Passing -> Contact B -> Down -> Passing`) per direction (`Down`, `Up`, `Right`; mirror X for `Left`).
    - Clearly separated legs, opposite arm swing, `1–2px` vertical bounce, `1px` hair/cloak follow-through, zero stray pixels.
    - Export `aren_smooth_sheet_preview_4x.png` contact sheet before slicing.
    - Slice with `PPU = 64` (match world pixel density; adjust scale to `1.0` if exported at `64 PPU`), `FilterMode.Point`, `Uncompressed`, `FullRect`, bottom-center feet pivot.
- **Task C — Motion Polish & Combat Preservation:**
  - Sync run animation FPS to actual move speed, add short `0.06s–0.08s` accel/decel feel, smooth diagonal/side facing transitions (reduce flicker), trigger warm-earth pixel footstep dust puffs on `Contact A/B` frames.
  - Preserve `[E] Rut Kiem Co` unlock flag (`PlayerProgressState.Instance.HasSword`), hand-anchored 3-phase swing, 4 alternating combo angles, tight white/icy-cyan crescent smear, white-then-solid-red enemy hit-flash, micro hitstop, directional camera shake, cumulative combo damage + compact `N HITS!`.
- **Verify:** `0` compile errors, `0` red Console errors in Play Mode (especially `VelocityOverLifetime` & `MaterialPropertyBlock`), report removed vs remaining `[MenuItem]`, exact frame counts, untouched originals (`aren_base_body_96x96.png`, `Map1A–1D`), and `git status -s`.

## 6. Side Notes / Watchouts
- **`[PlayerProgressState]` Console log source:** `Assets/_Game/Scripts/Player/PlayerProgressState.cs:74` logs `"[PlayerProgressState] Aren da nhan duoc Kiem Co! Mo khoa chien dau & model cam kiem."` once when acquiring the sword — normal informational log, not an error.
- **Camera `orthographicSize` (DO NOT edit map scenes — suggest only):** Serialized scene values are `Map1A: 5.625`, `Map1B: 5.625`, `Map1C: 7.5`, `Map1D: 6`. In Play Mode, `CameraFollow2D.cs` computes `screenH / (2 * zoom * assetsPPU)` (`assetsPPU = 64`, `targetReferenceHeight = 540` → `4.21875` at 1080p); Edit Mode and non-1080p ratios can feel zoomed out — suggest checking `targetReferenceHeight` (`480–540`) if Aren feels small.
- **Unaccented UI prompt:** `Assets/_Game/Scripts/Systems/SwordAltarInteractable.cs:65` returns `"[E] Rut Kiem Co"` (ASCII, no Vietnamese diacritics) — cosmetic note only.
- **Note on `ArenChibiVisuals.cs` naming & modular layers:** `ArenBase` modular strips exist (`Body`, `Boots`, `Armor`, `Hair`), so decide cleanly whether `aren_smooth_sheet.png` bakes the default outfit (composite from original exact pixels) while preserving `ArenHybridEquipment` sword socket/unlock compatibility.
# HANDOVER_ANTIGRAVITY — ThungLungVanMoc

Cập nhật mới nhất ngày `2026-12-22` (sau khi tài khoản phụ hoàn thành lượt vẽ lại `ArenSmooth` và dọn menu) để ngày mai **tài khoản chính** đọc vào là làm tiếp ngay, không cần quét lại toàn bộ repo.

---

## 1. Trạng thái Git hiện tại
- **Nhánh hiện tại:** `v1` (đã merge `thu-aren-chibi` và `v1` tại `fdd0ff2`).
- **4 commit mới nhất (`git log --oneline -n 4`):**
  - `fdd0ff2 Merge branch 'v1' into thu-aren-chibi`
  - `7466843 Nang cap animation Aren smooth + combat feel`
  - `a62e7ce update bong cay + random size cay`
  - `330e476 updata`
- **Trạng thái file (`git status -s`):** Sạch hoàn toàn, chỉ còn `?? HANDOVER_ANTIGRAVITY.md` (untracked — KHÔNG commit file tạm này).
- **Ghi chú:** Phần vẽ lại `ArenSmooth`, dọn gọn 1 nút menu nhân vật và merge với `v1` (`update bong cay + random size cay`) đều đã hoàn tất và nằm trên nhánh `v1`. Sẵn sàng bắt tay vào Task 1/2 bên dưới.

---

## 2. Những gì tài khoản phụ đã làm xong
1. **Dọn gọn menu `ThungLungVanMoc/`:**
   - Đã gỡ bỏ 3 mục trùng lặp (`2. Setup & Slice Player Aren`, `Setup Aren Classic Combat (Revert Chibi)`, `Setup Chibi Aren Visuals (Optional Toggle)`).
   - Gom về **1 nút nhân vật duy nhất:** `ThungLungVanMoc/Setup Player Aren (Smooth)` (giữ nguyên 5 mục map/JSON `1..5`).
2. **Tạo mới & vẽ lại `Assets/_Game/Art/Characters/ArenSmooth/aren_smooth_sheet.png`:**
   - Đã bỏ cách cắt khối vuông từ `aren_base_body_96x96.png` -> vẽ lại từ đầu bằng script với dáng bo tròn (đầu mái vòm, vai xuôi, thắt lưng, gấu áo mềm, viền mực nâu ấm 1px, tay áo ngắn gập khuỷu ôm sát thân).
   - Hết hẳn lỗi tay vung kiểu rô-bốt và người vuông như khối gạch.
   - Đã xuất kèm preview (`_preview_8x.png` / `_preview_walk.gif` nếu còn trong thư mục).
3. **Giữ nguyên phần combat cổ điển 3/4 ARPG:**
   - Giữ `[E] Rut Kiem Co` (`PlayerProgressState.Instance.HasSword`), cất gọn kiếm khi không giao tranh, vệt chém lưỡi liềm trắng–xanh ngọc (nổi rõ trên cả 3 nền sáng/râm/tối `Map1A–1D`), hit-flash đỏ toàn thân quái.
4. **Kiểm tra cảnh báo Unity:**
   - `0` lỗi đỏ biên dịch/Console. Có cảnh báo vàng `[Worker2] To Debug, run app with -diag-job-temp-memory-leak-validation...` do tiến trình phụ import asset của Unity 6 -> vô hại, bấm Clear hoặc restart Unity là hết.

---

## 3. Quy chuẩn kỹ thuật cố định (DO NOT BREAK)
- **Engine / Render:** Unity `6.3 LTS (6000.3.30f1)`, URP 2D (`Assets/Settings/Renderer2D.asset`), Y-sort `CustomAxis (0, 1, 0)`.
- **Pixel import:** `PPU = 64`, `FilterMode.Point`, `TextureImporterCompression.Uncompressed`, `mipmapEnabled = false`, `SpriteMeshType.FullRect`, bottom-center pivot. Giữ **Sprite-Lit** cho nhân vật để nhận ánh sáng/bóng mây.
- **Guardrails C#:**
  - Mọi `MaterialPropertyBlock`: lazy-init `if (_mpb == null) _mpb = new MaterialPropertyBlock();` + null-check `Renderer`.
  - Mọi `ParticleSystem.VelocityOverLifetimeModule`: đồng bộ cả 9 trục về cùng `ParticleSystemCurveMode` (`TwoConstants`).
  - Luôn khôi phục `Time.timeScale = 1f` an toàn (`OnDisable`, `OnDestroy`, `OnApplicationQuit`, `SubsystemRegistration`).
  - Slice bằng `UnityEditor.U2D.Sprites` (`ISpriteEditorDataProvider`), không dùng `TextureImporter.spritesheet`.
- **Bảo toàn tài sản gốc:** KHÔNG xóa/ghi đè `aren_base_body_96x96.png` và các file map `Map1A–1D` (hoặc URP assets trong `Assets/Settings/*`) trừ khi có yêu cầu cụ thể.
- **Lưu ý file dùng chung:** Không xóa tay các file shader/VFX trong `ArenChibi/` (`ArenChibiLitFlash.shader`, `ArenChibiSlashSmear.shader`, `aren_chibi_contact_shadow.png`, slash smears, particles) vì `ArenChibiResources.asset` & `CombatFeelManager` đang dùng chung.

---

## 4. Đánh giá chuyên môn bản build mới nhất (`~6.5 / 10`)
- **Điểm mạnh (CHỐT, đừng vẽ lại `Aren` nữa!):**
  - Mỹ thuật & ánh sáng `Map1A–1D` (`8.0/10`), tạo hình `ArenSmooth` (`7.5/10`), VFX lưỡi liềm & hit-flash đỏ (`7.0/10`).
- **Các lỗi & điểm yếu cần sửa tiếp (ưu tiên theo thứ tự hiệu quả):**
  1. **Bug combo & tổng sát thương cộng dồn xuyên map:** Trong video test, chuỗi damage nhảy `25 -> 75 -> 100` (`Map1B`) rồi sang bụi cỏ khác nhảy tiếp `150`, thậm chí đổi sang `Map1D` đánh golem vẫn nhảy tiếp `275`. Cần reset bộ đếm combo & tổng sát thương khi hết timeout (`~2.5s–3.0s`) **và** khi đổi scene (`SceneManager.sceneLoaded`).
  2. **Kiếm chưa xoay khớp với cung lưỡi liềm:** Đúng lúc vệt chém quét ngang bên phải, lưỡi kiếm vẫn chúc xuống đất và các nhát đánh liên tiếp cùng một góc cong. Cần đồng bộ góc quay lưỡi kiếm + luân phiên góc lưỡi liềm (2–3 hướng chém tới/ngược).
  3. **Quái & Boss chết bị biến mất cụt lủn (1 frame):** Sói (`Map1B`) và golem (`Map1D`) hết máu biến mất thẳng -> cần thêm hiệu ứng chết `0.25s–0.35s` (chớp trắng -> mờ dần + vỡ hạt/bụi).
  4. **Phản hồi Aren bị trúng đòn còn yếu:** Chớp đỏ giống hệt quái, chưa có `i-frame` nhấp nháy hay thanh máu để người chơi biết mình vừa mất HP.
  5. **Camera mặc định quá xa:** Khi phóng to lên thấy chi tiết rất đẹp, nhưng cự ly `1x` mặc định làm nhân vật bé và khó thấy slime dưới cỏ. Gợi ý giảm `targetReferenceHeight` hoặc `orthographicSize` ~25–30%.
  6. **HUD, Việt hóa & AI/Môi trường (làm sau):** Chưa có thanh máu Aren, thanh hồi chiêu dash/skill, thanh máu Boss `Map1D`; text `[E] Rut Kiem Co` / `[E] Kich hoat Tran Do` thiếu dấu tiếng Việt; đường đất `Map1B` hơi lặp viên sỏi xám; golem `Map1D` thiếu vòng cảnh báo đỏ (`telegraph`) trước khi đánh; chưa ghép SFX chém/hit/chết/bước chân.

---

## 5. Việc cần làm ngay khi tài khoản chính hồi token
**KHÔNG vẽ lại sprite `ArenSmooth` nữa** (để tránh tốn quota). Hãy chọn 1 trong 2 task gọn:
- **Task 1 (Khuyên làm trước — Sửa bug & hoàn thiện Combat Feel):**
  - Reset `comboCount` + `cumulativeDamage` khi hết timeout (`3s`) và khi chuyển scene.
  - Xoay góc `weaponSR` bám khớp hướng/góc của vệt chém + luân phiên hướng lưỡi liềm giữa các đòn combo.
  - Thêm hiệu ứng chết (`chớp trắng -> thu nhỏ/mờ dần + hạt vỡ/bụi`) cho `RpgEnemyController` (sói, slime, golem).
  - Thêm `i-frame` nhấp nháy mờ khi `Aren` bị mất máu để phân biệt với hit-flash đỏ của quái.
- **Task 2 (Làm sau — HUD & Boss):**
  - Lên HUD tối thiểu (thanh máu `Aren`, thanh máu Boss trong `Map1D`), sửa chữ có dấu tiếng Việt (`[E] Rút Kiếm Cổ`, `[E] Kích hoạt Trận Đồ`), và thêm vòng cảnh báo đỏ (`telegraph`) cho boss golem.