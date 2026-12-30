using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ThungLungVanMoc.Systems
{
    public enum VillageNpcId
    {
        Auto = 0,
        ElderElen = 1,
        Blacksmith = 2,
        Innkeeper = 3,
        Merchant = 4,
        Alchemist = 5,
        GuardCaptain = 6,
        GuardEast = 7,
        RangerScout = 8,
        Farmer = 9,
        Villager = 10
    }

    /// <summary>
    /// Interactive Village NPC for Làng Mộc Khê (Map1A_MocKhe):
    /// - Subtle breathing idle motion + turns smoothly toward Aren when nearby
    /// - Crisp pixel-art overhead Quest Marker ('!' gold = available, '?' gold = turn-in, '?' silver = in progress)
    /// - Stage-reactive Vietnamese story dialogue tied to Chapter 1 (Ngôi Làng Bị Lãng Quên)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillageNpcInteractable : MonoBehaviour, IPlayerInteractable
    {
        private enum MarkerState
        {
            None,
            AvailableMain,
            AvailableSide,
            InProgress,
            ReadyTurnIn,
            TrackedObjectiveTarget,
            ServiceForge,
            ServiceAlchemy
        }

        [SerializeField] private VillageNpcId npcId = VillageNpcId.Auto;
        [SerializeField] private float talkRadius = 1.65f;

        private static Sprite _iconExclaim;
        private static Sprite _iconQuestion;
        private static Sprite _iconTrackedDiamond;
        private static Sprite _iconMarkerHalo;
        private static Sprite _iconAnvil;
        private static Sprite _iconFlask;

        private VillageNpcId _resolvedId;
        private SpriteRenderer _visualSr;
        private Transform _visualTransform;
        private Vector3 _visualBaseScale = Vector3.one;
        private SpriteRenderer _markerSr;
        private SpriteRenderer _markerHaloSr;
        private Transform _markerTransform;
        private Vector3 _markerBaseScale = new Vector3(0.62f, 0.62f, 1f);
        private MarkerState _lastMarkerState = MarkerState.None;
        private bool _playerInRange;
        private float _breathPhase;
        private GUIStyle _promptStyle;

        public VillageNpcId ResolvedId => _resolvedId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _iconExclaim = null;
            _iconQuestion = null;
            _iconTrackedDiamond = null;
            _iconMarkerHalo = null;
            _iconAnvil = null;
            _iconFlask = null;
        }

        private bool IsShopOrCraftNpc() =>
            _resolvedId == VillageNpcId.Blacksmith ||
            _resolvedId == VillageNpcId.Alchemist ||
            _resolvedId == VillageNpcId.Merchant ||
            _resolvedId == VillageNpcId.Innkeeper;

        private void Awake()
        {
            ResolveNpcId();
            CacheVisualRenderer();
            _breathPhase = (transform.position.x * 0.73f + transform.position.y * 0.41f);
            EnsureMarkerRenderer();
            if (IsShopOrCraftNpc())
            {
                Collider2D col = GetComponentInChildren<Collider2D>();
                if (col != null) Map1AEconomyHud.RegisterWorldShopCollider(col);
            }
        }

        private void OnEnable()
        {
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged += RefreshMarkerImmediate;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired += RefreshMarkerImmediate;
                PlayerProgressState.Instance.OnStatsChanged += RefreshMarkerImmediate;
            }
        }

        private void Start()
        {
            if (QuestSystem.HasInstance)
            {
                QuestSystem.Instance.OnQuestsChanged -= RefreshMarkerImmediate;
                QuestSystem.Instance.OnQuestsChanged += RefreshMarkerImmediate;
            }
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= RefreshMarkerImmediate;
                PlayerProgressState.Instance.OnSwordAcquired += RefreshMarkerImmediate;
                PlayerProgressState.Instance.OnStatsChanged -= RefreshMarkerImmediate;
                PlayerProgressState.Instance.OnStatsChanged += RefreshMarkerImmediate;
            }
            RefreshMarkerImmediate();
        }

        private void OnDisable()
        {
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged -= RefreshMarkerImmediate;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= RefreshMarkerImmediate;
                PlayerProgressState.Instance.OnStatsChanged -= RefreshMarkerImmediate;
            }
        }

        private void OnDestroy()
        {
            if (IsShopOrCraftNpc())
            {
                Collider2D col = GetComponentInChildren<Collider2D>();
                if (col != null) Map1AEconomyHud.UnregisterWorldShopCollider(col);
            }
        }

        public void Configure(VillageNpcId id)
        {
            npcId = id;
            ResolveNpcId();
            RefreshMarkerImmediate();
        }

        private void ResolveNpcId()
        {
            if (npcId != VillageNpcId.Auto)
            {
                _resolvedId = npcId;
                return;
            }

            string n = gameObject.name.ToLowerInvariant();
            if (n.Contains("elen") || n.Contains("elder")) _resolvedId = VillageNpcId.ElderElen;
            else if (n.Contains("blacksmith")) _resolvedId = VillageNpcId.Blacksmith;
            else if (n.Contains("innkeeper")) _resolvedId = VillageNpcId.Innkeeper;
            else if (n.Contains("merchant")) _resolvedId = VillageNpcId.Merchant;
            else if (n.Contains("alchemist")) _resolvedId = VillageNpcId.Alchemist;
            else if (n.Contains("guardcaptain") || n.Contains("guard_captain")) _resolvedId = VillageNpcId.GuardCaptain;
            else if (n.Contains("guardeast") || n.Contains("guard_east")) _resolvedId = VillageNpcId.GuardEast;
            else if (n.Contains("ranger") || n.Contains("scout")) _resolvedId = VillageNpcId.RangerScout;
            else if (n.Contains("farmer")) _resolvedId = VillageNpcId.Farmer;
            else _resolvedId = VillageNpcId.Villager;
        }

        private void CacheVisualRenderer()
        {
            Transform vis = transform.Find("_Visual");
            if (vis != null) _visualSr = vis.GetComponent<SpriteRenderer>();
            if (_visualSr == null) _visualSr = GetComponent<SpriteRenderer>();
            if (_visualSr != null)
            {
                _visualTransform = _visualSr.transform;
                _visualBaseScale = _visualTransform.localScale;
            }
        }

        private void EnsureMarkerRenderer()
        {
            Transform existing = transform.Find("_QuestMarkerOverhead");
            GameObject go = existing != null ? existing.gameObject : new GameObject("_QuestMarkerOverhead");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.24f, 0f);
            _markerTransform = go.transform;

            if (!go.TryGetComponent<SpriteRenderer>(out _markerSr))
                _markerSr = go.AddComponent<SpriteRenderer>();
            _markerSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _markerSr.sortingLayerName = "AtmosphereFX";
            _markerSr.sortingOrder = 45;

            Transform haloExisting = go.transform.Find("_Halo");
            GameObject haloGo = haloExisting != null ? haloExisting.gameObject : new GameObject("_Halo");
            haloGo.transform.SetParent(go.transform, false);
            haloGo.transform.localPosition = Vector3.zero;
            haloGo.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            if (!haloGo.TryGetComponent<SpriteRenderer>(out _markerHaloSr))
                _markerHaloSr = haloGo.AddComponent<SpriteRenderer>();
            _markerHaloSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _markerHaloSr.sprite = GetSharedMarkerHaloSprite();
            _markerHaloSr.sortingLayerName = "AtmosphereFX";
            _markerHaloSr.sortingOrder = 44;

            go.SetActive(false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Gentle alive breathing animation on visual child
            if (_visualTransform != null)
            {
                float breath = Mathf.Sin(Time.time * 2.4f + _breathPhase) * 0.018f;
                _visualTransform.localScale = new Vector3(
                    _visualBaseScale.x * (1f - breath * 0.45f),
                    _visualBaseScale.y * (1f + breath),
                    _visualBaseScale.z);
            }

            // Face Aren when nearby + track live interaction proximity
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector2 delta = player.transform.position - transform.position;
                float dist = delta.magnitude;
                _playerInRange = dist <= talkRadius;

                if (_visualSr != null && dist <= 3.4f && Mathf.Abs(delta.x) > 0.14f)
                {
                    _visualSr.flipX = delta.x < 0f;
                }

                // Direct Left-Click support for functional NPCs (Forge, Lyra, Chủ Chợ Mộc Khê)
                if (IsShopOrCraftNpc() && dist <= (talkRadius + 0.55f) && CanInteract(player))
                {
                    Mouse mouse = Mouse.current;
                    Camera cam = Camera.main;
                    if (mouse != null && cam != null && mouse.leftButton.wasPressedThisFrame &&
                        (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                    {
                        Vector3 wp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                        Vector2 clickPt = new Vector2(wp.x, wp.y);
                        Vector2 bodyCenter = (Vector2)transform.position + new Vector2(0f, 0.45f);
                        if (Vector2.Distance(clickPt, bodyCenter) <= 0.72f)
                        {
                            Interact(player);
                        }
                    }
                }
            }
            else
            {
                _playerInRange = false;
            }

            // Gentle overhead bobbing + scale pulse for active quest / tracked objective marker
            MarkerState cur = EvaluateMarkerState();
            if (cur != _lastMarkerState)
            {
                ApplyMarkerVisual(cur);
            }
            bool hideMarker = EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                              IntroCutsceneController.IsPlaying || SwordPullCutsceneController.IsPlaying ||
                              Map1AEconomyHud.IsOpen || ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene;
            if (_markerTransform != null && _markerTransform.gameObject.activeSelf != (!hideMarker && _lastMarkerState != MarkerState.None))
            {
                _markerTransform.gameObject.SetActive(!hideMarker && _lastMarkerState != MarkerState.None);
            }
            if (_markerTransform != null && _markerTransform.gameObject.activeSelf)
            {
                float wave = Mathf.Sin(Time.time * 4.0f + _breathPhase);
                float bob = wave * 0.065f;
                float pulse = Mathf.Lerp(1.0f, 1.12f, (wave + 1f) * 0.5f);
                _markerTransform.localPosition = new Vector3(0f, 1.24f + bob, 0f);
                _markerTransform.localScale = _markerBaseScale * pulse;
            }
        }

        private void RefreshMarkerImmediate()
        {
            if (!Application.isPlaying) return;
            ApplyMarkerVisual(EvaluateMarkerState());
        }

        /// <summary>
        /// Used by BuildingDoorPortal to mirror active indoor quest &amp; tracked objective markers outside the door.
        /// Priority: 3 = Gold '?' (ReadyTurnIn), 1 = Gold '!' (AvailableMain), 2 = Jade '!' (AvailableSide), 4 = Amber-Cyan '◆' (TrackedObjectiveTarget), 0 = None.
        /// </summary>
        public int GetDoorForwardMarkerCode()
        {
            MarkerState state = EvaluateMarkerState();
            switch (state)
            {
                case MarkerState.ReadyTurnIn: return 3;
                case MarkerState.AvailableMain: return 1;
                case MarkerState.AvailableSide: return 2;
                case MarkerState.TrackedObjectiveTarget: return 4;
                default: return 0;
            }
        }

        public static Sprite GetSharedExclaimSprite() => GetExclaimSprite();
        public static Sprite GetSharedQuestionSprite() => GetQuestionSprite();
        public static Sprite GetSharedTrackedDiamondSprite() => GetTrackedDiamondSprite();
        public static Sprite GetSharedMarkerHaloSprite() => GetMarkerHaloSprite();

        private bool IsTrackedQuestObjectivePointingHere(QuestSystem qs)
        {
            if (qs == null) return false;
            QuestEntryData tracked = qs.GetPrimaryTrackedQuest();
            if (tracked == null || tracked.isCompleted || tracked.objectives == null) return false;

            string activeDesc = null;
            for (int i = 0; i < tracked.objectives.Count; i++)
            {
                QuestObjectiveData obj = tracked.objectives[i];
                if (obj != null && !obj.completed && !string.IsNullOrEmpty(obj.description))
                {
                    activeDesc = obj.description.ToLowerInvariant();
                    break;
                }
            }
            if (string.IsNullOrEmpty(activeDesc)) return false;

            switch (_resolvedId)
            {
                case VillageNpcId.ElderElen:
                    return activeDesc.Contains("elen") || activeDesc.Contains("trưởng làng") || activeDesc.Contains("thư viện") || activeDesc.Contains("sảnh");
                case VillageNpcId.Blacksmith:
                    return activeDesc.Contains("bram") || activeDesc.Contains("lò rèn") || activeDesc.Contains("thợ rèn");
                case VillageNpcId.Alchemist:
                    return activeDesc.Contains("lyra") || activeDesc.Contains("dược sư") || activeDesc.Contains("dược phòng") || activeDesc.Contains("tiệm thuốc");
                case VillageNpcId.Innkeeper:
                    return activeDesc.Contains("maren") || activeDesc.Contains("quán trọ");
                case VillageNpcId.RangerScout:
                    return activeDesc.Contains("sylvi") || activeDesc.Contains("trinh sát");
                case VillageNpcId.GuardCaptain:
                    return activeDesc.Contains("garrick") || activeDesc.Contains("đội trưởng") || activeDesc.Contains("vệ binh");
                default:
                    return false;
            }
        }

        private MarkerState EvaluateMarkerState()
        {
            if (!QuestSystem.HasInstance) return MarkerState.None;
            QuestSystem qs = QuestSystem.Instance;
            bool hasSword = PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            MarkerState baseState = MarkerState.None;

            switch (_resolvedId)
            {
                case VillageNpcId.ElderElen:
                    if (!qs.HasQuest(QuestSystem.QuestCh1Awakening))
                        baseState = MarkerState.AvailableMain;
                    else if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
                        baseState = qs.IsReadyToTurnIn(QuestSystem.QuestCh1Awakening) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    else if (!qs.HasQuest(QuestSystem.QuestCh1TempleBoss))
                        baseState = MarkerState.AvailableMain;
                    else if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
                        baseState = qs.IsReadyToTurnIn(QuestSystem.QuestCh1TempleBoss) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    break;

                case VillageNpcId.GuardCaptain:
                    if (hasSword)
                    {
                        if (!qs.HasQuest(QuestSystem.QuestSideWolfHunt))
                            baseState = MarkerState.AvailableSide;
                        else if (qs.IsQuestActive(QuestSystem.QuestSideWolfHunt))
                            baseState = qs.IsReadyToTurnIn(QuestSystem.QuestSideWolfHunt) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    }
                    break;

                case VillageNpcId.RangerScout:
                    if (hasSword)
                    {
                        if (!qs.HasQuest(QuestSystem.QuestSideAltarAnomaly))
                            baseState = MarkerState.AvailableSide;
                        else if (qs.IsQuestActive(QuestSystem.QuestSideAltarAnomaly))
                            baseState = qs.IsReadyToTurnIn(QuestSystem.QuestSideAltarAnomaly) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    }
                    break;

                case VillageNpcId.Blacksmith:
                    baseState = MarkerState.ServiceForge;
                    break;

                case VillageNpcId.Alchemist:
                    if (hasSword)
                    {
                        if (!qs.HasQuest(QuestSystem.QuestSideBlightSamples))
                            baseState = MarkerState.AvailableSide;
                        else if (qs.IsQuestActive(QuestSystem.QuestSideBlightSamples))
                            baseState = qs.IsReadyToTurnIn(QuestSystem.QuestSideBlightSamples) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                        else
                            baseState = MarkerState.ServiceAlchemy;
                    }
                    else
                    {
                        baseState = MarkerState.ServiceAlchemy;
                    }
                    break;
            }

            // Priority 1..3: ReadyTurnIn (?), AvailableMain (!), AvailableSide (!)
            if (baseState == MarkerState.ReadyTurnIn ||
                baseState == MarkerState.AvailableMain ||
                baseState == MarkerState.AvailableSide)
            {
                return baseState;
            }

            // Priority 4: Active Tracked Quest Objective points directly to this NPC/building!
            if (IsTrackedQuestObjectivePointingHere(qs))
                return MarkerState.TrackedObjectiveTarget;

            return baseState;
        }

        private void ApplyMarkerVisual(MarkerState state)
        {
            _lastMarkerState = state;
            if (_markerSr == null || _markerTransform == null) return;

            if (state == MarkerState.None)
            {
                _markerTransform.gameObject.SetActive(false);
                return;
            }

            _markerTransform.gameObject.SetActive(true);
            bool showHalo = false;
            Color haloCol = Color.clear;

            switch (state)
            {
                case MarkerState.AvailableMain:
                    _markerSr.sprite = GetExclaimSprite();
                    _markerSr.color = new Color(0.969f, 0.851f, 0.494f, 1f); // Gold #F7D97E
                    _markerBaseScale = new Vector3(0.68f, 0.68f, 1f);
                    showHalo = true;
                    haloCol = new Color(1.0f, 0.84f, 0.34f, 0.46f);
                    break;
                case MarkerState.AvailableSide:
                    _markerSr.sprite = GetExclaimSprite();
                    _markerSr.color = new Color(0.549f, 0.788f, 0.753f, 1f); // Jade #8CC9C0
                    _markerBaseScale = new Vector3(0.62f, 0.62f, 1f);
                    showHalo = true;
                    haloCol = new Color(0.46f, 0.90f, 0.84f, 0.42f);
                    break;
                case MarkerState.ReadyTurnIn:
                    _markerSr.sprite = GetQuestionSprite();
                    _markerSr.color = new Color(0.969f, 0.851f, 0.494f, 1f); // Gold #F7D97E
                    _markerBaseScale = new Vector3(0.72f, 0.72f, 1f);
                    showHalo = true;
                    haloCol = new Color(1.0f, 0.86f, 0.36f, 0.52f);
                    break;
                case MarkerState.TrackedObjectiveTarget:
                    _markerSr.sprite = GetTrackedDiamondSprite();
                    _markerSr.color = new Color(0.48f, 0.97f, 0.88f, 1f); // Bright Amber-Cyan ◆
                    _markerBaseScale = new Vector3(0.68f, 0.68f, 1f);
                    showHalo = true;
                    haloCol = new Color(0.98f, 0.82f, 0.36f, 0.48f);
                    break;
                case MarkerState.InProgress:
                    _markerSr.sprite = GetQuestionSprite();
                    _markerSr.color = new Color(0.78f, 0.80f, 0.86f, 0.86f);
                    _markerBaseScale = new Vector3(0.46f, 0.46f, 1f);
                    showHalo = false;
                    break;
                case MarkerState.ServiceForge:
                    _markerSr.sprite = GetAnvilSprite();
                    _markerSr.color = Color.white;
                    _markerBaseScale = new Vector3(0.56f, 0.56f, 1f);
                    showHalo = false;
                    break;
                case MarkerState.ServiceAlchemy:
                    _markerSr.sprite = GetFlaskSprite();
                    _markerSr.color = Color.white;
                    _markerBaseScale = new Vector3(0.54f, 0.54f, 1f);
                    showHalo = false;
                    break;
            }

            _markerTransform.localScale = _markerBaseScale;
            if (_markerHaloSr != null)
            {
                _markerHaloSr.gameObject.SetActive(showHalo);
                _markerHaloSr.color = haloCol;
            }
        }

        private static Sprite GetAnvilSprite()
        {
            if (_iconAnvil != null) return _iconAnvil;
            const int n = 12;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color ink = new Color(0.14f, 0.10f, 0.08f, 1f);
            Color bronze = new Color(0.95f, 0.72f, 0.30f, 1f);
            Color steel = new Color(0.76f, 0.82f, 0.88f, 1f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) tex.SetPixel(x, y, clear);
            // Simple crisp pixel anvil silhouette with dark ink border
            string[] art =
            {
                "............",
                ".KKKKKKKKKK.",
                "KBBBBBBBBBBK",
                ".KKSSSSSSKK.",
                "...KSSSSK...",
                "...KSSSSK...",
                "..KBBBBBBK..",
                ".KBBBBBBBBK.",
                ".KKKKKKKKKK.",
                "............",
                "............",
                "............"
            };
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    char ch = art[n - 1 - r][c];
                    if (ch == 'K') tex.SetPixel(c, r, ink);
                    else if (ch == 'B') tex.SetPixel(c, r, bronze);
                    else if (ch == 'S') tex.SetPixel(c, r, steel);
                }
            }
            tex.Apply(false, true);
            _iconAnvil = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
            return _iconAnvil;
        }

        private static Sprite GetFlaskSprite()
        {
            if (_iconFlask != null) return _iconFlask;
            const int n = 12;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color ink = new Color(0.12f, 0.16f, 0.14f, 1f);
            Color cork = new Color(0.76f, 0.54f, 0.30f, 1f);
            Color glass = new Color(0.86f, 0.96f, 0.92f, 1f);
            Color potion = new Color(0.46f, 0.88f, 0.62f, 1f);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) tex.SetPixel(x, y, clear);
            string[] art =
            {
                "....KKKK....",
                "....KCCK....",
                "....KGGK....",
                "...KGGGGK...",
                "..KGGPPGGK..",
                ".KGPPPPPPGK.",
                ".KPPPPPPPPK.",
                ".KPPPPPPPPK.",
                "..KPPPPPPK..",
                "...KKKKKK...",
                "............",
                "............"
            };
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    char ch = art[n - 1 - r][c];
                    if (ch == 'K') tex.SetPixel(c, r, ink);
                    else if (ch == 'C') tex.SetPixel(c, r, cork);
                    else if (ch == 'G') tex.SetPixel(c, r, glass);
                    else if (ch == 'P') tex.SetPixel(c, r, potion);
                }
            }
            tex.Apply(false, true);
            _iconFlask = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
            return _iconFlask;
        }

        public bool CanInteract(ArenPlayerController player) =>
            !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !DialogueBoxHud.RecentlyClosed &&
            !SaveSlotMenuHud.IsMenuOpen && !SaveSlotMenuHud.RecentlyClosed &&
            !Map1AEconomyHud.IsOpen && !Map1AEconomyHud.RecentlyClosed &&
            !IntroCutsceneController.IsPlaying && !IntroCutsceneController.RecentlyFinished;

        public string GetInteractPrompt() => IsShopOrCraftNpc()
            ? $"[E] {GetDisplayName()}"
            : $"[E] Nói chuyện: {GetDisplayName()}";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            Chapter1QuestDriver.Instance.SyncRetroactiveProgress();

            if (_resolvedId == VillageNpcId.Blacksmith)
            {
                Map1AEconomyHud.OpenActionMenu("THỢ RÈN BRAM", new List<(string, Action)>
                {
                    ("Rèn & Nâng cấp", () => Map1AEconomyHud.OpenPanel(MarketPanelKind.Forge, returnToActionMenu: true)),
                    ("Nói chuyện", () => { Map1AEconomyHud.CloseAll(); DialogueBoxHud.Show(BuildDialogueSession()); }),
                    ("Rời đi", null)
                });
                return;
            }

            if (_resolvedId == VillageNpcId.Alchemist)
            {
                Map1AEconomyHud.OpenActionMenu("DƯỢC SƯ LYRA", new List<(string, Action)>
                {
                    ("Chế tạo thuốc", () => Map1AEconomyHud.OpenPanel(MarketPanelKind.Alchemy, returnToActionMenu: true)),
                    ("Nhiệm vụ / Nói chuyện", () => { Map1AEconomyHud.CloseAll(); DialogueBoxHud.Show(BuildDialogueSession()); }),
                    ("Rời đi", null)
                });
                return;
            }

            if (_resolvedId == VillageNpcId.Innkeeper)
            {
                Map1AEconomyHud.OpenActionMenu("CHỦ QUÁN TRỌ MAREN", new List<(string, Action)>
                {
                    ("Nghỉ ngơi (15 Vàng)", () => Map1AEconomyHud.TryInnRest(15)),
                    ("Nói chuyện", () => { Map1AEconomyHud.CloseAll(); DialogueBoxHud.Show(BuildDialogueSession()); }),
                    ("Rời đi", null)
                });
                return;
            }

            if (_resolvedId == VillageNpcId.Merchant)
            {
                Map1AEconomyHud.OpenActionMenu("CHỦ CHỢ MỘC KHÊ", new List<(string, Action)>
                {
                    ("Ẩm Thực", () => Map1AEconomyHud.OpenPanel(MarketPanelKind.BuyFood, returnToActionMenu: true)),
                    ("Dược Phẩm", () => Map1AEconomyHud.OpenPanel(MarketPanelKind.BuyPotions, returnToActionMenu: true)),
                    ("Cổ Vật & Tinh Thể", () => Map1AEconomyHud.OpenPanel(MarketPanelKind.BuyRelics, returnToActionMenu: true)),
                    ("Thu Mua Đồ", () => Map1AEconomyHud.OpenPanel(MarketPanelKind.SellMarket, returnToActionMenu: true)),
                    ("Nói chuyện", () => { Map1AEconomyHud.CloseAll(); DialogueBoxHud.Show(BuildDialogueSession()); }),
                    ("Rời đi", null)
                });
                return;
            }

            DialogueSession session = BuildDialogueSession();
            DialogueBoxHud.Show(session);
        }

        private string GetDisplayName() => _resolvedId switch
        {
            VillageNpcId.ElderElen => "Trưởng làng Elen",
            VillageNpcId.Blacksmith => "Thợ rèn Bram",
            VillageNpcId.Innkeeper => "Chủ quán trọ Maren",
            VillageNpcId.Merchant => "Chủ Chợ Mộc Khê",
            VillageNpcId.Alchemist => "Dược sư Lyra",
            VillageNpcId.GuardCaptain => "Đội trưởng Garrick",
            VillageNpcId.GuardEast => "Lính gác Cổng Đông",
            VillageNpcId.RangerScout => "Trinh sát Sylvi",
            VillageNpcId.Farmer => "Nông dân Orin",
            _ => "Dân làng Kael"
        };

        private string GetRoleTitle() => _resolvedId switch
        {
            VillageNpcId.ElderElen => "Trưởng Làng Mộc Khê · Người Giữ Sử Cổ",
            VillageNpcId.Blacksmith => "Thợ Rèn Làng Mộc Khê",
            VillageNpcId.Innkeeper => "Chủ Quán Trọ Suối Xanh",
            VillageNpcId.Merchant => "Quản Lý Khu Chợ Đông",
            VillageNpcId.Alchemist => "Dược Sư Thảo Mộc",
            VillageNpcId.GuardCaptain => "Đội Trưởng Vệ Binh Làng",
            VillageNpcId.GuardEast => "Vệ Binh Gác Cổng Đông",
            VillageNpcId.RangerScout => "Trinh Sát Bìa Rừng",
            VillageNpcId.Farmer => "Nông Dân Ruộng Bậc Thang",
            _ => "Cư Dân Làng Mộc Khê"
        };

        private DialogueSession BuildDialogueSession()
        {
            QuestSystem qs = QuestSystem.Instance;
            PlayerProgressState stats = PlayerProgressState.Instance;
            bool hasSword = stats.HasSword;
            bool bossDefeated = stats.BossMap1DDefeated;
            Sprite portrait = _visualSr != null ? _visualSr.sprite : null;

            switch (_resolvedId)
            {
                case VillageNpcId.ElderElen:
                    return BuildElderElenDialogue(qs, hasSword, bossDefeated, portrait);

                case VillageNpcId.GuardCaptain:
                    return BuildGuardCaptainDialogue(qs, hasSword, bossDefeated, portrait);

                case VillageNpcId.Alchemist:
                    return BuildAlchemistDialogue(qs, hasSword, bossDefeated, portrait);

                case VillageNpcId.RangerScout:
                    return BuildRangerScoutDialogue(qs, stats, hasSword, bossDefeated, portrait);

                default:
                    return BuildVillagerLoreDialogue(hasSword, bossDefeated, portrait);
            }
        }

        private DialogueSession BuildElderElenDialogue(QuestSystem qs, bool hasSword, bool bossDefeated, Sprite portrait)
        {
            // 1. Opening Main Quest 1: Lời Kêu Cứu Của Mộc Khê
            if (!qs.HasQuest(QuestSystem.QuestCh1Awakening))
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Aren... cháu cuối cùng cũng từ vùng núi biên thùy trở về rồi! Nhìn ánh mắt cháu, những năm khổ luyện kiếm thuật thật không uổng phí.",
                        "Làng Mộc Khê đang lâm nguy, cháu à. Màn Sương Rỗng u ám ngày càng tràn gần, sinh vật quanh rừng đều hóa điên dại, còn các pháp sư trong làng lại bị chính ma lực hỗn loạn làm suy kiệt.",
                        "Đáng lo nhất là chị gái Mira của cháu... Một tháng trước, con bé mang theo cuốn nhật ký cổ tiến sâu về phía Bắc để điều tra Đại Phong Ấn của đại pháp sư Edran, rồi bặt vô âm tín đến nay.",
                        "Ở Kiếm Tràng phía Đông làng có thanh Kiếm Cổ gia truyền ngủ yên hàng thế kỷ — chưa pháp sư nào rút nổi nó. Cháu hãy sang đó thử vận mệnh, rồi tiêu diệt vài sinh vật tha hóa quanh Kiếm Tràng và quay về báo cho ta!"
                    },
                    primaryActionLabel = "Nhận nhiệm vụ",
                    secondaryActionLabel = "Để sau",
                    onPrimaryAction = () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestCh1Awakening);
                        Chapter1QuestDriver.Instance.SyncRetroactiveProgress();
                        RefreshMarkerImmediate();
                    }
                };
            }

            // 2. Quest 1 active — either still in progress or ready to turn in!
            if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
            {
                if (qs.IsReadyToTurnIn(QuestSystem.QuestCh1Awakening))
                {
                    return new DialogueSession
                    {
                        speakerName = GetDisplayName(),
                        speakerTitle = GetRoleTitle(),
                        portraitSprite = portrait,
                        lines = new[]
                        {
                            "Kỳ tích... Thanh Kiếm Cổ thực sự đã cộng hưởng và tỏa sáng trong tay cháu!",
                            "Ta hiểu rồi, Aren! Chính vì cơ thể cháu hoàn toàn trống rỗng ma lực, nên sức mạnh thuần khiết của Ba Thánh Ấn trong thanh kiếm không hề bị xung khắc đẩy lùi. Cháu chính là người duy nhất thanh kiếm chọn!",
                            "Bây giờ màn Sương Rỗng ở cổng phía Bắc không còn ngăn được cháu nữa. Hãy nhận phần thưởng rèn luyện này và nghe ta dặn về Đài Thờ Cổ cùng dấu vết của Mira..."
                        },
                        primaryActionLabel = "Hoàn thành (+80 EXP)",
                        onPrimaryAction = () =>
                        {
                            qs.CompleteQuestWithExp(QuestSystem.QuestCh1Awakening, 80);
                            RefreshMarkerImmediate();
                            // Immediately flow into Main Quest 2 offer!
                            DialogueBoxHud.Show(BuildElderElenQuest2Offer(qs, portrait));
                        }
                    };
                }

                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        hasSword
                            ? "Thanh Kiếm Cổ đã sáng lên trong tay cháu rồi! Hãy dùng kiếm thuật thuần túy tiêu diệt đủ 3 sinh vật tha hóa quanh Kiếm Tràng để làm quen lưỡi kiếm, rồi quay lại gặp ta nhé."
                            : "Lối sang Kiếm Tràng nằm ngay Cổng Đông của làng. Cháu hãy tới bệ đá trung tâm thử rút Thanh Kiếm Cổ bằng [E], sau đó dẹp 3 quái tha hóa quanh đó rồi về báo cho ta."
                    }
                };
            }

            // 3. Quest 2 not accepted yet
            if (!qs.HasQuest(QuestSystem.QuestCh1TempleBoss))
            {
                return BuildElderElenQuest2Offer(qs, portrait);
            }

            // 4. Quest 2 active — in progress or ready to turn in (Boss defeated!)
            if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
            {
                if (qs.IsReadyToTurnIn(QuestSystem.QuestCh1TempleBoss))
                {
                    return new DialogueSession
                    {
                        speakerName = GetDisplayName(),
                        speakerTitle = GetRoleTitle(),
                        portraitSprite = portrait,
                        lines = new[]
                        {
                            "Ánh nắng quanh Cổng Đền đã trong trở lại... Cháu thực sự đã hạ gục Hộ Vệ Cổ Điện và thanh tẩy Đài Thờ Cổ bằng kiếm thuật thuần túy!",
                            "Và trang nhật ký đầu tiên của Mira ghi đúng như ta lo sợ: nguồn sống của cả Thung Lũng Vân Mộc đang cạn kiệt từ gốc rễ sâu trong Rừng Thì Thầm.",
                            "Cả Làng Mộc Khê nợ cháu một lời xin lỗi vì những năm tháng coi thường năm xưa. Hãy nghỉ ngơi ở Lửa Trại, rèn giũa kỹ năng thật vững — hành trình cứu Mira tại Rừng Thì Thầm (Chương 2) đang chờ phía trước!"
                        },
                        primaryActionLabel = "Chốt Chương 1 (+220 EXP)",
                        onPrimaryAction = () =>
                        {
                            qs.CompleteQuestWithExp(QuestSystem.QuestCh1TempleBoss, 220);
                            RefreshMarkerImmediate();
                        }
                    };
                }

                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        bossDefeated
                            ? "Cháu đã đánh bại Hộ Vệ Cổ Điện rồi! Nếu vẫn còn bỏ sót Túi hành trang hay Trang nhật ký của Mira ở Cổng Đền, hãy kiểm tra nốt rồi bước qua Cổng Rừng Thì Thầm nhé."
                            : "Hãy tiến lên Cổng Đền phía Bắc, tìm Túi hành trang rách cùng Trang nhật ký của Mira ngay lối vào sân đá, rồi phá vỡ phong ấn để đối đầu Hộ Vệ Cổ Điện!"
                    }
                };
            }

            // 5. Epilogue after Chapter 1 complete
            return new DialogueSession
            {
                speakerName = GetDisplayName(),
                speakerTitle = GetRoleTitle(),
                portraitSprite = portrait,
                lines = new[]
                {
                    "Đài Thờ Cổ đã được thanh tẩy và dân làng nay đã nhìn cháu bằng ánh mắt hoàn toàn khác, Aren.",
                    "Mira chắc chắn vẫn đang kiên cường chờ em trai sâu trong Rừng Thì Thầm. Hãy chuẩn bị kỹ năng và thể lực thật tốt trước khi Chương 2 mở ra nhé!"
                }
            };
        }

        private DialogueSession BuildElderElenQuest2Offer(QuestSystem qs, Sprite portrait)
        {
            return new DialogueSession
            {
                speakerName = GetDisplayName(),
                speakerTitle = GetRoleTitle(),
                portraitSprite = portrait,
                lines = new[]
                {
                    "Phía Bắc ngôi làng là Cổng Đền dẫn tới Đài Thờ Cổ — nơi Hộ Vệ Cổ Điện bảo vệ Mộc Khê xưa kia nay đã bị Sương Rỗng chiếm quyền kiểm soát.",
                    "Trinh sát từng thấy bóng dáng Mira đi qua sân Cổng Đền trước khi màn sương khép kín. Cháu hãy tiến lên Cổng Đền phía Bắc, tìm mọi dấu vết Mira để lại ngay lối vào sân đá.",
                    "Sau đó, hãy kích hoạt Trận Đồ Dịch Chuyển để tiến vào Đấu Trường và đánh bại Hộ Vệ Cổ Điện, khôi phục nguồn năng lượng cho Đài Thờ Cổ!"
                },
                primaryActionLabel = "Nhận sứ mệnh",
                secondaryActionLabel = "Chuẩn bị thêm",
                onPrimaryAction = () =>
                {
                    qs.AcceptQuest(QuestSystem.QuestCh1TempleBoss);
                    Chapter1QuestDriver.Instance.SyncRetroactiveProgress();
                    RefreshMarkerImmediate();
                }
            };
        }

        private DialogueSession BuildGuardCaptainDialogue(QuestSystem qs, bool hasSword, bool bossDefeated, Sprite portrait)
        {
            if (!hasSword)
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Này cậu nhóc vô ma lực, đừng có tay không chạy ra khỏi cổng làng! Lũ Sói Tha Hóa ngoài bìa rừng không nương tay đâu.",
                        "Nghe nói Trưởng làng Elen đang chờ cậu ở Quảng Trường trung tâm đấy. Hãy qua gặp bà ấy trước đi."
                    }
                };
            }

            if (!qs.HasQuest(QuestSystem.QuestSideWolfHunt))
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Khoan đã... kia là Thanh Kiếm Cổ ở Kiếm Tràng sao?! Chà, xem ra trước giờ ta đã đánh giá thấp cậu quá rồi, Aren!",
                        "Đàn Sói Tha Hóa đang lảng vảng rất đông quanh Kiếm Tràng và lối lên Cổng Đền. Vệ binh của ta chỉ quen dùng phép nên cứ bị Sương Rỗng làm nghẽn ma lực.",
                        "Nếu cậu rảnh tay, giúp ta hạ gục 4 con Sói Tha Hóa để giữ an toàn cho dân làng được không?"
                    },
                    primaryActionLabel = "Nhận ủy thác",
                    secondaryActionLabel = "Lúc khác",
                    onPrimaryAction = () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestSideWolfHunt);
                        RefreshMarkerImmediate();
                    }
                };
            }

            if (qs.IsQuestActive(QuestSystem.QuestSideWolfHunt))
            {
                if (qs.IsReadyToTurnIn(QuestSystem.QuestSideWolfHunt))
                {
                    return new DialogueSession
                    {
                        speakerName = GetDisplayName(),
                        speakerTitle = GetRoleTitle(),
                        portraitSprite = portrait,
                        lines = new[]
                        {
                            "Quá gọn gàng! Không cần tới một giọt ma lực nào mà cậu vẫn dẹp sạch đàn Sói Tha Hóa hung hãn đó.",
                            "Cầm lấy phần thưởng này đi, chiến binh! Từ giờ đội vệ binh Mộc Khê hoàn toàn nể phục kiếm thuật của cậu."
                        },
                        primaryActionLabel = "Nhận thưởng (+100 EXP)",
                        onPrimaryAction = () =>
                        {
                            qs.CompleteQuestWithExp(QuestSystem.QuestSideWolfHunt, 100);
                            RefreshMarkerImmediate();
                        }
                    };
                }

                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Lũ Sói Tha Hóa rất hay chồm vồ sau khi gầm thấp người — hãy canh vệt đỏ dưới đất rồi lướt né bằng [Space] trước khi phản công!"
                    }
                };
            }

            return new DialogueSession
            {
                speakerName = GetDisplayName(),
                speakerTitle = GetRoleTitle(),
                portraitSprite = portrait,
                lines = new[]
                {
                    bossDefeated
                        ? "Nghe tin cậu hạ được cả Thủ Vệ Cổ Đền rồi! Quả thật là niềm tự hào mới của Mộc Khê."
                        : "Đường rừng đã bớt nguy hiểm hơn hẳn nhờ có cậu. Bảo trọng khi tiến lên Cổng Đền nhé, Aren!"
                }
            };
        }

        private DialogueSession BuildAlchemistDialogue(QuestSystem qs, bool hasSword, bool bossDefeated, Sprite portrait)
        {
            if (!hasSword)
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Ôi, Aren đấy ư? Thảo dược quanh hồ đang héo dần vì mạch ma lực từ Cội Tâm Mạch cạn kiệt...",
                        "Trước khi mất tích, chị Mira của cậu có ghé lấy vài lọ thanh tâm dược và nhắc mãi tới Đại Phong Ấn. Cậu hãy tới gặp Trưởng làng Elen ngay nhé!"
                    }
                };
            }

            if (!qs.HasQuest(QuestSystem.QuestSideBlightSamples))
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Kỳ lạ thật... luồng sáng từ thanh kiếm trên lưng cậu khiến lọ thuốc trên tay ta dịu hẳn xuống!",
                        "Ta đang tìm cách bào chế thuốc giải cho người dân hít phải Sương Rỗng, nhưng cần 3 Mẫu Bụi Tha Hóa kết tinh trong đám Slime Rừng và sinh vật tha hóa.",
                        "Cậu có thể thu giúp ta 3 mẫu khi chiến đấu ngoài Kiếm Tràng hoặc Cổng Đền không?"
                    },
                    primaryActionLabel = "Nhận giúp Lyra",
                    secondaryActionLabel = "Để sau",
                    onPrimaryAction = () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestSideBlightSamples);
                        RefreshMarkerImmediate();
                    }
                };
            }

            if (qs.IsQuestActive(QuestSystem.QuestSideBlightSamples))
            {
                if (qs.IsReadyToTurnIn(QuestSystem.QuestSideBlightSamples))
                {
                    return new DialogueSession
                    {
                        speakerName = GetDisplayName(),
                        speakerTitle = GetRoleTitle(),
                        portraitSprite = portrait,
                        lines = new[]
                        {
                            "Đủ cả 3 Mẫu Bụi Tha Hóa rồi! Cảm ơn cậu nhiều lắm, Aren — nhìn tinh thể tím này, ta đã hiểu vì sao Sương Rỗng lại bóp nghẹt phép thuật.",
                            "Cậu nhớ giữ gìn sức khỏe nhé! Chị Mira chắc chắn sẽ rất tự hào khi thấy em trai trưởng thành thế này."
                        },
                        primaryActionLabel = "Giao mẫu vật (+80 EXP)",
                        onPrimaryAction = () =>
                        {
                            qs.CompleteQuestWithExp(QuestSystem.QuestSideBlightSamples, 80);
                            RefreshMarkerImmediate();
                        }
                    };
                }

                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Cứ hạ Slime Rừng ở Kiếm Tràng là chắc chắn thu được Mẫu Bụi Tha Hóa. Đủ 3 mẫu thì mang về tiệm thuốc cho ta nhé!"
                    }
                };
            }

            return new DialogueSession
            {
                speakerName = GetDisplayName(),
                speakerTitle = GetRoleTitle(),
                portraitSprite = portrait,
                lines = new[]
                {
                    bossDefeated
                        ? "Nhờ cậu thanh tẩy Đài Thờ mà thảo dược bên hồ đã bắt đầu đâm chồi xanh trở lại rồi!"
                        : "Thuốc giải đang tiến triển rất tốt nhờ mẫu vật cậu mang về. Cẩn thận khi tiến sâu vào Cổng Đền nhé!"
                }
            };
        }

        private DialogueSession BuildRangerScoutDialogue(QuestSystem qs, PlayerProgressState stats, bool hasSword, bool bossDefeated, Sprite portrait)
        {
            if (!hasSword)
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Đám quái vật bây giờ toàn chui ra từ vết nứt Sương Rỗng chứ không cố định một chỗ đâu. Đừng chủ quan khi ra ngoài bìa rừng!",
                        "Chị Mira từng hỏi đường sang phía Đông trước lúc lên Cổng Đền. Hãy tới Bệ Kiếm Cổ hoặc gặp Trưởng làng Elen xem sao."
                    }
                };
            }

            if (!qs.HasQuest(QuestSystem.QuestSideAltarAnomaly))
            {
                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Khoan đã, Aren! Thanh Kiếm Cổ trên lưng cậu thật sự đã thức tỉnh rồi sao? Đúng lúc lắm — ta vừa thấy chuyện rất kỳ lạ ngoài Rừng Kiếm!",
                        "Sau khi cậu rút kiếm, đáng lẽ Đài Kiếm phải hoàn toàn yên bình... vậy mà khi tuần tra qua đó, ta thấy luồng sương tím bất thường và những vết cào sắc lạnh bò ngược quanh Đài Kiếm!",
                        "Cảm giác như có một mãnh thú cổ xưa bị đánh thức bởi kiếm khí đang ẩn mình gần Đài Kiếm. Cậu quay lại Rừng Kiếm kiểm tra quanh Đài Kiếm giúp ta được không?"
                    },
                    primaryActionLabel = "Nhận điều tra",
                    secondaryActionLabel = "Để sau",
                    onPrimaryAction = () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestSideAltarAnomaly);
                        Chapter1QuestDriver.Instance.SyncRetroactiveProgress();
                        RefreshMarkerImmediate();
                    }
                };
            }

            if (qs.IsQuestActive(QuestSystem.QuestSideAltarAnomaly))
            {
                if (qs.IsReadyToTurnIn(QuestSystem.QuestSideAltarAnomaly))
                {
                    return new DialogueSession
                    {
                        speakerName = GetDisplayName(),
                        speakerTitle = GetRoleTitle(),
                        portraitSprite = portrait,
                        lines = new[]
                        {
                            "Trời đất ơi... Chiến Lang Hắc Sương thực sự đã ẩn mình ngay trong sương tím quanh Đài Kiếm, và cậu hạ gục nó ngay giữa bãi cỏ trống sao?!",
                            "Luồng khí tím quanh Rừng Kiếm giờ tan hẳn rồi! Quả nhiên người được Kiếm Cổ chọn không hề tầm thường. Cầm lấy tiền thưởng, kinh nghiệm và Thuốc Hộ Thể từ đội trinh sát nhé!"
                        },
                        primaryActionLabel = "Nhận thưởng (+150g · +180 EXP · Thuốc Hộ Thể)",
                        onPrimaryAction = () =>
                        {
                            stats.AddGold(150);
                            bool grantedTonic = false;
                            ItemDefinitionSO wardDef = ItemDatabaseSO.GetItemStatic("con_ward_tonic");
                            if (wardDef != null && stats.GetItemCount("con_ward_tonic") < stats.GetMaxCarryLimit(wardDef))
                            {
                                stats.AddItem("con_ward_tonic", 1);
                                grantedTonic = true;
                            }
                            else
                            {
                                int bonusGold = wardDef != null ? Mathf.RoundToInt(wardDef.sellPrice * 1.25f) : 34;
                                stats.AddGold(bonusGold);
                            }

                            qs.CompleteQuestWithExp(QuestSystem.QuestSideAltarAnomaly, 180);
                            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                                SaveSystem.Save(stats);
                            RefreshMarkerImmediate();
                            EscMenuHud.ShowToast(
                                grantedTonic
                                    ? "Hoàn thành 'Dấu Hiệu Lạ Ở Đài Kiếm': +150 Vàng, +180 EXP, +1 Thuốc Hộ Thể!"
                                    : "Hoàn thành 'Dấu Hiệu Lạ Ở Đài Kiếm': +180 EXP & thưởng Vàng (Túi Thuốc đã đầy)!",
                                3.2f);
                        }
                    };
                }

                return new DialogueSession
                {
                    speakerName = GetDisplayName(),
                    speakerTitle = GetRoleTitle(),
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Hãy sang Rừng Kiếm (Map 1B) và tiến sát lại Đài Kiếm kiểm tra những vết cào cùng làn sương tím lạ nhé. Nhớ chuẩn bị sẵn Bình Máu ở ô nhanh [1] — cảm giác lần này không hề bình thường đâu!"
                    }
                };
            }

            return new DialogueSession
            {
                speakerName = GetDisplayName(),
                speakerTitle = GetRoleTitle(),
                portraitSprite = portrait,
                lines = bossDefeated
                    ? new[]
                    {
                        "Từ đài quan sát ta thấy luồng sáng xanh bừng lên ở Đấu Trường Cổ Điện! Toàn bộ manh mối đều cho thấy chị Mira đang tiến sâu vào Rừng Thì Thầm (Chương 2).",
                        "Khi nào sẵn sàng bước qua cánh cổng phía Bắc, cả đội trinh sát đều tin tưởng cậu, Aren!"
                    }
                    : new[]
                    {
                        "Nhờ cậu hạ Chiến Lang Hắc Sương mà Rừng Kiếm đã hoàn toàn trong lành trở lại rồi!",
                        "Nếu có nhặt được các Cuộn Cổ Văn ẩn quanh thung lũng, nhớ mở [I] đọc để Trưởng làng Elen lưu vào sảnh trưng bày nhé. Đường lên Cổng Đền phía Bắc đang chờ cậu!"
                    }
            };
        }

        private DialogueSession BuildVillagerLoreDialogue(bool hasSword, bool bossDefeated, Sprite portrait)
        {
            string[] lines = _resolvedId switch
            {
                VillageNpcId.Blacksmith => bossDefeated
                    ? new[]
                    {
                        "Búa rèn của ta cả đời chưa thấy lưỡi thép nào bền và sắc như Thanh Kiếm Cổ trong tay cậu! Hạ được cả Hộ Vệ Cổ Điện — thật bái phục!",
                        "Lõi Cổ Điện và những chiến tích của cậu thậm chí đã tỏa sáng trong Sảnh Trưng Bày của Trưởng làng Elen rồi đấy!"
                    }
                    : hasSword
                        ? new[]
                        {
                            "Trời đất ơi... nhìn đường vân ánh lam trên thanh kiếm đó kìa! Thứ kim loại cổ này được rèn để dẫn thẳng năng lượng Ba Thánh Ấn đấy!",
                            "Ghé tiệm rèn của ta bên trong Lò Rèn Đông-Bắc bất cứ lúc nào — chỉ cần đủ Vàng, nanh sói và dịch slime là ta rèn Kiếm Cổ +1/+2 trong nháy mắt!"
                        }
                        : new[]
                        {
                            "Khói lò rèn nay cũng chẳng ấm nổi cái lạnh của Sương Rỗng. Nếu cậu đi về phía Đông, nhớ ghé xem bệ đá Kiếm Tràng thử xem.",
                            "Bao giờ đánh thức được Thanh Kiếm Cổ, quay lại Lò Rèn tìm ta — búa và đe của nhà họ Bram luôn sẵn sàng."
                        },

                VillageNpcId.Innkeeper => bossDefeated
                    ? new[]
                    {
                        "Cả quán trọ Oak & Hearth đêm nay nâng cốc mừng Aren! Ai còn dám gọi cậu là 'kẻ vô ma lực' nữa chứ!",
                        "Nghe đâu phía bên kia Đấu Trường Cổ Điện, Rừng Thì Thầm đang mở cửa chờ bước chân người kế thừa..."
                    }
                    : hasSword
                        ? new[]
                        {
                            "Nghe đồn cậu rút được Thanh Kiếm Cổ rồi hả? Trong quán có giường ấm lò sưởi — cứ chọn [Nghỉ ngơi (15 Vàng)] để ngủ một giấc tới 06:00 sáng hôm sau và hồi trọn Sinh lực & Thể lực nhé!",
                            "À này, Trinh sát Sylvi vừa báo thấy sương tím lạ bò quanh Đài Kiếm ngoài Rừng Kiếm — ghé gặp cô ấy ở Cổng Đông hỏi xem sao!"
                        }
                        : new[]
                        {
                            "Chào mừng về nhà, Aren! Suốt mấy tuần nay khách lữ hành chẳng dám qua thung lũng nữa vì Sương Rỗng dày đặc quá.",
                            "Tục truyền nếu thả 5 đồng Vàng xuống Giếng Cổ giữa quảng trường, dòng nước linh sẽ trả ơn cho người thành tâm — cậu thử xem!"
                        },

                VillageNpcId.Merchant => bossDefeated
                    ? new[]
                    {
                        "Cổng Bắc hết sương mù rồi! Chuyến buôn sang Rừng Thì Thầm sắp tới chắc chắn sẽ rộn ràng trở lại.",
                        "Những cổ vật mới từ Chương 2 hẳn sẽ sớm lên kệ ở khu Chợ Đông!"
                    }
                    : hasSword
                        ? new[]
                        {
                            "Thanh kiếm cổ ấy là bảo vật vô giá của Thung Lũng Vân Mộc đấy! Hãy ghé 4 sạp Chợ Đông sắm Bánh Mì, Trà Mộc Khê hay Bùa Cổ trước khi lên Cổng Đền.",
                            "Đừng quên thu gom Nanh Sói và Dịch Slime mang bán hoặc đưa thợ rèn Bram nâng kiếm nhé!"
                        }
                        : new[]
                        {
                            "Thung lũng này xưa kia tôn sùng pháp sư nhất vùng, vậy mà khi Sương Rỗng tràn về, phép thuật lại chẳng giúp được bao nhiêu...",
                            "Dân buôn chúng tôi vẫn bám trụ ở Chợ Đông chờ ngày thung lũng sáng sủa trở lại."
                        },

                VillageNpcId.GuardEast => bossDefeated
                    ? new[]
                    {
                        "Phía Đông giờ yên bình hơn hẳn. Cảm ơn cậu đã đánh bại Hộ Vệ Cổ Điện và bảo vệ Làng Mộc Khê, kiếm sĩ!",
                        "Chúc cậu bình an khi tiếp tục truy tìm dấu vết chị Mira sang Chương 2!"
                    }
                    : hasSword
                        ? new[]
                        {
                            "Cậu đã có Kiếm Cổ rồi thì có thể đi qua Cổng Bắc sang Cổng Đền đấy! Trước đó nhớ thăm lại Trưởng làng Elen và Trinh sát Sylvi nhé.",
                            "Tin khẩn từ tuần tra: Trinh sát Sylvi ngay bên kia cầu thấy luồng sương tím bất thường và dấu vuốt lạ quanh Đài Kiếm ở Rừng Kiếm — cậu sang hỏi cô ấy xem!"
                        }
                        : new[]
                        {
                            "Qua cây cầu đá này là tới Kiếm Tràng. Gần đây Slime Rừng và Sói Tha Hóa xuất hiện bất ngờ trong màn sương, đi cẩn thận đấy!",
                            "Hãy tìm bệ đá cổ nơi trung tâm Kiếm Tràng trước, đừng mạo hiểm đi sâu tay không."
                        },

                VillageNpcId.Farmer => bossDefeated
                    ? new[]
                    {
                        "Hôm nay nắng ấm dịu mắt quá! Ruộng rau bậc thang của ta cuối cùng cũng không bị sương độc táp lá nữa.",
                        "Cả làng Mộc Khê nợ cậu và chị Mira một mùa gặt yên bình!"
                    }
                    : hasSword
                        ? new[]
                        {
                            "Ồ, cậu cầm thanh kiếm gia truyền thật kìa! Chúc cậu sớm tìm được chị Mira bình an trở về nhé.",
                            "Này, lúc dọn cỏ sau Cối Xay Gió Tây-Bắc, ta thấy một chiếc hộp sắt cũ nằm sát chân cối xay — có rảnh cậu chạy qua kiểm tra thử!"
                        }
                        : new[]
                        {
                            "Nước hồ vẫn trong nhưng đất bìa rừng cứ bạc màu dần. Mong Trưởng làng Elen sớm tìm ra cách đẩy lùi Sương Rỗng.",
                            "Dạo trước gần chân Cối Xay Gió phía Tây-Bắc gió thổi nghe leng keng như có hộp sắt giấu trong bụi cây vậy..."
                        },

                _ => bossDefeated
                    ? new[]
                    {
                        "Trước kia dân làng hay xì xào chuyện cậu không có ma lực... Thật xấu hổ quá. Cảm ơn cậu đã cứu cả Mộc Khê, Aren!",
                        "Ai cũng nhắc mãi ánh hào quang chiến thắng từ Đấu Trường Cổ Điện!"
                    }
                    : hasSword
                        ? new[]
                        {
                            "Nghe nói một người không có ma lực lại rút được Thanh Kiếm Cổ... Thật không thể tin nổi, đúng là phép màu!",
                            "Nghe đồn Trưởng làng Elen đang mở rộng bàn trưng bày trong Sảnh Lớn Tây-Bắc để lưu giữ mọi Cuộn Cổ Văn cậu tìm được đấy!"
                        }
                        : new[]
                        {
                            "Chị Mira là thiên tài phép thuật của cả làng mà đi một tháng chưa thấy tin tức... Ai cũng lo lắm.",
                            "Có người bảo Giếng Cổ giữa làng thỉnh thoảng ban lộc cho ai thành tâm thả 5 đồng Vàng xuống cầu nguyện cho chị Mira."
                        }
            };

            return new DialogueSession
            {
                speakerName = GetDisplayName(),
                speakerTitle = GetRoleTitle(),
                portraitSprite = portrait,
                lines = lines
            };
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || Map1AEconomyHud.IsOpen || IntroCutsceneController.IsPlaying) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.96f, 0.76f, 1f);
            }

            string label = GetInteractPrompt();
            float w = Mathf.Clamp(label.Length * 9.5f + 36f, 210f, 340f);
            float h = 34f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, h), label, _promptStyle);
        }

        private static Sprite GetExclaimSprite()
        {
            if (_iconExclaim != null) return _iconExclaim;
            _iconExclaim = BuildMarkerGlyph(isQuestion: false);
            return _iconExclaim;
        }

        private static Sprite GetQuestionSprite()
        {
            if (_iconQuestion != null) return _iconQuestion;
            _iconQuestion = BuildMarkerGlyph(isQuestion: true);
            return _iconQuestion;
        }

        private static Sprite GetTrackedDiamondSprite()
        {
            if (_iconTrackedDiamond != null) return _iconTrackedDiamond;
            const int n = 16;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            string[] pattern =
            {
                ".......XX.......",
                "......XOOX......",
                ".....XOOOOX.....",
                "....XOOCCOOX....",
                "...XOOCWWCOOX...",
                "..XOOCWWWWCOOX..",
                ".XOOCWWWWWWCOOX.",
                "XOOCWWWWWWWWCOOX",
                "XOOCWWWWWWWWCOOX",
                ".XOOCWWWWWWCOOX.",
                "..XOOCWWWWCOOX..",
                "...XOOCWWCOOX...",
                "....XOOCCOOX....",
                ".....XOOOOX.....",
                "......XOOX......",
                ".......XX......."
            };

            Color darkRim = new Color(0.169f, 0.106f, 0.067f, 1f); // #2B1B11
            Color fill = Color.white;
            Color innerRing = new Color(0.99f, 0.92f, 0.62f, 1f);
            Color core = new Color(1.0f, 1.0f, 0.96f, 1f);

            Color[] cols = new Color[n * n];
            for (int row = 0; row < n; row++)
            {
                string line = pattern[n - 1 - row];
                for (int col = 0; col < n; col++)
                {
                    char ch = line[col];
                    cols[row * n + col] = ch == 'X' ? darkRim : (ch == 'O' ? fill : (ch == 'C' ? innerRing : (ch == 'W' ? core : Color.clear)));
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            _iconTrackedDiamond = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 20f);
            return _iconTrackedDiamond;
        }

        private static Sprite GetMarkerHaloSprite()
        {
            if (_iconMarkerHalo != null) return _iconMarkerHalo;
            const int n = 32;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] cols = new Color[n * n];
            float half = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    cols[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(cols);
            tex.Apply(false, true);
            _iconMarkerHalo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 32f);
            return _iconMarkerHalo;
        }

        private static Sprite BuildMarkerGlyph(bool isQuestion)
        {
            const int w = 16;
            const int h = 20;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] cols = new Color[w * h];
            string[] pattern = isQuestion
                ? new[]
                {
                    "...XXXXXXXXXX...",
                    "..XXOOOOOOOOXX..",
                    ".XXOOHHHHHHOOXX.",
                    ".XXOOXXXXXXOOXX.",
                    ".XXOOX....XOOXX.",
                    "..XXX....XXOOXX.",
                    "........XXOOXX..",
                    ".......XXOOXX...",
                    "......XXOOXX....",
                    "......XXOOXX....",
                    "......XXOOXX....",
                    "......XXXXXX....",
                    "................",
                    ".....XXXXXXXX...",
                    "....XXOOHHOOXX..",
                    "....XXOOOOOOXX..",
                    ".....XXXXXXXX...",
                    "................",
                    "................",
                    "................",
                }
                : new[]
                {
                    "....XXXXXXXX....",
                    "...XXOOHHOOXX...",
                    "...XXOOHHOOXX...",
                    "...XXOOOOOOXX...",
                    "...XXOOOOOOXX...",
                    "....XXOOOOXX....",
                    "....XXOOOOXX....",
                    "....XXOOOOXX....",
                    "....XXOOOOXX....",
                    ".....XXOOXX.....",
                    ".....XXOOXX.....",
                    ".....XXXXXX.....",
                    "................",
                    "....XXXXXXXX....",
                    "...XXOOHHOOXX...",
                    "...XXOOOOOOXX...",
                    "....XXXXXXXX....",
                    "................",
                    "................",
                    "................",
                };

            Color darkRim = new Color(0.169f, 0.106f, 0.067f, 1f); // crisp dark #2B1B11 outline
            Color fill = Color.white;
            Color hi = new Color(1f, 1f, 0.94f, 1f);

            for (int row = 0; row < h; row++)
            {
                string line = pattern[h - 1 - row];
                for (int col = 0; col < w; col++)
                {
                    char ch = line[col];
                    cols[row * w + col] = ch == 'X' ? darkRim : (ch == 'H' ? hi : (ch == 'O' ? fill : Color.clear));
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 22f);
        }
    }
}
