# THUNG LUNG VAN MOC - CHAPTER 1 BUILD SPEC (FOR ANTIGRAVITY)

## 1. Cau truc thu muc project
- `Docs/Cot_Truyen_Thung_Lung_Van_Moc-v3.md`: Kich ban cot truyen & nhan vat (Aren, Mira, Elen).
- `Docs/MapConcepts/map1A.png .. map1D.png`: 4 anh blueprint de doi chieu bo cuc (KHONG phai asset game).
- `Docs/RawAseprite/`: Toan bo file .ase goc (de ngoai Assets de tranh trung sprite voi .png).
- `Assets/_Game/Art/Backgrounds/`: Anh nen (`Sprite-0001_hoan_thanh.png`).
- `Assets/_Game/Art/Chapter1/`: 4 cap `.png` + `.json` (`chapter1_moc_khe_32px`, `model_map_32px`, `chapter1_vfx_creatures_32px`, `chapter1_boss_guardian_64x64`).
- `Assets/_Game/Art/EnvironmentFX/`: 2 cap `.png` + `.json` (`atmosphere_animated_fx_32px`, `atmosphere_canopy_overlays_32px`).
- `Assets/_Game/Art/Characters/Aren/`: Sheet modular, `modular_slots/`, `png_strips/` (kem `aren_manifest.json`), `hybrid_socket_system/`.
- `Assets/_Game/Art/Characters/NPCs/`: `Nhan_vat_fantasy_64x64-Sheet.png` + `.json`.
- `Assets/_Game/Scripts/Player/ArenHybridEquipment.cs`: Code trang bi modular cua Aren.
- `Assets/_Game/Scripts/Editor/`: Noi dat Editor script (auto-slice tu JSON, setup pixel art, build Map 1A..1D).
- `Assets/_Game/Scripts/Systems/`: Noi dat script he thong (`VoidFogManager`, `ArenaTeleporter`, `ScenePortal`).
- `Assets/_Game/Scenes/`: Noi luu 4 Scene: `Map1A_MocKhe`, `Map1B_SwordShrine`, `Map1C_AltarHub`, `Map1D_BossArena`.

## 2. Quy chuan ky thuat Unity bat buoc
- Import tat ca `.png` trong `Assets/_Game/Art/`: `TextureType = Sprite`, `Pixels Per Unit = 32`, `Filter Mode = Point (no filter)`, `Compression = None`, `MipMaps = false`.
- **Auto-slice tu `.json`:** Doc truc tiep file `.json` (Aseprite JSON) cung ten ben canh moi `.png` de cat Sprite Multiple va dat dung ten sprite con. KHONG doi ten file `.png`/`.json`.
- **KHONG dung placeholder hinh khoi mau.** Neu thieu sprite nao thi bao lai ten chinh xac.
- **Sorting Layers (tu duoi len tren):**
  `Ground` -> `GroundDetail` -> `Water` -> `Props_Low` -> `Y_Sorted` -> `Props_High` -> `Canopy` -> `AtmosphereFX`.
- **Graphics / Camera 2D:** `Transparency Sort Mode = Custom Axis (0, 1, 0)`.
- **Hierarchy an toan khi rebuild:** Tach rieng node `07_Interactables_And_Spawns` cho trigger, diem spawn, portal, nhat ky, be kiem va Boss.

## 3. Luong gameplay & 4 Scene Chuong 1
1. **`Map1A_MocKhe.unity` (`Docs/MapConcepts/map1A.png`)**
   - Hub Lang Moc Khe + Bai chien dau phia Nam (~25-30% chieu cao, thoang giua bai).
   - Quang truong vat 4 goc o tam (`well`, `market_stall_blue/red`, `notice_board`, 2 `bench_wood`, 2 `lamp_post`).
   - 4 cum nha boc hang rao kin + vuon rau + `barn` do Dong-Nam.
   - 2 thac Tay/Dong tu vach da Bac; suoi doc mep phai chay duoi `bridge_stone_small` xuong ho la sen thoat mep duoi; ho duoi thac Tay bo gon khong de hang rao.
   - Bit kin hoan toan mep Tay (0 duong cut). Dung 3 loi di: Nam (vao lang), Dong (qua cau da sang `Map1B`), Bac (qua cau go -> bac thang -> khe vach 3-4 tile sang `Map1C`).
   - **Suong den `VoidFog_PreSword`:** xep 3-4 lop bit kin khe vach Bac + `BoxCollider2D`, tan khi `HasLegendarySword == true`.
   - **Suong vien `VoidFog_PreBoss`:** alpha 0.35-0.55 bam 4 goc, mep rung va dam dan doc chan vach Bac.

2. **`Map1B_SwordShrine.unity` (`Docs/MapConcepts/map1B.png`)**
   - Dong Heo -> Kiem Dan Co. Dat lien 100% (khong nuoc, khong cau).
   - Duong mon dat 2-3 o tu giua canh Trai (noi dau cau Dong `Map1A`) len cum be kiem goc tren-phai (`sword_shrine_pedestal` — 1 asset moi duy nhat 32x64/32x32 neu chua co trong sheet — kem bia/da rune).
   - Khoang giua-trai va giua-duoi thoang de spawn quai (`enemy_corrupted_wolf`, `enemy_void_wisp`).
   - Bit kin khe duong dat phia Bac va khe co duoi-trai. Suong vien `VoidFog_PreBoss`: alpha 0.55-0.70.

3. **`Map1C_AltarHub.unity` (`Docs/MapConcepts/map1C.png`)**
   - Tien Sanh Dai Tho Co: `tile_void_earth`, `void_tendril_patch`, 2 ao `tile_blight_water`, cay kho mam tim `tree_corrupted_void`.
   - San dai bat giac (~45% dien tich), cong vao Nam `ancient_arch_ruin`, vien `stone_wall_low`, 4 goc `pillar_altar_*` + 4 `brazier_corrupted` (+ `fx_brazier_void`), ngoai vien `void_crystal_*` + `void_thorns_strip`.
   - Tam san: `altar_dais_corrupted` (trigger nhan `E` dich chuyen sang `Map1D`). Chech phai: tuong `statue_guardian_dormant` (64x64). Truoc-trai: `mira_bag_diary` + `mira_diary_page_pickup`.
   - **QUAN TRONG:** BO cong sat phong an `gate_northern_sealed` o vach Bac; mo khe vach 3-4 tile va bit kin bang tuong suong den `VoidFog_PreBoss` (+ `BoxCollider2D`). Chi tan sach va mo duong sang Chuong 2 khi `IsBossDefeated == true`.
   - Suong vien `VoidFog_PreBoss`: alpha 0.85-1.0.

4. **`Map1D_BossArena.unity` (`Docs/MapConcepts/map1D.png`)**
   - Dau truong tron khong lo co lap giua vuc den tim (`Camera.backgroundColor = #07050C`). Khong ngoai canh.
   - Phong duong kinh thuc te **28-32 tile** (`PPU=32`), lat `tile_corrupt_path` xen `tile_void_earth` + `void_tendril_patch`. Giua san trong 100% de danh Boss `chapter1_boss_guardian_64x64`.
   - Goc 6 gio: `altar_dais_corrupted` (spawn vao va cong quay ve `Map1C`, khoa khi Boss con song).
   - Vien da giac 16-20 canh bang `stone_wall_low`, lot cung duoi (4h-8h) bang `corrupted_cliff_3x2`, bo tri 6 tru da + 8 lo lua tim deu sat tuong, ngoai mep gan `void_crystal_*` + `void_thorns_strip`.
   - Bit kin 2 khe nho 12h va 6h, **bat buoc gan `EdgeCollider2D` da giac khep kin** om mep trong san tron.

## 4. Thu tu trien khai
1. Buoc 1: Kiem tra `ArenHybridEquipment.cs` khong loi compile -> Tao `PixelArtSetupTool.cs` (auto import 32px + Sorting Layers + auto-slice tu JSON) -> Dung `Map1A_MocKhe.unity`.
2. Buoc 2: Dung `Map1B_SwordShrine.unity` (kem bao cao neu thieu sprite `sword_shrine_pedestal`).
3. Buoc 3: Dung `Map1C_AltarHub.unity` (thay cong Bac bang tuong suong den).
4. Buoc 4: Dung `Map1D_BossArena.unity`.
5. Buoc 5: Noi cong chuyen 4 Scene + `VoidFogManager.cs` + `ArenaTeleporter.cs` (nhan `E`) + Build Settings.