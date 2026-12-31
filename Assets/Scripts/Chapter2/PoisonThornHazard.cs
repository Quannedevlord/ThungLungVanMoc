using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Reusable Chapter 2 Poison Thorn Hazard ("Bụi Gai Độc").
    /// - Emits clear pulsing toxic-green/crimson warning aura so players spot danger before stepping in.
    /// - Deals poison contact damage + movement slow with fair warning grace &amp; per-hazard hit cooldown.
    /// - Cleanly bypassed when Aren rolls ([Space]) or casts Nhảy Chém / Đâm Xuyên (IsHazardTraversing).
    /// - Strictly Unity 6 safe: lazy MaterialPropertyBlock and TwoConstants on all 9 ParticleSystem velocity axes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class PoisonThornHazard : MonoBehaviour
    {
        [Header("Poison Hazard Tuning")]
        [SerializeField] private int damage = 10;
        [SerializeField, Range(0.25f, 0.90f)] private float slowMultiplier = 0.52f;
        [SerializeField] private float slowDuration = 1.65f;
        [SerializeField] private float hitCooldown = 1.05f;
        [SerializeField] private float warningGraceSeconds = 0.14f;
        [SerializeField] private float knockbackForce = 3.2f;
        [SerializeField] private float telegraphProximity = 2.6f;

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer thornRenderer;
        [SerializeField] private SpriteRenderer warningRingRenderer;
        [SerializeField] private Light2D poisonLight;
        [SerializeField] private ParticleSystem sporeParticles;
        [SerializeField] private ParticleSystem acidBubbleParticles;

        private static float _lastTipToastTime = -20f;
        private static Sprite _runtimeRingSprite;

        private Collider2D _triggerCol;
        private ArenPlayerController _playerInside;
        private float _insideGraceTimer;
        private float _nextHitTime;
        private float _animTime;
        private float _lastEvadePuffTime = -5f;
        private Vector3 _thornBaseScale = Vector3.one;
        private MaterialPropertyBlock _mpb;

        private static readonly Color IdleRingColor = new Color(0.56f, 0.96f, 0.28f, 0.44f);
        private static readonly Color AlertRingColor = new Color(1.0f, 0.36f, 0.22f, 0.84f);

        public int Damage => damage;
        public float SlowMultiplier => slowMultiplier;
        public float SlowDuration => slowDuration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastTipToastTime = -20f;
            _runtimeRingSprite = null;
        }

        public void ConfigureVisuals(SpriteRenderer thornSr, SpriteRenderer ringSr, Light2D light2D, ParticleSystem spores, ParticleSystem bubbles = null)
        {
            thornRenderer = thornSr;
            warningRingRenderer = ringSr;
            poisonLight = light2D;
            sporeParticles = spores;
            acidBubbleParticles = bubbles;
        }

        private void Awake()
        {
            _triggerCol = GetComponent<Collider2D>();
            if (_triggerCol != null) _triggerCol.isTrigger = true;
            _animTime = (transform.position.x * 0.73f + transform.position.y * 0.41f);
            if (thornRenderer != null) _thornBaseScale = thornRenderer.transform.localScale;
            EnsureWarningRingFallback();
            ConfigureSporeParticlesSafe();
            ConfigureAcidBubbleParticlesSafe();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            _animTime += Time.deltaTime;
            bool paused = EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying;
            if (paused) return;

            ArenPlayerController player = ArenPlayerController.Instance;
            float distToPlayer = player != null
                ? Vector2.Distance(player.transform.position, transform.position)
                : 999f;

            bool nearPlayer = distToPlayer <= telegraphProximity;
            bool coolingDown = Time.time < _nextHitTime;

            // Telegraph visual pulse: gentle emerald-lime idle glow -> rapid amber-crimson alert when Aren nears!
            float pulseSpeed = nearPlayer ? 7.5f : 2.6f;
            float wave = 0.5f + 0.5f * Mathf.Sin(_animTime * pulseSpeed);

            if (warningRingRenderer != null)
            {
                Color baseCol = nearPlayer && !coolingDown
                    ? Color.Lerp(IdleRingColor, AlertRingColor, 0.45f + 0.55f * wave)
                    : new Color(IdleRingColor.r, IdleRingColor.g, IdleRingColor.b, (coolingDown ? 0.22f : 0.36f) + 0.16f * wave);
                warningRingRenderer.color = baseCol;
                float s = nearPlayer ? (1.02f + 0.08f * wave) : (0.96f + 0.04f * wave);
                warningRingRenderer.transform.localScale = new Vector3(s, s, 1f);
                warningRingRenderer.transform.Rotate(0f, 0f, (nearPlayer ? 36f : 11f) * Time.deltaTime);
            }

            if (poisonLight != null)
            {
                poisonLight.intensity = nearPlayer
                    ? Mathf.Lerp(0.55f, 0.96f, wave)
                    : Mathf.Lerp(0.32f, 0.50f, wave);
                poisonLight.color = nearPlayer
                    ? Color.Lerp(new Color(0.52f, 0.98f, 0.28f, 1f), new Color(1.0f, 0.44f, 0.24f, 1f), 0.42f * wave)
                    : new Color(0.48f, 0.96f, 0.28f, 1f);
            }

            if (thornRenderer != null)
            {
                // Subtle bristling/quiver effect when Aren steps close so the poison briar feels alive & hostile!
                float bristle = nearPlayer && !coolingDown ? (1.0f + 0.045f * Mathf.Sin(_animTime * 14f)) : (1.0f + 0.015f * wave);
                thornRenderer.transform.localScale = new Vector3(_thornBaseScale.x * bristle, _thornBaseScale.y * (2.0f - bristle * 0.98f), _thornBaseScale.z);

                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                thornRenderer.GetPropertyBlock(_mpb);
                Color tint = nearPlayer && !coolingDown
                    ? Color.Lerp(Color.white, new Color(1.0f, 0.84f, 0.76f, 1f), 0.42f * wave)
                    : Color.white;
                _mpb.SetColor("_Color", tint);
                thornRenderer.SetPropertyBlock(_mpb);
            }

            if (_playerInside != null)
            {
                if (_playerInside.IsDead || distToPlayer > telegraphProximity + 1.0f)
                {
                    _playerInside = null;
                    _insideGraceTimer = 0f;
                    return;
                }

                // Clean bypass while rolling ([Space]) or leaping/dashing across the briar strip!
                if (_playerInside.IsHazardTraversing)
                {
                    _insideGraceTimer = 0f;
                    if (Time.time - _lastEvadePuffTime >= 0.35f)
                    {
                        _lastEvadePuffTime = Time.time;
                        SpawnSporeBurst(transform.position + new Vector3(0f, 0.22f, 0f), new Color(0.55f, 1.0f, 0.80f, 0.96f), 10);
                        GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Slider_Tick);
                    }
                    return;
                }

                _insideGraceTimer += Time.deltaTime;
                if (_insideGraceTimer >= warningGraceSeconds && Time.time >= _nextHitTime)
                {
                    TriggerPoisonHit(_playerInside);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null || player.IsDead) return;
            _playerInside = player;
            _insideGraceTimer = 0f;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_playerInside != null) return;
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null || player.IsDead) return;
            _playerInside = player;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player != null && player == _playerInside)
            {
                _playerInside = null;
                _insideGraceTimer = 0f;
            }
        }

        private void TriggerPoisonHit(ArenPlayerController player)
        {
            if (player == null || player.IsDead || player.IsHazardTraversing) return;

            _nextHitTime = Time.time + Mathf.Max(0.35f, hitCooldown);
            _insideGraceTimer = 0f;

            // Active Poison Immunity (Thuốc Giải Độc Nhựa Sống / Bùa Giải Độc / Hộ Phù Cổ Thụ) negates thorn damage & slow!
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasPoisonImmunity)
            {
                SpawnSporeBurst(player.transform.position + new Vector3(0f, 0.28f, 0f), new Color(0.45f, 1.0f, 0.78f, 0.96f), 10);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Slider_Tick);
                if (Time.unscaledTime - _lastTipToastTime >= 8.0f)
                {
                    _lastTipToastTime = Time.unscaledTime;
                    EscMenuHud.ShowToast("Miễn nhiễm Độc! Vượt qua Bụi Gai Độc không chịu sát thương.", 2.2f);
                }
                return;
            }

            Vector2 away = (Vector2)player.transform.position - (Vector2)transform.position;
            if (away.sqrMagnitude < 0.001f) away = Vector2.down;
            away.Normalize();

            player.TakeDamage(damage, away * knockbackForce);
            player.ApplyExternalSlow(slowMultiplier, slowDuration);

            SpawnSporeBurst(player.transform.position + new Vector3(0f, 0.25f, 0f), new Color(0.55f, 0.98f, 0.25f, 0.96f), 14);
            if (CombatFeelManager.HasInstance)
            {
                CombatFeelManager.Instance.TriggerCameraShake(away, 0.06f, 0.10f);
            }

            if (Time.unscaledTime - _lastTipToastTime >= 8.0f)
            {
                _lastTipToastTime = Time.unscaledTime;
                EscMenuHud.ShowToast("Bụi gai độc gây sát thương và làm chậm! Dùng Lăn Né [Space] hoặc Nhảy Chém để vượt qua.", 3.0f);
            }
        }

        private void EnsureWarningRingFallback()
        {
            if (warningRingRenderer != null && warningRingRenderer.sprite != null) return;
            if (warningRingRenderer == null)
            {
                GameObject ringGo = new GameObject("WarningRing");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                warningRingRenderer = ringGo.AddComponent<SpriteRenderer>();
                warningRingRenderer.sortingLayerName = "GroundDetail";
                warningRingRenderer.sortingOrder = 6;
            }
            if (warningRingRenderer.sprite == null)
            {
                warningRingRenderer.sprite = GetOrCreateWarningRingSprite();
            }
        }

        private void ConfigureSporeParticlesSafe()
        {
            if (sporeParticles == null) return;
            var main = sporeParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.45f, 0.95f, 0.28f, 0.78f),
                new Color(0.74f, 0.36f, 0.92f, 0.70f));

            var em = sporeParticles.emission;
            em.rateOverTime = 5.5f;

            var shape = sporeParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;

            // Strictly TwoConstants on all 9 VelocityOverLifetime axes (Unity 6 requirement!)
            var vel = sporeParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.14f, 0.14f);
            vel.y = new ParticleSystem.MinMaxCurve(0.20f, 0.48f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private void ConfigureAcidBubbleParticlesSafe()
        {
            if (acidBubbleParticles == null) return;
            var main = acidBubbleParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 1.0f, 0.34f, 0.92f),
                new Color(0.92f, 1.0f, 0.64f, 0.85f));

            var em = acidBubbleParticles.emission;
            em.rateOverTime = 4.2f;

            var shape = acidBubbleParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.42f;

            var vel = acidBubbleParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            vel.y = new ParticleSystem.MinMaxCurve(0.32f, 0.64f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void SpawnSporeBurst(Vector3 worldPos, Color burstColor, int count)
        {
            GameObject go = new GameObject("VFX_PoisonSporeBurst");
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) r.sharedMaterial = new Material(sh);
                r.sortingLayerName = "AtmosphereFX";
                r.sortingOrder = 12;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = 0.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            main.startColor = burstColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            ps.Play();
            Destroy(go, 0.9f);
        }

        private static Sprite GetOrCreateWarningRingSprite()
        {
            if (_runtimeRingSprite != null) return _runtimeRingSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Ch2PoisonWarningRing64"
            };

            Color[] px = new Color[size * size];
            float c = (size - 1) * 0.5f;
            float rOuter = size * 0.46f;
            float rInner = size * 0.34f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = 0f;
                    if (d <= rOuter && d >= rInner)
                    {
                        float ringMid = (rOuter + rInner) * 0.5f;
                        float halfBand = (rOuter - rInner) * 0.5f;
                        a = Mathf.Clamp01(1f - Mathf.Abs(d - ringMid) / halfBand) * 0.92f;
                    }
                    else if (d < rInner)
                    {
                        a = Mathf.Clamp01(d / rInner) * 0.24f;
                    }
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            _runtimeRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            return _runtimeRingSprite;
        }
    }
}
