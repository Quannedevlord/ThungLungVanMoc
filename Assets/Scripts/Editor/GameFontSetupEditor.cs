using ThungLungVanMoc.Systems;
using UnityEditor;
using UnityEngine;

namespace ThungLungVanMoc.EditorTools
{
    /// <summary>
    /// Imports Assets/Fonts/dearpix-1-94.otf with crisp pixel-font raster settings and wires
    /// Assets/Resources/GameFontConfig.asset so all runtime UI/HUD/TextMesh scripts use it automatically.
    /// </summary>
    public static class GameFontSetupEditor
    {
        public const string FontAssetPath = "Assets/Fonts/dearpix-1-94.otf";
        public const string ConfigAssetPath = "Assets/Resources/GameFontConfig.asset";

        [MenuItem("ThungLungVanMoc/Audio & UI/Sync Game Font (dearpix-1-94)", priority = 90)]
        public static Font EnsureFontConfigured()
        {
            AssetDatabase.ImportAsset(FontAssetPath, ImportAssetOptions.ForceUpdate);
            TrueTypeFontImporter imp = AssetImporter.GetAtPath(FontAssetPath) as TrueTypeFontImporter;
            if (imp != null)
            {
                bool dirty = false;
                // Smooth preserves dearpix's crisp pixel shapes while preventing broken/dropped 1px stems at scaled resolutions!
                if (imp.fontRenderingMode != FontRenderingMode.Smooth)
                {
                    imp.fontRenderingMode = FontRenderingMode.Smooth;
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
                if (dirty) imp.SaveAndReimport();
            }

            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontAssetPath);
            if (font == null)
            {
                Debug.LogError($"[GameFontSetupEditor] Khong nap duoc font tai: {FontAssetPath}");
                return null;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            GameFontConfig cfg = AssetDatabase.LoadAssetAtPath<GameFontConfig>(ConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameFontConfig>();
                cfg.primaryFont = font;
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            }
            else if (cfg.primaryFont != font)
            {
                cfg.primaryFont = font;
                EditorUtility.SetDirty(cfg);
            }

            AssetDatabase.SaveAssets();
            return font;
        }
    }
}
