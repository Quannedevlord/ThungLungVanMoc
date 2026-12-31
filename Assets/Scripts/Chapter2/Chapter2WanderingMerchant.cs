using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Chapter 2 Wandering Merchant ("Lão Du Thương Mộc Hiên") stationed beside safe Campfires in
    /// Map 2A (Rìa Rừng Thì Thầm) and Map 2C (Cửa Lõi Cổ Thụ):
    /// - 100% UGUI prompts via Chapter2InteractPromptHud (zero OnGUI, zero TMP).
    /// - Supports both [E] interaction &amp; direct Left-Click when nearby.
    /// - Provides Chapter 2 Forge (Ancient Sword +3/+4 &amp; Immunity Accessories), Field Alchemy (Antidote / Ward Elixir &amp; Pouch Tier 3),
    ///   Caravan Supply Shop, Sell Market, and all 3 Chapter 2 Side Quests!
    /// - Animated 2-frame idle breathing + lantern glow flicker + dynamic overhead Quest/Service marker.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2WanderingMerchant : MonoBehaviour, IPlayerInteractable
    {
        [Header("Merchant Identity & Reach")]
        [SerializeField] private string merchantName = "Lão Du Thương Mộc Hiên";
        [SerializeField] private string merchantTitle = "Thương Nhân Lang Thang · Rừng Thì Thầm";
        [SerializeField] private float interactRadius = 2.2f;
        [SerializeField] private bool isMap2CForwardOutpost;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private Sprite idleFrame0;
        [SerializeField] private Sprite idleFrame1;
        [SerializeField] private Light2D lanternLight;

        private SpriteRenderer _markerSr;
        private Transform _markerTransform;
        private Vector3 _visualBaseScale = Vector3.one;
        private float _animTimer;
        private bool _usingFrame1;
        private bool _playerInRange;
        private Collider2D _registeredCol;

        private static Sprite _iconExclaim;
        private static Sprite _iconQuestion;
        private static Sprite _iconPack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _iconExclaim = null;
            _iconQuestion = null;
            _iconPack = null;
        }

        public void Configure(SpriteRenderer sr, Sprite f0, Sprite f1, Light2D light2D, bool map2COutpost)
        {
            visualRenderer = sr;
            idleFrame0 = f0;
            idleFrame1 = f1;
            lanternLight = light2D;
            isMap2CForwardOutpost = map2COutpost;
            if (visualRenderer != null && idleFrame0 != null)
            {
                visualRenderer.sprite = idleFrame0;
                _visualBaseScale = visualRenderer.transform.localScale;
            }
        }

        private void Awake()
        {
            if (visualRenderer == null)
            {
                Transform vis = transform.Find("_Visual");
                visualRenderer = vis != null ? vis.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
            }
            if (visualRenderer != null) _visualBaseScale = visualRenderer.transform.localScale;
            EnsureOverheadMarker();

            _registeredCol = GetComponentInChildren<Collider2D>();
            if (_registeredCol != null)
                Map1AEconomyHud.RegisterWorldShopCollider(_registeredCol);
        }

        private void OnEnable()
        {
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged += RefreshMarker;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnInventoryChanged += RefreshMarker;
                PlayerProgressState.Instance.OnStatsChanged += RefreshMarker;
            }
        }

        private void Start()
        {
            if (QuestSystem.HasInstance)
            {
                QuestSystem.Instance.OnQuestsChanged -= RefreshMarker;
                QuestSystem.Instance.OnQuestsChanged += RefreshMarker;
            }
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnInventoryChanged -= RefreshMarker;
                PlayerProgressState.Instance.OnInventoryChanged += RefreshMarker;
                PlayerProgressState.Instance.OnStatsChanged -= RefreshMarker;
                PlayerProgressState.Instance.OnStatsChanged += RefreshMarker;
            }
            RefreshMarker();
        }

        private void OnDisable()
        {
            Chapter2InteractPromptHud.HidePrompt(this);
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged -= RefreshMarker;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnInventoryChanged -= RefreshMarker;
                PlayerProgressState.Instance.OnStatsChanged -= RefreshMarker;
            }
        }

        private void OnDestroy()
        {
            if (_registeredCol != null)
                Map1AEconomyHud.UnregisterWorldShopCollider(_registeredCol);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Gentle 2-frame idle animation + cozy breathing & warm lantern flicker
            _animTimer += Time.deltaTime;
            if (_animTimer >= 0.52f)
            {
                _animTimer = 0f;
                _usingFrame1 = !_usingFrame1;
                if (visualRenderer != null)
                {
                    Sprite next = _usingFrame1 ? (idleFrame1 != null ? idleFrame1 : idleFrame0) : idleFrame0;
                    if (next != null) visualRenderer.sprite = next;
                }
            }

            if (visualRenderer != null)
            {
                float breath = Mathf.Sin(Time.time * 2.2f) * 0.016f;
                visualRenderer.transform.localScale = new Vector3(
                    _visualBaseScale.x * (1f - breath * 0.4f),
                    _visualBaseScale.y * (1f + breath),
                    _visualBaseScale.z);
            }

            if (lanternLight != null)
            {
                float flicker = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f) * Mathf.Cos(Time.time * 2.7f);
                lanternLight.intensity = Mathf.Lerp(0.76f, 0.98f, flicker);
            }

            if (_markerTransform != null && _markerTransform.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 3.4f) * 0.06f;
                _markerTransform.localPosition = new Vector3(0f, 1.32f + bob, 0f);
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead)
            {
                if (_playerInRange)
                {
                    _playerInRange = false;
                    Chapter2InteractPromptHud.HidePrompt(this);
                }
                return;
            }

            Vector2 delta = player.transform.position - transform.position;
            float dist = delta.magnitude;
            bool nowInRange = dist <= interactRadius;

            if (visualRenderer != null && dist <= 3.6f && Mathf.Abs(delta.x) > 0.16f)
            {
                visualRenderer.flipX = delta.x < 0f;
            }

            bool blocked = EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || Map1AEconomyHud.IsOpen;
            if (nowInRange && !blocked)
            {
                Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), new Color(0.98f, 0.84f, 0.38f, 1f));

                // Direct left-click convenience (matching VillageNpcInteractable shop NPCs!)
                Mouse mouse = Mouse.current;
                Camera cam = Camera.main;
                if (mouse != null && cam != null && mouse.leftButton.wasPressedThisFrame &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()) &&
                    !Map1AEconomyHud.RecentlyClosed && !DialogueBoxHud.RecentlyClosed)
                {
                    Vector3 wp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                    if (Vector2.Distance(new Vector2(wp.x, wp.y), (Vector2)transform.position + new Vector2(0f, 0.45f)) <= 1.05f)
                    {
                        Interact(player);
                    }
                }
            }
            else if (_playerInRange)
            {
                Chapter2InteractPromptHud.HidePrompt(this);
            }

            _playerInRange = nowInRange;
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || Map1AEconomyHud.IsOpen)
                return false;
            if (Map1AEconomyHud.RecentlyClosed || DialogueBoxHud.RecentlyClosed) return false;
            return Vector2.Distance(player.transform.position, transform.position) <= interactRadius + 0.35f;
        }

        public string GetInteractPrompt()
        {
            if (HasAnyQuestReadyToTurnIn())
                return $"[E] {merchantName} [Trả nhiệm vụ]";
            if (HasAnyQuestAvailableToAccept())
                return $"[E] {merchantName} [Nhiệm vụ mới & Cửa hàng]";
            return $"[E] {merchantName} [Rèn · Dược · Mua bán]";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            Chapter2InteractPromptHud.HidePrompt(this);
            Chapter2QuestDriver.Instance.SyncRetroactiveProgress();
            OpenMerchantActionMenu();
        }

        public void OpenMerchantActionMenu()
        {
            string questOptLabel = "Trò chuyện & Nhiệm vụ Chương 2";
            if (HasAnyQuestReadyToTurnIn()) questOptLabel = "[?] Trả Nhiệm Vụ & Nhận Thưởng";
            else if (HasAnyQuestAvailableToAccept()) questOptLabel = "[!] Nhận Nhiệm Vụ Chương 2";

            List<(string label, Action callback)> options = new List<(string, Action)>
            {
                (questOptLabel, () =>
                {
                    Map1AEconomyHud.CloseAll();
                    OpenQuestOrChatDialogue();
                }),
                ("Rèn Kiếm Cổ (+3/+4) & Phụ Kiện Kháng", () =>
                {
                    Map1AEconomyHud.OpenPanel(MarketPanelKind.Ch2Forge, returnToActionMenu: true);
                }),
                ("Điều Chế Thuốc Giải Độc & Túi Dược", () =>
                {
                    Map1AEconomyHud.OpenPanel(MarketPanelKind.Ch2Alchemy, returnToActionMenu: true);
                }),
                ("Mua Thuốc Kháng & Trang Bị Rừng Sâu", () =>
                {
                    Map1AEconomyHud.OpenPanel(MarketPanelKind.Ch2Shop, returnToActionMenu: true);
                }),
                ("Bán Nguyên Liệu & Đồ Thừa", () =>
                {
                    Map1AEconomyHud.OpenPanel(MarketPanelKind.SellMarket, returnToActionMenu: true);
                }),
                ("Rời đi", () => { })
            };

            Map1AEconomyHud.OpenActionMenu(merchantName.ToUpperInvariant(), options);
        }

        private void OpenQuestOrChatDialogue()
        {
            QuestSystem qs = QuestSystem.Instance;
            PlayerProgressState stats = PlayerProgressState.Instance;
            Chapter2QuestDriver.Instance.SyncRetroactiveProgress();

            // 1. PRIORITY: Turn-in any completed Chapter 2 Side Quest first!
            if (qs.IsReadyToTurnIn(QuestSystem.QuestCh2SideMerchantHerbs))
            {
                ShowDialogue(
                    new[]
                    {
                        "Ôi chà, đúng loại Gai Độc Rừng Sâu và Bào Tử Sương Rỗng còn tươi nguyên nhựa!",
                        "Nhờ mẻ nguyên liệu này tôi có thể tinh luyện thêm hàng chục bình Thuốc Giải Độc Nhựa Sống cho lữ khách. Phần thưởng xứng đáng của cậu đây!"
                    },
                    primaryLabel: "Nhận thưởng (+200g · 2 Giải Độc · 1 Hổ Phách)",
                    onPrimary: () =>
                    {
                        stats.RemoveItem("mat_bramble_thorn", 3);
                        stats.RemoveItem("mat_void_spore", 3);
                        stats.AddGold(200);
                        stats.AddItem("con_antidote_sap", 2);
                        stats.AddItem("mat_living_amber", 1);
                        qs.CompleteQuestWithExp(QuestSystem.QuestCh2SideMerchantHerbs, 180);
                        SaveIfSlotExists(stats);
                        RefreshMarker();
                    });
                return;
            }

            if (qs.IsReadyToTurnIn(QuestSystem.QuestCh2SidePurgeWoods))
            {
                ShowDialogue(
                    new[]
                    {
                        "Cả đàn quái tha hóa lẫn 3 Rễ Neo Sương Rỗng đều bị cậu chặt đứt rồi ư? Không hổ danh người mang Thanh Kiếm Cổ!",
                        "Con đường xuyên Rừng Sâu đã bớt nguy hiểm hơn hẳn. Cầm lấy bình Linh Dược Kháng Độc & Lửa bí truyền này trước khi đối đầu Hộ Vệ Cổ Thụ nhé!"
                    },
                    primaryLabel: "Nhận thưởng (+260g · 1 Linh Dược Kháng)",
                    onPrimary: () =>
                    {
                        stats.AddGold(260);
                        stats.AddItem("con_elemental_ward_elixir", 1);
                        qs.CompleteQuestWithExp(QuestSystem.QuestCh2SidePurgeWoods, 240);
                        SaveIfSlotExists(stats);
                        RefreshMarker();
                    });
                return;
            }

            if (qs.IsReadyToTurnIn(QuestSystem.QuestCh2SideForgeLegacy))
            {
                ShowDialogue(
                    new[]
                    {
                        "Ánh sáng cộng hưởng phát ra từ trang bị của cậu thật tuyệt! Nguyên liệu Rừng Thì Thầm khi kết hợp đúng lửa sẽ hóa giải mọi độc khí và mạch sương.",
                        "Giữ lấy viên Hổ Phách Nhựa Sống này để rèn tiếp Kiếm Cổ +4 hoặc Hộ Phù Cổ Thụ sau khi thắng Boss nhé!"
                    },
                    primaryLabel: "Nhận thưởng (+220g · 1 Hổ Phách Nhựa Sống)",
                    onPrimary: () =>
                    {
                        stats.AddGold(220);
                        stats.AddItem("mat_living_amber", 1);
                        qs.CompleteQuestWithExp(QuestSystem.QuestCh2SideForgeLegacy, 200);
                        SaveIfSlotExists(stats);
                        RefreshMarker();
                    });
                return;
            }

            // 2. OFFER NEXT AVAILABLE CHAPTER 2 SIDE QUEST
            if (!qs.HasQuest(QuestSystem.QuestCh2SideMerchantHerbs))
            {
                ShowDialogue(
                    new[]
                    {
                        "Khà khà, khách quý từ Làng Mộc Khê tới tận Rừng Thì Thầm sao? Tôi là Mộc Hiên — thương nhân lang thang chuyên thu mua dược liệu rừng sâu.",
                        "Gai Độc quanh đây rất hiểm ác, nhưng Gai từ Kẻ Rình Rập và Bào Tử từ U Linh lại là nguyên liệu quý để nấu Thuốc Giải Độc Nhựa Sống.",
                        "Cậu giúp tôi gom 3 Gai Độc Rừng Sâu và 3 Bào Tử Sương Rỗng nhé? Đổi lại tôi tặng cậu Vàng, Thuốc Giải Độc và cả Hổ Phách Nhựa Sống!"
                    },
                    primaryLabel: "Nhận: Dược Liệu Của Lão Du Thương",
                    onPrimary: () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestCh2SideMerchantHerbs);
                        Chapter2QuestDriver.Instance.SyncRetroactiveProgress();
                        RefreshMarker();
                    });
                return;
            }

            if (!qs.HasQuest(QuestSystem.QuestCh2SidePurgeWoods))
            {
                ShowDialogue(
                    new[]
                    {
                        "Sâu bên trong Map 2B, đám Sương Rỗng mọc ra 3 Rễ Neo khổng lồ giam giữ Người Gác Rừng và khiến quái rừng điên loạn.",
                        "Nếu cậu hạ được 6 sinh vật tha hóa trong Rừng Thì Thầm và chặt đứt cả 3 Rễ Neo đó, tôi sẽ thưởng nóng 1 bình Linh Dược Kháng Độc & Lửa thượng hạng!"
                    },
                    primaryLabel: "Nhận: Thanh Trừng Sương Rỗng Rừng Sâu",
                    onPrimary: () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestCh2SidePurgeWoods);
                        Chapter2QuestDriver.Instance.SyncRetroactiveProgress();
                        RefreshMarker();
                    });
                return;
            }

            if (!qs.HasQuest(QuestSystem.QuestCh2SideForgeLegacy))
            {
                ShowDialogue(
                    new[]
                    {
                        "Thanh Kiếm Cổ trên tay cậu còn có thể rèn lên bậc +3 và +4 ngay trên chiếc đe lưu động của tôi đấy!",
                        "Thử nâng Kiếm Cổ lên +3 hoặc chế tạo một Phụ Kiện Kháng Độc/Lửa Chương 2 xem sao — làm xong quay lại nói với tôi, có thưởng thêm Hổ Phách cho cậu!"
                    },
                    primaryLabel: "Nhận: Lưỡi Kiếm Mộc Linh",
                    onPrimary: () =>
                    {
                        qs.AcceptQuest(QuestSystem.QuestCh2SideForgeLegacy);
                        Chapter2QuestDriver.Instance.SyncRetroactiveProgress();
                        RefreshMarker();
                    });
                return;
            }

            // 3. CONTEXTUAL HINT CHAT WHEN ALL QUESTS ACCEPTED / COMPLETED
            string[] chatLines;
            if (stats.IsBossDefeated(Chapter2Constants.Map2DBossId))
            {
                chatLines = new[]
                {
                    "Nắng đã xuyên qua tán Đại Cổ Thụ rồi! Cậu thực sự đã giải thoát cho Hộ Vệ Cổ Thụ!",
                    "Đừng quên mang Trái Tim Cổ Thụ và Mảnh Vỏ Cổ Thụ lại xe hàng của tôi để rèn Kiếm Cổ +4 và Hộ Phù Cổ Thụ miễn nhiễm toàn diện Độc & Lửa nhé!"
                };
            }
            else if (isMap2CForwardOutpost)
            {
                chatLines = new[]
                {
                    "Phía trước là Thánh Địa Cổ Thụ — nơi Hộ Vệ Cổ Thụ đang phát điên vì nỗi đau từ Ấn Rễ.",
                    "Mạch Sương Phun Trào trên cầu rễ và Mưa Bào Tử của Boss cực kỳ lợi hại. Nhớ thủ sẵn Thuốc Giải Độc Nhựa Sống, Linh Dược Kháng hoặc đeo Bùa Giải Độc trước khi bước vào!"
                };
            }
            else
            {
                chatLines = new[]
                {
                    "Mỗi lần hạ quái Chương 2 đều có cơ hội rơi Gai Độc, Bào Tử Sương Rỗng và Hổ Phách Nhựa Sống.",
                    "Cậu có thể mở Bản Đồ [M] chuyển sang tab CHƯƠNG 2 để xem vị trí các Lửa Trại và cả hai điểm dừng chân của tôi ở Map 2A & Map 2C!"
                };
            }

            ShowDialogue(chatLines, primaryLabel: null, onPrimary: null);
        }

        private void ShowDialogue(string[] lines, string primaryLabel, Action onPrimary)
        {
            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = merchantName,
                speakerTitle = merchantTitle,
                portraitSprite = idleFrame0,
                lines = lines,
                primaryActionLabel = primaryLabel,
                onPrimaryAction = onPrimary,
                secondaryActionLabel = string.IsNullOrEmpty(primaryLabel) ? null : "Để sau"
            });
        }

        private static bool HasAnyQuestReadyToTurnIn()
        {
            if (!QuestSystem.HasInstance) return false;
            QuestSystem qs = QuestSystem.Instance;
            return qs.IsReadyToTurnIn(QuestSystem.QuestCh2SideMerchantHerbs)
                || qs.IsReadyToTurnIn(QuestSystem.QuestCh2SidePurgeWoods)
                || qs.IsReadyToTurnIn(QuestSystem.QuestCh2SideForgeLegacy);
        }

        private static bool HasAnyQuestAvailableToAccept()
        {
            if (!QuestSystem.HasInstance) return false;
            QuestSystem qs = QuestSystem.Instance;
            return !qs.HasQuest(QuestSystem.QuestCh2SideMerchantHerbs)
                || !qs.HasQuest(QuestSystem.QuestCh2SidePurgeWoods)
                || !qs.HasQuest(QuestSystem.QuestCh2SideForgeLegacy);
        }

        private void EnsureOverheadMarker()
        {
            Transform existing = transform.Find("_MerchantQuestMarker");
            GameObject go = existing != null ? existing.gameObject : new GameObject("_MerchantQuestMarker");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.32f, 0f);
            go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            _markerTransform = go.transform;

            if (!go.TryGetComponent<SpriteRenderer>(out _markerSr))
                _markerSr = go.AddComponent<SpriteRenderer>();
            _markerSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _markerSr.sortingLayerName = "AtmosphereFX";
            _markerSr.sortingOrder = 45;
        }

        private void RefreshMarker()
        {
            if (_markerSr == null || _markerTransform == null) return;
            if (HasAnyQuestReadyToTurnIn())
            {
                _markerTransform.gameObject.SetActive(true);
                _markerSr.sprite = GetQuestionSprite();
                _markerSr.color = new Color(1.0f, 0.86f, 0.28f, 1f);
            }
            else if (HasAnyQuestAvailableToAccept())
            {
                _markerTransform.gameObject.SetActive(true);
                _markerSr.sprite = GetExclaimSprite();
                _markerSr.color = new Color(0.46f, 0.98f, 0.72f, 1f);
            }
            else
            {
                _markerTransform.gameObject.SetActive(true);
                _markerSr.sprite = GetPackSprite();
                _markerSr.color = new Color(0.96f, 0.84f, 0.50f, 0.92f);
            }
        }

        private static void SaveIfSlotExists(PlayerProgressState s)
        {
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.Save(s);
        }

        private static Sprite GetExclaimSprite()
        {
            if (_iconExclaim != null) return _iconExclaim;
            _iconExclaim = BuildMiniIconSprite(new[]
            {
                "....XXXX....",
                "...XYYYYX...",
                "...XYYYYX...",
                "...XYYYYX...",
                "...XYYYYX...",
                "....XYYX....",
                "....XYYX....",
                ".....XX.....",
                "....XYYX....",
                "....XYYX....",
                ".....XX.....",
                "............"
            }, "Ch2MerchExclaim");
            return _iconExclaim;
        }

        private static Sprite GetQuestionSprite()
        {
            if (_iconQuestion != null) return _iconQuestion;
            _iconQuestion = BuildMiniIconSprite(new[]
            {
                "...XXXXXX...",
                "..XYYYYYYX..",
                ".XYYXXXXYYX.",
                ".XYX....XYYX",
                "..X....XYYX.",
                "......XYYX..",
                ".....XYYX...",
                ".....XYYX...",
                "......XX....",
                ".....XYYX...",
                ".....XYYX...",
                "......XX...."
            }, "Ch2MerchQuestion");
            return _iconQuestion;
        }

        private static Sprite GetPackSprite()
        {
            if (_iconPack != null) return _iconPack;
            _iconPack = BuildMiniIconSprite(new[]
            {
                "....XXXX....",
                "...XYYYYX...",
                "..XXYYYYXX..",
                ".XYYYYYYYYX.",
                ".XYXXXXXXYX.",
                ".XYYYYYYYYX.",
                ".XYYYYYYYYX.",
                ".XYYYYYYYYX.",
                ".XYYYYYYYYX.",
                "..XXXXXXXX..",
                "............",
                "............"
            }, "Ch2MerchBag");
            return _iconPack;
        }

        private static Sprite BuildMiniIconSprite(string[] rows, string texName)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = texName
            };
            Color[] px = new Color[w * h];
            Color outline = new Color(0.10f, 0.06f, 0.05f, 0.96f);
            for (int r = 0; r < h; r++)
            {
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    char c = rows[r][x];
                    px[y * w + x] = c == 'Y' ? Color.white : (c == 'X' ? outline : Color.clear);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
        }
    }
}
