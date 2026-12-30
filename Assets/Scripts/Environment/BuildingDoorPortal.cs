using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Seamless doorway interactable connecting Map 1A building exteriors &lt;-&gt; cutaway InteriorRoomController chambers:
    /// - Supports [E] key + direct Left-Click within range + optional south step-out auto-exit trigger (with grace).
    /// - Mirrors active Quest (! / ?) AND Tracked Objective (◆) markers from linked indoor VillageNpcInteractable
    ///   strictly above the building door lintel / roof eave (AtmosphereFX sortingOrder 46) with runtime Awake re-bind!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingDoorPortal : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private bool isExitDoor;
        [SerializeField] private InteriorRoomController targetRoom;
        [SerializeField] private Vector3 destinationPos;
        [SerializeField] private string promptLabel = "[E] Vào Trong";
        [SerializeField] private float interactRadius = 1.35f;
        [SerializeField] private VillageNpcInteractable mirroredIndoorNpc;
        [SerializeField] private float badgeHeightOffset = 2.20f;

        private SpriteRenderer _doorBadgeSr;
        private SpriteRenderer _doorBadgeHaloSr;
        private Transform _doorBadgeTf;
        private Vector3 _badgeBaseScale = new Vector3(0.76f, 0.76f, 1f);
        private int _lastMirroredState = -1;

        public void ConfigureEntrance(
            InteriorRoomController room,
            string label,
            VillageNpcInteractable indoorNpc,
            float heightOffset = 2.20f)
        {
            isExitDoor = false;
            targetRoom = room;
            promptLabel = label;
            mirroredIndoorNpc = indoorNpc;
            badgeHeightOffset = Mathf.Max(1.45f, heightOffset);
            EnsureTriggerCollider(new Vector2(1.45f, 1.15f));
            EnsureBadgeRenderer();
        }

        public void ConfigureExit(InteriorRoomController room, Vector3 outdoorReturnPos, string label = "[E] Ra Ngoài")
        {
            isExitDoor = true;
            targetRoom = room;
            destinationPos = outdoorReturnPos;
            promptLabel = label;
            EnsureTriggerCollider(new Vector2(1.65f, 1.05f));
        }

        private void Awake()
        {
            if (!isExitDoor)
            {
                if (mirroredIndoorNpc == null && targetRoom != null)
                {
                    mirroredIndoorNpc = targetRoom.GetComponentInChildren<VillageNpcInteractable>(true);
                }
                EnsureBadgeRenderer();
            }
        }

        private void OnEnable()
        {
            if (!Application.isPlaying || isExitDoor) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SubscribeEvents();
        }

        private void Start()
        {
            if (!Application.isPlaying || isExitDoor) return;
            if (mirroredIndoorNpc == null && targetRoom != null)
            {
                mirroredIndoorNpc = targetRoom.GetComponentInChildren<VillageNpcInteractable>(true);
            }
            EnsureBadgeRenderer();
            SubscribeEvents();
            ForceRefreshBadge();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (QuestSystem.HasInstance)
            {
                QuestSystem.Instance.OnQuestsChanged -= ForceRefreshBadge;
                QuestSystem.Instance.OnQuestsChanged += ForceRefreshBadge;
            }
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= ForceRefreshBadge;
                PlayerProgressState.Instance.OnSwordAcquired += ForceRefreshBadge;
                PlayerProgressState.Instance.OnStatsChanged -= ForceRefreshBadge;
                PlayerProgressState.Instance.OnStatsChanged += ForceRefreshBadge;
            }
        }

        private void UnsubscribeEvents()
        {
            if (QuestSystem.HasInstance)
                QuestSystem.Instance.OnQuestsChanged -= ForceRefreshBadge;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnSwordAcquired -= ForceRefreshBadge;
                PlayerProgressState.Instance.OnStatsChanged -= ForceRefreshBadge;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ForceRefreshBadge();
        }

        public void ForceRefreshBadge()
        {
            if (!Application.isPlaying || isExitDoor) return;
            _lastMirroredState = -1;
            UpdateDoorwayQuestBadge();
        }

        private void EnsureTriggerCollider(Vector2 size)
        {
            BoxCollider2D bc;
            if (!TryGetComponent<BoxCollider2D>(out bc))
                bc = gameObject.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = size;
        }

        private void EnsureBadgeRenderer()
        {
            if (isExitDoor) return;
            float baseY = badgeHeightOffset > 0.25f ? badgeHeightOffset : 2.20f;
            Transform existing = transform.Find("_DoorQuestBadge");
            GameObject go = existing != null ? existing.gameObject : new GameObject("_DoorQuestBadge");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, baseY, 0f);
            _doorBadgeTf = go.transform;

            if (!go.TryGetComponent<SpriteRenderer>(out _doorBadgeSr))
                _doorBadgeSr = go.AddComponent<SpriteRenderer>();
            _doorBadgeSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _doorBadgeSr.sortingLayerName = "AtmosphereFX";
            _doorBadgeSr.sortingOrder = 46; // strictly above all building roofs, canopies & cloud shadows

            Transform haloExisting = go.transform.Find("_Halo");
            GameObject haloGo = haloExisting != null ? haloExisting.gameObject : new GameObject("_Halo");
            haloGo.transform.SetParent(go.transform, false);
            haloGo.transform.localPosition = Vector3.zero;
            haloGo.transform.localScale = new Vector3(1.65f, 1.65f, 1f);
            if (!haloGo.TryGetComponent<SpriteRenderer>(out _doorBadgeHaloSr))
                _doorBadgeHaloSr = haloGo.AddComponent<SpriteRenderer>();
            _doorBadgeHaloSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _doorBadgeHaloSr.sprite = VillageNpcInteractable.GetSharedMarkerHaloSprite();
            _doorBadgeHaloSr.sortingLayerName = "AtmosphereFX";
            _doorBadgeHaloSr.sortingOrder = 45;

            if (!Application.isPlaying)
                go.SetActive(false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            UpdateDoorwayQuestBadge();

            if (!CanInteract(ArenPlayerController.Instance)) return;

            // Optional direct Left-Click within range
            Mouse mouse = Mouse.current;
            Camera cam = Camera.main;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (mouse != null && cam != null && p != null && mouse.leftButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Vector3 wp = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                float clickDist = Vector2.Distance(wp, transform.position);
                float playerDist = Vector2.Distance(p.transform.position, transform.position);
                if (clickDist <= 0.85f && playerDist <= interactRadius + 0.35f)
                {
                    Interact(p);
                }
            }
        }

        private void UpdateDoorwayQuestBadge()
        {
            if (isExitDoor) return;
            if (_doorBadgeSr == null || _doorBadgeTf == null)
                EnsureBadgeRenderer();
            if (_doorBadgeSr == null || _doorBadgeTf == null) return;

            if (mirroredIndoorNpc == null && targetRoom != null)
                mirroredIndoorNpc = targetRoom.GetComponentInChildren<VillageNpcInteractable>(true);
            if (mirroredIndoorNpc == null) return;

            // 0 = None, 1 = AvailableMain (Gold !), 2 = AvailableSide (Jade !), 3 = ReadyTurnIn (Gold ?), 4 = TrackedObjectiveTarget (Amber-Cyan ◆)
            int code = mirroredIndoorNpc.GetDoorForwardMarkerCode();
            if (code != _lastMirroredState)
            {
                _lastMirroredState = code;
                if (code == 0)
                {
                    _doorBadgeTf.gameObject.SetActive(false);
                }
                else
                {
                    switch (code)
                    {
                        case 3: // ReadyTurnIn — Gold '?'
                            _doorBadgeSr.sprite = VillageNpcInteractable.GetSharedQuestionSprite();
                            _doorBadgeSr.color = new Color(0.969f, 0.851f, 0.494f, 1f); // #F7D97E
                            _badgeBaseScale = new Vector3(0.84f, 0.84f, 1f);
                            if (_doorBadgeHaloSr != null) _doorBadgeHaloSr.color = new Color(1.0f, 0.86f, 0.36f, 0.56f);
                            break;
                        case 1: // AvailableMain — Gold '!'
                            _doorBadgeSr.sprite = VillageNpcInteractable.GetSharedExclaimSprite();
                            _doorBadgeSr.color = new Color(0.969f, 0.851f, 0.494f, 1f); // #F7D97E
                            _badgeBaseScale = new Vector3(0.82f, 0.82f, 1f);
                            if (_doorBadgeHaloSr != null) _doorBadgeHaloSr.color = new Color(1.0f, 0.84f, 0.34f, 0.52f);
                            break;
                        case 2: // AvailableSide — Jade '!'
                            _doorBadgeSr.sprite = VillageNpcInteractable.GetSharedExclaimSprite();
                            _doorBadgeSr.color = new Color(0.549f, 0.788f, 0.753f, 1f); // #8CC9C0
                            _badgeBaseScale = new Vector3(0.76f, 0.76f, 1f);
                            if (_doorBadgeHaloSr != null) _doorBadgeHaloSr.color = new Color(0.46f, 0.90f, 0.84f, 0.48f);
                            break;
                        case 4: // TrackedObjectiveTarget — Amber-Cyan '◆'
                            _doorBadgeSr.sprite = VillageNpcInteractable.GetSharedTrackedDiamondSprite();
                            _doorBadgeSr.color = new Color(0.48f, 0.97f, 0.88f, 1f);
                            _badgeBaseScale = new Vector3(0.80f, 0.80f, 1f);
                            if (_doorBadgeHaloSr != null) _doorBadgeHaloSr.color = new Color(0.98f, 0.82f, 0.36f, 0.52f);
                            break;
                    }
                    if (_doorBadgeHaloSr != null) _doorBadgeHaloSr.gameObject.SetActive(true);
                }
            }

            bool hide = EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen ||
                        IntroCutsceneController.IsPlaying || SwordPullCutsceneController.IsPlaying ||
                        Map1AEconomyHud.IsOpen || ThungLungVanMoc.Systems.MiniBoss.ShadowFangMiniBossController.IsPlayingCutscene ||
                        InteriorRoomController.ActiveRoom != null;
            bool visible = !hide && _lastMirroredState != 0;
            if (_doorBadgeTf.gameObject.activeSelf != visible)
                _doorBadgeTf.gameObject.SetActive(visible);

            if (visible)
            {
                float baseY = badgeHeightOffset > 0.25f ? badgeHeightOffset : 2.20f;
                float wave = Mathf.Sin(Time.time * 4.0f + transform.position.x * 0.5f);
                float bob = wave * 0.075f;
                float pulse = Mathf.Lerp(1.0f, 1.12f, (wave + 1f) * 0.5f);
                _doorBadgeTf.localPosition = new Vector3(0f, baseY + bob, 0f);
                _doorBadgeTf.localScale = _badgeBaseScale * pulse;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isExitDoor || targetRoom == null || !Application.isPlaying) return;
            if (targetRoom.IsWithinExitGrace || InteriorRoomController.IsAnyTransitioning) return;
            ArenPlayerController p = other.GetComponentInParent<ArenPlayerController>();
            if (p != null && CanInteract(p))
            {
                Interact(p);
            }
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (player == null || player.IsDead || targetRoom == null) return false;
            if (InteriorRoomController.IsAnyTransitioning) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen || Map1AEconomyHud.IsOpen) return false;
            return true;
        }

        public string GetInteractPrompt() => promptLabel;

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            if (isExitDoor)
                targetRoom.ExitRoom(destinationPos, player);
            else
                targetRoom.EnterRoom(player);
        }
    }
}
