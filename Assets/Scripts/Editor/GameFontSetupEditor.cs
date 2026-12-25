using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Configures high-clarity TrueTypeFontImporter settings (HintedSmooth, padded atlas to stop bleed)
    /// for the unified Roboto family (Roboto-Black, Roboto-Bold, Roboto-Medium) and wires
    /// Assets/Resources/GameFontConfig.asset.
    /// </summary>
    public static class GameFontSetupEditor
    {
        public const string DisplayFontPath = "Assets/Fonts/Roboto-Black.ttf";
        public const string UiBoldFontPath = "Assets/Fonts/Roboto-Bold.ttf";
        public const string UiBodyFontPath = "Assets/Fonts/Roboto-Medium.ttf";
        public const string ConfigAssetPath = "Assets/Resources/GameFontConfig.asset";

        [MenuItem("ThungLungVanMoc/Audio & UI/Sync Game Fonts (Roboto Crisp)", priority = 90)]
        public static Font EnsureFontConfigured()
        {
            Font displayFont = ConfigureFontAsset(DisplayFontPath, FontRenderingMode.HintedSmooth, padding: 4);
            Font boldFont = ConfigureFontAsset(UiBoldFontPath, FontRenderingMode.HintedSmooth, padding: 4);
            Font bodyFont = ConfigureFontAsset(UiBodyFontPath, FontRenderingMode.HintedSmooth, padding: 4);

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            GameFontConfig cfg = AssetDatabase.LoadAssetAtPath<GameFontConfig>(ConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameFontConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            }

            cfg.primaryFont = displayFont;
            cfg.uiBoldFont = boldFont;
            cfg.uiBodyFont = bodyFont;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return displayFont;
        }

        private static Font ConfigureFontAsset(string path, FontRenderingMode renderMode, int padding)
        {
            if (AssetDatabase.LoadAssetAtPath<Font>(path) == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            TrueTypeFontImporter imp = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
            if (imp != null)
            {
                bool dirty = false;
                if (imp.fontRenderingMode != renderMode)
                {
                    imp.fontRenderingMode = renderMode;
                    dirty = true;
                }
                if (imp.fontTextureCase != FontTextureCase.Dynamic)
                {
                    imp.fontTextureCase = FontTextureCase.Dynamic;
                    dirty = true;
                }
                if (!imp.includeFontData)
                {
                    imp.includeFontData = true;
                    dirty = true;
                }
                if (imp.characterPadding != padding)
                {
                    imp.characterPadding = padding;
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
            }

            Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null)
            {
                Debug.LogWarning($"[GameFontSetupEditor] Khong nap duoc font tai: {path}");
            }
            return font;
        }
    }
}
