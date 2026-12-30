using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThungLungVanMoc.Systems
{
    [Serializable]
    public sealed class ChestItemReward
    {
        public string itemId;
        public int quantity = 1;

        public ChestItemReward() { }

        public ChestItemReward(string id, int qty)
        {
            itemId = id;
            quantity = Mathf.Max(1, qty);
        }
    }

    /// <summary>
    /// Reusable Chapter 1..5 treasure chest (IPlayerInteractable):
    /// - Crisp pixel closed/open sprites (PPU=64, Point), subtle shimmering glint while unopened.
    /// - Supports optional key gating (requireKeyItemId).
    /// - On open: spawns Gold &amp; stackable rewards via WorldLootPickup, auto-grants Quest/Lore/Relic directly,
    ///   converts capped consumable surplus to Gold (Round(sellPrice * 1.25f)) with toast notification,
    ///   plays 9-axis TwoConstants sparkle burst + procedural chime, and saves immediately if slot exists.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TreasureChestInteractable : MonoBehaviour, IPlayerInteractable
    {
        private static AudioSource _sfxSource;
        private static AudioClip _openChimeClip;
        private static Material _sharedSparkMat;
        private static Sprite _glintSprite;

        [Header("Chest Identity & Persistence")]
        [SerializeField] private string chestId;
        [SerializeField] private string displayLabel = "Rương Báu";
        [SerializeField] private string requireKeyItemId = string.Empty;

        [Header("Rewards")]
        [SerializeField] private int goldReward = 50;
        [SerializeField] private List<ChestItemReward> itemRewards = new List<ChestItemReward>();

        [Header("Visuals")]
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float interactRadius = 1.45f;

        private SpriteRenderer _glintSr;
        private bool _opened;
        private float _glintTimer;

        public string ChestId => chestId;
        public bool IsOpened => _opened;
        public Vector3 WorldPosition => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sfxSource = null;
            _openChimeClip = null;
            _sharedSparkMat = null;
            _glintSprite = null;
        }

        public void Configure(
            string id,
            string label,
            int gold,
            List<ChestItemReward> rewards,
            Sprite closedSp,
            Sprite openSp,
            string requiredKey = "")
        {
            chestId = id;
            displayLabel = label;
            goldReward = Mathf.Max(0, gold);
            itemRewards = rewards != null ? new List<ChestItemReward>(rewards) : new List<ChestItemReward>();
            closedSprite = closedSp;
            openSprite = openSp;
            requireKeyItemId = requiredKey ?? string.Empty;

            if (spriteRenderer == null)
            {
                if (!TryGetComponent<SpriteRenderer>(out spriteRenderer))
                    spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            if (closedSprite != null) spriteRenderer.sprite = closedSprite;
            spriteRenderer.sortingLayerName = "Y_Sorted";
            spriteRenderer.sortingOrder = 0;

            BoxCollider2D bc = GetComponent<BoxCollider2D>();
            if (bc == null) bc = gameObject.AddComponent<BoxCollider2D>();
            bc.isTrigger = false;
            bc.size = new Vector2(0.56f, 0.34f);
            bc.offset = new Vector2(0f, 0.16f);

            // Interaction trigger zone so ArenPlayerController.OverlapCircle finds it reliably
            Transform trigTf = transform.Find("ChestInteractTrigger");
            GameObject trigGo = trigTf != null ? trigTf.gameObject : new GameObject("ChestInteractTrigger");
            trigGo.transform.SetParent(transform, false);
            trigGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            CircleCollider2D trigCol = trigGo.GetComponent<CircleCollider2D>();
            if (trigCol == null) trigCol = trigGo.AddComponent<CircleCollider2D>();
            trigCol.isTrigger = true;
            trigCol.radius = interactRadius;
        }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            BuildGlintChildIfNeeded();
        }

        private void Start()
        {
            RefreshOpenedState();
        }

        private void RefreshOpenedState()
        {
            _opened = PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsChestOpened(chestId);
            ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            if (spriteRenderer != null)
            {
                Sprite target = _opened ? openSprite : closedSprite;
                if (target != null) spriteRenderer.sprite = target;
            }
            if (_glintSr != null) _glintSr.gameObject.SetActive(!_opened);
        }

        private void BuildGlintChildIfNeeded()
        {
            if (_glintSr != null) return;
            if (_glintSprite == null)
            {
                Texture2D t = new Texture2D(7, 7, TextureFormat.RGBA32, false);
                t.filterMode = FilterMode.Point;
                Color c = Color.clear;
                Color g = new Color(1f, 0.94f, 0.62f, 0.95f);
                Color w = new Color(1f, 1f, 0.92f, 1f);
                Color[] px = new Color[49];
                for (int i = 0; i < 49; i++) px[i] = c;
                px[3 * 7 + 3] = w;
                px[2 * 7 + 3] = g; px[4 * 7 + 3] = g;
                px[3 * 7 + 2] = g; px[3 * 7 + 4] = g;
                px[1 * 7 + 3] = new Color(g.r, g.g, g.b, 0.5f);
                px[5 * 7 + 3] = new Color(g.r, g.g, g.b, 0.5f);
                px[3 * 7 + 1] = new Color(g.r, g.g, g.b, 0.5f);
                px[3 * 7 + 5] = new Color(g.r, g.g, g.b, 0.5f);
                t.SetPixels(px);
                t.Apply();
                _glintSprite = Sprite.Create(t, new Rect(0, 0, 7, 7), new Vector2(0.5f, 0.5f), 28f);
            }

            GameObject go = new GameObject("UnopenedGlint");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.08f, 0.34f, 0f);
            _glintSr = go.AddComponent<SpriteRenderer>();
            _glintSr.sprite = _glintSprite;
            _glintSr.sortingLayerName = "Props_High";
            _glintSr.sortingOrder = 4;
            _glintSr.color = new Color(1f, 0.96f, 0.70f, 0f);
        }

        private void Update()
        {
            if (_opened || !Application.isPlaying) return;

            if (_glintSr != null)
            {
                _glintTimer += Time.deltaTime;
                // Calm rhythmic diamond sparkle every ~2.6s (zero distracting strobe!)
                float phase = _glintTimer % 2.6f;
                float a = 0f;
                if (phase < 0.55f)
                {
                    a = Mathf.Sin((phase / 0.55f) * Mathf.PI);
                    float s = 0.65f + 0.55f * a;
                    _glintSr.transform.localScale = new Vector3(s, s, 1f);
                    float ox = Mathf.Sin(Mathf.Floor(_glintTimer / 2.6f) * 2.1f) * 0.16f;
                    _glintSr.transform.localPosition = new Vector3(ox, 0.34f, 0f);
                }
                _glintSr.color = new Color(1f, 0.96f, 0.72f, a * 0.90f);
            }

            // Optional direct Left-Click when Aren stands close and no modal is open
            if (!EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                Camera.main != null && ArenPlayerController.Instance != null && !ArenPlayerController.Instance.IsDead)
            {
                Vector3 wp = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                float clickDist = Vector2.Distance(wp, transform.position + new Vector3(0f, 0.25f, 0f));
                float playerDist = Vector2.Distance(ArenPlayerController.Instance.transform.position, transform.position);
                if (clickDist <= 0.58f && playerDist <= interactRadius + 0.35f)
                {
                    Interact(ArenPlayerController.Instance);
                }
            }
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (_opened || player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen) return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            if (!string.IsNullOrEmpty(requireKeyItemId) && PlayerProgressState.HasInstance &&
                PlayerProgressState.Instance.GetItemCount(requireKeyItemId) <= 0)
            {
                ItemDefinitionSO keyDef = ItemDatabaseSO.GetItemStatic(requireKeyItemId);
                string keyName = keyDef != null ? keyDef.displayName : requireKeyItemId;
                return $"Cần {keyName} để mở";
            }
            return $"[E] Mở {displayLabel}";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (!string.IsNullOrEmpty(requireKeyItemId) && stats.GetItemCount(requireKeyItemId) <= 0)
            {
                ItemDefinitionSO keyDef = ItemDatabaseSO.GetItemStatic(requireKeyItemId);
                string keyName = keyDef != null ? keyDef.displayName : requireKeyItemId;
                EscMenuHud.ShowToast($"Cần {keyName} để mở {displayLabel}!", 2.4f);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return;
            }

            if (stats.IsChestOpened(chestId))
            {
                _opened = true;
                ApplyVisualState();
                return;
            }

            _opened = true;
            stats.MarkChestOpened(chestId);
            ApplyVisualState();
            PlayOpenChime();
            SpawnOpenSparkleBurst(transform.position + new Vector3(0f, 0.32f, 0f));

            Vector3 origin = transform.position + new Vector3(0f, 0.30f, 0f);
            int totalOverflowGold = 0;
            List<string> autoGrantedNames = new List<string>();

            // 1. Gold shower via WorldLootPickup (autoCollectOnExit protects chest reward!)
            if (goldReward > 0)
            {
                int coins = Mathf.Clamp(Mathf.CeilToInt(goldReward / 25f), 2, 6);
                WorldLootPickup.SpawnGoldShower(origin, goldReward, coins, applyGoldBonus: false, autoCollectOnExit: true);
            }

            // 2. Process item rewards
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            for (int i = 0; i < itemRewards.Count; i++)
            {
                ChestItemReward r = itemRewards[i];
                if (r == null || string.IsNullOrEmpty(r.itemId) || r.quantity <= 0) continue;
                ItemDefinitionSO def = db != null ? db.GetItem(r.itemId) : null;
                if (def == null)
                {
                    WorldLootPickup.SpawnItem(origin, r.itemId, r.quantity, autoCollectOnExit: true);
                    continue;
                }

                // Quest / Lore / Relic: guaranteed auto-grant directly into bag (never lost!)
                if (def.category == ItemCategory.Quest || def.rarity == ItemRarity.Relic || !def.stackable)
                {
                    int added = stats.AddItem(r.itemId, r.quantity);
                    if (def.category == ItemCategory.Quest && !string.IsNullOrEmpty(def.loreBodyText))
                    {
                        stats.MarkLoreDiscovered(r.itemId);
                    }
                    if (added > 0) autoGrantedNames.Add(def.displayName);
                    continue;
                }

                // Consumables obey Túi Dược Phẩm carry limit; surplus converts cleanly to Gold!
                if (def.category == ItemCategory.Consumable)
                {
                    int cap = stats.GetMaxCarryLimit(def);
                    int cur = stats.GetItemCount(r.itemId);
                    int room = Mathf.Max(0, cap - cur);
                    int dropQty = Mathf.Min(r.quantity, room);
                    int overflow = r.quantity - dropQty;
                    if (dropQty > 0)
                    {
                        WorldLootPickup.SpawnItem(origin, r.itemId, dropQty, autoCollectOnExit: true);
                    }
                    if (overflow > 0)
                    {
                        int unitGold = Mathf.Max(10, Mathf.RoundToInt(def.sellPrice * 1.25f));
                        totalOverflowGold += unitGold * overflow;
                    }
                }
                else
                {
                    WorldLootPickup.SpawnItem(origin, r.itemId, r.quantity, autoCollectOnExit: true);
                }
            }

            if (totalOverflowGold > 0)
            {
                stats.AddGold(totalOverflowGold);
                EscMenuHud.ShowToast($"Túi đã đầy — quy đổi +{totalOverflowGold}g", 3.2f);
            }
            else if (autoGrantedNames.Count > 0)
            {
                EscMenuHud.ShowToast($"Nhận cổ vật: {string.Join(", ", autoGrantedNames)} (Mở Túi Đồ → [Đọc])", 3.6f);
            }
            else
            {
                EscMenuHud.ShowToast($"Đã mở {displayLabel}!", 2.2f);
            }

            // Auto-save cleanly if an active slot exists
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
            {
                string sn = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                SaveSystem.SaveToSlot(SaveSystem.ActiveSlotIndex, stats, sn, CheckpointManager.GetMapDisplayName(sn));
            }
        }

        private void SpawnOpenSparkleBurst(Vector3 pos)
        {
            GameObject fxGo = new GameObject("ChestOpenSparkleFX");
            fxGo.transform.position = pos;
            ParticleSystem ps = fxGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.92f, 0.45f, 1f),
                new Color(0.98f, 0.76f, 0.25f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14, 18) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;

            // Unity 6 rule: ALL 9 velocity axes on TwoConstants!
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            vel.y = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer psr = fxGo.GetComponent<ParticleSystemRenderer>();
            psr.sortingLayerName = "Props_High";
            psr.sortingOrder = 5;
            if (_sharedSparkMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    _sharedSparkMat = new Material(sh);
                    _sharedSparkMat.name = "Mat_ChestSparkle_Runtime";
                }
            }
            if (_sharedSparkMat != null) psr.sharedMaterial = _sharedSparkMat;

            ps.Play();
            Destroy(fxGo, 1.2f);
        }

        private static void PlayOpenChime()
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.ChestOpen, 0.90f, 0.98f, 1.02f);
                return;
            }
            if (_sfxSource == null)
            {
                GameObject go = new GameObject("[ChestAudio]");
                DontDestroyOnLoad(go);
                _sfxSource = go.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }
            if (_openChimeClip == null)
            {
                int sr = 22050;
                int n = Mathf.RoundToInt(sr * 0.42f);
                float[] data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / sr;
                    // Rising warm metallic-wood treasure triad (C5 -> E5 -> G5)
                    float s1 = t >= 0.00f ? Mathf.Sin(2f * Mathf.PI * 523.25f * t) * Mathf.Exp(-t * 8f) : 0f;
                    float s2 = t >= 0.08f ? Mathf.Sin(2f * Mathf.PI * 659.25f * (t - 0.08f)) * Mathf.Exp(-(t - 0.08f) * 7f) : 0f;
                    float s3 = t >= 0.16f ? Mathf.Sin(2f * Mathf.PI * 783.99f * (t - 0.16f)) * Mathf.Exp(-(t - 0.16f) * 5.5f) : 0f;
                    data[i] = Mathf.Clamp((s1 + s2 + s3) * 0.25f, -1f, 1f);
                }
                _openChimeClip = AudioClip.Create("chest_open_chime", n, 1, sr, false);
                _openChimeClip.SetData(data, 0);
            }
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_openChimeClip, 0.72f);
        }
    }
}
