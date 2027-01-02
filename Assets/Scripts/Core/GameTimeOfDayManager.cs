using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ThungLungVanMoc.Systems
{
    public enum TimePeriod
    {
        Sang = 0,  // Morning (05:30 - 10:30)
        Trua = 1,  // Noon    (10:30 - 15:30)
        Chieu = 2, // Sunset  (15:30 - 19:00)
        Toi = 3    // Night   (19:00 - 05:30)
    }

    /// <summary>
    /// Persistent 4-period Day/Night Time-of-Day controller (Sáng / Trưa / Chiều / Tối) for outdoor maps
    /// (Map1A_MocKhe &amp; Map1B_SwordGlade). Smoothly coordinates Global Light 2D, dynamic sun shadows,
    /// cloud/sun atmosphere overlays, village lanterns/windows/halos, and all crystal water shaders.
    /// Leaves cursed/boss maps (Map1C, Map1D) completely untouched in their signature atmosphere.
    /// Hotkeys (New Input System): F5=Sáng, F6=Trưa, F7=Chiều, F8=Tối, F9=Pause/Resume.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameTimeOfDayManager : MonoBehaviour
    {
        public static GameTimeOfDayManager Instance { get; private set; }

        [Header("Clock Settings")]
        [Range(0f, 24f)]
        [SerializeField] private float timeHours = 11.5f;

        [Tooltip("Real-world seconds for a full 24-hour cycle (360s = 6 minutes).")]
        [SerializeField] private float realSecondsPerFullDay = 360f;

        [SerializeField] private bool isPaused = false;
        [SerializeField] private bool enableTestHotkeys = true;

        private struct KeyframeState
        {
            public float hour;
            public Color lightColor;
            public float lightIntensity;
            public float nightAmount;
            public float sunsetAmount;
            public float morningAmount;
            public float sunAzimuth;
            public float shadowLength;
            public float shadowIntensity;
            public Color shadowColor;
            public float lanternScale;
            public float haloScale;
            public float cloudOpacity;
            public Color cloudColor;
            public float sunRayStrength;
            public Color sunColor;
        }

        private static readonly KeyframeState[] Keys =
        {
            new KeyframeState
            {
                hour = 0.0f,
                lightColor = new Color(0.32f, 0.42f, 0.72f, 1f), lightIntensity = 0.40f,
                nightAmount = 1.0f, sunsetAmount = 0.0f, morningAmount = 0.0f,
                sunAzimuth = 152f, shadowLength = 0.56f, shadowIntensity = 0.28f,
                shadowColor = new Color(0.08f, 0.12f, 0.28f, 1f),
                lanternScale = 1.65f, haloScale = 1.55f,
                cloudOpacity = 0.34f, cloudColor = new Color(0.18f, 0.24f, 0.46f, 1f),
                sunRayStrength = 0.0f, sunColor = new Color(0.55f, 0.70f, 1.0f, 1f)
            },
            new KeyframeState
            {
                hour = 4.5f,
                lightColor = new Color(0.32f, 0.42f, 0.72f, 1f), lightIntensity = 0.40f,
                nightAmount = 1.0f, sunsetAmount = 0.0f, morningAmount = 0.0f,
                sunAzimuth = 152f, shadowLength = 0.56f, shadowIntensity = 0.28f,
                shadowColor = new Color(0.08f, 0.12f, 0.28f, 1f),
                lanternScale = 1.65f, haloScale = 1.55f,
                cloudOpacity = 0.34f, cloudColor = new Color(0.18f, 0.24f, 0.46f, 1f),
                sunRayStrength = 0.0f, sunColor = new Color(0.55f, 0.70f, 1.0f, 1f)
            },
            new KeyframeState
            {
                hour = 6.0f,
                lightColor = new Color(1.00f, 0.82f, 0.68f, 1f), lightIntensity = 0.74f,
                nightAmount = 0.18f, sunsetAmount = 0.26f, morningAmount = 0.85f,
                sunAzimuth = 112f, shadowLength = 0.94f, shadowIntensity = 0.58f,
                shadowColor = new Color(0.24f, 0.24f, 0.36f, 1f),
                lanternScale = 0.90f, haloScale = 0.92f,
                cloudOpacity = 0.52f, cloudColor = new Color(0.42f, 0.48f, 0.68f, 1f),
                sunRayStrength = 0.090f, sunColor = new Color(1.00f, 0.82f, 0.62f, 1f)
            },
            new KeyframeState
            {
                hour = 7.5f,
                lightColor = new Color(1.00f, 0.94f, 0.84f, 1f), lightIntensity = 0.88f,
                nightAmount = 0.0f, sunsetAmount = 0.0f, morningAmount = 1.0f,
                sunAzimuth = 124f, shadowLength = 0.86f, shadowIntensity = 0.70f,
                shadowColor = new Color(0.18f, 0.28f, 0.32f, 1f),
                lanternScale = 0.52f, haloScale = 0.58f,
                cloudOpacity = 0.68f, cloudColor = new Color(0.38f, 0.50f, 0.72f, 1f),
                sunRayStrength = 0.085f, sunColor = new Color(1.00f, 0.92f, 0.72f, 1f)
            },
            new KeyframeState
            {
                hour = 11.5f,
                lightColor = new Color(1.00f, 0.975f, 0.915f, 1f), lightIntensity = 0.97f,
                nightAmount = 0.0f, sunsetAmount = 0.0f, morningAmount = 0.0f,
                sunAzimuth = 148f, shadowLength = 0.72f, shadowIntensity = 0.80f,
                shadowColor = new Color(0.12f, 0.25f, 0.25f, 1f),
                lanternScale = 0.44f, haloScale = 0.52f,
                cloudOpacity = 0.76f, cloudColor = new Color(0.36f, 0.48f, 0.70f, 1f),
                sunRayStrength = 0.065f, sunColor = new Color(1.00f, 0.90f, 0.64f, 1f)
            },
            new KeyframeState
            {
                hour = 15.0f,
                lightColor = new Color(1.00f, 0.95f, 0.85f, 1f), lightIntensity = 0.92f,
                nightAmount = 0.0f, sunsetAmount = 0.16f, morningAmount = 0.0f,
                sunAzimuth = 166f, shadowLength = 0.78f, shadowIntensity = 0.76f,
                shadowColor = new Color(0.18f, 0.24f, 0.28f, 1f),
                lanternScale = 0.58f, haloScale = 0.65f,
                cloudOpacity = 0.72f, cloudColor = new Color(0.40f, 0.46f, 0.66f, 1f),
                sunRayStrength = 0.075f, sunColor = new Color(1.00f, 0.86f, 0.58f, 1f)
            },
            new KeyframeState
            {
                hour = 17.25f,
                lightColor = new Color(1.00f, 0.72f, 0.48f, 1f), lightIntensity = 0.78f,
                nightAmount = 0.06f, sunsetAmount = 1.0f, morningAmount = 0.0f,
                sunAzimuth = 198f, shadowLength = 1.04f, shadowIntensity = 0.68f,
                shadowColor = new Color(0.30f, 0.18f, 0.30f, 1f),
                lanternScale = 1.25f, haloScale = 1.28f,
                cloudOpacity = 0.56f, cloudColor = new Color(0.48f, 0.32f, 0.46f, 1f),
                sunRayStrength = 0.115f, sunColor = new Color(1.00f, 0.68f, 0.34f, 1f)
            },
            new KeyframeState
            {
                hour = 18.75f,
                lightColor = new Color(0.56f, 0.48f, 0.70f, 1f), lightIntensity = 0.52f,
                nightAmount = 0.66f, sunsetAmount = 0.45f, morningAmount = 0.0f,
                sunAzimuth = 214f, shadowLength = 0.84f, shadowIntensity = 0.40f,
                shadowColor = new Color(0.16f, 0.15f, 0.32f, 1f),
                lanternScale = 1.52f, haloScale = 1.48f,
                cloudOpacity = 0.42f, cloudColor = new Color(0.24f, 0.26f, 0.46f, 1f),
                sunRayStrength = 0.025f, sunColor = new Color(0.85f, 0.56f, 0.42f, 1f)
            },
            new KeyframeState
            {
                hour = 20.0f,
                lightColor = new Color(0.32f, 0.42f, 0.72f, 1f), lightIntensity = 0.40f,
                nightAmount = 1.0f, sunsetAmount = 0.0f, morningAmount = 0.0f,
                sunAzimuth = 152f, shadowLength = 0.56f, shadowIntensity = 0.28f,
                shadowColor = new Color(0.08f, 0.12f, 0.28f, 1f),
                lanternScale = 1.65f, haloScale = 1.55f,
                cloudOpacity = 0.34f, cloudColor = new Color(0.18f, 0.24f, 0.46f, 1f),
                sunRayStrength = 0.0f, sunColor = new Color(0.55f, 0.70f, 1.0f, 1f)
            },
            new KeyframeState
            {
                hour = 24.0f,
                lightColor = new Color(0.32f, 0.42f, 0.72f, 1f), lightIntensity = 0.40f,
                nightAmount = 1.0f, sunsetAmount = 0.0f, morningAmount = 0.0f,
                sunAzimuth = 152f, shadowLength = 0.56f, shadowIntensity = 0.28f,
                shadowColor = new Color(0.08f, 0.12f, 0.28f, 1f),
                lanternScale = 1.65f, haloScale = 1.55f,
                cloudOpacity = 0.34f, cloudColor = new Color(0.18f, 0.24f, 0.46f, 1f),
                sunRayStrength = 0.0f, sunColor = new Color(0.55f, 0.70f, 1.0f, 1f)
            }
        };

        private static readonly int GlobalNightAmountId = Shader.PropertyToID("_GlobalNightAmount");
        private static readonly int GlobalSunsetAmountId = Shader.PropertyToID("_GlobalSunsetAmount");
        private static readonly int GlobalMorningAmountId = Shader.PropertyToID("_GlobalMorningAmount");
        private static readonly int GlobalLanternHaloScaleId = Shader.PropertyToID("_GlobalLanternHaloScale");

        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int ShadowOpacityId = Shader.PropertyToID("_ShadowOpacity");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int RayStrengthId = Shader.PropertyToID("_RayStrength");
        private static readonly int CornerGlowStrengthId = Shader.PropertyToID("_CornerGlowStrength");

        private bool _activeOnCurrentScene;
        private bool _isMap1B;
        private bool _isIndoors;
        private Light2D _globalLight;
        private MapShadowController _shadowController;
        private SpiritLakeController[] _lakes;
        private Tilemap[] _riverBedTilemaps;
        private Light2DFlicker[] _flickers;
        private Material _runtimeCloudMat;
        private Material _runtimeSunMat;

        // Snapshot of original MapShadowController values so Play Mode exit never dirties shared .mat assets!
        private bool _hasShadowSnapshot;
        private float _origAzimuth, _origShadowLen, _origShadowInt, _origContactInt;
        private Color _origShadowColor, _origContactColor;

        public float TimeHours => timeHours;
        public bool IsPaused => isPaused;
        public bool IsActiveOnCurrentScene => _activeOnCurrentScene;
        public bool IsIndoors => _isIndoors;
        public TimePeriod CurrentPeriod => EvaluatePeriod(timeHours);

        public void SetIndoors(bool indoors)
        {
            if (_isIndoors == indoors) return;
            _isIndoors = indoors;
            ApplyCurrentTime();
        }

        public string CurrentPeriodVietnamese => CurrentPeriod switch
        {
            TimePeriod.Sang => "Sáng",
            TimePeriod.Trua => "Trưa",
            TimePeriod.Chieu => "Chiều",
            _ => "Tối"
        };

        public string FormattedClock
        {
            get
            {
                float hNorm = Mathf.Repeat(timeHours, 24f);
                int hh = Mathf.FloorToInt(hNorm);
                int mm = Mathf.FloorToInt((hNorm - hh) * 60f);
                return $"{hh:00}:{mm:00}";
            }
        }

        public static TimePeriod EvaluatePeriod(float hours)
        {
            float h = Mathf.Repeat(hours, 24f);
            if (h >= 5.5f && h < 10.5f) return TimePeriod.Sang;
            if (h >= 10.5f && h < 15.5f) return TimePeriod.Trua;
            if (h >= 15.5f && h < 19.0f) return TimePeriod.Chieu;
            return TimePeriod.Toi;
        }

        public void SetPeriod(TimePeriod period)
        {
            switch (period)
            {
                case TimePeriod.Sang:  timeHours = 7.25f; break;
                case TimePeriod.Trua:  timeHours = 12.0f; break;
                case TimePeriod.Chieu: timeHours = 17.25f; break;
                case TimePeriod.Toi:   timeHours = 22.5f; break;
            }
            ApplyCurrentTime();
        }

        public void SetTimeHours(float hours)
        {
            timeHours = Mathf.Repeat(hours, 24f);
            ApplyCurrentTime();
        }

        public void SetPaused(bool paused)
        {
            isPaused = paused;
        }

        public void TogglePaused()
        {
            isPaused = !isPaused;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying)
            {
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            BindCurrentScene(SceneManager.GetActiveScene().name);
            ApplyCurrentTime();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreSharedShadowMaterial();
            ResetGlobalShaderUniforms();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RestoreSharedShadowMaterial();
            ResetGlobalShaderUniforms();
            if (_runtimeCloudMat != null) Destroy(_runtimeCloudMat);
            if (_runtimeSunMat != null) Destroy(_runtimeSunMat);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _isIndoors = false;
            RestoreSharedShadowMaterial();
            BindCurrentScene(scene.name);
            ApplyCurrentTime();
        }

        private void BindCurrentScene(string sceneName)
        {
            _globalLight = null;
            _shadowController = null;
            _lakes = null;
            _riverBedTilemaps = null;
            _flickers = null;
            _hasShadowSnapshot = false;

            if (_runtimeCloudMat != null) { Destroy(_runtimeCloudMat); _runtimeCloudMat = null; }
            if (_runtimeSunMat != null) { Destroy(_runtimeSunMat); _runtimeSunMat = null; }

            _isMap1B = string.Equals(sceneName, "Map1B_SwordGlade", StringComparison.OrdinalIgnoreCase);
            _activeOnCurrentScene =
                string.Equals(sceneName, "Map1A_MocKhe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(sceneName, "Map_SakuraSanctuary", StringComparison.OrdinalIgnoreCase) ||
                _isMap1B;

            if (!_activeOnCurrentScene)
            {
                ResetGlobalShaderUniforms();
                return;
            }

            // 1. Find Global Light 2D
            Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].lightType == Light2D.LightType.Global)
                {
                    _globalLight = lights[i];
                    break;
                }
            }

            // 2. Find MapShadowController and snapshot original shared material settings
            _shadowController = FindFirstObjectByType<MapShadowController>();
            if (_shadowController != null)
            {
                _origAzimuth = _shadowController.sunAzimuthDegrees;
                _origShadowLen = _shadowController.shadowLength;
                _origShadowInt = _shadowController.shadowIntensity;
                _origShadowColor = _shadowController.shadowColor;
                _origContactInt = _shadowController.contactShadowIntensity;
                _origContactColor = _shadowController.contactShadowColor;
                _hasShadowSnapshot = true;
            }

            // 3. Find all Crystal Spirit Lakes, Crystal Riverbed Tilemaps & Flickering Lights
            _lakes = FindObjectsByType<SpiritLakeController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _flickers = FindObjectsByType<Light2DFlicker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            Tilemap[] allMaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            List<Tilemap> beds = new List<Tilemap>(4);
            for (int i = 0; i < allMaps.Length; i++)
            {
                string n = allMaps[i] != null ? allMaps[i].gameObject.name : null;
                if (n == "Tilemap_Water_H" || n == "Tilemap_Water_V" || n == "Tilemap_WaterVisual_H" || n == "Tilemap_WaterVisual_V")
                    beds.Add(allMaps[i]);
            }
            _riverBedTilemaps = beds.ToArray();

            // 4. Bind Cloud & Sun Atmosphere overlay renderers using runtime material instances (zero .mat asset dirtying!)
            if (Application.isPlaying)
            {
                GameObject cloudGo = GameObject.Find("Dynamic_Cloud_Shadows");
                if (cloudGo != null)
                {
                    SpriteRenderer sr = cloudGo.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sharedMaterial != null)
                    {
                        _runtimeCloudMat = new Material(sr.sharedMaterial);
                        sr.sharedMaterial = _runtimeCloudMat;
                    }
                }

                GameObject sunGo = GameObject.Find("Dynamic_Sun_Atmosphere");
                if (sunGo != null)
                {
                    SpriteRenderer sr = sunGo.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sharedMaterial != null)
                    {
                        _runtimeSunMat = new Material(sr.sharedMaterial);
                        sr.sharedMaterial = _runtimeSunMat;
                    }
                }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (enableTestHotkeys && Keyboard.current != null)
            {
                if (Keyboard.current.f5Key.wasPressedThisFrame) SetPeriod(TimePeriod.Sang);
                else if (Keyboard.current.f6Key.wasPressedThisFrame) SetPeriod(TimePeriod.Trua);
                else if (Keyboard.current.f7Key.wasPressedThisFrame) SetPeriod(TimePeriod.Chieu);
                else if (Keyboard.current.f8Key.wasPressedThisFrame) SetPeriod(TimePeriod.Toi);
                else if (Keyboard.current.f9Key.wasPressedThisFrame) TogglePaused();
            }

            bool trialPausedClock = Map1BSwordGladeController.IsPausingTimeOfDayClock ||
                                    Map1CTempleGateController.IsPlayingCutscene ||
                                    ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene;
            if (!isPaused && !trialPausedClock && realSecondsPerFullDay > 1f)
            {
                timeHours = Mathf.Repeat(timeHours + (Time.deltaTime / realSecondsPerFullDay) * 24f, 24f);
            }

            if (_activeOnCurrentScene)
            {
                ApplyCurrentTime();
            }
        }

        public void ApplyCurrentTime()
        {
            if (!_activeOnCurrentScene)
            {
                ResetGlobalShaderUniforms();
                return;
            }

            if (_isIndoors)
            {
                // Cozy neutral indoor lighting at ALL hours (pauses blue night/sunset tint & dark shadows indoors!)
                Shader.SetGlobalFloat(GlobalNightAmountId, 0f);
                Shader.SetGlobalFloat(GlobalSunsetAmountId, 0f);
                Shader.SetGlobalFloat(GlobalMorningAmountId, 0f);
                Shader.SetGlobalFloat(GlobalLanternHaloScaleId, 1.0f);
                if (_globalLight != null)
                {
                    _globalLight.color = new Color(1.0f, 0.96f, 0.90f, 1f);
                    _globalLight.intensity = 0.88f;
                }
                return;
            }

            KeyframeState st = SampleState(timeHours);

            // 1. Global Water & Halo Shader Uniforms
            Shader.SetGlobalFloat(GlobalNightAmountId, st.nightAmount);
            Shader.SetGlobalFloat(GlobalSunsetAmountId, st.sunsetAmount);
            Shader.SetGlobalFloat(GlobalMorningAmountId, st.morningAmount);
            Shader.SetGlobalFloat(GlobalLanternHaloScaleId, st.haloScale);

            // 2. Global Light 2D
            if (_globalLight != null)
            {
                Color c = st.lightColor;
                if (_isMap1B)
                {
                    // Preserve Map 1B's subtle mystical emerald forest glade hue while keeping 4-period transitions vivid
                    c = new Color(c.r * 0.95f, Mathf.Min(1f, c.g * 1.01f), Mathf.Min(1f, c.b * 1.03f), 1f);
                }
                _globalLight.color = c;
                _globalLight.intensity = _isMap1B ? st.lightIntensity * 0.96f : st.lightIntensity;
            }

            // 3. Dynamic Sun Shadow Direction, Length & Tint
            if (_shadowController != null)
            {
                _shadowController.sunAzimuthDegrees = st.sunAzimuth;
                _shadowController.shadowLength = st.shadowLength;
                _shadowController.shadowIntensity = st.shadowIntensity;
                _shadowController.shadowColor = st.shadowColor;
                _shadowController.contactShadowIntensity = Mathf.Lerp(0.32f, 0.72f, st.shadowIntensity);
                _shadowController.contactShadowColor = st.shadowColor;
                _shadowController.ApplySettings();
            }

            // 4. All Crystal Lakes, Ponds & Riverbed Tilemaps (exact 1:1 night bed tint -> 0 seam at midnight!)
            if (_lakes != null)
            {
                for (int i = 0; i < _lakes.Length; i++)
                {
                    if (_lakes[i] != null) _lakes[i].SetNightAmount(st.nightAmount);
                }
            }
            if (_riverBedTilemaps != null)
            {
                Color bedTint = Color.Lerp(Color.white, new Color(0.36f, 0.48f, 0.72f, 1f), st.nightAmount);
                for (int i = 0; i < _riverBedTilemaps.Length; i++)
                {
                    if (_riverBedTilemaps[i] != null) _riverBedTilemaps[i].color = bedTint;
                }
            }

            // 5. Village Lanterns & Lit Windows (always-lit fires like Campfire & Forge ignore scaling!)
            if (_flickers != null)
            {
                for (int i = 0; i < _flickers.Length; i++)
                {
                    if (_flickers[i] != null) _flickers[i].SetTimeOfDayScale(st.lanternScale);
                }
            }

            // 6. Drifting Cloud Shadows & Sun Atmosphere Overlay
            if (_runtimeCloudMat != null)
            {
                _runtimeCloudMat.SetColor(ShadowColorId, st.cloudColor);
                _runtimeCloudMat.SetFloat(ShadowOpacityId, st.cloudOpacity);
            }

            if (_runtimeSunMat != null)
            {
                _runtimeSunMat.SetColor(SunColorId, st.sunColor);
                _runtimeSunMat.SetFloat(RayStrengthId, st.sunRayStrength);
                _runtimeSunMat.SetFloat(CornerGlowStrengthId, st.sunRayStrength * 1.15f);
            }
        }

        private static KeyframeState SampleState(float hours)
        {
            float h = Mathf.Repeat(hours, 24f);
            for (int i = 0; i < Keys.Length - 1; i++)
            {
                if (h >= Keys[i].hour && h <= Keys[i + 1].hour)
                {
                    float span = Mathf.Max(0.001f, Keys[i + 1].hour - Keys[i].hour);
                    float rawT = Mathf.Clamp01((h - Keys[i].hour) / span);
                    float t = rawT * rawT * (3f - 2f * rawT); // Smooth Hermite transition
                    return LerpState(Keys[i], Keys[i + 1], t);
                }
            }
            return Keys[0];
        }

        private static KeyframeState LerpState(in KeyframeState a, in KeyframeState b, float t)
        {
            return new KeyframeState
            {
                hour = Mathf.Lerp(a.hour, b.hour, t),
                lightColor = Color.Lerp(a.lightColor, b.lightColor, t),
                lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t),
                nightAmount = Mathf.Lerp(a.nightAmount, b.nightAmount, t),
                sunsetAmount = Mathf.Lerp(a.sunsetAmount, b.sunsetAmount, t),
                morningAmount = Mathf.Lerp(a.morningAmount, b.morningAmount, t),
                sunAzimuth = Mathf.LerpAngle(a.sunAzimuth, b.sunAzimuth, t),
                shadowLength = Mathf.Lerp(a.shadowLength, b.shadowLength, t),
                shadowIntensity = Mathf.Lerp(a.shadowIntensity, b.shadowIntensity, t),
                shadowColor = Color.Lerp(a.shadowColor, b.shadowColor, t),
                lanternScale = Mathf.Lerp(a.lanternScale, b.lanternScale, t),
                haloScale = Mathf.Lerp(a.haloScale, b.haloScale, t),
                cloudOpacity = Mathf.Lerp(a.cloudOpacity, b.cloudOpacity, t),
                cloudColor = Color.Lerp(a.cloudColor, b.cloudColor, t),
                sunRayStrength = Mathf.Lerp(a.sunRayStrength, b.sunRayStrength, t),
                sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
            };
        }

        private void RestoreSharedShadowMaterial()
        {
            if (_riverBedTilemaps != null)
            {
                for (int i = 0; i < _riverBedTilemaps.Length; i++)
                {
                    if (_riverBedTilemaps[i] != null) _riverBedTilemaps[i].color = Color.white;
                }
            }
            if (!_hasShadowSnapshot || _shadowController == null) return;
            _shadowController.sunAzimuthDegrees = _origAzimuth;
            _shadowController.shadowLength = _origShadowLen;
            _shadowController.shadowIntensity = _origShadowInt;
            _shadowController.shadowColor = _origShadowColor;
            _shadowController.contactShadowIntensity = _origContactInt;
            _shadowController.contactShadowColor = _origContactColor;
            _shadowController.ApplySettings();
            _hasShadowSnapshot = false;
        }

        private static void ResetGlobalShaderUniforms()
        {
            Shader.SetGlobalFloat(GlobalNightAmountId, 0f);
            Shader.SetGlobalFloat(GlobalSunsetAmountId, 0f);
            Shader.SetGlobalFloat(GlobalMorningAmountId, 0f);
            Shader.SetGlobalFloat(GlobalLanternHaloScaleId, 1f);
        }
    }
}
