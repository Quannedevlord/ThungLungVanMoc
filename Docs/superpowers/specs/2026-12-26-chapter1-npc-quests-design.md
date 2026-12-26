# Thung Lũng Vân Mộc — Thiết kế Hệ thống NPC & Tuyến Nhiệm vụ Chương 1 (Hướng 1)

## 1. Mục tiêu & Bối cảnh
Xây dựng hệ thống NPC sống động, đồng nhất mỹ thuật fantasy chibi với Aren trên **Làng Mộc Khê (`Map1A_MocKhe`)**, cùng cơ chế đối thoại, bảng theo dõi nhiệm vụ trực tiếp (HUD) và **tuyến nhiệm vụ Chương 1 (*Ngôi Làng Bị Lãng Quên*)** bám sát kịch bản cốt truyện cho tới khi đánh bại **Boss Thủ Vệ Tha Hóa (`Boss_Guardian`)** ở `Map1D_BossArena`.

## 2. Phương án đã chốt — Hướng 1 (Nhịp nhập vai bám sát kịch bản)
- **Các phương án đã cân nhắc**:
  - *Hướng 1 (Đã chọn)*: Gặp Trưởng làng Elen nhận nhiệm vụ rút Kiếm Cổ & diệt 3 quái tha hóa ở Kiếm Tràng (`Map1B`) → quay lại gặp Elen để bà chứng kiến thanh kiếm phát sáng và chính thức giao nhiệm vụ tìm dấu vết Mira & thanh tẩy Đài Thờ → khám phá manh mối Mira ở Cổng Đền (`Map1C`) → đánh bại Boss Hộ Vệ (`Map1D`) → về báo tin Elen chốt Chương 1.
  - *Hướng 2 (Không chọn)*: Tự nối liền mạch không quay về gặp Elen giữa chừng (bỏ lỡ khoảnh khắc cao trào Elen nhận ra kẻ vô ma lực được Kiếm Cổ chọn).

## 3. Thiết kế chi tiết

### A. Vẽ lại 10 NPC đồng nhất (`Assets/Sprites/Characters/NPCs/map1a_village_npcs_64px.png`)
- Giữ nguyên kích thước sheet `640×64` (10 ô `64×64`, `BottomCenter` pivot, không bóng bầu dục giả để dùng bóng đổ thật `ProjectedSpriteShadow`), bảo toàn 100% tên slice & GUID cũ:
  1. `npc_elder_elen` — **Trưởng làng Elen** (nữ trưởng làng tóc bạc búi cao, áo choàng xanh ngọc viền vàng cổ, trượng gỗ cổ thụ phát ánh sáng nhẹ).
  2. `npc_blacksmith` — **Thợ rèn Bram** (râu quai nón nâu đậm, tạp dề da rèn, búa rèn vai, găng da).
  3. `npc_innkeeper` — **Chủ quán trọ Maren** (áo gile nâu ấm, tạp dề kem, khăn quàng đỏ rượu).
  4. `npc_merchant` — **Thương nhân Taro** (áo khoác chàm lữ khách, túi đeo chéo hàng hóa, khóa đồng).
  5. `npc_alchemist` — **Dược sư Lyra** (mũ/áo choàng xanh rêu thảo mộc, bình dược thảo phát sáng lam).
  6. `npc_guard_captain` — **Đội trưởng Vệ binh Garrick** (giáp thép trung cổ, áo choàng xanh lam, băng đầu đỏ).
  7. `npc_guard_east` — **Lính gác Cổng Đông** (giáp sắt nhẹ, áo khoác lam huy hiệu làng, cầm giáo canh gác).
  8. `npc_ranger_scout` — **Trinh sát Rừng Sylvi** (áo choàng rừng xanh rêu, ống tên sau lưng, mũ trùm nhẹ).
  9. `npc_farmer` — **Nông dân Orin** (áo vải lanh sáng, quần yếm rêu, khăn cổ ấm).
  10. `npc_villager` — **Dân làng Kael** (áo khoác nâu đất, khăn len xám, dáng cư dân Mộc Khê).
- Tất cả NPC gắn `VillageNpcInteractable`: thở nhẹ sinh động, tự quay hướng theo Aren khi đứng gần, bảng tên nổi khi lại gần, và biểu tượng đầu nhân vật (`!` vàng nhận nhiệm vụ, `?` vàng trả nhiệm vụ, `?` xám đang làm).

### B. Giao diện Đối thoại Fantasy (`DialogueBoxHud`) & Bảng theo dõi Nhiệm vụ (`QuestTrackerHud`)
- **`DialogueBoxHud`**: Khung gỗ/giấy da trung cổ đồng bộ `EscMenuHud` (Roboto sắc nét, `CrispUiText`), hiện chân dung pixel art phóng to của NPC, tên + chức danh, hiệu ứng chạy chữ mượt, bấm `[E]` / `Space` / Click để đi tiếp, nút hành động cuối thoại (Nhận / Trả nhiệm vụ / Đóng), khóa di chuyển & tấn công của Aren khi đang thoại.
- **`QuestTrackerHud`**: Panel gọn đặt bên phải màn hình (phía dưới đồng hồ `TimeOfDayHud`), hiện tiêu đề nhiệm vụ chính đang theo dõi, danh sách mục tiêu `(x/y)` kèm dấu tích xanh/vàng, tự ẩn khi mở ESC Menu hoặc trên `MainMenu`.

### C. Tuyến nhiệm vụ Chương 1 & 2 Nhiệm vụ phụ tùy chọn
1. **`q_ch1_awakening` — Lời Kêu Cứu Của Mộc Khê (Chính · Trưởng làng Elen)**:
   - Mục tiêu 1: Đi sang **Kiếm Tràng (`Map1B`)** ở phía Đông làng (`1/1`)
   - Mục tiêu 2: Rút **Thanh Kiếm Cổ** khỏi bệ đá (`1/1`)
   - Mục tiêu 3: Dùng kiếm tiêu diệt sinh vật tha hóa quanh Kiếm Tràng (`3/3`)
   - Mục tiêu 4: Quay về gặp **Trưởng làng Elen** báo tin (`1/1`) → Thưởng **+80 EXP**, mở tiếp `q_ch1_temple_boss`.
2. **`q_ch1_temple_boss` — Dấu Vết Mira & Đài Thờ Cổ (Chính · Trưởng làng Elen)**:
   - Mục tiêu 1: Tiến lên **Cổng Đền (`Map1C`)** qua lối phía Bắc làng (`1/1`)
   - Mục tiêu 2: Kiểm tra **Túi hành trang rách của Mira** (`1/1`)
   - Mục tiêu 3: Đọc **Trang nhật ký đầu tiên của Mira** (`1/1`)
   - Mục tiêu 4: Kích hoạt Trận Đồ & đánh bại **Thủ Vệ Tha Hóa** (`Map1D`) (`1/1`)
   - Mục tiêu 5: Về báo **Trưởng làng Elen** thanh tẩy Đài Thờ (`1/1`) → Thưởng **+220 EXP**, mở lời dẫn Chương 2 (*Rừng Thì Thầm*).
3. **`q_side_wolf_hunt` — Truy Quét Sói Tha Hóa (Phụ · Đội trưởng Vệ binh Garrick, mở sau khi có Kiếm Cổ)**:
   - Mục tiêu 1: Tiêu diệt **Sói Tha Hóa** tại Kiếm Tràng hoặc Cổng Đền (`4/4`)
   - Mục tiêu 2: Báo cáo lại cho **Đội trưởng Garrick** (`1/1`) → Thưởng **+100 EXP**.
4. **`q_side_blight_samples` — Mẫu Tinh Thể Sương Rỗng (Phụ · Dược sư Lyra, mở sau khi có Kiếm Cổ)**:
   - Mục tiêu 1: Thu thập **3 Mẫu Bụi Tha Hóa** (tự động thu khi hạ **Slime Rừng** hoặc quái tha hóa) (`3/3`)
   - Mục tiêu 2: Mang về cho **Dược sư Lyra** (`1/1`) → Thưởng **+80 EXP**.

### D. Sự kiện thế giới & Lưu/Tải
- Tự động đồng bộ tiến độ mục tiêu qua `Chapter1QuestDriver` (nghe `SceneManager.sceneLoaded`, `PlayerProgressState.OnSwordAcquired`, sự kiện hạ quái/Boss trong `RpgEnemyController`, và tương tác `StoryClueInteractable` trên `Interact_MiraBackpack` / `Interact_JournalPage` ở Map 1C).
- Nếu người chơi đã làm trước một bước (vd: đã nhặt kiếm hoặc đã hạ Boss trước khi nói chuyện), `QuestSystem` vẫn nhận diện trạng thái hiện tại thông minh để không bao giờ bị kẹt mềm (soft-lock)!
- Lưu/tải hoàn toàn qua `SaveSystem` (`data.acceptedQuests`) hiện có; khi chưa nhận nhiệm vụ nào, gợi ý nhẹ `"Nói chuyện với Trưởng làng Elen ở Quảng Trường"` chỉ xuất hiện trên HUD nếu người chơi đang ở `Map1A` và chưa nhận tuyến chính.
