using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Aren Visual &amp; Classic 3/4 ARPG Combat Feel Controller:
    /// - DEFAULT MODE (useSmoothSheet = true when wired by Setup Player Aren (Smooth)):
    ///   Drives the 48-frame ArenSmooth sheet (PPU=64, 1:1 world pixel density, URP 2D Sprite-Lit):
    ///   4 breathing Idle frames + 6 ARPG Run frames (Contact A -> Down -> Passing -> Contact B -> Down -> Passing) +
    ///   4 Attack frames + 2 Dash frames per direction (Down, Right [mirror X for Left], Up).
    /// - Falls back gracefully to legacy modular ArenHybridEquipment 48-frame strips if SmoothBody is not yet baked.
    /// - Shared classic ARPG combat feel:
    ///   * Tight oval contact shadow locked under feet + warm-earth footstep dust puffs strictly on Contact frames
    ///   * Hand-anchored sword (hidden until [E] Rut Kiem Co unlock; zero idle hovering — tucks cleanly to back/hip)
    ///   * Crisp 3-phase attack state machine (Windup -> Snap Active -> Follow-through Hold) with 4 alternating combo angles
    ///     and sharp white-edge / icy-cyan pixel crescent smears locked strictly to the attack hitbox direction.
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

        [Header("Smooth Sheet Frame Arrays (Down / Right [flipX=Left] / Up)")]
        public Sprite[] downIdle4;
        public Sprite[] downRun6;
        public Sprite[] downAttack4;
        public Sprite[] downDash2;

        public Sprite[] rightIdle4;
        public Sprite[] rightRun6;
        public Sprite[] rightAttack4;
        public Sprite[] rightDash2;

        public Sprite[] upIdle4;
        public Sprite[] upRun6;
        public Sprite[] upAttack4;
        public Sprite[] upDash2;

        [Header("Classic Pixel-Art Grounded Motion")]
        [Range(0f, 2.5f)]    public float classicWalkBobPixels = 1.5f;
        [Range(8f, 20f)]     public float classicWalkBobSpeed = 13.5f;
        [Range(0.35f, 1.0f)] public float contactShadowAlpha = 0.65f;

        [Header("Hand Anchor Offsets (BodyParts Local @ PPU=32, 0.5x World)")]
        public Vector2 handOffsetDown  = new Vector2( 0.24f, 0.53f);
        public Vector2 handOffsetRight = new Vector2( 0.18f, 0.53f);
        public Vector2 handOffsetLeft  = new Vector2(-0.18f, 0.53f);
        public Vector2 handOffsetUp    = new Vector2( 0.25f, 0.58f);

        [Header("Snug Back-Tuck Pose When Sheathed (No Idle Hovering)")]
        public Vector2 backTuckOffsetDown = new Vector2(-0.11f, 0.64f);
        public float   backTuckAngleDown  = -146f;
        public Vector2 backTuckOffsetSide = new Vector2(-0.16f, 0.64f);
        public float   backTuckAngleSide  = -140f;
        public Vector2 backTuckOffsetUp   = new Vector2(-0.11f, 0.65f);
        public float   backTuckAngleUp    = -144f;
        [Range(0.70f, 1.05f)] public float backTuckScale = 0.88f;

        [Header("3-Phase Attack Timing (Classic 3/4 ARPG Snappy Feel)")]
        [Range(0.05f, 0.11f)] public float windupDuration = 0.075f;
        [Range(0.04f, 0.09f)] public float snapActiveDuration = 0.060f;
        [Range(0.09f, 0.20f)] public float followThroughHoldDuration = 0.140f;
        [Range(0.00f, 0.03f)] public float finisherExtraWindup = 0.012f;
        [Range(0.15f, 0.80f)] public float resheathDelay = 0.36f;
        [Range(0.05f, 0.24f)] public float resheathBlendDuration = 0.11f;
        [Range(0.75f, 1.50f)] public float slashRadius = 1.02f;

        private ArenHybridEquipment _legacyEquipment;
        private Transform _bodyPartsTransform;
        private ProjectedSpriteShadow _legacyCastShadow;

        private bool _modeInitialized;
        private bool _appliedSmooth;
        private float _bobPhase;

        // Shared 3-Phase Attack State Machine (4-hit alternating combo)
        private bool _isSwinging;
        private SwingPhase _swingPhase = SwingPhase.None;
        private float _swingElapsed;
        private float _activeWindup;
        private float _activeSnap;
        private float _activeHold;
        private int _comboStep; // 0 = low horizontal sweep, 1 = overhead vertical chop, 2 = reverse diagonal slash, 3 = wider finishing sweep
        private Vector2 _swingAimDir = Vector2.down;
        private bool _snapSmearSpawned;
        private float _drawnHoldTimer;
        private float _resheathBlend;
        private Vector3 _lastHandLocalPos;
        private float _lastHandLocalAngle;

        public bool IsSmoothActive =>
            useSmoothSheet &&
            smoothVisualRoot != null &&
            smoothBodySR != null &&
            downRun6 != null && downRun6.Length >= 6 && downRun6[0] != null;

        public ProjectedSpriteShadow ActiveCastShadow => IsSmoothActive ? null : _legacyCastShadow;
        public SwingPhase CurrentSwingPhase => _swingPhase;
        public bool HasReachedSnapActive => _isSwinging && (_swingPhase == SwingPhase.SnapActive || _swingPhase == SwingPhase.FollowThrough);
        public Vector2 LockedSwingDirection => _swingAimDir;

        public float GetTotalAttackDuration(int comboStep)
        {
            float w = windupDuration + (comboStep == 3 ? finisherExtraWindup : 0f);
            return w + snapActiveDuration + followThroughHoldDuration;
        }

        /// <summary>
        /// Maps the 3-phase attack timeline onto the 4 attack frames:
        /// Windup -> 0, Snap Active -> 1..2, Follow-through Hold -> 3.
        /// </summary>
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
            EnsureContactShadowRuntime();
            ApplyVisualMode(force: true);
        }

        private void OnEnable()
        {
            CacheReferences();
            EnsureContactShadowRuntime();
            ApplyVisualMode(force: true);
        }

        private void OnValidate()
        {
            CacheReferences();
            ApplyVisualMode(force: true);
        }

        private void OnDisable()
        {
            ResetBodyPartsTransform();
        }

        private void CacheReferences()
        {
            if (_legacyEquipment == null) _legacyEquipment = GetComponent<ArenHybridEquipment>();
            if (_bodyPartsTransform == null) _bodyPartsTransform = transform.Find("BodyParts");
            if (_legacyEquipment != null && _legacyEquipment.bodySR != null)
                _legacyCastShadow = _legacyEquipment.bodySR.GetComponent<ProjectedSpriteShadow>();
            if (contactShadowSR == null)
            {
                Transform existing = transform.Find("ArenContactShadow") ?? transform.Find("ChibiContactShadow");
                if (existing != null) contactShadowSR = existing.GetComponent<SpriteRenderer>();
            }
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
                if (smoothOn)
                {
                    ToggleLegacyRenderer(_legacyEquipment.hatSR, false);
                }
            }

            if (_legacyCastShadow != null)
            {
                _legacyCastShadow.enabled = !smoothOn;
                _legacyCastShadow.RefreshProperties(force: false);
            }

            ResetBodyPartsTransform();
            SyncSwordVisibility();
        }

        private void ResetBodyPartsTransform()
        {
            if (_bodyPartsTransform != null)
            {
                _bodyPartsTransform.localPosition = Vector3.zero;
                _bodyPartsTransform.localRotation = Quaternion.identity;
                _bodyPartsTransform.localScale = Vector3.one;
            }
        }

        private static void ToggleLegacyRenderer(SpriteRenderer sr, bool active)
        {
            if (sr != null) sr.enabled = active;
        }

        public void SyncSwordVisibility()
        {
            bool unlocked = Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            if (_legacyEquipment != null)
            {
                if (_legacyEquipment.weaponSR != null)
                    _legacyEquipment.weaponSR.enabled = unlocked && _legacyEquipment.equippedWeaponSprite != null;
                if (_legacyEquipment.slashFxSR != null)
                    _legacyEquipment.slashFxSR.enabled = false;
            }
        }

        public void SetTint(Color c)
        {
            if (smoothBodySR != null) smoothBodySR.color = c;
        }

        public void TriggerFootstepDust(Vector2 moveDir, int count = 2, float sizeMult = 0.62f)
        {
            Vector2 dir = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : Vector2.down;
            Vector3 footPos = transform.position + new Vector3(-dir.x * 0.10f, 0.03f, 0f);
            CombatFeelManager.Instance.SpawnDustBurst(footPos, dir, count: count, sizeMult: sizeMult);
        }

        /// <summary>
        /// Drives Smooth 48-frame sprites (or legacy fallback) + tight oval contact shadow + hand-anchored 3-phase weapon.
        /// stateCode: 0 = Idle, 1 = Run, 2 = Dash, 3 = Attack.
        /// </summary>
        public void UpdateClassicCombatVisuals(
            int stateCode,
            int animSubIndex,
            Vector2 moveInput,
            Vector2 velocity,
            int facingDir,
            bool flipX,
            float dt)
        {
            ApplyVisualMode();
            EnsureContactShadowRuntime();

            bool isMoving = stateCode == 1 && (moveInput.sqrMagnitude > 0.02f || velocity.sqrMagnitude > 0.12f);
            bool smoothOn = IsSmoothActive;

            if (smoothOn)
            {
                Sprite target = ResolveSmoothSprite(stateCode, facingDir, animSubIndex);
                if (target != null && smoothBodySR != null)
                {
                    smoothBodySR.sprite = target;
                    smoothBodySR.flipX = (facingDir == 1) && flipX;
                }

                // Baked 1-2px vertical bounce is already inside aren_smooth_sheet.png!
                // Keep BodyParts anchored at zero so planted feet NEVER float or ice-skate.
                ResetBodyPartsTransform();
                _bobPhase = 0f;

                // Subtle contact shadow breathing strictly tied to the Passing frames (run_2 / run_5).
                if (contactShadowSR != null)
                {
                    contactShadowSR.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                    bool airbornePassing = isMoving && (animSubIndex == 2 || animSubIndex == 5);
                    float shScale = airbornePassing ? 1.72f : 1.88f;
                    contactShadowSR.transform.localScale = new Vector3(shScale, 1.70f, 1f);
                }
            }
            else
            {
                // Fallback bob for legacy 4-frame modular strips before Smooth sheet is baked.
                float bobLocalY = 0f;
                if (isMoving)
                {
                    _bobPhase += dt * classicWalkBobSpeed;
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
                    float shScale = bobLocalY > 0.01f ? 1.78f : 1.88f;
                    contactShadowSR.transform.localScale = new Vector3(shScale, 1.70f, 1f);
                }
            }

            AdvanceSwingTimeline(dt);
            UpdateClassicWeaponAnchor(facingDir, flipX, dt);
        }

        private Sprite ResolveSmoothSprite(int stateCode, int facingDir, int subIndex)
        {
            Sprite[] arr;
            switch (facingDir)
            {
                case 2: // Up
                    arr = stateCode == 1 ? upRun6 : (stateCode == 2 ? upDash2 : (stateCode == 3 ? upAttack4 : upIdle4));
                    break;
                case 1: // Right (mirrored via flipX for Left)
                    arr = stateCode == 1 ? rightRun6 : (stateCode == 2 ? rightDash2 : (stateCode == 3 ? rightAttack4 : rightIdle4));
                    break;
                default: // Down
                    arr = stateCode == 1 ? downRun6 : (stateCode == 2 ? downDash2 : (stateCode == 3 ? downAttack4 : downIdle4));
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
                SpawnPhase2CrescentIfNeeded();
            }
            else if (_swingElapsed < total)
            {
                _swingPhase = SwingPhase.FollowThrough;
                SpawnPhase2CrescentIfNeeded();
            }
            else
            {
                SpawnPhase2CrescentIfNeeded();
                _isSwinging = false;
                _swingPhase = SwingPhase.None;
            }
        }

        private void SpawnPhase2CrescentIfNeeded()
        {
            if (_snapSmearSpawned) return;
            _snapSmearSpawned = true;

            GetComboArcParams(_comboStep, _swingAimDir, out _, out _, out bool flipArc, out float smearScaleX, out float smearScaleY, out float smearAngleOffset);
            bool isFinisher = (_comboStep == 3);

            Vector3 origin = transform.position + new Vector3(0f, 0.34f, 0f);
            CombatFeelManager.Instance.SpawnSlashArc(
                origin,
                _swingAimDir,
                flipArc: flipArc,
                scale: slashRadius * smearScaleX,
                isHeavy: isFinisher,
                scaleYMult: smearScaleY,
                angleOffsetDeg: smearAngleOffset,
                forwardOffset: 0.14f);
        }

        private static void GetComboArcParams(
            int step,
            Vector2 attackDir,
            out float startRelDeg,
            out float endRelDeg,
            out bool flipArc,
            out float smearScaleX,
            out float smearScaleY,
            out float smearAngleOffsetDeg)
        {
            float sideSign = (attackDir.x < -0.05f) ? -1f : 1f;
            switch (step)
            {
                case 0: // Low horizontal sweep
                    startRelDeg = +86f * sideSign;
                    endRelDeg   = -92f * sideSign;
                    flipArc = sideSign < 0f;
                    smearScaleX = 0.98f;
                    smearScaleY = 0.96f;
                    smearAngleOffsetDeg = 0f;
                    break;
                case 1: // Overhead vertical chop
                    startRelDeg = +134f * sideSign;
                    endRelDeg   = -58f * sideSign;
                    flipArc = sideSign < 0f;
                    smearScaleX = 1.02f;
                    smearScaleY = 0.72f;
                    smearAngleOffsetDeg = +12f * sideSign;
                    break;
                case 2: // Reverse diagonal slash
                    startRelDeg = -94f * sideSign;
                    endRelDeg   = +92f * sideSign;
                    flipArc = sideSign > 0f;
                    smearScaleX = 1.02f;
                    smearScaleY = 0.90f;
                    smearAngleOffsetDeg = -10f * sideSign;
                    break;
                default: // Hit 4: Wider finishing sweep
                    startRelDeg = +112f * sideSign;
                    endRelDeg   = -118f * sideSign;
                    flipArc = sideSign < 0f;
                    smearScaleX = 1.18f;
                    smearScaleY = 1.10f;
                    smearAngleOffsetDeg = 0f;
                    break;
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

        private void GetBackTuckLocal(int facingDir, bool flipX, out Vector3 localPos, out float angleZ, out int sortingOrder)
        {
            switch (facingDir)
            {
                case 2:
                    localPos = new Vector3(backTuckOffsetUp.x, backTuckOffsetUp.y, 0f);
                    angleZ = backTuckAngleUp;
                    sortingOrder = 6;
                    break;
                case 1:
                {
                    float s = flipX ? -1f : 1f;
                    localPos = new Vector3(backTuckOffsetSide.x * s, backTuckOffsetSide.y, 0f);
                    angleZ = backTuckAngleSide * s;
                    sortingOrder = 1;
                    break;
                }
                default:
                    localPos = new Vector3(backTuckOffsetDown.x, backTuckOffsetDown.y, 0f);
                    angleZ = backTuckAngleDown;
                    sortingOrder = 1;
                    break;
            }
        }

        public void SnapClassicWeaponImmediate(int facingDir, bool flipX)
        {
            UpdateClassicWeaponAnchor(facingDir, flipX, 0f);
        }

        private void UpdateClassicWeaponAnchor(int facingDir, bool flipX, float dt)
        {
            if (_legacyEquipment == null) return;
            if (_legacyEquipment.slashFxSR != null) _legacyEquipment.slashFxSR.enabled = false;

            SpriteRenderer wsr = _legacyEquipment.weaponSR;
            if (wsr == null) return;

            bool unlocked = Application.isPlaying && PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasSword;
            if (!unlocked || _legacyEquipment.equippedWeaponSprite == null)
            {
                wsr.enabled = false;
                return;
            }

            wsr.enabled = true;
            wsr.sprite = _legacyEquipment.equippedWeaponSprite;

            GetBackTuckLocal(facingDir, flipX, out Vector3 tuckPos, out float tuckAngle, out int tuckOrder);

            if (_isSwinging)
            {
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
            }

            if (_resheathBlend <= 0.001f)
            {
                wsr.transform.localPosition = tuckPos;
                wsr.transform.localRotation = Quaternion.Euler(0f, 0f, tuckAngle);
                wsr.transform.localScale = Vector3.one * backTuckScale;
                wsr.sortingOrder = tuckOrder;
                wsr.flipX = false;
                return;
            }

            Vector2 dir = _swingAimDir.sqrMagnitude > 0.01f ? _swingAimDir : Vector2.down;
            float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            GetComboArcParams(_comboStep, dir, out float startRel, out float endRel, out _, out _, out _, out _);

            Vector2 handAnchor = GetHandAnchorLocal(facingDir, flipX);
            float relAngle;
            Vector2 wristOffset = Vector2.zero;
            bool behindBody = (facingDir == 2);

            if (_isSwinging)
            {
                float snapEnd = _activeWindup + _activeSnap;
                if (_swingElapsed < _activeWindup)
                {
                    float w = Mathf.Clamp01(_swingElapsed / Mathf.Max(0.01f, _activeWindup));
                    float easedW = 1f - (1f - w) * (1f - w);
                    relAngle = Mathf.Lerp(startRel * 0.72f, startRel, easedW);
                    wristOffset = -dir * (0.08f * easedW) + (_comboStep == 1 ? new Vector2(0f, 0.11f * easedW) : Vector2.zero);
                    behindBody = true;
                }
                else if (_swingElapsed < snapEnd)
                {
                    float s = Mathf.Clamp01((_swingElapsed - _activeWindup) / Mathf.Max(0.01f, _activeSnap));
                    float easedS = 1f - Mathf.Pow(1f - s, 3f);
                    relAngle = Mathf.Lerp(startRel, endRel, easedS);
                    wristOffset = dir * (0.09f * Mathf.Sin(s * Mathf.PI)) + (_comboStep == 1 ? new Vector2(0f, Mathf.Lerp(0.08f, -0.04f, easedS)) : Vector2.zero);
                    behindBody = (facingDir == 2);
                }
                else
                {
                    float h = Mathf.Clamp01((_swingElapsed - snapEnd) / Mathf.Max(0.01f, _activeHold));
                    float settle = 1f - Mathf.Pow(1f - h, 2f);
                    float overShoot = Mathf.Sign(endRel - startRel) * 5f;
                    relAngle = Mathf.Lerp(endRel + overShoot, endRel, settle);
                    wristOffset = dir * (0.04f * (1f - settle));
                    behindBody = (facingDir == 2);
                }
            }
            else
            {
                relAngle = endRel;
            }

            float targetAngle = baseAngle + relAngle;
            Vector3 handPos = new Vector3(handAnchor.x + wristOffset.x, handAnchor.y + wristOffset.y, 0f);
            float activeScale = (_comboStep == 3 && _isSwinging && _swingPhase == SwingPhase.SnapActive) ? 1.06f : 1.0f;

            if (_resheathBlend >= 0.999f)
            {
                _lastHandLocalPos = handPos;
                _lastHandLocalAngle = targetAngle;
                wsr.transform.localPosition = handPos;
                wsr.transform.localRotation = Quaternion.Euler(0f, 0f, targetAngle);
                wsr.transform.localScale = Vector3.one * activeScale;
                wsr.sortingOrder = behindBody ? 1 : 7;
                wsr.flipX = false;
            }
            else
            {
                float sm = _resheathBlend * _resheathBlend * (3f - 2f * _resheathBlend);
                wsr.transform.localPosition = Vector3.Lerp(tuckPos, _lastHandLocalPos, sm);
                wsr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(tuckAngle, _lastHandLocalAngle, sm));
                wsr.transform.localScale = Vector3.one * Mathf.Lerp(backTuckScale, 1.0f, sm);
                wsr.sortingOrder = sm > 0.45f ? (behindBody ? 1 : 7) : tuckOrder;
                wsr.flipX = false;
            }
        }

        public void TriggerDashStart(Vector2 dashDir)
        {
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.04f, 0f), dashDir, count: 4, sizeMult: 0.78f);
        }

        public void TriggerDashEnd(Vector2 dashDir)
        {
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.04f, 0f), -dashDir, count: 2, sizeMult: 0.62f);
        }

        public void TriggerAttackSwing(Vector2 attackDir, int comboStep, bool isHeavy)
        {
            _swingAimDir = attackDir.sqrMagnitude > 0.01f ? attackDir.normalized : Vector2.down;
            _comboStep = Mathf.Clamp(comboStep, 0, 3);
            _activeWindup = windupDuration + (_comboStep == 3 ? finisherExtraWindup : 0f);
            _activeSnap   = snapActiveDuration;
            _activeHold   = followThroughHoldDuration;
            _swingElapsed = 0f;
            _swingPhase   = SwingPhase.Windup;
            _isSwinging   = true;
            _snapSmearSpawned = false;
            _drawnHoldTimer = resheathDelay;
            _resheathBlend = 1f;
        }

        public void TriggerDamageFlash()
        {
            CombatFeelManager.Instance.TriggerCameraShake(Vector2.right, 0.10f, 0.11f);
        }
    }
}
