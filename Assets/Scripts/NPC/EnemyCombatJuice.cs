using UnityEngine;

namespace ThungLungVanMoc.CombatFeel
{
    /// <summary>
    /// Lightweight enemy impact-juice helper attached dynamically on hit:
    /// - Crisp high-contrast white-then-solid-red hit flash (0.10s-0.115s, safely restoring original material on end/disable/destroy)
    /// - Subtle crisp pixel impact recoil preserving original enemy scale (e.g. Boss_Guardian 1.5x)
    /// - Triggers CombatFeelManager micro hitstop (0.032s-0.040s), gentle directional camera shake,
    ///   hit sparks + knockback foot-dust puff, cumulative combo damage total, and combat-area "N HITS!" popup
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyCombatJuice : MonoBehaviour
    {
        private const float WhiteImpactPhaseDuration = 0.025f;
        private static readonly Color SolidRedFlashColor = new Color(0.98f, 0.14f, 0.14f, 1f);

        private SpriteRenderer _sr;
        private Material _originalMaterial;
        private Vector3 _baseScale;
        private bool _initialized;
        private bool _isFlashing;
        private bool _isDying;
        private bool _destroyOnDeathComplete = true;
        private float _deathElapsed;
        private float _deathDuration;
        private bool _deathIsBoss;
        private float _flashElapsed;
        private float _flashTotalDuration;
        private Vector2 _scaleSpring = Vector2.one;
        private MaterialPropertyBlock _mpb;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId  = Shader.PropertyToID("_FlashColor");

        public static void TriggerHit(MonoBehaviour owner, SpriteRenderer sr, int damage, Vector2 knockbackImpulse, bool isBoss, bool isHeavyOrCrit)
        {
            if (owner == null || sr == null) return;

            EnemyCombatJuice juice = owner.GetComponent<EnemyCombatJuice>();
            if (juice == null) juice = owner.gameObject.AddComponent<EnemyCombatJuice>();
            juice.ApplyHit(sr, damage, knockbackImpulse, isBoss, isHeavyOrCrit);
        }

        public static void TriggerDeathBeat(MonoBehaviour owner, SpriteRenderer sr, bool isBoss, float duration = 0.30f, bool destroyOnComplete = true)
        {
            if (owner == null || sr == null) return;
            EnemyCombatJuice juice = owner.GetComponent<EnemyCombatJuice>();
            if (juice == null) juice = owner.gameObject.AddComponent<EnemyCombatJuice>();
            juice.StartDeathBeat(sr, isBoss, Mathf.Clamp(duration, 0.20f, 0.45f), destroyOnComplete);
        }

        private void StartDeathBeat(SpriteRenderer sr, bool isBoss, float duration, bool destroyOnComplete)
        {
            InitIfNeeded(sr);
            _isDying = true;
            _destroyOnDeathComplete = destroyOnComplete;
            _deathElapsed = 0f;
            _deathDuration = duration;
            _deathIsBoss = isBoss;

            // Brief crisp white flash beat on death + warm burst dust
            Material flashMat = CombatFeelManager.Instance.WhiteFlashMaterial;
            if (_sr != null && flashMat != null)
            {
                if (!_isFlashing) _originalMaterial = _sr.sharedMaterial;
                _sr.sharedMaterial = flashMat;
                ApplyFlashProperty(1f, Color.white);
                _isFlashing = true;
            }
            CombatFeelManager.Instance.TriggerHitstop(isHeavy: true, customDuration: 0.044f);
            CombatFeelManager.Instance.SpawnDustBurst(transform.position + new Vector3(0f, 0.22f, 0f), Vector2.up, count: isBoss ? 10 : 6, sizeMult: isBoss ? 1.15f : 0.85f);
            CombatFeelManager.Instance.SpawnHitSparks(transform.position + new Vector3(0f, isBoss ? 0.45f : 0.26f, 0f), Vector2.up, isCrit: true);
        }

        private void InitIfNeeded(SpriteRenderer sr)
        {
            if (_initialized) return;
            _sr = sr;
            _originalMaterial = sr.sharedMaterial;
            _baseScale = transform.localScale;
            _initialized = true;
        }

        private void ApplyHit(SpriteRenderer sr, int damage, Vector2 knockbackImpulse, bool isBoss, bool isHeavyOrCrit)
        {
            InitIfNeeded(sr);

            // 1. Crisp white-then-solid-red hit flash (0.025s white impact pop -> 0.075s-0.090s high-contrast solid red!)
            _flashElapsed = 0f;
            _flashTotalDuration = isHeavyOrCrit ? 0.115f : 0.100f;
            Material flashMat = CombatFeelManager.Instance.WhiteFlashMaterial;
            if (_sr != null && flashMat != null)
            {
                if (!_isFlashing) _originalMaterial = _sr.sharedMaterial;
                _sr.sharedMaterial = flashMat;
                ApplyFlashProperty(1f, Color.white);
                _isFlashing = true;
            }

            // 2. Crisp tight impact recoil (no jelly overshoot; preserves Boss 1.5x scale!)
            _scaleSpring = isHeavyOrCrit ? new Vector2(1.12f, 0.90f) : new Vector2(1.08f, 0.94f);
            transform.localScale = new Vector3(_baseScale.x * _scaleSpring.x, _baseScale.y * _scaleSpring.y, _baseScale.z);

            // 3. Micro hitstop (0.032s-0.040s), gentle directional camera shake, sparks, small dust puff, cumulative combo
            Vector2 dir = knockbackImpulse.sqrMagnitude > 0.01f ? knockbackImpulse.normalized : Vector2.right;
            CombatFeelManager cfm = CombatFeelManager.Instance;
            cfm.TriggerHitstop(isHeavy: isHeavyOrCrit || isBoss);
            cfm.TriggerCameraShake(dir, isHeavyOrCrit ? 0.13f : (isBoss ? 0.11f : 0.085f), isHeavyOrCrit ? 0.13f : 0.10f);
            cfm.SpawnHitSparks(transform.position + new Vector3(0f, isBoss ? 0.55f : 0.32f, 0f), dir, isCrit: isHeavyOrCrit);
            cfm.SpawnDustBurst(transform.position + new Vector3(0f, 0.05f, 0f), -dir, count: isHeavyOrCrit ? 4 : 2, sizeMult: 0.72f);
            cfm.RegisterCombatHit(transform, transform.position + new Vector3(0f, isBoss ? 0.95f : 0.45f, 0f), damage, isBoss, isHeavyOrCrit);
        }

        private void Update()
        {
            if (!_initialized) return;

            float dt = Time.unscaledDeltaTime;

            if (_isDying)
            {
                _deathElapsed += dt;
                float t = Mathf.Clamp01(_deathElapsed / Mathf.Max(0.05f, _deathDuration));
                if (_deathElapsed >= 0.08f && _isFlashing)
                {
                    RestoreMaterialSafely();
                }
                float shrink = Mathf.Lerp(1.0f, _deathIsBoss ? 0.72f : 0.50f, t);
                transform.localScale = _baseScale * shrink;
                if (_sr != null)
                {
                    Color c = _sr.color;
                    c.a = Mathf.Clamp01(1f - Mathf.Max(0f, (t - 0.18f) / 0.82f));
                    _sr.color = c;
                }
                if (t >= 1f)
                {
                    RestoreMaterialSafely();
                    _isDying = false;
                    if (_destroyOnDeathComplete)
                    {
                        Destroy(gameObject);
                    }
                    else
                    {
                        transform.localScale = _baseScale;
                        if (_sr != null)
                        {
                            Color resetCol = _sr.color;
                            resetCol.a = 1f;
                            _sr.color = resetCol;
                        }
                        gameObject.SetActive(false);
                    }
                }
                return;
            }

            if (_isFlashing)
            {
                _flashElapsed += dt;
                if (_flashElapsed >= _flashTotalDuration)
                {
                    RestoreMaterialSafely();
                }
                else if (_flashElapsed >= WhiteImpactPhaseDuration)
                {
                    ApplyFlashProperty(1f, SolidRedFlashColor);
                }
            }

            if ((_scaleSpring - Vector2.one).sqrMagnitude > 0.0001f)
            {
                float k = 1f - Mathf.Exp(-24f * dt);
                _scaleSpring = Vector2.Lerp(_scaleSpring, Vector2.one, k);
                if ((_scaleSpring - Vector2.one).sqrMagnitude <= 0.0002f) _scaleSpring = Vector2.one;
                transform.localScale = new Vector3(_baseScale.x * _scaleSpring.x, _baseScale.y * _scaleSpring.y, _baseScale.z);
            }
        }

        private void OnDisable()
        {
            RestoreMaterialSafely();
            if (_initialized) transform.localScale = _baseScale;
        }

        private void OnDestroy()
        {
            RestoreMaterialSafely();
        }

        private void ApplyFlashProperty(float amount, Color color)
        {
            if (_sr == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _sr.GetPropertyBlock(_mpb);
            _mpb.SetFloat(FlashAmountId, amount);
            _mpb.SetColor(FlashColorId, color);
            _sr.SetPropertyBlock(_mpb);
        }

        private void RestoreMaterialSafely()
        {
            if (!_isFlashing) return;
            _isFlashing = false;
            if (_sr != null)
            {
                ApplyFlashProperty(0f, Color.white);
                if (_originalMaterial != null) _sr.sharedMaterial = _originalMaterial;
            }
        }
    }
}
