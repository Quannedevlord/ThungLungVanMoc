using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Opening Chapter 2 entrance trigger on Map 2A (Whispering Outskirts).
    /// When Aren first steps into the corrupted forest:
    /// - Ancient Sword vibrates &amp; radiates an emerald-cyan resonance aura pointing north-east toward the Forest Core.
    /// - Plays sword resonance SFX + directional wisp VFX (strictly TwoConstants on all 9 velocity axes).
    /// - Opens a brief UGUI DialogueBoxHud monologue from Aren and activates Main Quest "Trái Tim Khu Rừng (Heart of the Forest)".
    /// - Persisted one-shot via PlayerProgressState story flag.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class WhisperingOutskirtsIntroTrigger : MonoBehaviour
    {
        [SerializeField] private string storyFlagId = Chapter2Constants.StoryFlagSwordResonance2A;
        [SerializeField] private Vector2 coreHintDirection = new Vector2(0.32f, 0.95f);

        private Collider2D _trigger;
        private bool _hasFiredThisSession;

        private void Awake()
        {
            _trigger = GetComponent<Collider2D>();
            if (_trigger != null) _trigger.isTrigger = true;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;

            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasStoryFlag(storyFlagId))
            {
                _hasFiredThisSession = true;
                if (_trigger != null) _trigger.enabled = false;
                // Ensure quest is active/synced if player reloaded a save made right after intro
                Chapter2QuestDriver.Instance.SyncRetroactiveProgress();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasFiredThisSession || !Application.isPlaying) return;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying)
                return;

            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null || player.IsDead) return;

            TriggerSwordResonanceSequence(player);
        }

        public void TriggerSwordResonanceSequence(ArenPlayerController player)
        {
            if (_hasFiredThisSession || player == null) return;
            _hasFiredThisSession = true;
            if (_trigger != null) _trigger.enabled = false;

            PlayerProgressState.Instance.MarkStoryFlag(storyFlagId);
            player.ResetMovementVelocity();
            player.SetFacingFromDirection(coreHintDirection.normalized);

            // SFX: sacred sword resonance + steel draw hum
            GameAudioManager.Instance?.PlayAltarSwordPull();
            GameAudioManager.Instance?.PlaySwordDraw(0.65f);

            // VFX: emerald-cyan sword resonance burst + directional wisps streaming toward Forest Core
            SpawnSwordResonanceVfx(player.transform.position + new Vector3(0f, 0.42f, 0f), coreHintDirection.normalized);

            // Activate Quest immediately so HUD tracks it seamlessly & persists even if player closes early
            Chapter2QuestDriver.ActivateHeartOfForestQuest();
            GameSaveSystem.SaveCurrentProgress();

            // Short crisp UGUI DialogueBoxHud monologue (ZERO OnGUI, ZERO TMP)
            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Aren",
                speakerTitle = "Người Cầm Kiếm Cổ",
                portraitSprite = null,
                lines = new[]
                {
                    "Khoan đã... Thanh Kiếm Cổ đang rung lên rất mạnh! Luồng ánh sáng xanh từ lưỡi kiếm cứ hướng thẳng về sâu trong lõi rừng.",
                    "Không khí ở Rừng Thì Thầm đặc quánh Sương Rỗng và gai độc. Phía Bắc có một cánh cổng bị rễ cổ phong ấn chặt...",
                    "Có lẽ những Mảnh Tinh Thể Nhựa Sống ẩn trong các lối rẽ quanh đây sẽ phá được phong ấn này để tìm tới Trái Tim Khu Rừng."
                },
                onClosed = () =>
                {
                    Chapter2QuestDriver.Instance.SyncRetroactiveProgress();
                }
            });
        }

        private static void SpawnSwordResonanceVfx(Vector3 originPos, Vector2 dir)
        {
            GameObject host = new GameObject("VFX_SwordResonance_Map2A");
            host.transform.position = originPos;

            // Temporary pulsing emerald Light2D flash on Aren's sword
            Light2D flashLight = host.AddComponent<Light2D>();
            flashLight.lightType = Light2D.LightType.Point;
            flashLight.color = new Color(0.32f, 0.98f, 0.74f, 1f);
            flashLight.intensity = 1.65f;
            flashLight.pointLightInnerRadius = 0.4f;
            flashLight.pointLightOuterRadius = 4.6f;

            // 1) Radial resonance ring particles
            ParticleSystem ringPs = host.AddComponent<ParticleSystem>();
            ParticleSystemRenderer ringR = host.GetComponent<ParticleSystemRenderer>();
            if (ringR != null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) ringR.sharedMaterial = new Material(sh);
                ringR.sortingLayerName = "AtmosphereFX";
                ringR.sortingOrder = 15;
            }
            ringPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rm = ringPs.main;
            rm.loop = false;
            rm.duration = 1.6f;
            rm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            rm.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
            rm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            rm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.34f, 1.0f, 0.76f, 0.96f),
                new Color(0.76f, 0.98f, 1.0f, 0.90f));
            rm.simulationSpace = ParticleSystemSimulationSpace.World;

            var rem = ringPs.emission;
            rem.rateOverTime = 0f;
            rem.SetBursts(new[] { new ParticleSystem.Burst(0f, 26), new ParticleSystem.Burst(0.35f, 16) });

            var rsh = ringPs.shape;
            rsh.enabled = true;
            rsh.shapeType = ParticleSystemShapeType.Circle;
            rsh.radius = 0.28f;

            var rvel = ringPs.velocityOverLifetime;
            rvel.enabled = true;
            rvel.space = ParticleSystemSimulationSpace.World;
            rvel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            rvel.y = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            rvel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            rvel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
            ringPs.Play();

            // 2) Directional spirit-wisp stream pointing toward the Forest Core!
            GameObject streamObj = new GameObject("PS_CoreDirectionStream");
            streamObj.transform.SetParent(host.transform, false);
            ParticleSystem streamPs = streamObj.AddComponent<ParticleSystem>();
            ParticleSystemRenderer streamR = streamObj.GetComponent<ParticleSystemRenderer>();
            if (streamR != null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) streamR.sharedMaterial = new Material(sh);
                streamR.sortingLayerName = "AtmosphereFX";
                streamR.sortingOrder = 16;
            }
            streamPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = streamPs.main;
            sm.loop = false;
            sm.duration = 2.0f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.40f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
            sm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.42f, 1.0f, 0.78f, 0.95f),
                new Color(0.90f, 1.0f, 0.95f, 0.88f));
            sm.simulationSpace = ParticleSystemSimulationSpace.World;

            var sem = streamPs.emission;
            sem.rateOverTime = 18f;

            var svel = streamPs.velocityOverLifetime;
            svel.enabled = true;
            svel.space = ParticleSystemSimulationSpace.World;
            float vx = dir.x * 2.8f;
            float vy = dir.y * 2.8f;
            svel.x = new ParticleSystem.MinMaxCurve(vx - 0.35f, vx + 0.35f);
            svel.y = new ParticleSystem.MinMaxCurve(vy - 0.35f, vy + 0.35f);
            svel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            svel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
            streamPs.Play();

            host.AddComponent<OneShotLightFade>().Configure(flashLight, 2.2f);
            Destroy(host, 3.8f);
        }

        private sealed class OneShotLightFade : MonoBehaviour
        {
            private Light2D _light;
            private float _duration;
            private float _initialIntensity;
            private float _elapsed;

            public void Configure(Light2D light2D, float duration)
            {
                _light = light2D;
                _duration = Mathf.Max(0.2f, duration);
                _initialIntensity = light2D != null ? light2D.intensity : 0f;
            }

            private void Update()
            {
                if (_light == null) return;
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                _light.intensity = _initialIntensity * (1f - t) * (1f - t);
            }
        }
    }
}
