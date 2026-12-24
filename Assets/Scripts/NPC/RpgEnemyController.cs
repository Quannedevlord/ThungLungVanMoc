using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// AI & mau co ban cho quai vat RPG (Forest Slime, Corrupted Wolf, Boss Guardian).
    /// Ho tro truy duoi nguoi choi, tan cong, nhan sat thuong tu kiem va knockback muot.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RpgEnemyController : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] private int maxHp = 60;
        [SerializeField] private float moveSpeed = 1.9f;
        [SerializeField] private float aggroRange = 5.5f;
        [SerializeField] private float attackRange = 0.95f;
        [SerializeField] private float attackCooldown = 1.15f;
        [SerializeField] private int attackDamage = 12;
        [SerializeField] private bool isBoss;

        private SpriteRenderer _sr;
        private Animator _anim;
        private Rigidbody2D _rb;
        private ProjectedSpriteShadow _shadow;
        private Collider2D[] _colliders;

        private int _hp;
        private Vector3 _spawnPos;
        private Vector2 _knockbackVel;
        private float _attackTimer;
        private float _hitStunTimer;
        private string _currentAnim;
        private bool _dead;

        private readonly Dictionary<string, bool> _animStateCache = new Dictionary<string, bool>();

        public void ConfigurePreset(int hp, float speed, float aggro, float range, int damage, bool boss)
        {
            maxHp = hp;
            moveSpeed = speed;
            aggroRange = aggro;
            attackRange = range;
            attackDamage = damage;
            isBoss = boss;
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            _shadow = GetComponent<ProjectedSpriteShadow>();
            _colliders = GetComponentsInChildren<Collider2D>(true);
            if (!TryGetComponent(out _rb))
            {
                _rb = gameObject.AddComponent<Rigidbody2D>();
            }
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.mass = isBoss ? 50f : 10f;
            _rb.linearDamping = 6f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            _hp = maxHp;
            _spawnPos = transform.position;
        }

        private Vector2 _desiredVelocity;

        private void Update()
        {
            if (_dead)
            {
                _desiredVelocity = Vector2.zero;
                return;
            }

            if (_attackTimer > 0f) _attackTimer -= Time.deltaTime;
            if (_hitStunTimer > 0f)
            {
                _hitStunTimer -= Time.deltaTime;
                _sr.color = _hitStunTimer > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;
            }

            if (_knockbackVel.sqrMagnitude > 0.01f)
            {
                _desiredVelocity = Vector2.zero;
                _knockbackVel = Vector2.MoveTowards(_knockbackVel, Vector2.zero, 20f * Time.deltaTime);
                return;
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null)
            {
                _desiredVelocity = Vector2.zero;
                PlayFirstValidAnim("idle");
                return;
            }

            Vector2 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;

            if (dist <= aggroRange)
            {
                if (!isBoss && Mathf.Abs(toPlayer.x) > 0.08f)
                {
                    _sr.flipX = toPlayer.x < 0f;
                }

                if (dist <= attackRange)
                {
                    _desiredVelocity = Vector2.zero;
                    if (_attackTimer <= 0f)
                    {
                        _attackTimer = attackCooldown;
                        PlayFirstValidAnim(isBoss ? "slam_attack" : "attack", "attack");
                        player.TakeDamage(attackDamage, toPlayer.normalized * 5.0f);
                    }
                    else
                    {
                        PlayFirstValidAnim("idle");
                    }
                }
                else
                {
                    _desiredVelocity = toPlayer.normalized * moveSpeed;
                    PlayFirstValidAnim("move", "run", "idle");
                }
            }
            else
            {
                Vector2 toHome = _spawnPos - transform.position;
                if (toHome.magnitude > 0.25f)
                {
                    if (!isBoss && Mathf.Abs(toHome.x) > 0.05f) _sr.flipX = toHome.x < 0f;
                    _desiredVelocity = toHome.normalized * (moveSpeed * 0.7f);
                    PlayFirstValidAnim("move", "run", "idle");
                }
                else
                {
                    _desiredVelocity = Vector2.zero;
                    PlayFirstValidAnim("idle");
                }
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;
            _rb.linearVelocity = _dead ? Vector2.zero : (_desiredVelocity + _knockbackVel);
        }

        public void TakeDamage(int amount, Vector2 knockbackImpulse, bool isHeavyOrCrit = false)
        {
            if (_dead) return;

            int appliedDamage = Mathf.Max(1, amount);
            _hp -= appliedDamage;
            _hitStunTimer = 0.16f;
            _sr.color = new Color(1f, 0.4f, 0.4f, 1f);
            _knockbackVel = isBoss ? knockbackImpulse * 0.3f : knockbackImpulse;
            EnemyCombatJuice.TriggerHit(this, _sr, appliedDamage, knockbackImpulse, isBoss, isHeavyOrCrit);
            PlayFirstValidAnim("hit", "idle");

            if (_hp <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            _dead = true;
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.RegisterMonsterDefeated();
            }

            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliders[i].enabled = false;
            }
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.simulated = false;
            }
            if (_anim != null) _anim.enabled = false;
            if (_shadow != null)
            {
                _shadow.enabled = false;
                _shadow.RefreshProperties(false);
            }
            // Crisp 0.30s death beat (white flash -> dust burst -> shrink & fade -> Destroy) instead of 1-frame vanish!
            GameAudioManager.Instance?.PlayEnemyDeath(gameObject.name, isBoss);
            EnemyCombatJuice.TriggerDeathBeat(this, _sr, isBoss, 0.30f);
            enabled = false;
        }

        private void PlayFirstValidAnim(params string[] candidateNames)
        {
            if (_anim == null || !_anim.isActiveAndEnabled) return;

            for (int i = 0; i < candidateNames.Length; i++)
            {
                string stateName = candidateNames[i];
                if (!HasAnimState(stateName)) continue;

                if (_currentAnim != stateName || stateName == "hit" || stateName == "attack" || stateName == "slam_attack")
                {
                    _currentAnim = stateName;
                    _anim.Play(stateName, 0, 0f);
                }
                return;
            }
        }

        private bool HasAnimState(string stateName)
        {
            if (_animStateCache.TryGetValue(stateName, out bool exists)) return exists;
            exists = _anim.HasState(0, Animator.StringToHash(stateName));
            _animStateCache[stateName] = exists;
            return exists;
        }
    }
}
