using System;
using System.Collections.Generic;
using System.IO;
using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    public struct MapShadowPreset
    {
        public string Id;
        public float SunAzimuthDegrees;
        public float ShadowLength;
        public float VerticalProjectionScale;
        public Color ShadowColor;
        public float ShadowIntensity;
        public float BaseSoftness;
        public float TipSoftness;
        public float TipFade;
        public float SourceAlphaCutoff;
        public Color ContactShadowColor;
        public float ContactShadowIntensity;
        public bool HasNorthCliffPlateau;

        public static MapShadowPreset Map1A => new MapShadowPreset
        {
            Id = "Map1A",
            SunAzimuthDegrees = 148f, // Nang xien tu Tay-Bac -> bong do sang Phai-Duoi (+X,-Y) khop video @cobomakegames & anh sang sprite
            ShadowLength = 0.72f,
            VerticalProjectionScale = 0.78f,
            ShadowColor = new Color(0.12f, 0.25f, 0.25f, 1f),
            ShadowIntensity = 0.80f,
            BaseSoftness = 0.020f,
            TipSoftness = 0.095f,
            TipFade = 0.16f,
            SourceAlphaCutoff = 0.68f,
            ContactShadowColor = new Color(0.11f, 0.20f, 0.24f, 1f),
            ContactShadowIntensity = 0.70f,
            HasNorthCliffPlateau = true
        };

        public static MapShadowPreset Map1B => new MapShadowPreset
        {
            Id = "Map1B",
            SunAzimuthDegrees = 214f,
            ShadowLength = 0.86f,
            VerticalProjectionScale = 0.66f,
            ShadowColor = new Color(0.24f, 0.31f, 0.38f, 1f),
            ShadowIntensity = 0.58f,
            BaseSoftness = 0.026f,
            TipSoftness = 0.092f,
            TipFade = 0.38f,
            SourceAlphaCutoff = 0.68f,
            ContactShadowColor = new Color(0.19f, 0.26f, 0.30f, 1f),
            ContactShadowIntensity = 0.54f,
            HasNorthCliffPlateau = true
        };

        public static MapShadowPreset Map1C => new MapShadowPreset
        {
            Id = "Map1C",
            SunAzimuthDegrees = 204f,
            ShadowLength = 0.82f,
            VerticalProjectionScale = 0.65f,
            ShadowColor = new Color(0.18f, 0.16f, 0.32f, 1f),
            ShadowIntensity = 0.60f,
            BaseSoftness = 0.028f,
            TipSoftness = 0.095f,
            TipFade = 0.38f,
            SourceAlphaCutoff = 0.68f,
            ContactShadowColor = new Color(0.14f, 0.12f, 0.26f, 1f),
            ContactShadowIntensity = 0.56f,
            HasNorthCliffPlateau = true
        };

        public static MapShadowPreset Map1D => new MapShadowPreset
        {
            Id = "Map1D",
            SunAzimuthDegrees = 206f,
            ShadowLength = 0.84f,
            VerticalProjectionScale = 0.66f,
            ShadowColor = new Color(0.15f, 0.12f, 0.28f, 1f),
            ShadowIntensity = 0.62f,
            BaseSoftness = 0.028f,
            TipSoftness = 0.098f,
            TipFade = 0.38f,
            SourceAlphaCutoff = 0.68f,
            ContactShadowColor = new Color(0.12f, 0.10f, 0.24f, 1f),
            ContactShadowIntensity = 0.58f,
            HasNorthCliffPlateau = false
        };
    }

    public static class MapShadowBuilderHelper
    {
        private const string CastShaderName = "ThungLungVanMoc/2D/PixelProjectedShadow";
        private const string ContactShaderName = "ThungLungVanMoc/2D/SoftMultiplyContactShadow";
        private const string ShadowMatFolder = "Assets/Materials/Shadows";

        private static readonly string[] SkipPrefixes =
        {
            "crops_", "rubble_", "teleport_dais_", "void_roots_", "prop_journal_",
            "waterfall_", "lake_", "spirit_lake_", "spirit_pond_", "criver_", "fish_", "dark_pond_", "bridge_", "stair_", "river_",
            "shrine_pebble_", "twigs_", "portal_", "altar_sword_glow", "wisp_",
            "reeds_", "mushroom_", "shadow_", "fx_", "sunbeam_", "canopy_", "void_fog_",
            "wood_pier_dock_", "forge_hearth_flame_"
        };

        private static readonly Dictionary<string, Texture2D> ReadableTexCache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static readonly Dictionary<Sprite, float> SolidBottomCache = new Dictionary<Sprite, float>();

        public static MapShadowController CreateSceneShadowController(Transform canopyAndShadowsGroup, MapShadowPreset preset)
        {
            EnsureFolderPath(ShadowMatFolder);

            Material castMat = GetOrCreateMaterial($"{ShadowMatFolder}/Mat_CastShadow_{preset.Id}.mat", CastShaderName);
            Material contactStripMat = GetOrCreateMaterial($"{ShadowMatFolder}/Mat_ContactStrip_{preset.Id}.mat", ContactShaderName);
            Material contactRadialMat = GetOrCreateMaterial($"{ShadowMatFolder}/Mat_ContactRadial_{preset.Id}.mat", ContactShaderName);

            contactStripMat.SetFloat("_UseTextureAlpha", 0.0f);
            contactStripMat.SetFloat("_EdgeFadeX", 0.05f);
            contactStripMat.SetFloat("_EdgeFadeTop", 0.10f);
            contactStripMat.SetFloat("_EdgeFadeBot", 0.85f);

            contactRadialMat.SetFloat("_UseTextureAlpha", 1.0f);
            contactRadialMat.SetFloat("_TexAlphaMax", 0.31f);

            GameObject ctrlObj = new GameObject("Map_Shadow_Settings");
            ctrlObj.transform.SetParent(canopyAndShadowsGroup, false);

            MapShadowController ctrl = ctrlObj.AddComponent<MapShadowController>();
            ctrl.castShadowMaterial = castMat;
            ctrl.contactShadowMaterial = contactStripMat;
            ctrl.contactRadialMaterial = contactRadialMat;
            ctrl.sunAzimuthDegrees = preset.SunAzimuthDegrees;
            ctrl.shadowLength = preset.ShadowLength;
            ctrl.verticalProjectionScale = preset.VerticalProjectionScale;
            ctrl.shadowColor = preset.ShadowColor;
            ctrl.shadowIntensity = preset.ShadowIntensity;
            ctrl.baseSoftness = preset.BaseSoftness;
            ctrl.tipSoftness = preset.TipSoftness;
            ctrl.tipFade = preset.TipFade;
            ctrl.sourceAlphaCutoff = preset.SourceAlphaCutoff;
            ctrl.contactShadowColor = preset.ContactShadowColor;
            ctrl.contactShadowIntensity = preset.ContactShadowIntensity;
            ctrl.ApplySettings();

            EditorUtility.SetDirty(castMat);
            EditorUtility.SetDirty(contactStripMat);
            EditorUtility.SetDirty(contactRadialMat);
            return ctrl;
        }

        /// <summary>
        /// Dat mot dai Contact Shadow Soft Multiply lien mach theo toa do o tile (0 ke ho) doc chan vach da hoac tuong da.
        /// </summary>
        public static void PlaceContactStrip(
            Transform parent,
            string name,
            Sprite stripSprite,
            Material contactStripMat,
            float xStartTile,
            float xEndTileInclusive,
            float baseY,
            float depth = 0.78f,
            string sortingLayer = "GroundDetail",
            int sortingOrder = 3)
        {
            if (stripSprite == null || contactStripMat == null) return;

            float widthWorld = (xEndTileInclusive - xStartTile) + 1.0f;
            if (widthWorld <= 0.1f) return;

            float spriteW = Mathf.Max(0.1f, stripSprite.rect.width / stripSprite.pixelsPerUnit);
            float spriteH = Mathf.Max(0.1f, stripSprite.rect.height / stripSprite.pixelsPerUnit);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0.5f * (xStartTile + xEndTileInclusive + 1.0f), baseY - depth * 0.40f, 0f);
            go.transform.localScale = new Vector3(widthWorld / spriteW, depth / spriteH, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = stripSprite;
            sr.sharedMaterial = contactStripMat;
            sr.color = Color.white;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;

            ContactShadowElement elem = go.AddComponent<ContactShadowElement>();
            elem.ApplyUVRect();
        }

        /// <summary>
        /// Dat Contact AO mem (Soft Multiply radial) ngay sat chan mong cong trinh, tuong, dai kiem hoac tru da.
        /// </summary>
        public static void PlaceContactRadial(
            Transform parent,
            string name,
            Sprite radialSprite,
            Material contactRadialMat,
            Vector3 worldPos,
            Vector2 worldScale,
            float alphaMultiplier = 1.0f,
            string sortingLayer = "GroundDetail",
            int sortingOrder = 3)
        {
            if (radialSprite == null || contactRadialMat == null) return;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = new Vector3(worldScale.x, worldScale.y, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = radialSprite;
            sr.sharedMaterial = contactRadialMat;
            sr.color = new Color(1f, 1f, 1f, alphaMultiplier);
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;

            ContactShadowElement elem = go.AddComponent<ContactShadowElement>();
            elem.ApplyUVRect();
        }

        /// <summary>
        /// Quet toan bo prop dung trong Scene va gan ProjectedSpriteShadow (bo qua nen dat, nuoc, tan cay, VFX).
        /// </summary>
        public static int AttachCastShadowsToSceneProps(MapShadowController controller, MapShadowPreset preset)
        {
            if (controller == null || controller.castShadowMaterial == null) return 0;

            int count = 0;
            SpriteRenderer[] renderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (!ShouldCastShadow(sr)) continue;

                float groundOffset = sr.GetComponentInParent<ArenHybridEquipment>() != null
                ? 0f
                : GetSolidBottomOffset(sr.sprite);

                // Cac vat the nam tren dinh vach Bac (Props_Low order 2) can bong o Props_Low order 3 de khong bi che
                string shadowLayer = "GroundDetail";
                int shadowOrder = 4;
                if (preset.HasNorthCliffPlateau)
                {
                    float wy = sr.transform.position.y;
                    bool onNorthLip = preset.Id == "Map1A"
                        ? (wy >= 17.4f && wy <= 19.6f)
                        : (wy >= 8.7f && wy <= 10.7f);
                    if (onNorthLip && sr.sortingLayerName == "Y_Sorted")
                    {
                        shadowLayer = "Props_Low";
                        shadowOrder = 3;
                    }
                }

                float opacity = ComputePerCategoryOpacity(sr.sprite.name);
                string spLower = sr.sprite.name.ToLowerInvariant();
                bool isVerticalWallRun = spLower == "fence_v" || spLower == "thorn_bramble_v";

                // Map 1D la dao noi: tranh de cac prop ngoai cung mep Dong hat bong lo lung ra vuc tham
                if (preset.Id == "Map1D" && sr.transform.position.x > 11.7f)
                {
                    opacity = Mathf.Min(opacity, 0.35f);
                }

                ProjectedSpriteShadow shadow = sr.GetComponent<ProjectedSpriteShadow>();
                if (shadow == null) shadow = sr.gameObject.AddComponent<ProjectedSpriteShadow>();
                bool useFoliageSway = preset.Id == "Map1A" &&
                                      (spLower.StartsWith("tree_", StringComparison.Ordinal) ||
                                       spLower.StartsWith("bush_", StringComparison.Ordinal));
                bool isFoliage = (spLower.StartsWith("tree_", StringComparison.Ordinal) &&
                                  !spLower.Contains("dead_gnarled")) ||
                                 spLower.StartsWith("bush_", StringComparison.Ordinal) ||
                                 spLower.StartsWith("fern_", StringComparison.Ordinal);
                bool isCampfire = spLower.StartsWith("campfire_", StringComparison.Ordinal);
                bool isLantern = spLower.Contains("lamp_") || spLower.Contains("lantern");
                bool isForge = spLower.Contains("blacksmith_forge");
                bool isBrazier = spLower.Contains("brazier");

                bool isGroundHugger = isCampfire ||
                                      spLower.StartsWith("bush_", StringComparison.Ordinal) ||
                                      spLower.StartsWith("rock_", StringComparison.Ordinal) ||
                                      spLower.StartsWith("boulder_", StringComparison.Ordinal) ||
                                      spLower.StartsWith("fern_", StringComparison.Ordinal) ||
                                      spLower.StartsWith("flowerbed_", StringComparison.Ordinal);
                float maxHeightRatio = isCampfire ? 0.515f : 1.0f;
                bool excludeFire = isCampfire || isLantern || isForge || isBrazier;
                float fireAtten = isCampfire ? 0.72f : (isBrazier ? 0.62f : (isLantern ? 0.42f : (isForge ? 0.35f : 0.0f)));
                if (isCampfire) opacity = Mathf.Min(opacity, 0.50f);
                else if (isBrazier) opacity = Mathf.Min(opacity, 0.62f);
                else if (isLantern) opacity = Mathf.Min(opacity, 0.78f);
                else if (isForge) opacity = Mathf.Min(opacity, 0.88f);

                Material sourceMat = useFoliageSway ? GetOrCreateFoliageSwayMaterial() : GetOrCreateCleanLitMaterial();
                bool stripBakedOval = ShouldStripBakedOval(spLower);
                shadow.Configure(controller.castShadowMaterial, groundOffset, shadowLayer, shadowOrder, opacity,
                    parallelWall: isVerticalWallRun, wallOffset: new Vector2(0.26f, -0.08f),
                    cleanPropMaterial: sourceMat, stripBakedOval: stripBakedOval, foliageDapple: isFoliage, groundHugger: isGroundHugger,
                    maxHeightRatio: maxHeightRatio, excludeFire: excludeFire, fireAtten: fireAtten);
                count++;
            }

            return count;
        }

        public static Material GetOrCreateCleanLitMaterial()
        {
            EnsureFolderPath("Assets/Materials/Shadows");
            return GetOrCreateMaterial("Assets/Materials/Shadows/Mat_CleanLitProp.mat", "ThungLungVanMoc/2D/Sprite-Lit-CleanProp");
        }

        public static Material GetOrCreateFoliageSwayMaterial()
        {
            EnsureFolderPath("Assets/Materials/Shadows");
            return GetOrCreateMaterial("Assets/Materials/Shadows/Mat_FoliageSway_Map1A.mat", "ThungLungVanMoc/2D/Sprite-Lit-FoliageSway");
        }

        private static bool ShouldStripBakedOval(string spriteLower)
        {
            if (string.IsNullOrEmpty(spriteLower)) return false;

            // Keep flat floor, stair, bridge, glow, aura, and ground-scatter sprites intact.
            if (spriteLower.StartsWith("teleport_dais", StringComparison.Ordinal) ||
                spriteLower.StartsWith("void_roots", StringComparison.Ordinal) ||
                spriteLower.StartsWith("courtyard_wall", StringComparison.Ordinal) ||
                spriteLower.StartsWith("shrine_floor", StringComparison.Ordinal) ||
                spriteLower.StartsWith("stair_", StringComparison.Ordinal) ||
                spriteLower.StartsWith("cliff_stair", StringComparison.Ordinal) ||
                spriteLower.StartsWith("cliff_earth", StringComparison.Ordinal) ||
                spriteLower.StartsWith("cliff_glade", StringComparison.Ordinal) ||
                spriteLower.StartsWith("cliff_corrupted", StringComparison.Ordinal) ||
                spriteLower.StartsWith("pile_", StringComparison.Ordinal) ||
                spriteLower.StartsWith("twigs_", StringComparison.Ordinal) ||
                spriteLower.StartsWith("altar_sword_glow", StringComparison.Ordinal) ||
                spriteLower.StartsWith("aren_", StringComparison.Ordinal) ||
                spriteLower.StartsWith("npc_", StringComparison.Ordinal) ||
                spriteLower.StartsWith("equip_", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static bool ShouldCastShadow(SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null) return false;
            if (sr.gameObject.name.StartsWith("_CastShadow", StringComparison.Ordinal)) return false;
            if (sr.GetComponent<ContactShadowElement>() != null) return false;
            if (sr.GetComponent<ParticleSystem>() != null) return false;

            string layer = sr.sortingLayerName;
            if (layer != "Y_Sorted" && layer != "Props_Low") return false;

            if (sr.GetComponentInParent<ArenHybridEquipment>() != null && sr.gameObject.name != "Body")
                return false;

            string spriteName = sr.sprite.name.ToLowerInvariant();
            for (int i = 0; i < SkipPrefixes.Length; i++)
            {
                if (spriteName.StartsWith(SkipPrefixes[i], StringComparison.Ordinal))
                    return false;
            }

            // Bo qua VFX prefab root & additive light/ring/beam overlays (giu bong cho brazier pedestal!)
            string goName = sr.gameObject.name;
            if (goName.StartsWith("VFX_", StringComparison.Ordinal) ||
                goName.Contains("GlowAura") ||
                goName.Contains("GlowHalo") ||
                (goName.Contains("Flame") && !goName.Contains("Brazier")))
            {
                return false;
            }
            if (spriteName.StartsWith("vfx_", StringComparison.Ordinal) &&
                !spriteName.Contains("pedestal") &&
                !spriteName.Contains("brazier"))
            {
                return false;
            }

            return true;
        }

        private static float ComputePerCategoryOpacity(string spriteName)
        {
            string lower = spriteName.ToLowerInvariant();
            if (lower.StartsWith("fence_", StringComparison.Ordinal) || lower.StartsWith("cliff_fence_", StringComparison.Ordinal))
                return 0.88f;
            if (lower.StartsWith("bush_", StringComparison.Ordinal) ||
                lower.StartsWith("reeds_", StringComparison.Ordinal) ||
                lower.StartsWith("fern_", StringComparison.Ordinal) ||
                lower.StartsWith("flowerbed_", StringComparison.Ordinal))
                return 0.72f;
            if (lower.StartsWith("rock_", StringComparison.Ordinal) || lower.StartsWith("boulder_", StringComparison.Ordinal))
                return 0.76f;
            return 1.0f;
        }

        private static float GetSolidBottomOffset(Sprite sprite)
        {
            if (sprite == null) return 0f;
            if (SolidBottomCache.TryGetValue(sprite, out float cached)) return cached;

            float result = sprite.bounds.min.y;
            Texture2D readableTex = GetReadableTextureCopy(sprite.texture);
            if (readableTex != null)
            {
                Rect r = sprite.textureRect;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(r.x), 0, readableTex.width - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(r.x + r.width), 0, readableTex.width);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(r.y), 0, readableTex.height - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(r.y + r.height), 0, readableTex.height);

                Color32[] pixels = readableTex.GetPixels32();
                int texW = readableTex.width;
                int solidRowOffset = 0;
                bool found = false;

                for (int y = y0; y < y1; y++)
                {
                    int rowBase = y * texW;
                    for (int x = x0; x < x1; x++)
                    {
                        if (pixels[rowBase + x].a >= 165)
                        {
                            solidRowOffset = y - y0;
                            found = true;
                            break;
                        }
                    }
                    if (found) break;
                }

                if (found)
                {
                    result = sprite.bounds.min.y + (solidRowOffset / sprite.pixelsPerUnit);
                }
            }

            SolidBottomCache[sprite] = result;
            return result;
        }

        private static Texture2D GetReadableTextureCopy(Texture2D source)
        {
            if (source == null) return null;
            string assetPath = AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(assetPath)) return null;

            if (ReadableTexCache.TryGetValue(assetPath, out Texture2D cached) && cached != null)
                return cached;

            if (!File.Exists(assetPath)) return null;
            byte[] bytes = File.ReadAllBytes(assetPath);
            Texture2D copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!copy.LoadImage(bytes))
            {
                UnityEngine.Object.DestroyImmediate(copy);
                return null;
            }
            copy.hideFlags = HideFlags.HideAndDontSave;
            ReadableTexCache[assetPath] = copy;
            return copy;
        }

        private static Material GetOrCreateMaterial(string matPath, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[MapShadowBuilderHelper] Khong tim thay shader: {shaderName}");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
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
