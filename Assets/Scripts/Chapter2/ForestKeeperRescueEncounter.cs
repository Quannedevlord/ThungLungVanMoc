using System.Collections.Generic;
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
    /// Map 2B ("Rừng Sâu Thì Thầm") centerpiece encounter: Rescuing the Forest Keeper ("Người Gác Rừng")
    /// trapped inside the Void Mist Cocoon ("Kén Sương Rỗng") at the Central Druid Sanctuary.
    /// - 0..2/3 Void Anchor Roots severed: pulsing violet Cocoon; [E] lets Aren hear the Keeper's muffled plea &amp; clues.
    /// - 3/3 Void Anchor Roots severed: Cocoon cracks with bright emerald light; [E] shatters the prison, frees the Keeper,
    ///   plays full story dialogue (Mira's trail toward Mirror Lake &amp; Root Seal lore), completes Quest Objective 3/5,
    ///   and unseals the North Gate to Map 2C!
    /// - Rescued: Keeper stands beside the shattered husk with 4-frame idle breathing animation, permanently talkable &amp; persisted in JSON v3.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ForestKeeperRescueEncounter : MonoBehaviour, IPlayerInteractable
    {
        private static readonly List<ForestKeeperRescueEncounter> ActiveEncounters = new List<ForestKeeperRescueEncounter>();

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer cocoonRenderer;
        [SerializeField] private Sprite cocoonSealedSprite;
        [SerializeField] private Sprite cocoonCrackedSprite;
        [SerializeField] private Sprite cocoonShatteredSprite;

        [SerializeField] private SpriteRenderer keeperRenderer;
        [SerializeField] private Sprite[] keeperIdleFrames;

        [SerializeField] private Light2D sanctuaryLight;
        [SerializeField] private ParticleSystem cocoonParticles;
        [SerializeField] private float interactRadius = 2.65f;

        private bool _isRescued;
        private bool _isReadyToFree;
        private bool _playerInRange;
        private float _animTime;
        private float _idleFrameTimer;
        private int _idleFrameIndex;
        private CircleCollider2D _trigger;

        public bool IsRescued => _isRescued;
        public bool IsReadyToFree => _isReadyToFree;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveEncounters.Clear();
        }

        public static void NotifyAnyAnchorChanged()
        {
            for (int i = ActiveEncounters.Count - 1; i >= 0; i--)
            {
                if (ActiveEncounters[i] == null)
                {
                    ActiveEncounters.RemoveAt(i);
                    continue;
                }
                ActiveEncounters[i].RefreshStateFromProgress();
            }
        }

        public void ConfigureVisuals(
            SpriteRenderer cocoonSr,
            Sprite sealedSp,
            Sprite crackedSp,
            Sprite shatteredSp,
            SpriteRenderer keeperSr,
            Sprite[] keeperFrames,
            Light2D light2D,
            ParticleSystem ps)
        {
            cocoonRenderer = cocoonSr;
            cocoonSealedSprite = sealedSp;
            cocoonCrackedSprite = crackedSp;
            cocoonShatteredSprite = shatteredSp;
            keeperRenderer = keeperSr;
            keeperIdleFrames = keeperFrames;
            sanctuaryLight = light2D;
            cocoonParticles = ps;
        }

        private void Awake()
        {
            _trigger = GetComponent<CircleCollider2D>();
            if (_trigger == null) _trigger = gameObject.AddComponent<CircleCollider2D>();
            _trigger.isTrigger = true;
            _trigger.radius = interactRadius;
            ConfigureParticlesSafe();
        }

        private void OnEnable()
        {
            if (!ActiveEncounters.Contains(this)) ActiveEncounters.Add(this);
        }

        private void OnDisable()
        {
            ActiveEncounters.Remove(this);
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void OnDestroy()
        {
            ActiveEncounters.Remove(this);
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            RefreshStateFromProgress();
        }

        public void RefreshStateFromProgress()
        {
            bool rescued = PlayerProgressState.HasInstance
                && PlayerProgressState.Instance.HasStoryFlag(Chapter2Constants.StoryFlagRangerRescued2B);

            if (rescued)
            {
                ApplyRescuedVisual();
                return;
            }

            int severed = Chapter2QuestDriver.CountSeveredAnchors2B();
            _isRescued = false;
            _isReadyToFree = severed >= Chapter2Constants.RequiredAnchors2B;

            if (cocoonRenderer != null)
            {
                cocoonRenderer.enabled = true;
                cocoonRenderer.sprite = _isReadyToFree && cocoonCrackedSprite != null
                    ? cocoonCrackedSprite
                    : cocoonSealedSprite;
            }
            if (keeperRenderer != null) keeperRenderer.enabled = false;

            if (sanctuaryLight != null)
            {
                sanctuaryLight.enabled = true;
                sanctuaryLight.color = _isReadyToFree
                    ? new Color(0.36f, 0.98f, 0.76f, 1f)
                    : new Color(0.72f, 0.34f, 0.98f, 1f);
                sanctuaryLight.intensity = _isReadyToFree ? 1.15f : 0.85f;
            }
            if (cocoonParticles != null && Application.isPlaying && !cocoonParticles.isPlaying)
                cocoonParticles.Play();
        }

        private void ApplyRescuedVisual()
        {
            _isRescued = true;
            _isReadyToFree = false;

            if (cocoonRenderer != null)
            {
                cocoonRenderer.enabled = true;
                if (cocoonShatteredSprite != null) cocoonRenderer.sprite = cocoonShatteredSprite;
                cocoonRenderer.transform.localScale = Vector3.one;
            }
            if (keeperRenderer != null)
            {
                keeperRenderer.enabled = true;
                if (keeperIdleFrames != null && keeperIdleFrames.Length > 0)
                    keeperRenderer.sprite = keeperIdleFrames[0];
            }
            if (sanctuaryLight != null)
            {
                sanctuaryLight.enabled = true;
                sanctuaryLight.color = new Color(0.42f, 0.98f, 0.78f, 1f);
                sanctuaryLight.intensity = 0.78f;
            }
            if (cocoonParticles != null)
                cocoonParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            _animTime += dt;

            if (_isRescued)
            {
                // 4-frame crisp pixel idle breathing animation for Người Gác Rừng
                if (keeperRenderer != null && keeperIdleFrames != null && keeperIdleFrames.Length > 1)
                {
                    _idleFrameTimer += dt;
                    if (_idleFrameTimer >= 0.24f)
                    {
                        _idleFrameTimer -= 0.24f;
                        _idleFrameIndex = (_idleFrameIndex + 1) % keeperIdleFrames.Length;
                        keeperRenderer.sprite = keeperIdleFrames[_idleFrameIndex];
                    }
                }
                if (sanctuaryLight != null)
                {
                    sanctuaryLight.intensity = 0.68f + 0.14f * Mathf.Sin(_animTime * 2.2f);
                }
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * (_isReadyToFree ? 4.8f : 2.6f));
                if (cocoonRenderer != null)
                {
                    float s = 1.0f + (_isReadyToFree ? 0.032f : 0.016f) * pulse;
                    cocoonRenderer.transform.localScale = new Vector3(s, s, 1f);
                }
                if (sanctuaryLight != null)
                {
                    sanctuaryLight.intensity = (_isReadyToFree ? 0.95f : 0.72f) + 0.34f * pulse;
                }
            }

            if (_playerInRange)
            {
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player == null || player.IsDead || Vector2.Distance(player.transform.position, transform.position) > interactRadius + 0.75f)
                {
                    _playerInRange = false;
                    Chapter2InteractPromptHud.HidePrompt(this);
                }
                else if (CanInteract(player))
                {
                    Color accent = (_isRescued || _isReadyToFree)
                        ? new Color(0.36f, 0.98f, 0.74f, 1f)
                        : new Color(0.84f, 0.44f, 1.0f, 1f);
                    Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), accent);
                }
                else
                {
                    Chapter2InteractPromptHud.HidePrompt(this);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player != null) _playerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        public bool CanInteract(ArenPlayerController player)
        {
            if (player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying)
                return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            if (_isRescued)
                return "[E] Trò chuyện với Người Gác Rừng";
            if (_isReadyToFree)
                return "[E] Phá vỡ Kén Sương Rỗng — Giải cứu Người Gác Rừng";
            int severed = Chapter2QuestDriver.CountSeveredAnchors2B();
            return $"[Kén Sương Rỗng] Chặt đứt 3 Rễ Neo Sương Rỗng ({severed}/{Chapter2Constants.RequiredAnchors2B})";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            Chapter2InteractPromptHud.HidePrompt(this);

            Sprite portrait = keeperIdleFrames != null && keeperIdleFrames.Length > 0 ? keeperIdleFrames[0] : null;

            if (_isRescued)
            {
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = "Người Gác Rừng",
                    speakerTitle = "Linh Mục Rừng Thì Thầm",
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Phong ấn rễ cổ phía Bắc đã mở ra lối vào Lõi Cổ Thụ (Map 2C). Hộ Vệ Cổ Thụ đang nổi điên vì Ấn Rễ bị Sương Rỗng bóp nghẹt.",
                        "Cẩn trọng trên hành lang rễ cổ phía trước — và nhớ lời ta: chị gái Mira của cậu đã vượt qua khu rừng này để tiến về Hồ Gương!"
                    }
                });
                return;
            }

            if (!_isReadyToFree)
            {
                int severed = Chapter2QuestDriver.CountSeveredAnchors2B();
                int remain = Mathf.Max(1, Chapter2Constants.RequiredAnchors2B - severed);
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = "Tiếng gọi trong Kén Sương",
                    speakerTitle = "Người Gác Rừng bị giam cầm",
                    portraitSprite = portrait,
                    lines = new[]
                    {
                        "Khụ... có ai ở ngoài đó không?! Sương Rỗng đã khóa ta trong kén kết tinh này bằng 3 Rễ Neo Sương Rỗng ăn sâu quanh rừng sâu!",
                        $"Hãy lần theo những tia sương tím tỏa về Đầm Bào Tử phía Tây, Phế Tích phía Đông và Hang Rễ Tây-Bắc... Chặt đứt nốt {remain} Rễ Neo để phá kén!"
                    }
                });
                return;
            }

            // LIBERATE THE FOREST KEEPER!
            PerformRescueLiberation(portrait);
        }

        public void PerformRescueLiberation(Sprite portrait = null)
        {
            if (_isRescued) return;
            if (portrait == null && keeperIdleFrames != null && keeperIdleFrames.Length > 0)
                portrait = keeperIdleFrames[0];

            ApplyRescuedVisual();
            SpawnLiberationShatterVfx(transform.position + new Vector3(0f, 0.9f, 0f));

            GameAudioManager.Instance?.PlayAltarSwordPull();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);

            if (CombatFeelManager.HasInstance)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.10f, 0.22f);
            }

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.AddExp(120);
            }

            // Update Quest Objective 3/5, mark story flag, unseal ForestSealGate_ToMap2C & persist JSON v3!
            Chapter2QuestDriver.NotifyRangerRescued();
            GameSaveSystem.SaveCurrentProgress();

            DialogueBoxHud.Show(new DialogueSession
            {
                speakerName = "Người Gác Rừng",
                speakerTitle = "Linh Mục Rừng Thì Thầm",
                portraitSprite = portrait,
                lines = new[]
                {
                    "Không thể tin nổi... Thanh Kiếm Cổ lại phát sáng thuần khiết trong tay một kiếm sĩ không mang chút ma lực nào! Cảm ơn cậu, chàng trai trẻ của Làng Mộc Khê.",
                    "Cậu đang tìm Mira — nữ pháp sư thiên tài mang cuốn nhật ký cổ? Cô ấy đã đi qua chính khu rừng này vài tuần trước!",
                    "Mira phát hiện Ấn Rễ dưới gốc Cổ Thụ đang bị Sương Rỗng bóp nghẹt từ chính Đại Phong Ấn, rồi cô vội vã tiến về phía Hồ Gương để soi tìm sự thật trong mặt nước ký ức.",
                    "Ta đã giải trừ phong ấn rễ phía Bắc dẫn vào Đường Vào Lõi Cổ Thụ (Map 2C). Xin hãy thanh tẩy Ấn Rễ và cứu lấy Hộ Vệ Cổ Thụ trước khi khu rừng lụi tàn!"
                }
            });
        }

        private void ConfigureParticlesSafe()
        {
            if (cocoonParticles == null) return;
            var main = cocoonParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.30f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.76f, 0.36f, 1.0f, 0.85f),
                new Color(0.36f, 0.96f, 0.78f, 0.78f));

            var em = cocoonParticles.emission;
            em.rateOverTime = 10f;

            var shape = cocoonParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.85f;

            var vel = cocoonParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
            vel.y = new ParticleSystem.MinMaxCurve(0.28f, 0.68f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void SpawnLiberationShatterVfx(Vector3 worldPos)
        {
            GameObject go = new GameObject("VFX_CocoonLiberationBurst");
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) r.sharedMaterial = new Material(sh);
                r.sortingLayerName = "AtmosphereFX";
                r.sortingOrder = 15;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = 1.3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.36f, 1.0f, 0.78f, 0.96f),
                new Color(0.84f, 0.44f, 1.0f, 0.94f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 44), new ParticleSystem.Burst(0.22f, 24) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.95f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.32f, 0.32f);
            vel.y = new ParticleSystem.MinMaxCurve(0.50f, 1.35f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            ps.Play();
            Destroy(go, 2.0f);
        }
    }
}
