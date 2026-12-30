using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Aren Visual &amp; Classic 3/4 ARPG Combat Feel Controller:
    /// - 48-frame ArenSmooth sheet (PPU=64, 1:1 world density, URP 2D Sprite-Lit) featuring slate-teal split-front
    ///   traveler mantle with dynamic sway/billow &amp; wide-stride kinematics.
    /// - 4 dedicated crisp pixel sword poses (aren_sword_poses.png, PPU=64):
    ///   * rest_back (diagonal back-carry matching Down/Up/Right views; strictly hidden before [E] Rut Kiem Co!)
    ///   * slash_sweep (Hit 1 wide crescent sweep)
    ///   * back_follow (Hit 2 flipped narrower reverse return slash)
    ///   * thrust_flat (Hit 3 forward thrust lunge finisher + sharp straight cyan-white thrust streak!)
    /// - Tight oval contact shadow locked under feet + warm-earth footstep dust puffs on Contact frames.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenChibiVisuals : MonoBehaviour
    {
        public enum SwingPhase { None, Windup, SnapActive, FollowThrough }

        [Header("Smooth Sheet Visuals (PPU=64, 1:1 World Density)")]
        public bool useSmoothSheet = true;
        public Transform smoothVisualRoot;
        public SpriteRenderer smoothBodySR;
        public SpriteRenderer contactShadowSR;
        public SpriteRenderer backScabbardSR;
        public SpriteRenderer attackSwordOverlaySR;

        [Header("Smooth Sheet Frame Arrays (Down / Right [flipX=Left] / Up)")]
        public Sprite[] downIdle4;
        public Sprite[] downRun6;
        public Sprite[] downSprint6;
        public Sprite[] downRoll4;
        public Sprite[] downAttack4;
        public Sprite[] downDash2;

        public Sprite[] rightIdle4;
        public Sprite[] rightRun6;
        public Sprite[] rightSprint6;
        public Sprite[] rightRoll4;
        public Sprite[] rightAttack4;
        public Sprite[] rightDash2;

        public Sprite[] upIdle4;
        public Sprite[] upRun6;
        public Sprite[] upSprint6;
        public Sprite[] upRoll4;
        public Sprite[] upAttack4;
        public Sprite[] upDash2;

        [Header("Dedicated Scabbard &amp; Sword Pose Sprites (aren_sword_poses.png, PPU=64)")]
        public Sprite swordSheathedSprite;
        public Sprite swordScabbardEmptySprite;
        public Sprite swordRestBackSprite;
        public Sprite swordSlashSweepSprite;
        public Sprite swordThrustFlatSprite;
        public Sprite swordBackFollowSprite;

        [Header("Classic Pixel-Art Grounded Motion")]
        [Range(0f, 2.5f)]    public float classicWalkBobPixels = 1.5f;
        [Range(8f, 20f)]     public float classicWalkBobSpeed = 13.5f;
        [Range(0.35f, 1.0f)] public float contactShadowAlpha = 0.65f;

        [Header("Hand Anchor Offsets (BodyParts Local @ PPU=32, 0.5x World)")]
        public Vector2 handOffsetDown  = new Vector2( 0.24f, 0.54f);
        public Vector2 handOffsetRight = new Vector2( 0.20f, 0.54f);
        public Vector2 handOffsetLeft  = new Vector2(-0.20f, 0.54f);
        public Vector2 handOffsetUp    = new Vector2( 0.24f, 0.60f);

        [Header("Diagonal Back-Scabbard Carry — LOCKED Orientation (HasSword == true)")]
        public Vector2 backCarryOffsetDown = new Vector2(-0.03f, 0.66f);
        public float   backCarryAngleDown  = 40f;   // flipX=true,  order 2 (<3): hilt UPPER-LEFT, tip LOWER-RIGHT
        public Vector2 backCarryOffsetUp   = new Vector2( 0.00f, 0.66f);
        public float   backCarryAngleUp    = -40f;  // flipX=false, order 4 (>3): hilt UPPER-RIGHT, tip LOWER-LEFT
        public Vector2 backCarryOffsetSide = new Vector2(-0.25f, 0.47f); // Locked lower-cape peek (keep_side_right.png!)
        public float   backCarryAngleSide  = -52f;  // Right: flipX=false z=-52 (down-left); Left: flipX=true z=+52 (down-right)
        [Range(0.75f, 1.15f)] public float backCarryScale = 0.96f;

        [Header("3-Hit Melee Timing (Windup -> Snap Active -> Follow-Through Hold)")]
        [Range(0.04f, 0.16f)] public float hit1Windup = 0.090f;
        [Range(0.04f, 0.16f)] public float hit2Windup = 0.085f;
        [Range(0.05f, 0.18f)] public float hit3Windup = 0.110f;
        [Range(0.04f, 0.09f)] public float snapActiveDuration = 0.062f;
        [Range(0.10f, 0.32f)] public float followThroughHoldDuration = 0.220f;
        [Range(0.00f, 0.10f)] public float hit3ExtraHold = 0.045f;
        [Range(0.15f, 0.80f)] public float resheathDelay = 0.36f;
        [Range(0.05f, 0.24f)] public float resheathBlendDuration = 0.11f;
        [Range(0.75f, 1.50f)] public float slashRadius = 1.04f;

        private ArenHybridEquipment _legacyEquipment;
        private Transform _bodyPartsTransform;
        private ProjectedSpriteShadow _legacyCastShadow;

        // Cached default smooth & sprint/roll sprites for instant, lossless armor set swap/unequip
        private bool _defaultSprintRollCached;
        private Sprite[] _defaultDownIdle4;
        private Sprite[] _defaultDownRun6;
        private Sprite[] _defaultDownAttack4;
        private Sprite[] _defaultDownDash2;
        private Sprite[] _defaultDownSprint6;
        private Sprite[] _defaultDownRoll4;

        private Sprite[] _defaultRightIdle4;
        private Sprite[] _defaultRightRun6;
        private Sprite[] _defaultRightAttack4;
        private Sprite[] _defaultRightDash2;
        private Sprite[] _defaultRightSprint6;
        private Sprite[] _defaultRightRoll4;

        private Sprite[] _defaultUpIdle4;
        private Sprite[] _defaultUpRun6;
        private Sprite[] _defaultUpAttack4;
        private Sprite[] _defaultUpDash2;
        private Sprite[] _defaultUpSprint6;
        private Sprite[] _defaultUpRoll4;

        private string _appliedArmorSetId = string.Empty;
        private bool _inventoryHooked;
        private PlayerProgressState _hookedProgressState;
        private Sprite[] _activeOverrideSprites;
        private Sprite[] _activeOverrideSprintRollSprites;
        private MaterialPropertyBlock _clearMpb;

        private bool _modeInitialized;
        private bool _appliedSmooth;
        private float _bobPhase;
        private bool _isSprintingVisual;
        private float _skillVisualHeightY;
        private float _skillVisualTiltZ;

        // 3-Hit Normal Combo State Machine (0 = Horizontal Sweep, 1 = Reverse Return Slash, 2 = Forward Thrust Lunge)
        private bool _isSwinging;
        private SwingPhase _swingPhase = SwingPhase.None;
        private float _swingElapsed;
        private float _activeWindup;
        private float _activeSnap;
        private float _activeHold;
        private int _comboStep;
        private Vector2 _swingAimDir = Vector2.down;
        private bool _snapVfxSpawned;
        private float _drawnHoldTimer;
        private float _resheathBlend;
        private Vector3 _lastHandLocalPos;
        private float _lastHandLocalAngle;
        private Sprite _lastDrawnSprite;
        private float _lastDrawnScaleMult = 1f;

        public bool IsSmoothActive =>
            useSmoothSheet &&
            smoothVisualRoot != null &&
            smoothBodySR != null &&
            downRun6 != null && downRun6.Length >= 6 && downRun6[0] != null;

        public ProjectedSpriteShadow ActiveCastShadow => IsSmoothActive ? null : _legacyCastShadow;
        public SwingPhase CurrentSwingPhase => _swingPhase;
        public bool HasReachedSnapActive => _isSwinging && (_swingPhase == SwingPhase.SnapActive || _swingPhase == SwingPhase.FollowThrough);
        public bool HasDedicatedSprintSprites => downSprint6 != null && downSprint6.Length >= 6 && downSprint6[0] != null;
        public bool HasDedicatedRollSprites => downRoll4 != null && downRoll4.Length >= 4 && downRoll4[0] != null;
        public Vector2 LockedSwingDirection => _swingAimDir;

        private void ComputeScaledSwingTimings(int comboStep, out float windup, out float snap, out float hold)
        {
            float speedMult = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AttackSpeedMultiplier : 1f;
            float div = Mathf.Max(0.5f, speedMult);
            float rawW = comboStep == 0 ? hit1Windup : (comboStep == 1 ? hit2Windup : hit3Windup);
            float rawH = followThroughHoldDuration + (comboStep == 2 ? hit3ExtraHold : 0f);
            windup = Mathf.Max(0.03f, rawW / div);
            snap = Mathf.Max(0.03f, snapActiveDuration);
            hold = Mathf.Max(0.03f, rawH / div);
        }

        public float GetTotalAttackDuration(int comboStep)
        {
            ComputeScaledSwingTimings(comboStep, out float w, out float s, out float h);
            return w + s + h;
        }

        public int ResolveClassicAttackSubFrame()
        {
            if (!_isSwinging) return 3;
            if (_swingElapsed < _activeWindup) return 0;
            float snapEnd = _activeWindup + _activeSnap;
            if (_swingElapsed < snapEnd)
            {
                float snapT = (_swingElapsed - _activeWindup) / Mathf.Max(0.01f, _activeSnap);
                return snapT < 0.48f ? 1 : 2;
            }
            return 3;
        }

        private void Awake()
        {
            CacheReferences();
            LoadSwordPoseFallbacks();
            EnsureContactShadowRuntime();
            EnsureBackScabbardRuntime();
            EnsureAttackSwordOverlayRuntime();
            ApplyVisualMode(force: true);
        }

        private void OnEnable()
        {
            CacheReferences();
            CacheDefaultSprintRollIfNeeded();
            LoadSwordPoseFallbacks();
            EnsureContactShadowRuntime();
            EnsureBackScabbardRuntime();
            EnsureAttackSwordOverlayRuntime();
            HookArmorInventoryEvents();
            SyncEquippedArmorVisuals(force: true);
            ApplyVisualMode(force: true);
        }

        private bool _onValidateQueued;

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (_onValidateQueued) return;
            _onValidateQueued = true;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                _onValidateQueued = false;
                if (this == null) return;
                CacheReferences();
                ApplyVisualMode(force: true);
            };
#endif
        }

        private void OnDisable()
        {
            UnhookArmorInventoryEvents();
            ResetBodyPartsTransform();
            if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
            if (backScabbardSR != null) backScabbardSR.enabled = false;
            SetVisualAlpha(1f);
        }

        private void CacheDefaultSprintRollIfNeeded()
        {
            if (_defaultSprintRollCached) return;
            _defaultDownIdle4 = CloneSpriteArray(downIdle4);
            _defaultDownRun6 = CloneSpriteArray(downRun6);
            _defaultDownAttack4 = CloneSpriteArray(downAttack4);
            _defaultDownDash2 = CloneSpriteArray(downDash2);
            _defaultDownSprint6 = CloneSpriteArray(downSprint6);
            _defaultDownRoll4 = CloneSpriteArray(downRoll4);

            _defaultRightIdle4 = CloneSpriteArray(rightIdle4);
            _defaultRightRun6 = CloneSpriteArray(rightRun6);
            _defaultRightAttack4 = CloneSpriteArray(rightAttack4);
            _defaultRightDash2 = CloneSpriteArray(rightDash2);
            _defaultRightSprint6 = CloneSpriteArray(rightSprint6);
            _defaultRightRoll4 = CloneSpriteArray(rightRoll4);

            _defaultUpIdle4 = CloneSpriteArray(upIdle4);
            _defaultUpRun6 = CloneSpriteArray(upRun6);
            _defaultUpAttack4 = CloneSpriteArray(upAttack4);
            _defaultUpDash2 = CloneSpriteArray(upDash2);
            _defaultUpSprint6 = CloneSpriteArray(upSprint6);
            _defaultUpRoll4 = CloneSpriteArray(upRoll4);
            _defaultSprintRollCached = true;
        }

        private static Sprite[] CloneSpriteArray(Sprite[] src)
        {
            if (src == null) return null;
            Sprite[] copy = new Sprite[src.Length];
            System.Array.Copy(src, copy, src.Length);
            return copy;
        }

        private void HookArmorInventoryEvents()
        {
            if (!Application.isPlaying) return;
            if (!PlayerProgressState.HasInstance) return;
            PlayerProgressState ps = PlayerProgressState.Instance;
            if (_inventoryHooked && _hookedProgressState == ps) return;
            UnhookArmorInventoryEvents();
            _hookedProgressState = ps;
            _hookedProgressState.OnInventoryChanged += HandleInventoryChangedForArmor;
            _hookedProgressState.OnStatsChanged += HandleInventoryChangedForArmor;
            _inventoryHooked = true;
        }

        private void UnhookArmorInventoryEvents()
        {
            if (_inventoryHooked && _hookedProgressState != null)
            {
                _hookedProgressState.OnInventoryChanged -= HandleInventoryChangedForArmor;
                _hookedProgressState.OnStatsChanged -= HandleInventoryChangedForArmor;
            }
            _inventoryHooked = false;
            _hookedProgressState = null;
        }

        private void HandleInventoryChangedForArmor()
        {
            SyncEquippedArmorVisuals(force: false);
        }

        /// <summary>
        /// Swaps Aren's armor visuals cleanly when an ArmorSet is equipped/unequipped:
        /// - Sprint &amp; Roll use the real hand-drawn ItemDefinitionSO.overrideSprintRollSprites (30 slices: 10x3).
        /// - Idle / Walk / Attack / Dash use the real 48-frame ItemDefinitionSO.overrideSprites (48 slices: 16x3).
        /// - STRICTLY NO silent cloak-only tint fallback! If set_moc_khe_guardian is missing overrideSprites, logs a loud error.
        /// - Unequipping restores ALL default ArenSmooth sprites instantaneously.
        /// </summary>
        public void SyncEquippedArmorVisuals(bool force = false)
        {
            CacheDefaultSprintRollIfNeeded();
            if (!_inventoryHooked && Application.isPlaying && PlayerProgressState.HasInstance)
            {
                HookArmorInventoryEvents();
            }

            string equippedId = (Application.isPlaying && PlayerProgressState.HasInstance)
                ? (PlayerProgressState.Instance.EquippedArmorSetId ?? string.Empty)
                : string.Empty;

            if (!force && string.Equals(_appliedArmorSetId, equippedId, System.StringComparison.Ordinal))
                return;

            _appliedArmorSetId = equippedId;
            ItemDefinitionSO armorDef = !string.IsNullOrEmpty(equippedId)
                ? ItemDatabaseSO.GetItemStatic(equippedId)
                : null;

            // 1. Sprint & Roll (real hand-drawn overrideSprintRollSprites — 30 slices, numeric grid order!)
            Sprite[] ovrSprintRoll = armorDef != null ? armorDef.overrideSprintRollSprites : null;
            bool hasFull30 = ValidateSpriteArrayComplete(ovrSprintRoll, 30);

            if (hasFull30)
            {
                _activeOverrideSprintRollSprites = ovrSprintRoll;
                downSprint6 = SliceRange(ovrSprintRoll, 0, 6);
                downRoll4 = SliceRange(ovrSprintRoll, 6, 4);
                rightSprint6 = SliceRange(ovrSprintRoll, 10, 6);
                rightRoll4 = SliceRange(ovrSprintRoll, 16, 4);
                upSprint6 = SliceRange(ovrSprintRoll, 20, 6);
                upRoll4 = SliceRange(ovrSprintRoll, 26, 4);
            }
            else
            {
                _activeOverrideSprintRollSprites = null;
                if (armorDef != null && string.Equals(equippedId, "set_moc_khe_guardian", System.StringComparison.Ordinal))
                {
                    Debug.LogError($"[ArenChibiVisuals] Armor '{equippedId}' missing valid 30-frame overrideSprintRollSprites (len={(ovrSprintRoll != null ? ovrSprintRoll.Length : 0)})! Run 'ThungLungVanMoc/Setup Phase 1 Item Database'.");
                }
                downSprint6 = CloneSpriteArray(_defaultDownSprint6);
                downRoll4 = CloneSpriteArray(_defaultDownRoll4);
                rightSprint6 = CloneSpriteArray(_defaultRightSprint6);
                rightRoll4 = CloneSpriteArray(_defaultRightRoll4);
                upSprint6 = CloneSpriteArray(_defaultUpSprint6);
                upRoll4 = CloneSpriteArray(_defaultUpRoll4);
            }

            // 2. Idle / Walk / Attack / Dash (48-frame full overrideSprites — 16x3, numeric grid order! ZERO silent cloak-tint fallback!)
            Sprite[] ovrBase = armorDef != null ? armorDef.overrideSprites : null;
            bool hasFull48 = ValidateSpriteArrayComplete(ovrBase, 48);

            if (hasFull48)
            {
                _activeOverrideSprites = ovrBase;
                downIdle4 = SliceRange(ovrBase, 0, 4);
                downRun6 = SliceRange(ovrBase, 4, 6);
                downAttack4 = SliceRange(ovrBase, 10, 4);
                downDash2 = SliceRange(ovrBase, 14, 2);

                rightIdle4 = SliceRange(ovrBase, 16, 4);
                rightRun6 = SliceRange(ovrBase, 20, 6);
                rightAttack4 = SliceRange(ovrBase, 26, 4);
                rightDash2 = SliceRange(ovrBase, 30, 2);

                upIdle4 = SliceRange(ovrBase, 32, 4);
                upRun6 = SliceRange(ovrBase, 36, 6);
                upAttack4 = SliceRange(ovrBase, 42, 4);
                upDash2 = SliceRange(ovrBase, 46, 2);
            }
            else
            {
                _activeOverrideSprites = null;
                if (armorDef != null && string.Equals(equippedId, "set_moc_khe_guardian", System.StringComparison.Ordinal))
                {
                    Debug.LogError($"[ArenChibiVisuals] Armor '{equippedId}' missing valid 48-frame overrideSprites (len={(ovrBase != null ? ovrBase.Length : 0)})! Refusing silent cloak-only tint fallback — run 'ThungLungVanMoc/Setup Phase 1 Item Database'.");
                }
                downIdle4 = CloneSpriteArray(_defaultDownIdle4);
                downRun6 = CloneSpriteArray(_defaultDownRun6);
                downAttack4 = CloneSpriteArray(_defaultDownAttack4);
                downDash2 = CloneSpriteArray(_defaultDownDash2);

                rightIdle4 = CloneSpriteArray(_defaultRightIdle4);
                rightRun6 = CloneSpriteArray(_defaultRightRun6);
                rightAttack4 = CloneSpriteArray(_defaultRightAttack4);
                rightDash2 = CloneSpriteArray(_defaultRightDash2);

                upIdle4 = CloneSpriteArray(_defaultUpIdle4);
                upRun6 = CloneSpriteArray(_defaultUpRun6);
                upAttack4 = CloneSpriteArray(_defaultUpAttack4);
                upDash2 = CloneSpriteArray(_defaultUpDash2);
            }

            // Clear any stale color/tint override on smoothBodySR so hand-drawn armor renders pure true-color
            if (smoothBodySR != null)
            {
                Color c = smoothBodySR.color;
                smoothBodySR.color = new Color(1f, 1f, 1f, c.a);
                if (_clearMpb == null) _clearMpb = new MaterialPropertyBlock();
                smoothBodySR.GetPropertyBlock(_clearMpb);
                _clearMpb.SetColor("_Color", Color.white);
                smoothBodySR.SetPropertyBlock(_clearMpb);
            }
        }

        private static bool ValidateSpriteArrayComplete(Sprite[] arr, int requiredLength)
        {
            if (arr == null || arr.Length < requiredLength) return false;
            for (int i = 0; i < requiredLength; i++)
            {
                if (arr[i] == null) return false;
            }
            return true;
        }

        private static Sprite[] SliceRange(Sprite[] src, int start, int count)
        {
            Sprite[] dst = new Sprite[count];
            for (int i = 0; i < count; i++)
                dst[i] = src[start + i];
            return dst;
        }

        private void CacheReferences()
        {
            if (_legacyEquipment == null) _legacyEquipment = GetComponent<ArenHybridEquipment>();
            if (_bodyPartsTransform == null) _bodyPartsTransform = transform.Find("BodyParts");
            if (_legacyEquipment != null && _legacyEquipment.bodySR != null)
                _legacyCastShadow = _legacyEquipment.bodySR.GetComponent<ProjectedSpriteShadow>();
            if (contactShadowSR == null)
            {
                Transform existing = transform.Find("ArenContactShadow");
                if (existing == null) existing = transform.Find("ChibiContactShadow");
                if (existing != null) contactShadowSR = existing.GetComponent<SpriteRenderer>();
            }
            if (backScabbardSR == null && _bodyPartsTransform != null)
            {
                Transform sc = _bodyPartsTransform.Find("BackScabbard");
                if (sc != null) backScabbardSR = sc.GetComponent<SpriteRenderer>();
            }
            if (attackSwordOverlaySR == null)
            {
                Transform ov = transform.Find("AttackSwordOverlay");
                if (ov != null) attackSwordOverlaySR = ov.GetComponent<SpriteRenderer>();
            }
        }

        private void EnsureBackScabbardRuntime()
        {
            if (!Application.isPlaying || backScabbardSR != null || _bodyPartsTransform == null) return;
            GameObject go = new GameObject("BackScabbard");
            go.transform.SetParent(_bodyPartsTransform, false);
            backScabbardSR = go.AddComponent<SpriteRenderer>();
            if (smoothBodySR != null && smoothBodySR.sharedMaterial != null)
                backScabbardSR.sharedMaterial = smoothBodySR.sharedMaterial;
            backScabbardSR.sortingLayerName = "Y_Sorted";
            backScabbardSR.sortingOrder = 2;
            backScabbardSR.spriteSortPoint = SpriteSortPoint.Pivot;
            backScabbardSR.enabled = false;
        }

        private void EnsureAttackSwordOverlayRuntime()
        {
            if (!Application.isPlaying || attackSwordOverlaySR != null) return;
            GameObject go = new GameObject("AttackSwordOverlay");
            go.transform.SetParent(transform, false);
            attackSwordOverlaySR = go.AddComponent<SpriteRenderer>();
            if (smoothBodySR != null && smoothBodySR.sharedMaterial != null)
                attackSwordOverlaySR.sharedMaterial = smoothBodySR.sharedMaterial;
            attackSwordOverlaySR.sortingLayerName = "Props_High";
            attackSwordOverlaySR.sortingOrder = 3;
            attackSwordOverlaySR.enabled = false;
        }

        private void LoadSwordPoseFallbacks()
        {
            if (!Application.isPlaying) return;
            ArenChibiResources res = CombatFeelManager.Instance.LoadedResources;
            if (res == null) return;
            if (swordSheathedSprite == null)      swordSheathedSprite      = res.swordSheathedSprite != null ? res.swordSheathedSprite : res.swordRestBackSprite;
            if (swordScabbardEmptySprite == null) swordScabbardEmptySprite = res.swordScabbardEmptySprite;
            if (swordRestBackSprite == null)      swordRestBackSprite      = swordSheathedSprite;
            if (swordSlashSweepSprite == null)    swordSlashSweepSprite    = res.swordSlashSweepSprite;
            if (swordThrustFlatSprite == null)    swordThrustFlatSprite    = res.swordThrustFlatSprite;
            if (swordBackFollowSprite == null)    swordBackFollowSprite    = res.swordBackFollowSprite;
        }

        private void EnsureContactShadowRuntime()
        {
            if (!Application.isPlaying || contactShadowSR != null) return;

            Sprite shadowSp = CombatFeelManager.Instance.GetContactShadowSprite();
            if (shadowSp == null) return;

            GameObject go = new GameObject("ArenContactShadow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localScale = new Vector3(1.85f, 1.70f, 1f);

            contactShadowSR = go.AddComponent<SpriteRenderer>();
            contactShadowSR.sprite = shadowSp;
            contactShadowSR.color = new Color(1f, 1f, 1f, contactShadowAlpha);
            contactShadowSR.sortingLayerName = "GroundDetail";
            contactShadowSR.sortingOrder = 3;
        }

        public void ApplyVisualMode(bool force = false)
        {
            bool smoothOn = IsSmoothActive;
            if (!force && _modeInitialized && _appliedSmooth == smoothOn) return;
            _modeInitialized = true;
            _appliedSmooth = smoothOn;

            if (smoothVisualRoot != null) smoothVisualRoot.gameObject.SetActive(smoothOn);

            if (contactShadowSR != null)
            {
                contactShadowSR.gameObject.SetActive(true);
                Color c = contactShadowSR.color;
                c.a = contactShadowAlpha;
                contactShadowSR.color = c;
            }

            if (_legacyEquipment != null)
            {
                ToggleLegacyRenderer(_legacyEquipment.bodySR, !smoothOn);
                ToggleLegacyRenderer(_legacyEquipment.bootsSR, !smoothOn);
                ToggleLegacyRenderer(_legacyEquipment.armorSR, !smoothOn);
                ToggleLegacyRenderer(_legacyEquipment.hairSR, !smoothOn);
                ToggleLegacyRenderer(_legacyEquipment.holySealOverlaySR, false);
                ToggleLegacyRenderer(_legacyEquipment.slashFxSR, false);
                if (smoothOn) ToggleLegacyRenderer(_legacyEquipment.hatSR, false);
            }

            if (_legacyCastShadow != null)
            {
                _legacyCastShadow.enabled = !smoothOn;
                _legacyCastShadow.RefreshProperties(force: false);
            }

            ResetBodyPartsTransform();
            SyncSwordVisibility();
        }

        public void SetSkillVisualOffset(float localYOffset, float tiltZDegrees)
        {
            _skillVisualHeightY = Mathf.Max(0f, localYOffset);
            _skillVisualTiltZ = tiltZDegrees;
            ApplySkillVisualOffsetNow();
        }

        private void ApplySkillVisualOffsetNow()
        {
            if (IsSmoothActive && smoothVisualRoot != null)
            {
                smoothVisualRoot.localPosition = new Vector3(0f, _skillVisualHeightY, 0f);
                smoothVisualRoot.localRotation = Quaternion.Euler(0f, 0f, _skillVisualTiltZ);
            }
            else if (_bodyPartsTransform != null)
            {
                Vector3 pos = _bodyPartsTransform.localPosition;
                _bodyPartsTransform.localPosition = new Vector3(pos.x, pos.y + _skillVisualHeightY, pos.z);
                _bodyPartsTransform.localRotation = Quaternion.Euler(0f, 0f, _skillVisualTiltZ);
            }
        }

        private void ResetBodyPartsTransform()
        {
            if (_bodyPartsTransform != null)
            {
                _bodyPartsTransform.localPosition = Vector3.zero;
                _bodyPartsTransform.localRotation = Quaternion.identity;
                _bodyPartsTransform.localScale = Vector3.one;
            }
            if (smoothVisualRoot != null)
            {
                smoothVisualRoot.localPosition = Vector3.zero;
                smoothVisualRoot.localRotation = Quaternion.identity;
            }
        }

        private static void ToggleLegacyRenderer(SpriteRenderer sr, bool active)
        {
            if (sr != null) sr.enabled = active;
        }

        public void SyncSwordVisibility()
        {
            bool unlocked = Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            if (!unlocked)
            {
                if (backScabbardSR != null) backScabbardSR.enabled = false;
                if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
            }
            if (_legacyEquipment != null)
            {
                if (_legacyEquipment.weaponSR != null)
                    _legacyEquipment.weaponSR.enabled = unlocked && (swordSheathedSprite != null || _legacyEquipment.equippedWeaponSprite != null);
                if (_legacyEquipment.slashFxSR != null)
                    _legacyEquipment.slashFxSR.enabled = false;
            }
        }

        public void SetTint(Color c)
        {
            if (smoothBodySR != null) smoothBodySR.color = c;
            if (backScabbardSR != null) backScabbardSR.color = c;
            if (attackSwordOverlaySR != null) attackSwordOverlaySR.color = c;
        }

        public void SetVisualAlpha(float alpha)
        {
            float a = Mathf.Clamp01(alpha);
            if (smoothBodySR != null)
            {
                Color c = smoothBodySR.color; c.a = a; smoothBodySR.color = c;
            }
            if (backScabbardSR != null)
            {
                Color c = backScabbardSR.color; c.a = a; backScabbardSR.color = c;
            }
            if (_legacyEquipment != null && _legacyEquipment.weaponSR != null)
            {
                Color c = _legacyEquipment.weaponSR.color; c.a = a; _legacyEquipment.weaponSR.color = c;
            }
            if (attackSwordOverlaySR != null)
            {
                Color c = attackSwordOverlaySR.color; c.a = a; attackSwordOverlaySR.color = c;
            }
        }

        public void SpawnRollAfterimage()
        {
            SpawnDashAfterimage(new Color(0.56f, 0.80f, 0.88f, 0.36f), 0.18f);
        }

        public void SpawnDashAfterimage(Color tint, float lifetime = 0.20f)
        {
            if (!Application.isPlaying || smoothBodySR == null || smoothBodySR.sprite == null) return;
            CombatFeelManager.Instance.SpawnAfterimage(smoothBodySR, tint, lifetime);
        }

        public void TriggerFootstepDust(Vector2 moveDir, int count = 2, float sizeMult = 0.62f)
        {
            Vector2 dir = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : Vector2.down;
            Vector3 footPos = transform.position + new Vector3(-dir.x * 0.12f, 0.03f, 0f);
            CombatFeelManager.Instance.SpawnDustBurst(footPos, dir, count: count, sizeMult: sizeMult);
        }

        /// <summary>
        /// Drives Smooth 78-frame sprites (Idle/Walk/Sprint/Roll/Attack/Dash) + contact shadow + sword layering.
        /// stateCode: 0 = Idle, 1 = Walk, 2 = Dash, 3 = Attack, 4 = Sprint, 5 = Roll.
        /// </summary>
        public void UpdateClassicCombatVisuals(
            int stateCode,
            int animSubIndex,
            Vector2 moveInput,
            Vector2 velocity,
            int facingDir,
            bool flipX,
            bool isSprinting,
            float dt)
        {
            ApplyVisualMode();
            EnsureContactShadowRuntime();
            EnsureAttackSwordOverlayRuntime();
            _isSprintingVisual = (stateCode == 4) || (isSprinting && stateCode == 1);

            bool isMoving = (stateCode == 1 || stateCode == 4) && (moveInput.sqrMagnitude > 0.02f || velocity.sqrMagnitude > 0.12f);
            bool smoothOn = IsSmoothActive;

            if (smoothOn)
            {
                Sprite target = ResolveSmoothSprite(stateCode, facingDir, animSubIndex);
                if (target != null && smoothBodySR != null)
                {
                    smoothBodySR.sprite = target;
                    smoothBodySR.flipX = (facingDir == 1) && flipX;
                    smoothBodySR.sortingOrder = 3; // Canonical anchor: behind-weapon=2, body=3, front-weapon=4!
                }

                ResetBodyPartsTransform();
                ApplySkillVisualOffsetNow();
                _bobPhase = 0f;

                if (contactShadowSR != null)
                {
                    contactShadowSR.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                    bool airbornePassing = isMoving && (animSubIndex == 2 || animSubIndex == 5);
                    float shScale = stateCode == 5 ? 1.56f : (airbornePassing ? 1.72f : (_isSprintingVisual ? 1.96f : 1.88f));
                    float jumpShrink = Mathf.Clamp(1f - _skillVisualHeightY * 0.42f, 0.56f, 1f);
                    contactShadowSR.transform.localScale = new Vector3(shScale * jumpShrink, 1.70f * jumpShrink, 1f);
                }
            }
            else
            {
                float bobLocalY = 0f;
                if (isMoving)
                {
                    _bobPhase += dt * classicWalkBobSpeed * (_isSprintingVisual ? 1.25f : 1f);
                    float snappedPx = Mathf.Round(Mathf.Abs(Mathf.Sin(_bobPhase)) * classicWalkBobPixels);
                    bobLocalY = snappedPx / 32f;
                }
                else
                {
                    _bobPhase = 0f;
                }

                if (_bodyPartsTransform != null)
                {
                    _bodyPartsTransform.localPosition = new Vector3(0f, bobLocalY, 0f);
                    _bodyPartsTransform.localRotation = Quaternion.identity;
                    _bodyPartsTransform.localScale = Vector3.one;
                }

                if (contactShadowSR != null)
                {
                    contactShadowSR.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                    contactShadowSR.transform.localScale = new Vector3(bobLocalY > 0.01f ? 1.78f : 1.88f, 1.70f, 1f);
                }
            }

            AdvanceSwingTimeline(dt);
            UpdateClassicWeaponAnchor(stateCode, facingDir, flipX, dt);
        }

        private Sprite ResolveSmoothSprite(int stateCode, int facingDir, int subIndex)
        {
            if (Application.isPlaying && (!_inventoryHooked || !string.Equals(_appliedArmorSetId, PlayerProgressState.HasInstance ? (PlayerProgressState.Instance.EquippedArmorSetId ?? string.Empty) : string.Empty, System.StringComparison.Ordinal)))
            {
                SyncEquippedArmorVisuals(force: false);
            }

            // Direct numeric grid resolution when an armor override sheet is active (dirRow: 0=Down, 1=Right, 2=Up)
            int dirRow = facingDir == 2 ? 2 : (facingDir == 1 ? 1 : 0);
            if ((stateCode == 4 || stateCode == 5) && _activeOverrideSprintRollSprites != null && _activeOverrideSprintRollSprites.Length >= 30)
            {
                int col = stateCode == 5 ? (6 + (Mathf.Abs(subIndex) % 4)) : (Mathf.Abs(subIndex) % 6);
                Sprite ov = _activeOverrideSprintRollSprites[dirRow * 10 + col];
                if (ov != null) return ov;
            }
            if ((stateCode == 0 || stateCode == 1 || stateCode == 2 || stateCode == 3) && _activeOverrideSprites != null && _activeOverrideSprites.Length >= 48)
            {
                int col = stateCode == 0 ? (Mathf.Abs(subIndex) % 4)
                        : stateCode == 1 ? (4 + (Mathf.Abs(subIndex) % 6))
                        : stateCode == 3 ? (10 + (Mathf.Abs(subIndex) % 4))
                        : (14 + (Mathf.Abs(subIndex) % 2));
                Sprite ov = _activeOverrideSprites[dirRow * 16 + col];
                if (ov != null) return ov;
            }

            Sprite[] arr;
            switch (facingDir)
            {
                case 2: // Up
                    arr = stateCode == 5 ? (upRoll4 != null && upRoll4.Length > 0 ? upRoll4 : upDash2)
                        : stateCode == 4 ? (upSprint6 != null && upSprint6.Length > 0 ? upSprint6 : upRun6)
                        : stateCode == 1 ? upRun6
                        : stateCode == 2 ? upDash2
                        : stateCode == 3 ? upAttack4
                        : upIdle4;
                    break;
                case 1: // Right (mirrored via flipX for Left)
                    arr = stateCode == 5 ? (rightRoll4 != null && rightRoll4.Length > 0 ? rightRoll4 : rightDash2)
                        : stateCode == 4 ? (rightSprint6 != null && rightSprint6.Length > 0 ? rightSprint6 : rightRun6)
                        : stateCode == 1 ? rightRun6
                        : stateCode == 2 ? rightDash2
                        : stateCode == 3 ? rightAttack4
                        : rightIdle4;
                    break;
                default: // Down
                    arr = stateCode == 5 ? (downRoll4 != null && downRoll4.Length > 0 ? downRoll4 : downDash2)
                        : stateCode == 4 ? (downSprint6 != null && downSprint6.Length > 0 ? downSprint6 : downRun6)
                        : stateCode == 1 ? downRun6
                        : stateCode == 2 ? downDash2
                        : stateCode == 3 ? downAttack4
                        : downIdle4;
                    break;
            }
            if (arr == null || arr.Length == 0) return null;
            return arr[Mathf.Abs(subIndex) % arr.Length];
        }

        private void AdvanceSwingTimeline(float dt)
        {
            if (!_isSwinging)
            {
                _swingPhase = SwingPhase.None;
                return;
            }

            _swingElapsed += dt;
            float snapEnd = _activeWindup + _activeSnap;
            float total = snapEnd + _activeHold;

            if (_swingElapsed < _activeWindup)
            {
                _swingPhase = SwingPhase.Windup;
            }
            else if (_swingElapsed < snapEnd)
            {
                _swingPhase = SwingPhase.SnapActive;
                SpawnPhase2VfxIfNeeded();
            }
            else if (_swingElapsed < total)
            {
                _swingPhase = SwingPhase.FollowThrough;
                SpawnPhase2VfxIfNeeded();
            }
            else
            {
                SpawnPhase2VfxIfNeeded();
                _isSwinging = false;
                _swingPhase = SwingPhase.None;
            }
        }

        private void SpawnPhase2VfxIfNeeded()
        {
            if (_snapVfxSpawned) return;
            _snapVfxSpawned = true;

            Vector3 origin = transform.position + new Vector3(0f, 0.34f, 0f);
            float sideSign = (_swingAimDir.x < -0.05f) ? -1f : 1f;
            bool verticalAim = Mathf.Abs(_swingAimDir.y) > 0.65f;

            if (_comboStep == 0)
            {
                // Hit 1: Sleek wide crescent sweep (when aiming Up/Down, compress radial reach & widen horizontally — NO tall pinched horseshoe!)
                float sxMult = verticalAim ? 0.60f : 1.00f;
                float syMult = verticalAim ? 1.24f : 1.00f;
                float fwdOff = verticalAim ? 0.30f : 0.24f;
                CombatFeelManager.Instance.SpawnSlashArc(
                    origin, _swingAimDir, flipArc: sideSign < 0f,
                    scale: slashRadius * 1.04f, isHeavy: false,
                    scaleYMult: syMult, angleOffsetDeg: 0f, forwardOffset: fwdOff, scaleXMult: sxMult);
            }
            else if (_comboStep == 1)
            {
                // Hit 2: Flipped/mirrored narrower reverse return slash centered strictly on _swingAimDir
                float sxMult = verticalAim ? 0.56f : 0.96f;
                float syMult = verticalAim ? 1.08f : 0.82f;
                float fwdOff = verticalAim ? 0.28f : 0.24f;
                CombatFeelManager.Instance.SpawnSlashArc(
                    origin, _swingAimDir, flipArc: sideSign > 0f,
                    scale: slashRadius * 1.00f, isHeavy: false,
                    scaleYMult: syMult, angleOffsetDeg: 0f, forwardOffset: fwdOff, scaleXMult: sxMult);
            }
            else
            {
                // Hit 3: Sharp straight cyan-white piercing thrust streak (~1.25u forward) + backward skid dust!
                CombatFeelManager.Instance.SpawnThrustStreak(origin, _swingAimDir, scale: 1.08f);
                TriggerFootstepDust(_swingAimDir, count: 6, sizeMult: 0.72f);
            }
        }

        private Vector2 GetHandAnchorLocal(int facingDir, bool flipX)
        {
            switch (facingDir)
            {
                case 2:  return handOffsetUp;
                case 1:  return flipX ? handOffsetLeft : handOffsetRight;
                default: return handOffsetDown;
            }
        }

        private void GetBackCarryLocal(int stateCode, int facingDir, bool flipX, out Vector3 localPos, out float angleZ, out bool scabFlipX, out int sortingOrder)
        {
            switch (facingDir)
            {
                case 2: // Up (back): IN FRONT of back cape (order 4 > 3), flipX=false, z=-40 -> gold hilt UPPER-RIGHT, brass tip LOWER-LEFT!
                    localPos = new Vector3(backCarryOffsetUp.x, backCarryOffsetUp.y, 0f);
                    angleZ = backCarryAngleUp;
                    scabFlipX = false;
                    sortingOrder = 4;
                    break;
                case 1: // Right/Left (side): LOCKED lower-cape peek (keep_side_right.png / ref_side_left.png!), order 2 (<3) behind cape!
                {
                    float s = flipX ? -1f : 1f;
                    bool rushing = (stateCode == 4 || stateCode == 2);
                    float xShift = rushing ? -0.03f : 0f;
                    float zPitch = (stateCode == 2) ? -4f : (stateCode == 4 ? -2f : 0f);
                    localPos = new Vector3((backCarryOffsetSide.x + xShift) * s, backCarryOffsetSide.y, 0f);
                    angleZ = (backCarryAngleSide + zPitch) * s; // Right: -52/-56 (tip down-left); Left: +52/+56 (tip down-right)
                    scabFlipX = flipX;
                    sortingOrder = 2;
                    break;
                }
                default: // Down (front): BEHIND body & mantle (order 2 < 3), flipX=true, z=+40 -> hilt UPPER-LEFT, tip LOWER-RIGHT!
                    localPos = new Vector3(backCarryOffsetDown.x, backCarryOffsetDown.y, 0f);
                    angleZ = backCarryAngleDown;
                    scabFlipX = true;
                    sortingOrder = 2;
                    break;
            }
        }

        public void SnapClassicWeaponImmediate(int facingDir, bool flipX)
        {
            UpdateClassicWeaponAnchor(0, facingDir, flipX, 0f);
        }

        private void UpdateClassicWeaponAnchor(int stateCode, int facingDir, bool flipX, float dt)
        {
            if (_legacyEquipment == null) return;
            if (_legacyEquipment.slashFxSR != null) _legacyEquipment.slashFxSR.enabled = false;

            SpriteRenderer wsr = _legacyEquipment.weaponSR;
            if (wsr == null) return;

            bool unlocked = Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            // Completely hide sword AND scabbard before unlock AND during Dodge Roll (stateCode == 5)!
            if (!unlocked || stateCode == 5)
            {
                wsr.enabled = false;
                if (backScabbardSR != null) backScabbardSR.enabled = false;
                if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
                return;
            }

            Sprite sheathedSp = swordSheathedSprite != null ? swordSheathedSprite : (swordRestBackSprite != null ? swordRestBackSprite : _legacyEquipment.equippedWeaponSprite);
            Sprite emptyScabSp = swordScabbardEmptySprite != null ? swordScabbardEmptySprite : sheathedSp;
            Sprite sweepSp  = swordSlashSweepSprite != null ? swordSlashSweepSprite : _legacyEquipment.equippedWeaponSprite;
            Sprite thrustSp = swordThrustFlatSprite != null ? swordThrustFlatSprite : _legacyEquipment.equippedWeaponSprite;
            Sprite followSp = swordBackFollowSprite != null ? swordBackFollowSprite : _legacyEquipment.equippedWeaponSprite;
            if (sheathedSp == null)
            {
                wsr.enabled = false;
                if (backScabbardSR != null) backScabbardSR.enabled = false;
                if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
                return;
            }

            EnsureBackScabbardRuntime();
            GetBackCarryLocal(stateCode, facingDir, flipX, out Vector3 tuckPos, out float tuckAngle, out bool scabFlipX, out int tuckOrder);
            float restBaseScale = ((swordSheathedSprite != null || swordRestBackSprite != null) ? 2.0f : 1.0f) * backCarryScale;

            bool wasDrawn = _resheathBlend > 0.001f;
            if (_isSwinging)
            {
                if (!wasDrawn)
                {
                    GameAudioManager.Instance?.PlaySwordDraw(0.80f);
                    Vector2 glintDir = facingDir == 2 ? Vector2.up : (facingDir == 0 ? Vector2.down : (flipX ? Vector2.left : Vector2.right));
                    SwordPullCeremonyVfx.SpawnCombatDrawGlint(transform.position + new Vector3(glintDir.x * 0.22f, 0.36f + glintDir.y * 0.10f, 0f), glintDir);
                }
                _drawnHoldTimer = resheathDelay;
                _resheathBlend = 1f;
            }
            else if (_drawnHoldTimer > 0f)
            {
                _drawnHoldTimer -= dt;
                _resheathBlend = 1f;
            }
            else if (_resheathBlend > 0f)
            {
                _resheathBlend = Mathf.Max(0f, _resheathBlend - dt / Mathf.Max(0.04f, resheathBlendDuration));
                if (_resheathBlend <= 0.001f && wasDrawn)
                {
                    GameAudioManager.Instance?.PlaySwordSheathe();
                }
            }

            // SHEATHED / BACK-CARRY STATE (Idle, Walk, Sprint, Dash) -> scabbard_full (hilt UP, tip DOWN!)
            if (_resheathBlend <= 0.001f)
            {
                if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
                wsr.enabled = false;
                if (backScabbardSR != null)
                {
                    backScabbardSR.enabled = true;
                    backScabbardSR.sprite = sheathedSp;
                    backScabbardSR.transform.localPosition = tuckPos;
                    backScabbardSR.transform.localRotation = Quaternion.Euler(0f, 0f, tuckAngle);
                    backScabbardSR.transform.localScale = Vector3.one * restBaseScale;
                    backScabbardSR.sortingOrder = tuckOrder;
                    backScabbardSR.flipX = scabFlipX;
                }
                else
                {
                    wsr.enabled = true;
                    wsr.sprite = sheathedSp;
                    wsr.transform.localPosition = tuckPos;
                    wsr.transform.localRotation = Quaternion.Euler(0f, 0f, tuckAngle);
                    wsr.transform.localScale = Vector3.one * restBaseScale;
                    wsr.sortingOrder = tuckOrder;
                    wsr.flipX = scabFlipX;
                }
                return;
            }

            // DRAWN STATE -> Swap back-carry to EMPTY scabbard (scabbard_empty) while bare steel blade swings!
            if (backScabbardSR != null)
            {
                backScabbardSR.enabled = true;
                backScabbardSR.sprite = emptyScabSp;
                backScabbardSR.transform.localPosition = tuckPos;
                backScabbardSR.transform.localRotation = Quaternion.Euler(0f, 0f, tuckAngle);
                backScabbardSR.transform.localScale = Vector3.one * restBaseScale;
                backScabbardSR.sortingOrder = tuckOrder;
                backScabbardSR.flipX = scabFlipX;
            }

            // DRAWN 3-HIT COMBO STATE (Strictly locked to _swingAimDir!)
            Vector2 dir = _swingAimDir.sqrMagnitude > 0.01f ? _swingAimDir : Vector2.down;
            float aimDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; // 0 = Right (+X), 90 = Up (+Y)
            float upBaseAngle = aimDeg - 90f; // For UP-pointing poses (slash_sweep & back_follow)
            float sideSign = (dir.x < -0.05f) ? -1f : 1f;
            Vector2 handAnchor = GetHandAnchorLocal(facingDir, flipX);

            Sprite poseSp;
            float poseBaseScale;
            float targetAngle;
            Vector2 wristOffset = Vector2.zero;
            bool behindBody = (facingDir == 2);

            if (_comboStep == 2)
            {
                // HIT 3 — FORWARD THRUST LUNGE (thrust_flat points RIGHT +X -> rotate straight to aimDeg!)
                poseSp = thrustSp;
                poseBaseScale = (swordThrustFlatSprite != null ? 2.0f : 1.0f);
                targetAngle = swordThrustFlatSprite != null ? aimDeg : upBaseAngle;

                if (_isSwinging)
                {
                    float snapEnd = _activeWindup + _activeSnap;
                    if (_swingElapsed < _activeWindup)
                    {
                        float w = Mathf.Clamp01(_swingElapsed / Mathf.Max(0.01f, _activeWindup));
                        wristOffset = -dir * (0.20f * w); // Coil tightly behind shoulder/hip!
                        behindBody = true;
                    }
                    else if (_swingElapsed < snapEnd)
                    {
                        float s = Mathf.Clamp01((_swingElapsed - _activeWindup) / Mathf.Max(0.01f, _activeSnap));
                        float eased = 1f - Mathf.Pow(1f - s, 3f);
                        wristOffset = dir * Mathf.Lerp(-0.16f, 0.34f, eased); // Explosive forward extension!
                        behindBody = (facingDir == 2);
                    }
                    else
                    {
                        float h = Mathf.Clamp01((_swingElapsed - snapEnd) / Mathf.Max(0.01f, _activeHold));
                        wristOffset = dir * Mathf.Lerp(0.34f, 0.22f, h); // Held extended thrust finish
                        behindBody = (facingDir == 2);
                    }
                }
                else
                {
                    wristOffset = dir * 0.14f;
                }
            }
            else
            {
                // HIT 1 (slash_sweep) & HIT 2 (reverse back_follow)
                bool isHit1 = (_comboStep == 0);
                Sprite chosen = isHit1 ? sweepSp : followSp;
                poseSp = chosen;
                poseBaseScale = ((isHit1 ? swordSlashSweepSprite : swordBackFollowSprite) != null ? 2.0f : 1.0f);

                float startRel = isHit1 ? (+88f * sideSign) : (-92f * sideSign);
                float endRel   = isHit1 ? (-90f * sideSign) : (+88f * sideSign);
                float relAngle = endRel;

                if (_isSwinging)
                {
                    float snapEnd = _activeWindup + _activeSnap;
                    if (_swingElapsed < _activeWindup)
                    {
                        float w = Mathf.Clamp01(_swingElapsed / Mathf.Max(0.01f, _activeWindup));
                        float easedW = 1f - (1f - w) * (1f - w);
                        relAngle = Mathf.Lerp(startRel * 0.72f, startRel, easedW);
                        wristOffset = -dir * (0.08f * easedW);
                        behindBody = true;
                    }
                    else if (_swingElapsed < snapEnd)
                    {
                        float s = Mathf.Clamp01((_swingElapsed - _activeWindup) / Mathf.Max(0.01f, _activeSnap));
                        float easedS = 1f - Mathf.Pow(1f - s, 3f);
                        relAngle = Mathf.Lerp(startRel, endRel, easedS);
                        wristOffset = dir * (0.14f * Mathf.Sin(s * Mathf.PI));
                        behindBody = (facingDir == 2);
                    }
                    else
                    {
                        float h = Mathf.Clamp01((_swingElapsed - snapEnd) / Mathf.Max(0.01f, _activeHold));
                        float settle = 1f - Mathf.Pow(1f - h, 2f);
                        float overShoot = Mathf.Sign(endRel - startRel) * 5f;
                        relAngle = Mathf.Lerp(endRel + overShoot, endRel, settle);
                        wristOffset = dir * (0.05f * (1f - settle));
                        behindBody = (facingDir == 2);
                    }
                }
                targetAngle = upBaseAngle + relAngle;
            }

            Vector3 handPos = new Vector3(handAnchor.x + wristOffset.x, handAnchor.y + wristOffset.y, 0f);
            float activeScale = poseBaseScale * ((_comboStep == 2 && _isSwinging && _swingPhase == SwingPhase.SnapActive) ? 1.08f : 1.0f);

            if (_resheathBlend >= 0.999f)
            {
                _lastHandLocalPos = handPos;
                _lastHandLocalAngle = targetAngle;
                _lastDrawnSprite = poseSp;
                _lastDrawnScaleMult = poseBaseScale;

                wsr.sprite = poseSp;
                wsr.transform.localPosition = handPos;
                wsr.transform.localRotation = Quaternion.Euler(0f, 0f, targetAngle);
                wsr.transform.localScale = Vector3.one * activeScale;
                wsr.flipX = false;

                // During active Snap/FollowThrough, mirror blade onto AttackSwordOverlay (Props_High Order 3)
                // so the steel blade ALWAYS stays razor-crisp ON TOP of the smear core (Props_High Order 1)!
                bool drawAboveSmear = attackSwordOverlaySR != null && _isSwinging &&
                                      (_swingPhase == SwingPhase.SnapActive || _swingPhase == SwingPhase.FollowThrough);
                if (drawAboveSmear)
                {
                    wsr.enabled = false;
                    attackSwordOverlaySR.enabled = true;
                    attackSwordOverlaySR.sprite = poseSp;
                    attackSwordOverlaySR.flipX = false;
                    attackSwordOverlaySR.sortingLayerName = "Props_High";
                    attackSwordOverlaySR.sortingOrder = 3;
                    int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
                    Color ovCol = attackSwordOverlaySR.color;
                    if (CombatFeelManager.GetSwordVfxTier(swordLvl) >= 1)
                    {
                        CombatFeelManager.ResolveSwordSlashColors(swordLvl, out _, out Color coreTint);
                        Color bladeTint = Color.Lerp(Color.white, coreTint, 0.34f);
                        attackSwordOverlaySR.color = new Color(bladeTint.r, bladeTint.g, bladeTint.b, ovCol.a);
                    }
                    else
                    {
                        attackSwordOverlaySR.color = new Color(1f, 1f, 1f, ovCol.a);
                    }
                    attackSwordOverlaySR.transform.position = wsr.transform.position;
                    attackSwordOverlaySR.transform.rotation = wsr.transform.rotation;
                    attackSwordOverlaySR.transform.localScale = new Vector3(activeScale, activeScale, 1f);
                }
                else
                {
                    if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
                    wsr.enabled = true;
                    wsr.sortingOrder = behindBody ? 2 : 4;
                }
            }
            else
            {
                if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
                wsr.enabled = true;
                float sm = _resheathBlend * _resheathBlend * (3f - 2f * _resheathBlend);
                wsr.sprite = sm > 0.45f ? (_lastDrawnSprite != null ? _lastDrawnSprite : poseSp) : sheathedSp;
                wsr.transform.localPosition = Vector3.Lerp(tuckPos, _lastHandLocalPos, sm);
                wsr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(tuckAngle, _lastHandLocalAngle, sm));
                wsr.transform.localScale = Vector3.one * Mathf.Lerp(restBaseScale, _lastDrawnScaleMult, sm);
                wsr.sortingOrder = sm > 0.45f ? (behindBody ? 2 : 4) : tuckOrder;
                wsr.flipX = sm > 0.45f ? false : scabFlipX;
            }
        }

        public void CancelActiveAttackForRoll()
        {
            _isSwinging = false;
            _swingPhase = SwingPhase.None;
            _snapVfxSpawned = true;
            _drawnHoldTimer = 0f;
            _resheathBlend = 0f;
            _skillVisualHeightY = 0f;
            _skillVisualTiltZ = 0f;
            if (backScabbardSR != null) backScabbardSR.enabled = false;
            if (attackSwordOverlaySR != null) attackSwordOverlaySR.enabled = false;
            if (_legacyEquipment != null && _legacyEquipment.weaponSR != null) _legacyEquipment.weaponSR.enabled = false;
        }

        public void TriggerDashStart(Vector2 dashDir)
        {
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.04f, 0f), dashDir, count: 5, sizeMult: 0.72f);
        }

        public void TriggerDashEnd(Vector2 dashDir)
        {
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.04f, 0f), -dashDir, count: 4, sizeMult: 0.62f);
        }

        public void TriggerAttackSwing(Vector2 attackDir, int comboStep, bool isHeavy)
        {
            _swingAimDir = attackDir.sqrMagnitude > 0.01f ? attackDir.normalized : Vector2.down;
            _comboStep = Mathf.Clamp(comboStep, 0, 2);
            ComputeScaledSwingTimings(_comboStep, out _activeWindup, out _activeSnap, out _activeHold);
            _swingElapsed = 0f;
            _swingPhase   = SwingPhase.Windup;
            _isSwinging   = true;
            _snapVfxSpawned = false;
            _drawnHoldTimer = resheathDelay;
            _resheathBlend = 1f;
        }

        public void TriggerDamageFlash()
        {
            CombatFeelManager.Instance.TriggerCameraShake(Vector2.right, 0.10f, 0.11f);
        }
    }
}
