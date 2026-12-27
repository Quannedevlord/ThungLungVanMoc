using System;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;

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
        private enum MarkerState { None, AvailableMain, AvailableSide, InProgress, ReadyTurnIn }

        [SerializeField] private VillageNpcId npcId = VillageNpcId.Auto;
        [SerializeField] private float talkRadius = 1.65f;

        private static Sprite _iconExclaim;
        private static Sprite _iconQuestion;

        private VillageNpcId _resolvedId;
        private SpriteRenderer _visualSr;
        private Transform _visualTransform;
        private Vector3 _visualBaseScale = Vector3.one;
        private SpriteRenderer _markerSr;
        private Transform _markerTransform;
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
        }

        private void Awake()
        {
            ResolveNpcId();
            CacheVisualRenderer();
            _breathPhase = (transform.position.x * 0.73f + transform.position.y * 0.41f);
            EnsureMarkerRenderer();
        }

        private void OnEnable()
        {
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged += RefreshMarkerImmediate;
            if (PlayerProgressState.HasInstance) PlayerProgressState.Instance.OnSwordAcquired += RefreshMarkerImmediate;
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
            }
            RefreshMarkerImmediate();
        }

        private void OnDisable()
        {
            if (QuestSystem.HasInstance) QuestSystem.Instance.OnQuestsChanged -= RefreshMarkerImmediate;
            if (PlayerProgressState.HasInstance) PlayerProgressState.Instance.OnSwordAcquired -= RefreshMarkerImmediate;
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
            go.transform.localPosition = new Vector3(0f, 0.94f, 0f);
            _markerTransform = go.transform;

            _markerSr = go.GetComponent<SpriteRenderer>();
            if (_markerSr == null) _markerSr = go.AddComponent<SpriteRenderer>();
            _markerSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _markerSr.sortingLayerName = "AtmosphereFX";
            _markerSr.sortingOrder = 22;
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
            }
            else
            {
                _playerInRange = false;
            }

            // Gentle overhead bobbing for active quest marker
            MarkerState cur = EvaluateMarkerState();
            if (cur != _lastMarkerState)
            {
                ApplyMarkerVisual(cur);
            }
            if (_markerTransform != null && _markerTransform.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 4.2f + _breathPhase) * 0.045f;
                _markerTransform.localPosition = new Vector3(0f, 0.94f + bob, 0f);
            }
        }

        private void RefreshMarkerImmediate()
        {
            if (!Application.isPlaying) return;
            ApplyMarkerVisual(EvaluateMarkerState());
        }

        private MarkerState EvaluateMarkerState()
        {
            if (!QuestSystem.HasInstance) return MarkerState.None;
            QuestSystem qs = QuestSystem.Instance;
            bool hasSword = PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;

            switch (_resolvedId)
            {
                case VillageNpcId.ElderElen:
                    if (!qs.HasQuest(QuestSystem.QuestCh1Awakening))
                        return MarkerState.AvailableMain;
                    if (qs.IsQuestActive(QuestSystem.QuestCh1Awakening))
                        return qs.IsReadyToTurnIn(QuestSystem.QuestCh1Awakening) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    if (!qs.HasQuest(QuestSystem.QuestCh1TempleBoss))
                        return MarkerState.AvailableMain;
                    if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
                        return qs.IsReadyToTurnIn(QuestSystem.QuestCh1TempleBoss) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    return MarkerState.None;

                case VillageNpcId.GuardCaptain:
                    if (!hasSword) return MarkerState.None;
                    if (!qs.HasQuest(QuestSystem.QuestSideWolfHunt))
                        return MarkerState.AvailableSide;
                    if (qs.IsQuestActive(QuestSystem.QuestSideWolfHunt))
                        return qs.IsReadyToTurnIn(QuestSystem.QuestSideWolfHunt) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    return MarkerState.None;

                case VillageNpcId.Alchemist:
                    if (!hasSword) return MarkerState.None;
                    if (!qs.HasQuest(QuestSystem.QuestSideBlightSamples))
                        return MarkerState.AvailableSide;
                    if (qs.IsQuestActive(QuestSystem.QuestSideBlightSamples))
                        return qs.IsReadyToTurnIn(QuestSystem.QuestSideBlightSamples) ? MarkerState.ReadyTurnIn : MarkerState.InProgress;
                    return MarkerState.None;

                default:
                    return MarkerState.None;
            }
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
            switch (state)
            {
                case MarkerState.AvailableMain:
                    _markerSr.sprite = GetExclaimSprite();
                    _markerSr.color = new Color(1.0f, 0.86f, 0.24f, 1f);
                    _markerTransform.localScale = new Vector3(0.42f, 0.42f, 1f);
                    break;
                case MarkerState.AvailableSide:
                    _markerSr.sprite = GetExclaimSprite();
                    _markerSr.color = new Color(0.46f, 0.94f, 0.96f, 1f);
                    _markerTransform.localScale = new Vector3(0.38f, 0.38f, 1f);
                    break;
                case MarkerState.ReadyTurnIn:
                    _markerSr.sprite = GetQuestionSprite();
                    _markerSr.color = new Color(1.0f, 0.88f, 0.26f, 1f);
                    _markerTransform.localScale = new Vector3(0.44f, 0.44f, 1f);
                    break;
                case MarkerState.InProgress:
                    _markerSr.sprite = GetQuestionSprite();
                    _markerSr.color = new Color(0.76f, 0.78f, 0.84f, 0.86f);
                    _markerTransform.localScale = new Vector3(0.36f, 0.36f, 1f);
                    break;
            }
        }

        public bool CanInteract(ArenPlayerController player) =>
            !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !DialogueBoxHud.RecentlyClosed && !SaveSlotMenuHud.IsMenuOpen && !SaveSlotMenuHud.RecentlyClosed && !IntroCutsceneController.IsPlaying && !IntroCutsceneController.RecentlyFinished;

        public string GetInteractPrompt() => $"[E] Nói chuyện: {GetDisplayName()}";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            Chapter1QuestDriver.Instance.SyncRetroactiveProgress();
            DialogueSession session = BuildDialogueSession();
            DialogueBoxHud.Show(session);
        }

        private string GetDisplayName() => _resolvedId switch
        {
            VillageNpcId.ElderElen => "Trưởng làng Elen",
            VillageNpcId.Blacksmith => "Thợ rèn Bram",
            VillageNpcId.Innkeeper => "Chủ quán trọ Maren",
            VillageNpcId.Merchant => "Thương nhân Taro",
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
            VillageNpcId.Merchant => "Thương Nhân Lữ Hành",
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
            bool bossDefeated = stats.IsBossDefeated("boss_guardian_map1d");
            Sprite portrait = _visualSr != null ? _visualSr.sprite : null;

            switch (_resolvedId)
            {
                case VillageNpcId.ElderElen:
                    return BuildElderElenDialogue(qs, hasSword, bossDefeated, portrait);

                case VillageNpcId.GuardCaptain:
                    return BuildGuardCaptainDialogue(qs, hasSword, bossDefeated, portrait);

                case VillageNpcId.Alchemist:
                    return BuildAlchemistDialogue(qs, hasSword, bossDefeated, portrait);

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
                            "Ánh nắng quanh Cổng Đền đã trong trở lại... Cháu thực sự đã hạ gục Thủ Vệ Tha Hóa và thanh tẩy Đài Thờ Cổ bằng kiếm thuật thuần túy!",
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
                            ? "Cháu đã đánh bại Thủ Vệ Tha Hóa rồi! Nếu vẫn còn bỏ sót Túi hành trang hay Trang nhật ký của Mira ở Cổng Đền (Map 1C), hãy kiểm tra nốt để nắm rõ manh mối rồi về gặp ta nhé."
                            : "Hãy tiến lên Cổng Đền phía Bắc (Map 1C), tìm Túi hành trang rách cùng Trang nhật ký của Mira ngay quanh sân đá, sau đó bước lên Trận Đồ Dịch Chuyển để đối đầu Thủ Vệ Tha Hóa!"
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
                    "Phía Bắc ngôi làng là Cổng Đền dẫn tới Đài Thờ Cổ — nơi Thủ Vệ đá bảo vệ Mộc Khê xưa kia nay đã bị Sương Rỗng chiếm quyền kiểm soát.",
                    "Trinh sát từng thấy bóng dáng Mira đi qua sân Cổng Đền trước khi màn sương khép kín. Cháu hãy tiến lên Cổng Đền (Map 1C), tìm mọi dấu vết Mira để lại quanh sân đá.",
                    "Sau đó, hãy kích hoạt Trận Đồ Dịch Chuyển để tiến vào Đấu Trường và đánh bại Thủ Vệ Tha Hóa, khôi phục nguồn năng lượng cho Đài Thờ Cổ!"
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

        private DialogueSession BuildVillagerLoreDialogue(bool hasSword, bool bossDefeated, Sprite portrait)
        {
            string[] lines = _resolvedId switch
            {
                VillageNpcId.Blacksmith => bossDefeated
                    ? new[] { "Búa rèn của ta cả đời chưa thấy lưỡi thép nào bền và sắc như Thanh Kiếm Cổ trong tay cậu! Hạ được cả tượng đá Cổ Đền, quá đỉnh!" }
                    : hasSword
                        ? new[] { "Trời đất ơi... nhìn đường vân ánh lam trên thanh kiếm đó kìa! Thứ kim loại cổ này được rèn để dẫn thẳng năng lượng Ba Thánh Ấn đấy!" }
                        : new[] { "Khói lò rèn nay cũng chẳng ấm nổi cái lạnh của Sương Rỗng. Nếu cậu đi về phía Đông, nhớ ghé xem bệ đá Kiếm Tràng thử xem." },

                VillageNpcId.Innkeeper => bossDefeated
                    ? new[] { "Cả quán trọ đêm nay sẽ nâng cốc mừng Aren! Ai còn dám gọi cậu là 'kẻ vô ma lực' nữa chứ!" }
                    : hasSword
                        ? new[] { "Nghe đồn cậu rút được Thanh Kiếm Cổ rồi hả? Nhớ nghỉ chân bên Lửa Trại Checkpoint để hồi đầy máu và lưu hành trình trước khi lên Cổng Đền nhé!" }
                        : new[] { "Chào mừng về nhà, Aren! Suốt mấy tuần nay khách lữ hành chẳng dám qua thung lũng nữa vì Sương Rỗng dày đặc quá." },

                VillageNpcId.Merchant => bossDefeated
                    ? new[] { "Cổng Bắc hết sương mù rồi! Chuyến buôn sang Rừng Thì Thầm sắp tới chắc chắn sẽ rộn ràng trở lại." }
                    : hasSword
                        ? new[] { "Thanh kiếm cổ ấy là bảo vật vô giá của Thung Lũng Vân Mộc đấy! Cậu nên mở bảng Kỹ Năng [ESC] để nâng cấp kiếm chiêu trước khi đấu Boss." }
                        : new[] { "Thung lũng này xưa kia tôn sùng pháp sư nhất vùng, vậy mà khi Sương Rỗng tràn về, phép thuật lại chẳng giúp được bao nhiêu..." },

                VillageNpcId.GuardEast => bossDefeated
                    ? new[] { "Phía Đông giờ yên bình hơn hẳn. Cảm ơn cậu đã bảo vệ Làng Mộc Khê, kiếm sĩ!" }
                    : hasSword
                        ? new[] { "Cậu đã có Kiếm Cổ rồi thì có thể đi qua Cổng Bắc sang Cổng Đền (Map 1C) đấy! Trước đó nhớ thăm lại Trưởng làng Elen nhé." }
                        : new[] { "Qua cây cầu đá này là tới Kiếm Tràng (Map 1B). Gần đây Slime Rừng và Sói Tha Hóa xuất hiện bất ngờ trong màn sương, đi cẩn thận đấy!" },

                VillageNpcId.RangerScout => bossDefeated
                    ? new[] { "Từ đài quan sát ta thấy luồng sáng xanh bừng lên ở Đấu Trường! Chị Mira hẳn đã tiến sâu vào Rừng Thì Thầm rồi." }
                    : hasSword
                        ? new[] { "Ta từng thấy chị Mira đi dọc bờ đá hướng về Cổng Đền phía Bắc. Quanh sân đá có lẽ vẫn còn dấu vết hành trang của chị ấy." }
                        : new[] { "Đám quái vật bây giờ toàn chui ra từ vết nứt Sương Rỗng chứ không cố định một chỗ đâu. Đừng chủ quan khi ra ngoài bìa rừng!" },

                VillageNpcId.Farmer => bossDefeated
                    ? new[] { "Hôm nay nắng ấm dịu mắt quá! Ruộng rau bậc thang của ta cuối cùng cũng không bị sương độc táp lá nữa." }
                    : hasSword
                        ? new[] { "Ồ, cậu cầm thanh kiếm gia truyền thật kìa! Chúc cậu sớm tìm được chị Mira bình an trở về nhé." }
                        : new[] { "Nước hồ vẫn trong nhưng đất bìa rừng cứ bạc màu dần. Mong Trưởng làng Elen sớm tìm ra cách đẩy lùi Sương Rỗng." },

                _ => bossDefeated
                    ? new[] { "Trước kia dân làng hay xì xào chuyện cậu không có ma lực... Thật xấu hổ quá. Cảm ơn cậu đã cứu cả Mộc Khê, Aren!" }
                    : hasSword
                        ? new[] { "Nghe nói một người không có ma lực lại rút được Thanh Kiếm Cổ... Thật không thể tin nổi, đúng là phép màu!" }
                        : new[] { "Chị Mira là thiên tài phép thuật của cả làng mà đi một tháng chưa thấy tin tức... Ai cũng lo lắm." }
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
            if (!Application.isPlaying || !_playerInRange || EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || IntroCutsceneController.IsPlaying) return;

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
                    "....XXXXXXXX....",
                    "...XOOOOOOOOX...",
                    "..XOOXXXXXXOOX..",
                    "..XOOX....XOOX..",
                    "..XOOX....XOOX..",
                    "...XX....XOOX...",
                    "........XOOX....",
                    ".......XOOX.....",
                    "......XOOX......",
                    "......XOOX......",
                    "......XOOX......",
                    "......XXXX......",
                    "................",
                    "......XXXX......",
                    ".....XOOOOX.....",
                    ".....XOOOOX.....",
                    "......XXXX......",
                    "................",
                    "................",
                    "................",
                }
                : new[]
                {
                    ".....XXXXXX.....",
                    "....XOOOOOOX....",
                    "....XOOOOOOX....",
                    "....XOOOOOOX....",
                    "....XOOOOOOX....",
                    ".....XOOOOX.....",
                    ".....XOOOOX.....",
                    ".....XOOOOX.....",
                    ".....XOOOOX.....",
                    "......XOOX......",
                    "......XOOX......",
                    "......XXXX......",
                    "................",
                    ".....XXXXXX.....",
                    "....XOOOOOOX....",
                    "....XOOOOOOX....",
                    ".....XXXXXX.....",
                    "................",
                    "................",
                    "................",
                };

            Color darkRim = new Color(0.10f, 0.06f, 0.04f, 1f);
            Color fill = Color.white;

            for (int row = 0; row < h; row++)
            {
                string line = pattern[h - 1 - row];
                for (int col = 0; col < w; col++)
                {
                    char ch = line[col];
                    cols[row * w + col] = ch == 'X' ? darkRim : (ch == 'O' ? fill : Color.clear);
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
        }
    }
}
