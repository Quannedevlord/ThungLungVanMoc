using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Non-invasive post-Boss exit portal bridge placed at the North Shrine of Map1D_BossArena.
    /// - Completely hidden and disabled while Boss_Guardian is dormant or alive (zero interference with Boss Guardian v2!).
    /// - Automatically materializes as a radiant emerald forest gateway when BossGuardianController.OnBossDefeated fires
    ///   (or immediately on Start if boss_guardian_map1d is already defeated), linking cleanly to Map2A_WhisperingOutskirts.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1DChapter2ExitBridge : MonoBehaviour
    {
        [SerializeField] private Chapter2PortalTrigger portalTrigger;
        [SerializeField] private Collider2D portalCollider;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Light2D portalLight;
        [SerializeField] private SpriteRenderer runeRingRenderer;
        [SerializeField] private ParticleSystem emeraldWisps;

        private BossGuardianController _subscribedBoss;
        private bool _isRevealed;
        private float _animTime;

        public bool IsRevealed => _isRevealed;

        public void ConfigureReferences(
            Chapter2PortalTrigger trigger,
            Collider2D col,
            GameObject visual,
            Light2D light2D,
            SpriteRenderer ringSr,
            ParticleSystem wisps)
        {
            portalTrigger = trigger;
            portalCollider = col;
            visualRoot = visual;
            portalLight = light2D;
            runeRingRenderer = ringSr;
            emeraldWisps = wisps;
        }

        private void Awake()
        {
            if (portalTrigger == null) portalTrigger = GetComponent<Chapter2PortalTrigger>();
            if (portalCollider == null) portalCollider = GetComponent<Collider2D>();
            ConfigureWispParticlesSafe();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;

            bool defeated = PlayerProgressState.HasInstance
                && PlayerProgressState.Instance.IsBossDefeated(Chapter2Constants.Map1DBossId);

            if (defeated)
            {
                SetRevealed(true, announce: false);
                return;
            }

            SetRevealed(false, announce: false);

            _subscribedBoss = BossGuardianController.ActiveInstance != null
                ? BossGuardianController.ActiveInstance
                : FindFirstObjectByType<BossGuardianController>();

            if (_subscribedBoss != null)
            {
                _subscribedBoss.OnBossDefeated -= HandleBossDefeated;
                _subscribedBoss.OnBossDefeated += HandleBossDefeated;
            }
        }

        private void OnDestroy()
        {
            if (_subscribedBoss != null)
            {
                _subscribedBoss.OnBossDefeated -= HandleBossDefeated;
                _subscribedBoss = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Fallback safety check in case boss flag was toggled via save/debug
            if (!_isRevealed && PlayerProgressState.HasInstance
                && PlayerProgressState.Instance.IsBossDefeated(Chapter2Constants.Map1DBossId))
            {
                SetRevealed(true, announce: false);
            }

            if (!_isRevealed) return;

            _animTime += Time.deltaTime;
            if (runeRingRenderer != null)
            {
                runeRingRenderer.transform.Rotate(0f, 0f, 22f * Time.deltaTime);
                float pulse = 0.72f + 0.24f * Mathf.Sin(_animTime * 2.4f);
                Color c = runeRingRenderer.color;
                c.a = pulse;
                runeRingRenderer.color = c;
            }
            if (portalLight != null)
            {
                portalLight.intensity = 0.85f + 0.22f * Mathf.Sin(_animTime * 2.8f);
            }
        }

        private void HandleBossDefeated()
        {
            SetRevealed(true, announce: true);
        }

        public void SetRevealed(bool revealed, bool announce)
        {
            _isRevealed = revealed;

            if (portalCollider != null) portalCollider.enabled = revealed;
            if (portalTrigger != null) portalTrigger.enabled = revealed;
            if (visualRoot != null) visualRoot.SetActive(revealed);
            if (portalLight != null) portalLight.enabled = revealed;

            if (emeraldWisps != null)
            {
                if (revealed && Application.isPlaying) emeraldWisps.Play();
                else emeraldWisps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (revealed && announce)
            {
                EscMenuHud.ShowToast("Lối sang Rừng Thì Thầm (Chương 2) đã mở trước Đền Thờ phía Bắc!", 3.6f);
            }
        }

        private void ConfigureWispParticlesSafe()
        {
            if (emeraldWisps == null) return;
            var main = emeraldWisps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.30f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.32f, 0.96f, 0.68f, 0.88f),
                new Color(0.75f, 1.0f, 0.90f, 0.76f));

            var em = emeraldWisps.emission;
            em.rateOverTime = 9f;

            var shape = emeraldWisps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.72f;

            // Strictly TwoConstants on all 9 VelocityOverLifetime axes
            var vel = emeraldWisps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.14f, 0.14f);
            vel.y = new ParticleSystem.MinMaxCurve(0.32f, 0.74f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }
    }
}
