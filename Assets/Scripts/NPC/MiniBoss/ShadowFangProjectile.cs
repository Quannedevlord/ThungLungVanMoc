using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems.MiniBoss
{
    /// <summary>
    /// Crescent void fang wave projectile launched by Chiến Lang Hắc Sương (shadow_fang_vfx_sheet Cell 1).
    /// Hits Aren with i-frame protection and cleans up cleanly on wall hit or timeout.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowFangProjectile : MonoBehaviour
    {
        private Vector2 _dir;
        private float _speed;
        private int _damage;
        private float _life;
        private float _hitRadius;
        private bool _hitDone;
        private SpriteRenderer _sr;
        private Rect _arenaClamp;

        public void Initialize(Sprite sprite, Vector2 dir, float speed, int damage, float lifetime, float hitRadius, Rect arenaBounds)
        {
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.left;
            _speed = speed;
            _damage = Mathf.Max(1, damage);
            _life = lifetime;
            _hitRadius = hitRadius;
            _arenaClamp = arenaBounds;

            if (!TryGetComponent<SpriteRenderer>(out _sr))
                _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 4;

            float angleDeg = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            transform.localScale = new Vector3(0.72f, 0.72f, 1f);
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            transform.position += (Vector3)(_dir * (_speed * Time.deltaTime));

            if (!_hitDone)
            {
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null && !p.IsDead)
                {
                    Vector2 pCenter = (Vector2)p.transform.position + new Vector2(0f, 0.35f);
                    if (Vector2.Distance(transform.position, pCenter) <= _hitRadius)
                    {
                        _hitDone = true;
                        p.TakeDamageWithIFrames(_damage, _dir * 2.8f, 0.60f);
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            if (_life <= 0f || !_arenaClamp.Contains(transform.position))
            {
                Destroy(gameObject);
            }
        }
    }
}
