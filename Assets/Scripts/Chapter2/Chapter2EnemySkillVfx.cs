using System.Collections;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Forest-themed custom skill VFX &amp; projectile/eruption hitboxes for Chapter 2 monsters:
    /// - BrambleStalker ("Quái Rễ Gai"): Staggered Thorn Spike Eruption line bursting out of the forest floor.
    /// - SporeWispWraith ("U Linh Bào Tử"): Luminous drifting Toxic Spore Orb that detonates into an expanding Spore Nova ring.
    /// Strictly Unity 6 safe: TwoConstants on all 9 VelocityOverLifetime axes, clean dodge bypass via IsHazardTraversing,
    /// and zero runtime AddComponent&lt;Light2D&gt;() churn (uses silky additive glow halos to avoid URP 2D Light2DCullResult stale refs).
    /// </summary>
    public static class Chapter2EnemySkillVfx
    {
        private static Sprite _sharedGlowHaloSprite;
        private static Material _sharedAdditiveMat;

        private static Sprite GetSharedGlowHaloSprite()
        {
            if (_sharedGlowHaloSprite != null) return _sharedGlowHaloSprite;
            const int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] px = new Color[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.1f);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _sharedGlowHaloSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return _sharedGlowHaloSprite;
        }

        private static SpriteRenderer AttachAdditiveHalo(Transform parent, Vector3 localPos, float scale, Color color, int sortOrder)
        {
            GameObject haloGo = new GameObject("VFX_GlowHalo");
            haloGo.transform.SetParent(parent, false);
            haloGo.transform.localPosition = localPos;
            haloGo.transform.localScale = Vector3.one * scale;
            SpriteRenderer hsr = haloGo.AddComponent<SpriteRenderer>();
            hsr.sprite = GetSharedGlowHaloSprite();
            if (_sharedAdditiveMat == null)
            {
                Shader sh = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle") ?? Shader.Find("Sprites/Default");
                if (sh != null) _sharedAdditiveMat = new Material(sh);
            }
            if (_sharedAdditiveMat != null) hsr.sharedMaterial = _sharedAdditiveMat;
            hsr.color = color;
            hsr.sortingLayerName = "AtmosphereFX";
            hsr.sortingOrder = sortOrder;
            return hsr;
        }
        public static void SpawnBrambleThornEruption(
            MonoBehaviour host,
            Vector3 origin,
            Vector2 dir,
            float laneLength,
            int damage,
            Sprite thornSpikeSprite)
        {
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject runner = new GameObject("VFX_BrambleThornEruption");
            runner.transform.position = origin;
            BrambleEruptionRunner comp = runner.AddComponent<BrambleEruptionRunner>();
            comp.Run(origin, d, Mathf.Max(2.2f, laneLength), damage, thornSpikeSprite);
        }

        public static void SpawnSporeWraithNovaOrb(
            Vector3 origin,
            Vector2 dir,
            float maxDistance,
            int damage,
            Sprite orbSprite,
            Sprite ringSprite)
        {
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject orbObj = new GameObject("VFX_SporeWraithOrb");
            orbObj.transform.position = origin + new Vector3(d.x * 0.35f, 0.38f, 0f);
            SporeOrbProjectile proj = orbObj.AddComponent<SporeOrbProjectile>();
            proj.Launch(d, Mathf.Max(2.6f, maxDistance), damage, orbSprite, ringSprite);
        }

        internal static void SpawnBurstParticles(Vector3 pos, Color colA, Color colB, int count, float speedMax = 2.4f)
        {
            GameObject go = new GameObject("VFX_Ch2SkillBurst");
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) r.sharedMaterial = new Material(sh);
                r.sortingLayerName = "AtmosphereFX";
                r.sortingOrder = 14;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = 0.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.20f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);
            vel.y = new ParticleSystem.MinMaxCurve(0.30f, 0.85f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            ps.Play();
            Object.Destroy(go, 1.0f);
        }

        private sealed class BrambleEruptionRunner : MonoBehaviour
        {
            private bool _hitPlayerOnce;

            public void Run(Vector3 origin, Vector2 dir, float length, int damage, Sprite spikeSprite)
            {
                StartCoroutine(EruptRoutine(origin, dir, length, damage, spikeSprite));
            }

            private IEnumerator EruptRoutine(Vector3 origin, Vector2 dir, float length, int damage, Sprite spikeSprite)
            {
                const int spikeCount = 4;
                float step = length / spikeCount;
                GameAudioManager.Instance?.PlaySlash(2);

                for (int i = 0; i < spikeCount; i++)
                {
                    Vector3 spikePos = origin + (Vector3)(dir * (0.55f + i * step));
                    SpawnSingleThornPillar(spikePos, spikeSprite, i);
                    SpawnBurstParticles(spikePos + new Vector3(0f, 0.20f, 0f),
                        new Color(0.56f, 0.98f, 0.28f, 0.96f),
                        new Color(0.68f, 0.34f, 0.92f, 0.88f), 10, 2.2f);

                    if (!_hitPlayerOnce)
                    {
                        ArenPlayerController player = ArenPlayerController.Instance;
                        if (player != null && !player.IsDead && !player.IsHazardTraversing)
                        {
                            float d = Vector2.Distance(player.transform.position, spikePos);
                            if (d <= 0.86f)
                            {
                                _hitPlayerOnce = true;
                                player.TakeDamage(damage, dir * 5.2f);
                                player.ApplyExternalSlow(0.68f, 1.15f);
                            }
                        }
                    }

                    if (i == 0 && CombatFeelManager.HasInstance)
                    {
                        CombatFeelManager.Instance.TriggerCameraShake(dir, 0.06f, 0.11f);
                    }

                    yield return new WaitForSeconds(0.075f);
                }

                Destroy(gameObject, 0.75f);
            }

            private static void SpawnSingleThornPillar(Vector3 pos, Sprite sp, int idx)
            {
                GameObject go = new GameObject($"VFX_ThornSpike_{idx}");
                go.transform.position = pos;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingLayerName = "Y_Sorted";
                sr.sortingOrder = 2;
                sr.color = Color.white;

                SpriteRenderer halo = AttachAdditiveHalo(go.transform, new Vector3(0f, 0.35f, 0f), 1.45f,
                    new Color(0.56f, 0.98f, 0.30f, 0.58f), 11);

                go.AddComponent<ThornPillarAnim>().Init(sr, halo, 0.48f);
            }
        }

        private sealed class ThornPillarAnim : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private SpriteRenderer _halo;
            private float _life;
            private float _age;

            public void Init(SpriteRenderer sr, SpriteRenderer halo, float lifetime)
            {
                _sr = sr;
                _halo = halo;
                _life = lifetime;
                transform.localScale = new Vector3(0.75f, 0.15f, 1f);
            }

            private void Update()
            {
                _age += Time.deltaTime;
                float t = Mathf.Clamp01(_age / Mathf.Max(0.1f, _life));
                if (t < 0.22f)
                {
                    float u = t / 0.22f;
                    transform.localScale = new Vector3(Mathf.Lerp(0.72f, 0.94f, u), Mathf.Lerp(0.15f, 1.05f, u), 1f);
                }
                else if (t < 0.65f)
                {
                    transform.localScale = new Vector3(0.90f, 0.96f, 1f);
                }
                else
                {
                    float u = (t - 0.65f) / 0.35f;
                    transform.localScale = new Vector3(0.90f, Mathf.Lerp(0.96f, 0.10f, u), 1f);
                    if (_sr != null)
                    {
                        Color c = _sr.color;
                        c.a = 1f - u;
                        _sr.color = c;
                    }
                    if (_halo != null)
                    {
                        Color hc = _halo.color;
                        hc.a = 0.58f * (1f - u);
                        _halo.color = hc;
                    }
                }

                if (t >= 1f) Destroy(gameObject);
            }
        }

        private sealed class SporeOrbProjectile : MonoBehaviour
        {
            private Vector2 _dir;
            private float _speed = 4.9f;
            private float _maxDist;
            private float _traveled;
            private int _damage;
            private Sprite _ringSprite;
            private SpriteRenderer _sr;
            private SpriteRenderer _halo;
            private bool _detonated;
            private float _trailTimer;

            public void Launch(Vector2 dir, float maxDistance, int damage, Sprite orbSprite, Sprite ringSprite)
            {
                _dir = dir;
                _maxDist = maxDistance;
                _damage = damage;
                _ringSprite = ringSprite;

                _sr = gameObject.AddComponent<SpriteRenderer>();
                _sr.sprite = orbSprite;
                _sr.sortingLayerName = "AtmosphereFX";
                _sr.sortingOrder = 13;
                _sr.color = Color.white;
                transform.localScale = new Vector3(0.58f, 0.58f, 1f);

                _halo = AttachAdditiveHalo(transform, Vector3.zero, 2.8f,
                    new Color(0.45f, 0.96f, 0.84f, 0.65f), 12);

                GameAudioManager.Instance?.PlaySlash(0);
            }

            private void Update()
            {
                if (_detonated) return;

                float dt = Time.deltaTime;
                float step = _speed * dt;
                transform.position += (Vector3)(_dir * step);
                transform.Rotate(0f, 0f, 160f * dt);
                _traveled += step;

                // Subtle trailing spore motes
                _trailTimer -= dt;
                if (_trailTimer <= 0f)
                {
                    _trailTimer = 0.09f;
                    SpawnBurstParticles(transform.position,
                        new Color(0.46f, 0.98f, 0.86f, 0.85f),
                        new Color(0.76f, 0.42f, 0.98f, 0.80f), 3, 0.85f);
                }

                // Direct hit check against Aren (cleanly dodgeable via Roll/Leap!)
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player != null && !player.IsDead && !player.IsHazardTraversing)
                {
                    if (Vector2.Distance(player.transform.position + new Vector3(0f, 0.28f, 0f), transform.position) <= 0.62f)
                    {
                        Detonate();
                        return;
                    }
                }

                if (_traveled >= _maxDist)
                {
                    Detonate();
                }
            }

            private void Detonate()
            {
                if (_detonated) return;
                _detonated = true;

                Vector3 pos = transform.position;
                SpawnBurstParticles(pos,
                    new Color(0.48f, 1.0f, 0.84f, 0.96f),
                    new Color(0.80f, 0.42f, 1.0f, 0.94f), 18, 2.8f);

                // Expanding Toxic Spore Nova Shockwave Ring!
                if (_ringSprite != null)
                {
                    GameObject ringGo = new GameObject("VFX_SporeNovaRing");
                    ringGo.transform.position = pos;
                    SpriteRenderer rsr = ringGo.AddComponent<SpriteRenderer>();
                    rsr.sprite = _ringSprite;
                    rsr.sortingLayerName = "AtmosphereFX";
                    rsr.sortingOrder = 12;
                    ringGo.AddComponent<ExpandingRingAnim>().Init(rsr, 0.36f, 1.25f, 0.42f);
                }

                ArenPlayerController player = ArenPlayerController.Instance;
                if (player != null && !player.IsDead && !player.IsHazardTraversing)
                {
                    Vector2 delta = (Vector2)(player.transform.position - pos);
                    if (delta.magnitude <= 1.35f)
                    {
                        Vector2 push = delta.sqrMagnitude > 0.001f ? delta.normalized : _dir;
                        player.TakeDamage(_damage, push * 4.4f);
                        player.ApplyExternalSlow(0.64f, 1.25f);
                    }
                }

                Destroy(gameObject);
            }
        }

        private sealed class ExpandingRingAnim : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private float _startS, _endS, _dur, _age;

            public void Init(SpriteRenderer sr, float startScale, float endScale, float duration)
            {
                _sr = sr;
                _startS = startScale;
                _endS = endScale;
                _dur = Mathf.Max(0.1f, duration);
                transform.localScale = Vector3.one * _startS;
            }

            private void Update()
            {
                _age += Time.deltaTime;
                float t = Mathf.Clamp01(_age / _dur);
                float ease = 1f - (1f - t) * (1f - t);
                transform.localScale = Vector3.one * Mathf.Lerp(_startS, _endS, ease);
                transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                if (_sr != null)
                {
                    Color c = _sr.color;
                    c.a = (1f - t) * 0.92f;
                    _sr.color = c;
                }
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
