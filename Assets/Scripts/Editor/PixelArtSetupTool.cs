using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS Pixel Art Setup & Aseprite JSON Auto-Slicer.
    /// - Tu dong nhan dien cac bo 64px/64x64/128x128 Chapter 1 (Map 1A Village, Map 1B Sword Glade, Map 1C Temple Gate + Anim Strips):
    ///   PPU = 64, Point, Uncompressed, No MipMaps, maxTextureSize >= Max(w, h).
    /// - Giu nguyen PPU = 32 cho EnvironmentFX (*_32px.png) va asset 32px khac.
    /// - Slice bang UnityEditor.U2D.Sprites (ISpriteEditorDataProvider + SpriteRect + GUID.Generate(), giu GUID cu khi re-run).
    /// - Luu Tile .asset cho Map 1A (MocKheVillage64), Map 1B (MocKheSwordGlade64) va Map 1C (MocKheTempleGate64).
    /// Menu: ThungLungVanMoc/1. Setup 64px && Slice JSON
    /// </summary>
    public static class PixelArtSetupTool
    {
        private const string ArtRoot = "Assets/Sprites";
        private const string Chapter1Folder = "Assets/Sprites/Environment/Chapter1";
        private const string MocKhe64TilesFolder = "Assets/Tilemaps/MocKheVillage64";
        private const string SwordGlade64TilesFolder = "Assets/Tilemaps/MocKheSwordGlade64";
        private const string TempleGate64TilesFolder = "Assets/Tilemaps/MocKheTempleGate64";
        private const string Chapter1AnimFolder = "Assets/Animations/Chapter1";
        private const string Chapter1PrefabFolder = "Assets/Prefabs/Chapter1";
        private const string MaterialsFolder = "Assets/Materials";
        private const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";
        private const string GraphicsSettingsPath = "ProjectSettings/GraphicsSettings.asset";
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private const float DefaultPPU = 32f;
        private const float Sheet64PPU = 64f;

        // Map 1B Animation Strips & Prefabs
        public const string SlimeSheetPath = "Assets/Sprites/Characters/Chapter1/chapter1_monster_forest_slime_64x64.png";
        public const string WolfSheetPath = "Assets/Sprites/Characters/Chapter1/chapter1_monster_corrupted_wolf_64x64.png";
        public const string SwordPullVfxSheetPath = "Assets/Sprites/Environment/Chapter1/chapter1_sword_pull_vfx_64x64.png";
        public const string SlimePrefabPath = "Assets/Prefabs/Chapter1/Monster_ForestSlime.prefab";
        public const string WolfPrefabPath = "Assets/Prefabs/Chapter1/Monster_CorruptedWolf.prefab";
        public const string SwordPullVfxPrefabPath = "Assets/Prefabs/Chapter1/VFX_SwordPull.prefab";

        // Map 1C Animation Strips & Prefabs
        public const string TeleportPortalVfxSheetPath = "Assets/Sprites/Environment/Chapter1/chapter1_teleport_portal_vfx_128x128.png";
        public const string TempleBrazierSheetPath = "Assets/Sprites/Environment/Chapter1/chapter1_temple_brazier_flame_64x64.png";
        public const string BossGuardianSheetPath = "Assets/Sprites/Characters/Chapter1/chapter1_boss_guardian_64x64.png";
        public const string TeleportPortalVfxPrefabPath = "Assets/Prefabs/Chapter1/VFX_TeleportPortal.prefab";
        public const string TempleBrazierPrefabPath = "Assets/Prefabs/Chapter1/Prop_TempleBrazier.prefab";
        public const string BossGuardianPrefabPath = "Assets/Prefabs/Chapter1/Boss_Guardian.prefab";

        private static readonly string[] JsonSliceFolders =
        {
            "Assets/Sprites/Environment/Chapter1",
            "Assets/Sprites/Characters/Chapter1",
            "Assets/Sprites/Environment/EnvironmentFX"
        };

        public static readonly string[] RequiredSortingLayers =
        {
            "Ground",
            "GroundDetail",
            "Water",
            "Props_Low",
            "Y_Sorted",
            "Props_High",
            "Canopy",
            "AtmosphereFX"
        };

        [MenuItem("ThungLungVanMoc/1. Setup 64px && Slice JSON", priority = 1)]
        public static void RunSetupAll()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Thung Lung Van Moc Setup", "Configuring 8 Sorting Layers & URP 2D Y-Sorting...", 0.1f);
                ConfigureSortingLayers();
                ConfigureYSorting();

                EditorUtility.DisplayProgressBar("Thung Lung Van Moc Setup", "Configuring Point import (PPU=64 for Chapter1 64px/strips / PPU=32 for EnvironmentFX)...", 0.25f);
                int configuredPngCount = ConfigureAllArtPngs();

                EditorUtility.DisplayProgressBar("Thung Lung Van Moc Setup", "Auto-slicing Chapter1 (Map 1A/1B/1C 64px + Anim Strips) & EnvironmentFX JSON sheets...", 0.50f);
                SliceAllJsonSheets(
                    out int jsonSheetCount,
                    out int jsonSpriteCount,
                    out string village64Path,
                    out int village64Slices,
                    out string swordGlade64Path,
                    out int swordGlade64Slices,
                    out string templeGate64Path,
                    out int templeGate64Slices);

                EditorUtility.DisplayProgressBar("Thung Lung Van Moc Setup", "Exporting Tile .asset files for Map 1A, 1B & 1C...", 0.72f);
                int exported1ATiles = 0;
                if (!string.IsNullOrEmpty(village64Path))
                {
                    exported1ATiles = ExportMocKhe64TileAssets(village64Path);
                }

                int exported1BTiles = 0;
                if (!string.IsNullOrEmpty(swordGlade64Path))
                {
                    exported1BTiles = ExportSwordGlade64TileAssets(swordGlade64Path);
                }

                int exported1CTiles = 0;
                if (!string.IsNullOrEmpty(templeGate64Path))
                {
                    exported1CTiles = ExportTempleGate64TileAssets(templeGate64Path);
                }

                EditorUtility.DisplayProgressBar("Thung Lung Van Moc Setup", "Generating Chapter 1 AnimationClips, AnimatorControllers & Prefabs...", 0.88f);
                BuildChapter1AnimationsAndPrefabs(out int clipCount, out int controllerCount, out int prefabCount);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log(
                    $"[PixelArtSetupTool] Hoan tat!\n" +
                    $"- Da cau hinh {configuredPngCount} file .png (PPU=64 cho cac sheet Chapter1 64px/strips, PPU=32 cho EnvironmentFX; Point, Uncompressed, No MipMaps).\n" +
                    $"- Cap nhat {RequiredSortingLayers.Length} Sorting Layers + Y-Sorting CustomAxis (0,1,0) tren Renderer2D.asset & GraphicsSettings.\n" +
                    $"- Slice JSON (Chapter1 + EnvironmentFX): {jsonSheetCount} sheet -> {jsonSpriteCount} sprites.\n" +
                    $"- Map 1A '{Path.GetFileName(village64Path ?? "N/A")}': {village64Slices} slices, {exported1ATiles} Tile .asset tai {MocKhe64TilesFolder}/.\n" +
                    $"- Map 1B '{Path.GetFileName(swordGlade64Path ?? "N/A")}': {swordGlade64Slices} slices, {exported1BTiles} Tile .asset tai {SwordGlade64TilesFolder}/.\n" +
                    $"- Map 1C '{Path.GetFileName(templeGate64Path ?? "N/A")}': {templeGate64Slices} slices, {exported1CTiles} Tile .asset tai {TempleGate64TilesFolder}/.\n" +
                    $"- Animation & Prefab Chapter 1: {clipCount} AnimationClips, {controllerCount} AnimatorControllers ({Chapter1AnimFolder}/), {prefabCount} Prefabs ({Chapter1PrefabFolder}/).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        public static string FindVillage64PngPath()
        {
            if (!Directory.Exists(Chapter1Folder)) return null;
            string[] matches = Directory.GetFiles(Chapter1Folder, "chapter1_moc_khe_village*.png", SearchOption.TopDirectoryOnly);
            if (matches.Length == 0) return null;
            Array.Sort(matches, StringComparer.OrdinalIgnoreCase);
            return NormalizeAssetPath(matches[0]);
        }

        public static string FindSwordGlade64PngPath()
        {
            if (!Directory.Exists(Chapter1Folder)) return null;
            string[] matches = Directory.GetFiles(Chapter1Folder, "chapter1_moc_khe_sword_glade*.png", SearchOption.TopDirectoryOnly);
            if (matches.Length == 0) return null;
            Array.Sort(matches, StringComparer.OrdinalIgnoreCase);
            return NormalizeAssetPath(matches[0]);
        }

        public static string FindTempleGate64PngPath()
        {
            if (!Directory.Exists(Chapter1Folder)) return null;
            string[] matches = Directory.GetFiles(Chapter1Folder, "chapter1_moc_khe_temple_gate*.png", SearchOption.TopDirectoryOnly);
            if (matches.Length == 0) return null;
            Array.Sort(matches, StringComparer.OrdinalIgnoreCase);
            return NormalizeAssetPath(matches[0]);
        }

        public static bool IsVillage64Sheet(string assetPath)
        {
            string fileName = Path.GetFileName(assetPath);
            if (string.IsNullOrEmpty(fileName)) return false;
            return fileName.StartsWith("chapter1_moc_khe_village", StringComparison.OrdinalIgnoreCase) &&
                   fileName.IndexOf("64", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsSwordGlade64Sheet(string assetPath)
        {
            string fileName = Path.GetFileName(assetPath);
            if (string.IsNullOrEmpty(fileName)) return false;
            return fileName.StartsWith("chapter1_moc_khe_sword_glade", StringComparison.OrdinalIgnoreCase) &&
                   fileName.IndexOf("64", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsTempleGate64Sheet(string assetPath)
        {
            string fileName = Path.GetFileName(assetPath);
            if (string.IsNullOrEmpty(fileName)) return false;
            return fileName.StartsWith("chapter1_moc_khe_temple_gate", StringComparison.OrdinalIgnoreCase) &&
                   fileName.IndexOf("64", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsFrameStrip64Sheet(string assetPath)
        {
            string fileName = Path.GetFileName(assetPath);
            if (string.IsNullOrEmpty(fileName)) return false;
            return string.Equals(fileName, "chapter1_monster_forest_slime_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "chapter1_monster_corrupted_wolf_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "chapter1_sword_pull_vfx_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "chapter1_teleport_portal_vfx_128x128.png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "chapter1_temple_brazier_flame_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fileName, "chapter1_boss_guardian_64x64.png", StringComparison.OrdinalIgnoreCase);
        }

        public static float GetTargetPpu(string assetPath)
        {
            if (IsVillage64Sheet(assetPath) || IsSwordGlade64Sheet(assetPath) || IsTempleGate64Sheet(assetPath) || IsFrameStrip64Sheet(assetPath))
            {
                return Sheet64PPU;
            }
            return DefaultPPU;
        }

        public static void ConfigureSortingLayers()
        {
            UnityEngine.Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogError($"[PixelArtSetupTool] Khong tim thay {TagManagerPath}.");
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty sortingLayersProp = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayersProp == null || !sortingLayersProp.isArray) return;

            Dictionary<string, uint> existingIds = new Dictionary<string, uint>(StringComparer.Ordinal);
            HashSet<uint> usedIds = new HashSet<uint> { 0u };
            List<(string name, uint id, bool locked)> extraCustomLayers = new List<(string, uint, bool)>();
            HashSet<string> requiredSet = new HashSet<string>(RequiredSortingLayers, StringComparer.Ordinal);

            for (int i = 0; i < sortingLayersProp.arraySize; i++)
            {
                SerializedProperty entry = sortingLayersProp.GetArrayElementAtIndex(i);
                string layerName = entry.FindPropertyRelative("name").stringValue;
                uint id = unchecked((uint)entry.FindPropertyRelative("uniqueID").longValue);
                bool locked = entry.FindPropertyRelative("locked").boolValue;

                if (!string.IsNullOrEmpty(layerName) && !existingIds.ContainsKey(layerName))
                {
                    existingIds[layerName] = id;
                    usedIds.Add(id);
                    if (!string.Equals(layerName, "Default", StringComparison.Ordinal) && !requiredSet.Contains(layerName))
                    {
                        extraCustomLayers.Add((layerName, id, locked));
                    }
                }
            }

            List<(string name, uint id, bool locked)> orderedLayers = new List<(string, uint, bool)>();
            orderedLayers.Add(("Default", 0u, false));

            foreach (string requiredName in RequiredSortingLayers)
            {
                if (!existingIds.TryGetValue(requiredName, out uint id) || id == 0u)
                {
                    id = GenerateDeterministicLayerId(requiredName, usedIds);
                    usedIds.Add(id);
                }
                orderedLayers.Add((requiredName, id, false));
            }

            foreach (var extra in extraCustomLayers)
            {
                orderedLayers.Add(extra);
            }

            sortingLayersProp.arraySize = orderedLayers.Count;
            for (int i = 0; i < orderedLayers.Count; i++)
            {
                SerializedProperty entry = sortingLayersProp.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("name").stringValue = orderedLayers[i].name;
                entry.FindPropertyRelative("uniqueID").longValue = orderedLayers[i].id;
                entry.FindPropertyRelative("locked").boolValue = orderedLayers[i].locked;
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tagManagerAssets[0]);
        }

        private static uint GenerateDeterministicLayerId(string layerName, HashSet<uint> usedIds)
        {
            uint hash = 2166136261u;
            for (int i = 0; i < layerName.Length; i++)
            {
                hash ^= layerName[i];
                hash *= 16777619u;
            }
            if (hash == 0u) hash = 1u;
            while (usedIds.Contains(hash))
            {
                hash++;
                if (hash == 0u) hash = 1u;
            }
            return hash;
        }

        public static void ConfigureYSorting()
        {
            UnityEngine.Object renderer2D = AssetDatabase.LoadMainAssetAtPath(Renderer2DPath);
            if (renderer2D != null)
            {
                SerializedObject so = new SerializedObject(renderer2D);
                SerializedProperty modeProp = so.FindProperty("m_TransparencySortMode");
                SerializedProperty axisProp = so.FindProperty("m_TransparencySortAxis");

                if (modeProp != null) modeProp.intValue = (int)TransparencySortMode.CustomAxis;
                if (axisProp != null) axisProp.vector3Value = new Vector3(0f, 1f, 0f);

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(renderer2D);
            }

            UnityEngine.Object[] graphicsAssets = AssetDatabase.LoadAllAssetsAtPath(GraphicsSettingsPath);
            if (graphicsAssets != null && graphicsAssets.Length > 0)
            {
                SerializedObject gso = new SerializedObject(graphicsAssets[0]);
                SerializedProperty modeProp = gso.FindProperty("m_TransparencySortMode");
                SerializedProperty axisProp = gso.FindProperty("m_TransparencySortAxis");

                if (modeProp != null) modeProp.intValue = (int)TransparencySortMode.CustomAxis;
                if (axisProp != null) axisProp.vector3Value = new Vector3(0f, 1f, 0f);

                gso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(graphicsAssets[0]);
            }
        }

        private static int ConfigureAllArtPngs()
        {
            if (!Directory.Exists(ArtRoot)) return 0;

            string[] pngFiles = Directory.GetFiles(ArtRoot, "*.png", SearchOption.AllDirectories);
            int count = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < pngFiles.Length; i++)
                {
                    string assetPath = NormalizeAssetPath(pngFiles[i]);
                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;

                    float targetPpu = GetTargetPpu(assetPath);
                    bool changed = ApplyPixelArtImportSettings(importer, assetPath, targetPpu);
                    if (changed)
                    {
                        importer.SaveAndReimport();
                    }
                    count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            return count;
        }

        private static bool ApplyPixelArtImportSettings(TextureImporter importer, string assetPath, float targetPpu)
        {
            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.0001f)
            {
                importer.spritePixelsPerUnit = targetPpu;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }

            if (importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                changed = true;
            }

            int requiredMaxSize = GetRequiredMaxTextureSize(assetPath);
            if (IsFrameStrip64Sheet(assetPath))
            {
                if (importer.maxTextureSize != requiredMaxSize)
                {
                    importer.maxTextureSize = requiredMaxSize;
                    changed = true;
                }
            }
            else if (importer.maxTextureSize < requiredMaxSize)
            {
                importer.maxTextureSize = requiredMaxSize;
                changed = true;
            }

            TextureImporterSettings tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            if (tis.spriteMeshType != SpriteMeshType.FullRect)
            {
                tis.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(tis);
                changed = true;
            }

            return changed;
        }

        private static int GetRequiredMaxTextureSize(string assetPath)
        {
            // Doc chieu rong/cao that tu header PNG IHDR (bytes 16..23) de tuyet doi khong nen mo pixel
            try
            {
                if (File.Exists(assetPath))
                {
                    using (FileStream fs = new FileStream(assetPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        if (fs.Length >= 24)
                        {
                            byte[] header = new byte[24];
                            fs.Read(header, 0, 24);
                            int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                            int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                            int maxDim = Mathf.Max(width, height);
                            if (maxDim > 8192) return 16384;
                            if (maxDim > 4096) return 8192;
                            if (maxDim > 2048) return 4096;
                            if (IsFrameStrip64Sheet(assetPath) && maxDim <= 1024) return 1024;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Fallback an toan
            }
            return IsFrameStrip64Sheet(assetPath) ? 1024 : 2048;
        }

        #region MocKheVillage64 Tile Export

        public static int ExportMocKhe64TileAssets(string village64PngPath)
        {
            if (string.IsNullOrEmpty(village64PngPath) || !File.Exists(village64PngPath)) return 0;

            EnsureFolderPath(MocKhe64TilesFolder);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(village64PngPath);
            if (subAssets == null) return 0;

            int exported = 0;
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (!(subAssets[i] is Sprite sprite)) continue;
                if (!IsTileable64Sprite(sprite.name)) continue;

                string tileAssetPath = $"{MocKhe64TilesFolder}/Tile_{sprite.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = $"Tile_{sprite.name}";
                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.Grid;
                    AssetDatabase.CreateAsset(tile, tileAssetPath);
                }
                else if (tile.sprite != sprite)
                {
                    tile.sprite = sprite;
                    EditorUtility.SetDirty(tile);
                }
                exported++;
            }

            return exported;
        }

        private static bool IsTileable64Sprite(string spriteName)
        {
            return spriteName.StartsWith("meadow_grass_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("dirt_road_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("plaza_cobble_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("cliff_earth_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("river_modular_", StringComparison.Ordinal);
        }

        public static int ExportSwordGlade64TileAssets(string swordGlade64PngPath)
        {
            if (string.IsNullOrEmpty(swordGlade64PngPath) || !File.Exists(swordGlade64PngPath)) return 0;

            EnsureFolderPath(SwordGlade64TilesFolder);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(swordGlade64PngPath);
            if (subAssets == null) return 0;

            int exported = 0;
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (!(subAssets[i] is Sprite sprite)) continue;
                if (!IsTileableSwordGlade64Sprite(sprite.name)) continue;

                string tileAssetPath = $"{SwordGlade64TilesFolder}/Tile_{sprite.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = $"Tile_{sprite.name}";
                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.Grid;
                    AssetDatabase.CreateAsset(tile, tileAssetPath);
                }
                else if (tile.sprite != sprite)
                {
                    tile.sprite = sprite;
                    EditorUtility.SetDirty(tile);
                }
                exported++;
            }

            return exported;
        }

        private static bool IsTileableSwordGlade64Sprite(string spriteName)
        {
            return spriteName.StartsWith("glade_grass_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("glade_mud_patch_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("glade_road_winding_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("shrine_floor_ruined_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("cliff_glade_tall_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("cliff_earth_low_", StringComparison.Ordinal) ||
                   string.Equals(spriteName, "glade_pebble_turf", StringComparison.Ordinal) ||
                   string.Equals(spriteName, "glade_green_blend_N", StringComparison.Ordinal);
        }

        public static int ExportTempleGate64TileAssets(string templeGate64PngPath)
        {
            if (string.IsNullOrEmpty(templeGate64PngPath) || !File.Exists(templeGate64PngPath)) return 0;

            EnsureFolderPath(TempleGate64TilesFolder);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(templeGate64PngPath);
            if (subAssets == null) return 0;

            int exported = 0;
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (!(subAssets[i] is Sprite sprite)) continue;
                if (!IsTileableTempleGate64Sprite(sprite.name)) continue;

                string tileAssetPath = $"{TempleGate64TilesFolder}/Tile_{sprite.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = $"Tile_{sprite.name}";
                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.Grid;
                    AssetDatabase.CreateAsset(tile, tileAssetPath);
                }
                else if (tile.sprite != sprite)
                {
                    tile.sprite = sprite;
                    EditorUtility.SetDirty(tile);
                }
                exported++;
            }

            return exported;
        }

        private static bool IsTileableTempleGate64Sprite(string spriteName)
        {
            return spriteName.StartsWith("blight_soil_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("blight_mud_patch_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("cobble_path_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("floor_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("cliff_corrupted_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("courtyard_wall_", StringComparison.Ordinal) ||
                   spriteName.StartsWith("courtyard_gate_", StringComparison.Ordinal);
        }

        private static void EnsureFolderPath(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        #endregion

        #region JSON Slicing (Chapter1 & EnvironmentFX)

        private static void SliceAllJsonSheets(
            out int slicedSheetCount,
            out int totalSpriteCount,
            out string village64Path,
            out int village64SliceCount,
            out string swordGlade64Path,
            out int swordGlade64SliceCount,
            out string templeGate64Path,
            out int templeGate64SliceCount)
        {
            slicedSheetCount = 0;
            totalSpriteCount = 0;
            village64Path = null;
            village64SliceCount = 0;
            swordGlade64Path = null;
            swordGlade64SliceCount = 0;
            templeGate64Path = null;
            templeGate64SliceCount = 0;

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();

            foreach (string folder in JsonSliceFolders)
            {
                if (!Directory.Exists(folder)) continue;

                string[] jsonFiles = Directory.GetFiles(folder, "*.json", SearchOption.TopDirectoryOnly);
                Array.Sort(jsonFiles, StringComparer.OrdinalIgnoreCase);

                foreach (string jsonFile in jsonFiles)
                {
                    string pngFile = Path.ChangeExtension(jsonFile, ".png");
                    if (!File.Exists(pngFile)) continue;

                    string pngAssetPath = NormalizeAssetPath(pngFile);
                    int count = SliceSheetFromJson(factory, pngAssetPath, jsonFile);
                    if (count > 0)
                    {
                        slicedSheetCount++;
                        totalSpriteCount += count;

                        if (IsVillage64Sheet(pngAssetPath))
                        {
                            village64Path = pngAssetPath;
                            village64SliceCount = count;
                        }
                        else if (IsSwordGlade64Sheet(pngAssetPath))
                        {
                            swordGlade64Path = pngAssetPath;
                            swordGlade64SliceCount = count;
                        }
                        else if (IsTempleGate64Sheet(pngAssetPath))
                        {
                            templeGate64Path = pngAssetPath;
                            templeGate64SliceCount = count;
                        }
                    }
                }
            }
        }

        private static int SliceSheetFromJson(SpriteDataProviderFactories factory, string pngAssetPath, string jsonFilePath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(pngAssetPath) as TextureImporter;
            if (importer == null) return 0;

            string jsonText = File.ReadAllText(jsonFilePath, Encoding.UTF8);
            Dictionary<string, object> rootDict = MiniJson.Deserialize(jsonText) as Dictionary<string, object>;
            if (rootDict == null) return 0;

            List<SliceEntry> entries = ExtractSliceEntries(rootDict, out int jsonTexW, out int jsonTexH);
            if (entries.Count == 0) return 0;

            float targetPpu = GetTargetPpu(pngAssetPath);
            bool needsPreReimport = ApplyPixelArtImportSettings(importer, pngAssetPath, targetPpu);
            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                needsPreReimport = true;
            }
            if (needsPreReimport)
            {
                importer.SaveAndReimport();
                importer = AssetImporter.GetAtPath(pngAssetPath) as TextureImporter;
                if (importer == null) return 0;
            }

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return 0;
            dataProvider.InitSpriteEditorDataProvider();

            int texW = jsonTexW;
            int texH = jsonTexH;
            ITextureDataProvider texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            if (texProvider != null)
            {
                texProvider.GetTextureActualWidthAndHeight(out int actualW, out int actualH);
                if (actualW > 0 && actualH > 0)
                {
                    texW = actualW;
                    texH = actualH;
                }
            }
            if (texW <= 0 || texH <= 0) return 0;

            Dictionary<string, GUID> existingIdsByName = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] existingRects = dataProvider.GetSpriteRects();
            if (existingRects != null)
            {
                for (int i = 0; i < existingRects.Length; i++)
                {
                    if (!string.IsNullOrEmpty(existingRects[i].name) && !existingIdsByName.ContainsKey(existingRects[i].name))
                    {
                        existingIdsByName[existingRects[i].name] = existingRects[i].spriteID;
                    }
                }
            }

            List<SpriteRect> spriteRects = new List<SpriteRect>(entries.Count);
            HashSet<string> usedNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (SliceEntry entry in entries)
            {
                if (entry.w <= 0 || entry.h <= 0) continue;

                float unityX = entry.x;
                float unityY = texH - (entry.y + entry.h);
                if (unityX < 0f || unityY < 0f || unityX + entry.w > texW || unityY + entry.h > texH) continue;

                string uniqueName = entry.name;
                int dupIndex = 1;
                while (!usedNames.Add(uniqueName))
                {
                    uniqueName = $"{entry.name}_{dupIndex++}";
                }

                if (!existingIdsByName.TryGetValue(uniqueName, out GUID spriteGuid) || spriteGuid.Empty())
                {
                    spriteGuid = GUID.Generate();
                }

                GetRecommendedPivot(uniqueName, pngAssetPath, out SpriteAlignment alignment, out Vector2 pivot);

                spriteRects.Add(new SpriteRect
                {
                    name = uniqueName,
                    spriteID = spriteGuid,
                    rect = new Rect(unityX, unityY, entry.w, entry.h),
                    alignment = alignment,
                    pivot = pivot,
                    border = Vector4.zero
                });
            }

            dataProvider.SetSpriteRects(spriteRects.ToArray());

            ISpriteNameFileIdDataProvider nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(spriteRects.Count);
                for (int i = 0; i < spriteRects.Count; i++)
                {
                    pairs.Add(new SpriteNameFileIdPair(spriteRects[i].name, spriteRects[i].spriteID));
                }
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();

            Debug.Log($"[PixelArtSetupTool] Sliced '{Path.GetFileName(pngAssetPath)}' ({texW}x{texH}, PPU={targetPpu}, maxTextureSize={importer.maxTextureSize}): {spriteRects.Count} sprites.");
            return spriteRects.Count;
        }

        private static void GetRecommendedPivot(string spriteName, string pngAssetPath, out SpriteAlignment alignment, out Vector2 pivot)
        {
            string lower = spriteName.ToLowerInvariant();
            string fileName = Path.GetFileName(pngAssetPath) ?? string.Empty;

            // A. Cac sheet Animation Frame-Strip (64x64 & 128x128)
            if (string.Equals(fileName, "chapter1_sword_pull_vfx_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "chapter1_teleport_portal_vfx_128x128.png", StringComparison.OrdinalIgnoreCase))
            {
                alignment = SpriteAlignment.Center;
                pivot = new Vector2(0.5f, 0.5f);
                return;
            }
            if (string.Equals(fileName, "chapter1_monster_forest_slime_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "chapter1_monster_corrupted_wolf_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "chapter1_temple_brazier_flame_64x64.png", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "chapter1_boss_guardian_64x64.png", StringComparison.OrdinalIgnoreCase))
            {
                alignment = SpriteAlignment.BottomCenter;
                pivot = new Vector2(0.5f, 0.0f);
                return;
            }

            // B. Sheet Map 1C Temple Gate 64px (chapter1_moc_khe_temple_gate_64px.png)
            if (IsTempleGate64Sheet(pngAssetPath))
            {
                if (lower.StartsWith("blight_soil_") ||
                    lower.StartsWith("blight_mud_patch_") ||
                    lower.StartsWith("cobble_path_") ||
                    lower.StartsWith("floor_") ||
                    lower.StartsWith("cliff_corrupted_") ||
                    lower == "cliff_stair_slate_2x2" ||
                    lower.StartsWith("courtyard_wall_") ||
                    lower.StartsWith("courtyard_gate_") ||
                    lower == "dark_pond_blight_3x3" ||
                    lower.StartsWith("teleport_dais_") ||
                    lower == "portal_rune_glow_overlay" ||
                    lower.StartsWith("void_roots_") ||
                    lower.StartsWith("canopy_void_") ||
                    lower.StartsWith("mist_cloud_wisp_") ||
                    lower.StartsWith("fx_teleport_"))
                {
                    alignment = SpriteAlignment.Center;
                    pivot = new Vector2(0.5f, 0.5f);
                    return;
                }

                // gate_chapter2_*, gate_south_ruined_entry_64, pillar_temple_ruined_*, statue_guardian_*,
                // statue_pedestal_empty_64, brazier_stone_*, dead_tree_*, tree_birch_corrupted_pink_2x2,
                // crystal_cluster_*, thorn_bramble_*, stump_blighted, bush_withered, mushroom_void_glow,
                // rock_void_veined, rubble_temple_blocks, reeds_dead, prop_mira_backpack_64, prop_journal_page_64
                alignment = SpriteAlignment.BottomCenter;
                pivot = new Vector2(0.5f, 0.0f);
                return;
            }

            // C. Sheet Map 1B Sword Glade 64px (chapter1_moc_khe_sword_glade_64px.png) - GIU NGUYEN 100%
            if (IsSwordGlade64Sheet(pngAssetPath))
            {
                if (lower.StartsWith("glade_grass_") ||
                    lower.StartsWith("glade_mud_patch_") ||
                    lower.StartsWith("glade_road_winding_") ||
                    lower.StartsWith("shrine_floor_ruined_") ||
                    lower.StartsWith("cliff_glade_tall_") ||
                    lower.StartsWith("cliff_earth_low_") ||
                    lower == "glade_pebble_turf" ||
                    lower == "glade_green_blend_n" ||
                    lower.StartsWith("canopy_"))
                {
                    alignment = SpriteAlignment.Center;
                    pivot = new Vector2(0.5f, 0.5f);
                    return;
                }

                alignment = SpriteAlignment.BottomCenter;
                pivot = new Vector2(0.5f, 0.0f);
                return;
            }

            // D. Map 1A Village 64px & EnvironmentFX (da don nhanh 32px cu da xoa)
            if (lower.StartsWith("meadow_grass_") ||
                lower.StartsWith("dirt_road_") ||
                lower.StartsWith("plaza_cobble_") ||
                lower.StartsWith("cliff_earth_") ||
                lower.StartsWith("river_modular_") ||
                lower.StartsWith("waterfall_") ||
                lower.StartsWith("lake_") ||
                lower.StartsWith("bridge_") ||
                lower.StartsWith("stair_") ||
                lower.StartsWith("crops_") ||
                lower.StartsWith("fx_") ||
                lower.StartsWith("shadow_") ||
                lower.StartsWith("canopy_") ||
                lower.StartsWith("sunbeam_") ||
                lower.StartsWith("sunlight_") ||
                lower.StartsWith("light_glow_") ||
                lower.StartsWith("void_fog_"))
            {
                alignment = SpriteAlignment.Center;
                pivot = new Vector2(0.5f, 0.5f);
                return;
            }

            alignment = SpriteAlignment.BottomCenter;
            pivot = new Vector2(0.5f, 0.0f);
        }

        #region Chapter 1 Frame-Strip Animations & Prefabs

        private struct FrameEntry
        {
            public int index;
            public string spriteName;
            public int durationMs;
        }

        private struct FrameTagEntry
        {
            public string name;
            public int from;
            public int to;
        }

        public static void BuildChapter1AnimationsAndPrefabs(out int totalClips, out int totalControllers, out int totalPrefabs)
        {
            totalClips = 0;
            totalControllers = 0;
            totalPrefabs = 0;

            EnsureFolderPath(Chapter1AnimFolder);
            EnsureFolderPath(Chapter1PrefabFolder);

            BuildAnimatedEntityFromStrip(
                SlimeSheetPath,
                "ForestSlime",
                SlimePrefabPath,
                "Y_Sorted",
                0,
                usePivotSortPoint: true,
                addFootCollider: true,
                colliderRadius: 0.28f,
                colliderOffset: new Vector2(0f, 0.20f),
                defaultStateName: "idle",
                overrideMaterial: null,
                ref totalClips,
                ref totalControllers,
                ref totalPrefabs);

            BuildAnimatedEntityFromStrip(
                WolfSheetPath,
                "CorruptedWolf",
                WolfPrefabPath,
                "Y_Sorted",
                0,
                usePivotSortPoint: true,
                addFootCollider: true,
                colliderRadius: 0.34f,
                colliderOffset: new Vector2(0f, 0.24f),
                defaultStateName: "idle",
                overrideMaterial: null,
                ref totalClips,
                ref totalControllers,
                ref totalPrefabs);

            BuildAnimatedEntityFromStrip(
                SwordPullVfxSheetPath,
                "SwordPullVFX",
                SwordPullVfxPrefabPath,
                "AtmosphereFX",
                15,
                usePivotSortPoint: false,
                addFootCollider: false,
                colliderRadius: 0f,
                colliderOffset: Vector2.zero,
                defaultStateName: "beacon_idle",
                overrideMaterial: null,
                ref totalClips,
                ref totalControllers,
                ref totalPrefabs);

            // Map 1C Animation Strips & Prefabs
            Material spriteUnlitMat = GetOrCreateSpriteUnlitMaterial();

            BuildAnimatedEntityFromStrip(
                TeleportPortalVfxSheetPath,
                "TeleportPortalVFX",
                TeleportPortalVfxPrefabPath,
                "AtmosphereFX",
                15,
                usePivotSortPoint: false,
                addFootCollider: false,
                colliderRadius: 0f,
                colliderOffset: Vector2.zero,
                defaultStateName: "dormant_pulse",
                overrideMaterial: spriteUnlitMat,
                ref totalClips,
                ref totalControllers,
                ref totalPrefabs);

            BuildAnimatedEntityFromStrip(
                TempleBrazierSheetPath,
                "TempleBrazier",
                TempleBrazierPrefabPath,
                "Y_Sorted",
                0,
                usePivotSortPoint: true,
                addFootCollider: true,
                colliderRadius: 0.30f,
                colliderOffset: new Vector2(0f, 0.24f),
                defaultStateName: "void_flame",
                overrideMaterial: null,
                ref totalClips,
                ref totalControllers,
                ref totalPrefabs);

            BuildAnimatedEntityFromStrip(
                BossGuardianSheetPath,
                "BossGuardian",
                BossGuardianPrefabPath,
                "Y_Sorted",
                0,
                usePivotSortPoint: true,
                addFootCollider: true,
                colliderRadius: 0.42f,
                colliderOffset: new Vector2(0f, 0.28f),
                defaultStateName: "idle",
                overrideMaterial: null,
                ref totalClips,
                ref totalControllers,
                ref totalPrefabs);
        }

        public static Material GetOrCreateSpriteUnlitMaterial()
        {
            const string builtInUrpUnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
            Material builtIn = AssetDatabase.LoadAssetAtPath<Material>(builtInUrpUnlitPath);
            if (builtIn != null) return builtIn;

            EnsureFolderPath(MaterialsFolder);
            string customPath = $"{MaterialsFolder}/Sprite-Unlit-Default.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(customPath);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            mat = new Material(shader);
            mat.name = "Sprite-Unlit-Default";
            AssetDatabase.CreateAsset(mat, customPath);
            return mat;
        }

        private static void BuildAnimatedEntityFromStrip(
            string pngAssetPath,
            string assetPrefix,
            string prefabPath,
            string sortingLayerName,
            int sortingOrder,
            bool usePivotSortPoint,
            bool addFootCollider,
            float colliderRadius,
            Vector2 colliderOffset,
            string defaultStateName,
            Material overrideMaterial,
            ref int totalClips,
            ref int totalControllers,
            ref int totalPrefabs)
        {
            string jsonPath = Path.ChangeExtension(pngAssetPath, ".json");
            if (!File.Exists(pngAssetPath) || !File.Exists(jsonPath)) return;

            string jsonText = File.ReadAllText(jsonPath, Encoding.UTF8);
            Dictionary<string, object> rootDict = MiniJson.Deserialize(jsonText) as Dictionary<string, object>;
            if (rootDict == null) return;

            List<FrameEntry> frames = ExtractOrderedFrames(rootDict);
            List<FrameTagEntry> tags = ExtractFrameTags(rootDict);
            if (frames.Count == 0 || tags.Count == 0) return;

            Dictionary<string, Sprite> spritesByName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(pngAssetPath);
            if (subAssets != null)
            {
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is Sprite s && !spritesByName.ContainsKey(s.name))
                    {
                        spritesByName[s.name] = s;
                    }
                }
            }

            List<Sprite> orderedSprites = new List<Sprite>(frames.Count);
            List<float> orderedDurationsSec = new List<float>(frames.Count);
            for (int i = 0; i < frames.Count; i++)
            {
                spritesByName.TryGetValue(frames[i].spriteName, out Sprite sp);
                orderedSprites.Add(sp);
                orderedDurationsSec.Add(Mathf.Max(0.016f, frames[i].durationMs / 1000f));
            }

            if (orderedSprites.Count == 0 || orderedSprites[0] == null) return;

            // Tao/cap nhat AnimatorController
            string controllerPath = $"{Chapter1AnimFolder}/{assetPrefix}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;
            AnimatorState defaultState = null;

            foreach (FrameTagEntry tag in tags)
            {
                int from = Mathf.Clamp(tag.from, 0, orderedSprites.Count - 1);
                int to = Mathf.Clamp(tag.to, from, orderedSprites.Count - 1);
                bool shouldLoop = ShouldLoopTag(tag.name);

                string clipPath = $"{Chapter1AnimFolder}/{assetPrefix}_{tag.name}.anim";
                AnimationClip clip = CreateOrUpdateSpriteAnimationClip(clipPath, orderedSprites, orderedDurationsSec, from, to, shouldLoop);
                totalClips++;

                AnimatorState state = rootSm.AddState(tag.name);
                state.motion = clip;
                if (string.Equals(tag.name, defaultStateName, StringComparison.OrdinalIgnoreCase) || defaultState == null)
                {
                    defaultState = state;
                }
            }

            if (defaultState != null)
            {
                rootSm.defaultState = defaultState;
            }
            EditorUtility.SetDirty(controller);
            totalControllers++;

            // Tao/cap nhat Prefab
            GameObject tempGo = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                SpriteRenderer sr = tempGo.AddComponent<SpriteRenderer>();
                sr.sprite = orderedSprites[0];
                sr.sortingLayerName = sortingLayerName;
                sr.sortingOrder = sortingOrder;
                sr.spriteSortPoint = usePivotSortPoint ? SpriteSortPoint.Pivot : SpriteSortPoint.Center;
                if (overrideMaterial != null)
                {
                    sr.sharedMaterial = overrideMaterial;
                }

                Animator anim = tempGo.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;

                if (addFootCollider)
                {
                    CircleCollider2D col = tempGo.AddComponent<CircleCollider2D>();
                    col.isTrigger = false;
                    col.radius = colliderRadius;
                    col.offset = colliderOffset;
                }

                PrefabUtility.SaveAsPrefabAsset(tempGo, prefabPath);
                totalPrefabs++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGo);
            }
        }

        private static bool ShouldLoopTag(string tagName)
        {
            string lower = (tagName ?? string.Empty).ToLowerInvariant();
            return lower == "idle" ||
                   lower == "move" ||
                   lower == "run" ||
                   lower == "beacon_idle" ||
                   lower == "dormant_pulse" ||
                   lower == "activating_vortex" ||
                   lower == "void_flame" ||
                   lower == "purified_flame";
        }

        private static AnimationClip CreateOrUpdateSpriteAnimationClip(
            string clipPath,
            List<Sprite> sprites,
            List<float> durationsSec,
            int from,
            int to,
            bool loopTime)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = (clip == null);
            if (isNew)
            {
                clip = new AnimationClip();
            }
            else
            {
                clip.ClearCurves();
            }

            clip.frameRate = 60f;

            List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
            float currentTime = 0f;
            for (int i = from; i <= to; i++)
            {
                if (sprites[i] == null) continue;
                keys.Add(new ObjectReferenceKeyframe
                {
                    time = currentTime,
                    value = sprites[i]
                });
                currentTime += durationsSec[i];
            }

            // Giu frame cuoi tron ven duration cua no truoc khi ket thuc/lap lai
            if (keys.Count > 0)
            {
                float endHoldTime = Mathf.Max(currentTime - (1f / clip.frameRate), keys[keys.Count - 1].time + (1f / clip.frameRate));
                keys.Add(new ObjectReferenceKeyframe
                {
                    time = endHoldTime,
                    value = keys[keys.Count - 1].value
                });
            }

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loopTime;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }
            return clip;
        }

        private static List<FrameEntry> ExtractOrderedFrames(Dictionary<string, object> root)
        {
            List<FrameEntry> result = new List<FrameEntry>();
            if (!root.TryGetValue("frames", out object framesObj)) return result;

            int fallbackIndex = 0;
            if (framesObj is Dictionary<string, object> framesDict)
            {
                foreach (KeyValuePair<string, object> kvp in framesDict)
                {
                    Dictionary<string, object> entry = kvp.Value as Dictionary<string, object>;
                    if (entry == null) continue;
                    string cleanName = NormalizeFrameSpriteName(kvp.Key);
                    int dur = GetInt(entry, "duration");
                    if (dur <= 0) dur = 100;
                    int idx = ParseTrailingFrameIndex(cleanName, fallbackIndex++);
                    result.Add(new FrameEntry { index = idx, spriteName = cleanName, durationMs = dur });
                }
            }
            else if (framesObj is List<object> framesList)
            {
                for (int i = 0; i < framesList.Count; i++)
                {
                    Dictionary<string, object> entry = framesList[i] as Dictionary<string, object>;
                    if (entry == null) continue;
                    string raw = GetString(entry, "filename");
                    string cleanName = string.IsNullOrEmpty(raw) ? $"frame_{i}" : NormalizeFrameSpriteName(raw);
                    int dur = GetInt(entry, "duration");
                    if (dur <= 0) dur = 100;
                    result.Add(new FrameEntry { index = i, spriteName = cleanName, durationMs = dur });
                }
            }

            result.Sort((a, b) => a.index.CompareTo(b.index));
            return result;
        }

        private static List<FrameTagEntry> ExtractFrameTags(Dictionary<string, object> root)
        {
            List<FrameTagEntry> result = new List<FrameTagEntry>();
            Dictionary<string, object> meta = GetDict(root, "meta");
            List<object> tags = GetList(meta, "frameTags");
            if (tags == null) return result;

            for (int i = 0; i < tags.Count; i++)
            {
                Dictionary<string, object> tagObj = tags[i] as Dictionary<string, object>;
                if (tagObj == null) continue;
                string name = GetString(tagObj, "name");
                if (string.IsNullOrEmpty(name)) continue;
                result.Add(new FrameTagEntry
                {
                    name = name,
                    from = GetInt(tagObj, "from"),
                    to = GetInt(tagObj, "to")
                });
            }
            return result;
        }

        private static int ParseTrailingFrameIndex(string cleanName, int fallback)
        {
            int lastUnderscore = cleanName.LastIndexOf('_');
            if (lastUnderscore >= 0 && lastUnderscore + 1 < cleanName.Length)
            {
                if (int.TryParse(cleanName.Substring(lastUnderscore + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    return parsed;
                }
            }
            return fallback;
        }

        #endregion

        private struct SliceEntry
        {
            public string name;
            public int x;
            public int y;
            public int w;
            public int h;
        }

        private static List<SliceEntry> ExtractSliceEntries(Dictionary<string, object> root, out int metaW, out int metaH)
        {
            List<SliceEntry> result = new List<SliceEntry>();
            metaW = 0;
            metaH = 0;

            Dictionary<string, object> meta = GetDict(root, "meta");
            if (meta != null)
            {
                Dictionary<string, object> size = GetDict(meta, "size");
                if (size != null)
                {
                    metaW = GetInt(size, "w");
                    metaH = GetInt(size, "h");
                }

                List<object> slices = GetList(meta, "slices");
                if (slices != null && slices.Count > 0)
                {
                    for (int i = 0; i < slices.Count; i++)
                    {
                        Dictionary<string, object> sliceObj = slices[i] as Dictionary<string, object>;
                        if (sliceObj == null) continue;

                        string sliceName = GetString(sliceObj, "name");
                        List<object> keys = GetList(sliceObj, "keys");
                        if (string.IsNullOrEmpty(sliceName) || keys == null || keys.Count == 0) continue;

                        Dictionary<string, object> firstKey = keys[0] as Dictionary<string, object>;
                        Dictionary<string, object> bounds = GetDict(firstKey, "bounds");
                        if (bounds == null) continue;

                        result.Add(new SliceEntry
                        {
                            name = sliceName,
                            x = GetInt(bounds, "x"),
                            y = GetInt(bounds, "y"),
                            w = GetInt(bounds, "w"),
                            h = GetInt(bounds, "h")
                        });
                    }
                    return result;
                }
            }

            if (root.TryGetValue("frames", out object framesObj))
            {
                if (framesObj is Dictionary<string, object> framesDict)
                {
                    foreach (KeyValuePair<string, object> kvp in framesDict)
                    {
                        Dictionary<string, object> frameEntry = kvp.Value as Dictionary<string, object>;
                        Dictionary<string, object> frameRect = GetDict(frameEntry, "frame");
                        if (frameRect == null) continue;

                        result.Add(new SliceEntry
                        {
                            name = NormalizeFrameSpriteName(kvp.Key),
                            x = GetInt(frameRect, "x"),
                            y = GetInt(frameRect, "y"),
                            w = GetInt(frameRect, "w"),
                            h = GetInt(frameRect, "h")
                        });
                    }
                }
                else if (framesObj is List<object> framesList)
                {
                    for (int i = 0; i < framesList.Count; i++)
                    {
                        Dictionary<string, object> frameEntry = framesList[i] as Dictionary<string, object>;
                        Dictionary<string, object> frameRect = GetDict(frameEntry, "frame");
                        if (frameRect == null) continue;

                        string rawName = GetString(frameEntry, "filename");
                        if (string.IsNullOrEmpty(rawName)) rawName = $"frame_{i}";

                        result.Add(new SliceEntry
                        {
                            name = NormalizeFrameSpriteName(rawName),
                            x = GetInt(frameRect, "x"),
                            y = GetInt(frameRect, "y"),
                            w = GetInt(frameRect, "w"),
                            h = GetInt(frameRect, "h")
                        });
                    }
                }
            }

            return result;
        }

        private static string NormalizeFrameSpriteName(string rawName)
        {
            string clean = rawName.Trim();
            if (clean.EndsWith(".aseprite", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 9);
            else if (clean.EndsWith(".ase", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 4);
            else if (clean.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 4);

            return clean.Replace(' ', '_');
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> dict, string key)
        {
            if (dict != null && dict.TryGetValue(key, out object val))
                return val as Dictionary<string, object>;
            return null;
        }

        private static List<object> GetList(Dictionary<string, object> dict, string key)
        {
            if (dict != null && dict.TryGetValue(key, out object val))
                return val as List<object>;
            return null;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            if (dict != null && dict.TryGetValue(key, out object val) && val != null)
                return Convert.ToString(val, CultureInfo.InvariantCulture);
            return string.Empty;
        }

        private static int GetInt(Dictionary<string, object> dict, string key)
        {
            if (dict != null && dict.TryGetValue(key, out object val) && val != null)
            {
                if (val is long l) return (int)l;
                if (val is double d) return Mathf.RoundToInt((float)d);
                if (int.TryParse(Convert.ToString(val, CultureInfo.InvariantCulture), out int parsed))
                    return parsed;
            }
            return 0;
        }

        private static string NormalizeAssetPath(string path)
        {
            return path.Replace('\\', '/');
        }

        private static class MiniJson
        {
            public static object Deserialize(string json)
            {
                if (string.IsNullOrEmpty(json)) return null;
                int index = 0;
                return ParseValue(json, ref index);
            }

            private static object ParseValue(string s, ref int i)
            {
                SkipWhitespace(s, ref i);
                if (i >= s.Length) return null;

                char c = s[i];
                if (c == '{') return ParseObject(s, ref i);
                if (c == '[') return ParseArray(s, ref i);
                if (c == '"') return ParseString(s, ref i);
                if (c == 't' && MatchKeyword(s, ref i, "true")) return true;
                if (c == 'f' && MatchKeyword(s, ref i, "false")) return false;
                if (c == 'n' && MatchKeyword(s, ref i, "null")) return null;
                return ParseNumber(s, ref i);
            }

            private static Dictionary<string, object> ParseObject(string s, ref int i)
            {
                Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.Ordinal);
                i++;
                while (i < s.Length)
                {
                    SkipWhitespace(s, ref i);
                    if (i < s.Length && s[i] == '}') { i++; return dict; }

                    string key = ParseString(s, ref i);
                    SkipWhitespace(s, ref i);
                    if (i < s.Length && s[i] == ':') i++;

                    object value = ParseValue(s, ref i);
                    dict[key] = value;

                    SkipWhitespace(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return dict; }
                    break;
                }
                return dict;
            }

            private static List<object> ParseArray(string s, ref int i)
            {
                List<object> list = new List<object>();
                i++;
                while (i < s.Length)
                {
                    SkipWhitespace(s, ref i);
                    if (i < s.Length && s[i] == ']') { i++; return list; }

                    list.Add(ParseValue(s, ref i));

                    SkipWhitespace(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return list; }
                    break;
                }
                return list;
            }

            private static string ParseString(string s, ref int i)
            {
                StringBuilder sb = new StringBuilder();
                if (i < s.Length && s[i] == '"') i++;
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (c == '"') break;
                    if (c == '\\' && i < s.Length)
                    {
                        char esc = s[i++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (i + 4 <= s.Length)
                                {
                                    if (ushort.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                                        sb.Append((char)code);
                                    i += 4;
                                }
                                break;
                            default: sb.Append(esc); break;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            private static object ParseNumber(string s, ref int i)
            {
                int start = i;
                bool isFloat = false;
                while (i < s.Length)
                {
                    char c = s[i];
                    if ((c >= '0' && c <= '9') || c == '-' || c == '+') i++;
                    else if (c == '.' || c == 'e' || c == 'E') { isFloat = true; i++; }
                    else break;
                }
                string numStr = s.Substring(start, i - start);
                if (!isFloat && long.TryParse(numStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lVal)) return lVal;
                if (double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double dVal)) return dVal;
                return 0L;
            }

            private static bool MatchKeyword(string s, ref int i, string keyword)
            {
                if (i + keyword.Length <= s.Length && string.CompareOrdinal(s, i, keyword, 0, keyword.Length) == 0)
                {
                    i += keyword.Length;
                    return true;
                }
                return false;
            }

            private static void SkipWhitespace(string s, ref int i)
            {
                while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            }
        }

        #endregion
    }
}
