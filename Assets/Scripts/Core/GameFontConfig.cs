using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Centralized runtime font registry loaded from Assets/Resources/GameFontConfig.asset (Roboto family):
    /// - DisplayFont (Roboto-Black.ttf): bold titles, headings, and floating combat numbers.
    /// - UiBoldFont (Roboto-Bold.ttf): razor-sharp Vietnamese HUD stats, tabs, buttons, and prompts.
    /// - UiBodyFont (Roboto-Medium.ttf): razor-sharp Vietnamese descriptions, subtitles, and hints.
    /// </summary>
    [CreateAssetMenu(menuName = "ThungLungVanMoc/UI/Game Font Config", fileName = "GameFontConfig")]
    public sealed class GameFontConfig : ScriptableObject
    {
        public Font primaryFont;
        public Font uiBoldFont;
        public Font uiBodyFont;
    }

    public static class GameFontProvider
    {
        private static GameFontConfig _config;
        private static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _config = null;
            _loaded = false;
        }

        private static GameFontConfig EnsureConfig()
        {
            if (!_loaded)
            {
                _loaded = true;
                _config = Resources.Load<GameFontConfig>("GameFontConfig");
            }
            return _config;
        }

        /// <summary>
        /// Pixel display font (dearpix-1-94.otf) for large headings, titles, and floating damage numbers.
        /// </summary>
        public static Font DisplayFont
        {
            get
            {
                GameFontConfig cfg = EnsureConfig();
                if (cfg != null && cfg.primaryFont != null) return cfg.primaryFont;
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>
        /// Alias kept for backward compatibility (maps to DisplayFont).
        /// </summary>
        public static Font PrimaryFont => DisplayFont;

        /// <summary>
        /// Crisp Vietnamese bold UI font (Roboto-Bold.ttf) for HUD stats, buttons, tabs, and prompts.
        /// </summary>
        public static Font UiBoldFont
        {
            get
            {
                GameFontConfig cfg = EnsureConfig();
                if (cfg != null && cfg.uiBoldFont != null) return cfg.uiBoldFont;
                if (cfg != null && cfg.uiBodyFont != null) return cfg.uiBodyFont;
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>
        /// Crisp Vietnamese body UI font (Roboto-Medium.ttf) for descriptions, subtitles, and tooltips.
        /// </summary>
        public static Font UiBodyFont
        {
            get
            {
                GameFontConfig cfg = EnsureConfig();
                if (cfg != null && cfg.uiBodyFont != null) return cfg.uiBodyFont;
                if (cfg != null && cfg.uiBoldFont != null) return cfg.uiBoldFont;
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>
        /// Assigns DisplayFont AND its matching font atlas material to a world-space TextMesh
        /// so glyphs never render as corrupted solid blocks.
        /// </summary>
        public static void ApplyToTextMesh(TextMesh tm)
        {
            if (tm == null) return;
            Font font = DisplayFont;
            if (font == null) return;
            tm.font = font;
            MeshRenderer mr = tm.GetComponent<MeshRenderer>();
            if (mr != null && font.material != null)
            {
                mr.sharedMaterial = font.material;
            }
        }
    }
}
