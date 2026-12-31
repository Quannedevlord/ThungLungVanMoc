using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Map 2C ("Đường Vào Lõi Cổ Thụ") signature timed rhythmic environmental hazard ("Mạch Sương Phun Trào"):
    /// - Cycles cleanly through Idle -> Telegraph (1.05s pulsing warning ring) -> Active Eruption (0.48s spore column) -> Cooldown.
    /// - Cleanly dodgeable via Aren's Dodge Roll [Space] or Nhảy Chém (IsHazardTraversing).
    /// - Supports phaseOffset so multiple geysers along a Giant Root Bridge erupt in readable cascading waves!
    /// - Zero runtime AddComponent&lt;Light2D&gt;(), all 9 VelocityOverLifetime particle axes = TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VoidSporeGeyser : MonoBehaviour
    {
        private enum GeyserState { Idle, Telegraph, Erupting }

        [Header("Timing & Rhythm")]
        [SerializeField] private float idleDuration = 2.25f;
        [SerializeField] private float telegraphDuration = 1.05f;
        [SerializeField] private float eruptDuration = 0.48f;
        [SerializeField] private float phaseOffsetSeconds = 0f;

        [Header("Combat Impact")]
        [SerializeField] private int damage = 14;
        [SerializeField] private float hitRadius = 0.92f;
        [SerializeField] private float slowMultiplier = 0.65f;
        [SerializeField] private float slowDuration = 1.2f;

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer ventRenderer;
        [SerializeField] private SpriteRenderer warningRingRenderer;
        [SerializeField] private SpriteRenderer plumeRenderer;
        [SerializeField] private Light2D geyserLight;
        [SerializeField] private ParticleSystem eruptionParticles;

        private GeyserState _state = GeyserState.Idle;
        private float _timer;
        private bool _hitPlayerThisEruption;
        private bool _evadeBurstShownThisEruption;

        public bool IsErupting => _state == GeyserState.Erupting;
        public bool IsTelegraphing => _state == GeyserState.Telegraph;

        public void ConfigureTiming(float phaseOffset, float idle = 2.25f, float telegraph = 1.05f, float erupt = 0.48f, int dmg = 14)
        {
            phaseOffsetSeconds = Mathf.Max(0f, phaseOffset);
            idleDuration = Mathf.Max(0.8f, idle);
            telegraphDuration = Mathf.Max(0.45f, telegraph);
            eruptDuration = Mathf.Max(0.25f, erupt);
            damage = Mathf.Max(1, dmg);
        }

        public void ConfigureVisuals(
            SpriteRenderer ventSr,
            SpriteRenderer ringSr,
            SpriteRenderer plumeSr,
            Light2D light2D,
            ParticleSystem ps)
        {
            ventRenderer = ventSr;
            warningRingRenderer = ringSr;
            plumeRenderer = plumeSr;
            geyserLight = light2D;
            eruptionParticles = ps;
        }

        private void Awake()
        {
            ConfigureParticlesSafe();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            float cycle = idleDuration + telegraphDuration + eruptDuration;
            float t = cycle > 0.01f ? (phaseOffsetSeconds % cycle) : 0f;
            if (t < idleDuration)
            {
                EnterIdle(idleDuration - t);
            }
            else if (t < idleDuration + telegraphDuration)
            {
                EnterTelegraph(idleDuration + telegraphDuration - t);
            }
            else
            {
                EnterErupting(cycle - t);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            _timer -= dt;

            switch (_state)
            {
                case GeyserState.Idle:
                    UpdateIdleVisual();
                    if (_timer <= 0f) EnterTelegraph(telegraphDuration);
                    break;

                case GeyserState.Telegraph:
                    UpdateTelegraphVisual();
                    if (_timer <= 0f) EnterErupting(eruptDuration);
                    break;

                case GeyserState.Erupting:
                    UpdateEruptingVisual();
                    EvaluatePlayerHit();
                    if (_timer <= 0f) EnterIdle(idleDuration);
                    break;
            }
        }

        private void EnterIdle(float duration)
        {
            _state = GeyserState.Idle;
            _timer = duration;
            if (plumeRenderer != null) plumeRenderer.enabled = false;
            if (warningRingRenderer != null) warningRingRenderer.color = new Color(0.62f, 0.30f, 0.88f, 0.14f);
            if (geyserLight != null)
            {
                geyserLight.color = new Color(0.62f, 0.30f, 0.90f, 1f);
                geyserLight.intensity = 0.25f;
            }
        }

        private void EnterTelegraph(float duration)
        {
            _state = GeyserState.Telegraph;
            _timer = duration;
            if (plumeRenderer != null) plumeRenderer.enabled = false;
            if (geyserLight != null)
            {
                geyserLight.color = new Color(0.84f, 0.38f, 1.0f, 1f);
            }
        }

        private void EnterErupting(float duration)
        {
            _state = GeyserState.Erupting;
            _timer = duration;
            _hitPlayerThisEruption = false;
            _evadeBurstShownThisEruption = false;

            if (plumeRenderer != null)
            {
                plumeRenderer.enabled = true;
                plumeRenderer.color = Color.white;
                plumeRenderer.transform.localScale = new Vector3(0.85f, 0.22f, 1f);
            }
            if (eruptionParticles != null)
            {
                eruptionParticles.Play();
            }
            if (geyserLight != null)
            {
                geyserLight.color = new Color(0.56f, 0.98f, 0.78f, 1f);
                geyserLight.intensity = 1.25f;
            }
        }

        private void UpdateIdleVisual()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f + phaseOffsetSeconds);
            if (geyserLight != null) geyserLight.intensity = 0.22f + 0.10f * pulse;
            if (warningRingRenderer != null)
            {
                warningRingRenderer.color = new Color(0.62f, 0.30f, 0.88f, 0.12f + 0.08f * pulse);
                warningRingRenderer.transform.localScale = Vector3.one * (0.82f + 0.06f * pulse);
            }
        }

        private void UpdateTelegraphVisual()
        {
            float progress = 1f - Mathf.Clamp01(_timer / Mathf.Max(0.1f, telegraphDuration));
            float rapid = 0.5f + 0.5f * Mathf.Sin(Time.time * (10f + 16f * progress));
            if (warningRingRenderer != null)
            {
                warningRingRenderer.color = Color.Lerp(
                    new Color(0.82f, 0.38f, 1.0f, 0.38f),
                    new Color(0.56f, 1.0f, 0.72f, 0.90f),
                    progress * 0.75f + rapid * 0.25f);
                warningRingRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.12f, progress);
            }
            if (geyserLight != null)
            {
                geyserLight.intensity = Mathf.Lerp(0.40f, 0.98f, progress) + rapid * 0.18f;
            }
        }

        private void UpdateEruptingVisual()
        {
            float progress = 1f - Mathf.Clamp01(_timer / Mathf.Max(0.1f, eruptDuration));
            if (plumeRenderer != null)
            {
                float yScale = progress < 0.24f
                    ? Mathf.Lerp(0.25f, 1.18f, progress / 0.24f)
                    : (progress < 0.70f ? 1.12f : Mathf.Lerp(1.12f, 0.30f, (progress - 0.70f) / 0.30f));
                float xScale = progress < 0.70f ? 1.02f : Mathf.Lerp(1.02f, 0.65f, (progress - 0.70f) / 0.30f);
                plumeRenderer.transform.localScale = new Vector3(xScale, yScale, 1f);
                Color c = Color.white;
                c.a = progress > 0.70f ? 1f - ((progress - 0.70f) / 0.30f) : 1f;
                plumeRenderer.color = c;
            }
            if (geyserLight != null)
            {
                geyserLight.intensity = Mathf.Lerp(1.25f, 0.35f, progress);
            }
        }

        private void EvaluatePlayerHit()
        {
            if (_hitPlayerThisEruption) return;
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player == null || player.IsDead) return;

            float d = Vector2.Distance(player.transform.position, transform.position);
            if (d > hitRadius) return;

            if (player.IsHazardTraversing)
            {
                if (!_evadeBurstShownThisEruption)
                {
                    _evadeBurstShownThisEruption = true;
                    Chapter2EnemySkillVfx.SpawnBurstParticles(
                        player.transform.position + new Vector3(0f, 0.28f, 0f),
                        new Color(0.45f, 1.0f, 0.78f, 0.95f),
                        new Color(0.88f, 1.0f, 0.96f, 0.90f), 8, 1.8f);
                }
                return;
            }

            _hitPlayerThisEruption = true;

            // Fire / Hazard Ward Immunity (Nhẫn Kháng Hỏa & Sương / Linh Dược Kháng / Hộ Phù Cổ Thụ) blocks eruption damage!
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasFireImmunity)
            {
                Chapter2EnemySkillVfx.SpawnBurstParticles(
                    player.transform.position + new Vector3(0f, 0.30f, 0f),
                    new Color(1.0f, 0.84f, 0.36f, 0.96f),
                    new Color(0.54f, 1.0f, 0.80f, 0.90f), 12, 2.0f);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Slider_Tick);
                return;
            }

            Vector2 push = ((Vector2)(player.transform.position - transform.position)).normalized;
            if (push.sqrMagnitude < 0.01f) push = Vector2.left;
            player.TakeDamage(damage, push * 5.0f);
            player.ApplyExternalSlow(slowMultiplier, slowDuration);
            GameAudioManager.Instance?.PlayCombatHit(true);
            if (CombatFeelManager.HasInstance)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.07f, 0.12f);
            }
        }

        private void ConfigureParticlesSafe()
        {
            if (eruptionParticles == null) return;
            eruptionParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = eruptionParticles.main;
            main.loop = false;
            main.duration = 0.55f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.17f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.78f, 0.40f, 1.0f, 0.92f),
                new Color(0.46f, 1.0f, 0.78f, 0.92f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = eruptionParticles.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = eruptionParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.35f;

            var vel = eruptionParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
            vel.y = new ParticleSystem.MinMaxCurve(1.60f, 3.10f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }
    }
}
