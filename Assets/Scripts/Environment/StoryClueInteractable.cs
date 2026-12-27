using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum StoryClueKind
    {
        MiraBackpack = 0,
        MiraJournalPage = 1,
        VillageNoticeBoard = 2
    }

    /// <summary>
    /// Interactive environmental storytelling clues (Mira's torn backpack &amp; first journal page on Map 1C,
    /// plus Village Notice Board on Map 1A). Shows a crisp floating sparkle indicator when tied to an active quest!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryClueInteractable : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private StoryClueKind clueKind = StoryClueKind.MiraBackpack;
        [SerializeField] private SpriteRenderer linkedPropRenderer;
        [SerializeField] private float interactRadius = 1.65f;

        private bool _playerInRange;
        private Transform _beaconTf;
        private SpriteRenderer _beaconSr;
        private GUIStyle _promptStyle;

        public void Configure(StoryClueKind kind, SpriteRenderer propRenderer = null)
        {
            clueKind = kind;
            linkedPropRenderer = propRenderer;
        }

        private void Awake()
        {
            EnsureSparkleBeacon();
        }

        private void EnsureSparkleBeacon()
        {
            if (clueKind == StoryClueKind.VillageNoticeBoard) return;
            Transform existing = transform.Find("_ClueSparkle");
            GameObject go = existing != null ? existing.gameObject : new GameObject("_ClueSparkle");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            _beaconTf = go.transform;

            _beaconSr = go.GetComponent<SpriteRenderer>();
            if (_beaconSr == null) _beaconSr = go.AddComponent<SpriteRenderer>();
            _beaconSr.sprite = EnemyVfxFactory.PixelDotSprite;
            _beaconSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _beaconSr.sortingLayerName = "AtmosphereFX";
            _beaconSr.sortingOrder = 18;
            _beaconSr.color = new Color(1.0f, 0.90f, 0.45f, 0.92f);
            go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            ArenPlayerController player = ArenPlayerController.Instance;
            _playerInRange = player != null && !player.IsDead &&
                             Vector2.Distance(player.transform.position, transform.position) <= interactRadius;

            if (_beaconTf != null && _beaconSr != null)
            {
                bool showBeacon = ShouldShowQuestBeacon();
                if (_beaconTf.gameObject.activeSelf != showBeacon)
                    _beaconTf.gameObject.SetActive(showBeacon);
                if (showBeacon)
                {
                    float pulse = 0.75f + Mathf.Sin(Time.time * 4.5f) * 0.25f;
                    _beaconTf.localPosition = new Vector3(0f, 0.68f + Mathf.Sin(Time.time * 3.2f) * 0.08f, 0f);
                    _beaconTf.localScale = new Vector3(pulse * 0.95f, pulse * 0.95f, 1f);
                }
            }
        }

        private bool ShouldShowQuestBeacon()
        {
            if (!QuestSystem.HasInstance) return false;
            QuestEntryData q = QuestSystem.Instance.GetQuest(QuestSystem.QuestCh1TempleBoss);
            if (q == null || q.isCompleted) return false;
            int idx = clueKind == StoryClueKind.MiraBackpack ? 1 : 2;
            return idx < q.objectives.Count && !q.objectives[idx].completed;
        }

        public bool CanInteract(ArenPlayerController player) =>
            !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !DialogueBoxHud.RecentlyClosed && !SaveSlotMenuHud.IsMenuOpen && !SaveSlotMenuHud.RecentlyClosed && !IntroCutsceneController.IsPlaying && !IntroCutsceneController.RecentlyFinished;

        public string GetInteractPrompt() => clueKind switch
        {
            StoryClueKind.MiraBackpack => "[E] Kiểm tra Túi hành trang của Mira",
            StoryClueKind.MiraJournalPage => "[E] Đọc Trang nhật ký của Mira",
            _ => "[E] Đọc Bảng Thông Báo Làng"
        };

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;

            Sprite portrait = linkedPropRenderer != null ? linkedPropRenderer.sprite : null;
            if (clueKind == StoryClueKind.MiraBackpack)
            {
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = "Túi Hành Trang Rách Của Mira",
                    speakerTitle = "Manh Mối Tại Cổng Đền (Chương 1)",
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Một chiếc túi hành trang pháp sư đã rách toạc bởi vết móng vuốt của sinh vật tha hóa... Bên trong là chiếc khăn thêu hoa văn quen thuộc của chị Mira và vài lọ thanh tâm dược vỡ nát.",
                        "Chị ấy chắc chắn đã chiến đấu mở đường qua sân Cổng Đền này! Có vẻ vẫn còn một trang giấy rơi ngay gần bên cạnh."
                    },
                    onClosed = () => Chapter1QuestDriver.NotifyStoryClueInspected(Chapter1QuestDriver.ClueMiraBackpack)
                });
            }
            else if (clueKind == StoryClueKind.MiraJournalPage)
            {
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = "Trang Nhật Ký Đầu Tiên Của Mira",
                    speakerTitle = "Ghi Chép Điều Tra Đại Phong Ấn",
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "\"Ngày thứ 12... Đại Phong Ấn của đại pháp sư Edran thực sự đã rạn nứt. Nguồn sống của cả Thung Lũng Vân Mộc đang cạn kiệt dần từ gốc rễ sâu bên trong Rừng Thì Thầm.\"",
                        "\"Đài Thờ Cổ nơi đây đã bị Thủ Vệ Tha Hóa chiếm giữ, ma lực của ta bị Sương Rỗng quấy nhiễu dữ dội. Ta buộc phải men theo đường rừng để tiến sâu hơn... Aren, nếu em đọc được những dòng này, đừng coi thường bản thân mình.\""
                    },
                    onClosed = () => Chapter1QuestDriver.NotifyStoryClueInspected(Chapter1QuestDriver.ClueMiraJournal)
                });
            }
            else
            {
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = "Bảng Thông Báo Làng Mộc Khê",
                    speakerTitle = "Cáo Thị Khẩn Cấp Của Làng",
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "— CÁO THỊ LÀNG MỘC KHÊ —\nMàn Sương Rỗng đang lan sát Cổng Bắc và bìa rừng phía Đông. Cư dân tuyệt đối không tự ý vượt qua Kiếm Tràng hay tiến gần Đài Thờ Cổ.",
                        "Mọi tình nguyện viên và người nắm tin tức về pháp sư Mira xin gặp ngay Trưởng làng Elen tại khu vực Quảng Trường Đài Phun Nước!"
                    }
                });
            }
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
            float w = Mathf.Clamp(label.Length * 9.5f + 36f, 230f, 380f);
            float h = 34f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, h), label, _promptStyle);
        }
    }
}
