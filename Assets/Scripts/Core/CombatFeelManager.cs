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
        [SerializeField] private float heavyHitstop = 0.044f;
        [SerializeField] private float shakeFrequency = 48f;
        [SerializeField] private float comboDecaySeconds = 1.8f;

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

        // Running shared HIT streak state (strictly ONE compact 'xN HIT' badge; individual damage pops above each enemy!)
        private int _comboCount;
        private float _comboTimer;
        private float _comboPop;
        private int _popupStaggerIdx;
        private Vector3 _lastHitWorldPos;

        // Single compact shared 'xN HIT' banner (never obscures enemy heads!)
        private WorldOutlinedText _hitsBannerDisplay;

        // Active slash smears, thrust streaks & subtle roll afterimages
        private readonly List<SlashArcItem> _slashes = new List<SlashArcItem>();
        private readonly List<DamagePopupItem> _popups = new List<DamagePopupItem>();
        private readonly List<AfterimageItem> _afterimages = new List<AfterimageItem>();

        // Cached runtime luminance-remapped VFX textures/sprites for Sword Tiers (+2/+4/+6/+8/+10)
        private static readonly Dictionary<(Texture2D tex, int tier), Texture2D> _tierVfxTexCache =
            new Dictionary<(Texture2D, int), Texture2D>();
        private static readonly Dictionary<(Sprite sp, int tier), Sprite> _tierVfxSpriteCache =
            new Dictionary<(Sprite, int), Sprite>();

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
                    Shader sh = Shader.Find("ThungLungVanMoc/2D/ArenChibiLitFlash");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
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
            _tierVfxTexCache.Clear();
            _tierVfxSpriteCache.Clear();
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
            _comboTimer = 0f;
            _comboPop = 0f;
            _popupStaggerIdx = 0;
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

            // 1. Safe unscaled hitstop restoration (never override a modal/cutscene pause!)
            if (_hitstopActive)
            {
                if (IsAnyModalOrCutscenePaused())
                {
                    _hitstopActive = false;
                }
                else if (Time.realtimeSinceStartup >= _hitstopEndRealtime)
                {
                    Time.timeScale = 1f;
                    _hitstopActive = false;
                }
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

            // 5. Update per-enemy floating damage numbers (smooth upward float + punch scale + clean fade)
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                DamagePopupItem p = _popups[i];
                if (p.go == null) { _popups.RemoveAt(i); continue; }
                p.age += udt;
                float t = Mathf.Clamp01(p.age / p.lifetime);
                // Smooth decelerating rise (~0.68u total) without drooping back over the enemy's head
                p.velocity.y = Mathf.Lerp(p.velocity.y, 0.22f, Mathf.Clamp01(udt * 4.5f));
                p.velocity.x *= Mathf.Exp(-5.2f * udt);
                p.go.transform.position += p.velocity * udt;
                float sc = t < 0.14f
                    ? Mathf.Lerp(0.76f, p.baseScale > 1.0f ? 1.35f : 1.12f, t / 0.14f)
                    : Mathf.Lerp(p.baseScale > 1.0f ? 1.35f : 1.12f, 0.96f, Mathf.Clamp01((t - 0.14f) / 0.34f));
                p.go.transform.localScale = Vector3.one * (p.baseScale * sc);
                float a = (t < 0.56f ? 1f : Mathf.Clamp01(1f - (t - 0.56f) / 0.44f)) * p.maxAlpha;
                Color mc = p.color; mc.a = a;
                p.mainText.color = mc;
                SetOutlineAlpha(p.outlines, a * 0.96f);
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

        private static bool IsAnyModalOrCutscenePaused()
        {
            return ThungLungVanMoc.UI.EscMenuHud.IsMenuOpen
                || Map1AEconomyHud.IsOpen
                || ThungLungVanMoc.UI.DialogueBoxHud.IsDialogueOpen
                || ThungLungVanMoc.UI.SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying
                || IntroCutsceneController.IsPlaying
                || ThungLungVanMoc.Systems.Boss.BossCutsceneHud.IsPlaying
                || ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene;
        }

        public void TriggerHitstop(bool isHeavy = false, float customDuration = -1f)
        {
            if (IsAnyModalOrCutscenePaused()) return;
            float dur = customDuration > 0f ? customDuration : (isHeavy ? heavyHitstop : defaultHitstop);
            dur = Mathf.Clamp(dur, 0.01f, 0.055f);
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
        /// Registers an enemy hit with crisp per-enemy floating damage popups + ONE compact shared HIT streak badge:
        /// - Spawns an individual damage popup directly above THAT hit enemy's head/collider top (normal warm-white #FFF6E0;
        ///   crit ~1.28x larger gold-orange #FFD24C with '!' &amp; punch scale 1.35 -> 1.0).
        /// - Updates strictly ONE compact shared 'xN HIT' counter off to the side near Aren (never obscures enemy heads!).
        /// </summary>
        public void RegisterCombatHit(Transform target, Vector3 worldPos, int damage, bool isBoss = false, bool isCrit = false)
        {
            if (_comboTimer <= 0f)
            {
                _comboCount = 0;
            }

            _comboCount++;
            _comboTimer = comboDecaySeconds;
            _comboPop = 1f;
            _lastHitWorldPos = target != null ? target.position : worldPos;

            if (!GameSettingsManager.ShowDamageNumbers) return;

            // Anchor strictly above THIS specific enemy's head / collider top with subtle ±0.14u horizontal stagger
            Vector3 anchorPos = ResolveTargetHeadAnchor(target, worldPos, isBoss);
            float[] staggerOffsets = { -0.14f, 0.14f, -0.05f, 0.08f };
            float xOff = staggerOffsets[_popupStaggerIdx % staggerOffsets.Length];
            _popupStaggerIdx++;
            SpawnPerEnemyDamageNumber(anchorPos + new Vector3(xOff, 0f, 0f), Mathf.Max(1, damage), xOff, isCrit);

            // Refresh strictly ONE compact shared 'xN HIT' streak badge off to the side
            RefreshSharedHitStreakDisplay();
        }

        private static Vector3 ResolveTargetHeadAnchor(Transform target, Vector3 fallbackWorldPos, bool isBoss)
        {
            if (target == null)
                return fallbackWorldPos + new Vector3(0f, isBoss ? 1.15f : 0.72f, 0f);

            Collider2D col = target.GetComponentInChildren<Collider2D>();
            if (col != null)
            {
                Bounds b = col.bounds;
                return new Vector3(b.center.x, b.max.y + (isBoss ? 0.34f : 0.24f), 0f);
            }
            return target.position + new Vector3(0f, isBoss ? 1.28f : 0.86f, 0f);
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
            if (!GameSettingsManager.ShowDamageNumbers) return;
            SpawnPerEnemyDamageNumber(worldPos + new Vector3(0f, 0.55f, 0f), Mathf.Max(1, damage), Random.value < 0.5f ? -0.12f : 0.12f, isCrit);
        }

        private void SpawnPerEnemyDamageNumber(Vector3 worldPos, int damage, float staggerX, bool isCrit)
        {
            GameObject root = new GameObject(isCrit ? "VFX_EnemyCritDmg" : "VFX_EnemyDmg");
            root.transform.position = worldPos;

            string txt = isCrit ? $"{damage}!" : damage.ToString();
            Color col = isCrit
                ? new Color(1.00f, 0.824f, 0.298f, 1f) // #FFD24C vibrant gold-orange Crit
                : new Color(1.00f, 0.965f, 0.878f, 1f); // #FFF6E0 crisp warm-white Normal

            WorldOutlinedText created = BuildOutlinedText(
                root,
                txt,
                fontSize: isCrit ? 44 : 34,
                charSize: isCrit ? 0.056f : 0.050f,
                col,
                sortingOrder: isCrit ? 26 : 23,
                outlineOffset: isCrit ? 0.025f : 0.021f);

            _popups.Add(new DamagePopupItem
            {
                go = root,
                mainText = created.mainText,
                outlines = created.outlines,
                velocity = new Vector3(staggerX * 1.35f, isCrit ? 1.48f : 1.30f, 0f),
                age = 0f,
                lifetime = isCrit ? 0.80f : 0.74f,
                baseScale = isCrit ? 1.12f : 0.88f,
                color = col,
                maxAlpha = 1f
            });
        }

        private Vector3 ResolveHitBadgeAnchor()
        {
            ThungLungVanMoc.Player.ArenPlayerController player = ThungLungVanMoc.Player.ArenPlayerController.Instance;
            if (player != null)
            {
                return player.transform.position + new Vector3(0.92f, 1.16f, 0f);
            }
            return _lastHitWorldPos + new Vector3(0.95f, 1.05f, 0f);
        }

        private void RefreshSharedHitStreakDisplay()
        {
            if (_hitsBannerDisplay == null || _hitsBannerDisplay.go == null)
            {
                GameObject bannerGo = new GameObject("VFX_ComboHitsPopup");
                DontDestroyOnLoad(bannerGo);
                _hitsBannerDisplay = BuildOutlinedText(bannerGo, "", fontSize: 28, charSize: 0.042f, new Color(0.54f, 0.97f, 0.94f, 1f), sortingOrder: 27, outlineOffset: 0.020f);
            }

            bool showHitsBanner = _comboCount >= 2;
            _hitsBannerDisplay.go.SetActive(showHitsBanner);
            if (showHitsBanner)
            {
                SetOutlinedTextString(_hitsBannerDisplay, $"x{_comboCount} HIT");
                _hitsBannerDisplay.go.transform.position = ResolveHitBadgeAnchor();
            }
        }

        private void UpdateCumulativeComboDisplay(float udt)
        {
            if (_comboTimer <= 0f)
            {
                if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null && _hitsBannerDisplay.go.activeSelf)
                    _hitsBannerDisplay.go.SetActive(false);
                return;
            }

            _comboTimer -= udt;
            if (_comboPop > 0f) _comboPop = Mathf.Max(0f, _comboPop - udt * 6.5f);

            if (_comboTimer <= 0f)
            {
                _comboCount = 0;
                if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null) _hitsBannerDisplay.go.SetActive(false);
                return;
            }

            float fadeAlpha = Mathf.Clamp01(_comboTimer / 0.42f);

            if (_hitsBannerDisplay != null && _hitsBannerDisplay.go != null && _hitsBannerDisplay.go.activeSelf)
            {
                Vector3 desired = ResolveHitBadgeAnchor() + new Vector3(0f, _comboPop * 0.05f, 0f);
                _hitsBannerDisplay.go.transform.position = Vector3.Lerp(
                    _hitsBannerDisplay.go.transform.position, desired, 1f - Mathf.Exp(-14f * udt));
                float hitScale = 0.92f + _comboPop * 0.24f;
                _hitsBannerDisplay.go.transform.localScale = Vector3.one * hitScale;

                Color hitCol = _comboCount >= 4
                    ? new Color(1.0f, 0.86f, 0.36f, fadeAlpha)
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
            Sprite baseSmear = isHeavy
                ? (_res != null && _res.slashSmearHeavySprite != null ? _res.slashSmearHeavySprite : (_res != null ? _res.slashArcSprite : null))
                : (_res != null && _res.slashSmearWideSprite != null ? _res.slashSmearWideSprite : (_res != null ? _res.slashArcSprite : null));
            if (baseSmear == null) return;

            int swordLvl = ThungLungVanMoc.Player.PlayerProgressState.HasInstance ? ThungLungVanMoc.Player.PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite dedicatedEmerald = isHeavy
                ? (_res != null ? _res.slashSmearHeavyEmerald : null)
                : (_res != null ? _res.slashSmearWideEmerald : null);
            Sprite smear = GetSwordTierSprite(baseSmear, swordLvl, dedicatedEmerald);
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

            ResolveSwordSlashColors(swordLvl, out Color bodyTint, out Color coreTint);
            // Dedicated / luminance-remapped tier textures (+2 and up) already bake vibrant target colors — keep pure white so zero cyan bleed or darkening!
            Color tint = GetSwordVfxTier(swordLvl) >= 1
                ? new Color(1f, 1f, 1f, isHeavy ? 0.99f : 0.96f)
                : (isHeavy ? coreTint : bodyTint);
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
            Sprite baseStreak = _res != null ? _res.thrustStreakSprite : null;
            if (baseStreak == null)
            {
                SpawnSlashArc(worldPos, attackDir, flipArc: false, scale: scale * 0.95f, isHeavy: true, scaleYMult: 0.56f, angleOffsetDeg: 0f, forwardOffset: 0.22f);
                return;
            }

            int swordLvl = ThungLungVanMoc.Player.PlayerProgressState.HasInstance ? ThungLungVanMoc.Player.PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite streak = GetSwordTierSprite(baseStreak, swordLvl, _res != null ? _res.thrustStreakEmerald : null);
            if (streak == null) streak = baseStreak;

            Vector2 dir = attackDir.sqrMagnitude > 0.001f ? attackDir.normalized : Vector2.right;
            GameObject go = new GameObject("VFX_ArenThrustStreak");
            go.transform.position = worldPos + (Vector3)(dir * 0.16f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = streak;
            if (_res != null && _res.slashMaterial != null) sr.sharedMaterial = _res.slashMaterial;
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 1;

            ResolveSwordSlashColors(swordLvl, out Color bodyTint, out Color coreTint);
            Color tint = GetSwordVfxTier(swordLvl) >= 1
                ? new Color(1f, 1f, 1f, 0.98f)
                : Color.Lerp(bodyTint, coreTint, 0.35f);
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
                        startColor = i % 2 == 0 ? coreTint : bodyTint
                    };
                    _sparkPS.Emit(ep, 1);
                }
            }
        }

        public static int GetSwordVfxTier(int swordLevel)
        {
            return swordLevel >= 10 ? 5 : Mathf.Clamp(swordLevel / 2, 0, 5);
        }

        /// <summary>
        /// Returns the tier-accurate VFX sprite for the player's current Ancient Sword upgrade level:
        /// - +0..+1: original Cyan-Blue sprite untouched.
        /// - +2..+3: dedicated crisp pixel-art Emerald PNG when assigned, else cached runtime luminance-remapped Emerald copy.
        /// - +4..+10: future-proof cached runtime luminance-remapped tier sprites (Moon-Amber, Astral Violet, Solar Crimson, Sacred Gold-Jade).
        /// </summary>
        public static Sprite GetSwordTierSprite(Sprite baseSprite, int swordLevel, Sprite dedicatedEmerald = null)
        {
            if (baseSprite == null) return null;
            int tier = GetSwordVfxTier(swordLevel);
            if (tier <= 0) return baseSprite;
            if (tier == 1 && dedicatedEmerald != null) return dedicatedEmerald;

            var key = (baseSprite, tier);
            if (_tierVfxSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Texture2D remappedTex = GetOrCreateTierRemappedTexture(baseSprite.texture, tier);
            if (remappedTex == null) return baseSprite;

            Rect r = baseSprite.rect;
            Vector2 normPivot = new Vector2(
                r.width > 0.001f ? baseSprite.pivot.x / r.width : 0.5f,
                r.height > 0.001f ? baseSprite.pivot.y / r.height : 0.5f);
            Sprite created = Sprite.Create(remappedTex, r, normPivot, baseSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect, baseSprite.border);
            created.name = $"{baseSprite.name}_tier{tier}";
            _tierVfxSpriteCache[key] = created;
            return created;
        }

        public static Sprite[] GetSwordTierFrames(Sprite[] baseFrames, int swordLevel, Sprite[] dedicatedEmeraldFrames = null)
        {
            if (baseFrames == null || baseFrames.Length == 0) return baseFrames;
            int tier = GetSwordVfxTier(swordLevel);
            if (tier <= 0) return baseFrames;
            if (tier == 1 && dedicatedEmeraldFrames != null && dedicatedEmeraldFrames.Length > 0 && dedicatedEmeraldFrames[0] != null)
                return dedicatedEmeraldFrames;

            Sprite[] remapped = new Sprite[baseFrames.Length];
            for (int i = 0; i < baseFrames.Length; i++)
                remapped[i] = GetSwordTierSprite(baseFrames[i], swordLevel);
            return remapped;
        }

        private static Texture2D GetOrCreateTierRemappedTexture(Texture2D srcTex, int tier)
        {
            if (srcTex == null) return null;
            var key = (srcTex, tier);
            if (_tierVfxTexCache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;

            int w = srcTex.width;
            int h = srcTex.height;
            RenderTexture prevRt = RenderTexture.active;
            RenderTexture tmpRt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D dst = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false, linear: false);
            dst.name = $"{srcTex.name}_Tier{tier}";
            dst.filterMode = FilterMode.Point;
            dst.wrapMode = TextureWrapMode.Clamp;

            try
            {
                Graphics.Blit(srcTex, tmpRt);
                RenderTexture.active = tmpRt;
                dst.ReadPixels(new Rect(0, 0, w, h), 0, 0, recalculateMipMaps: false);
            }
            finally
            {
                RenderTexture.active = prevRt;
                RenderTexture.ReleaseTemporary(tmpRt);
            }

            GetTierRampStops(tier, out Color cDeep, out Color cOuter, out Color cBody, out Color cCore);
            Color32[] pixels = dst.GetPixels32();
            float lo = 1f;
            float hi = 0f;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                if (p.a < 12) continue;
                float lum = (0.28f * p.r + 0.42f * p.g + 0.30f * p.b) / 255f;
                float v = Mathf.Max(p.r, Mathf.Max(p.g, p.b)) / 255f;
                float raw = 0.55f * lum + 0.45f * v;
                if (raw < lo) lo = raw;
                if (raw > hi) hi = raw;
            }
            float span = Mathf.Max(0.18f, hi - lo);

            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                if (p.a == 0) continue;
                float lum = (0.28f * p.r + 0.42f * p.g + 0.30f * p.b) / 255f;
                float v = Mathf.Max(p.r, Mathf.Max(p.g, p.b)) / 255f;
                float t = Mathf.Clamp01(((0.55f * lum + 0.45f * v) - lo) / span);
                if (p.r >= 235 && p.g >= 242 && p.b >= 242) t = Mathf.Max(t, 0.96f);
                else if (p.r >= 210 && p.g >= 235 && p.b >= 235) t = Mathf.Max(t, 0.86f);

                Color mapped;
                if (t <= 0.32f) mapped = Color.Lerp(cDeep, cOuter, t / 0.32f);
                else if (t <= 0.64f) mapped = Color.Lerp(cOuter, cBody, (t - 0.32f) / 0.32f);
                else if (t <= 0.86f) mapped = Color.Lerp(cBody, cCore, (t - 0.64f) / 0.22f);
                else mapped = Color.Lerp(cCore, Color.white, (t - 0.86f) / 0.14f);

                mapped.a = p.a / 255f;
                pixels[i] = mapped;
            }

            dst.SetPixels32(pixels);
            dst.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            _tierVfxTexCache[key] = dst;
            return dst;
        }

        private static void GetTierRampStops(int tier, out Color cDeep, out Color cOuter, out Color cBody, out Color cCore)
        {
            switch (tier)
            {
                case 2: // Moon-Amber (+4..+5)
                    cDeep = new Color(0.28f, 0.16f, 0.04f, 1f);
                    cOuter = new Color(0.68f, 0.42f, 0.08f, 1f);
                    cBody = new Color(0.97f, 0.78f, 0.30f, 1f);
                    cCore = new Color(1.00f, 0.95f, 0.72f, 1f);
                    break;
                case 3: // Astral Violet (+6..+7)
                    cDeep = new Color(0.18f, 0.06f, 0.30f, 1f);
                    cOuter = new Color(0.45f, 0.18f, 0.72f, 1f);
                    cBody = new Color(0.72f, 0.42f, 1.00f, 1f);
                    cCore = new Color(0.92f, 0.82f, 1.00f, 1f);
                    break;
                case 4: // Solar Crimson (+8..+9)
                    cDeep = new Color(0.30f, 0.05f, 0.06f, 1f);
                    cOuter = new Color(0.72f, 0.14f, 0.14f, 1f);
                    cBody = new Color(1.00f, 0.36f, 0.32f, 1f);
                    cCore = new Color(1.00f, 0.82f, 0.72f, 1f);
                    break;
                case 5: // Sacred Gold-Jade (+10)
                    cDeep = new Color(0.08f, 0.28f, 0.20f, 1f);
                    cOuter = new Color(0.20f, 0.66f, 0.48f, 1f);
                    cBody = new Color(0.46f, 1.00f, 0.83f, 1f);
                    cCore = new Color(1.00f, 0.97f, 0.81f, 1f);
                    break;
                default: // Emerald-Forest Green (+2..+3): #0E6E42 -> #34D97B -> #B8FFD0 -> #FFFFFF
                    cDeep = new Color(0.031f, 0.204f, 0.118f, 1f);
                    cOuter = new Color(0.055f, 0.431f, 0.259f, 1f);
                    cBody = new Color(0.204f, 0.851f, 0.482f, 1f);
                    cCore = new Color(0.722f, 1.000f, 0.816f, 1f);
                    break;
            }
        }

        // Clean 5-chapter tier-indexed Ancient Sword slash palette table:
        // 0-1: Default Cyan-Blue | 2-3: Ch.1 Boss Emerald-Forest Green (#34D97B / #A8FFC4) |
        // 4-5: Ch.2 Moon-Amber | 6-7: Ch.3 Astral Violet | 8-9: Ch.4 Solar Crimson | 10: Ch.5 Sacred Prismatic
        private static readonly (Color body, Color core)[] SwordSlashTierPalette =
        {
            (new Color(0.76f, 0.94f, 1.00f, 0.92f), new Color(0.95f, 0.99f, 1.00f, 0.96f)), // +0..+1 Cyan-Blue
            (new Color(0.204f, 0.851f, 0.482f, 0.98f), new Color(0.659f, 1.000f, 0.769f, 0.99f)), // +2..+3 Emerald Green (#34D97B / #A8FFC4)
            (new Color(0.965f, 0.784f, 0.298f, 0.98f), new Color(1.000f, 0.953f, 0.722f, 0.99f)), // +4..+5 Ch.2 Moon-Amber
            (new Color(0.722f, 0.420f, 1.000f, 0.98f), new Color(0.918f, 0.824f, 1.000f, 0.99f)), // +6..+7 Ch.3 Astral Violet
            (new Color(1.000f, 0.365f, 0.322f, 0.98f), new Color(1.000f, 0.816f, 0.722f, 0.99f)), // +8..+9 Ch.4 Solar Crimson
            (new Color(0.455f, 1.000f, 0.831f, 0.99f), new Color(1.000f, 0.973f, 0.808f, 1.00f)), // +10 Ch.5 Sacred Gold-Jade
        };

        public static void ResolveSwordSlashColors(int swordLevel, out Color bodyColor, out Color coreColor)
        {
            int tier = swordLevel >= 10 ? 5 : Mathf.Clamp(swordLevel / 2, 0, SwordSlashTierPalette.Length - 1);
            bodyColor = SwordSlashTierPalette[tier].body;
            coreColor = SwordSlashTierPalette[tier].core;
            if (swordLevel == 1)
            {
                // Subtle brighter mist-cyan sheen at +1 while staying cleanly in the cyan-blue tier
                bodyColor = new Color(0.58f, 0.96f, 1.00f, 0.95f);
                coreColor = new Color(0.84f, 1.00f, 1.00f, 0.97f);
            }
        }

        private void SpawnSwingTrailSparks(Vector3 pos, Vector2 dir, bool isHeavy)
        {
            EnsureParticleSystems();
            if (_sparkPS == null) return;
            int swordLvl = ThungLungVanMoc.Player.PlayerProgressState.HasInstance ? ThungLungVanMoc.Player.PlayerProgressState.Instance.AncientSwordLevel : 0;
            ResolveSwordSlashColors(swordLvl, out Color bodyTint, out Color coreTint);
            int count = isHeavy ? 5 : 2;
            for (int i = 0; i < count; i++)
            {
                float spread = Random.Range(-70f, 70f) * Mathf.Deg2Rad;
                float cs = Mathf.Cos(spread), sn = Mathf.Sin(spread);
                Vector2 v = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
                Color col = isHeavy && i == 0
                    ? coreTint
                    : Color.Lerp(bodyTint, coreTint, Random.value * 0.55f);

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

            int swordLvl = ThungLungVanMoc.Player.PlayerProgressState.HasInstance ? ThungLungVanMoc.Player.PlayerProgressState.Instance.AncientSwordLevel : 0;
            ResolveSwordSlashColors(swordLvl, out Color bodyTint, out Color coreTint);
            bool emeraldPlus = GetSwordVfxTier(swordLvl) >= 1;

            Vector2 dir = hitDir.sqrMagnitude > 0.01f ? hitDir.normalized : Vector2.right;
            int count = isCrit ? 9 : 5;
            for (int i = 0; i < count; i++)
            {
                float spread = Random.Range(-65f, 65f) * Mathf.Deg2Rad;
                float cs = Mathf.Cos(spread), sn = Mathf.Sin(spread);
                Vector2 vDir = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
                float spd = Random.Range(1.6f, isCrit ? 3.8f : 2.9f);

                Color col = isCrit
                    ? (emeraldPlus
                        ? Color.Lerp(coreTint, new Color(1.0f, 0.96f, 0.62f, 1f), Random.value * 0.55f)
                        : Color.Lerp(new Color(1.0f, 0.93f, 0.46f, 1f), Color.white, Random.value * 0.45f))
                    : (emeraldPlus
                        ? Color.Lerp(bodyTint, coreTint, Random.value * 0.65f)
                        : Color.Lerp(new Color(0.56f, 0.97f, 0.95f, 1f), Color.white, Random.value * 0.60f));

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
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
