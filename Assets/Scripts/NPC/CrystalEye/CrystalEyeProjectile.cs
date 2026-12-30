using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Flying crystal shard bolt fired by Mắt Tinh Thể (Enemy_CrystalEye).
    /// - Straight aimed projectile with subtle soft-violet trail particles (NO harsh laser beam, NO #FF00FF).
    /// - Respects Aren dodge-roll i-frames cleanly via ArenPlayerController.TakeDamage.
    /// - Plays FX #3 impact star burst + crisp chime on contact with player or solid walls.
    /// ZERO ??/??= on UnityEngine.Object; ALL 9 ParticleSystem velocity axes on TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrystalEyeProjectile : MonoBehaviour
    {
        private Vector2 _dir = Vector2.right;
        private float _speed = 7.2f;
        private int _damage = 14;
        private float _maxDistance = 9.5f;
        private float _travelled;
        private Sprite _impactSprite;
        private AudioClip _impactClip;
        private bool _detonated;
        private float _lifeTimer;

        public void Launch(Vector2 direction, float speed, int damage, float maxRange, Sprite boltSprite, Sprite impactSprite, AudioClip impactClip)
        {
            _dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _speed = Mathf.Max(2.5f, speed);
            _damage = Mathf.Max(1, damage);
            _maxDistance = Mathf.Max(2.0f, maxRange);
            _impactSprite = impactSprite;
            _impactClip = impactClip;

            float angleDeg = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = boltSprite;
            sr.sortingLayerName = "AtmosphereFX";
            sr.sortingOrder = 16;
            sr.color = Color.white;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.24f;

            // Very faint twilight cyan-violet point light (<= 0.22 intensity, zero tile blowout!)
            GameObject lightGo = new GameObject("Bolt_Light2D");
            lightGo.transform.SetParent(transform, false);
            Light2D pt = lightGo.AddComponent<Light2D>();
            pt.lightType = Light2D.LightType.Point;
            pt.color = new Color(0.55f, 0.72f, 0.96f, 1f);
            pt.intensity = 0.20f;
            pt.pointLightInnerRadius = 0.10f;
            pt.pointLightOuterRadius = 1.35f;
            pt.falloffIntensity = 0.75f;

            AttachSoftTrail();
        }

        private void AttachSoftTrail()
        {
            GameObject trailGo = new GameObject("Bolt_SoftTrail");
            trailGo.transform.SetParent(transform, false);
            trailGo.transform.localPosition = new Vector3(-0.22f, 0f, 0f);
            ParticleSystem ps = trailGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.56f, 0.44f, 0.86f, 0.65f),
                new Color(0.48f, 0.84f, 0.94f, 0.55f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 28;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 26f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.08f;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.70f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 15;
                Shader shdr = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shdr == null) shdr = Shader.Find("Sprites/Default");
                Material m = new Material(shdr);
                if (EnemyVfxFactory.PixelDotSprite != null)
                    m.mainTexture = EnemyVfxFactory.PixelDotSprite.texture;
                pr.sharedMaterial = m;
            }
            ps.Play();
        }

        private void Update()
        {
            if (_detonated) return;
            float dt = Time.deltaTime;
            _lifeTimer += dt;
            float step = _speed * dt;
            transform.position += new Vector3(_dir.x * step, _dir.y * step, 0f);
            _travelled += step;

            // Generous direct check against Aren so fast bolts never tunnel on frame hitches
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null && !p.IsDead)
            {
                Vector2 targetCenter = (Vector2)p.transform.position + new Vector2(0f, 0.36f);
                if (Vector2.Distance((Vector2)transform.position, targetCenter) <= 0.56f)
                {
                    if (!p.IsRolling)
                    {
                        p.TakeDamage(_damage, _dir * 3.8f);
                        Detonate(playHitSfx: true);
                        return;
                    }
                    // Passes cleanly through Aren's dodge-roll i-frames!
                }
            }

            if (_travelled >= _maxDistance || _lifeTimer >= 2.2f)
            {
                Detonate(playHitSfx: false);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_detonated || other == null || other.isTrigger) return;
            // Ignore enemies and seal crystals so mobs never shoot each other
            if (other.GetComponentInParent<RpgEnemyController>() != null) return;
            if (other.GetComponentInParent<Map1CSealCluster>() != null) return;

            ArenPlayerController p = other.GetComponentInParent<ArenPlayerController>();
            if (p != null)
            {
                if (!p.IsDead && !p.IsRolling)
                {
                    p.TakeDamage(_damage, _dir * 3.8f);
                    Detonate(playHitSfx: true);
                }
                return;
            }

            // Solid world obstacle (cliff / wall / pillar) stops the bolt
            if (_lifeTimer > 0.08f)
            {
                Detonate(playHitSfx: false);
            }
        }

        private void Detonate(bool playHitSfx)
        {
            if (_detonated) return;
            _detonated = true;

            if (playHitSfx && _impactClip != null && GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlayClipOneShot(_impactClip, 0.72f, 0.94f, 1.08f);
            }

            if (_impactSprite != null)
            {
                GameObject fxGo = new GameObject("CrystalEye_ImpactStar");
                fxGo.transform.position = transform.position;
                CrystalEyeTransientFx fx = fxGo.AddComponent<CrystalEyeTransientFx>();
                fx.Initialize(_impactSprite, 0.24f, 0.62f, 1.28f, 95f, new Color(0.92f, 0.96f, 1f, 0.95f));
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Tiny crisp transient sprite burst used for Crystal Eye muzzle swirl &amp; impact star FX.
    /// </summary>
    public sealed class CrystalEyeTransientFx : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _elapsed;
        private float _duration = 0.25f;
        private float _startScale = 0.6f;
        private float _endScale = 1.2f;
        private float _spinDegPerSec = 120f;
        private Color _baseColor = Color.white;

        public void Initialize(Sprite sp, float duration, float startScale, float endScale, float spinDeg, Color color)
        {
            _duration = Mathf.Max(0.08f, duration);
            _startScale = startScale;
            _endScale = endScale;
            _spinDegPerSec = spinDeg;
            _baseColor = color;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            _sr.sortingLayerName = "AtmosphereFX";
            _sr.sortingOrder = 18;
            _sr.color = color;
            transform.localScale = new Vector3(startScale, startScale, 1f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float sc = Mathf.Lerp(_startScale, _endScale, 1f - (1f - t) * (1f - t));
            transform.localScale = new Vector3(sc, sc, 1f);
            transform.Rotate(0f, 0f, _spinDegPerSec * Time.deltaTime);
            if (_sr != null)
            {
                Color c = _baseColor;
                c.a = _baseColor.a * (1f - t * t);
                _sr.color = c;
            }
            if (_elapsed >= _duration) Destroy(gameObject);
        }
    }
}
