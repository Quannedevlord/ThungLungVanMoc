using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum GameDisplayMode
    {
        Fullscreen = 0,
        Borderless = 1,
        Windowed = 2
    }

    /// <summary>
    /// Persistent central settings manager for Thung Lung Van Moc.
    /// Handles Audio (Master/BGM/SFX/Mute/MuteUnfocused), Display (Mode/Resolution/VSync/FPS/Quality),
    /// and Gameplay (Screen Shake, Damage Numbers, Time-of-Day Clock HUD), persisted via PlayerPrefs.
    /// Automatically initializes before the first scene loads.
    /// </summary>
    public static class GameSettingsManager
    {
        private const string KeyMasterVol = "TLVM_Set_MasterVol";
        private const string KeyBgmVol = "TLVM_Set_BgmVol";
        private const string KeySfxVol = "TLVM_Set_SfxVol";
        private const string KeyMuted = "TLVM_Set_Muted";
        private const string KeyMuteUnfocused = "TLVM_Set_MuteUnfocused";

        private const string KeyDisplayMode = "TLVM_Set_DisplayMode";
        private const string KeyResIndex = "TLVM_Set_ResIndex";
        private const string KeyVSync = "TLVM_Set_VSync";
        private const string KeyFpsIndex = "TLVM_Set_FpsIndex";
        private const string KeyQualityIndex = "TLVM_Set_QualityIndex";

        private const string KeyShakeLevel = "TLVM_Set_ShakeLevel";
        private const string KeyShowDmg = "TLVM_Set_ShowDamageNumbers";
        private const string KeyShowClock = "TLVM_Set_ShowClockHud";

        public static readonly Vector2Int[] ResolutionPresets = BuildResolutionPresets();
        public static readonly int[] FpsLimits = { 30, 60, 120, -1 };
        public static readonly string[] FpsLabels = { "30 FPS", "60 FPS", "120 FPS", "Không giới hạn" };
        public static readonly string[] DisplayModeLabels = { "Toàn màn hình", "Không viền", "Cửa sổ" };
        public static readonly string[] QualityLabels = { "Thấp", "Trung bình", "Cao" };
        public static readonly string[] ShakeLabels = { "Tắt", "Nhẹ", "Chuẩn", "Mạnh" };
        private static readonly float[] ShakeMultipliers = { 0.0f, 0.50f, 1.0f, 1.40f };

        private static bool _initialized;

        public static float MasterVolume { get; private set; } = 1.0f;
        public static float BgmVolume { get; private set; } = 0.72f;
        public static float SfxVolume { get; private set; } = 0.90f;
        public static bool MasterMuted { get; private set; } = false;
        public static bool MuteWhenUnfocused { get; private set; } = false;

        public static GameDisplayMode DisplayMode { get; private set; } = GameDisplayMode.Borderless;
        public static int ResolutionIndex { get; private set; } = 0;
        public static bool VSyncEnabled { get; private set; } = true;
        public static int FpsLimitIndex { get; private set; } = 1; // 60 FPS
        public static int QualityIndex { get; private set; } = 2;  // Cao

        public static int ScreenShakeLevel { get; private set; } = 2; // Chuẩn
        public static bool ShowDamageNumbers { get; private set; } = true;
        public static bool ShowClockHud { get; private set; } = true;

        public static float ScreenShakeMultiplier =>
            ShakeMultipliers[Mathf.Clamp(ScreenShakeLevel, 0, ShakeMultipliers.Length - 1)];

        public static event Action OnSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _initialized = false;
            OnSettingsChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            LoadFromPrefs();
            ApplyAudioSettings();
            ApplyPerformanceSettings();
            EnsureFocusWatcher();
        }

        private static Vector2Int[] BuildResolutionPresets()
        {
            List<Vector2Int> list = new List<Vector2Int>
            {
                new Vector2Int(1280, 720),
                new Vector2Int(1600, 900),
                new Vector2Int(1920, 1080),
            };
            int natW = Display.main != null ? Display.main.systemWidth : Screen.currentResolution.width;
            int natH = Display.main != null ? Display.main.systemHeight : Screen.currentResolution.height;
            if (natW >= 2560 && natH >= 1440)
            {
                list.Add(new Vector2Int(2560, 1440));
            }
            return list.ToArray();
        }

        public static string GetResolutionLabel(int index)
        {
            Vector2Int res = ResolutionPresets[Mathf.Clamp(index, 0, ResolutionPresets.Length - 1)];
            return $"{res.x} × {res.y}";
        }

        private static int DefaultResolutionIndex()
        {
            // Prefer 1920x1080 if present, otherwise highest preset
            for (int i = 0; i < ResolutionPresets.Length; i++)
            {
                if (ResolutionPresets[i].x == 1920 && ResolutionPresets[i].y == 1080)
                    return i;
            }
            return Mathf.Max(0, ResolutionPresets.Length - 1);
        }

        public static void LoadFromPrefs()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, 1.0f));
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgmVol, 0.72f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 0.90f));
            MasterMuted = PlayerPrefs.GetInt(KeyMuted, 0) != 0;
            MuteWhenUnfocused = PlayerPrefs.GetInt(KeyMuteUnfocused, 0) != 0;

            DisplayMode = (GameDisplayMode)Mathf.Clamp(PlayerPrefs.GetInt(KeyDisplayMode, (int)GameDisplayMode.Borderless), 0, 2);
            ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyResIndex, DefaultResolutionIndex()), 0, ResolutionPresets.Length - 1);
            VSyncEnabled = PlayerPrefs.GetInt(KeyVSync, 1) != 0;
            FpsLimitIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyFpsIndex, 1), 0, FpsLimits.Length - 1);
            QualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyQualityIndex, 2), 0, QualityLabels.Length - 1);

            ScreenShakeLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyShakeLevel, 2), 0, ShakeLabels.Length - 1);
            ShowDamageNumbers = PlayerPrefs.GetInt(KeyShowDmg, 1) != 0;
            ShowClockHud = PlayerPrefs.GetInt(KeyShowClock, 1) != 0;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(KeyMasterVol, MasterVolume);
            PlayerPrefs.SetFloat(KeyBgmVol, BgmVolume);
            PlayerPrefs.SetFloat(KeySfxVol, SfxVolume);
            PlayerPrefs.SetInt(KeyMuted, MasterMuted ? 1 : 0);
            PlayerPrefs.SetInt(KeyMuteUnfocused, MuteWhenUnfocused ? 1 : 0);

            PlayerPrefs.SetInt(KeyDisplayMode, (int)DisplayMode);
            PlayerPrefs.SetInt(KeyResIndex, ResolutionIndex);
            PlayerPrefs.SetInt(KeyVSync, VSyncEnabled ? 1 : 0);
            PlayerPrefs.SetInt(KeyFpsIndex, FpsLimitIndex);
            PlayerPrefs.SetInt(KeyQualityIndex, QualityIndex);

            PlayerPrefs.SetInt(KeyShakeLevel, ScreenShakeLevel);
            PlayerPrefs.SetInt(KeyShowDmg, ShowDamageNumbers ? 1 : 0);
            PlayerPrefs.SetInt(KeyShowClock, ShowClockHud ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetAudio(float master, float bgm, float sfx, bool muted, bool muteUnfocused)
        {
            EnsureInitialized();
            MasterVolume = Mathf.Clamp01(master);
            BgmVolume = Mathf.Clamp01(bgm);
            SfxVolume = Mathf.Clamp01(sfx);
            MasterMuted = muted;
            MuteWhenUnfocused = muteUnfocused;
            ApplyAudioSettings();
            Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetDisplay(GameDisplayMode mode, int resIndex, bool vsync, int fpsIndex, int qualityIndex, bool applyScreenResolution = true)
        {
            EnsureInitialized();
            DisplayMode = mode;
            ResolutionIndex = Mathf.Clamp(resIndex, 0, ResolutionPresets.Length - 1);
            VSyncEnabled = vsync;
            FpsLimitIndex = Mathf.Clamp(fpsIndex, 0, FpsLimits.Length - 1);
            QualityIndex = Mathf.Clamp(qualityIndex, 0, QualityLabels.Length - 1);
            ApplyPerformanceSettings();
            if (applyScreenResolution)
            {
                ApplyDisplayResolution();
            }
            Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetGameplay(int shakeLevel, bool showDamageNumbers, bool showClockHud)
        {
            EnsureInitialized();
            ScreenShakeLevel = Mathf.Clamp(shakeLevel, 0, ShakeLabels.Length - 1);
            ShowDamageNumbers = showDamageNumbers;
            ShowClockHud = showClockHud;
            Save();
            OnSettingsChanged?.Invoke();
        }

        public static void ResetToDefaults(bool applyScreenResolution = false)
        {
            EnsureInitialized();
            MasterVolume = 1.0f;
            BgmVolume = 0.72f;
            SfxVolume = 0.90f;
            MasterMuted = false;
            MuteWhenUnfocused = false;

            DisplayMode = GameDisplayMode.Borderless;
            ResolutionIndex = DefaultResolutionIndex();
            VSyncEnabled = true;
            FpsLimitIndex = 1;
            QualityIndex = 2;

            ScreenShakeLevel = 2;
            ShowDamageNumbers = true;
            ShowClockHud = true;

            ApplyAudioSettings();
            ApplyPerformanceSettings();
            if (applyScreenResolution) ApplyDisplayResolution();
            Save();
            OnSettingsChanged?.Invoke();
        }

        public static void ApplyAudioSettings()
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.ApplySettingsMix(MasterVolume, BgmVolume, SfxVolume, MasterMuted);
            }
            if (!MuteWhenUnfocused || Application.isFocused)
            {
                AudioListener.volume = MasterMuted ? 0f : 1f;
            }
        }

        public static void ApplyPerformanceSettings()
        {
            int levelCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (levelCount > 0)
            {
                int mapped = QualityIndex == 0
                    ? 0
                    : (QualityIndex == 1 ? Mathf.Clamp(levelCount / 2, 0, levelCount - 1) : levelCount - 1);
                if (QualitySettings.GetQualityLevel() != mapped)
                {
                    QualitySettings.SetQualityLevel(mapped, applyExpensiveChanges: false);
                }
            }

            // Apply VSync & FPS AFTER SetQualityLevel because SetQualityLevel resets vSyncCount to the quality preset default!
            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            Application.targetFrameRate = VSyncEnabled ? -1 : FpsLimits[Mathf.Clamp(FpsLimitIndex, 0, FpsLimits.Length - 1)];
        }

        public static void ApplyDisplayResolution()
        {
            if (Application.isEditor) return; // Never resize the Unity Editor Game View window unexpectedly

            Vector2Int res = ResolutionPresets[Mathf.Clamp(ResolutionIndex, 0, ResolutionPresets.Length - 1)];
            FullScreenMode fsMode = DisplayMode switch
            {
                GameDisplayMode.Fullscreen => FullScreenMode.ExclusiveFullScreen,
                GameDisplayMode.Borderless => FullScreenMode.FullScreenWindow,
                _ => FullScreenMode.Windowed
            };
            Screen.SetResolution(res.x, res.y, fsMode);
        }

        private static void EnsureFocusWatcher()
        {
            if (!Application.isPlaying) return;
            if (UnityEngine.Object.FindAnyObjectByType<GameSettingsFocusWatcher>() != null) return;
            GameObject go = new GameObject("[GameSettingsWatcher]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<GameSettingsFocusWatcher>();
        }
    }

    internal sealed class GameSettingsFocusWatcher : MonoBehaviour
    {
        private void OnApplicationFocus(bool hasFocus)
        {
            if (GameSettingsManager.MasterMuted)
            {
                AudioListener.volume = 0f;
                return;
            }
            AudioListener.volume = (!hasFocus && GameSettingsManager.MuteWhenUnfocused) ? 0f : 1f;
        }
    }
}
