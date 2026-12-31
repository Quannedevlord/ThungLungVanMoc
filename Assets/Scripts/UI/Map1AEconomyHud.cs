using System;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    public enum MarketPanelKind
    {
        None = 0,
        ActionMenu = 1,
        Forge = 2,
        Alchemy = 3,
        BuyFood = 4,
        BuyPotions = 5,
        BuyRelics = 6,
        SellMarket = 7,
        Ch2Forge = 8,
        Ch2Alchemy = 9,
        Ch2Shop = 10
    }

    public sealed class ShopOfferDef
    {
        public string itemId;
        public int goldCost;
        public int maxOwned; // 0 = unlimited (capped by stack)
        public string tagNote;
        public List<RecipeIngredient> ingredients;
        public bool isLockedTeaser;
        public string teaserTitle;
        public string teaserNote;
    }

    /// <summary>
    /// Cozy crafted wood-and-parchment Map 1A Economy &amp; NPC Action Menu UI
    /// matching Túi Đồ, Thẻ Nhân Vật, and NHẬT KÝ NHIỆM VỤ:
    /// - Warm walnut outer frame + thin antique-gold inner trim + drop shadow + Header Plate + Gold Pill + [×]
    /// - Framed recessed square icon slots tinted by rarity + alternating warm rows + hairline dividers
    /// - Compact ingredient pills (sage-green met / muted coral short) + aligned Gold price &amp; tactile buttons
    /// - Lightweight unscaled fade/scale-in (never blocks clicks), GraphicRaycaster, single InputSystemUIInputModule,
    ///   raycastTarget=false on all decorative elements, guaranteed Time.timeScale = 1f restore.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1AEconomyHud : MonoBehaviour
    {
        private sealed class HoverDiamondHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Image diamondImg;
            public Color normalCol;
            public Color hoverCol;
            public void OnPointerEnter(PointerEventData eventData) { if (diamondImg != null) diamondImg.color = hoverCol; }
            public void OnPointerExit(PointerEventData eventData) { if (diamondImg != null) diamondImg.color = normalCol; }
        }

        private sealed class HoverForgeCardHandler : MonoBehaviour, IPointerEnterHandler
        {
            public Action onHover;
            public void OnPointerEnter(PointerEventData eventData) => onHover?.Invoke();
        }

        private sealed class ForgeSparkUiParticle
        {
            public RectTransform rt;
            public Image img;
            public Vector2 vel;
            public float life;
            public float maxLife;
        }

        private static Map1AEconomyHud _instance;
        private static float _lastClosedUnscaled = -10f;
        private static readonly List<Collider2D> _worldShopColliders = new List<Collider2D>();

        public static bool IsOpen => _instance != null && (_instance._currentPanel != MarketPanelKind.None || _instance._innRestRoutine != null);
        public static bool RecentlyClosed => (Time.unscaledTime - _lastClosedUnscaled) < 0.28f;

        private UiThemeConfig _theme;
        private Canvas _canvas;
        private GameObject _overlayRoot;

        private GameObject _actionMenuRoot;
        private CanvasGroup _actionMenuGroup;
        private RectTransform _actionMenuRt;
        private Text _actionMenuTitle;
        private Text _actionMenuGreeting;
        private Transform _actionButtonContainer;

        private GameObject _shopPanelRoot;
        private CanvasGroup _shopPanelGroup;
        private RectTransform _shopPanelRt;
        private Text _shopTitleTxt;
        private Text _shopSubtitleTxt;
        private Image _shopCoinImg;
        private Text _shopGoldTxt;
        private RectTransform _shopScrollRt;
        private ScrollRect _shopScrollRect;
        private RectTransform _shopScrollViewport;
        private RectTransform _shopScrollContent;
        private GameObject _shopScrollFadeBottom;
        private int _pendingScrollResetFrames;

        // Clint-style simplified Forge bottom preview strip + spark burst layer
        private GameObject _forgeTooltipRoot;
        private Text _forgeTooltipTitleTxt;
        private Text _forgeTooltipDescTxt;
        private Text _forgeBramReplyTxt;
        private Transform _forgeTooltipPillContainer;
        private Transform _forgeSparkLayer;
        private readonly List<ForgeSparkUiParticle> _forgeSparks = new List<ForgeSparkUiParticle>();
        private string _selectedForgeKey = string.Empty;
        private string _lastBramReply = "Chọn một món để xem nguyên liệu, nhấn thẳng để rèn ngay.";

        // Cozy Inn Rest sunrise micro-cutscene + Forge +2 Masterwork reveal overlay
        private Image _innFadeOverlay;
        private Text _innSubtitleTxt;
        private Image _innSunriseWash;
        private Coroutine _innRestRoutine;

        private GameObject _masterworkBannerRoot;
        private CanvasGroup _masterworkBannerCg;
        private Text _masterworkTitleTxt;
        private Text _masterworkSubTxt;
        private Coroutine _masterworkRoutine;

        private GameObject _confirmRoot;
        private Text _confirmTitleTxt;
        private Text _confirmBodyTxt;
        private Button _confirmOkBtn;
        private Button _confirmCancelBtn;
        private Action _pendingConfirmAction;

        private MarketPanelKind _currentPanel = MarketPanelKind.None;
        private MarketPanelKind _returnPanelOnEsc = MarketPanelKind.None;
        private string _activeActionTitle;
        private List<(string label, Action callback)> _activeActionEntries;
        private float _openedAtUnscaled;
        private float _animProgress = 1f;
        private CanvasGroup _animGroup;
        private RectTransform _animRt;

        private AudioSource _sfxSource;
        private AudioClip _anvilClip;
        private AudioClip _coinClip;
        private AudioClip _craftClip;
        private AudioClip _pouchClip;
        private AudioClip _morningChimeClip;
        private float _lastEconSfxUnscaled = -10f;
        private Sprite _whiteSprite;
        private Sprite _sprWalnutFrame;
        private Sprite _sprSlotFrame;
        private Sprite _sprButtonFrame;
        private Sprite _sprParchmentPlate;
        private Sprite _sprPouchIcon;
        private Sprite _sprSwordIcon;
        private Sprite _sprBottomFade;
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        private static readonly Color ColWalnutDeep = new Color(0.16f, 0.10f, 0.06f, 0.98f);
        private static readonly Color ColWalnutBacking = new Color(0.173f, 0.118f, 0.078f, 1.00f); // #2C1E14
        private static readonly Color ColRowEven = new Color(0.24f, 0.16f, 0.10f, 0.96f);
        private static readonly Color ColRowOdd = new Color(0.20f, 0.13f, 0.08f, 0.96f);
        private static readonly Color ColCream = new Color(0.96f, 0.91f, 0.80f, 1.00f);
        private static readonly Color ColEffectTxt = new Color(0.937f, 0.886f, 0.796f, 1.00f); // #EFE2CB
        private static readonly Color ColSubtitleTxt = new Color(0.863f, 0.796f, 0.690f, 1.00f); // #DCCBB0
        private static readonly Color ColFooterTxt = new Color(0.796f, 0.725f, 0.612f, 1.00f); // #CBB99C
        private static readonly Color ColInk = new Color(0.22f, 0.14f, 0.08f, 1.00f);
        private static readonly Color ColGreetingInk = new Color(0.239f, 0.165f, 0.102f, 1.00f); // #3D2A1A
        private static readonly Color ColGold = new Color(0.969f, 0.851f, 0.494f, 1.00f); // #F7D97E
        private static readonly Color ColGoldTrim = new Color(0.84f, 0.66f, 0.34f, 0.95f);
        private static readonly Color ColMuted = new Color(0.80f, 0.73f, 0.62f, 1.00f);
        private static readonly Color ColFullBtnBg = new Color(0.42f, 0.31f, 0.13f, 0.92f);
        private static readonly Color ColMetBg = new Color(0.15f, 0.29f, 0.18f, 0.96f);
        private static readonly Color ColMetBorder = new Color(0.44f, 0.80f, 0.56f, 0.92f);
        private static readonly Color ColMetTxt = new Color(0.651f, 0.878f, 0.706f, 1.00f); // #A6E0B4
        private static readonly Color ColShortBg = new Color(0.36f, 0.14f, 0.14f, 0.96f);
        private static readonly Color ColShortBorder = new Color(0.86f, 0.44f, 0.44f, 0.92f);
        private static readonly Color ColShortTxt = new Color(1.00f, 0.690f, 0.651f, 1.00f); // #FFB0A6

        private static readonly ShopOfferDef[] AlchemyRecipes =
        {
            new ShopOfferDef
            {
                itemId = "con_hp_potion_1", goldCost = 15,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_slime_gel", 2) }
            },
            new ShopOfferDef
            {
                itemId = "con_stamina_potion_1", goldCost = 12,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_slime_gel", 1), new RecipeIngredient("mat_wolf_fang", 1) }
            },
            new ShopOfferDef
            {
                itemId = "con_atk_tonic", goldCost = 30,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_mist_gel", 1), new RecipeIngredient("mat_crystal_shard", 1) }
            },
            new ShopOfferDef
            {
                itemId = "con_ward_tonic", goldCost = 30,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_mist_gel", 1), new RecipeIngredient("mat_wolf_fang", 1) }
            }
        };

        // Chapter 2 Wandering Merchant ("Lão Du Thương Mộc Hiên") Field Alchemy & Caravan Supply Offers
        private static readonly ShopOfferDef[] Ch2AlchemyRecipes =
        {
            new ShopOfferDef
            {
                itemId = "con_antidote_sap", goldCost = 25,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_bramble_thorn", 2) }
            },
            new ShopOfferDef
            {
                itemId = "con_elemental_ward_elixir", goldCost = 50,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_bramble_thorn", 2), new RecipeIngredient("mat_void_spore", 2), new RecipeIngredient("mat_living_amber", 1) }
            },
            new ShopOfferDef
            {
                itemId = "con_hp_potion_1", goldCost = 18,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_bramble_thorn", 1) }
            },
            new ShopOfferDef
            {
                itemId = "con_stamina_potion_1", goldCost = 15,
                ingredients = new List<RecipeIngredient> { new RecipeIngredient("mat_void_spore", 1) }
            }
        };

        private static readonly ShopOfferDef[] Ch2ShopOffers =
        {
            new ShopOfferDef { itemId = "con_antidote_sap", goldCost = 55, tagNote = "Giải Độc + Miễn Nhiễm 25s" },
            new ShopOfferDef { itemId = "con_elemental_ward_elixir", goldCost = 95, tagNote = "Kháng Độc & Lửa 35s" },
            new ShopOfferDef { itemId = "con_hp_potion_1", goldCost = 35 },
            new ShopOfferDef { itemId = "con_stamina_potion_1", goldCost = 25 },
            new ShopOfferDef { itemId = "acc_antidote_talisman", goldCost = 210, maxOwned = 1, tagNote = "Tối đa 1 · Miễn Nhiễm Độc" },
            new ShopOfferDef { itemId = "acc_ember_ward_ring", goldCost = 260, maxOwned = 1, tagNote = "Tối đa 1 · Miễn Nhiễm Lửa" }
        };

        // Zero duplicate duration/CD text — stats come strictly once from ItemDefinitionSO.BuildCompactEffectText()!
        private static readonly ShopOfferDef[] FoodOffers =
        {
            new ShopOfferDef { itemId = "con_village_bread", goldCost = 18, tagNote = "Chỉ ăn ngoài giao tranh" },
            new ShopOfferDef { itemId = "con_moc_khe_tea", goldCost = 30, tagNote = "Không gắn ô nhanh [1]" }
        };

        private static readonly ShopOfferDef[] PotionOffers =
        {
            new ShopOfferDef { itemId = "con_hp_potion_1", goldCost = 35 },
            new ShopOfferDef { itemId = "con_stamina_potion_1", goldCost = 25 },
            new ShopOfferDef { itemId = "con_atk_tonic", goldCost = 60 },
            new ShopOfferDef { itemId = "con_ward_tonic", goldCost = 60 }
        };

        private static readonly ShopOfferDef[] RelicOffers =
        {
            new ShopOfferDef { itemId = "acc_moc_khe_charm", goldCost = 110, maxOwned = 1, tagNote = "Tối đa 1 · Bùa hộ thân" },
            new ShopOfferDef { itemId = "acc_crystal_ring", goldCost = 160, maxOwned = 2, tagNote = "Tối đa 2 · Nhẫn công kích" },
            new ShopOfferDef
            {
                isLockedTeaser = true,
                teaserTitle = "Trang Bị & Dược Phẩm Chương 2",
                teaserNote = "Tìm Lão Du Thương Mộc Hiên trong Rừng Thì Thầm (Map 2A & 2C)"
            }
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _lastClosedUnscaled = -10f;
            _worldShopColliders.Clear();
        }

        public static void RegisterWorldShopCollider(Collider2D col)
        {
            if (col != null && !_worldShopColliders.Contains(col))
                _worldShopColliders.Add(col);
        }

        public static void UnregisterWorldShopCollider(Collider2D col)
        {
            if (col != null) _worldShopColliders.Remove(col);
        }

        public static bool IsPointerOverNearbyWorldShop()
        {
            Mouse m = Mouse.current;
            Camera cam = Camera.main;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (m == null || cam == null || p == null) return false;
            Vector3 wp = cam.ScreenToWorldPoint(m.position.ReadValue());
            Vector2 pt = new Vector2(wp.x, wp.y);
            for (int i = _worldShopColliders.Count - 1; i >= 0; i--)
            {
                Collider2D col = _worldShopColliders[i];
                if (col == null || !col.gameObject.activeInHierarchy)
                {
                    _worldShopColliders.RemoveAt(i);
                    continue;
                }
                Vector2 center = (Vector2)col.transform.position;
                bool hit = col.OverlapPoint(pt) || (Mathf.Abs(pt.x - center.x) <= 0.96f && pt.y >= center.y - 0.10f && pt.y <= center.y + 1.55f);
                if (Vector2.Distance(p.transform.position, center) <= 2.65f && hit)
                    return true;
            }
            return false;
        }

        public static void EnsureExists()
        {
            if (_instance != null) return;
            Map1AEconomyHud existing = FindFirstObjectByType<Map1AEconomyHud>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }
            GameObject go = new GameObject("[Map1AEconomyHud]");
            _instance = go.AddComponent<Map1AEconomyHud>();
            DontDestroyOnLoad(go);
        }

        public static void OpenActionMenu(string npcTitle, List<(string label, Action callback)> options)
        {
            EnsureExists();
            if (_instance == null) return;
            _instance.OpenActionMenuInternal(npcTitle, options);
        }

        public static void OpenPanel(MarketPanelKind kind, bool returnToActionMenu = false)
        {
            EnsureExists();
            if (_instance == null) return;
            _instance.OpenPanelInternal(kind, returnToActionMenu ? MarketPanelKind.ActionMenu : MarketPanelKind.None);
        }

        public static void TryInnRest(int goldCost = 15)
        {
            EnsureExists();
            if (_instance == null) return;
            _instance.TryInnRestInternal(goldCost);
        }

        public static void CloseAll()
        {
            if (_instance != null) _instance.CloseAllInternal(playSfx: false);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            if (transform.parent != null) transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
            BuildUiIfNeeded();
            BuildAudioClips();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            if (_currentPanel != MarketPanelKind.None)
                CloseAllInternal(playSfx: false);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_innRestRoutine != null)
            {
                StopCoroutine(_innRestRoutine);
                _innRestRoutine = null;
                ArenPlayerController pRest = ArenPlayerController.Instance;
                if (pRest != null)
                {
                    pRest.ExternalMovementAndRollLocked = false;
                    pRest.ExternalAttackLocked = false;
                }
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.ClearBgmDuckImmediate();
            }
            if (_masterworkRoutine != null)
            {
                StopCoroutine(_masterworkRoutine);
                _masterworkRoutine = null;
                CameraFollow2D camF = FindFirstObjectByType<CameraFollow2D>();
                if (camF != null) camF.SnapEndCinematicOverride();
            }
            if (_currentPanel != MarketPanelKind.None)
            {
                Time.timeScale = 1f;
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null) p.ExternalMovementAndRollLocked = false;
                _currentPanel = MarketPanelKind.None;
            }
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                Sprite sp = _ownedSprites[i];
                if (sp == null) continue;
                if (sp.texture != null) Destroy(sp.texture);
                Destroy(sp);
            }
            _ownedSprites.Clear();
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_innRestRoutine != null)
            {
                StopCoroutine(_innRestRoutine);
                _innRestRoutine = null;
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null)
                {
                    p.ExternalMovementAndRollLocked = false;
                    p.ExternalAttackLocked = false;
                }
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.ClearBgmDuckImmediate();
            }
            if (_masterworkRoutine != null)
            {
                StopCoroutine(_masterworkRoutine);
                _masterworkRoutine = null;
                CameraFollow2D camF = FindFirstObjectByType<CameraFollow2D>();
                if (camF != null) camF.SnapEndCinematicOverride();
            }
            if (_innFadeOverlay != null)
            {
                _innFadeOverlay.gameObject.SetActive(false);
                _innFadeOverlay.raycastTarget = false;
            }
            if (_innSunriseWash != null) _innSunriseWash.gameObject.SetActive(false);
            if (_masterworkBannerRoot != null) _masterworkBannerRoot.SetActive(false);
            if (_currentPanel != MarketPanelKind.None) CloseAllInternal(playSfx: false);
        }

        private void Update()
        {
            UpdateForgeSparks();
            if (_currentPanel == MarketPanelKind.None) return;

            // Subtle non-blocking unscaled fade/scale-in
            if (_animProgress < 1f && _animGroup != null && _animRt != null)
            {
                _animProgress = Mathf.MoveTowards(_animProgress, 1f, Time.unscaledDeltaTime * 8.5f);
                float ease = 1f - (1f - _animProgress) * (1f - _animProgress);
                _animGroup.alpha = ease;
                float s = Mathf.Lerp(0.96f, 1.0f, ease);
                _animRt.localScale = new Vector3(s, s, 1f);
            }

            // Guarantee scroll starts pinned at the very top after ContentSizeFitter finishes layout
            if (_pendingScrollResetFrames > 0 && _shopScrollRect != null && _shopPanelRoot != null && _shopPanelRoot.activeSelf)
            {
                _pendingScrollResetFrames--;
                Canvas.ForceUpdateCanvases();
                if (_shopScrollContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_shopScrollContent);
                _shopScrollRect.verticalNormalizedPosition = 1f;
            }
            UpdateScrollFadeCue();

            if ((Time.unscaledTime - _openedAtUnscaled) < 0.25f) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_confirmRoot != null && _confirmRoot.activeSelf)
                {
                    CloseConfirmModal();
                    PlayUi(UiSfxId.Click);
                }
                else if (_currentPanel != MarketPanelKind.ActionMenu && _returnPanelOnEsc == MarketPanelKind.ActionMenu && _activeActionEntries != null)
                {
                    PlayUi(UiSfxId.Click);
                    OpenActionMenuInternal(_activeActionTitle, _activeActionEntries);
                }
                else
                {
                    CloseAllInternal(playSfx: true);
                }
            }
        }

        private void StartPanelIntroAnim(CanvasGroup grp, RectTransform rt)
        {
            _animGroup = grp;
            _animRt = rt;
            _animProgress = 0.0f;
            if (grp != null) grp.alpha = 0.01f;
            if (rt != null) rt.localScale = new Vector3(0.96f, 0.96f, 1f);
        }

        private static string GetFlavorGreeting(string npcTitle)
        {
            if (string.IsNullOrEmpty(npcTitle)) return "Chào lữ khách.";
            string upper = npcTitle.ToUpperInvariant();
            if (upper.Contains("DU THƯƠNG") || upper.Contains("MỘC HIÊN")) return "Gió Rừng Thì Thầm lạnh lắm, Aren — cần rèn Kiếm Cổ, nấu thuốc giải độc hay nhận ủy thác nào?";
            if (upper.Contains("BRAM") || upper.Contains("RÈN")) return "Lò than còn đỏ — cần tôi rèn gì hôm nay, Aren?";
            if (upper.Contains("LYRA") || upper.Contains("DƯỢC")) return "Thảo mộc và sương rừng — đều được bào chế cẩn thận tại đây.";
            if (upper.Contains("MAREN") || upper.Contains("QUÁN TRỌ")) return "Lò sưởi đang ấm — nghỉ một giấc để hồi trọn sinh lực nhé!";
            if (upper.Contains("CHỢ")) return "Ghé xem bốn sạp hàng Chợ Đông hay bán lại đồ thừa nào?";
            return "Mời xem qua gian hàng Làng Mộc Khê.";
        }

        private void OpenActionMenuInternal(string title, List<(string label, Action callback)> options)
        {
            BuildUiIfNeeded();
            EnsureEventSystem();
            _activeActionTitle = title;
            _activeActionEntries = options;
            _currentPanel = MarketPanelKind.ActionMenu;
            _returnPanelOnEsc = MarketPanelKind.None;
            _openedAtUnscaled = Time.unscaledTime;

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null) p.ExternalMovementAndRollLocked = true;

            if (_overlayRoot != null) _overlayRoot.SetActive(true);
            if (_actionMenuRoot != null) _actionMenuRoot.SetActive(true);
            if (_shopPanelRoot != null) _shopPanelRoot.SetActive(false);
            if (_confirmRoot != null) _confirmRoot.SetActive(false);
            if (_actionMenuTitle != null)
            {
                _actionMenuTitle.text = title ?? string.Empty;
                _actionMenuTitle.color = ColInk;
            }
            if (_actionMenuGreeting != null)
            {
                _actionMenuGreeting.text = GetFlavorGreeting(title);
                _actionMenuGreeting.color = ColGreetingInk;
            }

            if (_actionButtonContainer != null)
            {
                for (int i = _actionButtonContainer.childCount - 1; i >= 0; i--)
                    Destroy(_actionButtonContainer.GetChild(i).gameObject);

                int count = options != null ? options.Count : 0;
                for (int i = 0; i < count; i++)
                {
                    string lbl = options[i].label;
                    Action cb = options[i].callback;
                    bool isLeave = lbl == "Rời đi";
                    Color fill = isLeave ? new Color(0.32f, 0.22f, 0.17f, 1f) : new Color(0.28f, 0.36f, 0.22f, 1f);
                    Button b = CreateActionChoiceButton(_actionButtonContainer, $"Opt_{i}", lbl, 44f, fill);
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() =>
                    {
                        PlayUi(UiSfxId.Click);
                        if (isLeave) CloseAllInternal(playSfx: false);
                        else cb?.Invoke();
                    });
                }
            }
            StartPanelIntroAnim(_actionMenuGroup, _actionMenuRt);
            PlayUi(UiSfxId.Menu_Open);
        }

        private void OpenPanelInternal(MarketPanelKind kind, MarketPanelKind returnOnEsc)
        {
            BuildUiIfNeeded();
            EnsureEventSystem();
            _currentPanel = kind;
            _returnPanelOnEsc = returnOnEsc;
            _openedAtUnscaled = Time.unscaledTime;
            if (kind == MarketPanelKind.Forge || kind == MarketPanelKind.Ch2Forge)
                _selectedForgeKey = string.Empty;

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null) p.ExternalMovementAndRollLocked = true;

            if (_overlayRoot != null) _overlayRoot.SetActive(true);
            if (_actionMenuRoot != null) _actionMenuRoot.SetActive(false);
            if (_shopPanelRoot != null) _shopPanelRoot.SetActive(true);
            if (_confirmRoot != null) _confirmRoot.SetActive(false);

            RefreshShopPanel();
            StartPanelIntroAnim(_shopPanelGroup, _shopPanelRt);
            PlayUi(UiSfxId.Tab_Switch);
        }

        private void CloseAllInternal(bool playSfx)
        {
            bool wasOpen = _currentPanel != MarketPanelKind.None;
            _currentPanel = MarketPanelKind.None;
            _returnPanelOnEsc = MarketPanelKind.None;
            _pendingConfirmAction = null;
            _lastClosedUnscaled = Time.unscaledTime;

            Time.timeScale = 1f;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null)
            {
                p.ExternalMovementAndRollLocked = false;
                if (wasOpen && !p.IsDead) p.GrantInvulnerability(0.35f);
            }

            if (_confirmRoot != null) _confirmRoot.SetActive(false);
            if (_actionMenuRoot != null) _actionMenuRoot.SetActive(false);
            if (_shopPanelRoot != null) _shopPanelRoot.SetActive(false);
            if (_forgeTooltipRoot != null) _forgeTooltipRoot.SetActive(false);
            if (_overlayRoot != null) _overlayRoot.SetActive(false);
            ClearForgeSparks();
            if (wasOpen && playSfx) PlayUi(UiSfxId.Menu_Close);
        }

        private void RefreshShopPanel()
        {
            if (_shopScrollContent == null) return;
            for (int i = _shopScrollContent.childCount - 1; i >= 0; i--)
                Destroy(_shopScrollContent.GetChild(i).gameObject);

            bool isForge = _currentPanel == MarketPanelKind.Forge || _currentPanel == MarketPanelKind.Ch2Forge;
            if (_shopScrollRt != null)
                _shopScrollRt.sizeDelta = new Vector2(1040f, isForge ? 404f : 580f);
            if (_forgeTooltipRoot != null)
                _forgeTooltipRoot.SetActive(isForge);

            PlayerProgressState s = PlayerProgressState.Instance;
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            if (_shopCoinImg != null)
            {
                Sprite coinSp = db != null ? db.goldCoinIcon : null;
                _shopCoinImg.sprite = coinSp;
                _shopCoinImg.enabled = coinSp != null;
            }
            if (_shopGoldTxt != null) _shopGoldTxt.text = $"{s.Gold} Vàng";

            switch (_currentPanel)
            {
                case MarketPanelKind.Forge:
                    _shopTitleTxt.text = "LÒ RÈN MỘC KHÊ";
                    _shopSubtitleTxt.text = $"Lò Rèn Bram · Kiếm Cổ +{s.AncientSwordLevel} / +{PlayerProgressState.MaxAncientSwordLevel} (+{s.AncientSwordBonusAtk} ATK)";
                    PopulateForgeRows(s, db, isCh2MerchantForge: false);
                    break;
                case MarketPanelKind.Ch2Forge:
                    _shopTitleTxt.text = "LÒ RÈN LƯU ĐỘNG — MỘC HIÊN";
                    _shopSubtitleTxt.text = $"Lão Du Thương Mộc Hiên · Kiếm Cổ +{s.AncientSwordLevel} / +{PlayerProgressState.MaxAncientSwordLevel} (+{s.AncientSwordBonusAtk} ATK) & Phụ Kiện Kháng";
                    PopulateForgeRows(s, db, isCh2MerchantForge: true);
                    break;
                case MarketPanelKind.Alchemy:
                    _shopTitleTxt.text = "DƯỢC PHÒNG MỘC KHÊ";
                    _shopSubtitleTxt.text = $"Tiệm Thuốc của Lyra · Túi Dược Phẩm Cấp {s.PotionPouchTier} ({PlayerProgressState.FormatPotionPouchCapsSummary(s.PotionPouchTier)})";
                    PopulateOfferRows(AlchemyRecipes, s, db, isAlchemy: true);
                    AddPotionPouchUpgradeRow(s, db);
                    break;
                case MarketPanelKind.Ch2Alchemy:
                    _shopTitleTxt.text = "BÀN ĐIỀU CHẾ DƯỢC RỪNG SÂU";
                    _shopSubtitleTxt.text = $"Lão Du Thương Mộc Hiên · Giải Độc, Kháng Lửa & Túi Dược Cấp {s.PotionPouchTier}";
                    PopulateOfferRows(Ch2AlchemyRecipes, s, db, isAlchemy: true);
                    AddPotionPouchUpgradeRow(s, db);
                    break;
                case MarketPanelKind.Ch2Shop:
                    _shopTitleTxt.text = "XE HÀNG DU THƯƠNG MỘC HIÊN";
                    _shopSubtitleTxt.text = "Tiếp tế Rừng Thì Thầm · Thuốc Giải Độc, Linh Dược Kháng & Bùa Hộ Thân";
                    PopulateOfferRows(Ch2ShopOffers, s, db, isAlchemy: false);
                    break;
                case MarketPanelKind.BuyFood:
                    _shopTitleTxt.text = "SẠP ẨM THỰC";
                    _shopSubtitleTxt.text = "Quảng Trường Chợ Đông · Dùng trực tiếp trong Túi Đồ";
                    PopulateOfferRows(FoodOffers, s, db, isAlchemy: false);
                    break;
                case MarketPanelKind.BuyPotions:
                    _shopTitleTxt.text = "SẠP DƯỢC PHẨM";
                    _shopSubtitleTxt.text = "Quảng Trường Chợ Đông · Tự gắn vào ô nhanh [1] nếu đang trống";
                    PopulateOfferRows(PotionOffers, s, db, isAlchemy: false);
                    break;
                case MarketPanelKind.BuyRelics:
                    _shopTitleTxt.text = "SẠP CỔ VẬT & TINH THỂ";
                    _shopSubtitleTxt.text = "Quảng Trường Chợ Đông · Phụ kiện & trang bị đặc biệt";
                    PopulateOfferRows(RelicOffers, s, db, isAlchemy: false);
                    break;
                case MarketPanelKind.SellMarket:
                    _shopTitleTxt.text = "TẠP HÓA & THU MUA";
                    _shopSubtitleTxt.text = "Quảng Trường Chợ Đông · Khóa bán đồ đang mặc & di vật";
                    PopulateSellRows(s, db);
                    break;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_shopScrollContent);
            if (_shopScrollRect != null)
            {
                _shopScrollRect.StopMovement();
                _shopScrollRect.verticalNormalizedPosition = 1f;
                Canvas.ForceUpdateCanvases();
                _pendingScrollResetFrames = 2;
            }
            UpdateScrollFadeCue();
        }

        private void UpdateScrollFadeCue()
        {
            if (_shopScrollFadeBottom == null || _shopScrollRect == null || _shopScrollViewport == null || _shopScrollContent == null) return;
            bool overflows = _shopScrollContent.rect.height > _shopScrollViewport.rect.height + 6f;
            bool showFade = overflows && _shopScrollRect.verticalNormalizedPosition > 0.02f;
            if (_shopScrollFadeBottom.activeSelf != showFade)
                _shopScrollFadeBottom.SetActive(showFade);
        }

        private void PopulateForgeRows(PlayerProgressState s, ItemDatabaseSO db, bool isCh2MerchantForge = false)
        {
            if (db == null || db.recipes == null) return;
            int rowIdx = 0;
            string crafterName = isCh2MerchantForge ? "Mộc Hiên" : "Bram";

            // Collect live forge items:
            // - Slot 0: SINGLE progressive Sword Upgrade row (Ch1 Bram up to +2; Ch2 Wandering Merchant up to +4!)
            // - Slot 1+: Chapter-appropriate Accessory/Relic Forge recipes
            CraftingRecipeSO activeSwordRecipe = null;
            List<CraftingRecipeSO> nonSwordRecipes = new List<CraftingRecipeSO>();
            int nextSwordLevel = s.AncientSwordLevel + 1;
            int maxSwordTierHere = isCh2MerchantForge ? 4 : 2;

            for (int i = 0; i < db.recipes.Count; i++)
            {
                CraftingRecipeSO rec = db.recipes[i];
                if (rec == null) continue;
                if (rec.isSwordUpgrade)
                {
                    if (rec.targetSwordLevel == nextSwordLevel && rec.targetSwordLevel <= maxSwordTierHere && activeSwordRecipe == null)
                        activeSwordRecipe = rec;
                }
                else
                {
                    if (string.Equals(rec.recipeId, "recipe_set_guardian", StringComparison.Ordinal) ||
                        string.Equals(rec.resultItemId, "set_moc_khe_guardian", StringComparison.Ordinal))
                        continue;

                    bool isCh2Recipe = !string.IsNullOrEmpty(rec.recipeId) && (
                        rec.recipeId == "recipe_acc_antidote_talisman" ||
                        rec.recipeId == "recipe_acc_ember_ward_ring" ||
                        rec.recipeId == "recipe_acc_ancient_tree_amulet");

                    if (isCh2MerchantForge)
                    {
                        if (isCh2Recipe) nonSwordRecipes.Add(rec);
                    }
                    else
                    {
                        if (!isCh2Recipe) nonSwordRecipes.Add(rec);
                    }
                }
            }

            // Build active Forge tooltip specs so row 0 is ALWAYS default-selected on open/rebuild (ZERO stale tooltips!)
            List<(string key, string title, string note, List<RecipeIngredient> ings)> tooltipEntries =
                new List<(string, string, string, List<RecipeIngredient>)>();

            if (activeSwordRecipe != null)
            {
                CraftingRecipeSO rec = activeSwordRecipe;
                string key = rec.recipeId ?? $"sword_{rec.targetSwordLevel}";
                bool hasAll = HasIngredientsAndGold(s, rec.goldCost, rec.ingredients);
                string statusLabel = hasAll ? "Rèn ngay" : "Thiếu đồ";
                Sprite swordIcon = _sprSwordIcon != null ? _sprSwordIcon : (s.UnlockedWeaponSprite != null ? s.UnlockedWeaponSprite : GetFallbackCoinIcon());
                string statLine = rec.targetSwordLevel == 2
                    ? $"+{rec.bonusAtkGrant} ATK · Kiếm Khí Xanh Lục (Tổng +{PlayerProgressState.GetAncientSwordBonusAtk(2)} ATK)"
                    : $"+{rec.bonusAtkGrant} ATK cho Kiếm Cổ (Tổng +{PlayerProgressState.GetAncientSwordBonusAtk(rec.targetSwordLevel)} ATK)";
                string note = string.IsNullOrEmpty(rec.notes)
                    ? "Tôi luyện trực tiếp Kiếm Cổ bằng nguyên liệu thung lũng."
                    : rec.notes;
                ItemRarity rarity = rec.targetSwordLevel >= 2 ? ItemRarity.Relic : ItemRarity.Rare;

                tooltipEntries.Add((key, rec.displayName, note, rec.ingredients));

                AddClintForgeCard(
                    rowIdx++, key, swordIcon, rec.displayName, rarity,
                    statLine, s, rec.goldCost, rec.ingredients, statusLabel,
                    false, hasAll,
                    onHover: () =>
                    {
                        _selectedForgeKey = key;
                        UpdateForgeTooltip(rec.displayName, note, s, db, rec.ingredients, _lastBramReply);
                    },
                    onClick: () =>
                    {
                        _selectedForgeKey = key;
                        if (!ConsumeIngredientsAndGold(s, rec.goldCost, rec.ingredients))
                        {
                            PlayUi(UiSfxId.Click);
                            _lastBramReply = $"{crafterName}: \"Còn thiếu Vàng hoặc nguyên liệu — rà lại công thức bên dưới nhé.\"";
                            UpdateForgeTooltip(rec.displayName, note, s, db, rec.ingredients, _lastBramReply);
                            EscMenuHud.ShowToast("Chưa đủ Vàng hoặc nguyên liệu rèn.", 2.0f);
                            return;
                        }

                        s.SetAncientSwordLevel(rec.targetSwordLevel);
                        if (rec.targetSwordLevel >= 2)
                        {
                            if (GameAudioManager.Instance != null)
                                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.AnvilMasterwork, 0.94f, 0.99f, 1.01f);
                            else
                                PlayCustomSound(_anvilClip, 0.62f);
                            SpawnForgeSparkBurst(emeraldBoost: true);
                        }
                        else
                        {
                            if (GameAudioManager.Instance != null)
                                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.AnvilForge, 0.88f, 0.96f, 1.04f);
                            else
                                PlayCustomSound(_anvilClip, 0.56f);
                            SpawnForgeSparkBurst(emeraldBoost: false);
                        }
                        var cfm = ThungLungVanMoc.CombatFeel.CombatFeelManager.Instance;
                        if (cfm != null) cfm.TriggerCameraShake(Vector2.down, rec.targetSwordLevel >= 2 ? 0.11f : 0.068f, rec.targetSwordLevel >= 2 ? 0.22f : 0.12f);
                        SaveIfSlotExists(s);

                        if (rec.targetSwordLevel == 2)
                        {
                            _lastBramReply = $"{crafterName}: \"Lưỡi kiếm này... đã thấm nhuần linh khí Mộc Khê rồi!\"";
                            EscMenuHud.ShowLootToast("Đã rèn Kiếm Cổ +2 · Mở khóa Kiếm Khí Xanh Lục!", 3.4f);
                            if (_masterworkRoutine != null) StopCoroutine(_masterworkRoutine);
                            _masterworkRoutine = StartCoroutine(ForgeMasterworkRevealRoutine());
                        }
                        else
                        {
                            _lastBramReply = $"{crafterName}: \"Keng! Kiếm Cổ +{rec.targetSwordLevel} ngân vang tuyệt hảo (+{PlayerProgressState.GetAncientSwordBonusAtk(rec.targetSwordLevel)} ATK)!\"";
                            EscMenuHud.ShowLootToast($"Đã rèn Kiếm Cổ +{rec.targetSwordLevel}!", 2.8f);
                        }

                        // Clear stale key so RefreshShopPanel auto-selects the new next tier immediately!
                        _selectedForgeKey = string.Empty;
                        RefreshShopPanel();
                    });
            }
            else
            {
                if (isCh2MerchantForge)
                    AddLockedTeaserRow("Kiếm Cổ +4 → +5", "Cần nguyên liệu Chương 3 — Hồ Gương");
                else
                    AddLockedTeaserRow("Kiếm Cổ +2 → +3", "Gặp Lão Du Thương Mộc Hiên trong Rừng Thì Thầm (Chương 2)");
            }

            for (int i = 0; i < nonSwordRecipes.Count; i++)
            {
                CraftingRecipeSO rec = nonSwordRecipes[i];
                string key = rec.recipeId ?? $"rec_{i}";
                ItemDefinitionSO resDef = db.GetItem(rec.resultItemId);
                bool owned = resDef != null && s.GetItemCount(resDef.itemId) >= 1;
                bool canCraft = !owned && resDef != null && HasIngredientsAndGold(s, rec.goldCost, rec.ingredients);
                string statLine = resDef != null ? resDef.BuildCompactEffectText() : string.Empty;
                string statusLabel = owned ? "ĐÃ SỞ HỮU" : (canCraft ? "Rèn ngay" : "Thiếu đồ");
                string note = resDef != null && !string.IsNullOrEmpty(resDef.description) ? resDef.description : rec.notes;

                tooltipEntries.Add((key, rec.displayName, note, rec.ingredients));

                AddClintForgeCard(
                    rowIdx++, key, resDef != null ? resDef.icon : null, rec.displayName,
                    resDef != null ? resDef.rarity : ItemRarity.Uncommon,
                    statLine, s, rec.goldCost, rec.ingredients, statusLabel,
                    owned, canCraft,
                    onHover: () =>
                    {
                        _selectedForgeKey = key;
                        UpdateForgeTooltip(rec.displayName, note, s, db, rec.ingredients, _lastBramReply);
                    },
                    onClick: () =>
                    {
                        _selectedForgeKey = key;
                        if (owned)
                        {
                            PlayUi(UiSfxId.Click);
                            _lastBramReply = $"{crafterName}: \"Cậu đã sở hữu {rec.displayName} rồi đấy.\"";
                            UpdateForgeTooltip(rec.displayName, note, s, db, rec.ingredients, _lastBramReply);
                            return;
                        }
                        if (resDef == null || !ConsumeIngredientsAndGold(s, rec.goldCost, rec.ingredients))
                        {
                            PlayUi(UiSfxId.Click);
                            _lastBramReply = $"{crafterName}: \"Còn thiếu Vàng hoặc nguyên liệu — rà lại công thức bên dưới nhé.\"";
                            UpdateForgeTooltip(rec.displayName, note, s, db, rec.ingredients, _lastBramReply);
                            EscMenuHud.ShowToast("Chưa đủ Vàng hoặc nguyên liệu rèn.", 2.0f);
                            return;
                        }

                        s.AddItem(rec.resultItemId, 1);
                        if (GameAudioManager.Instance != null)
                            GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.AnvilForge, 0.86f, 0.96f, 1.04f);
                        else
                            PlayCustomSound(_anvilClip, 0.56f);
                        SpawnForgeSparkBurst(emeraldBoost: isCh2MerchantForge);
                        var cfm = ThungLungVanMoc.CombatFeel.CombatFeelManager.Instance;
                        if (cfm != null) cfm.TriggerCameraShake(Vector2.down, 0.065f, 0.11f);
                        SaveIfSlotExists(s);
                        _lastBramReply = $"{crafterName}: \"Xong ngay! {rec.displayName} vừa ra lò còn ấm nóng!\"";
                        EscMenuHud.ShowLootToast($"Đã rèn {rec.displayName}!", 3.0f);
                        RefreshShopPanel();
                    });
            }

            // Guarantee bottom tooltip ALWAYS reflects the currently selected valid card (default row 0)
            int chosenIdx = -1;
            if (!string.IsNullOrEmpty(_selectedForgeKey))
            {
                for (int i = 0; i < tooltipEntries.Count; i++)
                {
                    if (string.Equals(tooltipEntries[i].key, _selectedForgeKey, StringComparison.Ordinal))
                    {
                        chosenIdx = i;
                        break;
                    }
                }
            }
            if (chosenIdx < 0 && tooltipEntries.Count > 0)
                chosenIdx = 0;

            if (chosenIdx >= 0)
            {
                var sel = tooltipEntries[chosenIdx];
                _selectedForgeKey = sel.key;
                UpdateForgeTooltip(sel.title, sel.note, s, db, sel.ings, _lastBramReply);
            }
            else
            {
                UpdateForgeTooltip("Kiếm Cổ +2 → +3 (Khóa Chương 2)", "Mọi công thức Chương 1 đã hoàn tất — hẹn gặp tại Rừng Thì Thầm!", s, db, null, _lastBramReply);
            }
        }

        private void AddClintForgeCard(
            int rowIndex, string key, Sprite icon, string title, ItemRarity rarity, string statLine,
            PlayerProgressState s, int goldCost, List<RecipeIngredient> ings,
            string statusLabel, bool doneOwned, bool canCraftNow,
            Action onHover, Action onClick)
        {
            const float rowH = 66f;
            GameObject card = new GameObject($"ForgeCard_{rowIndex}", typeof(RectTransform));
            card.transform.SetParent(_shopScrollContent, false);
            LayoutElement le = card.AddComponent<LayoutElement>();
            le.minHeight = rowH;
            le.preferredHeight = rowH;
            le.flexibleWidth = 1f;

            // Crisp warm parchment card (#F0E1BE) over walnut shop backing (higher legibility on ĐÃ SỞ HỮU)
            Image cardBg = card.AddComponent<Image>();
            cardBg.sprite = _whiteSprite;
            cardBg.color = doneOwned
                ? new Color(0.89f, 0.83f, 0.71f, 0.94f)
                : new Color(0.941f, 0.882f, 0.745f, 0.98f);
            cardBg.raycastTarget = true;

            Outline cardOl = card.AddComponent<Outline>();
            cardOl.effectColor = canCraftNow
                ? new Color(0.76f, 0.48f, 0.14f, 0.95f)
                : new Color(0.45f, 0.32f, 0.18f, 0.62f);
            cardOl.effectDistance = new Vector2(1.4f, -1.4f);

            Button cardBtn = card.AddComponent<Button>();
            cardBtn.targetGraphic = cardBg;
            ColorBlock cb = cardBtn.colors;
            cb.normalColor = cardBg.color;
            cb.highlightedColor = new Color(0.98f, 0.93f, 0.82f, 1f);
            cb.pressedColor = new Color(0.86f, 0.78f, 0.62f, 1f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            cardBtn.colors = cb;
            cardBtn.onClick.RemoveAllListeners();
            cardBtn.onClick.AddListener(() => onClick?.Invoke());

            HoverForgeCardHandler hov = card.AddComponent<HoverForgeCardHandler>();
            hov.onHover = onHover;

            // Left: Recessed dark walnut icon frame so gear icon pops brightly on parchment
            GameObject iFrame = new GameObject("IconSlot", typeof(RectTransform));
            iFrame.transform.SetParent(card.transform, false);
            PlaceTopLeft((RectTransform)iFrame.transform, 12f, -7f, 52f, 52f);
            Image ifImg = iFrame.AddComponent<Image>();
            if (_sprSlotFrame != null) { ifImg.sprite = _sprSlotFrame; ifImg.type = Image.Type.Sliced; }
            ifImg.color = new Color(0.18f, 0.12f, 0.08f, 0.98f);
            ifImg.raycastTarget = false;
            Outline ifOl = iFrame.AddComponent<Outline>();
            ifOl.effectColor = ItemUiHelpers.GetRarityFrameTint(rarity);
            ifOl.effectDistance = new Vector2(1.4f, -1.4f);

            GameObject icGo = new GameObject("Icon", typeof(RectTransform));
            icGo.transform.SetParent(iFrame.transform, false);
            Stretch((RectTransform)icGo.transform, 6f);
            Image icImg = icGo.AddComponent<Image>();
            icImg.sprite = icon;
            icImg.preserveAspect = true;
            icImg.enabled = icon != null;
            icImg.raycastTarget = false;

            // Middle: Crisp bold #3D2A1A title + single-line stat summary
            Color inkPrimary = new Color(0.239f, 0.165f, 0.102f, 1f); // #3D2A1A
            Color inkSub = new Color(0.36f, 0.25f, 0.16f, 0.95f);
            PlaceTopLeft(CreateText(card.transform, "Title", 17, FontStyle.Bold, TextAnchor.MiddleLeft, inkPrimary, title).rectTransform, 78f, -8f, 640f, 24f);
            PlaceTopLeft(CreateText(card.transform, "Stat", 14, FontStyle.Normal, TextAnchor.MiddleLeft, inkSub, statLine).rectTransform, 78f, -34f, 640f, 22f);

            // Right: Aligned Gold price pill + crisp status pill
            BuildPriceBadge(card.transform, new Vector2(732f, -18f), goldCost, s.Gold >= goldCost);

            GameObject stPill = new GameObject("StatusPill", typeof(RectTransform));
            stPill.transform.SetParent(card.transform, false);
            PlaceTopLeft((RectTransform)stPill.transform, 840f, -15f, 146f, 36f);
            Image stBg = stPill.AddComponent<Image>();
            stBg.sprite = _sprButtonFrame;
            stBg.type = Image.Type.Sliced;
            stBg.color = doneOwned
                ? new Color(0.24f, 0.21f, 0.17f, 0.96f)
                : (canCraftNow ? new Color(0.58f, 0.34f, 0.12f, 1f) : new Color(0.38f, 0.22f, 0.18f, 0.90f));
            stBg.raycastTarget = false;
            Color stTxtCol = doneOwned ? new Color(0.92f, 0.86f, 0.74f, 1f) : (canCraftNow ? ColCream : ColShortTxt);
            Text stTxt = CreateText(stPill.transform, "Lbl", 14, FontStyle.Bold, TextAnchor.MiddleCenter, stTxtCol, statusLabel);
            Stretch(stTxt.rectTransform, 4f);
        }

        private void UpdateForgeTooltip(string title, string note, PlayerProgressState s, ItemDatabaseSO db, List<RecipeIngredient> ings, string bramLine)
        {
            if (_forgeTooltipRoot == null) return;
            if (_forgeTooltipTitleTxt != null) _forgeTooltipTitleTxt.text = $"CÔNG THỨC: {title}";
            if (_forgeTooltipDescTxt != null) _forgeTooltipDescTxt.text = note ?? string.Empty;
            if (_forgeBramReplyTxt != null) _forgeBramReplyTxt.text = bramLine ?? string.Empty;

            if (_forgeTooltipPillContainer != null)
            {
                for (int i = _forgeTooltipPillContainer.childCount - 1; i >= 0; i--)
                    Destroy(_forgeTooltipPillContainer.GetChild(i).gameObject);

                if (ings != null && ings.Count > 0)
                {
                    for (int i = 0; i < ings.Count; i++)
                    {
                        RecipeIngredient ri = ings[i];
                        if (ri == null) continue;
                        int have = s.GetItemCount(ri.itemId);
                        ItemDefinitionSO d = db != null ? db.GetItem(ri.itemId) : null;
                        string nm = d != null ? d.displayName : ri.itemId;
                        CreateIngredientPill(_forgeTooltipPillContainer, $"{have}/{ri.quantity} {nm}", have >= ri.quantity);
                    }
                }
                else
                {
                    CreateIngredientPill(_forgeTooltipPillContainer, "Không cần nguyên liệu thêm", true);
                }
            }
        }

        private void SpawnForgeSparkBurst(bool emeraldBoost = false)
        {
            if (_forgeSparkLayer == null) return;
            int count = emeraldBoost ? 28 : 16;
            for (int i = 0; i < count; i++)
            {
                GameObject spGo = new GameObject("ForgeSpark", typeof(RectTransform));
                spGo.transform.SetParent(_forgeSparkLayer, false);
                RectTransform rt = (RectTransform)spGo.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-170f, 170f), UnityEngine.Random.Range(-35f, 55f));
                float sz = UnityEngine.Random.Range(emeraldBoost ? 6f : 5f, emeraldBoost ? 11f : 9f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image img = spGo.AddComponent<Image>();
                img.sprite = _whiteSprite;
                img.color = emeraldBoost
                    ? (i % 2 == 0
                        ? Color.Lerp(new Color(0.20f, 0.86f, 0.48f, 1f), new Color(0.72f, 1.00f, 0.82f, 1f), UnityEngine.Random.value)
                        : new Color(1.0f, 0.92f, 0.45f, 1f))
                    : ((i % 3 == 0)
                        ? new Color(1.0f, 0.96f, 0.65f, 1f)
                        : new Color(1.0f, 0.64f, 0.22f, 1f));
                img.raycastTarget = false;

                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(emeraldBoost ? 170f : 140f, emeraldBoost ? 410f : 360f);
                _forgeSparks.Add(new ForgeSparkUiParticle
                {
                    rt = rt,
                    img = img,
                    vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 95f),
                    life = 0f,
                    maxLife = UnityEngine.Random.Range(0.28f, emeraldBoost ? 0.68f : 0.48f)
                });
            }
        }

        private System.Collections.IEnumerator ForgeMasterworkRevealRoutine()
        {
            BuildUiIfNeeded();
            CameraFollow2D camF = FindFirstObjectByType<CameraFollow2D>();
            if (camF != null && ArenPlayerController.Instance != null)
            {
                Vector3 focus = ArenPlayerController.Instance.transform.position + new Vector3(0f, 0.65f, 0f);
                camF.BeginCinematicOverride(focus, 0.88f, 5.5f);
            }

            if (_masterworkBannerRoot != null && _masterworkBannerCg != null)
            {
                _masterworkBannerRoot.SetActive(true);
                _masterworkBannerRoot.transform.SetAsLastSibling();
                _masterworkBannerCg.alpha = 0f;
            }

            const float total = 1.80f;
            float t = 0f;
            bool secondBurst = false;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                if (!secondBurst && t >= 0.34f)
                {
                    secondBurst = true;
                    SpawnForgeSparkBurst(emeraldBoost: true);
                }
                if (_masterworkBannerCg != null)
                {
                    float a = t < 0.24f ? Mathf.Clamp01(t / 0.24f)
                            : (t > total - 0.36f ? Mathf.Clamp01((total - t) / 0.36f) : 1f);
                    _masterworkBannerCg.alpha = a;
                }
                yield return null;
            }

            if (_masterworkBannerRoot != null) _masterworkBannerRoot.SetActive(false);
            if (camF != null) camF.EndCinematicOverride(6.0f);
            _masterworkRoutine = null;
        }

        private void UpdateForgeSparks()
        {
            if (_forgeSparks.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = _forgeSparks.Count - 1; i >= 0; i--)
            {
                ForgeSparkUiParticle sp = _forgeSparks[i];
                if (sp.rt == null)
                {
                    _forgeSparks.RemoveAt(i);
                    continue;
                }
                sp.life += dt;
                float u = Mathf.Clamp01(sp.life / sp.maxLife);
                if (u >= 1f)
                {
                    Destroy(sp.rt.gameObject);
                    _forgeSparks.RemoveAt(i);
                    continue;
                }
                sp.vel.y -= 580f * dt;
                sp.rt.anchoredPosition += sp.vel * dt;
                Color c = sp.img.color;
                c.a = 1f - u;
                sp.img.color = c;
            }
        }

        private void ClearForgeSparks()
        {
            for (int i = 0; i < _forgeSparks.Count; i++)
            {
                if (_forgeSparks[i].rt != null) Destroy(_forgeSparks[i].rt.gameObject);
            }
            _forgeSparks.Clear();
        }

        private void TryInnRestInternal(int goldCost)
        {
            PlayerProgressState s = PlayerProgressState.Instance;
            if (s.Gold < goldCost)
            {
                PlayUi(UiSfxId.Error);
                EscMenuHud.ShowToast($"Không đủ {goldCost} Vàng!", 2.2f);
                return;
            }

            s.TrySpendGold(goldCost);
            CloseAllInternal(playSfx: false);
            if (_innRestRoutine != null) StopCoroutine(_innRestRoutine);
            _innRestRoutine = StartCoroutine(InnRestRoutine(s));
        }

        private System.Collections.IEnumerator InnRestRoutine(PlayerProgressState s)
        {
            BuildUiIfNeeded();
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                player.ExternalMovementAndRollLocked = true;
                player.ExternalAttackLocked = true;
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }

            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.DuckBgmTemporary(0.32f, 2.25f);

            // 1. Cozy hearth fade-to-dark (0.68s)
            if (_innFadeOverlay != null)
            {
                _innFadeOverlay.gameObject.SetActive(true);
                _innFadeOverlay.raycastTarget = true;
                if (_innSubtitleTxt != null) _innSubtitleTxt.color = new Color(0.97f, 0.91f, 0.72f, 0f);
                const float fadeOutSec = 0.68f;
                float t = 0f;
                while (t < fadeOutSec)
                {
                    t += Time.unscaledDeltaTime;
                    float a = Mathf.Clamp01(t / fadeOutSec);
                    float eased = a * a * (3f - 2f * a);
                    _innFadeOverlay.color = new Color(0.055f, 0.039f, 0.035f, eased);
                    yield return null;
                }
                _innFadeOverlay.color = new Color(0.055f, 0.039f, 0.035f, 1f);
            }

            // 2. Warm morning harp + birdsong (sfx_inn_morning.wav) + "Sáng hôm sau · 06:00" parchment subtitle (0.95s hold)
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.InnMorning, 0.92f, 0.99f, 1.01f);
            else
                PlayCustomSound(_morningChimeClip != null ? _morningChimeClip : _pouchClip, 0.56f);

            if (GameTimeOfDayManager.Instance != null)
            {
                GameTimeOfDayManager.Instance.SetTimeHours(6.0f);
            }
            if (s != null)
            {
                s.RestoreFull();
                SaveIfSlotExists(s);
            }
            BreakableProp.ResetAllInActiveScene();
            if (InteriorRoomController.ActiveRoom != null)
                InteriorRoomController.ActiveRoom.TriggerRoomSunriseFlourish(2.2f);

            const float holdSec = 0.95f;
            float hold = 0f;
            while (hold < holdSec)
            {
                hold += Time.unscaledDeltaTime;
                if (_innSubtitleTxt != null)
                {
                    float ta = hold < 0.24f ? Mathf.Clamp01(hold / 0.24f)
                             : (hold > holdSec - 0.24f ? Mathf.Clamp01((holdSec - hold) / 0.24f) : 1f);
                    _innSubtitleTxt.color = new Color(0.97f, 0.91f, 0.72f, ta);
                }
                yield return null;
            }
            if (_innSubtitleTxt != null) _innSubtitleTxt.color = new Color(0.97f, 0.91f, 0.72f, 0f);

            // 3. Golden sunrise wash fading cleanly into bright morning Inn (~0.75s)
            if (_innSunriseWash != null)
            {
                _innSunriseWash.gameObject.SetActive(true);
                _innSunriseWash.color = new Color(1.0f, 0.90f, 0.60f, 0.36f);
            }
            if (_innFadeOverlay != null)
            {
                const float fadeInSec = 0.75f;
                float t = 0f;
                while (t < fadeInSec)
                {
                    t += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(t / fadeInSec);
                    float eased = (1f - u) * (1f - u);
                    _innFadeOverlay.color = new Color(0.055f, 0.039f, 0.035f, eased);
                    if (_innSunriseWash != null)
                    {
                        float swA = Mathf.Sin(u * Mathf.PI) * 0.30f;
                        _innSunriseWash.color = new Color(1.0f, 0.90f, 0.60f, swA);
                    }
                    yield return null;
                }
                _innFadeOverlay.color = new Color(0.055f, 0.039f, 0.035f, 0f);
                _innFadeOverlay.raycastTarget = false;
                _innFadeOverlay.gameObject.SetActive(false);
            }
            if (_innSunriseWash != null) _innSunriseWash.gameObject.SetActive(false);

            if (player != null)
            {
                player.ExternalMovementAndRollLocked = false;
                player.ExternalAttackLocked = false;
                if (!player.IsDead) player.GrantInvulnerability(0.40f);
            }

            EscMenuHud.ShowToast("Sáng hôm sau (06:00) · Hồi đầy Sinh lực & Thể lực!", 3.4f);
            _innRestRoutine = null;
        }

        private void PopulateOfferRows(ShopOfferDef[] offers, PlayerProgressState s, ItemDatabaseSO db, bool isAlchemy)
        {
            if (offers == null || db == null) return;
            int rowIdx = 0;

            for (int i = 0; i < offers.Length; i++)
            {
                ShopOfferDef off = offers[i];
                if (off.isLockedTeaser)
                {
                    AddLockedTeaserRow(off.teaserTitle, off.teaserNote);
                    continue;
                }

                ItemDefinitionSO def = db.GetItem(off.itemId);
                if (def == null) continue;

                int ownedQty = s.GetItemCount(def.itemId);
                bool isConsumable = def.category == ItemCategory.Consumable;
                int maxCap = off.maxOwned > 0 ? off.maxOwned : s.GetMaxCarryLimit(def);
                bool hitCap = ownedQty >= maxCap;
                bool canAfford = !hitCap && HasIngredientsAndGold(s, off.goldCost, off.ingredients);

                string fx = def.BuildCompactEffectText();
                string statLine = BuildCleanStatLine(fx, off.tagNote);
                string qtyTag = isConsumable ? $"({ownedQty}/{maxCap})" : $"(Có: {ownedQty})";
                string btnLbl = hitCap ? (off.maxOwned > 0 ? "ĐÃ SỞ HỮU" : "ĐÃ ĐẦY") : (isAlchemy ? "Chế tạo" : "Mua");
                Color btnCol = hitCap
                    ? (off.maxOwned > 0 ? new Color(0.32f, 0.29f, 0.25f, 0.90f) : ColFullBtnBg)
                    : (isAlchemy ? new Color(0.22f, 0.44f, 0.50f, 1f) : new Color(0.24f, 0.46f, 0.26f, 1f));
                Color? disabledTxtCol = (hitCap && off.maxOwned <= 0) ? ColGold : (Color?)null;

                AddCraftedRow(
                    rowIdx++, def.icon, $"{def.displayName}  {qtyTag}", def.rarity,
                    statLine, s, db, off.goldCost, off.ingredients,
                    btnLbl, canAfford,
                    btnCol,
                    () =>
                    {
                        if (s.GetItemCount(def.itemId) >= maxCap)
                        {
                            RefreshShopPanel();
                            return;
                        }
                        if (!ConsumeIngredientsAndGold(s, off.goldCost, off.ingredients)) return;
                        s.AddItem(def.itemId, 1);
                        if (def.IsQuickSlotEligible && string.IsNullOrEmpty(s.QuickSlotItemId))
                            s.SetQuickSlotItem(def.itemId);
                        PlayCustomSound(isAlchemy ? _craftClip : _coinClip, 0.36f);
                        SaveIfSlotExists(s);
                        EscMenuHud.ShowLootToast(isAlchemy ? $"Đã chế tạo {def.displayName}" : $"Đã mua {def.displayName}", 2.2f);
                        RefreshShopPanel();
                    },
                    disabledTextColor: disabledTxtCol);
            }
        }

        private void AddPotionPouchUpgradeRow(PlayerProgressState s, ItemDatabaseSO db)
        {
            if (!s.GetNextPotionPouchCost(out int nextTier, out int goldCost, out List<RecipeIngredient> ings, out bool lockedFuture))
            {
                AddLockedTeaserRow("Túi Dược Phẩm — Đã đạt cấp tối đa", PlayerProgressState.FormatPotionPouchCapsSummary(s.PotionPouchTier));
                return;
            }

            if (lockedFuture)
            {
                AddLockedTeaserRow(
                    $"Túi Dược Phẩm Cấp {nextTier}",
                    $"Cần nguyên liệu Chương 3+ (Hồ Gương) · Hiện tại: {PlayerProgressState.FormatPotionPouchCapsSummary(s.PotionPouchTier)}");
                return;
            }

            bool canUpgrade = HasIngredientsAndGold(s, goldCost, ings);
            string title = $"Nâng cấp Túi Dược Phẩm (Cấp {s.PotionPouchTier} → {nextTier})";
            string statLine = PlayerProgressState.FormatPotionPouchUpgradeDiff(s.PotionPouchTier, nextTier);

            const float rowH = 102f;
            GameObject row = BuildRowBase(0, rowH, _sprPouchIcon, ItemRarity.Relic);
            Image rBg = row.GetComponent<Image>();
            if (rBg != null) rBg.color = new Color(0.28f, 0.20f, 0.11f, 0.98f);
            Outline goldFrame = row.AddComponent<Outline>();
            goldFrame.effectColor = ColGoldTrim;
            goldFrame.effectDistance = new Vector2(2f, -2f);

            Text tTxt = CreateText(row.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, title);
            PlaceTopLeft(tTxt.rectTransform, 90f, -8f, 620f, 26f);

            Text sTxt = CreateText(row.transform, "Stat", 15, FontStyle.Normal, TextAnchor.MiddleLeft, ColEffectTxt, statLine);
            sTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            sTxt.verticalOverflow = VerticalWrapMode.Overflow;
            PlaceTopLeft(sTxt.rectTransform, 90f, -35f, 620f, 26f);

            BuildIngredientPillBar(row.transform, 90f, -66f, 624f, s, db, ings);
            BuildPriceBadge(row.transform, new Vector2(728f, -(rowH - 30f) * 0.5f), goldCost, s.Gold >= goldCost);

            Button upgBtn = CreatePositionedButton(row.transform, "UpgradeBtn",
                new Vector2(838f, -(rowH - 42f) * 0.5f), new Vector2(146f, 42f),
                "Nâng cấp", new Color(0.62f, 0.42f, 0.14f, 1f), canUpgrade,
                () =>
                {
                    if (!s.TryUpgradePotionPouch(out string failReason))
                    {
                        PlayUi(UiSfxId.Error);
                        if (!string.IsNullOrEmpty(failReason)) EscMenuHud.ShowLootToast(failReason, 2.4f);
                        RefreshShopPanel();
                        return;
                    }
                    PlayCustomSound(_pouchClip, 0.46f);
                    EscMenuHud.ShowLootToast($"Đã nâng cấp Túi Dược Phẩm lên Cấp {s.PotionPouchTier}!", 3.0f);
                    RefreshShopPanel();
                });
            upgBtn.interactable = canUpgrade;
        }

        private static string BuildCleanStatLine(string fx, string tagNote)
        {
            if (string.IsNullOrEmpty(tagNote)) return fx ?? string.Empty;
            if (string.IsNullOrEmpty(fx)) return tagNote;
            if (fx.IndexOf(tagNote, StringComparison.OrdinalIgnoreCase) >= 0) return fx;
            return $"{fx} · {tagNote}";
        }

        private void PopulateSellRows(PlayerProgressState s, ItemDatabaseSO db)
        {
            if (db == null) return;
            IReadOnlyList<ItemStackSave> inv = s.InventoryItems;
            int shown = 0;

            for (int i = 0; i < inv.Count; i++)
            {
                ItemStackSave st = inv[i];
                if (st == null || string.IsNullOrEmpty(st.itemId) || st.quantity <= 0) continue;
                ItemDefinitionSO def = db.GetItem(st.itemId);
                if (def == null) continue;

                bool isUnsellable = def.IsUnsellableEffective;
                int eqCopies = CountEquippedCopies(s, def.itemId);
                int sellableQty = Mathf.Max(0, st.quantity - eqCopies);
                bool canSell = !isUnsellable && sellableQty > 0 && def.sellPrice > 0;
                bool needsConfirm = def.rarity >= ItemRarity.Rare || def.category == ItemCategory.Equipment;

                string sub = isUnsellable
                    ? "Không thể bán (Di vật / Nhiệm vụ)"
                    : (sellableQty <= 0 ? "Đang mặc — không thể bán" : $"{ItemUiHelpers.GetTypeBadgeText(def)} · Có: {st.quantity}");

                if (canSell && sellableQty > 1 && def.stackable)
                {
                    int captureQty = sellableQty;
                    AddSellDualButtonRow(shown++, def.icon, def.displayName, def.rarity, sub, def.sellPrice,
                        "Bán 1", $"Bán hết (×{captureQty})",
                        () => ExecuteSell(s, def, 1, needsConfirm),
                        () => ExecuteSell(s, def, captureQty, needsConfirm));
                }
                else
                {
                    string lbl = isUnsellable ? "Khóa bán" : (sellableQty <= 0 ? "Đang mặc" : "Bán");
                    AddSellSingleRow(shown++, def.icon, def.displayName, def.rarity, sub, def.sellPrice, isUnsellable,
                        lbl, canSell,
                        canSell ? new Color(0.56f, 0.24f, 0.16f, 1f) : new Color(0.32f, 0.29f, 0.25f, 0.88f),
                        () => ExecuteSell(s, def, 1, needsConfirm));
                }
            }

            if (shown == 0)
                AddLockedTeaserRow("Túi đồ đang trống", "Hãy đánh quái hoặc thu thập nguyên liệu để bán lấy Vàng.");
        }

        private void ExecuteSell(PlayerProgressState s, ItemDefinitionSO def, int qty, bool confirm)
        {
            if (def == null || def.IsUnsellableEffective || qty <= 0) return;
            void DoSell()
            {
                int eqCopies = CountEquippedCopies(s, def.itemId);
                int maxSellable = Mathf.Max(0, s.GetItemCount(def.itemId) - eqCopies);
                int actual = Mathf.Min(qty, maxSellable);
                if (actual <= 0) return;
                if (s.RemoveItem(def.itemId, actual))
                {
                    int gain = actual * def.sellPrice;
                    s.AddGold(gain);
                    s.EnsureValidQuickSlotSelection();
                    PlayCustomSound(_coinClip, 0.36f);
                    SaveIfSlotExists(s);
                    EscMenuHud.ShowLootToast($"Đã bán {actual} {def.displayName} (+{gain} Vàng)", 2.2f);
                    RefreshShopPanel();
                }
            }

            if (confirm)
                OpenConfirmModal("XÁC NHẬN BÁN", $"Bán {qty} × {def.displayName} lấy {qty * def.sellPrice} Vàng?", DoSell);
            else
                DoSell();
        }

        private static int CountEquippedCopies(PlayerProgressState s, string itemId)
        {
            int c = 0;
            if (s.EquippedArmorSetId == itemId) c++;
            if (s.EquippedAccessory1Id == itemId) c++;
            if (s.EquippedAccessory2Id == itemId) c++;
            return c;
        }

        private static bool HasIngredientsAndGold(PlayerProgressState s, int goldCost, List<RecipeIngredient> ings)
        {
            if (s.Gold < goldCost) return false;
            if (ings != null)
            {
                for (int i = 0; i < ings.Count; i++)
                    if (ings[i] != null && s.GetItemCount(ings[i].itemId) < ings[i].quantity) return false;
            }
            return true;
        }

        private static bool ConsumeIngredientsAndGold(PlayerProgressState s, int goldCost, List<RecipeIngredient> ings)
        {
            if (!HasIngredientsAndGold(s, goldCost, ings)) return false;
            if (goldCost > 0) s.TrySpendGold(goldCost);
            if (ings != null)
            {
                for (int i = 0; i < ings.Count; i++)
                    if (ings[i] != null) s.RemoveItem(ings[i].itemId, ings[i].quantity);
            }
            return true;
        }

        private static void SaveIfSlotExists(PlayerProgressState s)
        {
            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
                SaveSystem.Save(s);
        }

        private Sprite GetFallbackCoinIcon()
        {
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            return db != null ? db.goldCoinIcon : _whiteSprite;
        }

        private GameObject BuildRowBase(int rowIndex, float height, Sprite icon, ItemRarity rarity)
        {
            GameObject row = new GameObject("ShopRow", typeof(RectTransform));
            row.transform.SetParent(_shopScrollContent, false);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleWidth = 1f;

            Image bg = row.AddComponent<Image>();
            bg.sprite = _whiteSprite;
            bg.color = (rowIndex % 2 == 0) ? ColRowEven : ColRowOdd;
            bg.raycastTarget = false;

            // Hairline horizontal bottom divider between rows
            GameObject div = new GameObject("Divider", typeof(RectTransform));
            div.transform.SetParent(row.transform, false);
            RectTransform drt = (RectTransform)div.transform;
            drt.anchorMin = new Vector2(0f, 0f);
            drt.anchorMax = new Vector2(1f, 0f);
            drt.pivot = new Vector2(0.5f, 0f);
            drt.offsetMin = new Vector2(14f, 0f);
            drt.offsetMax = new Vector2(-14f, 1.5f);
            Image dImg = div.AddComponent<Image>();
            dImg.color = new Color(0.68f, 0.52f, 0.28f, 0.30f);
            dImg.raycastTarget = false;

            // Left: Framed recessed square icon slot tinted by rarity!
            GameObject iFrame = new GameObject("IconSlot", typeof(RectTransform));
            iFrame.transform.SetParent(row.transform, false);
            PlaceTopLeft((RectTransform)iFrame.transform, 14f, -(height - 60f) * 0.5f, 60f, 60f);
            Image ifImg = iFrame.AddComponent<Image>();
            if (_sprSlotFrame != null) { ifImg.sprite = _sprSlotFrame; ifImg.type = Image.Type.Sliced; }
            ifImg.color = new Color(0.14f, 0.10f, 0.07f, 0.98f);
            ifImg.raycastTarget = false;
            Outline ifOl = iFrame.AddComponent<Outline>();
            ifOl.effectColor = ItemUiHelpers.GetRarityFrameTint(rarity);
            ifOl.effectDistance = new Vector2(1.6f, -1.6f);

            GameObject icGo = new GameObject("Icon", typeof(RectTransform));
            icGo.transform.SetParent(iFrame.transform, false);
            Stretch((RectTransform)icGo.transform, 7f);
            Image icImg = icGo.AddComponent<Image>();
            icImg.sprite = icon;
            icImg.preserveAspect = true;
            icImg.enabled = icon != null;
            icImg.raycastTarget = false;

            return row;
        }

        private void AddCraftedRow(
            int rowIndex, Sprite icon, string title, ItemRarity rarity, string statLine,
            PlayerProgressState s, ItemDatabaseSO db, int goldCost, List<RecipeIngredient> ings,
            string btnLabel, bool canAct, Color btnColor, Action onClick, Color? disabledTextColor = null)
        {
            bool hasIngs = ings != null && ings.Count > 0;
            float rowH = hasIngs ? 94f : 80f;
            GameObject row = BuildRowBase(rowIndex, rowH, icon, rarity);

            // Middle: rarity-tinted title + high-contrast effect line + readable ingredient pills
            Text tTxt = CreateText(row.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                ItemUiHelpers.GetRarityColor(rarity, onLightParchment: false), title);
            PlaceTopLeft(tTxt.rectTransform, 90f, -8f, 620f, 24f);

            if (!string.IsNullOrEmpty(statLine))
            {
                Text sTxt = CreateText(row.transform, "Stat", 15, FontStyle.Normal, TextAnchor.MiddleLeft, ColEffectTxt, statLine);
                sTxt.verticalOverflow = VerticalWrapMode.Overflow;
                PlaceTopLeft(sTxt.rectTransform, 90f, -34f, 620f, 22f);
            }

            if (hasIngs)
            {
                BuildIngredientPillBar(row.transform, 90f, -60f, 624f, s, db, ings);
            }

            // Right: aligned Gold price badge + tactile button
            BuildPriceBadge(row.transform, new Vector2(728f, -(rowH - 30f) * 0.5f), goldCost, s.Gold >= goldCost);
            Button actBtn = CreatePositionedButton(row.transform, "ActionBtn", new Vector2(838f, -(rowH - 40f) * 0.5f), new Vector2(146f, 40f),
                btnLabel, btnColor, canAct, onClick, disabledTextColor);
            actBtn.interactable = canAct;
        }

        private void BuildIngredientPillBar(Transform parent, float x, float y, float width, PlayerProgressState s, ItemDatabaseSO db, List<RecipeIngredient> ings)
        {
            if (ings == null || ings.Count == 0) return;
            GameObject pillBar = new GameObject("IngredientPills", typeof(RectTransform));
            pillBar.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)pillBar.transform, x, y, width, 28f);
            HorizontalLayoutGroup hlg = pillBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            for (int i = 0; i < ings.Count; i++)
            {
                RecipeIngredient ri = ings[i];
                if (ri == null) continue;
                int have = s.GetItemCount(ri.itemId);
                ItemDefinitionSO d = db != null ? db.GetItem(ri.itemId) : null;
                string nm = d != null ? d.displayName : ri.itemId;
                bool met = have >= ri.quantity;
                CreateIngredientPill(pillBar.transform, $"{have}/{ri.quantity} {nm}", met);
            }
        }

        private void AddSellSingleRow(
            int rowIndex, Sprite icon, string title, ItemRarity rarity, string sub,
            int sellPrice, bool unsellable, string btnLabel, bool canAct, Color btnColor, Action onClick)
        {
            const float rowH = 86f;
            GameObject row = BuildRowBase(rowIndex, rowH, icon, rarity);
            PlaceTopLeft(CreateText(row.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                ItemUiHelpers.GetRarityColor(rarity, onLightParchment: false), title).rectTransform, 90f, -14f, 628f, 26f);
            PlaceTopLeft(CreateText(row.transform, "Sub", 14, FontStyle.Normal, TextAnchor.MiddleLeft, ColSubtitleTxt, sub).rectTransform, 90f, -44f, 628f, 24f);

            if (!unsellable && sellPrice > 0)
                BuildPriceBadge(row.transform, new Vector2(728f, -28f), sellPrice, met: true);

            Button actBtn = CreatePositionedButton(row.transform, "ActionBtn", new Vector2(838f, -23f), new Vector2(146f, 40f),
                btnLabel, btnColor, canAct, onClick);
            actBtn.interactable = canAct;
        }

        private void AddSellDualButtonRow(
            int rowIndex, Sprite icon, string title, ItemRarity rarity, string sub, int sellPrice,
            string labelOne, string labelAll, Action onOne, Action onAll)
        {
            const float rowH = 90f;
            GameObject row = BuildRowBase(rowIndex, rowH, icon, rarity);
            PlaceTopLeft(CreateText(row.transform, "Title", 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                ItemUiHelpers.GetRarityColor(rarity, onLightParchment: false), title).rectTransform, 90f, -16f, 590f, 26f);
            PlaceTopLeft(CreateText(row.transform, "Sub", 14, FontStyle.Normal, TextAnchor.MiddleLeft, ColSubtitleTxt, sub).rectTransform, 90f, -46f, 590f, 24f);

            BuildPriceBadge(row.transform, new Vector2(696f, -30f), sellPrice, met: true);
            CreatePositionedButton(row.transform, "BtnOne", new Vector2(806f, -10f), new Vector2(178f, 32f),
                labelOne, new Color(0.48f, 0.25f, 0.16f, 1f), true, onOne);
            CreatePositionedButton(row.transform, "BtnAll", new Vector2(806f, -48f), new Vector2(178f, 32f),
                labelAll, new Color(0.60f, 0.20f, 0.14f, 1f), true, onAll);
        }

        private void BuildPriceBadge(Transform parent, Vector2 topLeft, int amount, bool met)
        {
            GameObject pill = new GameObject("PriceBadge", typeof(RectTransform));
            pill.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)pill.transform, topLeft.x, topLeft.y, 96f, 30f);
            Image bg = pill.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.08f, 0.05f, 0.94f);
            bg.raycastTarget = false;
            Outline ol = pill.AddComponent<Outline>();
            ol.effectColor = met ? new Color(0.76f, 0.58f, 0.26f, 0.78f) : ColShortBorder;
            ol.effectDistance = new Vector2(1f, -1f);

            Sprite coinSp = GetFallbackCoinIcon();
            GameObject cGo = new GameObject("Coin", typeof(RectTransform));
            cGo.transform.SetParent(pill.transform, false);
            PlaceTopLeft((RectTransform)cGo.transform, 7f, -6f, 18f, 18f);
            Image cImg = cGo.AddComponent<Image>();
            cImg.sprite = coinSp;
            cImg.preserveAspect = true;
            cImg.enabled = coinSp != null;
            cImg.raycastTarget = false;

            Text txt = CreateText(pill.transform, "Amt", 14, FontStyle.Bold, TextAnchor.MiddleRight, met ? ColGold : ColShortTxt, $"{amount}g");
            PlaceTopLeft(txt.rectTransform, 26f, -2f, 62f, 26f);
        }

        private void CreateIngredientPill(Transform parent, string label, bool met)
        {
            GameObject pill = new GameObject("IngPill", typeof(RectTransform));
            pill.transform.SetParent(parent, false);
            Image bg = pill.AddComponent<Image>();
            bg.color = met ? ColMetBg : ColShortBg;
            bg.raycastTarget = false;
            Outline ol = pill.AddComponent<Outline>();
            ol.effectColor = met ? ColMetBorder : ColShortBorder;
            ol.effectDistance = new Vector2(1f, -1f);

            Text t = CreateText(pill.transform, "T", 13, FontStyle.Bold, TextAnchor.MiddleCenter, met ? ColMetTxt : ColShortTxt, label);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(t.rectTransform, 6f, 1f, -6f, -1f);

            float prefW = t.preferredWidth;
            float fallbackW = label.Length * 7.8f;
            float w = Mathf.Clamp(Mathf.Max(prefW, fallbackW * 0.85f) + 20f, 84f, 260f);
            ((RectTransform)pill.transform).sizeDelta = new Vector2(w, 26f);
        }

        private void AddLockedTeaserRow(string title, string note)
        {
            GameObject row = new GameObject("LockedRow", typeof(RectTransform));
            row.transform.SetParent(_shopScrollContent, false);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = 68f;
            le.preferredHeight = 68f;
            le.flexibleWidth = 1f;

            Image bg = row.AddComponent<Image>();
            bg.sprite = _whiteSprite;
            bg.color = new Color(0.14f, 0.10f, 0.08f, 0.86f);
            bg.raycastTarget = false;

            Outline ol = row.AddComponent<Outline>();
            ol.effectColor = new Color(0.52f, 0.40f, 0.24f, 0.55f);
            ol.effectDistance = new Vector2(1f, -1f);

            PlaceTopLeft(CreateText(row.transform, "Title", 16, FontStyle.Bold, TextAnchor.MiddleLeft, ColSubtitleTxt, $"🔒  {title}").rectTransform, 22f, -10f, 956f, 26f);
            PlaceTopLeft(CreateText(row.transform, "Note", 14, FontStyle.Italic, TextAnchor.MiddleLeft, ColFooterTxt, note).rectTransform, 22f, -36f, 956f, 24f);
        }

        private void OpenConfirmModal(string title, string body, Action onConfirm)
        {
            _pendingConfirmAction = onConfirm;
            if (_confirmTitleTxt != null) _confirmTitleTxt.text = title;
            if (_confirmBodyTxt != null) _confirmBodyTxt.text = body;
            if (_confirmRoot != null) _confirmRoot.SetActive(true);
            if (_confirmOkBtn != null)
            {
                _confirmOkBtn.onClick.RemoveAllListeners();
                _confirmOkBtn.onClick.AddListener(() =>
                {
                    Action cb = _pendingConfirmAction;
                    CloseConfirmModal();
                    cb?.Invoke();
                });
            }
            if (_confirmCancelBtn != null)
            {
                _confirmCancelBtn.onClick.RemoveAllListeners();
                _confirmCancelBtn.onClick.AddListener(() =>
                {
                    PlayUi(UiSfxId.Click);
                    CloseConfirmModal();
                });
            }
        }

        private void CloseConfirmModal()
        {
            _pendingConfirmAction = null;
            if (_confirmRoot != null) _confirmRoot.SetActive(false);
        }

        private void BuildUiIfNeeded()
        {
            if (_canvas != null) return;
            _theme = UiThemeConfig.LoadOptional();
            _whiteSprite = MakeWhiteSprite();
            _sprWalnutFrame = MakeFramedSprite(64, 64, new Color(0.20f, 0.13f, 0.08f, 0.99f), new Color(0.76f, 0.57f, 0.28f, 0.98f), new Color(0.08f, 0.05f, 0.03f, 0.98f));
            _sprSlotFrame = MakeFramedSprite(48, 48, new Color(0.14f, 0.10f, 0.07f, 0.98f), new Color(0.56f, 0.42f, 0.22f, 0.92f), new Color(0.08f, 0.05f, 0.03f, 0.96f));
            _sprButtonFrame = MakeFramedSprite(48, 32, Color.white, new Color(0.92f, 0.75f, 0.40f, 0.92f), new Color(0.12f, 0.08f, 0.04f, 0.92f));
            _sprParchmentPlate = MakeFramedSprite(64, 48, new Color(0.94f, 0.88f, 0.74f, 0.98f), new Color(0.66f, 0.48f, 0.22f, 0.96f), new Color(0.26f, 0.16f, 0.09f, 0.96f));
            _sprPouchIcon = MakePouchIconSprite();
            _sprSwordIcon = MakeAncientSwordIconSprite();
            _sprBottomFade = MakeBottomFadeSprite();

            GameObject canvasGo = new GameObject("Map1A_Economy_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 108;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _overlayRoot = new GameObject("Economy_Overlay", typeof(RectTransform));
            _overlayRoot.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)_overlayRoot.transform, 0f);
            Image dim = _overlayRoot.AddComponent<Image>();
            dim.sprite = _whiteSprite;
            dim.color = new Color(0.06f, 0.035f, 0.02f, 0.68f);
            dim.raycastTarget = true;

            // === 1. Cozy Compact NPC Action Menu ===
            _actionMenuRoot = new GameObject("ActionMenu_Card", typeof(RectTransform));
            _actionMenuRoot.transform.SetParent(_overlayRoot.transform, false);
            _actionMenuRt = (RectTransform)_actionMenuRoot.transform;
            _actionMenuRt.anchorMin = new Vector2(0.5f, 0.5f);
            _actionMenuRt.anchorMax = new Vector2(0.5f, 0.5f);
            _actionMenuRt.sizeDelta = new Vector2(432f, 160f);
            _actionMenuGroup = _actionMenuRoot.AddComponent<CanvasGroup>();

            Image amBg = _actionMenuRoot.AddComponent<Image>();
            amBg.sprite = (_theme != null && _theme.ui_panel_main_wood != null) ? _theme.ui_panel_main_wood : _sprWalnutFrame;
            amBg.type = Image.Type.Sliced;
            amBg.color = Color.white;
            amBg.raycastTarget = true;
            Shadow amSh = _actionMenuRoot.AddComponent<Shadow>();
            amSh.effectColor = new Color(0.02f, 0.01f, 0.01f, 0.72f);
            amSh.effectDistance = new Vector2(8f, -9f);

            VerticalLayoutGroup avlg = _actionMenuRoot.AddComponent<VerticalLayoutGroup>();
            avlg.padding = new RectOffset(22, 22, 20, 20);
            avlg.spacing = 8f;
            avlg.childControlWidth = true;
            avlg.childControlHeight = false;
            avlg.childForceExpandWidth = true;
            avlg.childForceExpandHeight = false;
            _actionMenuRoot.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Opaque clean dark-walnut backing inset inside carved wood frame so ZERO border texture leaks behind buttons
            GameObject innerBacking = new GameObject("InnerWalnutBacking", typeof(RectTransform));
            innerBacking.transform.SetParent(_actionMenuRoot.transform, false);
            LayoutElement ibLe = innerBacking.AddComponent<LayoutElement>();
            ibLe.ignoreLayout = true;
            Stretch((RectTransform)innerBacking.transform, 15f, 14f, -15f, -14f);
            Image ibImg = innerBacking.AddComponent<Image>();
            ibImg.sprite = _whiteSprite;
            ibImg.color = ColWalnutBacking;
            ibImg.raycastTarget = false;
            Outline ibOl = innerBacking.AddComponent<Outline>();
            ibOl.effectColor = new Color(0.62f, 0.46f, 0.24f, 0.48f);
            ibOl.effectDistance = new Vector2(1.2f, -1.2f);
            innerBacking.transform.SetAsFirstSibling();

            // Parchment NPC Nameplate
            GameObject npPlate = new GameObject("NpcNameplate", typeof(RectTransform));
            npPlate.transform.SetParent(_actionMenuRoot.transform, false);
            npPlate.AddComponent<LayoutElement>().preferredHeight = 78f;
            Image npImg = npPlate.AddComponent<Image>();
            npImg.sprite = _sprParchmentPlate;
            npImg.type = Image.Type.Sliced;
            npImg.raycastTarget = false;

            _actionMenuTitle = CreateText(npPlate.transform, "Title", 20, FontStyle.Bold, TextAnchor.MiddleCenter, ColInk, "");
            PlaceTopLeft(_actionMenuTitle.rectTransform, 12f, -8f, 364f, 28f);
            // Solid espresso brown (#3D2A1A, Bold weight, NO synthetic italic thinning) so greeting stays crisp on parchment
            _actionMenuGreeting = CreateText(npPlate.transform, "Greeting", 14, FontStyle.Bold, TextAnchor.MiddleCenter, ColGreetingInk, "");
            _actionMenuGreeting.font = GameFontProvider.UiBoldFont;
            _actionMenuGreeting.fontStyle = FontStyle.Normal;
            _actionMenuGreeting.horizontalOverflow = HorizontalWrapMode.Wrap;
            _actionMenuGreeting.verticalOverflow = VerticalWrapMode.Overflow;
            _actionMenuGreeting.lineSpacing = 1.08f;
            PlaceTopLeft(_actionMenuGreeting.rectTransform, 16f, -36f, 356f, 38f);

            GameObject btnBox = new GameObject("Buttons", typeof(RectTransform));
            btnBox.transform.SetParent(_actionMenuRoot.transform, false);
            VerticalLayoutGroup bvlg = btnBox.AddComponent<VerticalLayoutGroup>();
            bvlg.padding = new RectOffset(2, 2, 2, 2);
            bvlg.spacing = 6f;
            bvlg.childControlWidth = true;
            bvlg.childControlHeight = false;
            bvlg.childForceExpandWidth = true;
            bvlg.childForceExpandHeight = false;
            btnBox.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _actionButtonContainer = btnBox.transform;

            // === 2. Crafted Wood-and-Gold Shop / Forge / Alchemy Panel ===
            _shopPanelRoot = new GameObject("Shop_Panel", typeof(RectTransform));
            _shopPanelRoot.transform.SetParent(_overlayRoot.transform, false);
            _shopPanelRt = (RectTransform)_shopPanelRoot.transform;
            _shopPanelRt.anchorMin = new Vector2(0.5f, 0.5f);
            _shopPanelRt.anchorMax = new Vector2(0.5f, 0.5f);
            _shopPanelRt.sizeDelta = new Vector2(1080f, 728f);
            _shopPanelGroup = _shopPanelRoot.AddComponent<CanvasGroup>();

            Image spBg = _shopPanelRoot.AddComponent<Image>();
            spBg.sprite = _sprWalnutFrame;
            spBg.type = Image.Type.Sliced;
            spBg.color = Color.white;
            spBg.raycastTarget = true;
            Shadow spSh = _shopPanelRoot.AddComponent<Shadow>();
            spSh.effectColor = new Color(0.02f, 0.01f, 0.01f, 0.78f);
            spSh.effectDistance = new Vector2(10f, -12f);

            // Inner thin antique-gold border trim
            GameObject trim = new GameObject("InnerGoldTrim", typeof(RectTransform));
            trim.transform.SetParent(_shopPanelRoot.transform, false);
            Stretch((RectTransform)trim.transform, 8f);
            Image trimImg = trim.AddComponent<Image>();
            trimImg.color = Color.clear;
            trimImg.raycastTarget = false;
            Outline trimOl = trim.AddComponent<Outline>();
            trimOl.effectColor = new Color(0.84f, 0.66f, 0.34f, 0.36f);
            trimOl.effectDistance = new Vector2(1.2f, -1.2f);

            // Header Ribbon Plate
            GameObject hdrPlate = new GameObject("HeaderPlate", typeof(RectTransform));
            hdrPlate.transform.SetParent(_shopPanelRoot.transform, false);
            PlaceTopLeft((RectTransform)hdrPlate.transform, 20f, -16f, 1040f, 74f);
            Image hpImg = hdrPlate.AddComponent<Image>();
            hpImg.color = new Color(0.14f, 0.09f, 0.05f, 0.96f);
            hpImg.raycastTarget = false;
            Outline hpOl = hdrPlate.AddComponent<Outline>();
            hpOl.effectColor = ColGoldTrim;
            hpOl.effectDistance = new Vector2(1.5f, -1.5f);

            _shopTitleTxt = CreateText(hdrPlate.transform, "Title", 23, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, "");
            PlaceTopLeft(_shopTitleTxt.rectTransform, 20f, -8f, 720f, 30f);
            _shopSubtitleTxt = CreateText(hdrPlate.transform, "Sub", 15, FontStyle.Italic, TextAnchor.MiddleLeft, ColSubtitleTxt, "");
            PlaceTopLeft(_shopSubtitleTxt.rectTransform, 20f, -40f, 728f, 26f);

            // Crisp top-right Gold Pill Badge
            GameObject goldPill = new GameObject("GoldHeader", typeof(RectTransform));
            goldPill.transform.SetParent(hdrPlate.transform, false);
            PlaceTopLeft((RectTransform)goldPill.transform, 774f, -18f, 198f, 38f);
            Image gpBg = goldPill.AddComponent<Image>();
            gpBg.color = ColWalnutDeep;
            gpBg.raycastTarget = false;
            Outline gpOl = goldPill.AddComponent<Outline>();
            gpOl.effectColor = ColGoldTrim;
            gpOl.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject gcGo = new GameObject("Coin", typeof(RectTransform));
            gcGo.transform.SetParent(goldPill.transform, false);
            PlaceTopLeft((RectTransform)gcGo.transform, 12f, -7f, 24f, 24f);
            _shopCoinImg = gcGo.AddComponent<Image>();
            _shopCoinImg.preserveAspect = true;
            _shopCoinImg.raycastTarget = false;

            _shopGoldTxt = CreateText(goldPill.transform, "GoldTxt", 16, FontStyle.Bold, TextAnchor.MiddleRight, ColGold, "0 Vàng");
            PlaceTopLeft(_shopGoldTxt.rectTransform, 40f, -4f, 144f, 30f);

            // Small tactile [×] close button
            CreatePositionedButton(hdrPlate.transform, "Btn_Close", new Vector2(986f, -18f), new Vector2(38f, 38f),
                "×", new Color(0.54f, 0.20f, 0.16f, 1f), true, () => CloseAllInternal(playSfx: true));

            // Recessed Scroll List (tall enough for all 4 potions + Túi Dược Phẩm on 1080p; shrinks cleanly in Forge to show bottom Tooltip Strip!)
            GameObject scroll = new GameObject("Shop_Scroll", typeof(RectTransform));
            scroll.transform.SetParent(_shopPanelRoot.transform, false);
            _shopScrollRt = (RectTransform)scroll.transform;
            PlaceTopLeft(_shopScrollRt, 20f, -100f, 1040f, 580f);
            Image scrBg = scroll.AddComponent<Image>();
            scrBg.sprite = _sprSlotFrame;
            scrBg.type = Image.Type.Sliced;
            scrBg.color = Color.white;
            scrBg.raycastTarget = true;
            _shopScrollRect = scroll.AddComponent<ScrollRect>();
            _shopScrollRect.horizontal = false;
            _shopScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _shopScrollRect.scrollSensitivity = 36f;

            GameObject vp = new GameObject("Viewport", typeof(RectTransform));
            vp.transform.SetParent(scroll.transform, false);
            _shopScrollViewport = (RectTransform)vp.transform;
            Stretch(_shopScrollViewport, 10f, 10f, -24f, -10f);
            vp.AddComponent<RectMask2D>();
            _shopScrollRect.viewport = _shopScrollViewport;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(vp.transform, false);
            _shopScrollContent = (RectTransform)content.transform;
            _shopScrollContent.anchorMin = new Vector2(0f, 1f);
            _shopScrollContent.anchorMax = new Vector2(1f, 1f);
            _shopScrollContent.pivot = new Vector2(0.5f, 1f);
            _shopScrollContent.anchoredPosition = Vector2.zero;
            _shopScrollContent.sizeDelta = Vector2.zero;
            VerticalLayoutGroup cvlg = content.AddComponent<VerticalLayoutGroup>();
            cvlg.padding = new RectOffset(6, 6, 6, 8);
            cvlg.spacing = 8f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = false;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _shopScrollRect.content = _shopScrollContent;

            // Subtle antique-gold vertical Scrollbar (only visible when rows overflow, e.g., Forge!)
            GameObject sbGo = new GameObject("Scrollbar_Vertical", typeof(RectTransform));
            sbGo.transform.SetParent(scroll.transform, false);
            RectTransform sbrt = (RectTransform)sbGo.transform;
            sbrt.anchorMin = new Vector2(1f, 0f);
            sbrt.anchorMax = new Vector2(1f, 1f);
            sbrt.pivot = new Vector2(1f, 0.5f);
            sbrt.offsetMin = new Vector2(-18f, 12f);
            sbrt.offsetMax = new Vector2(-8f, -12f);
            Image sbTrack = sbGo.AddComponent<Image>();
            sbTrack.sprite = _whiteSprite;
            sbTrack.color = new Color(0.10f, 0.07f, 0.04f, 0.88f);
            sbTrack.raycastTarget = true;

            GameObject slideArea = new GameObject("SlidingArea", typeof(RectTransform));
            slideArea.transform.SetParent(sbGo.transform, false);
            Stretch((RectTransform)slideArea.transform, 1f);
            GameObject handleGo = new GameObject("Handle", typeof(RectTransform));
            handleGo.transform.SetParent(slideArea.transform, false);
            Stretch((RectTransform)handleGo.transform, 0f);
            Image hImg = handleGo.AddComponent<Image>();
            hImg.sprite = _whiteSprite;
            hImg.color = new Color(0.79f, 0.62f, 0.32f, 0.90f);
            hImg.raycastTarget = true;

            Scrollbar vBar = sbGo.AddComponent<Scrollbar>();
            vBar.direction = Scrollbar.Direction.BottomToTop;
            vBar.targetGraphic = hImg;
            vBar.handleRect = (RectTransform)handleGo.transform;
            _shopScrollRect.verticalScrollbar = vBar;
            _shopScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            _shopScrollRect.onValueChanged.AddListener(_ => UpdateScrollFadeCue());

            // Subtle bottom fade cue when additional rows lie below viewport
            _shopScrollFadeBottom = new GameObject("BottomFadeCue", typeof(RectTransform));
            _shopScrollFadeBottom.transform.SetParent(scroll.transform, false);
            RectTransform fbrt = (RectTransform)_shopScrollFadeBottom.transform;
            fbrt.anchorMin = new Vector2(0f, 0f);
            fbrt.anchorMax = new Vector2(1f, 0f);
            fbrt.pivot = new Vector2(0.5f, 0f);
            fbrt.offsetMin = new Vector2(10f, 10f);
            fbrt.offsetMax = new Vector2(-24f, 44f);
            Image fbImg = _shopScrollFadeBottom.AddComponent<Image>();
            fbImg.sprite = _sprBottomFade;
            fbImg.color = Color.white;
            fbImg.raycastTarget = false;
            _shopScrollFadeBottom.SetActive(false);

            // Clean minimal footer hint
            Text hint = CreateText(_shopPanelRoot.transform, "Footer", 15, FontStyle.Normal, TextAnchor.MiddleCenter, ColFooterTxt, "[ESC] Đóng · [Click] Thao tác");
            PlaceTopLeft(hint.rectTransform, 20f, -688f, 1040f, 28f);

            // Clint-style Forge Bottom Material Tooltip / Preview Strip (shown strictly on Forge tab)
            _forgeTooltipRoot = new GameObject("Forge_TooltipStrip", typeof(RectTransform));
            _forgeTooltipRoot.transform.SetParent(_shopPanelRoot.transform, false);
            PlaceTopLeft((RectTransform)_forgeTooltipRoot.transform, 20f, -514f, 1040f, 166f);
            Image ftBg = _forgeTooltipRoot.AddComponent<Image>();
            ftBg.sprite = _whiteSprite;
            ftBg.color = new Color(0.11f, 0.08f, 0.05f, 0.96f);
            ftBg.raycastTarget = false;
            Outline ftOl = _forgeTooltipRoot.AddComponent<Outline>();
            ftOl.effectColor = ColGoldTrim;
            ftOl.effectDistance = new Vector2(1.4f, -1.4f);

            _forgeTooltipTitleTxt = CreateText(_forgeTooltipRoot.transform, "TipTitle", 16, FontStyle.Bold, TextAnchor.MiddleLeft, ColGold, "CÔNG THỨC:");
            PlaceTopLeft(_forgeTooltipTitleTxt.rectTransform, 18f, -10f, 520f, 24f);

            _forgeBramReplyTxt = CreateText(_forgeTooltipRoot.transform, "BramReply", 14, FontStyle.Italic, TextAnchor.MiddleRight, new Color(0.95f, 0.85f, 0.62f, 1f), _lastBramReply);
            PlaceTopLeft(_forgeBramReplyTxt.rectTransform, 500f, -10f, 522f, 24f);

            GameObject pillHost = new GameObject("ForgeIngPills", typeof(RectTransform));
            pillHost.transform.SetParent(_forgeTooltipRoot.transform, false);
            PlaceTopLeft((RectTransform)pillHost.transform, 18f, -40f, 1004f, 32f);
            HorizontalLayoutGroup phlg = pillHost.AddComponent<HorizontalLayoutGroup>();
            phlg.spacing = 8f;
            phlg.childAlignment = TextAnchor.MiddleLeft;
            phlg.childControlWidth = false;
            phlg.childControlHeight = false;
            phlg.childForceExpandWidth = false;
            phlg.childForceExpandHeight = false;
            _forgeTooltipPillContainer = pillHost.transform;

            _forgeTooltipDescTxt = CreateText(_forgeTooltipRoot.transform, "TipDesc", 15, FontStyle.Normal, TextAnchor.MiddleLeft, ColSubtitleTxt, "");
            PlaceTopLeft(_forgeTooltipDescTxt.rectTransform, 18f, -80f, 1004f, 72f);
            _forgeTooltipRoot.SetActive(false);

            // Overlay particle layer for Forge 1-click anvil sparks (raycastTarget = false)
            GameObject spLayer = new GameObject("ForgeSparkLayer", typeof(RectTransform));
            spLayer.transform.SetParent(_shopPanelRoot.transform, false);
            Stretch((RectTransform)spLayer.transform, 0f);
            _forgeSparkLayer = spLayer.transform;

            // Cozy Inn Rest sunrise transition fade + "Sáng hôm sau · 06:00" parchment subtitle
            GameObject innGo = new GameObject("InnRestFade", typeof(RectTransform));
            innGo.transform.SetParent(_canvas.transform, false);
            Stretch((RectTransform)innGo.transform, 0f);
            _innFadeOverlay = innGo.AddComponent<Image>();
            _innFadeOverlay.sprite = _whiteSprite;
            _innFadeOverlay.color = new Color(0.055f, 0.039f, 0.035f, 0f);
            _innFadeOverlay.raycastTarget = false;

            _innSubtitleTxt = CreateText(innGo.transform, "InnMorningSubtitle", 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Color(0.97f, 0.91f, 0.72f, 0f), "Sáng hôm sau · 06:00");
            RectTransform isrt = _innSubtitleTxt.rectTransform;
            isrt.anchorMin = new Vector2(0.5f, 0.5f);
            isrt.anchorMax = new Vector2(0.5f, 0.5f);
            isrt.sizeDelta = new Vector2(680f, 54f);
            isrt.anchoredPosition = Vector2.zero;
            innGo.SetActive(false);

            GameObject sunGo = new GameObject("InnSunriseWash", typeof(RectTransform));
            sunGo.transform.SetParent(_canvas.transform, false);
            Stretch((RectTransform)sunGo.transform, 0f);
            _innSunriseWash = sunGo.AddComponent<Image>();
            _innSunriseWash.sprite = _whiteSprite;
            _innSunriseWash.color = new Color(1.0f, 0.90f, 0.60f, 0f);
            _innSunriseWash.raycastTarget = false;
            sunGo.SetActive(false);

            // Forge +2 Masterwork emerald-gold reveal banner (strictly raycastTarget = false, non-blocking!)
            _masterworkBannerRoot = new GameObject("ForgeMasterworkBanner", typeof(RectTransform));
            _masterworkBannerRoot.transform.SetParent(_canvas.transform, false);
            RectTransform mbrt = (RectTransform)_masterworkBannerRoot.transform;
            mbrt.anchorMin = new Vector2(0.5f, 1f);
            mbrt.anchorMax = new Vector2(0.5f, 1f);
            mbrt.pivot = new Vector2(0.5f, 1f);
            mbrt.anchoredPosition = new Vector2(0f, -66f);
            mbrt.sizeDelta = new Vector2(660f, 84f);
            _masterworkBannerCg = _masterworkBannerRoot.AddComponent<CanvasGroup>();
            _masterworkBannerCg.blocksRaycasts = false;
            _masterworkBannerCg.interactable = false;
            Image mbBg = _masterworkBannerRoot.AddComponent<Image>();
            mbBg.sprite = _whiteSprite;
            mbBg.color = new Color(0.06f, 0.16f, 0.11f, 0.94f);
            mbBg.raycastTarget = false;
            Outline mbOl = _masterworkBannerRoot.AddComponent<Outline>();
            mbOl.effectColor = new Color(0.32f, 0.92f, 0.56f, 0.96f);
            mbOl.effectDistance = new Vector2(2f, -2f);

            _masterworkTitleTxt = CreateText(_masterworkBannerRoot.transform, "MwTitle", 24, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Color(0.72f, 1.00f, 0.82f, 1f), "KIẾM CỔ +2 · KIẾM KHÍ XANH LỤC");
            PlaceTopLeft(_masterworkTitleTxt.rectTransform, 14f, -10f, 632f, 34f);
            _masterworkSubTxt = CreateText(_masterworkBannerRoot.transform, "MwSub", 15, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Color(0.96f, 0.90f, 0.72f, 1f), "Tuyệt tác lò rèn Mộc Khê · Đánh thức linh khí cổ xưa");
            PlaceTopLeft(_masterworkSubTxt.rectTransform, 14f, -46f, 632f, 26f);
            _masterworkBannerRoot.SetActive(false);

            // Inline confirmation overlay for selling Rare / Equipment items
            _confirmRoot = new GameObject("Confirm_Overlay", typeof(RectTransform));
            _confirmRoot.transform.SetParent(_overlayRoot.transform, false);
            Stretch((RectTransform)_confirmRoot.transform, 0f);
            Image cDim = _confirmRoot.AddComponent<Image>();
            cDim.color = new Color(0.04f, 0.02f, 0.02f, 0.72f);
            cDim.raycastTarget = true;

            GameObject cCard = new GameObject("Card", typeof(RectTransform));
            cCard.transform.SetParent(_confirmRoot.transform, false);
            RectTransform ccrt = (RectTransform)cCard.transform;
            ccrt.anchorMin = new Vector2(0.5f, 0.5f);
            ccrt.anchorMax = new Vector2(0.5f, 0.5f);
            ccrt.sizeDelta = new Vector2(520f, 214f);
            Image ccBg = cCard.AddComponent<Image>();
            ccBg.sprite = _sprWalnutFrame;
            ccBg.type = Image.Type.Sliced;
            ccBg.raycastTarget = true;

            _confirmTitleTxt = CreateText(cCard.transform, "Title", 20, FontStyle.Bold, TextAnchor.MiddleCenter, ColGold, "XÁC NHẬN");
            PlaceTopLeft(_confirmTitleTxt.rectTransform, 20f, -20f, 480f, 32f);
            _confirmBodyTxt = CreateText(cCard.transform, "Body", 16, FontStyle.Normal, TextAnchor.MiddleCenter, ColCream, "");
            PlaceTopLeft(_confirmBodyTxt.rectTransform, 28f, -64f, 464f, 66f);
            _confirmOkBtn = CreatePositionedButton(cCard.transform, "BtnOk", new Vector2(60f, -144f), new Vector2(180f, 42f), "Xác nhận", new Color(0.56f, 0.22f, 0.16f, 1f), true, null);
            _confirmCancelBtn = CreatePositionedButton(cCard.transform, "BtnCancel", new Vector2(280f, -144f), new Vector2(180f, 42f), "Hủy", new Color(0.28f, 0.24f, 0.20f, 1f), true, null);

            _confirmRoot.SetActive(false);
            _actionMenuRoot.SetActive(false);
            _shopPanelRoot.SetActive(false);
            _overlayRoot.SetActive(false);
        }

        private Button CreateActionChoiceButton(Transform parent, string name, string label, float height, Color fill)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            Image img = go.AddComponent<Image>();
            img.sprite = _sprButtonFrame;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = fill;
            cb.highlightedColor = Color.Lerp(fill, new Color(1.0f, 0.88f, 0.56f, 1f), 0.28f);
            cb.pressedColor = fill * new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            // Tight inline diamond + label row centered cleanly inside button (no floating upper-left glyph!)
            GameObject row = new GameObject("LabelRow", typeof(RectTransform));
            row.transform.SetParent(go.transform, false);
            Stretch((RectTransform)row.transform, 14f, 0f, -14f, 0f);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject dGo = new GameObject("Diamond", typeof(RectTransform));
            dGo.transform.SetParent(row.transform, false);
            RectTransform drt = (RectTransform)dGo.transform;
            drt.sizeDelta = new Vector2(8f, 8f);
            drt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image dImg = dGo.AddComponent<Image>();
            dImg.sprite = _whiteSprite;
            dImg.color = new Color(0.95f, 0.79f, 0.42f, 0.78f);
            dImg.raycastTarget = false;

            HoverDiamondHandler hov = go.AddComponent<HoverDiamondHandler>();
            hov.diamondImg = dImg;
            hov.normalCol = new Color(0.95f, 0.79f, 0.42f, 0.78f);
            hov.hoverCol = new Color(1.0f, 0.92f, 0.56f, 1.0f);

            Text t = CreateText(row.transform, "Lbl", 16, FontStyle.Bold, TextAnchor.MiddleCenter, ColCream, label);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.sizeDelta = new Vector2(Mathf.Max(48f, t.preferredWidth + 4f), height - 8f);
            return btn;
        }

        private Button CreatePositionedButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, Color fill, bool enabled, Action onClick, Color? disabledTextColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PlaceTopLeft((RectTransform)go.transform, pos.x, pos.y, size.x, size.y);
            Image img = go.AddComponent<Image>();
            img.sprite = _sprButtonFrame;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = fill;
            cb.highlightedColor = Color.Lerp(fill, new Color(1.0f, 0.90f, 0.62f, 1f), 0.25f);
            cb.pressedColor = fill * new Color(0.76f, 0.76f, 0.76f, 1f);
            cb.disabledColor = disabledTextColor.HasValue ? fill : new Color(0.32f, 0.29f, 0.25f, 0.88f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.interactable = enabled;
            btn.onClick.RemoveAllListeners();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            Color labelCol = enabled ? ColCream : (disabledTextColor.HasValue ? disabledTextColor.Value : ColMuted);
            Text t = CreateText(go.transform, "Lbl", 15, FontStyle.Bold, TextAnchor.MiddleCenter, labelCol, label);
            Stretch(t.rectTransform, 4f);
            return btn;
        }

        private static Text CreateText(Transform parent, string name, int size, FontStyle style, TextAnchor align, Color color, string text)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CrispUiText t = go.AddComponent<CrispUiText>();
            t.font = (style & FontStyle.Bold) != 0 ? GameFontProvider.UiBoldFont : GameFontProvider.UiBodyFont;
            t.fontSize = size;
            t.fontStyle = (style & FontStyle.Italic) != 0 ? FontStyle.Italic : FontStyle.Normal;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        private Sprite MakeWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.filterMode = FilterMode.Point;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite MakeFramedSprite(int w, int h, Color fill, Color trim, Color outer)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    if (dx + dy == 0) tex.SetPixel(x, y, Color.clear);
                    else if (dx == 0 || dy == 0 || dx + dy == 1) tex.SetPixel(x, y, outer);
                    else if (dx <= 2 || dy <= 2) tex.SetPixel(x, y, trim);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite MakePouchIconSprite()
        {
            const int n = 24;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color clear = Color.clear;
            Color ink = new Color(0.18f, 0.11f, 0.06f, 1f);
            Color leatherDark = new Color(0.42f, 0.24f, 0.12f, 1f);
            Color leatherMid = new Color(0.60f, 0.36f, 0.18f, 1f);
            Color leatherHi = new Color(0.74f, 0.49f, 0.26f, 1f);
            Color gold = new Color(0.95f, 0.78f, 0.32f, 1f);
            Color goldHi = new Color(1.00f, 0.91f, 0.58f, 1f);

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    Color c = clear;
                    // Pouch belly (oval lower body)
                    float bx = (x - 11.5f) / 7.2f;
                    float by = (y - 8.2f) / 6.3f;
                    float bd = bx * bx + by * by;
                    bool inBody = bd <= 1.0f && y >= 2 && y <= 14;
                    bool bodyEdge = inBody && bd >= 0.72f;

                    // Flared ruffled top above drawstring
                    bool inTop = y >= 16 && y <= 20 && Mathf.Abs(x - 11.5f) <= (3.2f + (y - 16) * 0.6f);
                    bool topEdge = inTop && (y == 20 || Mathf.Abs(x - 11.5f) >= (2.2f + (y - 16) * 0.6f));

                    // Drawstring neck
                    bool inNeck = y >= 14 && y <= 15 && x >= 8 && x <= 15;

                    if (inBody)
                    {
                        if (bodyEdge || y == 2) c = ink;
                        else if (x <= 10 && y >= 9) c = leatherHi;
                        else if (x >= 15 || y <= 5) c = leatherDark;
                        else c = leatherMid;
                    }
                    else if (inTop)
                    {
                        c = topEdge ? ink : (x <= 11 ? leatherHi : leatherMid);
                    }

                    if (inNeck)
                    {
                        c = (x == 8 || x == 15) ? ink : (y == 15 ? goldHi : gold);
                    }

                    // Gold front clasp emblem
                    if ((x == 11 || x == 12) && (y == 8 || y == 9))
                        c = (y == 9 && x == 11) ? goldHi : gold;
                    else if (x >= 10 && x <= 13 && y >= 7 && y <= 10 && (x == 10 || x == 13 || y == 7 || y == 10))
                        c = ink;

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 24f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite MakeAncientSwordIconSprite()
        {
            const int n = 24;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color clear = Color.clear;
            Color ink = new Color(0.14f, 0.16f, 0.22f, 1f);
            Color bladeEdge = new Color(0.84f, 0.98f, 1.00f, 1f);
            Color bladeMid = new Color(0.46f, 0.86f, 0.94f, 1f);
            Color bladeCore = new Color(0.28f, 0.58f, 0.72f, 1f);
            Color gold = new Color(0.94f, 0.77f, 0.34f, 1f);
            Color goldHi = new Color(1.00f, 0.92f, 0.58f, 1f);
            Color grip = new Color(0.44f, 0.25f, 0.14f, 1f);

            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, clear);

            // Diagonal blade from (8,8) to (20,20)
            for (int i = 0; i <= 12; i++)
            {
                int bx = 8 + i;
                int by = 8 + i;
                tex.SetPixel(bx, by, bladeMid);
                if (i < 12)
                {
                    if (bx - 1 >= 0 && by <= 23) tex.SetPixel(bx - 1, by, bladeEdge);
                    if (bx <= 23 && by - 1 >= 0) tex.SetPixel(bx, by - 1, bladeCore);
                    if (bx - 2 >= 0 && by <= 23) tex.SetPixel(bx - 2, by, ink);
                    if (bx <= 23 && by - 2 >= 0) tex.SetPixel(bx, by - 2, ink);
                }
                else
                {
                    if (bx + 1 < n && by + 1 < n) tex.SetPixel(bx + 1, by + 1, bladeEdge);
                    if (bx + 1 < n) tex.SetPixel(bx + 1, by, ink);
                    if (by + 1 < n) tex.SetPixel(bx, by + 1, ink);
                }
            }
            // Tip cap
            tex.SetPixel(21, 21, ink);
            // Crossguard
            int[,] guard = { {6,10},{7,9},{8,8},{9,7},{10,6},{7,10},{9,8},{10,7} };
            for (int k = 0; k < guard.GetLength(0); k++)
                tex.SetPixel(guard[k, 0], guard[k, 1], (k == 0 || k == 4) ? goldHi : gold);
            // Grip & Pommel
            for (int i = 1; i <= 4; i++)
            {
                int gx = 8 - i;
                int gy = 8 - i;
                tex.SetPixel(gx, gy, i == 4 ? goldHi : grip);
                if (gx - 1 >= 0) tex.SetPixel(gx - 1, gy, ink);
                if (gy - 1 >= 0) tex.SetPixel(gx, gy - 1, ink);
            }
            tex.SetPixel(3, 3, ink);
            tex.SetPixel(4, 3, gold);
            tex.SetPixel(3, 4, goldHi);

            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 24f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private Sprite MakeBottomFadeSprite()
        {
            const int h = 32;
            Texture2D tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float t = 1f - (float)y / (h - 1);
                Color c = new Color(0.10f, 0.06f, 0.04f, t * t * 0.85f);
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static void EnsureEventSystem()
        {
            EventSystem[] all = FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EventSystem keep = null;
            if (all != null && all.Length > 0)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject.scene.name != "DontDestroyOnLoad") { keep = all[i]; break; }
                }
                if (keep == null) keep = all[0];
                for (int i = 0; i < all.Length; i++)
                    if (all[i] != null && all[i] != keep) Destroy(all[i].gameObject);
            }
            if (keep == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                DontDestroyOnLoad(esGo);
            }
            else if (keep.GetComponent<InputSystemUIInputModule>() == null)
            {
                BaseInputModule legacy = keep.GetComponent<BaseInputModule>();
                if (legacy != null) Destroy(legacy);
                keep.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void PlayUi(UiSfxId id) => GameAudioManager.Instance?.PlayUiSfx(id);

        private void BuildAudioClips()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _anvilClip = SynthTone(1240f, 520f, 0.22f, metallic: true);
            _coinClip = SynthTone(920f, 1380f, 0.14f, metallic: false);
            _craftClip = SynthTone(540f, 820f, 0.20f, metallic: false);
            _pouchClip = SynthLeatherChime();
            _morningChimeClip = SynthMorningLullabyChime();
        }

        private static AudioClip SynthMorningLullabyChime()
        {
            const int sr = 22050;
            const float dur = 0.78f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] d = new float[n];
            // Warm sunrise pentatonic harp arpeggio (C5 -> E5 -> G5 -> B5 -> C6)
            float[] freqs = { 523.25f, 659.25f, 783.99f, 987.77f, 1046.50f };
            float[] starts = { 0.00f, 0.11f, 0.22f, 0.34f, 0.45f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float dt = t - starts[k];
                    if (dt < 0f) continue;
                    float env = Mathf.Clamp01(dt * 45f) * Mathf.Exp(-dt * 4.4f);
                    sum += (Mathf.Sin(2f * Mathf.PI * freqs[k] * dt) * 0.72f +
                            Mathf.Sin(2f * Mathf.PI * freqs[k] * 2f * dt) * 0.18f) * env;
                }
                d[i] = Mathf.Clamp(sum * 0.34f, -0.9f, 0.9f);
            }
            AudioClip clip = AudioClip.Create("EconSfx_MorningDawnChime", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }

        private static AudioClip SynthLeatherChime()
        {
            const int sr = 22050;
            const float dur = 0.28f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] d = new float[n];
            System.Random rng = new System.Random(1337);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float u = (float)i / n;
                // Soft leather rustle at start transitioning into a warm golden chime
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-u * 14f) * (u < 0.28f ? 0.22f : 0f);
                float freq = u < 0.35f ? 660f : 990f;
                float chime = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Clamp01((u - 0.12f) * 18f) * Mathf.Exp(-Mathf.Max(0f, u - 0.12f) * 5.2f) * 0.48f;
                d[i] = Mathf.Clamp(noise + chime, -0.9f, 0.9f);
            }
            AudioClip clip = AudioClip.Create("EconSfx_PouchUpgrade", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }

        private void PlayCustomSound(AudioClip clip, float baseVol)
        {
            if (_sfxSource == null || clip == null) return;
            float now = Time.unscaledTime;
            if ((now - _lastEconSfxUnscaled) < 0.06f) return;
            _lastEconSfxUnscaled = now;
            float vol = GameAudioManager.Instance != null
                ? GameAudioManager.Instance.MasterVolume * GameAudioManager.Instance.SfxVolume * baseVol
                : baseVol * 0.8f;
            _sfxSource.pitch = UnityEngine.Random.Range(0.93f, 1.07f);
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(vol));
        }

        private static AudioClip SynthTone(float f0, float f1, float dur, bool metallic)
        {
            const int sr = 22050;
            int n = Mathf.Max(256, Mathf.RoundToInt(sr * dur));
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float u = (float)i / n;
                float freq = metallic ? f0 : (u < 0.4f ? f0 : f1);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                if (metallic) wave = wave * 0.6f + Mathf.Sin(2f * Mathf.PI * f1 * 2.4f * t) * 0.4f;
                float env = Mathf.Clamp01(u * 40f) * Mathf.Exp(-u * (metallic ? 5.2f : 7.0f));
                d[i] = wave * env * 0.6f;
            }
            AudioClip clip = AudioClip.Create($"EconSfx_{Mathf.RoundToInt(f0)}", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
