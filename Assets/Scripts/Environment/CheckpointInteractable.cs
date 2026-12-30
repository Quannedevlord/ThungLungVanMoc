using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Unified Pixel-Art Campfire Checkpoint ("Lửa trại Điểm Nghỉ &amp; Dịch Chuyển").
    /// Reuses the exact cozy 64px pixel-art campfire setup from Map1A's Training Yard (campfire_ring_stone,
    /// Mat_FireFlame_Map1A, Mat_GlowFire_Map1A, CampfireEmbersFX with embers + rising smoke, and Light2DFlicker).
    /// - Active (Lit): animated pixel-snapped flame, warm orange-amber glow halo, flickering Light2D, embers &amp; smoke.
    /// - Inactive (Unlit): crisp pixel-art unlit stone ring &amp; charred logs derived from campfire_ring_stone
    ///   (flame removed + subtle cool ash tint), with glow, light, embers &amp; smoke hidden.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CheckpointInteractable : MonoBehaviour, IPlayerInteractable
    {
        [Header("Checkpoint Identity")]
        [SerializeField] private string checkpointId = CheckpointManager.VillageCheckpointId;
        [SerializeField] private string displayName = "Làng Mộc Khê";
        [SerializeField] private string sceneName = "Map1A_MocKhe";
        [SerializeField] private string spawnMarkerName = "Spawn_Checkpoint_Map1A";
        [SerializeField] private float interactRadius = 1.65f;
        [SerializeField] private Vector3 spawnOffset = new Vector3(0f, -0.82f, 0f);
        [SerializeField] private bool isPreBossCheckpoint;

        [Header("Pixel Campfire Visuals")]
        [SerializeField] private SpriteRenderer shrineRenderer;
        [SerializeField] private SpriteRenderer glowHaloRenderer;
        [SerializeField] private Light2D glowLight;
        [SerializeField] private Light2DFlicker lightFlicker;
        [SerializeField] private CampfireEmbersFX embersFx;
        [SerializeField] private BoxCollider2D stoneRingCollider;
        [SerializeField] private ProjectedSpriteShadow campfireShadow;
        [SerializeField] private float pixelCampfireScale = 1.12f;

        private static Sprite _cachedUnlitCampfireSprite;
        private static Sprite _cachedLitSourceKey;
        private static Sprite _cachedWhite4x4Sprite;
        private static Sprite _cachedPromptPillSprite;
        private static Canvas _promptCanvas;
        private static GameObject _promptPillRoot;
        private static Text _promptPillText;
        private static CheckpointInteractable _promptOwner;

        private CircleCollider2D _trigger;
        private Material _defaultSpriteMat;
        private MaterialPropertyBlock _mpb;
        private bool _playerInRange;
        private bool _unlocked;

        public string CheckpointId => checkpointId;
        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public string SpawnMarkerName => spawnMarkerName;
        public float InteractRadius => interactRadius;
        public Vector3 SpawnOffset => spawnOffset;
        public Vector3 SpawnWorldPosition => transform.position + spawnOffset;
        public bool IsPreBossCheckpoint => isPreBossCheckpoint;
        public bool IsPlayerInsideTrigger => _playerInRange;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCachedSprites()
        {
            _cachedUnlitCampfireSprite = null;
            _cachedLitSourceKey = null;
            _cachedWhite4x4Sprite = null;
            _cachedPromptPillSprite = null;
            _promptCanvas = null;
            _promptPillRoot = null;
            _promptPillText = null;
            _promptOwner = null;
        }

        public void Configure(string id, string label, string targetScene, string spawnMarker, float radius = 1.65f, bool preBoss = false)
        {
            checkpointId = id;
            displayName = label;
            sceneName = targetScene;
            spawnMarkerName = spawnMarker;
            interactRadius = Mathf.Max(0.95f, radius);
            isPreBossCheckpoint = preBoss;
            if (_trigger != null) _trigger.radius = interactRadius;
            EnsureVisuals();
            RefreshVisualState();
        }

        private void Awake()
        {
            _trigger = GetComponent<CircleCollider2D>();
            if (_trigger == null) _trigger = gameObject.AddComponent<CircleCollider2D>();
            _trigger.isTrigger = true;
            _trigger.radius = interactRadius;

            EnsureVisuals();
            CheckpointManager.RegisterCheckpoint(this);
        }

        private void OnEnable()
        {
            CheckpointManager.RegisterCheckpoint(this);
            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.OnStatsChanged += RefreshVisualState;
            RefreshVisualState();
        }

        private void OnDisable()
        {
            _playerInRange = false;
            HidePromptIfOwned();
            CheckpointManager.UnregisterCheckpoint(this);
            if (PlayerProgressState.HasInstance)
                PlayerProgressState.Instance.OnStatsChanged -= RefreshVisualState;
        }

        private void OnDestroy()
        {
            HidePromptIfOwned();
        }

        private void Start()
        {
            RefreshVisualState();
        }

        private void Update()
        {
            if (_playerInRange)
            {
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player == null || player.IsDead || Vector2.Distance(player.transform.position, transform.position) > interactRadius + 0.45f)
                {
                    _playerInRange = false;
                }
            }

            bool shouldShow = Application.isPlaying && _playerInRange && !EscMenuHud.IsMenuOpen && !SaveSlotMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !IntroCutsceneController.IsPlaying && !SwordPullCutsceneController.IsPlaying && !Map1CTempleGateController.IsPlayingCutscene && !Map1CTempleGateController.IsAnyModalOpen;
            if (shouldShow)
            {
                ShowPromptPill();
            }
            else
            {
                HidePromptIfOwned();
            }
        }

        public void RefreshVisualState()
        {
            _unlocked = PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsCheckpointUnlocked(checkpointId);

            UiThemeConfig theme = UiThemeConfig.LoadOptional();
            Sprite litSprite = theme != null ? theme.pixel_campfire_lit : null;
            Sprite unlitSprite = litSprite != null ? GetOrCreateUnlitPixelCampfire(litSprite) : null;

            if (shrineRenderer != null)
            {
                shrineRenderer.sortingLayerName = "Y_Sorted";
                shrineRenderer.sortingOrder = 0;
                shrineRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                shrineRenderer.transform.localScale = new Vector3(pixelCampfireScale, pixelCampfireScale, 1f);

                if (_unlocked && litSprite != null)
                {
                    shrineRenderer.sprite = litSprite;
                    shrineRenderer.color = Color.white;
                    if (theme != null && theme.campfire_flame_material != null)
                    {
                        shrineRenderer.sharedMaterial = theme.campfire_flame_material;
                        _mpb ??= new MaterialPropertyBlock();
                        shrineRenderer.GetPropertyBlock(_mpb);
                        _mpb.SetVector("_SpriteUVRect", DataUtility.GetOuterUV(litSprite));
                        shrineRenderer.SetPropertyBlock(_mpb);
                    }
                    else
                    {
                        if (_defaultSpriteMat != null) shrineRenderer.sharedMaterial = _defaultSpriteMat;
                        shrineRenderer.SetPropertyBlock(null);
                    }
                }
                else
                {
                    if (_defaultSpriteMat != null) shrineRenderer.sharedMaterial = _defaultSpriteMat;
                    shrineRenderer.SetPropertyBlock(null);
                    shrineRenderer.sprite = unlitSprite != null ? unlitSprite : litSprite;
                    shrineRenderer.color = unlitSprite != null
                        ? new Color(0.90f, 0.91f, 0.95f, 1f)
                        : new Color(0.56f, 0.56f, 0.62f, 1f);
                }
            }

            if (glowHaloRenderer != null)
            {
                if (theme != null && theme.campfire_glow_material != null && glowHaloRenderer.sharedMaterial != theme.campfire_glow_material)
                    glowHaloRenderer.sharedMaterial = theme.campfire_glow_material;
                glowHaloRenderer.enabled = _unlocked;
            }

            if (glowLight != null)
            {
                glowLight.color = new Color(1.0f, 0.62f, 0.22f, 1f);
                glowLight.intensity = _unlocked ? 0.82f : 0f;
                glowLight.enabled = _unlocked;
            }
            if (lightFlicker != null)
            {
                lightFlicker.enabled = _unlocked;
            }

            if (embersFx != null)
            {
                embersFx.SetEmitting(_unlocked);
            }

            // Sync realistic stone-ring ground-hugger shadow (flame NEVER casts a black shadow!)
            SyncCampfireShadowState(_unlocked);
        }

        private void SyncCampfireShadowState(bool isLit)
        {
            if (shrineRenderer == null) return;
            if (campfireShadow == null)
                campfireShadow = shrineRenderer.GetComponent<ProjectedSpriteShadow>();

            MapShadowController mapShadow = FindFirstObjectByType<MapShadowController>();
            Material castMat = mapShadow != null ? mapShadow.castShadowMaterial : null;

            if (campfireShadow == null && castMat != null)
            {
                campfireShadow = shrineRenderer.gameObject.AddComponent<ProjectedSpriteShadow>();
            }
            if (campfireShadow == null) return;

            // Stone ring sits at y=4..33 / 64px (groundOffsetY=0.0625, maxShadowHeight01=0.515 excludes flame & outline!).
            // When LIT, warm firelight softens the stone rim shadow (opacity 0.50, fireAtten 0.72).
            // When UNLIT, cold stones & charred logs cast a natural low ground-hugger shadow (opacity 0.78, fireAtten 0.0).
            float op = isLit ? 0.50f : 0.78f;
            float fireAtten = isLit ? 0.72f : 0.0f;
            if (castMat != null)
            {
                campfireShadow.Configure(
                    material: castMat,
                    computedGroundOffsetY: 0.0625f,
                    sortingLayer: "GroundDetail",
                    sortingOrder: 4,
                    opacity: op,
                    parallelWall: false,
                    wallOffset: default,
                    cleanPropMaterial: null,
                    stripBakedOval: false,
                    foliageDapple: false,
                    groundHugger: true,
                    maxHeightRatio: 0.515f,
                    excludeFire: true,
                    fireAtten: fireAtten);
            }
            else
            {
                campfireShadow.SetFireShadowState(op, fireAtten, maxHeightRatio: 0.515f, excludeFire: true);
            }
        }

        public bool CanInteract(ArenPlayerController player) =>
            !EscMenuHud.IsMenuOpen && !SaveSlotMenuHud.IsMenuOpen && !SaveSlotMenuHud.RecentlyClosed && !DialogueBoxHud.IsDialogueOpen && !IntroCutsceneController.IsPlaying && !IntroCutsceneController.RecentlyFinished && !SwordPullCutsceneController.IsPlaying && !Map1CTempleGateController.IsPlayingCutscene;

        public string GetInteractPrompt()
        {
            if (Map1BSwordGladeController.IsActiveTrialLockingCampfire)
                return "[Khóa] Không thể nghỉ khi đang thử thách";
            if (Map1CTempleGateController.IsCampfireLockedInMap1C)
                return "[Khóa] Không thể nghỉ khi đang chiến đấu";
            return _unlocked ? "[E] Nghỉ, Lưu / Tải & Dịch chuyển" : "[E] Đốt lửa trại & Nghỉ";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            if (Map1BSwordGladeController.IsActiveTrialLockingCampfire || Map1CTempleGateController.IsCampfireLockedInMap1C)
            {
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast(
                    Map1CTempleGateController.IsCampfireLockedInMap1C
                        ? "Không thể nghỉ hoặc lưu khi đang chiến đấu!"
                        : "Không thể nghỉ hoặc lưu khi đang thử thách / chiến đấu!",
                    2.4f);
                return;
            }
            CheckpointManager.Instance.RestAtCheckpoint(this);
            RefreshVisualState();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() != null)
                _playerInRange = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() != null)
                _playerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() != null)
            {
                _playerInRange = false;
                HidePromptIfOwned();
            }
        }

        private string GetPromptDisplayLocation()
        {
            if (checkpointId == CheckpointManager.PreBossCheckpointId ||
                string.Equals(sceneName, "Map1C_TempleGate", System.StringComparison.OrdinalIgnoreCase))
            {
                return "Cổng Đền";
            }
            return string.IsNullOrWhiteSpace(displayName) ? "Lửa Trại" : displayName.Trim();
        }

        private void ShowPromptPill()
        {
            EnsurePromptPillUi();
            if (_promptPillRoot == null || _promptPillText == null) return;

            _promptOwner = this;
            string prompt = $"{GetInteractPrompt()}  ·  {GetPromptDisplayLocation()}";
            if (_promptPillText.text != prompt)
            {
                _promptPillText.text = prompt;
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_promptPillRoot.transform);
            }
            if (!_promptPillRoot.activeSelf) _promptPillRoot.SetActive(true);
        }

        private void HidePromptIfOwned()
        {
            if (_promptOwner == this)
            {
                _promptOwner = null;
                if (_promptPillRoot != null && _promptPillRoot.activeSelf)
                    _promptPillRoot.SetActive(false);
            }
        }

        private static void EnsurePromptPillUi()
        {
            if (_promptCanvas != null && _promptPillRoot != null && _promptPillText != null) return;

            GameObject canvasGo = new GameObject("[CampfirePrompt_HUD_Canvas]");
            DontDestroyOnLoad(canvasGo);

            _promptCanvas = canvasGo.AddComponent<Canvas>();
            _promptCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _promptCanvas.pixelPerfect = true;
            _promptCanvas.sortingOrder = 55;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Center-Bottom auto-sizing pill with ContentSizeFitter + generous horizontal padding (zero clipping/drift!)
            _promptPillRoot = new GameObject("CampfirePrompt_Pill", typeof(RectTransform));
            _promptPillRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = (RectTransform)_promptPillRoot.transform;
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 44f);

            Image bg = _promptPillRoot.AddComponent<Image>();
            bg.sprite = GetOrCreatePromptPillSprite();
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            HorizontalLayoutGroup hlg = _promptPillRoot.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 10, 10);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            ContentSizeFitter fitter = _promptPillRoot.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject txtGo = new GameObject("PromptText", typeof(RectTransform));
            txtGo.transform.SetParent(_promptPillRoot.transform, false);
            _promptPillText = txtGo.AddComponent<CrispUiText>();
            _promptPillText.font = GameFontProvider.UiBoldFont;
            _promptPillText.fontSize = 20;
            _promptPillText.fontStyle = FontStyle.Normal;
            _promptPillText.alignment = TextAnchor.MiddleCenter;
            _promptPillText.color = new Color(0.98f, 0.92f, 0.76f, 1f);
            _promptPillText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _promptPillText.verticalOverflow = VerticalWrapMode.Overflow;
            _promptPillText.raycastTarget = false;

            Shadow sh = txtGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.03f, 0.01f, 0.94f);
            sh.effectDistance = new Vector2(1.3f, -1.3f);

            LayoutElement le = txtGo.AddComponent<LayoutElement>();
            le.minWidth = 240f;

            _promptPillRoot.SetActive(false);
        }

        private static Sprite GetOrCreatePromptPillSprite()
        {
            if (_cachedPromptPillSprite != null) return _cachedPromptPillSprite;
            const int s = 24;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 ink = new Color32(34, 21, 12, 250);
            Color32 rimHi = new Color32(184, 142, 74, 252);
            Color32 rimSh = new Color32(108, 78, 42, 252);
            Color32 bgTop = new Color32(62, 40, 24, 240);
            Color32 bgBot = new Color32(44, 28, 16, 244);

            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x);
                    int dy = Mathf.Min(y, s - 1 - y);
                    if (dx + dy < 3) { tex.SetPixel(x, y, clear); continue; }
                    if (dx + dy == 3) { tex.SetPixel(x, y, ink); continue; }
                    int d = Mathf.Min(dx, dy);
                    if (d <= 1) { tex.SetPixel(x, y, ink); continue; }
                    if (d == 2) { tex.SetPixel(x, y, (y >= s - 4 || x <= 3) ? rimHi : rimSh); continue; }
                    float t = (float)y / (s - 1);
                    tex.SetPixel(x, y, Color32.Lerp(bgBot, bgTop, t));
                }
            }
            tex.Apply();
            _cachedPromptPillSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            return _cachedPromptPillSprite;
        }

        private void EnsureVisuals()
        {
            UiThemeConfig theme = UiThemeConfig.LoadOptional();
            Vector3 flameLocal = new Vector3(0.016f, 0.469f, 0f) * pixelCampfireScale;

            if (shrineRenderer == null)
            {
                Transform existing = transform.Find("Checkpoint_Shrine");
                GameObject go = existing != null ? existing.gameObject : new GameObject("Checkpoint_Shrine");
                if (existing == null) go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = new Vector3(pixelCampfireScale, pixelCampfireScale, 1f);
                shrineRenderer = go.GetComponent<SpriteRenderer>();
                if (shrineRenderer == null) shrineRenderer = go.AddComponent<SpriteRenderer>();
                _defaultSpriteMat = shrineRenderer.sharedMaterial;
                shrineRenderer.sortingLayerName = "Y_Sorted";
                shrineRenderer.sortingOrder = 0;
                shrineRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
            }
            else if (_defaultSpriteMat == null)
            {
                _defaultSpriteMat = shrineRenderer.sharedMaterial;
            }

            // Tight stone-ring collider matching Map1A's Campfire_South (size 0.76x0.42, clear of south spawnOffset)
            if (stoneRingCollider == null)
            {
                Transform colChild = transform.Find("Campfire_StoneRing_Blocker");
                GameObject colGo = colChild != null ? colChild.gameObject : new GameObject("Campfire_StoneRing_Blocker");
                if (colChild == null) colGo.transform.SetParent(transform, false);
                colGo.transform.localPosition = Vector3.zero;
                stoneRingCollider = colGo.GetComponent<BoxCollider2D>();
                if (stoneRingCollider == null) stoneRingCollider = colGo.AddComponent<BoxCollider2D>();
                stoneRingCollider.isTrigger = false;
                stoneRingCollider.size = new Vector2(0.76f, 0.42f);
                stoneRingCollider.offset = new Vector2(0f, 0.28f);
            }

            // Warm additive orange-amber radial glow halo matching Map1A Halo_Campfire_South
            if (glowHaloRenderer == null)
            {
                Transform existingH = transform.Find("Halo_Checkpoint_Fire");
                GameObject haloGo = existingH != null ? existingH.gameObject : new GameObject("Halo_Checkpoint_Fire");
                if (existingH == null) haloGo.transform.SetParent(transform, false);
                haloGo.transform.localPosition = flameLocal;
                haloGo.transform.localScale = new Vector3(2.35f, 2.10f, 1f);
                glowHaloRenderer = haloGo.GetComponent<SpriteRenderer>();
                if (glowHaloRenderer == null) glowHaloRenderer = haloGo.AddComponent<SpriteRenderer>();
                glowHaloRenderer.sprite = GetOrCreateWhite4x4Sprite();
                if (theme != null && theme.campfire_glow_material != null)
                    glowHaloRenderer.sharedMaterial = theme.campfire_glow_material;
                glowHaloRenderer.color = Color.white;
                glowHaloRenderer.sortingLayerName = "AtmosphereFX";
                glowHaloRenderer.sortingOrder = 5;
                glowHaloRenderer.enabled = false;
            }

            // Flickering URP Point Light2D matching Map1A Campfire_PointLight2D
            if (glowLight == null)
            {
                Transform existingL = transform.Find("Checkpoint_PointLight2D");
                GameObject lightGo = existingL != null ? existingL.gameObject : new GameObject("Checkpoint_PointLight2D");
                if (existingL == null) lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.36f * pixelCampfireScale, 0f);
                glowLight = lightGo.GetComponent<Light2D>();
                if (glowLight == null) glowLight = lightGo.AddComponent<Light2D>();
                glowLight.lightType = Light2D.LightType.Point;
                glowLight.color = new Color(1.0f, 0.62f, 0.22f, 1f);
                glowLight.intensity = 0.82f;
                glowLight.pointLightInnerRadius = 0.25f;
                glowLight.pointLightOuterRadius = 3.45f;
                glowLight.falloffIntensity = 0.68f;
                if (!lightGo.TryGetComponent<Light2DFlicker>(out lightFlicker))
                    lightFlicker = lightGo.AddComponent<Light2DFlicker>();
                lightFlicker.Configure(0.22f, 0.34f, 7.2f, alwaysLitFire: true);
                glowLight.enabled = false;
                lightFlicker.enabled = false;
            }
            else if (lightFlicker == null)
            {
                if (!glowLight.TryGetComponent<Light2DFlicker>(out lightFlicker))
                    lightFlicker = glowLight.gameObject.AddComponent<Light2DFlicker>();
                lightFlicker.Configure(0.22f, 0.34f, 7.2f, alwaysLitFire: true);
            }

            // Rising pixel embers & gentle smoke matching Map1A Campfire_EmbersAndSmoke
            if (embersFx == null)
            {
                Transform existingFx = transform.Find("Checkpoint_EmbersAndSmoke");
                GameObject fxGo = existingFx != null ? existingFx.gameObject : new GameObject("Checkpoint_EmbersAndSmoke");
                if (existingFx == null) fxGo.transform.SetParent(transform, false);
                fxGo.transform.localPosition = flameLocal;

                ParticleSystem emberPs;
                if (!fxGo.TryGetComponent<ParticleSystem>(out emberPs))
                    emberPs = fxGo.AddComponent<ParticleSystem>();
                ParticleSystemRenderer psr = fxGo.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    if (theme != null && theme.campfire_embers_material != null)
                        psr.sharedMaterial = theme.campfire_embers_material;
                    psr.sortingLayerName = "AtmosphereFX";
                    psr.sortingOrder = 7;
                }

                Transform existingSmoke = fxGo.transform.Find("Checkpoint_Smoke");
                GameObject smokeGo = existingSmoke != null ? existingSmoke.gameObject : new GameObject("Checkpoint_Smoke");
                if (existingSmoke == null) smokeGo.transform.SetParent(fxGo.transform, false);
                smokeGo.transform.localPosition = Vector3.zero;
                ParticleSystem smokePs;
                if (!smokeGo.TryGetComponent<ParticleSystem>(out smokePs))
                    smokePs = smokeGo.AddComponent<ParticleSystem>();
                ParticleSystemRenderer smokePsr = smokeGo.GetComponent<ParticleSystemRenderer>();
                if (smokePsr != null)
                {
                    if (theme != null && theme.campfire_smoke_material != null)
                        smokePsr.sharedMaterial = theme.campfire_smoke_material;
                    else if (theme != null && theme.campfire_embers_material != null)
                        smokePsr.sharedMaterial = theme.campfire_embers_material;
                    smokePsr.sortingLayerName = "AtmosphereFX";
                    smokePsr.sortingOrder = 6;
                }

                if (!fxGo.TryGetComponent<CampfireEmbersFX>(out embersFx))
                    embersFx = fxGo.AddComponent<CampfireEmbersFX>();
                embersFx.SetSmokeSystem(smokePs);
                embersFx.SetEmitting(false);
            }
        }

        private static Sprite GetOrCreateWhite4x4Sprite()
        {
            if (_cachedWhite4x4Sprite != null) return _cachedWhite4x4Sprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color32[] px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            _cachedWhite4x4Sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _cachedWhite4x4Sprite;
        }

        /// <summary>
        /// Derives a crisp 64x64 Point-filtered unlit stone-ring &amp; charred-log Sprite directly from
        /// campfire_ring_stone once at runtime (works even when texture isReadable=false).
        /// Strips the burning flame &amp; flame outline above the stones, fills pit embers with dark charcoal ash,
        /// and cools/desaturates the ring slightly so dormant checkpoints look unmistakably unlit.
        /// </summary>
        private static Sprite GetOrCreateUnlitPixelCampfire(Sprite litSprite)
        {
            if (litSprite == null || litSprite.texture == null) return null;
            if (_cachedUnlitCampfireSprite != null && _cachedLitSourceKey == litSprite)
                return _cachedUnlitCampfireSprite;

            const int w = 64, h = 64;
            Vector4 uv = DataUtility.GetOuterUV(litSprite);
            Vector2 scale = new Vector2(uv.z - uv.x, uv.w - uv.y);
            Vector2 offset = new Vector2(uv.x, uv.y);

            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(litSprite.texture, rt, scale, offset);
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            Color32[] pixels = tex.GetPixels32();

            // API-agnostic orientation guard: flame is always in the upper half (y >= 32) of campfire_ring_stone.
            int topFlame = 0, botFlame = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = pixels[y * w + x];
                    if (c.a > 20 && c.r > 180 && c.g > 75 && (c.r - c.b) > 75)
                    {
                        if (y >= 32) topFlame++; else botFlame++;
                    }
                }
            }
            if (botFlame > topFlame)
            {
                for (int y = 0; y < h / 2; y++)
                {
                    int oy = h - 1 - y;
                    for (int x = 0; x < w; x++)
                    {
                        Color32 tmp = pixels[y * w + x];
                        pixels[y * w + x] = pixels[oy * w + x];
                        pixels[oy * w + x] = tmp;
                    }
                }
            }

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 ashDark = new Color32(46, 43, 46, 255);
            Color32 ashMid = new Color32(66, 63, 66, 255);
            Color32 charWood = new Color32(58, 44, 36, 255);

            // 1. Remove flame & flame outline cleanly above the stone ring (y >= 34) and across the top flame gap
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    Color32 c = pixels[idx];
                    if (c.a < 16) { pixels[idx] = clear; continue; }

                    if (y >= 34)
                    {
                        pixels[idx] = clear;
                        continue;
                    }

                    bool isFlame = c.r > 175 && c.g > 68 && (c.r - c.b) > 65;
                    if (y >= 31 && x >= 19 && x <= 44)
                    {
                        if (isFlame)
                        {
                            pixels[idx] = clear;
                            continue;
                        }
                    }

                    if (isFlame)
                    {
                        // Replace interior pit flame pixels with crisp 2x2 charcoal-ash & charred log pixels
                        int gx = (x / 2) + (y / 2) * 3;
                        pixels[idx] = (gx % 3 == 0) ? ashMid : ((gx % 2 == 0) ? ashDark : charWood);
                        continue;
                    }

                    // Subtle cool ash desaturation on remaining stones & unlit firewood
                    int lum = (c.r * 30 + c.g * 59 + c.b * 11) / 100;
                    int nr = (int)(c.r * 0.62f + lum * 0.34f);
                    int ng = (int)(c.g * 0.62f + lum * 0.35f);
                    int nb = (int)(c.b * 0.62f + lum * 0.39f);
                    pixels[idx] = new Color32(
                        (byte)Mathf.Clamp(nr, 0, 255),
                        (byte)Mathf.Clamp(ng, 0, 255),
                        (byte)Mathf.Clamp(nb, 0, 255),
                        c.a);
                }
            }

            // 2. Clean any stray 2px dark outline left floating at y = 32..33 above the removed flame gap
            for (int y = 32; y <= 33; y++)
            {
                for (int x = 20; x <= 43; x++)
                {
                    int idx = y * w + x;
                    Color32 c = pixels[idx];
                    if (c.a > 16 && c.r < 68 && c.g < 68 && c.b < 68)
                    {
                        // Keep outline only if directly bordering opaque stone/wood below
                        bool hasSolidBelow = pixels[(y - 2) * w + x].a > 16;
                        if (!hasSolidBelow) pixels[idx] = clear;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            Vector2 normPivot = new Vector2(
                litSprite.pivot.x / Mathf.Max(1f, litSprite.rect.width),
                litSprite.pivot.y / Mathf.Max(1f, litSprite.rect.height));

            _cachedUnlitCampfireSprite = Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                normPivot,
                litSprite.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            _cachedLitSourceKey = litSprite;
            return _cachedUnlitCampfireSprite;
        }
    }
}
