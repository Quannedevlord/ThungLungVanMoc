using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Diem Nghi &amp; Dich Chuyen (Checkpoint) co the kich hoat bang [E].
    /// - Khi chua mo khoa: den/tru da toi mau, mo dim.
    /// - Khi da kich hoat: ngọn lua/tinh the lam ngoc sang am, tro thanh diem hoi sinh &amp; dich chuyen.
    /// - Tu dong tao sprite pixel-art 24x32 neu khong gan sprite ben ngoai (khong xa file rac trong Assets/).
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
        [SerializeField] private bool isPreBossCheckpoint;

        [Header("Optional Visual Overrides")]
        [SerializeField] private SpriteRenderer shrineRenderer;
        [SerializeField] private SpriteRenderer flameRenderer;
        [SerializeField] private Light2D glowLight;

        private static Sprite _cachedPedestalSprite;
        private static Sprite _cachedFlameUnlitSprite;
        private static Sprite _cachedFlameLitSprite;
        private static Sprite _cachedShadowSprite;

        private CircleCollider2D _trigger;
        private bool _playerInRange;
        private bool _unlocked;
        private GUIStyle _promptStyle;
        private float _animPhase;

        public string CheckpointId => checkpointId;
        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public string SpawnMarkerName => spawnMarkerName;
        public float InteractRadius => interactRadius;
        public bool IsPreBossCheckpoint => isPreBossCheckpoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSprites()
        {
            _cachedPedestalSprite = null;
            _cachedFlameUnlitSprite = null;
            _cachedFlameLitSprite = null;
            _cachedShadowSprite = null;
        }

        public void Configure(string id, string label, string targetScene, string spawnMarker, float radius = 1.65f, bool preBoss = false)
        {
            checkpointId = id;
            displayName = label;
            sceneName = targetScene;
            spawnMarkerName = spawnMarker;
            interactRadius = Mathf.Max(0.8f, radius);
            isPreBossCheckpoint = preBoss;
            if (_trigger != null) _trigger.radius = interactRadius;
            RefreshVisualState();
        }

        private void Awake()
        {
            _trigger = GetComponent<CircleCollider2D>();
            if (_trigger == null) _trigger = gameObject.AddComponent<CircleCollider2D>();
            _trigger.isTrigger = true;
            _trigger.radius = interactRadius;

            EnsureVisuals();
            _animPhase = Random.Range(0f, Mathf.PI * 2f);
            CheckpointManager.RegisterCheckpoint(this);
        }

        private void OnEnable()
        {
            CheckpointManager.RegisterCheckpoint(this);
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStatsChanged += RefreshVisualState;
            }
            RefreshVisualState();
        }

        private void OnDisable()
        {
            CheckpointManager.UnregisterCheckpoint(this);
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStatsChanged -= RefreshVisualState;
            }
        }

        private void Start()
        {
            RefreshVisualState();
        }

        private void Update()
        {
            if (flameRenderer != null && _unlocked)
            {
                _animPhase += Time.deltaTime * 4.2f;
                float bob = Mathf.Sin(_animPhase) * 0.045f;
                float scale = 1.0f + Mathf.Sin(_animPhase * 1.7f) * 0.08f;
                flameRenderer.transform.localPosition = new Vector3(0f, 0.78f + bob, 0f);
                flameRenderer.transform.localScale = new Vector3(scale, 1.0f + Mathf.Sin(_animPhase * 2.1f) * 0.10f, 1f);
            }

            if (glowLight != null && _unlocked)
            {
                glowLight.intensity = 0.72f + Mathf.Sin(_animPhase * 0.8f) * 0.10f;
            }
        }

        public void RefreshVisualState()
        {
            _unlocked = PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsCheckpointUnlocked(checkpointId);

            if (shrineRenderer != null)
            {
                shrineRenderer.color = _unlocked
                    ? new Color(1.00f, 1.00f, 1.00f, 1f)
                    : new Color(0.68f, 0.70f, 0.76f, 1f);
            }

            if (flameRenderer != null)
            {
                flameRenderer.sprite = _unlocked ? _cachedFlameLitSprite : _cachedFlameUnlitSprite;
                flameRenderer.color = _unlocked
                    ? (isPreBossCheckpoint ? new Color(0.86f, 0.72f, 1.00f, 1f) : new Color(0.62f, 0.96f, 1.00f, 1f))
                    : new Color(0.45f, 0.48f, 0.54f, 0.65f);
                if (!_unlocked)
                {
                    flameRenderer.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                    flameRenderer.transform.localScale = Vector3.one * 0.72f;
                }
            }

            if (glowLight != null)
            {
                glowLight.color = isPreBossCheckpoint
                    ? new Color(0.76f, 0.54f, 1.00f, 1f)
                    : new Color(0.42f, 0.90f, 1.00f, 1f);
                glowLight.intensity = _unlocked ? 0.72f : 0.0f;
                glowLight.enabled = _unlocked;
            }
        }

        public bool CanInteract(ArenPlayerController player) => !EscMenuHud.IsMenuOpen;

        public string GetInteractPrompt() => _unlocked ? "[E] Nghỉ / Dịch chuyển" : "[E] Kích hoạt & Nghỉ";

        public void Interact(ArenPlayerController player)
        {
            if (EscMenuHud.IsMenuOpen) return;
            CheckpointManager.Instance.RestAtCheckpoint(this);
            RefreshVisualState();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() != null)
                _playerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<ArenPlayerController>() != null)
                _playerInRange = false;
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || EscMenuHud.IsMenuOpen) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.84f, 0.98f, 1.0f, 1f);
            }

            string text = $"{GetInteractPrompt()}\n{displayName}";
            float w = 246f;
            float h = 44f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 84f, w, h), text, _promptStyle);
        }

        private void EnsureVisuals()
        {
            EnsureSprites();

            if (shrineRenderer == null)
            {
                GameObject baseGo = new GameObject("Checkpoint_Pedestal");
                baseGo.transform.SetParent(transform, false);
                shrineRenderer = baseGo.AddComponent<SpriteRenderer>();
                shrineRenderer.sprite = _cachedPedestalSprite;
                shrineRenderer.sortingLayerName = "Y_Sorted";
                shrineRenderer.sortingOrder = 0;
                shrineRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
            }

            if (transform.Find("Checkpoint_Shadow") == null)
            {
                GameObject shGo = new GameObject("Checkpoint_Shadow");
                shGo.transform.SetParent(transform, false);
                shGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                SpriteRenderer shSr = shGo.AddComponent<SpriteRenderer>();
                shSr.sprite = _cachedShadowSprite;
                shSr.color = new Color(1f, 1f, 1f, 0.56f);
                shSr.sortingLayerName = "GroundDetail";
                shSr.sortingOrder = 3;
            }

            if (flameRenderer == null)
            {
                GameObject flameGo = new GameObject("Checkpoint_Flame");
                flameGo.transform.SetParent(transform, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                flameRenderer = flameGo.AddComponent<SpriteRenderer>();
                flameRenderer.sprite = _cachedFlameUnlitSprite;
                flameRenderer.sortingLayerName = "Y_Sorted";
                flameRenderer.sortingOrder = 1;
            }

            if (glowLight == null)
            {
                GameObject lightGo = new GameObject("Checkpoint_PointLight2D");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                glowLight = lightGo.AddComponent<Light2D>();
                glowLight.lightType = Light2D.LightType.Point;
                glowLight.pointLightOuterRadius = 3.2f;
                glowLight.pointLightInnerRadius = 0.6f;
                glowLight.falloffIntensity = 0.62f;
                glowLight.intensity = 0f;
                glowLight.enabled = false;
            }
        }

        private static void EnsureSprites()
        {
            if (_cachedPedestalSprite == null) _cachedPedestalSprite = BuildPedestalSprite();
            if (_cachedFlameUnlitSprite == null) _cachedFlameUnlitSprite = BuildFlameSprite(lit: false);
            if (_cachedFlameLitSprite == null) _cachedFlameLitSprite = BuildFlameSprite(lit: true);
            if (_cachedShadowSprite == null) _cachedShadowSprite = BuildShadowSprite();
        }

        private static Sprite BuildPedestalSprite()
        {
            const int w = 24, h = 30;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(28, 22, 34, 255);
            Color32 stoneDk = new Color32(72, 70, 84, 255);
            Color32 stoneMd = new Color32(114, 112, 128, 255);
            Color32 stoneHi = new Color32(162, 160, 174, 255);
            Color32 gold = new Color32(218, 178, 92, 255);
            Color32 rune = new Color32(82, 212, 232, 255);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Wide stone base (y 0..6)
            DrawBox(tex, 4, 0, 19, 6, outline, stoneDk, stoneMd, stoneHi);
            // Pillar shaft (y 6..21)
            DrawBox(tex, 7, 6, 16, 21, outline, stoneDk, stoneMd, stoneHi);
            // Brazier bowl rim (y 21..27)
            DrawBox(tex, 4, 21, 19, 27, outline, stoneDk, stoneMd, stoneHi);

            // Decorative gold band & carved cyan rune on shaft
            for (int x = 8; x <= 15; x++) { tex.SetPixel(x, 21, gold); tex.SetPixel(x, 6, gold); }
            tex.SetPixel(11, 10, rune); tex.SetPixel(12, 10, rune);
            tex.SetPixel(10, 12, rune); tex.SetPixel(13, 12, rune);
            tex.SetPixel(11, 14, rune); tex.SetPixel(12, 14, rune);
            tex.SetPixel(11, 16, rune); tex.SetPixel(12, 16, rune);
            tex.SetPixel(11, 13, new Color32(212, 248, 255, 255));
            tex.SetPixel(12, 13, new Color32(212, 248, 255, 255));

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.0f), 32f);
        }

        private static Sprite BuildFlameSprite(bool lit)
        {
            const int w = 16, h = 18;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            Color32 outer = lit ? new Color32(62, 198, 232, 245) : new Color32(82, 82, 92, 180);
            Color32 mid   = lit ? new Color32(142, 238, 255, 255) : new Color32(106, 106, 118, 180);
            Color32 core  = lit ? new Color32(252, 250, 224, 255) : new Color32(130, 130, 142, 160);

            for (int y = 1; y <= 15; y++)
            {
                float ny = (y - 1) / 14f;
                float halfW = Mathf.Sin(ny * Mathf.PI) * 5.2f * (1f - ny * 0.45f) + 0.6f;
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - 7.5f);
                    if (dx <= halfW)
                    {
                        if (dx <= halfW * 0.38f && ny >= 0.16f && ny <= 0.68f)
                            tex.SetPixel(x, y, core);
                        else if (dx <= halfW * 0.68f && ny >= 0.08f)
                            tex.SetPixel(x, y, mid);
                        else
                            tex.SetPixel(x, y, outer);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.25f), 32f);
        }

        private static Sprite BuildShadowSprite()
        {
            const int w = 22, h = 9;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 sh = new Color32(18, 16, 26, 210);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - 10.5f) / 10.2f;
                    float ny = (y - 4.0f) / 3.8f;
                    tex.SetPixel(x, y, (nx * nx + ny * ny <= 1f) ? sh : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private static void DrawBox(Texture2D tex, int x0, int y0, int x1, int y1, Color32 outline, Color32 dk, Color32 md, Color32 hi)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    bool edge = x == x0 || x == x1 || y == y0 || y == y1;
                    if (edge) tex.SetPixel(x, y, outline);
                    else if (y == y1 - 1 || x == x0 + 1) tex.SetPixel(x, y, hi);
                    else if (x >= x1 - 2 || y == y0 + 1) tex.SetPixel(x, y, dk);
                    else tex.SetPixel(x, y, md);
                }
            }
        }
    }
}
