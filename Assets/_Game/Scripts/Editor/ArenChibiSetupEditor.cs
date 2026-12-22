using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Unity 6.3 LTS single-button setup tool for Smooth Classic 3/4 ARPG Aren &amp; CombatFeel resources:
    /// - Slices Assets/_Game/Art/Characters/ArenSmooth/aren_smooth_sheet.png (1536x288, 16x3 = 48 frames @ 96x96):
    ///   Per direction (Down, Right [mirror X for Left], Up): 4 idle breathing + 6 ARPG run + 4 attack + 2 dash.
    ///   Import standard: PPU=64, FilterMode.Point, Uncompressed, mipmapEnabled=false, FullRect, bottom-center feet pivot (0.5, 19/96).
    /// - Configures shared combat VFX textures &amp; materials inside Assets/_Game/Art/Characters/ArenChibi/ (preserved GUIDs).
    /// - Updates Assets/_Game/Resources/ArenChibiResources.asset &amp; Player_Aren.prefab cleanly (URP 2D Sprite-Lit,
    ///   tight oval contact shadow, hand-anchored weapon slot intact, 0 missing scripts).
    /// Menu: ThungLungVanMoc/Setup Player Aren (Smooth)
    /// </summary>
    public static class ArenChibiSetupEditor
    {
        private const string SmoothFolder      = "Assets/_Game/Art/Characters/ArenSmooth";
        private const string SmoothSheetPath   = SmoothFolder + "/aren_smooth_sheet.png";

        private const string VfxFolder         = "Assets/_Game/Art/Characters/ArenChibi";
        private const string MatFolder         = VfxFolder + "/Materials";
        private const string ResourcesFolder   = "Assets/_Game/Resources";
        private const string ResourcesPath     = ResourcesFolder + "/ArenChibiResources.asset";
        private const string PlayerPrefab      = "Assets/_Game/Prefabs/Player/Player_Aren.prefab";

        private const string ContactShadowPath   = VfxFolder + "/aren_chibi_contact_shadow.png";
        private const string SlashSmearWidePath  = VfxFolder + "/aren_slash_smear_wide.png";
        private const string SlashSmearHeavyPath = VfxFolder + "/aren_slash_smear_heavy.png";
        private const string VfxParticlesPath    = VfxFolder + "/aren_chibi_vfx_particles.png";

        private const string LitFlashShaderName   = "ThungLungVanMoc/2D/ArenChibiLitFlash";
        private const string SlashSmearShaderName = "ThungLungVanMoc/2D/ArenChibiSlashSmear";
        private const string SpriteLitDefaultGuid = "a97c105638bdf8b4a8650670310a4cd3";

        private static readonly string[] DirNames = { "down", "right", "up" };

        private struct SliceSpec
        {
            public string Name;
            public int TopX, TopY, W, H;
            public SpriteAlignment Alignment;
            public Vector2 Pivot;

            public SliceSpec(string name, int topX, int topY, int w, int h, SpriteAlignment alignment, Vector2 pivot)
            {
                Name = name; TopX = topX; TopY = topY; W = w; H = h; Alignment = alignment; Pivot = pivot;
            }
        }

        [MenuItem("ThungLungVanMoc/Setup Player Aren (Smooth)", priority = 6)]
        public static void SetupPlayerArenSmooth()
        {
            EnsureFolderPath(MatFolder);
            EnsureFolderPath(ResourcesFolder);

            if (AssetDatabase.LoadAssetAtPath<Texture2D>(SmoothSheetPath) == null)
            {
                AssetDatabase.ImportAsset(SmoothSheetPath, ImportAssetOptions.ForceUpdate);
            }

            // 1. Slice 1536x288 (16x3 = 48 frames @ 96x96, PPU=64, Point, Uncompressed, FullRect, feet pivot 0.5, 19/96)
            Vector2 feetPivot = new Vector2(0.5f, 19f / 96f);
            List<SliceSpec> specs = new List<SliceSpec>(48);
            for (int row = 0; row < DirNames.Length; row++)
            {
                string d = DirNames[row];
                int topY = row * 96;
                for (int i = 0; i < 4; i++)
                    specs.Add(new SliceSpec($"aren_smooth_{d}_idle_{i}", (0 + i) * 96, topY, 96, 96, SpriteAlignment.Custom, feetPivot));
                for (int i = 0; i < 6; i++)
                    specs.Add(new SliceSpec($"aren_smooth_{d}_run_{i}", (4 + i) * 96, topY, 96, 96, SpriteAlignment.Custom, feetPivot));
                for (int i = 0; i < 4; i++)
                    specs.Add(new SliceSpec($"aren_smooth_{d}_attack_{i}", (10 + i) * 96, topY, 96, 96, SpriteAlignment.Custom, feetPivot));
                for (int i = 0; i < 2; i++)
                    specs.Add(new SliceSpec($"aren_smooth_{d}_dash_{i}", (14 + i) * 96, topY, 96, 96, SpriteAlignment.Custom, feetPivot));
            }
            SliceSheet(SmoothSheetPath, 1536, 288, 2048, specs.ToArray());

            // 2. Configure shared combat VFX assets (GUID-preserved)
            ConfigureSingleSprite(ContactShadowPath,   256, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(SlashSmearWidePath,  256, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(SlashSmearHeavyPath, 256, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
            ConfigureParticleTexture(VfxParticlesPath, 256);

            Material litFlashMat   = GetOrCreateMaterial(MatFolder + "/Mat_ArenChibi_LitFlash.mat",   LitFlashShaderName);
            Material whiteFlashMat = GetOrCreateMaterial(MatFolder + "/Mat_ArenChibi_WhiteFlash.mat", LitFlashShaderName);
            Material slashMat      = GetOrCreateMaterial(MatFolder + "/Mat_ArenChibi_Slash.mat",      SlashSmearShaderName);
            Material particlesMat  = GetOrCreateMaterial(MatFolder + "/Mat_ArenChibi_Particles.mat",  "Sprites/Default");

            if (litFlashMat != null)
            {
                litFlashMat.SetFloat("_FlashAmount", 0f);
                litFlashMat.SetColor("_FlashColor", Color.white);
                EditorUtility.SetDirty(litFlashMat);
            }
            if (whiteFlashMat != null)
            {
                whiteFlashMat.SetFloat("_FlashAmount", 1f);
                whiteFlashMat.SetColor("_FlashColor", Color.white);
                EditorUtility.SetDirty(whiteFlashMat);
            }
            if (slashMat != null)
            {
                slashMat.SetColor("_Color", Color.white);
                slashMat.SetFloat("_EmissiveBoost", 1.08f);
                EditorUtility.SetDirty(slashMat);
            }
            Texture2D fxTex = AssetDatabase.LoadAssetAtPath<Texture2D>(VfxParticlesPath);
            if (particlesMat != null && fxTex != null)
            {
                particlesMat.mainTexture = fxTex;
                EditorUtility.SetDirty(particlesMat);
            }

            // 3. Update Resources/ArenChibiResources.asset
            ArenChibiResources res = AssetDatabase.LoadAssetAtPath<ArenChibiResources>(ResourcesPath);
            if (res == null)
            {
                res = ScriptableObject.CreateInstance<ArenChibiResources>();
                AssetDatabase.CreateAsset(res, ResourcesPath);
            }
            Sprite wideSp  = AssetDatabase.LoadAssetAtPath<Sprite>(SlashSmearWidePath);
            Sprite heavySp = AssetDatabase.LoadAssetAtPath<Sprite>(SlashSmearHeavyPath);
            res.slashArcSprite        = wideSp;
            res.slashSmearWideSprite  = wideSp;
            res.slashSmearHeavySprite = heavySp;
            res.scabbardSprite        = null;
            res.contactShadowSprite   = AssetDatabase.LoadAssetAtPath<Sprite>(ContactShadowPath);
            res.vfxParticlesTexture   = fxTex;
            res.chibiLitFlashMaterial = litFlashMat;
            res.whiteFlashMaterial    = whiteFlashMat;
            res.slashMaterial         = slashMat;
            res.particlesMaterial     = particlesMat;
            EditorUtility.SetDirty(res);

            // 4. Safely update Player_Aren.prefab with Smooth 48-frame Sprite-Lit body & tight contact shadow
            UpdatePlayerArenPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArenSetup] Configured Player_Aren.prefab with ArenSmooth (48 frames @ PPU=64, 4 idle + 6 run + 4 attack + 2 dash per dir) & classic 3-phase combat feel!");
        }

        private static void UpdatePlayerArenPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab) == null)
            {
                Debug.LogError("[ArenSetup] Player_Aren.prefab not found at: " + PlayerPrefab);
                return;
            }

            Dictionary<string, Sprite> smoothMap = LoadSpritesDict(SmoothSheetPath);
            Sprite shadowSp = AssetDatabase.LoadAssetAtPath<Sprite>(ContactShadowPath);
            Material urpSpriteLit = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteLitDefaultGuid));

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                Transform bodyParts = root.transform.Find("BodyParts");
                if (bodyParts == null)
                {
                    Debug.LogError("[ArenSetup] Missing BodyParts SortingGroup child on Player_Aren.prefab!");
                    return;
                }

                // Clean up obsolete Chibi hierarchy & old shadow names
                DestroyChildIfExists(bodyParts, "ChibiVisualRoot");
                DestroyChildIfExists(bodyParts, "SmoothVisualRoot");
                DestroyChildIfExists(root.transform, "ChibiContactShadow");
                DestroyChildIfExists(root.transform, "ArenContactShadow");

                // Tight crisp oval contact shadow directly beneath boots OUTSIDE BodyParts SortingGroup
                GameObject shadowObj = new GameObject("ArenContactShadow");
                shadowObj.transform.SetParent(root.transform, false);
                shadowObj.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                shadowObj.transform.localScale = new Vector3(1.85f, 1.70f, 1f);
                SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSp;
                shadowSr.color = new Color(1f, 1f, 1f, 0.65f);
                shadowSr.sortingLayerName = "GroundDetail";
                shadowSr.sortingOrder = 3;

                // SmoothVisualRoot scale (2,2,1) cancels Player_Aren root (0.5,0.5,1) -> exact 1:1 64 PPU pixel density!
                GameObject smoothRoot = new GameObject("SmoothVisualRoot");
                smoothRoot.transform.SetParent(bodyParts, false);
                smoothRoot.transform.localPosition = Vector3.zero;
                smoothRoot.transform.localScale = new Vector3(2f, 2f, 1f);

                GameObject smoothBodyObj = new GameObject("SmoothBody");
                smoothBodyObj.transform.SetParent(smoothRoot.transform, false);
                smoothBodyObj.transform.localPosition = Vector3.zero;
                SpriteRenderer smoothSr = smoothBodyObj.AddComponent<SpriteRenderer>();
                smoothMap.TryGetValue("aren_smooth_down_idle_0", out Sprite idle0);
                smoothSr.sprite = idle0;
                if (urpSpriteLit != null) smoothSr.sharedMaterial = urpSpriteLit;
                smoothSr.sortingLayerName = "Y_Sorted";
                smoothSr.sortingOrder = 3;
                smoothSr.spriteSortPoint = SpriteSortPoint.Pivot;

                ArenChibiVisuals vis = root.GetComponent<ArenChibiVisuals>();
                if (vis == null) vis = root.AddComponent<ArenChibiVisuals>();
                vis.useSmoothSheet = true;
                vis.smoothVisualRoot = smoothRoot.transform;
                vis.smoothBodySR = smoothSr;
                vis.contactShadowSR = shadowSr;

                vis.downIdle4   = LoadStrip(smoothMap, "down",  "idle",   4);
                vis.downRun6    = LoadStrip(smoothMap, "down",  "run",    6);
                vis.downAttack4 = LoadStrip(smoothMap, "down",  "attack", 4);
                vis.downDash2   = LoadStrip(smoothMap, "down",  "dash",   2);

                vis.rightIdle4   = LoadStrip(smoothMap, "right", "idle",   4);
                vis.rightRun6    = LoadStrip(smoothMap, "right", "run",    6);
                vis.rightAttack4 = LoadStrip(smoothMap, "right", "attack", 4);
                vis.rightDash2   = LoadStrip(smoothMap, "right", "dash",   2);

                vis.upIdle4   = LoadStrip(smoothMap, "up", "idle",   4);
                vis.upRun6    = LoadStrip(smoothMap, "up", "run",    6);
                vis.upAttack4 = LoadStrip(smoothMap, "up", "attack", 4);
                vis.upDash2   = LoadStrip(smoothMap, "up", "dash",   2);

                vis.ApplyVisualMode(force: true);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Sprite[] LoadStrip(Dictionary<string, Sprite> map, string dir, string state, int count)
        {
            Sprite[] arr = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                map.TryGetValue($"aren_smooth_{dir}_{state}_{i}", out arr[i]);
            }
            return arr;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        private static Dictionary<string, Sprite> LoadSpritesDict(string path)
        {
            Dictionary<string, Sprite> dict = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] is Sprite s && !dict.ContainsKey(s.name)) dict[s.name] = s;
                }
            }
            return dict;
        }

        private static void ConfigureSingleSprite(string assetPath, int maxSize, SpriteAlignment alignment, Vector2 pivot)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 64f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = Mathf.Max(imp.maxTextureSize, maxSize);

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)alignment;
            settings.spritePivot = pivot;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }

        private static void ConfigureParticleTexture(string assetPath, int maxSize)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = Mathf.Max(imp.maxTextureSize, maxSize);
            imp.SaveAndReimport();
        }

        private static void SliceSheet(string assetPath, int texW, int texH, int maxSize, SliceSpec[] specs)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 64f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = Mathf.Max(imp.maxTextureSize, maxSize);

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(imp);
            dataProvider.InitSpriteEditorDataProvider();

            Dictionary<string, GUID> existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] existing = dataProvider.GetSpriteRects();
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    if (!string.IsNullOrEmpty(existing[i].name))
                        existingIds[existing[i].name] = existing[i].spriteID;
                }
            }

            List<SpriteRect> rects = new List<SpriteRect>(specs.Length);
            for (int i = 0; i < specs.Length; i++)
            {
                SliceSpec sp = specs[i];
                float unityY = texH - (sp.TopY + sp.H);
                GUID id = existingIds.TryGetValue(sp.Name, out GUID saved) ? saved : GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = sp.Name,
                    spriteID = id,
                    rect = new Rect(sp.TopX, unityY, sp.W, sp.H),
                    alignment = sp.Alignment,
                    pivot = sp.Pivot
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            ISpriteNameFileIdDataProvider nameIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameIdProvider != null)
            {
                List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>(rects.Count);
                for (int i = 0; i < rects.Count; i++)
                {
                    pairs.Add(new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID));
                }
                nameIdProvider.SetNameFileIdPairs(pairs);
            }
            dataProvider.Apply();
            imp.SaveAndReimport();
        }

        private static Material GetOrCreateMaterial(string path, string shaderName)
        {
            Shader sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogWarning("[ArenSetup] Shader not found: " + shaderName);
                return null;
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            return mat;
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
