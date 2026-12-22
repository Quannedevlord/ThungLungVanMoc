using System;
using System.Collections.Generic;
using System.IO;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Slice chuan 48 frame grid 96x96 (PPU=32, Pivot 0.5, 19/96) cho bo nhan vat Aren
    /// va tao Prefab Player_Aren (KHONG gan model kiem luc khoi tao).
    /// </summary>
    public static class ArenSetupEditor
    {
        public const string ArenStripsFolder = "Assets/_Game/Art/Characters/Aren/png_strips";
        public const string ArenWeaponSheetPath = "Assets/_Game/Art/Characters/Aren/png_strips/hybrid_weapons_single_32px.png";
        public const string ArenHatSheetPath = "Assets/_Game/Art/Characters/Aren/png_strips/hybrid_hats_3dir_96x96.png";
        public const string BodySheetPath = "Assets/_Game/Art/Characters/Aren/png_strips/aren_base_body_02_body_96x96.png";
        public const string HairSheetPath = "Assets/_Game/Art/Characters/Aren/png_strips/aren_base_body_03_hair_black_96x96.png";
        public const string BootsSheetPath = "Assets/_Game/Art/Characters/Aren/png_strips/equip_boots_leather_96x96.png";
        public const string ArmorSheetPath = "Assets/_Game/Art/Characters/Aren/png_strips/equip_armor_orange_gi_96x96.png";
        public const string PlayerPrefabPath = "Assets/_Game/Prefabs/Player/Player_Aren.prefab";

        private static readonly string[] HatCellNamesByRowFromBottom =
        {
            // Row 0 from bottom (JSON y=288 -> unity y=0)
            "hat_straw_traveler_down", "hat_straw_traveler_side", "hat_straw_traveler_up",
            // Row 1 (unity y=96)
            "hat_iron_helm_down", "hat_iron_helm_side", "hat_iron_helm_up",
            // Row 2 (unity y=192)
            "hat_hood_down", "hat_hood_side", "hat_hood_up",
            // Row 3 (unity y=288)
            "hat_bandana_down", "hat_bandana_side", "hat_bandana_up"
        };

        // Menu item consolidated into ThungLungVanMoc/Setup Player Aren (Smooth) in ArenChibiSetupEditor.cs.
        // Public methods & constants below are preserved because BuildMap1AEditor & BuildMap1BEditor depend on them.
        public static void RunSetupAren()
        {
            EnsureArenSlicedAndPrefab(sliceSheets: true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArenSetupEditor] Hoan tat slice chuan 48-frame Aren & tao Prefab: " + PlayerPrefabPath);
        }

        public static GameObject EnsurePlayerPrefab(bool forceReslice = false)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (!forceReslice && existing != null && AreArenStripsValid())
            {
                return existing;
            }

            return EnsureArenSlicedAndPrefab(forceReslice || !AreArenStripsValid());
        }

        private static bool AreArenStripsValid()
        {
            return CountSpritesAtPath(BodySheetPath) == 48 &&
                   CountSpritesAtPath(HairSheetPath) == 48 &&
                   CountSpritesAtPath(BootsSheetPath) == 48 &&
                   CountSpritesAtPath(ArmorSheetPath) == 48 &&
                   LoadNamedSprite(ArenWeaponSheetPath, "wp_ancient_sword") != null;
        }

        private static GameObject EnsureArenSlicedAndPrefab(bool sliceSheets)
        {
            if (sliceSheets && Directory.Exists(ArenStripsFolder))
            {
                SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
                factory.Init();

                string[] pngs = Directory.GetFiles(ArenStripsFolder, "*.png", SearchOption.TopDirectoryOnly);
                Array.Sort(pngs, StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < pngs.Length; i++)
                {
                    string assetPath = pngs[i].Replace('\\', '/');
                    if (string.Equals(assetPath, ArenHatSheetPath, StringComparison.OrdinalIgnoreCase))
                    {
                        SliceHatSheet(factory, assetPath);
                    }
                    else if (string.Equals(assetPath, ArenWeaponSheetPath, StringComparison.OrdinalIgnoreCase))
                    {
                        SliceWeaponSheet(factory, assetPath);
                    }
                    else if (assetPath.EndsWith("_96x96.png", StringComparison.OrdinalIgnoreCase))
                    {
                        Slice48FrameStrip(factory, assetPath);
                    }
                }
            }

            return BuildPlayerArenPrefab();
        }

        private static void Slice48FrameStrip(SpriteDataProviderFactories factory, string assetPath)
        {
            List<SpriteRect> rects = new List<SpriteRect>(48);
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            Vector2 pivot = new Vector2(0.5f, 19f / 96f);

            for (int i = 0; i < 48; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * 96f, 0f, 96f, 96f),
                    alignment = SpriteAlignment.Custom,
                    pivot = pivot,
                    border = Vector4.zero
                });
            }

            ApplyMultipleSlice(factory, assetPath, 32f, 8192, rects);
        }

        private static void SliceHatSheet(SpriteDataProviderFactories factory, string assetPath)
        {
            List<SpriteRect> rects = new List<SpriteRect>(12);
            Vector2 pivot = new Vector2(0.5f, 19f / 96f);

            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    string name = HatCellNamesByRowFromBottom[row * 3 + col];
                    rects.Add(new SpriteRect
                    {
                        name = name,
                        rect = new Rect(col * 96f, row * 96f, 96f, 96f),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        border = Vector4.zero
                    });
                }
            }

            ApplyMultipleSlice(factory, assetPath, 32f, 512, rects);
        }

        private static void SliceWeaponSheet(SpriteDataProviderFactories factory, string assetPath)
        {
            // Khop 1-1 voi aren_weapons_single_32px.json (192x96, Unity Y duoi-len)
            List<SpriteRect> rects = new List<SpriteRect>
            {
                new SpriteRect { name = "wp_ancient_sword",    rect = new Rect(  0f, 64f, 32f, 32f), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.25f) },
                new SpriteRect { name = "wp_resonant_sword",   rect = new Rect( 32f, 64f, 32f, 32f), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.25f) },
                new SpriteRect { name = "wp_iron_broadsword",  rect = new Rect( 64f, 64f, 32f, 32f), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.25f) },
                new SpriteRect { name = "wp_wooden_practice",  rect = new Rect( 96f, 64f, 32f, 32f), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.25f) },
                new SpriteRect { name = "wp_wind_scimitar",    rect = new Rect(128f, 64f, 32f, 32f), alignment = SpriteAlignment.Custom, pivot = new Vector2(0.5f, 0.25f) },
                new SpriteRect { name = "fx_slash_silver",     rect = new Rect(  0f,  0f, 64f, 64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fx_slash_holy",       rect = new Rect( 64f,  0f, 64f, 64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) },
                new SpriteRect { name = "fx_parry_spark",      rect = new Rect(128f,  0f, 64f, 64f), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) }
            };

            ApplyMultipleSlice(factory, assetPath, 32f, 512, rects);
        }

        private static void ApplyMultipleSlice(SpriteDataProviderFactories factory, string assetPath, float ppu, int maxSize, List<SpriteRect> targetRects)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool needsReimport = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; needsReimport = true; }
            if (importer.spriteImportMode != SpriteImportMode.Multiple) { importer.spriteImportMode = SpriteImportMode.Multiple; needsReimport = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.001f) { importer.spritePixelsPerUnit = ppu; needsReimport = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; needsReimport = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; needsReimport = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; needsReimport = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; needsReimport = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; needsReimport = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; needsReimport = true; }
            if (importer.maxTextureSize < maxSize) { importer.maxTextureSize = maxSize; needsReimport = true; }

            TextureImporterSettings tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(tis);
                needsReimport = true;
            }

            if (needsReimport)
            {
                importer.SaveAndReimport();
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) return;
            }

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;
            dataProvider.InitSpriteEditorDataProvider();

            Dictionary<string, GUID> existingGuids = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] existing = dataProvider.GetSpriteRects();
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    if (!string.IsNullOrEmpty(existing[i].name) && !existingGuids.ContainsKey(existing[i].name))
                    {
                        existingGuids[existing[i].name] = existing[i].spriteID;
                    }
                }
            }

            for (int i = 0; i < targetRects.Count; i++)
            {
                SpriteRect sr = targetRects[i];
                if (!existingGuids.TryGetValue(sr.name, out GUID id) || id.Empty())
                {
                    id = GUID.Generate();
                }
                sr.spriteID = id;
                targetRects[i] = sr;
            }

            dataProvider.SetSpriteRects(targetRects.ToArray());

            ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameIdProvider != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(targetRects.Count);
                for (int i = 0; i < targetRects.Count; i++)
                {
                    pairs.Add(new SpriteNameFileIdPair(targetRects[i].name, targetRects[i].spriteID));
                }
                nameIdProvider.SetNameFileIdPairs(pairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static GameObject BuildPlayerArenPrefab()
        {
            EnsureFolderPath("Assets/_Game/Prefabs/Player");

            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(
                AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));

            GameObject root = new GameObject("Player_Aren");
            try
            {
                root.tag = "Player";
                // Ty le 0.50 tren sheet 96x96 PPU=32 -> mat do pixel 64 PPU khop 1:1 voi Tilemap 64px
                root.transform.localScale = new Vector3(0.50f, 0.50f, 1f);

                Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                CapsuleCollider2D footCol = root.AddComponent<CapsuleCollider2D>();
                footCol.direction = CapsuleDirection2D.Horizontal;
                footCol.offset = new Vector2(0f, 0.16f);
                footCol.size = new Vector2(0.68f, 0.34f);

                // SortingGroup dam bao toan bo bo phan Aren (Body/Boots/Armor/Hair/Weapon) Y-sort chung nhu mot nhan vat
                GameObject bodyParts = new GameObject("BodyParts");
                bodyParts.transform.SetParent(root.transform, false);
                SortingGroup sg = bodyParts.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Y_Sorted";
                sg.sortingOrder = 0;

                ArenHybridEquipment eq = root.AddComponent<ArenHybridEquipment>();
                eq.shadowSR = null; // Khong dung bong bau duc co dinh, dung ProjectedSpriteShadow thuc te
                eq.bodySR = CreatePartRenderer(bodyParts.transform, "Body", litMat, 2);
                eq.bootsSR = CreatePartRenderer(bodyParts.transform, "Boots", litMat, 3);
                eq.armorSR = CreatePartRenderer(bodyParts.transform, "Armor", litMat, 4);
                eq.hairSR = CreatePartRenderer(bodyParts.transform, "Hair", litMat, 5);
                eq.hatSR = CreatePartRenderer(bodyParts.transform, "Hat", litMat, 6, activeDefault: false);
                eq.weaponSR = CreatePartRenderer(bodyParts.transform, "Weapon", litMat, 7, activeDefault: false);
                eq.slashFxSR = CreatePartRenderer(bodyParts.transform, "SlashFX", litMat, 8, activeDefault: false);

                eq.bodyFrames48 = Load48OrderedSprites(BodySheetPath);
                eq.hairFrames48 = Load48OrderedSprites(HairSheetPath);
                eq.bootsFrames48 = Load48OrderedSprites(BootsSheetPath);
                eq.armorFrames48 = Load48OrderedSprites(ArmorSheetPath);

                // Bat buoc: CHUA gan model kiem luc khoi tao o Map 1A
                eq.equippedWeaponSprite = null;
                eq.equippedSlashFxSprite = null;
                eq.ApplyFrame(0, false);

                ProjectedSpriteShadow castShadow = eq.bodySR.gameObject.AddComponent<ProjectedSpriteShadow>();
                Material castMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Shadows/Mat_CastShadow_Map1A.mat");
                if (castMat != null)
                {
                    castShadow.Configure(castMat, 0f, "GroundDetail", 4, 1.0f, false, default, null, false);
                }

                ArenPlayerController controller = root.AddComponent<ArenPlayerController>();
                Sprite ancientSword = LoadNamedSprite(ArenWeaponSheetPath, "wp_ancient_sword");
                Sprite holySlash = LoadNamedSprite(ArenWeaponSheetPath, "fx_slash_holy");
                controller.ConfigureUnlockRewardSprites(ancientSword, holySlash);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static SpriteRenderer CreatePartRenderer(Transform parent, string name, Material mat, int sortingOrder, bool activeDefault = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingLayerName = "Y_Sorted";
            sr.sortingOrder = sortingOrder;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.enabled = activeDefault;
            return sr;
        }

        public static Sprite LoadNamedSprite(string sheetPath, string spriteName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            if (assets == null) return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite s && string.Equals(s.name, spriteName, StringComparison.Ordinal))
                {
                    return s;
                }
            }
            return null;
        }

        private static int CountSpritesAtPath(string sheetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            if (assets == null) return 0;
            int c = 0;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite) c++;
            }
            return c;
        }

        private static Sprite[] Load48OrderedSprites(string sheetPath)
        {
            string baseName = Path.GetFileNameWithoutExtension(sheetPath);
            Dictionary<string, Sprite> lookup = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            if (assets != null)
            {
                for (int i = 0; i < assets.Length; i++)
                {
                    if (assets[i] is Sprite s) lookup[s.name] = s;
                }
            }

            Sprite[] frames = new Sprite[48];
            for (int i = 0; i < 48; i++)
            {
                lookup.TryGetValue($"{baseName}_{i}", out frames[i]);
            }
            return frames;
        }

        private static void EnsureFolderPath(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
