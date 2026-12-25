using System.Collections.Generic;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Central lightweight combat-feel helper (classic snappy 3/4 pixel-art ARPG responsiveness):
    /// - Micro hitstop (0.03s-0.04s unscaled realtime; ALWAYS restores Time.timeScale = 1 safely even if interrupted)
    /// - Gentle damped directional camera shake (consumed by CameraFollow2D cleanly on the 64 PPU pixel grid)
    /// - Sharp white-edge / icy-cyan pixel crescent smears aligned strictly to attack hitbox direction
    /// - Warm footstep dust puffs &amp; hit sparks (strictly TwoConstants on all 9 VelocityOverLifetime axes)
    /// - Cumulative combo damage numbers (small faded individual hits + bold running total above target)
    ///   plus a compact world-space pixel-styled "N HITS!" popup right near the combat area (no corner GUI)
    /// </summary>
    public sealed class CombatFeelManager : MonoBehaviour
    {
        private static CombatFeelManager _instance;
        public static Vector3 CurrentShakeOffset { get; private set; }

        public static CombatFeelManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("[CombatFeelManager]");
                    _instance = go.AddComponent<CombatFeelManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        [Header("Impact Juice Tuning")]
        [SerializeField] private float defaultHitstop = 0.032f;
        [SerializeField] private float heavyHitstop = 0.040f;
        [SerializeField] private float shakeFrequency = 48f;
        [SerializeField] private float comboDecaySeconds = 3.0f;

        private ArenChibiResources _res;
        private Material _runtimeFlashMat;
        private Sprite _fallbackContactShadowSprite;

        // Hitstop state (unscaled realtime)
        private bool _hitstopActive;
        private float _hitstopEndRealtime;

        // Camera shake state
        private Vector2 _shakeDir;
        private float _shakeIntensity;
        private float _shakeTimer;
        private float _shakeDuration;

        // Particle systems (strictly TwoConstants on all 9 velocity axes!)
        private ParticleSystem _dustPS;
        private ParticleSystem _sparkPS;

        // Running cumulative combo state (world-space near combat target — NO corner OnGUI!)
        private int _comboCount;
        private int _cumulativeDamage;
        private float _comboTimer;
        private float _comboPop;
        private Transform _comboAnchorTarget;
        private Vector3 _comboAnchorWorldPos;
        private float _comboAnchorHeightOffset = 0.88f;

        // Reusable world-space cumulative total + "N HITS!" banner objects
        private WorldOutlinedText _totalDisplay;
        private WorldOutlinedText _hitsBannerDisplay;

        // Active slash smears, thrust streaks & subtle roll afterimages
        private readonly List<SlashArcItem> _slashes = new List<SlashArcItem>();
        private readonly List<DamagePopupItem> _popups = new List<DamagePopupItem>();
        private readonly List<AfterimageItem> _afterimages = new List<AfterimageItem>();

        private sealed class AfterimageItem
        {
            public GameObject go;
            public SpriteRenderer sr;
            public float age;
            public float lifetime;
            public Color startColor;
        }

        private sealed class SlashArcItem
        {
            public GameObject go;
            public SpriteRenderer sr;
            public Vector3 basePos;
            public Vector3 slideDir;
            public float age;
            public float lifetime;
            public float baseScaleX;
            public float baseScaleY;
            public float flipY;
            public Color baseColor;
            public bool isThrustStreak;
        }

        private sealed class DamagePopupItem
        {
            public GameObject go;
            public TextMesh mainText;
            public TextMesh[] outlines;
            public Vector3 velocity;
            public float age;
            public float lifetime;
            public float baseScale;
            public Color color;
            public float maxAlpha;
        }

        private sealed class WorldOutlinedText
        {
            public GameObject go;
            public TextMesh mainText;
            public TextMesh[] outlines;
        }

        public Material WhiteFlashMaterial
        {
            get
            {
                EnsureResources();
                if (_res != null && _res.whiteFlashMaterial != null) return _res.whiteFlashMaterial;
                if (_runtimeFlashMat == null)
                {
                    Shader sh = Shader.Find("ThungLungVanMoc/2D/ArenChibiLitFlash") ?? Shader.Find("Sprites/Default");
                    _runtimeFlashMat = new Material(sh);
                    if (_runtimeFlashMat.HasProperty("_FlashAmount"))
                        _runtimeFlashMat.SetFloat("_FlashAmount", 1f);
                    if (_runtimeFlashMat.HasProperty("_FlashColor"))
                        _runtimeFlashMat.SetColor("_FlashColor", Color.white);
                }
                return _runtimeFlashMat;
            }
        }

        public ArenChibiResources LoadedResources
        {
            get
            {
                EnsureResources();
                return _res;
            }
        }

        /// <summary>
        /// Returns the crisp pixel-art oval contact shadow sprite (from Resources or a point-filtered 24x10 fallback).
        /// </summary>
        public Sprite GetContactShadowSprite()
        {
            EnsureResources();
            if (_res != null && _res.contactShadowSprite != null) return _res.contactShadowSprite;
            if (_fallbackContactShadowSprite != null) return _fallbackContactShadowSprite;

            const int w = 24;
            const int h = 10;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "RuntimePixelContactShadow"
            };

            Color[] px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            float rx = w * 0.46f;
            float ry = h * 0.42f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d2 = dx * dx + dy * dy;
                    float a = d2 <= 0.48f ? 0.58f : (d2 <= 0.80f ? 0.36f : (d2 <= 1.0f ? 0.16f : 0f));
                    px[y * w + x] = new Color(0.11f, 0.09f, 0.16f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _fallbackContactShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            return _fallbackContactShadowSprite;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            CurrentShakeOffset = Vector3.zero;
            Time.timeScale = 1f;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureResources();
            EnsureParticleSystems();
        }

        private void OnDisable()
        {
            RestoreTimeScaleSafely();
            CurrentShakeOffset = Vector3.zero;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            RestoreTimeScaleSafely();
            CurrentShakeOffset = Vector3.zero;
            if (_totalDisplay != null && _totalDisplay.go != null) Destroy(_totalDisplay.go);
            if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null) Destroy(_hitsBannerDisplay.go);
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetComboState();
            CurrentShakeOffset = Vector3.zero;
            RestoreTimeScaleSafely();
        }

        public void ResetComboState()
        {
            _comboCount = 0;
            _cumulativeDamage = 0;
            _comboTimer = 0f;
            _comboPop = 0f;
            _comboAnchorTarget = null;
            if (_totalDisplay != null && _totalDisplay.go != null) _totalDisplay.go.SetActive(false);
            if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null) _hitsBannerDisplay.go.SetActive(false);
        }

        private void OnApplicationQuit()
        {
            RestoreTimeScaleSafely();
        }

        private void RestoreTimeScaleSafely()
        {
            if (_hitstopActive || !Mathf.Approximately(Time.timeScale, 1f))
            {
                Time.timeScale = 1f;
                _hitstopActive = false;
            }
        }

        private void EnsureResources()
        {
            if (_res == null)
            {
                _res = Resources.Load<ArenChibiResources>("ArenChibiResources");
            }
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;

            // 1. Safe unscaled hitstop restoration
            if (_hitstopActive && Time.realtimeSinceStartup >= _hitstopEndRealtime)
            {
                Time.timeScale = 1f;
                _hitstopActive = false;
            }

            // 2. Gentle damped directional camera shake
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= udt;
                float norm = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, _shakeDuration));
                float env = norm * norm;
                float osc = Mathf.Sin((_shakeDuration - _shakeTimer) * shakeFrequency);
                Vector2 perp = new Vector2(-_shakeDir.y, _shakeDir.x);
                Vector2 disp = (_shakeDir * (osc * 0.78f + 0.22f) + perp * (Mathf.Cos((_shakeDuration - _shakeTimer) * shakeFrequency * 0.73f) * 0.30f)) * (_shakeIntensity * env);
                CurrentShakeOffset = new Vector3(disp.x, disp.y, 0f);
            }
            else
            {
                CurrentShakeOffset = Vector3.zero;
            }

            // 3. Running cumulative combo total + compact world-space "N HITS!" popup
            UpdateCumulativeComboDisplay(udt);

            // 4. Update active pixel crescent slash smears & thrust streaks
            for (int i = _slashes.Count - 1; i >= 0; i--)
            {
                SlashArcItem s = _slashes[i];
                if (s.go == null) { _slashes.RemoveAt(i); continue; }
                s.age += udt;
                float t = Mathf.Clamp01(s.age / s.lifetime);
                if (s.isThrustStreak)
                {
                    float stretchX = Mathf.Lerp(0.55f, 1.32f, 1f - (1f - t) * (1f - t));
                    float squeezeY = Mathf.Lerp(1.15f, 0.35f, t);
                    s.go.transform.position = s.basePos + s.slideDir * (t * 0.42f);
                    s.go.transform.localScale = new Vector3(s.baseScaleX * stretchX, s.baseScaleY * squeezeY, 1f);
                }
                else
                {
                    float pop = Mathf.Lerp(0.72f, 1.08f, 1f - (1f - t) * (1f - t));
                    s.go.transform.position = s.basePos + s.slideDir * (t * 0.12f);
                    s.go.transform.localScale = new Vector3(s.baseScaleX * pop, s.baseScaleY * pop * s.flipY, 1f);
                }
                float alpha = t < 0.28f ? 1f : Mathf.Clamp01(1f - (t - 0.28f) / 0.72f);
                Color c = s.baseColor;
                c.a = alpha;
                s.sr.color = c;
                if (t >= 1f)
                {
                    Destroy(s.go);
                    _slashes.RemoveAt(i);
                }
            }

            // 5. Update small faded individual hit numbers
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                DamagePopupItem p = _popups[i];
                if (p.go == null) { _popups.RemoveAt(i); continue; }
                p.age += udt;
                float t = Mathf.Clamp01(p.age / p.lifetime);
                p.velocity.y -= 2.6f * udt;
                p.go.transform.position += p.velocity * udt;
                float sc = t < 0.16f
                    ? Mathf.Lerp(0.65f, 1.15f, t / 0.16f)
                    : Mathf.Lerp(1.15f, 0.90f, (t - 0.16f) / 0.84f);
                p.go.transform.localScale = Vector3.one * (p.baseScale * sc);
                float a = (t < 0.45f ? 1f : Mathf.Clamp01(1f - (t - 0.45f) / 0.55f)) * p.maxAlpha;
                Color mc = p.color; mc.a = a;
                p.mainText.color = mc;
                SetOutlineAlpha(p.outlines, a * 0.90f);
                if (t >= 1f)
                {
                    Destroy(p.go);
                    _popups.RemoveAt(i);
                }
            }

            // 6. Update subtle fading pixel afterimages (used cleanly by Dodge Roll)
            for (int i = _afterimages.Count - 1; i >= 0; i--)
            {
                AfterimageItem a = _afterimages[i];
                if (a.go == null) { _afterimages.RemoveAt(i); continue; }
                a.age += udt;
                float t = Mathf.Clamp01(a.age / Mathf.Max(0.02f, a.lifetime));
                Color c = a.startColor;
                c.a = a.startColor.a * (1f - t) * (1f - t);
                a.sr.color = c;
                if (t >= 1f)
                {
                    Destroy(a.go);
                    _afterimages.RemoveAt(i);
                }
            }
        }

        public void SpawnAfterimage(SpriteRenderer source, Color tint, float lifetime = 0.16f)
        {
            if (source == null || source.sprite == null) return;
            GameObject go = new GameObject("VFX_RollAfterimage");
            go.transform.position = source.transform.position;
            go.transform.rotation = source.transform.rotation;
            go.transform.localScale = source.transform.lossyScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = source.sprite;
            sr.flipX = source.flipX;
            sr.color = tint;
            sr.sortingLayerName = "Props_Low";
            sr.sortingOrder = 10;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            _afterimages.Add(new AfterimageItem { go = go, sr = sr, age = 0f, lifetime = lifetime, startColor = tint });
        }

        public void TriggerHitstop(bool isHeavy = false, float customDuration = -1f)
        {
            float dur = customDuration > 0f ? customDuration : (isHeavy ? heavyHitstop : defaultHitstop);
            dur = Mathf.Clamp(dur, 0.01f, 0.06f);
            float end = Time.realtimeSinceStartup + dur;
            if (!_hitstopActive || end > _hitstopEndRealtime)
            {
                _hitstopEndRealtime = end;
            }
            _hitstopActive = true;
            Time.timeScale = 0f;
        }

        public void TriggerCameraShake(Vector2 direction, float intensity = 0.09f, float duration = 0.11f)
        {
            float mult = GameSettingsManager.ScreenShakeMultiplier;
            if (mult <= 0.001f) return;
            _shakeDir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            _shakeIntensity = Mathf.Max(_shakeIntensity * 0.45f, intensity * mult);
            _shakeDuration = Mathf.Max(0.05f, duration);
            _shakeTimer = _shakeDuration;
        }

        /// <summary>
        /// Registers an enemy hit for the Secrets-of-Grindea-style cumulative combat readout:
        /// - Updates the larger bold running cumulative combo total above the hit target (e.g. 65 -> 131 -> 198 -> 263)
        /// - Spawns a small faded individual hit number drifting cleanly beside the total
        /// - Pops a compact world-space pixel-styled "N HITS!" banner right near the combat area when combo >= 2
        /// </summary>
        public void RegisterCombatHit(Transform target, Vector3 worldPos, int damage, bool isBoss = false, bool isCrit = false)
        {
            if (_comboTimer <= 0f)
            {
                _comboCount = 0;
                _cumulativeDamage = 0;
            }

            _comboCount++;
            _cumulativeDamage += Mathf.Max(1, damage);
            _comboTimer = comboDecaySeconds;
            _comboPop = 1f;

            _comboAnchorTarget = target;
            _comboAnchorHeightOffset = isBoss ? 1.18f : 0.78f;
            _comboAnchorWorldPos = target != null
                ? target.position + new Vector3(0f, _comboAnchorHeightOffset, 0f)
                : worldPos + new Vector3(0f, 0.45f, 0f);

            if (!GameSettingsManager.ShowDamageNumbers) return;

            // Spawn small faded individual hit number (offset left/right so it never covers the bold running total!)
            float side = (_comboCount % 2 == 0) ? 1f : -1f;
            Vector3 individualOrigin = _comboAnchorWorldPos + new Vector3(side * 0.24f, -0.14f, 0f);
            SpawnSmallIndividualDamageNumber(individualOrigin, damage, side, isCrit);

            // Immediately refresh world-space bold cumulative total & compact "N HITS!" popup
            RefreshComboDisplayObjects();
        }

        // Backwards-compatible wrapper
        public void RegisterComboHit()
        {
            _comboCount++;
            _comboTimer = comboDecaySeconds;
            _comboPop = 1f;
        }

        // Backwards-compatible wrapper
        public void SpawnDamageNumber(Vector3 worldPos, int damage, bool isCrit = false)
        {
            SpawnSmallIndividualDamageNumber(worldPos + new Vector3(0f, 0.45f, 0f), damage, Random.value < 0.5f ? -1f : 1f, isCrit);
        }

        private void SpawnSmallIndividualDamageNumber(Vector3 worldPos, int damage, float sideSign, bool isCrit)
        {
            GameObject root = new GameObject("VFX_IndivDamageNum");
            root.transform.position = worldPos;

            string txt = isCrit ? $"{damage}!" : damage.ToString();
            Color col = isCrit
                ? new Color(1.0f, 0.92f, 0.56f, 1f)
                : new Color(0.92f, 0.95f, 0.98f, 1f);

            WorldOutlinedText created = BuildOutlinedText(root, txt, fontSize: isCrit ? 30 : 26, charSize: 0.048f, col, sortingOrder: 21, outlineOffset: 0.020f);

            _popups.Add(new DamagePopupItem
            {
                go = root,
                mainText = created.mainText,
                outlines = created.outlines,
                velocity = new Vector3(sideSign * Random.Range(0.55f, 0.90f), Random.Range(1.05f, 1.38f), 0f),
                age = 0f,
                lifetime = 0.52f,
                baseScale = isCrit ? 0.76f : 0.66f,
                color = col,
                maxAlpha = isCrit ? 0.84f : 0.72f
            });
        }

        private void RefreshComboDisplayObjects()
        {
            if (_totalDisplay == null || _totalDisplay.go == null)
            {
                GameObject totalGo = new GameObject("VFX_CumulativeComboTotal");
                DontDestroyOnLoad(totalGo);
                _totalDisplay = BuildOutlinedText(totalGo, "", fontSize: 48, charSize: 0.056f, new Color(1.0f, 0.96f, 0.72f, 1f), sortingOrder: 24, outlineOffset: 0.026f);
            }

            if (_hitsBannerDisplay == null || _hitsBannerDisplay.go == null)
            {
                GameObject bannerGo = new GameObject("VFX_ComboHitsPopup");
                DontDestroyOnLoad(bannerGo);
                _hitsBannerDisplay = BuildOutlinedText(bannerGo, "", fontSize: 32, charSize: 0.046f, new Color(0.54f, 0.97f, 0.94f, 1f), sortingOrder: 25, outlineOffset: 0.022f);
            }

            _totalDisplay.go.SetActive(true);
            SetOutlinedTextString(_totalDisplay, _cumulativeDamage.ToString());
            _totalDisplay.go.transform.position = _comboAnchorWorldPos;

            bool showHitsBanner = _comboCount >= 2;
            _hitsBannerDisplay.go.SetActive(showHitsBanner);
            if (showHitsBanner)
            {
                SetOutlinedTextString(_hitsBannerDisplay, $"{_comboCount} HITS!");
                _hitsBannerDisplay.go.transform.position = _comboAnchorWorldPos + new Vector3(0f, 0.34f, 0f);
            }
        }

        private void UpdateCumulativeComboDisplay(float udt)
        {
            if (_comboTimer <= 0f)
            {
                if (_totalDisplay != null && _totalDisplay.go != null && _totalDisplay.go.activeSelf)
                    _totalDisplay.go.SetActive(false);
                if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null && _hitsBannerDisplay.go.activeSelf)
                    _hitsBannerDisplay.go.SetActive(false);
                return;
            }

            _comboTimer -= udt;
            if (_comboPop > 0f) _comboPop = Mathf.Max(0f, _comboPop - udt * 6.5f);

            if (_comboTimer <= 0f)
            {
                _comboCount = 0;
                _cumulativeDamage = 0;
                _comboAnchorTarget = null;
                if (_totalDisplay != null && _totalDisplay.go != null) _totalDisplay.go.SetActive(false);
                if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null) _hitsBannerDisplay.go.SetActive(false);
                return;
            }

            // Track live target smoothly if still active, else gently float at last hit position
            if (_comboAnchorTarget != null && _comboAnchorTarget.gameObject.activeInHierarchy)
            {
                Vector3 desired = _comboAnchorTarget.position + new Vector3(0f, _comboAnchorHeightOffset, 0f);
                _comboAnchorWorldPos = Vector3.Lerp(_comboAnchorWorldPos, desired, 1f - Mathf.Exp(-18f * udt));
            }
            else
            {
                _comboAnchorWorldPos += new Vector3(0f, 0.14f * udt, 0f);
            }

            float fadeAlpha = Mathf.Clamp01(_comboTimer / 0.42f);
            float popBoost = 1f + _comboPop * 0.32f;

            if (_totalDisplay != null && _totalDisplay.go != null && _totalDisplay.go.activeSelf)
            {
                _totalDisplay.go.transform.position = _comboAnchorWorldPos + new Vector3(0f, _comboPop * 0.06f, 0f);
                float totalScale = (_comboCount >= 4 ? 1.12f : 1.0f) * popBoost;
                _totalDisplay.go.transform.localScale = Vector3.one * totalScale;

                Color totalCol = _comboCount >= 4
                    ? new Color(1.0f, 0.84f, 0.32f, fadeAlpha)
                    : (_comboCount >= 2 ? new Color(1.0f, 0.95f, 0.62f, fadeAlpha) : new Color(1.0f, 0.98f, 0.92f, fadeAlpha));
                _totalDisplay.mainText.color = totalCol;
                SetOutlineAlpha(_totalDisplay.outlines, fadeAlpha * 0.95f);
            }

            if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null && _hitsBannerDisplay.go.activeSelf)
            {
                _hitsBannerDisplay.go.transform.position = _comboAnchorWorldPos + new Vector3(0f, 0.34f + _comboPop * 0.08f, 0f);
                float hitScale = 0.94f + _comboPop * 0.28f;
                _hitsBannerDisplay.go.transform.localScale = Vector3.one * hitScale;

                Color hitCol = _comboCount >= 4
                    ? new Color(1.0f, 0.88f, 0.40f, fadeAlpha)
                    : new Color(0.56f, 0.97f, 0.94f, fadeAlpha);
                _hitsBannerDisplay.mainText.color = hitCol;
                SetOutlineAlpha(_hitsBannerDisplay.outlines, fadeAlpha * 0.95f);
            }
        }

        private static WorldOutlinedText BuildOutlinedText(GameObject root, string text, int fontSize, float charSize, Color mainColor, int sortingOrder, float outlineOffset)
        {
            TextMesh mainTm = root.AddComponent<TextMesh>();
            mainTm.text = text;
            mainTm.fontSize = fontSize;
            mainTm.characterSize = charSize;
            mainTm.anchor = TextAnchor.MiddleCenter;
            mainTm.alignment = TextAlignment.Center;
            mainTm.fontStyle = FontStyle.Normal;
            mainTm.color = mainColor;
            GameFontProvider.ApplyToTextMesh(mainTm);

            MeshRenderer mainMr = root.GetComponent<MeshRenderer>();
            if (mainMr != null)
            {
                mainMr.sortingLayerName = "AtmosphereFX";
                mainMr.sortingOrder = sortingOrder;
            }

            Vector3[] offsets =
            {
                new Vector3( outlineOffset, -outlineOffset, 0.01f),
                new Vector3(-outlineOffset, -outlineOffset, 0.01f),
                new Vector3( outlineOffset,  outlineOffset, 0.01f),
                new Vector3(-outlineOffset,  outlineOffset, 0.01f)
            };

            TextMesh[] outlines = new TextMesh[offsets.Length];
            Color dark = new Color(0.10f, 0.06f, 0.14f, 0.95f);
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject o = new GameObject("Outline_" + i);
                o.transform.SetParent(root.transform, false);
                o.transform.localPosition = offsets[i];

                TextMesh otm = o.AddComponent<TextMesh>();
                otm.text = text;
                otm.fontSize = fontSize;
                otm.characterSize = charSize;
                otm.anchor = TextAnchor.MiddleCenter;
                otm.alignment = TextAlignment.Center;
                otm.fontStyle = FontStyle.Normal;
                otm.color = dark;
                GameFontProvider.ApplyToTextMesh(otm);

                MeshRenderer omr = o.GetComponent<MeshRenderer>();
                if (omr != null)
                {
                    omr.sortingLayerName = "AtmosphereFX";
                    omr.sortingOrder = sortingOrder - 1;
                }
                outlines[i] = otm;
            }

            return new WorldOutlinedText { go = root, mainText = mainTm, outlines = outlines };
        }

        private static void SetOutlinedTextString(WorldOutlinedText display, string text)
        {
            if (display == null) return;
            if (display.mainText != null) display.mainText.text = text;
            if (display.outlines != null)
            {
                for (int i = 0; i < display.outlines.Length; i++)
                {
                    if (display.outlines[i] != null) display.outlines[i].text = text;
                }
            }
        }

        private static void SetOutlineAlpha(TextMesh[] outlines, float alpha)
        {
            if (outlines == null) return;
            Color c = new Color(0.10f, 0.06f, 0.14f, alpha);
            for (int i = 0; i < outlines.Length; i++)
            {
                if (outlines[i] != null) outlines[i].color = c;
            }
        }

        public void SpawnSlashArc(
            Vector3 worldPos,
            Vector2 attackDir,
            bool flipArc,
            float scale = 1.0f,
            bool isHeavy = false,
            float scaleYMult = 1.0f,
            float angleOffsetDeg = 0f,
            float forwardOffset = 0.16f,
            float scaleXMult = 1.0f)
        {
            EnsureResources();
            Sprite smear = isHeavy
                ? (_res != null && _res.slashSmearHeavySprite != null ? _res.slashSmearHeavySprite : (_res != null ? _res.slashArcSprite : null))
                : (_res != null && _res.slashSmearWideSprite != null ? _res.slashSmearWideSprite : (_res != null ? _res.slashArcSprite : null));
            if (smear == null) return;

            Vector2 dir = attackDir.sqrMagnitude > 0.001f ? attackDir.normalized : Vector2.right;
            GameObject go = new GameObject(isHeavy ? "VFX_GrindeaSlashHeavy" : "VFX_GrindeaSlash");
            go.transform.position = worldPos + (Vector3)(dir * (isHeavy ? forwardOffset + 0.06f : forwardOffset));
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + angleOffsetDeg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = smear;
            if (_res != null && _res.slashMaterial != null) sr.sharedMaterial = _res.slashMaterial;
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 1;

            Color tint = isHeavy
                ? new Color(1.0f, 0.99f, 0.93f, 0.96f)
                : new Color(0.95f, 1.0f, 1.0f, 0.92f);
            sr.color = tint;

            float baseRadiusScale = (smear.rect.width >= 160f ? 0.56f : 0.86f) * scale;
            float sx = (isHeavy ? baseRadiusScale * 1.16f : baseRadiusScale) * Mathf.Clamp(scaleXMult, 0.45f, 1.35f);
            float sy = (isHeavy ? baseRadiusScale * 1.16f : baseRadiusScale) * Mathf.Clamp(scaleYMult, 0.55f, 1.45f);
            _slashes.Add(new SlashArcItem
            {
                go = go,
                sr = sr,
                basePos = go.transform.position,
                slideDir = dir,
                age = 0f,
                lifetime = isHeavy ? 0.155f : 0.115f,
                baseScaleX = sx,
                baseScaleY = sy,
                flipY = flipArc ? -1f : 1f,
                baseColor = tint
            });

            SpawnSwingTrailSparks(worldPos + (Vector3)(dir * 0.58f), dir, isHeavy);
        }

        public void SpawnThrustStreak(Vector3 worldPos, Vector2 attackDir, float scale = 1.0f)
        {
            EnsureResources();
            Sprite streak = _res != null ? _res.thrustStreakSprite : null;
            if (streak == null)
            {
                SpawnSlashArc(worldPos, attackDir, flipArc: false, scale: scale * 0.95f, isHeavy: true, scaleYMult: 0.56f, angleOffsetDeg: 0f, forwardOffset: 0.22f);
                return;
            }

            Vector2 dir = attackDir.sqrMagnitude > 0.001f ? attackDir.normalized : Vector2.right;
            GameObject go = new GameObject("VFX_ArenThrustStreak");
            go.transform.position = worldPos + (Vector3)(dir * 0.16f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = streak;
            if (_res != null && _res.slashMaterial != null) sr.sharedMaterial = _res.slashMaterial;
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 1;

            Color tint = new Color(0.95f, 1.0f, 1.0f, 0.96f);
            sr.color = tint;

            _slashes.Add(new SlashArcItem
            {
                go = go,
                sr = sr,
                basePos = go.transform.position,
                slideDir = dir,
                age = 0f,
                lifetime = 0.165f,
                baseScaleX = 1.08f * scale,
                baseScaleY = 1.00f * scale,
                flipY = 1f,
                baseColor = tint,
                isThrustStreak = true
            });

            // Sharp directional piercing sparks shooting along the thrust axis
            EnsureParticleSystems();
            if (_sparkPS != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    float spread = Random.Range(-18f, 18f) * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(spread), sn = Mathf.Sin(spread);
                    Vector2 v = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = worldPos + (Vector3)(dir * Random.Range(0.25f, 0.95f)),
                        velocity = new Vector3(v.x * Random.Range(2.4f, 4.4f), v.y * Random.Range(2.4f, 4.4f), 0f),
                        startSize = Random.Range(0.14f, 0.24f),
                        startLifetime = Random.Range(0.11f, 0.20f),
                        startColor = i % 2 == 0 ? Color.white : new Color(0.55f, 0.97f, 0.98f, 0.95f)
                    };
                    _sparkPS.Emit(ep, 1);
                }
            }
        }

        private void SpawnSwingTrailSparks(Vector3 pos, Vector2 dir, bool isHeavy)
        {
            EnsureParticleSystems();
            if (_sparkPS == null) return;
            int count = isHeavy ? 5 : 2;
            for (int i = 0; i < count; i++)
            {
                float spread = Random.Range(-70f, 70f) * Mathf.Deg2Rad;
                float cs = Mathf.Cos(spread), sn = Mathf.Sin(spread);
                Vector2 v = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
                Color col = isHeavy && i == 0
                    ? new Color(1.0f, 0.96f, 0.68f, 0.95f)
                    : Color.Lerp(new Color(0.55f, 0.97f, 0.95f, 0.92f), Color.white, Random.value * 0.55f);

                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + (Vector3)(v * Random.Range(0.12f, 0.40f)),
                    velocity = new Vector3(v.x * Random.Range(1.1f, 2.2f), v.y * Random.Range(1.1f, 2.2f), 0f),
                    startSize = Random.Range(0.13f, isHeavy ? 0.21f : 0.17f),
                    startLifetime = Random.Range(0.10f, 0.19f),
                    startColor = col
                };
                _sparkPS.Emit(ep, 1);
            }
        }

        public void SpawnDustBurst(Vector3 worldPos, Vector2 moveDir, int count = 3, float sizeMult = 1f)
        {
            EnsureParticleSystems();
            if (_dustPS == null) return;

            Vector2 backDir = moveDir.sqrMagnitude > 0.01f ? -moveDir.normalized : Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = Random.insideUnitCircle * 0.12f;
                Vector2 vel = backDir * Random.Range(0.35f, 0.95f) + Random.insideUnitCircle * 0.35f + new Vector2(0f, Random.Range(0.12f, 0.34f));
                Color dustCol = Color.Lerp(
                    new Color(0.83f, 0.77f, 0.66f, 0.72f),
                    new Color(0.66f, 0.61f, 0.53f, 0.62f),
                    Random.value);

                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + new Vector3(jitter.x, jitter.y * 0.45f, 0f),
                    velocity = new Vector3(vel.x, vel.y, 0f),
                    startSize = Random.Range(0.16f, 0.26f) * sizeMult,
                    startLifetime = Random.Range(0.20f, 0.34f),
                    startColor = dustCol,
                    rotation = Random.Range(0f, 360f)
                };
                _dustPS.Emit(ep, 1);
            }
        }

        public void SpawnHitSparks(Vector3 worldPos, Vector2 hitDir, bool isCrit = false)
        {
            EnsureParticleSystems();
            if (_sparkPS == null) return;

            Vector2 dir = hitDir.sqrMagnitude > 0.01f ? hitDir.normalized : Vector2.right;
            int count = isCrit ? 9 : 5;
            for (int i = 0; i < count; i++)
            {
                float spread = Random.Range(-65f, 65f) * Mathf.Deg2Rad;
                float cs = Mathf.Cos(spread), sn = Mathf.Sin(spread);
                Vector2 vDir = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
                float spd = Random.Range(1.6f, isCrit ? 3.8f : 2.9f);

                Color col = isCrit
                    ? Color.Lerp(new Color(1.0f, 0.93f, 0.46f, 1f), Color.white, Random.value * 0.45f)
                    : Color.Lerp(new Color(0.56f, 0.97f, 0.95f, 1f), Color.white, Random.value * 0.60f);

                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + (Vector3)(Random.insideUnitCircle * 0.10f),
                    velocity = new Vector3(vDir.x * spd, vDir.y * spd, 0f),
                    startSize = Random.Range(0.18f, isCrit ? 0.32f : 0.25f),
                    startLifetime = Random.Range(0.12f, 0.22f),
                    startColor = col
                };
                _sparkPS.Emit(ep, 1);
            }
        }

        private void EnsureParticleSystems()
        {
            if (_dustPS != null && _sparkPS != null) return;
            EnsureResources();
            Material mat = _res != null ? _res.particlesMaterial : null;
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default"));
                if (_res != null && _res.vfxParticlesTexture != null)
                    mat.mainTexture = _res.vfxParticlesTexture;
            }

            if (_dustPS == null)
                _dustPS = CreatePoolParticleSystem("PS_ArenDustPuffs", mat, "Props_Low", 6, tileFrame: 0, drag: 3.8f);
            if (_sparkPS == null)
                _sparkPS = CreatePoolParticleSystem("PS_ArenHitSparks", mat, "AtmosphereFX", 12, tileFrame: 1, drag: 5.2f);
        }

        private ParticleSystem CreatePoolParticleSystem(string psName, Material mat, string sortingLayer, int sortingOrder, int tileFrame, float drag)
        {
            GameObject go = new GameObject(psName);
            go.transform.SetParent(transform, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;

            var emission = ps.emission;
            emission.enabled = false;

            // STRICT GUARDRAIL: ALL 9 VelocityOverLifetime axes MUST use ParticleSystemCurveMode.TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.drag = new ParticleSystem.MinMaxCurve(drag, drag);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.82f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve sc = new AnimationCurve(new Keyframe(0f, 0.72f), new Keyframe(0.25f, 1.0f), new Keyframe(1f, 0.25f));
            size.size = new ParticleSystem.MinMaxCurve(1f, sc);

            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 4;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.SingleRow;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve((tileFrame + 0.5f) / 4f);

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.sortingLayerName = sortingLayer;
                r.sortingOrder = sortingOrder;
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }

            return ps;
        }
    }
}
