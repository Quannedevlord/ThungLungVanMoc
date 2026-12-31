using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.Systems.MiniBoss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Player
{
    /// <summary>
    /// Real combat execution + custom 2D pixel-art VFX controller for Aren's 5 Active Skills (Q / R / C)
    /// and shared combat hit resolution (Sắc Bén crits + Huyết Kiếm lifesteal + TrainingDummy support).
    /// Driven 100% by SkillCatalog &amp; PlayerProgressState (Single Source of Truth).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenSkillController : MonoBehaviour
    {
        private enum ActiveCastType { None, PiercingDash, Whirlwind, LeapSlash, SwordWaveCast }

        private sealed class AnimatedVfxInstance
        {
            public GameObject go;
            public SpriteRenderer sr;
            public Sprite[] frames;
            public Transform followTarget;
            public Vector3 followOffset;
            public float age;
            public float duration;
            public float rotateDegPerSec;
            public Vector3 startScale;
            public Vector3 endScale;
            public Vector3 driftVelocity;
            public Color baseColor;
            public bool fadeLastHalf;
        }

        private sealed class SwordWaveProjectile
        {
            public GameObject go;
            public SpriteRenderer sr;
            public Sprite[] frames;
            public Vector2 dir;
            public float speed;
            public float traveled;
            public float maxRange;
            public float hitRadius;
            public float age;
            public float maxLifetime;
            public float damageMult;
            public float knockback;
            public int remainingPierces;
            public float sparkTimer;
            public readonly HashSet<int> hitIds = new HashSet<int>();
        }

        private ArenPlayerController _player;
        private Rigidbody2D _rb;
        private ArenChibiVisuals _visuals;
        private SkillVfxLibrary _vfx;

        // Per-skill independent cooldown timers (keyed by skillId)
        private readonly Dictionary<string, float> _cooldownRem = new Dictionary<string, float>();
        private readonly Dictionary<string, float> _cooldownDur = new Dictionary<string, float>();

        // Active blocking / movement cast state
        private ActiveCastType _castType = ActiveCastType.None;
        private SkillCatalog.ActiveSkillSpec _castSpec;
        private float _castElapsed;
        private float _castDuration;
        private Vector2 _castDir = Vector2.down;
        private float _castMoveDistRemaining;
        private float _castTotalDist;
        private float _afterimageTimer;
        private int _afterimagesSpawned;
        private int _whirlwindHitsFired;
        private bool _leapLanded;
        private bool _waveSpawned;
        private readonly HashSet<int> _castHitTargetIds = new HashSet<int>();
        private readonly RaycastHit2D[] _wallCastHits = new RaycastHit2D[8];

        // Hộ Thể / Khiên Hộ Thuẫn (Guard) multi-layered Aegis barrier state
        private float _guardRemaining;
        private float _guardDuration;
        private float _guardDamageReduction;
        private GameObject _guardAuraGo;
        private SpriteRenderer _guardAuraSr;
        private GameObject _guardDomeGo;
        private SpriteRenderer _guardDomeSr;
        private readonly GameObject[] _guardShieldOrbs = new GameObject[3];
        private readonly SpriteRenderer[] _guardShieldOrbSrs = new SpriteRenderer[3];
        private ParticleSystem _guardEmbersPs;
        private Material _guardAdditiveMat;
        private float _guardAnimTimer;
        private float _guardImpactFlashTimer;

        // Live VFX & Projectiles (cleaned automatically on scene reload / death / reset)
        private readonly List<AnimatedVfxInstance> _activeVfx = new List<AnimatedVfxInstance>();
        private readonly List<SwordWaveProjectile> _projectiles = new List<SwordWaveProjectile>();

        public bool IsBlockingMovement => _castType == ActiveCastType.PiercingDash || _castType == ActiveCastType.LeapSlash;
        public bool IsBlockingBasicAttackOrRoll => _castType != ActiveCastType.None;
        public bool HasSkillIFrames => _castType == ActiveCastType.PiercingDash;
        public bool IsLeaping => _castType == ActiveCastType.LeapSlash;
        public float MoveSpeedMultiplierDuringSkill => _castType == ActiveCastType.Whirlwind ? 0.55f : 1f;
        public bool IsGuardActive => _guardRemaining > 0.001f;
        public float ActiveGuardDamageReduction => IsGuardActive ? _guardDamageReduction : 0f;
        public bool HasKnockbackImmunity => IsGuardActive;

        private void Awake()
        {
            _player = GetComponent<ArenPlayerController>();
            _rb = GetComponent<Rigidbody2D>();
            _visuals = GetComponent<ArenChibiVisuals>();
            _vfx = SkillVfxLibrary.LoadOptional();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ClearAllSkillState(resetCooldowns: false);
        }

        private void OnDestroy()
        {
            ClearAllSkillState(resetCooldowns: true);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Clear transient cast, flying projectiles & scene-bound VFX cleanly across transitions
            EndActiveCastVisuals();
            _castType = ActiveCastType.None;
            DestroyAllProjectilesAndVfx();
            PushCooldownsToHud();
        }

        public void ClearAllSkillState(bool resetCooldowns)
        {
            EndActiveCastVisuals();
            _castType = ActiveCastType.None;
            _castHitTargetIds.Clear();

            _guardRemaining = 0f;
            _guardDuration = 0f;
            _guardDamageReduction = 0f;
            DestroyGuardAura();
            DestroyAllProjectilesAndVfx();

            if (resetCooldowns)
            {
                _cooldownRem.Clear();
                _cooldownDur.Clear();
                if (PlayerStatusHud.Instance != null)
                {
                    for (int i = 0; i < 3; i++)
                        PlayerStatusHud.Instance.SetSkillCooldown(i, 0f, 1f);
                }
            }
        }

        public bool TryCastSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return false;
            if (EscMenuHud.IsMenuOpen || Time.timeScale <= 0.001f) return false;
            if (_player == null || _player.IsDead || _player.IsRolling || _player.IsHurtStunned) return false;
            if (IsBlockingBasicAttackOrRoll) return false;

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (stats == null) return false;

            if (!stats.HasSword)
            {
                PlayerStatusHud.Instance?.FlashSkillUnavailable(slotIndex);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast("Cần rút Kiếm Cổ tại Kiếm Tràng để thi triển kỹ năng!", 1.8f);
                return false;
            }

            string skillId = (stats.EquippedActiveSkillIds != null && slotIndex < stats.EquippedActiveSkillIds.Length)
                ? stats.EquippedActiveSkillIds[slotIndex]
                : string.Empty;

            if (string.IsNullOrEmpty(skillId))
            {
                PlayerStatusHud.Instance?.FlashSkillUnavailable(slotIndex);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return false;
            }

            int rank = stats.GetSkillRank(skillId);
            if (rank <= 0)
            {
                PlayerStatusHud.Instance?.FlashSkillUnavailable(slotIndex);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return false;
            }

            if (GetRemainingCooldown(skillId) > 0.01f)
            {
                PlayerStatusHud.Instance?.FlashSkillUnavailable(slotIndex);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return false;
            }

            SkillCatalog.ActiveSkillSpec spec = SkillCatalog.GetActiveSpec(skillId, rank);
            if (stats.IsExhausted || stats.CurrentStamina < spec.staminaCost)
            {
                stats.NotifyStaminaDenied();
                PlayerStatusHud.Instance?.FlashSkillUnavailable(slotIndex);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return false;
            }

            // Deduct Stamina & start independent cooldown
            if (!stats.TryConsumeStamina(spec.staminaCost))
            {
                PlayerStatusHud.Instance?.FlashSkillUnavailable(slotIndex);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                return false;
            }

            _cooldownRem[skillId] = spec.cooldown;
            _cooldownDur[skillId] = spec.cooldown;
            PlayerStatusHud.Instance?.SetSkillCooldown(slotIndex, spec.cooldown, spec.cooldown);

            EnsureVfxLoaded();
            ExecuteSkill(spec);
            return true;
        }

        public float GetRemainingCooldown(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return 0f;
            return _cooldownRem.TryGetValue(skillId, out float rem) ? Mathf.Max(0f, rem) : 0f;
        }

        private void ExecuteSkill(SkillCatalog.ActiveSkillSpec spec)
        {
            Vector2 aimDir = _player.ResolveAimDirection();
            if (aimDir.sqrMagnitude < 0.01f) aimDir = Vector2.down;
            aimDir.Normalize();

            switch (spec.id)
            {
                case "skill_piercing_dash":
                    StartPiercingDash(spec, aimDir);
                    break;
                case "skill_whirlwind":
                    StartWhirlwind(spec, aimDir);
                    break;
                case "skill_leap_slash":
                    StartLeapSlash(spec, aimDir);
                    break;
                case "skill_guard":
                    ActivateGuard(spec);
                    break;
                case "skill_sword_wave":
                    StartSwordWave(spec, aimDir);
                    break;
            }
        }

        #region Skill 1: Đâm Xuyên (Piercing Dash)

        private void StartPiercingDash(SkillCatalog.ActiveSkillSpec spec, Vector2 aimDir)
        {
            _player.CancelBasicAttackForSkill();
            _player.SetFacingFromDirection(aimDir);

            _castType = ActiveCastType.PiercingDash;
            _castSpec = spec;
            _castElapsed = 0f;
            _castDuration = Mathf.Max(0.14f, spec.duration);
            _castDir = aimDir;
            _castTotalDist = spec.range;
            _castMoveDistRemaining = spec.range;
            _afterimageTimer = 0f;
            _afterimagesSpawned = 0;
            _castHitTargetIds.Clear();

            GameAudioManager.Instance?.PlaySkillSfx(spec.id);
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.06f, 0f), -aimDir, count: 6, sizeMult: 0.78f);

            // Spawn pointed pixel-art thrust-lance smear aligned to dash direction (tier-aware: Emerald at +2!)
            int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite[] frames = _vfx != null
                ? CombatFeelManager.GetSwordTierFrames(_vfx.piercingLanceFrames, swordLvl, _vfx.piercingLanceFramesEmerald)
                : null;
            if (frames != null && frames.Length > 0 && frames[0] != null)
            {
                float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                SpawnAnimatedVfx(
                    "VFX_PiercingLance",
                    frames,
                    transform.position + new Vector3(0f, 0.36f, 0f) + (Vector3)(aimDir * 0.42f),
                    angle,
                    sortingLayer: "Props_High",
                    sortingOrder: 3,
                    duration: _castDuration + 0.08f,
                    startScale: new Vector3(1.05f, 0.95f, 1f),
                    endScale: new Vector3(1.25f, 0.72f, 1f),
                    follow: transform,
                    followOffset: new Vector3(0f, 0.36f, 0f) + (Vector3)(aimDir * 0.45f));
            }
        }

        private void TickPiercingDashFixed(float fdt)
        {
            if (_castMoveDistRemaining <= 0.001f) return;
            float speed = _castTotalDist / Mathf.Max(0.08f, _castDuration);
            float step = Mathf.Min(_castMoveDistRemaining, speed * fdt);
            float moved = MoveCollisionSafeThroughEnemies(_castDir, step);
            _castMoveDistRemaining -= moved;
            if (moved < step * 0.25f)
            {
                // Hit a solid wall/cliff — stop dash cleanly without clipping!
                _castMoveDistRemaining = 0f;
            }
        }

        private void TickPiercingDashUpdate(float dt)
        {
            _castElapsed += dt;

            // 3 fading afterimages along the dash trail (emerald-jade glow when Ancient Sword >= +2!)
            _afterimageTimer -= dt;
            if (_afterimagesSpawned < 3 && _afterimageTimer <= 0f)
            {
                float[] alphas = { 0.50f, 0.34f, 0.18f };
                int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
                Color afterTint = CombatFeelManager.GetSwordVfxTier(swordLvl) >= 1
                    ? new Color(0.32f, 0.92f, 0.58f, alphas[_afterimagesSpawned])
                    : new Color(0.98f, 0.84f, 0.48f, alphas[_afterimagesSpawned]);
                _visuals?.SpawnDashAfterimage(afterTint, 0.18f);
                _afterimagesSpawned++;
                _afterimageTimer = _castDuration * 0.28f;
            }

            // Pierce enemies & training dummies along corridor (strictly once per target!)
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.35f) + _castDir * 0.30f;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, _castSpec.radius);
            for (int i = 0; i < hits.Length; i++)
            {
                TryDamageColliderOnce(hits[i], _castHitTargetIds, _castSpec.damageMultiplier, _castDir, _castSpec.knockback, forceHeavyFeedback: true);
            }

            if (_castElapsed >= _castDuration)
            {
                CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.06f, 0f), _castDir, count: 4, sizeMult: 0.65f);
                FinishActiveCast();
            }
        }

        #endregion

        #region Skill 2: Chém Xoáy (Whirlwind)

        private void StartWhirlwind(SkillCatalog.ActiveSkillSpec spec, Vector2 aimDir)
        {
            _player.CancelBasicAttackForSkill();
            _player.SetFacingFromDirection(aimDir);

            _castType = ActiveCastType.Whirlwind;
            _castSpec = spec;
            _castElapsed = 0f;
            _castDuration = Mathf.Max(0.42f, spec.duration);
            _castDir = aimDir;
            _whirlwindHitsFired = 0;
            _castHitTargetIds.Clear();

            GameAudioManager.Instance?.PlaySkillSfx(spec.id);

            int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite[] frames = _vfx != null
                ? CombatFeelManager.GetSwordTierFrames(_vfx.whirlwindRingFrames, swordLvl, _vfx.whirlwindRingFramesEmerald)
                : null;
            if (frames != null && frames.Length > 0 && frames[0] != null)
            {
                float ringScale = Mathf.Clamp(spec.radius / 0.92f, 1.55f, 2.25f);
                SpawnAnimatedVfx(
                    "VFX_WhirlwindRing",
                    frames,
                    transform.position + new Vector3(0f, 0.34f, 0f),
                    angleDeg: 0f,
                    sortingLayer: "Props_High",
                    sortingOrder: 2,
                    duration: _castDuration + 0.06f,
                    startScale: new Vector3(ringScale * 0.90f, ringScale * 0.80f, 1f),
                    endScale: new Vector3(ringScale * 1.08f, ringScale * 0.94f, 1f),
                    follow: transform,
                    followOffset: new Vector3(0f, 0.34f, 0f),
                    rotateDegPerSec: -780f);
            }
        }

        private void TickWhirlwindUpdate(float dt)
        {
            _castElapsed += dt;
            float progress = Mathf.Clamp01(_castElapsed / Mathf.Max(0.1f, _castDuration));

            // Subtle crisp spinning tilt on Aren's visual child
            float spinTilt = Mathf.Sin(progress * Mathf.PI * _castSpec.hitCount * 2f) * 11f;
            _visuals?.SetSkillVisualOffset(0.03f, spinTilt);

            int totalHits = Mathf.Max(1, _castSpec.hitCount);
            float pulseInterval = _castDuration / totalHits;
            while (_whirlwindHitsFired < totalHits && _castElapsed >= _whirlwindHitsFired * pulseInterval)
            {
                _whirlwindHitsFired++;
                FireWhirlwindPulse();
            }

            if (_castElapsed >= _castDuration)
            {
                FinishActiveCast();
            }
        }

        private void FireWhirlwindPulse()
        {
            _castHitTargetIds.Clear(); // Fresh set per pulse so each pulse hits every nearby enemy once
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.32f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, _castSpec.radius);
            bool finalPulse = (_whirlwindHitsFired >= _castSpec.hitCount);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;
                Vector2 radial = ((Vector2)col.transform.position - (Vector2)transform.position);
                radial = radial.sqrMagnitude > 0.001f ? radial.normalized : _castDir;
                TryDamageColliderOnce(col, _castHitTargetIds, _castSpec.damageMultiplier, radial, _castSpec.knockback * (finalPulse ? 1.15f : 0.72f), forceHeavyFeedback: finalPulse);
            }

            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.05f, 0f), Random.insideUnitCircle.normalized, count: 3, sizeMult: 0.62f);
        }

        #endregion

        #region Skill 3: Nhảy Chém (Leap Slash)

        private void StartLeapSlash(SkillCatalog.ActiveSkillSpec spec, Vector2 aimDir)
        {
            _player.CancelBasicAttackForSkill();
            _player.SetFacingFromDirection(aimDir);

            _castType = ActiveCastType.LeapSlash;
            _castSpec = spec;
            _castElapsed = 0f;
            _castDuration = Mathf.Max(0.24f, spec.duration);
            _castDir = aimDir;
            _castTotalDist = spec.range;
            _castMoveDistRemaining = spec.range;
            _leapLanded = false;
            _castHitTargetIds.Clear();

            GameAudioManager.Instance?.PlaySkillSfx(spec.id, isSecondaryImpact: false);
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.04f, 0f), -aimDir, count: 5, sizeMult: 0.72f);
        }

        private void TickLeapSlashFixed(float fdt)
        {
            if (_leapLanded || _castMoveDistRemaining <= 0.001f) return;
            float speed = _castTotalDist / Mathf.Max(0.12f, _castDuration);
            float step = Mathf.Min(_castMoveDistRemaining, speed * fdt);
            float moved = MoveCollisionSafeThroughEnemies(_castDir, step);
            _castMoveDistRemaining -= moved;
            if (moved < step * 0.25f)
            {
                _castMoveDistRemaining = 0f;
            }
        }

        private void TickLeapSlashUpdate(float dt)
        {
            _castElapsed += dt;
            float t = Mathf.Clamp01(_castElapsed / Mathf.Max(0.10f, _castDuration));

            // Clean parabolic visual hop while ground collider & contact shadow stay grounded!
            float arcHeight = Mathf.Sin(t * Mathf.PI) * 0.82f;
            float lean = Mathf.Lerp(-12f, 16f, t) * (_castDir.x < 0f ? -1f : 1f);
            _visuals?.SetSkillVisualOffset(arcHeight, lean);

            if (t >= 1f && !_leapLanded)
            {
                _leapLanded = true;
                ExecuteLeapLandingSlam();
                FinishActiveCast();
            }
        }

        private void ExecuteLeapLandingSlam()
        {
            Vector3 slamCenter = transform.position + (Vector3)(_castDir * 0.45f);
            GameAudioManager.Instance?.PlaySkillSfx(_castSpec.id, isSecondaryImpact: true);
            CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.15f, 0.14f);
            CombatFeelManager.Instance.SpawnDustBurst(slamCenter + new Vector3(0f, 0.06f, 0f), Vector2.up, count: 10, sizeMult: 0.95f);

            // 1. Heavy downward pixel slash arc above landing point (tier-aware: Emerald at +2!)
            int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite leapArcSp = _vfx != null
                ? CombatFeelManager.GetSwordTierSprite(_vfx.leapSlashArc, swordLvl, _vfx.leapSlashArcEmerald)
                : null;
            if (leapArcSp != null)
            {
                float slashAngle = Mathf.Atan2(_castDir.y, _castDir.x) * Mathf.Rad2Deg;
                SpawnAnimatedVfx(
                    "VFX_LeapSlashArc",
                    new[] { leapArcSp },
                    slamCenter + new Vector3(0f, 0.36f, 0f),
                    slashAngle,
                    sortingLayer: "Props_High",
                    sortingOrder: 3,
                    duration: 0.18f,
                    startScale: new Vector3(1.18f, 1.18f, 1f),
                    endScale: new Vector3(1.36f, 1.24f, 1f));
            }

            // 2. Ground cracked-earth shockwave ring strictly BELOW Aren (GroundDetail order 6)
            if (_vfx != null && _vfx.leapImpactFrames != null && _vfx.leapImpactFrames.Length > 0 && _vfx.leapImpactFrames[0] != null)
            {
                float ringScale = Mathf.Clamp(_castSpec.radius / 0.95f, 1.65f, 2.35f);
                SpawnAnimatedVfx(
                    "VFX_LeapImpactRing",
                    _vfx.leapImpactFrames,
                    slamCenter + new Vector3(0f, 0.04f, 0f),
                    angleDeg: 0f,
                    sortingLayer: "GroundDetail",
                    sortingOrder: 6,
                    duration: 0.36f,
                    startScale: new Vector3(ringScale * 0.85f, ringScale * 0.85f, 1f),
                    endScale: new Vector3(ringScale * 1.12f, ringScale * 1.12f, 1f));
            }

            // 3. Heavy AoE slam damage
            _castHitTargetIds.Clear();
            Collider2D[] hits = Physics2D.OverlapCircleAll(slamCenter, _castSpec.radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;
                Vector2 kbDir = ((Vector2)col.transform.position - (Vector2)slamCenter);
                kbDir = kbDir.sqrMagnitude > 0.001f ? kbDir.normalized : _castDir;
                TryDamageColliderOnce(col, _castHitTargetIds, _castSpec.damageMultiplier, kbDir, _castSpec.knockback, forceHeavyFeedback: true);
            }
        }

        #endregion

        #region Skill 4: Hộ Thể / Khiên Hộ Thuẫn (Multi-Layered Golden Aegis Barrier)

        private void ActivateGuard(SkillCatalog.ActiveSkillSpec spec)
        {
            _guardDuration = Mathf.Max(1.0f, spec.duration);
            _guardRemaining = _guardDuration;
            _guardDamageReduction = Mathf.Clamp(spec.damageReduction, 0f, 0.70f);
            _guardAnimTimer = 0f;
            _guardImpactFlashTimer = 0.20f;

            GameAudioManager.Instance?.PlaySkillSfx(spec.id, isSecondaryImpact: false);
            EnsureGuardAuraVisual();

            // Crisp golden sun-cross cast burst when raising the Aegis shield!
            if (_vfx != null && _vfx.guardAbsorb != null)
            {
                SpawnAnimatedVfx(
                    "VFX_GuardCastBurst",
                    new[] { _vfx.guardAbsorb },
                    transform.position + new Vector3(0f, 0.44f, 0f),
                    angleDeg: 0f,
                    sortingLayer: "Props_High",
                    sortingOrder: 5,
                    duration: 0.26f,
                    startScale: new Vector3(0.42f, 0.42f, 1f),
                    endScale: new Vector3(1.18f, 1.18f, 1f),
                    follow: transform,
                    followOffset: new Vector3(0f, 0.44f, 0f));
            }
        }

        public void OnGuardAbsorbedHit()
        {
            if (!IsGuardActive) return;
            EnsureVfxLoaded();
            _guardImpactFlashTimer = 0.24f;
            GameAudioManager.Instance?.PlaySkillSfx("skill_guard", isSecondaryImpact: true);

            if (_vfx != null && _vfx.guardAbsorb != null)
            {
                SpawnAnimatedVfx(
                    "VFX_GuardAbsorb",
                    new[] { _vfx.guardAbsorb },
                    transform.position + new Vector3(0f, 0.44f, 0f),
                    angleDeg: Random.Range(-18f, 18f),
                    sortingLayer: "Props_High",
                    sortingOrder: 6,
                    duration: 0.28f,
                    startScale: new Vector3(0.75f, 0.75f, 1f),
                    endScale: new Vector3(1.48f, 1.48f, 1f),
                    follow: transform,
                    followOffset: new Vector3(0f, 0.44f, 0f));
            }

            if (_guardEmbersPs != null)
            {
                _guardEmbersPs.Emit(14);
            }
        }

        private Material GetGuardAdditiveMaterial()
        {
            if (_guardAdditiveMat == null)
            {
                Shader sh = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle") ?? Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    _guardAdditiveMat = new Material(sh);
                    if (_guardAdditiveMat.HasProperty("_HdrGain")) _guardAdditiveMat.SetFloat("_HdrGain", 1.25f);
                }
            }
            return _guardAdditiveMat;
        }

        private void EnsureGuardAuraVisual()
        {
            EnsureVfxLoaded();
            Material addMat = GetGuardAdditiveMaterial();

            // Layer 1: Ornate Golden Runic Floor Seal (3/4 perspective beneath Aren's boots)
            if (_guardAuraGo == null)
            {
                _guardAuraGo = new GameObject("VFX_GuardAuraRing");
                _guardAuraGo.transform.SetParent(transform, false);
                _guardAuraGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                _guardAuraSr = _guardAuraGo.AddComponent<SpriteRenderer>();
                _guardAuraSr.sortingLayerName = "GroundDetail";
                _guardAuraSr.sortingOrder = 5;
                if (addMat != null) _guardAuraSr.sharedMaterial = addMat;
            }
            if (_vfx != null && _vfx.guardAuraFrames != null && _vfx.guardAuraFrames.Length > 0)
                _guardAuraSr.sprite = _vfx.guardAuraFrames[0];
            _guardAuraGo.transform.localScale = new Vector3(0.86f, 0.56f, 1f);
            _guardAuraSr.color = new Color(1f, 0.94f, 0.72f, 0.90f);
            _guardAuraGo.SetActive(true);

            // Layer 2: Translucent Crystalline Hex-Faceted Golden Aegis Barrier Dome wrapping Aren
            if (_guardDomeGo == null)
            {
                _guardDomeGo = new GameObject("VFX_GuardHexDome");
                _guardDomeGo.transform.SetParent(transform, false);
                _guardDomeGo.transform.localPosition = new Vector3(0f, 0.44f, 0f);
                _guardDomeSr = _guardDomeGo.AddComponent<SpriteRenderer>();
                _guardDomeSr.sortingLayerName = "Props_High";
                _guardDomeSr.sortingOrder = 3;
                if (addMat != null) _guardDomeSr.sharedMaterial = addMat;
            }
            if (_vfx != null && _vfx.guardDomeFrames != null && _vfx.guardDomeFrames.Length > 0)
                _guardDomeSr.sprite = _vfx.guardDomeFrames[0];
            _guardDomeGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            _guardDomeSr.color = new Color(1f, 0.92f, 0.68f, 0.78f);
            _guardDomeGo.SetActive(_guardDomeSr.sprite != null);

            // Layer 3: 3 Floating Mini Golden Heater-Shield Crests orbiting Aren in 3/4 elliptical parallax!
            Sprite orbSp = _vfx != null ? _vfx.guardCrestOrb : null;
            for (int i = 0; i < 3; i++)
            {
                if (_guardShieldOrbs[i] == null)
                {
                    GameObject orbGo = new GameObject($"VFX_GuardShieldCrest_{i}");
                    orbGo.transform.SetParent(transform, false);
                    SpriteRenderer osr = orbGo.AddComponent<SpriteRenderer>();
                    osr.sortingLayerName = "Props_High";
                    osr.sortingOrder = 4;
                    _guardShieldOrbs[i] = orbGo;
                    _guardShieldOrbSrs[i] = osr;
                }
                _guardShieldOrbSrs[i].sprite = orbSp;
                _guardShieldOrbs[i].SetActive(orbSp != null);
            }

            // Layer 4: Rising Golden Aegis Embers ParticleSystem (strictly TwoConstants on all 9 Unity-6 axes!)
            if (_guardEmbersPs == null)
            {
                GameObject psGo = new GameObject("PS_GuardAegisEmbers");
                psGo.transform.SetParent(transform, false);
                psGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                _guardEmbersPs = psGo.AddComponent<ParticleSystem>();
                ParticleSystemRenderer psr = psGo.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    if (addMat != null) psr.sharedMaterial = addMat;
                    psr.sortingLayerName = "Props_High";
                    psr.sortingOrder = 5;
                }
                _guardEmbersPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _guardEmbersPs.main;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 40;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.00f, 0.90f, 0.46f, 0.92f),
                    new Color(1.00f, 0.99f, 0.86f, 0.96f));
                var em = _guardEmbersPs.emission;
                em.enabled = true;
                em.rateOverTime = 16f;
                var sh = _guardEmbersPs.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.56f;
                var vel = _guardEmbersPs.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
                vel.y = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
                vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
            }
            if (!_guardEmbersPs.isPlaying) _guardEmbersPs.Play();
            _guardEmbersPs.Emit(10);
        }

        private void DestroyGuardAura()
        {
            if (_guardAuraGo != null) { Destroy(_guardAuraGo); _guardAuraGo = null; _guardAuraSr = null; }
            if (_guardDomeGo != null) { Destroy(_guardDomeGo); _guardDomeGo = null; _guardDomeSr = null; }
            for (int i = 0; i < 3; i++)
            {
                if (_guardShieldOrbs[i] != null) { Destroy(_guardShieldOrbs[i]); _guardShieldOrbs[i] = null; _guardShieldOrbSrs[i] = null; }
            }
            if (_guardEmbersPs != null) { Destroy(_guardEmbersPs.gameObject); _guardEmbersPs = null; }
        }

        private void TickGuardAura(float dt)
        {
            if (_guardRemaining <= 0f) return;
            _guardRemaining = Mathf.Max(0f, _guardRemaining - dt);
            _guardAnimTimer += dt;
            if (_guardImpactFlashTimer > 0f) _guardImpactFlashTimer = Mathf.Max(0f, _guardImpactFlashTimer - dt);

            if (_guardRemaining <= 0f)
            {
                _guardDamageReduction = 0f;
                DestroyGuardAura();
                return;
            }

            float fadeOut = _guardRemaining < 0.38f ? Mathf.Clamp01(_guardRemaining / 0.38f) : 1f;
            float castIn = Mathf.Clamp01(_guardAnimTimer / 0.18f);
            float castEase = 1f - (1f - castIn) * (1f - castIn);
            float flashBoost = Mathf.Clamp01(_guardImpactFlashTimer / 0.24f);

            // 1. Rotate & pulse ornate Golden Floor Seal
            if (_guardAuraGo != null && _guardAuraSr != null)
            {
                if (_vfx != null && _vfx.guardAuraFrames != null && _vfx.guardAuraFrames.Length > 0)
                {
                    int idx = Mathf.FloorToInt(_guardAnimTimer * 5.0f) % _vfx.guardAuraFrames.Length;
                    _guardAuraSr.sprite = _vfx.guardAuraFrames[idx];
                }
                _guardAuraGo.transform.Rotate(0f, 0f, -44f * dt);
                float fSc = Mathf.Lerp(0.45f, 0.88f, castEase) * (1f + 0.04f * Mathf.Sin(_guardAnimTimer * 5.2f) + 0.10f * flashBoost);
                _guardAuraGo.transform.localScale = new Vector3(fSc, fSc * 0.64f, 1f);
                float pulse = 0.82f + 0.12f * Mathf.Sin(_guardAnimTimer * 6.0f);
                _guardAuraSr.color = Color.Lerp(new Color(1f, 0.94f, 0.70f, pulse * fadeOut), new Color(1f, 1f, 0.92f, fadeOut), flashBoost);
            }

            // 2. Breathe translucent Crystalline Hex-Faceted Golden Aegis Barrier Dome
            if (_guardDomeGo != null && _guardDomeSr != null && _guardDomeGo.activeSelf)
            {
                if (_vfx != null && _vfx.guardDomeFrames != null && _vfx.guardDomeFrames.Length > 0)
                {
                    int dIdx = Mathf.FloorToInt(_guardAnimTimer * 3.8f) % _vfx.guardDomeFrames.Length;
                    _guardDomeSr.sprite = _vfx.guardDomeFrames[dIdx];
                }
                float breath = 1f + 0.032f * Mathf.Sin(_guardAnimTimer * 4.6f);
                float domeScale = Mathf.Lerp(0.32f, 0.68f, castEase) * breath * (1f + 0.12f * flashBoost);
                _guardDomeGo.transform.localScale = new Vector3(domeScale, domeScale * 1.04f, 1f);
                float baseA = Mathf.Lerp(0.66f, 0.96f, flashBoost) * (0.90f + 0.10f * Mathf.Sin(_guardAnimTimer * 7.2f));
                _guardDomeSr.color = Color.Lerp(
                    new Color(1.00f, 0.92f, 0.68f, baseA * fadeOut),
                    new Color(1.00f, 1.00f, 0.94f, Mathf.Min(1f, baseA + 0.25f) * fadeOut),
                    flashBoost);
            }

            // 3. Orbit 3 Floating Miniature Golden Knightly Heater-Shield Crests in 3/4 elliptical parallax!
            const float orbitSpeed = 2.45f;
            float rx = Mathf.Lerp(0.35f, 0.74f, castEase) * (1f + 0.12f * flashBoost);
            float ry = Mathf.Lerp(0.14f, 0.26f, castEase);
            for (int i = 0; i < 3; i++)
            {
                GameObject orb = _guardShieldOrbs[i];
                SpriteRenderer osr = _guardShieldOrbSrs[i];
                if (orb == null || osr == null || !orb.activeSelf) continue;

                float ang = _guardAnimTimer * orbitSpeed + i * (Mathf.PI * 2f / 3f);
                float ox = Mathf.Cos(ang) * rx;
                float oy = Mathf.Sin(ang) * ry;
                float hover = Mathf.Sin(_guardAnimTimer * 5.2f + i * 2.1f) * 0.045f;
                orb.transform.localPosition = new Vector3(ox, 0.48f + oy + hover, 0f);

                // Depth perspective: in front when oy <= 0 (bottom arc), behind Aren when oy > 0 (top arc)!
                bool inFront = oy <= 0.02f;
                osr.sortingLayerName = inFront ? "Props_High" : "GroundDetail";
                osr.sortingOrder = inFront ? 4 : 9;

                float depth01 = Mathf.InverseLerp(ry, -ry, oy); // 0 = far back, 1 = close front
                float oSc = Mathf.Lerp(0.34f, 0.46f, depth01) * (1f + 0.14f * flashBoost);
                orb.transform.localScale = new Vector3(oSc, oSc, 1f);
                float alpha = Mathf.Lerp(0.76f, 1.0f, depth01) * fadeOut;
                osr.color = Color.Lerp(new Color(1f, 0.96f, 0.84f, alpha), Color.white, flashBoost);
            }
        }

        #endregion

        #region Skill 5: Sóng Kiếm (Sword Wave Projectile)

        private void StartSwordWave(SkillCatalog.ActiveSkillSpec spec, Vector2 aimDir)
        {
            _player.CancelBasicAttackForSkill();
            _player.SetFacingFromDirection(aimDir);

            _castType = ActiveCastType.SwordWaveCast;
            _castSpec = spec;
            _castElapsed = 0f;
            _castDuration = 0.14f;
            _castDir = aimDir;
            _waveSpawned = false;

            _visuals?.TriggerAttackSwing(aimDir, comboStep: 0, isHeavy: true);
        }

        private void TickSwordWaveCastUpdate(float dt)
        {
            _castElapsed += dt;
            if (!_waveSpawned && _castElapsed >= 0.045f)
            {
                _waveSpawned = true;
                SpawnSwordWaveProjectile(_castSpec, _castDir);
            }

            if (_castElapsed >= _castDuration)
            {
                FinishActiveCast();
            }
        }

        private void SpawnSwordWaveProjectile(SkillCatalog.ActiveSkillSpec spec, Vector2 dir)
        {
            GameAudioManager.Instance?.PlaySkillSfx(spec.id);

            Vector3 spawnPos = transform.position + new Vector3(0f, 0.36f, 0f) + (Vector3)(dir * 0.55f);
            GameObject go = new GameObject("VFX_SwordWaveProjectile");
            go.transform.position = spawnPos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            float scale = 0.96f + Mathf.Clamp(spec.rank - 1, 0, 4) * 0.05f;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite[] frames = _vfx != null
                ? CombatFeelManager.GetSwordTierFrames(_vfx.swordWaveFrames, swordLvl, _vfx.swordWaveFramesEmerald)
                : null;
            if (frames != null && frames.Length > 0) sr.sprite = frames[0];
            sr.sortingLayerName = "Props_High";
            sr.sortingOrder = 2;
            sr.color = Color.white;

            _projectiles.Add(new SwordWaveProjectile
            {
                go = go,
                sr = sr,
                frames = frames,
                dir = dir,
                speed = 9.6f,
                traveled = 0f,
                maxRange = Mathf.Max(3.5f, spec.range),
                hitRadius = Mathf.Max(0.45f, spec.radius * 0.58f),
                age = 0f,
                maxLifetime = Mathf.Max(0.85f, spec.duration),
                damageMult = spec.damageMultiplier,
                knockback = spec.knockback,
                remainingPierces = Mathf.Max(1, spec.pierceCount),
                sparkTimer = 0f
            });
        }

        private void TickProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                SwordWaveProjectile p = _projectiles[i];
                if (p.go == null) { _projectiles.RemoveAt(i); continue; }

                p.age += dt;
                float step = p.speed * dt;
                Vector2 curPos = p.go.transform.position;

                // Stop cleanly on solid world walls / cliffs / water (ignores triggers & enemies)
                if (HitsSolidWorldWall(curPos, p.dir, step + 0.16f))
                {
                    SpawnSwordWaveImpact(p.go.transform.position);
                    Destroy(p.go);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                p.go.transform.position = curPos + p.dir * step;
                p.traveled += step;

                // Animate crescent wave flicker frames
                if (p.frames != null && p.frames.Length > 0)
                {
                    int idx = Mathf.FloorToInt(p.age * 14f) % p.frames.Length;
                    p.sr.sprite = p.frames[idx];
                }

                // Trailing tiny dust/spark wisps
                p.sparkTimer -= dt;
                if (p.sparkTimer <= 0f)
                {
                    p.sparkTimer = 0.055f;
                    CombatFeelManager.Instance.SpawnDustBurst(p.go.transform.position - (Vector3)(p.dir * 0.20f), -p.dir, count: 1, sizeMult: 0.42f);
                }

                // Check hits on enemies & training dummies (each target hit once, up to pierceCount)
                Collider2D[] hits = Physics2D.OverlapCircleAll(p.go.transform.position, p.hitRadius);
                bool exhausted = false;
                for (int h = 0; h < hits.Length; h++)
                {
                    if (TryDamageColliderOnce(hits[h], p.hitIds, p.damageMult, p.dir, p.knockback, forceHeavyFeedback: false, attackerPosOverride: p.go.transform.position))
                    {
                        p.remainingPierces--;
                        if (p.remainingPierces <= 0)
                        {
                            exhausted = true;
                            break;
                        }
                    }
                }

                // Gentle fade near end of max range
                float remainRatio = Mathf.Clamp01((p.maxRange - p.traveled) / 0.85f);
                p.sr.color = new Color(1f, 1f, 1f, remainRatio);

                if (exhausted || p.traveled >= p.maxRange || p.age >= p.maxLifetime)
                {
                    SpawnSwordWaveImpact(p.go.transform.position);
                    Destroy(p.go);
                    _projectiles.RemoveAt(i);
                }
            }
        }

        private void SpawnSwordWaveImpact(Vector3 worldPos)
        {
            int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite impactSp = _vfx != null
                ? CombatFeelManager.GetSwordTierSprite(_vfx.swordWaveImpact, swordLvl, _vfx.swordWaveImpactEmerald)
                : null;
            if (impactSp != null)
            {
                SpawnAnimatedVfx(
                    "VFX_SwordWaveImpact",
                    new[] { impactSp },
                    worldPos,
                    angleDeg: Random.Range(0f, 360f),
                    sortingLayer: "Props_High",
                    sortingOrder: 3,
                    duration: 0.18f,
                    startScale: new Vector3(0.85f, 0.85f, 1f),
                    endScale: new Vector3(1.25f, 1.25f, 1f));
            }
        }

        #endregion

        #region Shared Combat Hit Resolution (Basic Attacks + All 5 Active Skills)

        /// <summary>
        /// Unified combat damage pipeline used by both basic 3-hit attacks and all 5 Active Skills.
        /// Applies ATK, Sức Mạnh, Sắc Bén (Crit Chance + Crit DMG + golden crit spark), and
        /// Huyết Kiếm lifesteal (+ crimson spark, strictly on real enemies — never dummies!).
        /// </summary>
        public bool ApplyCombatHit(Collider2D col, float damageMultiplier, Vector2 hitDir, float knockback, bool forceHeavyFeedback, Vector3? attackerPosOverride = null)
        {
            if (col == null || col.gameObject == gameObject) return false;

            PlayerProgressState stats = PlayerProgressState.Instance;
            int baseAtk = _player != null ? _player.BaseAttackDamage : 15;
            Vector3 attackerPos = attackerPosOverride ?? transform.position;

            BossGuardianController boss = col.GetComponentInParent<BossGuardianController>();
            if (boss != null)
            {
                if (boss.IsDead || boss.IsInvulnerable) return false;
                Vector2 kbDir = ((Vector2)boss.transform.position - (Vector2)attackerPos);
                kbDir = kbDir.sqrMagnitude > 0.001f ? kbDir.normalized : (hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.down);

                int dmg = SkillCatalog.RollDamage(stats, baseAtk, damageMultiplier, out bool isCrit);
                bool heavyOrCrit = forceHeavyFeedback || isCrit;
                boss.TakeBossDamage(dmg, attackerPos, kbDir * knockback, heavyOrCrit);
                GameAudioManager.Instance?.PlayCombatHit(heavyOrCrit);

                if (isCrit)
                {
                    SpawnCritSparkVfx(boss.transform.position + new Vector3(0f, 1.15f, 0f));
                }

                if (stats != null)
                {
                    int healed = stats.ApplyBloodbladeLifesteal(dmg);
                    if (healed > 0)
                    {
                        SpawnLifestealSparkVfx(transform.position + new Vector3(Random.Range(-0.18f, 0.18f), 0.56f, 0f));
                    }
                }
                return true;
            }

            ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss treeBoss = col.GetComponentInParent<ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss>();
            if (treeBoss != null)
            {
                if (treeBoss.IsDead || treeBoss.IsInvulnerable) return false;
                Vector2 kbDir = ((Vector2)treeBoss.transform.position - (Vector2)attackerPos);
                kbDir = kbDir.sqrMagnitude > 0.001f ? kbDir.normalized : (hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.down);

                int dmg = SkillCatalog.RollDamage(stats, baseAtk, damageMultiplier, out bool isCrit);
                bool heavyOrCrit = forceHeavyFeedback || isCrit;
                treeBoss.TakeBossDamage(dmg, attackerPos, kbDir * knockback, heavyOrCrit);
                GameAudioManager.Instance?.PlayCombatHit(heavyOrCrit);

                if (isCrit)
                {
                    SpawnCritSparkVfx(treeBoss.transform.position + new Vector3(0f, 1.25f, 0f));
                }

                if (stats != null)
                {
                    int healed = stats.ApplyBloodbladeLifesteal(dmg);
                    if (healed > 0)
                    {
                        SpawnLifestealSparkVfx(transform.position + new Vector3(Random.Range(-0.18f, 0.18f), 0.56f, 0f));
                    }
                }
                return true;
            }

            RpgEnemyController enemy = col.GetComponentInParent<RpgEnemyController>();
            if (enemy != null)
            {
                if (enemy.IsDead) return false;
                Vector2 kbDir = ((Vector2)enemy.transform.position - (Vector2)attackerPos);
                kbDir = kbDir.sqrMagnitude > 0.001f ? kbDir.normalized : (hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.down);

                int dmg = SkillCatalog.RollDamage(stats, baseAtk, damageMultiplier, out bool isCrit);
                bool heavyOrCrit = forceHeavyFeedback || isCrit;
                enemy.TakeDamage(dmg, kbDir * knockback, heavyOrCrit);
                GameAudioManager.Instance?.PlayCombatHit(heavyOrCrit);

                if (isCrit)
                {
                    SpawnCritSparkVfx(enemy.transform.position + new Vector3(0f, enemy.IsBoss ? 0.65f : 0.40f, 0f));
                }

                // Huyết Kiếm lifesteal strictly on real enemy damage (skipped when dead or at full HP)
                if (stats != null)
                {
                    int healed = stats.ApplyBloodbladeLifesteal(dmg);
                    if (healed > 0)
                    {
                        SpawnLifestealSparkVfx(transform.position + new Vector3(Random.Range(-0.18f, 0.18f), 0.56f, 0f));
                    }
                }
                return true;
            }

            TrainingDummyTarget dummy = col.GetComponentInParent<TrainingDummyTarget>();
            if (dummy != null)
            {
                int dmg = SkillCatalog.RollDamage(stats, baseAtk, damageMultiplier, out bool isCrit);
                bool heavyOrCrit = forceHeavyFeedback || isCrit;
                dummy.TakeDummyDamage(dmg, hitDir, heavyOrCrit);
                if (isCrit)
                {
                    SpawnCritSparkVfx(dummy.transform.position + new Vector3(0f, 0.55f, 0f));
                }
                return true;
            }

            Map1CSealCluster seal = col.GetComponentInParent<Map1CSealCluster>();
            if (seal != null && !seal.IsBroken)
            {
                int dmg = SkillCatalog.RollDamage(stats, baseAtk, damageMultiplier, out bool isCrit);
                seal.TakeHit(dmg, forceHeavyFeedback || isCrit);
                return true;
            }

            ShadowFangMiniBossController miniBoss = col.GetComponentInParent<ShadowFangMiniBossController>();
            if (miniBoss != null && !miniBoss.IsDead)
            {
                Vector2 kbDir = ((Vector2)miniBoss.transform.position - (Vector2)attackerPos);
                kbDir = kbDir.sqrMagnitude > 0.001f ? kbDir.normalized : (hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.down);
                int dmg = SkillCatalog.RollDamage(stats, baseAtk, damageMultiplier, out bool isCrit);
                bool heavyOrCrit = forceHeavyFeedback || isCrit;
                miniBoss.TakeMiniBossDamage(dmg, attackerPos, kbDir * knockback, heavyOrCrit);
                GameAudioManager.Instance?.PlayCombatHit(heavyOrCrit);
                if (isCrit) SpawnCritSparkVfx(miniBoss.transform.position + new Vector3(0f, 0.85f, 0f));
                if (stats != null)
                {
                    int healed = stats.ApplyBloodbladeLifesteal(dmg);
                    if (healed > 0) SpawnLifestealSparkVfx(transform.position + new Vector3(Random.Range(-0.18f, 0.18f), 0.56f, 0f));
                }
                return true;
            }

            // Destructible props: NO lifesteal, NO hitstop inflation!
            BreakableProp breakable = col.GetComponentInParent<BreakableProp>();
            if (breakable != null && !breakable.IsBroken)
            {
                breakable.TakePropHit(hitDir);
                return true;
            }

            return false;
        }

        public bool TryDamageColliderOnce(Collider2D col, HashSet<int> hitIds, float damageMult, Vector2 hitDir, float knockback, bool forceHeavyFeedback, Vector3? attackerPosOverride = null)
        {
            if (col == null || col.gameObject == gameObject) return false;

            BossGuardianController boss = col.GetComponentInParent<BossGuardianController>();
            if (boss != null)
            {
                int id = boss.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                return ApplyCombatHit(col, damageMult, hitDir, knockback, forceHeavyFeedback, attackerPosOverride);
            }

            ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss treeBoss = col.GetComponentInParent<ThungLungVanMoc.Chapter2.AncientTreeGuardianBoss>();
            if (treeBoss != null)
            {
                int id = treeBoss.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                return ApplyCombatHit(col, damageMult, hitDir, knockback, forceHeavyFeedback, attackerPosOverride);
            }

            RpgEnemyController enemy = col.GetComponentInParent<RpgEnemyController>();
            if (enemy != null)
            {
                int id = enemy.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                return ApplyCombatHit(col, damageMult, hitDir, knockback, forceHeavyFeedback, attackerPosOverride);
            }

            TrainingDummyTarget dummy = col.GetComponentInParent<TrainingDummyTarget>();
            if (dummy != null)
            {
                int id = dummy.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                return ApplyCombatHit(col, damageMult, hitDir, knockback, forceHeavyFeedback, attackerPosOverride);
            }

            Map1CSealCluster seal = col.GetComponentInParent<Map1CSealCluster>();
            if (seal != null && !seal.IsBroken)
            {
                int id = seal.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                return ApplyCombatHit(col, damageMult, hitDir, knockback, forceHeavyFeedback, attackerPosOverride);
            }

            ShadowFangMiniBossController miniBoss = col.GetComponentInParent<ShadowFangMiniBossController>();
            if (miniBoss != null && !miniBoss.IsDead)
            {
                int id = miniBoss.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                return ApplyCombatHit(col, damageMult, hitDir, knockback, forceHeavyFeedback, attackerPosOverride);
            }

            BreakableProp breakable = col.GetComponentInParent<BreakableProp>();
            if (breakable != null && !breakable.IsBroken)
            {
                int id = breakable.GetInstanceID();
                if (!hitIds.Add(id)) return false;
                breakable.TakePropHit(hitDir);
                return true;
            }

            return false;
        }

        public void SpawnCritSparkVfx(Vector3 worldPos)
        {
            EnsureVfxLoaded();
            int swordLvl = PlayerProgressState.HasInstance ? PlayerProgressState.Instance.AncientSwordLevel : 0;
            Sprite sparkSp = _vfx != null
                ? CombatFeelManager.GetSwordTierSprite(_vfx.critSpark, swordLvl, _vfx.critSparkEmerald)
                : null;
            if (sparkSp == null) return;
            SpawnAnimatedVfx(
                "VFX_CritSpark",
                new[] { sparkSp },
                worldPos,
                angleDeg: Random.Range(-22f, 22f),
                sortingLayer: "Props_High",
                sortingOrder: 5,
                duration: 0.24f,
                startScale: new Vector3(0.75f, 0.75f, 1f),
                endScale: new Vector3(1.22f, 1.22f, 1f),
                driftVelocity: new Vector3(0f, 0.35f, 0f));
        }

        public void SpawnLifestealSparkVfx(Vector3 worldPos)
        {
            EnsureVfxLoaded();
            if (_vfx == null || _vfx.lifestealSpark == null) return;
            SpawnAnimatedVfx(
                "VFX_LifestealSpark",
                new[] { _vfx.lifestealSpark },
                worldPos,
                angleDeg: 0f,
                sortingLayer: "Props_High",
                sortingOrder: 5,
                duration: 0.34f,
                startScale: new Vector3(0.68f, 0.68f, 1f),
                endScale: new Vector3(0.95f, 0.95f, 1f),
                follow: transform,
                followOffset: new Vector3(Random.Range(-0.18f, 0.18f), 0.62f, 0f),
                driftVelocity: new Vector3(0f, 0.52f, 0f));
        }

        #endregion

        #region Update, FixedUpdate & Collision Helpers

        private void Update()
        {
            if (EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;

            TickCooldowns(dt);
            TickGuardAura(dt);
            TickProjectiles(dt);
            TickActiveVfx(dt);

            if (_player == null || _player.IsDead)
            {
                if (_castType != ActiveCastType.None) FinishActiveCast();
                return;
            }

            switch (_castType)
            {
                case ActiveCastType.PiercingDash:
                    TickPiercingDashUpdate(dt);
                    break;
                case ActiveCastType.Whirlwind:
                    TickWhirlwindUpdate(dt);
                    break;
                case ActiveCastType.LeapSlash:
                    TickLeapSlashUpdate(dt);
                    break;
                case ActiveCastType.SwordWaveCast:
                    TickSwordWaveCastUpdate(dt);
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (EscMenuHud.IsMenuOpen || _player == null || _player.IsDead) return;
            float fdt = Time.fixedDeltaTime;

            if (_castType == ActiveCastType.PiercingDash)
            {
                TickPiercingDashFixed(fdt);
            }
            else if (_castType == ActiveCastType.LeapSlash)
            {
                TickLeapSlashFixed(fdt);
            }
        }

        private void TickCooldowns(float dt)
        {
            if (_cooldownRem.Count == 0) return;

            // Tick all active per-skill cooldowns independently
            for (int i = 0; i < PlayerProgressState.ActiveSkillIds.Length; i++)
            {
                string id = PlayerProgressState.ActiveSkillIds[i];
                if (!_cooldownRem.TryGetValue(id, out float rem) || rem <= 0f) continue;
                rem = Mathf.Max(0f, rem - dt);
                _cooldownRem[id] = rem;
            }
            PushCooldownsToHud();
        }

        private void PushCooldownsToHud()
        {
            if (PlayerStatusHud.Instance == null || !PlayerProgressState.HasInstance) return;
            string[] eq = PlayerProgressState.Instance.EquippedActiveSkillIds;
            for (int i = 0; i < 3; i++)
            {
                string id = (eq != null && i < eq.Length) ? eq[i] : string.Empty;
                float rem = GetRemainingCooldown(id);
                float dur = (!string.IsNullOrEmpty(id) && _cooldownDur.TryGetValue(id, out float d)) ? Mathf.Max(0.1f, d) : 1f;
                PlayerStatusHud.Instance.SetSkillCooldown(i, rem, dur);
            }
        }

        private void FinishActiveCast()
        {
            EndActiveCastVisuals();
            _castType = ActiveCastType.None;
            _castHitTargetIds.Clear();
        }

        private void EndActiveCastVisuals()
        {
            _visuals?.SetSkillVisualOffset(0f, 0f);
        }

        private float MoveCollisionSafeThroughEnemies(Vector2 dir, float step)
        {
            if (_rb == null || step <= 0.0005f) return 0f;
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int count = _rb.Cast(dir, filter, _wallCastHits, step + 0.05f);
            float allowed = step;
            for (int i = 0; i < count; i++)
            {
                Collider2D c = _wallCastHits[i].collider;
                if (c == null || c.gameObject == gameObject) continue;
                if (c.GetComponentInParent<RpgEnemyController>() != null) continue;
                if (c.GetComponentInParent<TrainingDummyTarget>() != null) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, _wallCastHits[i].distance - 0.04f));
            }
            if (allowed > 0.0005f)
            {
                _rb.MovePosition(_rb.position + dir * allowed);
            }
            return allowed;
        }

        private bool HitsSolidWorldWall(Vector2 origin, Vector2 dir, float dist)
        {
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int count = Physics2D.Raycast(origin, dir, filter, _wallCastHits, dist);
            for (int i = 0; i < count; i++)
            {
                Collider2D c = _wallCastHits[i].collider;
                if (c == null || c.gameObject == gameObject) continue;
                if (c.GetComponentInParent<RpgEnemyController>() != null) continue;
                if (c.GetComponentInParent<TrainingDummyTarget>() != null) continue;
                return true;
            }
            return false;
        }

        private void EnsureVfxLoaded()
        {
            if (_vfx == null) _vfx = SkillVfxLibrary.LoadOptional();
        }

        private void SpawnAnimatedVfx(
            string goName,
            Sprite[] frames,
            Vector3 worldPos,
            float angleDeg,
            string sortingLayer,
            int sortingOrder,
            float duration,
            Vector3 startScale,
            Vector3 endScale,
            Transform follow = null,
            Vector3 followOffset = default,
            float rotateDegPerSec = 0f,
            Vector3 driftVelocity = default)
        {
            if (frames == null || frames.Length == 0 || frames[0] == null) return;
            GameObject go = new GameObject(goName);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            go.transform.localScale = startScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;

            _activeVfx.Add(new AnimatedVfxInstance
            {
                go = go,
                sr = sr,
                frames = frames,
                followTarget = follow,
                followOffset = followOffset,
                age = 0f,
                duration = Mathf.Max(0.05f, duration),
                rotateDegPerSec = rotateDegPerSec,
                startScale = startScale,
                endScale = endScale,
                driftVelocity = driftVelocity,
                baseColor = Color.white,
                fadeLastHalf = true
            });
        }

        private void TickActiveVfx(float dt)
        {
            for (int i = _activeVfx.Count - 1; i >= 0; i--)
            {
                AnimatedVfxInstance v = _activeVfx[i];
                if (v.go == null) { _activeVfx.RemoveAt(i); continue; }

                v.age += dt;
                float t = Mathf.Clamp01(v.age / v.duration);

                if (v.followTarget != null)
                {
                    v.followOffset += v.driftVelocity * dt;
                    v.go.transform.position = v.followTarget.position + v.followOffset;
                }
                else if (v.driftVelocity.sqrMagnitude > 0.0001f)
                {
                    v.go.transform.position += v.driftVelocity * dt;
                }

                if (Mathf.Abs(v.rotateDegPerSec) > 0.01f)
                {
                    v.go.transform.Rotate(0f, 0f, v.rotateDegPerSec * dt);
                }

                v.go.transform.localScale = Vector3.Lerp(v.startScale, v.endScale, t);

                if (v.frames != null && v.frames.Length > 1)
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt(t * v.frames.Length), 0, v.frames.Length - 1);
                    if (v.frames[idx] != null) v.sr.sprite = v.frames[idx];
                }

                if (v.fadeLastHalf)
                {
                    float alpha = t < 0.45f ? 1f : Mathf.Clamp01(1f - (t - 0.45f) / 0.55f);
                    Color c = v.baseColor;
                    c.a = alpha;
                    v.sr.color = c;
                }

                if (t >= 1f)
                {
                    Destroy(v.go);
                    _activeVfx.RemoveAt(i);
                }
            }
        }

        private void DestroyAllProjectilesAndVfx()
        {
            for (int i = 0; i < _projectiles.Count; i++)
                if (_projectiles[i].go != null) Destroy(_projectiles[i].go);
            _projectiles.Clear();

            for (int i = 0; i < _activeVfx.Count; i++)
                if (_activeVfx[i].go != null) Destroy(_activeVfx[i].go);
            _activeVfx.Clear();
        }

        #endregion
    }
}
