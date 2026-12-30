using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ThungLungVanMoc.Systems
{
    public enum MarketStallType
    {
        Food = 0,     // Stall_Armory_E (Blue top-left) — Ẩm Thực
        Potions = 1,  // Stall_Market_Green_E (Green bottom-left) — Dược Phẩm
        Relics = 2,   // Stall_Apothecary_E (Purple top-right) — Cổ Vật & Tinh Thể
        Sell = 3      // Stall_Market_Red_E (Red bottom-right) — Tạp Hóa & Thu Mua
    }

    /// <summary>
    /// Interactive East Market Stall controller for Map 1A:
    /// Supports both [E] proximity interaction AND direct Left-Click on the stall collider when Aren is nearby.
    /// Zero map clutter; hides prompt cleanly during any modal, dialogue, or cutscene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1AMarketStallInteractable : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private MarketStallType stallType = MarketStallType.Food;
        [SerializeField] private float interactRadius = 2.05f;

        private Collider2D _col;
        private bool _playerInRange;
        private GUIStyle _promptStyle;

        public void Configure(MarketStallType type)
        {
            stallType = type;
        }

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null) Map1AEconomyHud.RegisterWorldShopCollider(_col);
        }

        private void OnDestroy()
        {
            if (_col != null) Map1AEconomyHud.UnregisterWorldShopCollider(_col);
        }

        public bool CanInteract(ArenPlayerController player) =>
            !EscMenuHud.IsMenuOpen &&
            !DialogueBoxHud.IsDialogueOpen && !DialogueBoxHud.RecentlyClosed &&
            !SaveSlotMenuHud.IsMenuOpen && !SaveSlotMenuHud.RecentlyClosed &&
            !Map1AEconomyHud.IsOpen && !Map1AEconomyHud.RecentlyClosed &&
            !IntroCutsceneController.IsPlaying && !IntroCutsceneController.RecentlyFinished;

        public string GetInteractPrompt() => stallType switch
        {
            MarketStallType.Food => "[E] Ẩm Thực",
            MarketStallType.Potions => "[E] Dược Phẩm",
            MarketStallType.Relics => "[E] Cổ Vật & Tinh Thể",
            _ => "[E] Thu Mua Đồ"
        };

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            OpenStallPanel();
        }

        private void OpenStallPanel()
        {
            MarketPanelKind kind = stallType switch
            {
                MarketStallType.Food => MarketPanelKind.BuyFood,
                MarketStallType.Potions => MarketPanelKind.BuyPotions,
                MarketStallType.Relics => MarketPanelKind.BuyRelics,
                _ => MarketPanelKind.SellMarket
            };
            Map1AEconomyHud.OpenPanel(kind, returnToActionMenu: false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p == null || p.IsDead)
            {
                _playerInRange = false;
                return;
            }

            float dist = Vector2.Distance(p.transform.position, transform.position);
            _playerInRange = dist <= interactRadius;

            if (_playerInRange && CanInteract(p))
            {
                Mouse mouse = Mouse.current;
                Camera cam = Camera.main;
                if (mouse != null && cam != null && mouse.leftButton.wasPressedThisFrame)
                {
                    if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    {
                        Vector3 wp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                        Vector2 pt = new Vector2(wp.x, wp.y);
                        bool hitStall = (_col != null && _col.OverlapPoint(pt))
                                        || (Mathf.Abs(pt.x - transform.position.x) <= 0.96f
                                            && pt.y >= transform.position.y - 0.10f
                                            && pt.y <= transform.position.y + 1.55f);
                        if (hitStall)
                        {
                            OpenStallPanel();
                        }
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || !CanInteract(ArenPlayerController.Instance)) return;

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(transform.position + new Vector3(0f, 1.48f, 0f));
            if (sp.z < 0f) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.98f, 0.94f, 0.78f, 1f);
            }

            string label = GetInteractPrompt();
            float w = Mathf.Max(148f, label.Length * 8.2f + 22f);
            float h = 26f;
            GUI.Box(new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h, w, h), label, _promptStyle);
        }
    }
}
