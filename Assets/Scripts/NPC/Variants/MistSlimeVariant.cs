using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Slime Sương variant built cleanly atop existing Monster_ForestSlime prefab (NO fake sprites!).
    /// - Cool indigo-teal tint + ~1.12x scale + soft cool mist wisps.
    /// - Drops short-lived pulsing mist puddles on hop &amp; death that gently slow Aren (~0.68x speed).
    /// ZERO ??/??= on UnityEngine.Object; ALL 9 ParticleSystem velocity axes on TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MistSlimeVariant : MonoBehaviour
    {
        private Sprite _puddleSprite;
        private RpgEnemyController _enemy;
        private float _puddleCooldown = 3.2f;
        private bool _initialized;

        public void Initialize(Sprite puddleSprite)
        {
            _puddleSprite = puddleSprite;
            if (_initialized) return;
            _initialized = true;

            _enemy = GetComponent<RpgEnemyController>();
            if (_enemy != null) _enemy.OnEnemyDefeated += HandleDefeated;

            transform.localScale *= 1.12f;
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = new Color(0.56f, 0.84f, 0.92f, 1f);
            }
            AttachMistWisps();
        }

        private void OnDestroy()
        {
            if (_enemy != null) _enemy.OnEnemyDefeated -= HandleDefeated;
        }

        private void Update()
        {
            if (_enemy == null || _enemy.IsDead || _enemy.IsSpawning) return;
            if (!_enemy.IsInCombat) return;

            _puddleCooldown -= Time.deltaTime;
            if (_puddleCooldown <= 0f)
            {
                _puddleCooldown = UnityEngine.Random.Range(3.6f, 4.8f);
                SpawnMistPuddle(transform.position, 3.2f, 1.25f);
            }
        }

        private void HandleDefeated(RpgEnemyController deadEnemy)
        {
            SpawnMistPuddle(transform.position, 3.8f, 1.45f);
        }

        private void SpawnMistPuddle(Vector3 pos, float duration, float radius)
        {
            if (_puddleSprite == null) return;
            GameObject go = new GameObject("MistSlime_SlowPuddle");
            go.transform.position = pos;
            MistSlowPuddle puddle = go.AddComponent<MistSlowPuddle>();
            puddle.Initialize(_puddleSprite, duration, radius, 0.68f);
        }

        private void AttachMistWisps()
        {
            GameObject go = new GameObject("MistSlime_AuraWisps");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.46f, 0.78f, 0.88f, 0.48f),
                new Color(0.56f, 0.66f, 0.88f, 0.40f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 14;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 5f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.28f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            vel.y = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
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
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.60f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 6;
                Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (s == null) s = Shader.Find("Sprites/Default");
                Material m = new Material(s);
                if (EnemyVfxFactory.PixelDotSprite != null) m.mainTexture = EnemyVfxFactory.PixelDotSprite.texture;
                pr.sharedMaterial = m;
            }
            ps.Play();
        }
    }

    public sealed class MistSlowPuddle : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _elapsed;
        private float _duration = 3.4f;
        private float _radius = 1.3f;
        private float _slowMult = 0.68f;

        public void Initialize(Sprite sp, float duration, float radius, float slowMult)
        {
            _duration = Mathf.Max(0.8f, duration);
            _radius = Mathf.Max(0.6f, radius);
            _slowMult = Mathf.Clamp(slowMult, 0.50f, 0.90f);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sp;
            _sr.sortingLayerName = "GroundDetail";
            _sr.sortingOrder = 4;
            _sr.color = new Color(0.76f, 0.92f, 0.98f, 0f);
            float baseScale = _radius / 0.72f;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float fadeIn = Mathf.Clamp01(_elapsed / 0.28f);
            float fadeOut = Mathf.Clamp01((_duration - _elapsed) / 0.65f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(_elapsed * 3.8f);
            if (_sr != null)
                _sr.color = new Color(0.78f, 0.94f, 0.98f, 0.62f * fadeIn * fadeOut * pulse);

            if (fadeOut > 0.15f)
            {
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null && !p.IsDead && !p.IsRolling)
                {
                    Vector2 rel = (Vector2)(p.transform.position - transform.position);
                    Vector2 ell = new Vector2(rel.x, rel.y / 0.72f);
                    if (ell.magnitude <= _radius)
                    {
                        p.ApplyMovementSlow(_slowMult, 0.45f);
                    }
                }
            }

            if (_elapsed >= _duration) Destroy(gameObject);
        }
    }
}
