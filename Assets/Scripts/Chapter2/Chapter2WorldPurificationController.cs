using System;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Automatically purifies and illuminates ALL Chapter 2 scenes (Map 2A, Map 2B, Map 2C, Map 2D)
    /// to match the radiant sunlit restored ending of Map 2D whenever Boss 2 ("Hộ Vệ Cổ Thụ") is defeated!
    /// - Warm sunlit golden-emerald Global Light 2D (matching AncientTreeArenaAtmosphere restored state)
    /// - Banishes dark Void Mist &amp; gloomy canopy tint overlays
    /// - Transforms ambient Void particles into golden pollen &amp; lush emerald-gold petals
    /// - Amplifies diagonal warm golden morning sunbeams &amp; brightens foreground parallax boughs
    /// - Clones runtime URP Volume profile (never dirties disk assets) to clear dark vignette &amp; lift brightness
    /// - Purifies lingering violet corruption point lights into serene jade/gold woodland glow
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2WorldPurificationController : MonoBehaviour
    {
        private static Chapter2WorldPurificationController _instance;

        private static readonly Color RestoredGlobalLightColor = new Color(1.00f, 0.97f, 0.86f, 1f);
        private const float RestoredGlobalLightIntensity = 1.15f;
        private static readonly Color RestoredCameraBg = new Color(34f / 255f, 66f / 255f, 46f / 255f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            GameObject host = new GameObject("[Chapter2WorldPurificationController]");
            _instance = host.AddComponent<Chapter2WorldPurificationController>();
            DontDestroyOnLoad(host);
            _instance.ApplyIfChapter2Purified(SceneManager.GetActiveScene().name);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (transform.parent != null) transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyIfChapter2Purified(scene.name);
        }

        public static bool IsChapter2Purified =>
            PlayerProgressState.HasInstance &&
            PlayerProgressState.Instance.IsBossDefeated(Chapter2Constants.Map2DBossId);

        public static bool IsChapter2ExplorationScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return string.Equals(sceneName, Chapter2Constants.SceneMap2A, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sceneName, Chapter2Constants.SceneMap2B, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sceneName, Chapter2Constants.SceneMap2C, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsAnyChapter2Scene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return IsChapter2ExplorationScene(sceneName)
                || string.Equals(sceneName, Chapter2Constants.SceneMap2D, StringComparison.OrdinalIgnoreCase);
        }

        public static void RefreshActiveScene()
        {
            if (_instance != null)
                _instance.ApplyIfChapter2Purified(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Clears all dark screen-edge overlays across ANY purified Chapter 2 scene (2A, 2B, 2C, 2D):
        /// - Hides the 4 dark corner foliage silhouettes (Chapter2Pseudo25DDepth)
        /// - Disables dark Vignette &amp; murky shadow SplitToning on runtime-cloned URP VolumeProfile
        /// </summary>
        public static void ApplyCleanSunlitScreenState()
        {
            if (!Application.isPlaying) return;

            Chapter2Pseudo25DDepth[] depthCtrls = FindObjectsByType<Chapter2Pseudo25DDepth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < depthCtrls.Length; i++)
            {
                if (depthCtrls[i] != null) depthCtrls[i].SetPurifiedSunlight(true);
            }

            Volume[] vols = FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < vols.Length; i++)
            {
                Volume v = vols[i];
                if (v == null || v.sharedProfile == null) continue;
                if (v.gameObject.name.IndexOf("Chapter2", StringComparison.OrdinalIgnoreCase) < 0) continue;

                VolumeProfile runtimeProf = Instantiate(v.sharedProfile);
                if (runtimeProf.TryGet(out Vignette vig))
                {
                    vig.active = false;
                    vig.intensity.Override(0f);
                }
                if (runtimeProf.TryGet(out SplitToning split))
                {
                    split.active = false;
                }
                if (runtimeProf.TryGet(out ColorAdjustments ca))
                {
                    ca.postExposure.Override(0.16f);
                    ca.saturation.Override(10f);
                    ca.colorFilter.Override(new Color(1.0f, 0.99f, 0.94f, 1f));
                }
                if (runtimeProf.TryGet(out Bloom bloom))
                {
                    bloom.tint.Override(new Color(1.0f, 0.96f, 0.80f, 1f));
                    bloom.intensity.Override(Mathf.Clamp(bloom.intensity.value * 1.10f, 0.25f, 0.58f));
                }
                v.profile = runtimeProf;
            }
        }

        private void ApplyIfChapter2Purified(string sceneName)
        {
            if (!Application.isPlaying || !IsChapter2Purified) return;
            if (!IsAnyChapter2Scene(sceneName)) return;

            // Always remove dark screen-edge overlays, dark corner foliage blobs & Vignette on ALL 4 Chapter 2 maps (2A, 2B, 2C, 2D)!
            ApplyCleanSunlitScreenState();

            // Map 2D manages its own Global Light, restored Altar, 7 Sunbeams & Petals via AncientTreeArenaAtmosphere.
            if (!IsChapter2ExplorationScene(sceneName)) return;

            // 1. Radiant sunlit Global Light 2D matching Map 2D's purified ending!
            Light2D[] allLights = FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                Light2D l = allLights[i];
                if (l == null) continue;
                if (l.lightType == Light2D.LightType.Global)
                {
                    l.color = RestoredGlobalLightColor;
                    l.intensity = RestoredGlobalLightIntensity;
                }
                else
                {
                    // Gently purify ambient violet corruption lights (e.g. mushrooms/tablets/shrines) into serene emerald-gold,
                    // while leaving hostile hazard/enemy lights readable.
                    string n = l.gameObject.name;
                    bool isHazard = n.IndexOf("Poison", StringComparison.OrdinalIgnoreCase) >= 0
                                 || n.IndexOf("Geyser", StringComparison.OrdinalIgnoreCase) >= 0
                                 || n.IndexOf("Enemy", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isHazard && l.color.b > 0.68f && l.color.r > 0.48f && l.color.g < 0.56f)
                    {
                        l.color = new Color(0.56f, 0.98f, 0.76f, 1f);
                        l.intensity = Mathf.Max(l.intensity, 0.65f);
                    }
                }
            }

            // 2. Banish dark Void Mist / Canopy Shadow Overlays across Map 2A, 2B & 2C (matched by name OR shader)!
            SpriteRenderer[] srs = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < srs.Length; i++)
            {
                SpriteRenderer sr = srs[i];
                if (sr == null) continue;
                string goName = sr.gameObject.name;
                string shName = (sr.sharedMaterial != null && sr.sharedMaterial.shader != null) ? sr.sharedMaterial.shader.name : string.Empty;
                bool isMistOverlay = goName.IndexOf("CanopyAndMist_Overlay", StringComparison.OrdinalIgnoreCase) >= 0
                                  || goName.IndexOf("VoidMist_Overlay", StringComparison.OrdinalIgnoreCase) >= 0
                                  || shName.IndexOf("WhisperingAtmosphere", StringComparison.OrdinalIgnoreCase) >= 0
                                  || shName.IndexOf("VoidMist", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isMistOverlay)
                {
                    sr.gameObject.SetActive(false);
                }
            }

            // 3. Upgrade ambient particles (Void Mist -> Golden Pollen & Sunlit Emerald-Gold Petals)
            Chapter2ForestAtmosphereFX[] atmoFxs = FindObjectsByType<Chapter2ForestAtmosphereFX>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < atmoFxs.Length; i++)
            {
                if (atmoFxs[i] != null) atmoFxs[i].ApplyPurifiedForestMode();
            }

            // 4. Lift Camera background color cleanly to sunlit forest green
            Camera cam = Camera.main;
            if (cam != null) cam.backgroundColor = RestoredCameraBg;

            // 5. Crossfade BGM gently to serene sunlit theme so exploring the cleansed Whispering Woods feels reborn!
            if (GameAudioManager.Instance != null && GameAudioManager.Instance.Library != null && GameAudioManager.Instance.Library.bgmMap1ADay != null)
            {
                GameAudioManager.Instance.CrossfadeBgmTo(GameAudioManager.Instance.Library.bgmMap1ADay, 1.4f);
            }
        }
    }
}
