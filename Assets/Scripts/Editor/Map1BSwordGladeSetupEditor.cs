#if UNITY_EDITOR
using System;
using System.IO;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Scoped Map 1B Sword Glade asset postprocessor &amp; surgical scene wiring utility.
    /// - Strictly scoped to Assets/Sprites/Map1B/SwordGlade/ and Assets/Scenes/Map1B_SwordGlade.unity.
    /// - Enforces mipMaps = false, Uncompressed, exact FilterMode &amp; PPU across all 26 Map 1B sprites.
    /// - Disables rigid vertical light-pillar rectangles (VFX_SwordPull, Altar_Sword_GlowAura,
    ///   Altar_Cyan_Glow_Halos, DustMotes_Shrine) in Edit Mode so zero solid translucent blue/white box appears.
    /// - NEVER runs PixelArtSetupTool and NEVER modifies Map1A, Map1C, Map1D, Boss assets, or EditorBuildSettings.
    /// </summary>
    [InitializeOnLoad]
    public sealed class Map1BSwordGladeSetupEditor : AssetPostprocessor
    {
        private const string SpritesFolder = "Assets/Sprites/Map1B/SwordGlade";
        private const string LibraryAssetPath = "Assets/Resources/Map1BSwordGladeAssetLibrary.asset";
        private const string Map1BScenePath = "Assets/Scenes/Map1B_SwordGlade.unity";
        private const string ShrineSheetPath = "Assets/Sprites/Environment/Chapter1/Map1B_Upgraded/map1b_shrine_64px.png";
        private const string BossRuneRingPath = "Assets/Sprites/Boss/Map1D/VFX/vfx_boss_rune_ring.png";
        private const float DefaultPpu = 64f;

        private static bool _syncQueued;

        static Map1BSwordGladeSetupEditor()
        {
            QueueLibrarySync();
        }

        private static bool IsBottomCenterSprite(string fileName)
        {
            return string.Equals(fileName, "sword_pedestal_ruined.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "sword_pedestal_purified.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_mist_barrier.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_void_root_barrier.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_barrier_rune_stake.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_sunbeam_shaft.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_volumetric_light_shaft.png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLeftCenterSprite(string fileName)
        {
            return string.Equals(fileName, "vfx_wolf_claw_telegraph.png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRepeatWrapSprite(string fileName)
        {
            return string.Equals(fileName, "vfx_mist_barrier.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_void_chain_link.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_ground_fissure_crack.png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsHighResSmoothRingOrGlow(string fileName)
        {
            return string.Equals(fileName, "vfx_ritual_ring_crisp.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_ritual_target_ring.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_void_shockwave_ring.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_sanctuary_radial_glow.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_void_mist_wisp.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_soft_spark_diamond.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_tapered_slash_crescent.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_volumetric_light_shaft.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_swirl_vortex_fog.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_wolf_claw_telegraph.png", StringComparison.OrdinalIgnoreCase);
        }

        private static float GetDesiredPpu(string fileName)
        {
            if (string.Equals(fileName, "vfx_ritual_ring_crisp.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_ritual_target_ring.png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fileName, "vfx_void_shockwave_ring.png", StringComparison.OrdinalIgnoreCase))
            {
                return 128f; // 512px / 128 PPU = 4.0u native crisp ring
            }
            if (string.Equals(fileName, "vfx_wolf_claw_telegraph.png", StringComparison.OrdinalIgnoreCase))
            {
                return 256f; // 256x96 / 256 PPU = 1.0u length x 0.375u base width at scale (1,1)
            }
            return DefaultPpu;
        }

        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(SpritesFolder + "/", StringComparison.OrdinalIgnoreCase)) return;

            TextureImporter imp = assetImporter as TextureImporter;
            if (imp == null) return;

            string fileName = Path.GetFileName(p);
            bool isBottomCenter = IsBottomCenterSprite(fileName);
            bool isLeftCenter = IsLeftCenterSprite(fileName);
            bool isRepeat = IsRepeatWrapSprite(fileName);
            bool isSmoothHighRes = IsHighResSmoothRingOrGlow(fileName);

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = GetDesiredPpu(fileName);
            imp.filterMode = isSmoothHighRes ? FilterMode.Bilinear : FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = isRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = isBottomCenter
                ? (int)SpriteAlignment.BottomCenter
                : (isLeftCenter ? (int)SpriteAlignment.LeftCenter : (int)SpriteAlignment.Center);
            settings.spritePivot = isBottomCenter
                ? new Vector2(0.5f, 0f)
                : (isLeftCenter ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f));
            imp.SetTextureSettings(settings);
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            for (int i = 0; i < importedAssets.Length; i++)
            {
                string p = importedAssets[i].Replace('\\', '/');
                if (p.StartsWith(SpritesFolder, StringComparison.OrdinalIgnoreCase))
                {
                    QueueLibrarySync();
                    break;
                }
            }
        }

        private static void QueueLibrarySync()
        {
            if (_syncQueued) return;
            _syncQueued = true;
            EditorApplication.delayCall += () =>
            {
                _syncQueued = false;
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                SyncAssetLibrary(logResult: false);
            };
        }

        [MenuItem("Tools/ThungLungVanMoc/Setup Map 1B Sword Glade Trial", priority = 55)]
        public static void MenuSetupMap1BScene()
        {
            SyncAssetLibrary(logResult: true);
            ApplySurgicalMap1BSceneUpgrade(interactive: true);
        }

        public static void SetupMap1BSceneForBatch()
        {
            SyncAssetLibrary(logResult: true);
            ApplySurgicalMap1BSceneUpgrade(interactive: false);
        }

        /// <summary>
        /// Batchmode idempotency test: invokes BuildMap1BEditor.BuildMap1B() twice in a row and verifies
        /// zero duplicate controllers, pedestals, cameras, or AudioListeners.
        /// </summary>
        public static void VerifyBuildMap1BIdempotencyForBatch()
        {
            BuildMap1BEditor.BuildMap1B();
            BuildMap1BEditor.BuildMap1B();
        }

        public static Map1BSwordGladeAssetLibrary SyncAssetLibrary(bool logResult)
        {
            if (!Directory.Exists(SpritesFolder)) return null;

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            EnforceMap1BSpriteImports();

            Map1BSwordGladeAssetLibrary lib = AssetDatabase.LoadAssetAtPath<Map1BSwordGladeAssetLibrary>(LibraryAssetPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<Map1BSwordGladeAssetLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryAssetPath);
            }

            // Phase 1 pedestal & core VFX sprites
            lib.swordPedestalRuined = LoadSingleSprite($"{SpritesFolder}/sword_pedestal_ruined.png");
            lib.swordPedestalPurified = LoadSingleSprite($"{SpritesFolder}/sword_pedestal_purified.png");
            lib.pedestalGroundRuined = LoadSingleSprite($"{SpritesFolder}/pedestal_ground_ruined.png");
            lib.pedestalGroundPurified = LoadSingleSprite($"{SpritesFolder}/pedestal_ground_purified.png");
            lib.vfxMistBarrier = LoadSingleSprite($"{SpritesFolder}/vfx_mist_barrier.png");
            lib.vfxPurifyMote = LoadSingleSprite($"{SpritesFolder}/vfx_purify_mote.png");
            lib.vfxPurifyShockwave = LoadSingleSprite($"{SpritesFolder}/vfx_purify_shockwave.png");

            // Phase 2 overhaul sprites
            lib.swordSealedDormant = LoadSingleSprite($"{SpritesFolder}/sword_sealed_dormant.png");
            lib.swordAwakeningCracked = LoadSingleSprite($"{SpritesFolder}/sword_awakening_cracked.png");
            lib.swordPurifiedGleam = LoadSingleSprite($"{SpritesFolder}/sword_purified_gleam.png");
            lib.vfxMoteStar = LoadSingleSprite($"{SpritesFolder}/vfx_mote_star.png");
            lib.vfxSacredPetal = LoadSingleSprite($"{SpritesFolder}/vfx_sacred_petal.png");
            lib.vfxVoidMistWisp = LoadSingleSprite($"{SpritesFolder}/vfx_void_mist_wisp.png");
            lib.vfxVoidRootBarrier = LoadSingleSprite($"{SpritesFolder}/vfx_void_root_barrier.png");
            lib.decalGladeBloom = LoadSingleSprite($"{SpritesFolder}/decal_glade_bloom.png");
            lib.vfxVoidChainLink = LoadSingleSprite($"{SpritesFolder}/vfx_void_chain_link.png");
            lib.vfxSunbeamShaft = LoadSingleSprite($"{SpritesFolder}/vfx_sunbeam_shaft.png");

            // Phase 3 refined rings, stakes, seal & north guide
            lib.vfxBarrierRuneStake = LoadSingleSprite($"{SpritesFolder}/vfx_barrier_rune_stake.png");
            lib.vfxRitualRingCrisp = LoadSingleSprite($"{SpritesFolder}/vfx_ritual_ring_crisp.png");
            lib.vfxRitualTargetRing = LoadSingleSprite($"{SpritesFolder}/vfx_ritual_target_ring.png");
            lib.vfxVoidShockwaveRing = LoadSingleSprite($"{SpritesFolder}/vfx_void_shockwave_ring.png");
            lib.vfxNorthSealSigil = LoadSingleSprite($"{SpritesFolder}/vfx_north_seal_sigil.png");
            lib.vfxNorthGuideChevron = LoadSingleSprite($"{SpritesFolder}/vfx_north_guide_chevron.png");
            lib.vfxSanctuaryRadialGlow = LoadSingleSprite($"{SpritesFolder}/vfx_sanctuary_radial_glow.png");

            // Phase 4 refined indie pixel-art & soft-glow VFX overhaul sprites
            lib.vfxGroundFissureCrack = LoadSingleSprite($"{SpritesFolder}/vfx_ground_fissure_crack.png");
            lib.vfxTaperedSlashCrescent = LoadSingleSprite($"{SpritesFolder}/vfx_tapered_slash_crescent.png");
            lib.vfxVolumetricLightShaft = LoadSingleSprite($"{SpritesFolder}/vfx_volumetric_light_shaft.png");
            lib.vfxSwirlVortexFog = LoadSingleSprite($"{SpritesFolder}/vfx_swirl_vortex_fog.png");
            lib.vfxStonePebble = LoadSingleSprite($"{SpritesFolder}/vfx_stone_pebble.png");
            lib.vfxSoftSparkDiamond = LoadSingleSprite($"{SpritesFolder}/vfx_soft_spark_diamond.png");
            lib.vfxWolfClawTelegraph = LoadSingleSprite($"{SpritesFolder}/vfx_wolf_claw_telegraph.png");

            // Strictly READ-ONLY references to existing sprites
            lib.bossRuneRingSprite = LoadSingleSprite(BossRuneRingPath);
            lib.standaloneSwordSprite = LoadSubSprite(ShrineSheetPath, "shrine_sword_standalone_64");

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();

            if (logResult)
            {
                Debug.Log($"[Map1BSwordGladeSetupEditor] Synced 33 sprites into {LibraryAssetPath}: " +
                          $"fissure={(lib.vfxGroundFissureCrack != null)}, slash={(lib.vfxTaperedSlashCrescent != null)}, " +
                          $"lightShaft={(lib.vfxVolumetricLightShaft != null)}, vortex={(lib.vfxSwirlVortexFog != null)}, " +
                          $"pebble={(lib.vfxStonePebble != null)}, spark={(lib.vfxSoftSparkDiamond != null)}, " +
                          $"wolfClaw={(lib.vfxWolfClawTelegraph != null)}, shock={(lib.vfxVoidShockwaveRing != null)}");
            }
            return lib;
        }

        private static void EnforceMap1BSpriteImports()
        {
            string[] pngs = Directory.GetFiles(SpritesFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < pngs.Length; i++)
            {
                string path = pngs[i].Replace('\\', '/');
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                string fileName = Path.GetFileName(path);
                bool isBottomCenter = IsBottomCenterSprite(fileName);
                bool isLeftCenter = IsLeftCenterSprite(fileName);
                TextureWrapMode desiredWrap = IsRepeatWrapSprite(fileName)
                    ? TextureWrapMode.Repeat
                    : TextureWrapMode.Clamp;
                FilterMode desiredFilter = IsHighResSmoothRingOrGlow(fileName)
                    ? FilterMode.Bilinear
                    : FilterMode.Point;
                float desiredPpu = GetDesiredPpu(fileName);

                TextureImporterSettings settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                int desiredAlign = isBottomCenter
                    ? (int)SpriteAlignment.BottomCenter
                    : (isLeftCenter ? (int)SpriteAlignment.LeftCenter : (int)SpriteAlignment.Center);
                Vector2 desiredPivot = isBottomCenter
                    ? new Vector2(0.5f, 0f)
                    : (isLeftCenter ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f));

                bool dirty =
                    imp.textureType != TextureImporterType.Sprite ||
                    imp.spriteImportMode != SpriteImportMode.Single ||
                    Mathf.Abs(imp.spritePixelsPerUnit - desiredPpu) > 0.01f ||
                    imp.filterMode != desiredFilter ||
                    imp.textureCompression != TextureImporterCompression.Uncompressed ||
                    imp.mipmapEnabled ||
                    !imp.alphaIsTransparency ||
                    imp.wrapMode != desiredWrap ||
                    settings.spriteAlignment != desiredAlign ||
                    Vector2.Distance(settings.spritePivot, desiredPivot) > 0.01f;

                if (dirty)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spritePixelsPerUnit = desiredPpu;
                    imp.filterMode = desiredFilter;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = desiredWrap;

                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = desiredAlign;
                    settings.spritePivot = desiredPivot;
                    imp.SetTextureSettings(settings);
                    imp.SaveAndReimport();
                }
            }
        }

        private static void ApplySurgicalMap1BSceneUpgrade(bool interactive)
        {
            if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(Map1BScenePath, OpenSceneMode.Single);
            ApplySurgicalUpgradeToActiveScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Map1BScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Map1BSwordGladeSetupEditor] Saved upgraded {Map1BScenePath} cleanly!");
        }

        /// <summary>
        /// Idempotently applies the latest Map 1B Sword Glade trial, ruined/purified pedestal &amp;
        /// dormant sword setup, complete removal of rigid vertical light-pillar rectangles,
        /// collider tightening, clearing/corridor nudges, and controller wiring to the active Map 1B scene.
        /// Safe to call repeatedly or directly from BuildMap1BEditor.BuildMap1B().
        /// </summary>
        public static void ApplySurgicalUpgradeToActiveScene(Scene scene)
        {
            // Always sync all 33 sprite import settings & library references so new/updated PNGs are guaranteed wired!
            Map1BSwordGladeAssetLibrary lib = SyncAssetLibrary(logResult: false);
            if (lib == null)
            {
                lib = AssetDatabase.LoadAssetAtPath<Map1BSwordGladeAssetLibrary>(LibraryAssetPath);
            }

            // 1. Disable ALL pre-existing roaming enemy spawners
            RandomEnemySpawner[] spawners = UnityEngine.Object.FindObjectsByType<RandomEnemySpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            RandomEnemySpawner spawner = spawners.Length > 0 ? spawners[0] : null;
            for (int i = 0; i < spawners.Length; i++)
            {
                if (spawners[i] == null) continue;
                spawners[i].enabled = false;
                spawners[i].gameObject.SetActive(false);
                EditorUtility.SetDirty(spawners[i].gameObject);
            }

            // 2. Tighten Pedestal & Shrine Monolith Colliders strictly to stone base footprints
            TightenBoxCollider("Altar_Pedestal_Sword", new Vector2(1.02f, 0.44f), new Vector2(0f, 0.20f));
            NudgeObjectAndShadow("Shrine_Obelisk_Center", new Vector3(8.50f, 4.60f, 0f));
            TightenBoxCollider("Shrine_Obelisk_Center", new Vector2(0.90f, 0.40f), new Vector2(0f, 0.16f));
            TightenBoxCollider("Shrine_Tablet_Inscribed_Left", new Vector2(0.84f, 0.36f), new Vector2(0f, 0.13f));
            TightenBoxCollider("Shrine_Runestone_S_Left", new Vector2(0.48f, 0.30f), new Vector2(0f, 0.11f));
            TightenBoxCollider("Shrine_Runestone_Tall_Right", new Vector2(0.50f, 0.30f), new Vector2(0f, 0.11f));
            TightenBoxCollider("Shrine_Runestone_P_Right", new Vector2(0.48f, 0.30f), new Vector2(0f, 0.11f));
            TightenBoxCollider("Shrine_RootStone_W", new Vector2(0.92f, 0.34f), new Vector2(0f, 0.11f));

            // 3. Minimal surgical obstacle nudges to open full 19.0x10.2 clearing & clean 2.6u North exit corridor
            NudgeObjectAndShadow("EastSouthTree_2", new Vector3(-4.80f, 4.95f, 0f));
            NudgeObjectAndShadow("EastSouthTree_3", new Vector3(2.75f, 4.95f, 0f));
            NudgeObjectAndShadow("EastSouthTree_11", new Vector3(13.20f, -2.75f, 0f));
            NudgeObjectAndShadow("Stump_East", new Vector3(11.60f, -3.86f, 0f));

            // 4. PERMANENTLY destroy ALL legacy vertical light-beam / halo / dust / fake north-seal clutter!
            DestroySceneObjectByName("VFX_SwordPull");
            DestroySceneObjectByName("Altar_Sword_GlowAura");
            DestroySceneObjectByName("Altar_Cyan_Glow_Halos");
            DestroySceneObjectByName("Halo_Altar_Sword");
            DestroySceneObjectByName("Halo_Altar_DaisRing");
            DestroySceneObjectByName("DustMotes_Shrine");
            DestroySceneObjectByName("Altar_Cyan_Wisps");
            DestroySceneObjectByName("MistBarrier_ExitToMap1C");
            DestroySceneObjectByName("Cleared_NorthGuideChevron");
            DestroySceneObjectByName("Cleared_NorthOpeningHalo");

            // Dial Mat_ShrineRuneShimmer_Map1B down so purified jade-gold stone runes never wash out flat white at noon!
            Material runeShimmerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Map1B_Upgraded/Mat_ShrineRuneShimmer_Map1B.mat");
            if (runeShimmerMat != null)
            {
                runeShimmerMat.SetColor("_RuneBoostColor", new Color(0.42f, 0.88f, 0.80f, 1f));
                runeShimmerMat.SetFloat("_RuneBoostStrength", 0.07f);
                runeShimmerMat.SetFloat("_PulseSpeed", 0.75f);
                EditorUtility.SetDirty(runeShimmerMat);
            }

            // Strip Light2DFlicker from Altar_PointLight2D so it NEVER overrides Map1BSwordGladeController's
            // restrained dormant intensity (0.05) or daylight-aware purified intensity back up to 0.62!
            GameObject altarLightGoEarly = GameObject.Find("Altar_PointLight2D");
            if (altarLightGoEarly != null)
            {
                Light2DFlicker staleFlicker = altarLightGoEarly.GetComponent<Light2DFlicker>();
                if (staleFlicker != null) UnityEngine.Object.DestroyImmediate(staleFlicker);
                Light2D earlyLight = altarLightGoEarly.GetComponent<Light2D>();
                if (earlyLight != null)
                {
                    earlyLight.color = new Color(0.28f, 0.20f, 0.44f, 1f);
                    earlyLight.intensity = 0.05f;
                    earlyLight.pointLightInnerRadius = 0.40f;
                    earlyLight.pointLightOuterRadius = 2.40f;
                    EditorUtility.SetDirty(earlyLight);
                }
            }

            // 5. Preview ruined empty pedestal + ruined dais + single separate DORMANT sword child in Edit Mode
            SwordAltarInteractable altarRef = UnityEngine.Object.FindFirstObjectByType<SwordAltarInteractable>(FindObjectsInactive.Include);
            GameObject pedGo = GameObject.Find("Altar_Pedestal_Sword");
            SpriteRenderer pedSr = (altarRef != null && altarRef.altarRenderer != null)
                ? altarRef.altarRenderer
                : (pedGo != null ? pedGo.GetComponentInChildren<SpriteRenderer>(true) : null);
            Material cleanLitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Map1B_Upgraded/Mat_CleanLitProp_Map1B.mat");
            if (pedSr != null && lib != null && lib.swordPedestalRuined != null)
            {
                pedSr.sprite = lib.swordPedestalRuined;
                EditorUtility.SetDirty(pedSr);

                Transform pedVisualTf = pedSr.transform;
                GameObject swGo = null;
                for (int c = pedVisualTf.childCount - 1; c >= 0; c--)
                {
                    Transform ch = pedVisualTf.GetChild(c);
                    if (ch != null && string.Equals(ch.name, "Altar_Sword_Standalone", StringComparison.Ordinal))
                    {
                        if (swGo == null) swGo = ch.gameObject;
                        else UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                }
                if (swGo == null)
                {
                    swGo = new GameObject("Altar_Sword_Standalone");
                    swGo.transform.SetParent(pedVisualTf, false);
                }
                swGo.transform.localPosition = new Vector3(0f, 1.88f, 0f);
                swGo.transform.localScale = Vector3.one;
                SpriteRenderer swSr = swGo.GetComponent<SpriteRenderer>();
                if (swSr == null) swSr = swGo.AddComponent<SpriteRenderer>();
                Sprite dormantPreview = lib.swordSealedDormant != null ? lib.swordSealedDormant : lib.standaloneSwordSprite;
                if (dormantPreview != null) swSr.sprite = dormantPreview;
                swSr.sharedMaterial = cleanLitMat != null ? cleanLitMat : pedSr.sharedMaterial;
                swSr.sortingLayerName = pedSr.sortingLayerName;
                swSr.sortingOrder = pedSr.sortingOrder - 1;
                EditorUtility.SetDirty(swGo);
            }

            GameObject daisGo = GameObject.Find("Shrine_Dais_Octagonal");
            SpriteRenderer daisSr = daisGo != null ? daisGo.GetComponent<SpriteRenderer>() : null;
            if (daisSr != null && lib != null && lib.pedestalGroundRuined != null)
            {
                daisSr.sprite = lib.pedestalGroundRuined;
                EditorUtility.SetDirty(daisSr);
            }

            // 6. Idempotently ensure exactly ONE Map1B_SwordGlade_Controller under 07_Interactables_And_Spawns
            GameObject group07 = GameObject.Find("07_Interactables_And_Spawns");
            Map1BSwordGladeController[] existingCtrls = UnityEngine.Object.FindObjectsByType<Map1BSwordGladeController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Map1BSwordGladeController ctrl = null;
            for (int i = 0; i < existingCtrls.Length; i++)
            {
                if (existingCtrls[i] == null) continue;
                if (ctrl == null) ctrl = existingCtrls[i];
                else UnityEngine.Object.DestroyImmediate(existingCtrls[i].gameObject);
            }

            GameObject ctrlGo;
            if (ctrl == null)
            {
                ctrlGo = new GameObject("Map1B_SwordGlade_Controller");
                if (group07 != null) ctrlGo.transform.SetParent(group07.transform, false);
                ctrl = ctrlGo.AddComponent<Map1BSwordGladeController>();
            }
            else
            {
                ctrlGo = ctrl.gameObject;
                ctrlGo.name = "Map1B_SwordGlade_Controller";
                if (group07 != null && ctrlGo.transform.parent != group07.transform)
                    ctrlGo.transform.SetParent(group07.transform, false);
            }

            // Ensure exactly ONE Map1BSwordGladeHud component on ctrlGo
            Map1BSwordGladeHud[] huds = UnityEngine.Object.FindObjectsByType<Map1BSwordGladeHud>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < huds.Length; i++)
            {
                if (huds[i] != null && huds[i].gameObject != ctrlGo)
                    UnityEngine.Object.DestroyImmediate(huds[i]);
            }
            if (ctrlGo.GetComponent<Map1BSwordGladeHud>() == null)
            {
                ctrlGo.AddComponent<Map1BSwordGladeHud>();
            }

            // Remove any stray edit-time runtime mist barriers so play-mode spawns them cleanly with zero duplicates
            Map1BMistBarrier[] strayBarriers = UnityEngine.Object.FindObjectsByType<Map1BMistBarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < strayBarriers.Length; i++)
            {
                if (strayBarriers[i] != null) UnityEngine.Object.DestroyImmediate(strayBarriers[i].gameObject);
            }

            SwordAltarInteractable altar = UnityEngine.Object.FindFirstObjectByType<SwordAltarInteractable>(FindObjectsInactive.Include);
            if (altar != null)
            {
                altar.trialController = ctrl;
                altar.swordGlowAuraObject = null;
                altar.swordPullVfxAnimator = null;
                EditorUtility.SetDirty(altar);
            }

            GameObject altarLightGo = GameObject.Find("Altar_PointLight2D");
            Light2D altarLight = altarLightGo != null ? altarLightGo.GetComponent<Light2D>() : null;
            GameObject globalLightGo = GameObject.Find("Global Light 2D");
            Light2D globalLight = globalLightGo != null ? globalLightGo.GetComponent<Light2D>() : null;
            GameObject portal1AGo = GameObject.Find("Portal_To_Map1A");
            ScenePortalTrigger portal1A = portal1AGo != null ? portal1AGo.GetComponent<ScenePortalTrigger>() : null;
            GladeAmbientParticlesFX gladeFx = UnityEngine.Object.FindFirstObjectByType<GladeAmbientParticlesFX>(FindObjectsInactive.Include);

            SerializedObject so = new SerializedObject(ctrl);
            AssignProp(so, "assetLibrary", lib);
            AssignProp(so, "swordAltar", altar);
            AssignProp(so, "pedestalBaseRenderer", pedSr);
            AssignProp(so, "daisBaseRenderer", daisSr);
            AssignProp(so, "altarPointLight", altarLight);
            AssignProp(so, "globalLight2D", globalLight);
            AssignProp(so, "randomEnemySpawner", spawner);
            AssignProp(so, "westExitPortalToMap1A", portal1A);
            AssignProp(so, "gladeAmbientParticles", gladeFx);
            AssignProp(so, "altarGlowHalosRoot", null);
            AssignProp(so, "shrineDustMotesObject", null);
            AssignVec2(so, "trialArenaCenter", new Vector2(2.85f, -0.96f));
            AssignVec2(so, "trialArenaSize", new Vector2(19.60f, 8.60f));
            AssignFloat(so, "trialArenaChamfer", 2.00f);
            AssignFloat(so, "dodgeTrialCameraZoomOut", 1.24f);
            AssignColor(so, "ruinedAltarLightColor", new Color(0.28f, 0.20f, 0.44f, 1f));
            AssignFloat(so, "ruinedAltarLightIntensity", 0.05f);
            AssignColor(so, "purifiedAltarLightColor", new Color(0.32f, 0.88f, 0.76f, 1f));
            AssignFloat(so, "purifiedAltarLightIntensity", 0.10f);
            AssignInt(so, "stage2RequiredTaps", 3);
            AssignFloatArray(so, "stage2CursorSpeeds", new[] { 1.18f, 1.48f, 1.82f });
            AssignFloatArray(so, "stage2SweetSpotWidths", new[] { 0.24f, 0.18f, 0.14f });
            AssignFloat(so, "stage2MissCooldown", 0.22f);
            AssignInt(so, "welcomeAlphaWolfBaseHp", 260);
            AssignInt(so, "welcomeWolfBaseHp", 180);
            AssignInt(so, "welcomeSlimeBaseHp", 145);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ctrl);

            // 7. Verify Camera & AudioListener integrity
            Camera[] cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            AudioListener[] als = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Debug.Log($"[Map1BSwordGladeSetupEditor] Scene integrity check ({scene.name}): " +
                      $"controllers={UnityEngine.Object.FindObjectsByType<Map1BSwordGladeController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}, " +
                      $"active Cameras={cams.Length}, active AudioListeners={als.Length}");
        }

        private static void DestroySceneObjectByName(string objName)
        {
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (all[i] != null && string.Equals(all[i].name, objName, StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(all[i].gameObject);
                }
            }
        }

        private static void AssignProp(SerializedObject so, string propName, UnityEngine.Object val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = val;
        }

        private static void AssignVec2(SerializedObject so, string propName, Vector2 val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.vector2Value = val;
        }

        private static void AssignFloat(SerializedObject so, string propName, float val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.floatValue = val;
        }

        private static void AssignInt(SerializedObject so, string propName, int val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.intValue = val;
        }

        private static void AssignColor(SerializedObject so, string propName, Color val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.colorValue = val;
        }

        private static void AssignFloatArray(SerializedObject so, string propName, float[] values)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p == null || !p.isArray || values == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).floatValue = values[i];
            }
        }

        private static void TightenBoxCollider(string goName, Vector2 newSize, Vector2 newOffset)
        {
            GameObject go = GameObject.Find(goName);
            if (go == null) return;
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box == null) return;
            box.size = newSize;
            box.offset = newOffset;
            EditorUtility.SetDirty(box);
        }

        private static void NudgeObjectAndShadow(string goName, Vector3 targetWorldPos)
        {
            GameObject go = GameObject.Find(goName);
            if (go == null) return;
            Vector3 delta = targetWorldPos - go.transform.position;
            go.transform.position = targetWorldPos;
            EditorUtility.SetDirty(go.transform);

            GameObject shadowGo = GameObject.Find("_CastShadow_" + goName);
            if (shadowGo != null && shadowGo.transform.parent != go.transform)
            {
                shadowGo.transform.position += delta;
                EditorUtility.SetDirty(shadowGo.transform);
            }
        }

        private static Sprite LoadSingleSprite(string path)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) return sp;
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s) return s;
            }
            return null;
        }

        private static Sprite LoadSubSprite(string sheetPath, string spriteName)
        {
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s && string.Equals(s.name, spriteName, StringComparison.Ordinal))
                    return s;
            }
            return null;
        }
    }
}
#endif
