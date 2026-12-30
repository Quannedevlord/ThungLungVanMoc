using ThungLungVanMoc.Player;
using ThungLungVanMoc.Systems;
using ThungLungVanMoc.Systems.Boss;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Reusable Chapter 2 collectible ("Mảnh Tinh Thể Nhựa Sống").
    /// - Glows softly in emerald-cyan with gentle vertical bobbing &amp; rising sap particles.
    /// - Interacted via [E] using 100% UGUI Chapter2InteractPromptHud (zero OnGUI).
    /// - Persists in PlayerProgressState / JSON v3 Save, updates Quest progress, and notifies ForestSealGates.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class LivingSapCrystal : MonoBehaviour, IPlayerInteractable
    {
        [Header("Crystal Identity")]
        [SerializeField] private string crystalId = Chapter2Constants.Crystal2AWest;
        [SerializeField] private string displayName = "Tinh Thể Nhựa Sống";
        [SerializeField] private float interactRadius = 1.65f;
        [SerializeField] private string interactPrompt = "[E] Thu thập Tinh Thể Nhựa Sống";

        [Header("Visual References")]
        [SerializeField] private Transform visualBobRoot;
        [SerializeField] private SpriteRenderer crystalRenderer;
        [SerializeField] private SpriteRenderer glowHaloRenderer;
        [SerializeField] private Light2D pointLight;
        [SerializeField] private ParticleSystem ambientParticles;
        [SerializeField] private ParticleSystem orbitingFireflies;

        private CircleCollider2D _trigger;
        private Vector3 _visualBaseLocalPos;
        private bool _collected;
        private bool _playerInRange;
        private float _animTime;
        private float _baseLightIntensity = 0.78f;

        public string CrystalId => crystalId;
        public bool IsCollected => _collected;

        public void Configure(string id, string label = null, float radius = 1.65f)
        {
            if (!string.IsNullOrEmpty(id)) crystalId = id;
            if (!string.IsNullOrEmpty(label)) displayName = label;
            interactRadius = Mathf.Max(1.0f, radius);
            if (_trigger != null) _trigger.radius = interactRadius;
        }

        public void ConfigureVisuals(Transform bobRoot, SpriteRenderer crystalSr, SpriteRenderer haloSr, Light2D light2D, ParticleSystem particles, ParticleSystem fireflies = null)
        {
            visualBobRoot = bobRoot;
            crystalRenderer = crystalSr;
            glowHaloRenderer = haloSr;
            pointLight = light2D;
            ambientParticles = particles;
            orbitingFireflies = fireflies;
        }

        private void Awake()
        {
            _trigger = GetComponent<CircleCollider2D>();
            if (_trigger == null) _trigger = gameObject.AddComponent<CircleCollider2D>();
            _trigger.isTrigger = true;
            _trigger.radius = interactRadius;

            if (visualBobRoot != null) _visualBaseLocalPos = visualBobRoot.localPosition;
            if (pointLight != null) _baseLightIntensity = pointLight.intensity;
            _animTime = transform.position.x * 0.5f + transform.position.y * 0.35f;
            ConfigureAmbientParticlesSafe();
            ConfigureOrbitingFirefliesSafe();
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                SyncCollectedState();
            }
        }

        private void Start()
        {
            SyncCollectedState();
        }

        private void OnDisable()
        {
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void OnDestroy()
        {
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        public void SyncCollectedState()
        {
            bool hasCrystal = Application.isPlaying
                && PlayerProgressState.HasInstance
                && PlayerProgressState.Instance.HasCollectedCrystal(crystalId);

            _collected = hasCrystal;
            ApplyCollectedVisualState(_collected);
        }

        private void Update()
        {
            if (!Application.isPlaying || _collected) return;

            _animTime += Time.deltaTime;

            // Gentle emerald bob + rhythmic living sap heartbeat glow
            if (visualBobRoot != null)
            {
                float bobY = Mathf.Sin(_animTime * 2.4f) * 0.085f;
                visualBobRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, bobY, 0f);
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * 3.1f);
            if (pointLight != null)
            {
                pointLight.intensity = _baseLightIntensity * (0.82f + 0.32f * pulse);
            }
            if (glowHaloRenderer != null)
            {
                Color c = glowHaloRenderer.color;
                c.a = 0.34f + 0.24f * pulse;
                glowHaloRenderer.color = c;
                float s = 1.0f + 0.09f * pulse;
                glowHaloRenderer.transform.localScale = new Vector3(s, s, 1f);
            }

            // Distance guard in case player teleports away
            if (_playerInRange)
            {
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player == null || player.IsDead || Vector2.Distance(player.transform.position, transform.position) > interactRadius + 0.65f)
                {
                    _playerInRange = false;
                    Chapter2InteractPromptHud.HidePrompt(this);
                }
                else if (CanInteract(player))
                {
                    Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), new Color(0.32f, 0.96f, 0.68f, 1f));
                }
                else
                {
                    Chapter2InteractPromptHud.HidePrompt(this);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            ArenPlayerController player = other.GetComponent<ArenPlayerController>() ?? other.GetComponentInParent<ArenPlayerController>();
            if (player == null) return;
            _playerInRange = true;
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
            if (_collected || player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying)
                return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            return string.IsNullOrEmpty(interactPrompt) ? $"[E] Thu thập {displayName}" : interactPrompt;
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;

            _collected = true;
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);

            PlayerProgressState.Instance.MarkCrystalCollected(crystalId);
            ApplyCollectedVisualState(true);

            // Chime SFX + emerald sap burst VFX
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Upgrade);
            GameAudioManager.Instance?.PlaySwordDraw(0.42f);
            SpawnCollectBurstVfx(transform.position + new Vector3(0f, 0.35f, 0f));

            // Update Chapter 2 quest progress, notify all active seal gates, and persist
            Chapter2QuestDriver.NotifyCrystalCollected(crystalId);
            ForestSealGate.NotifyCrystalProgressChanged();
            GameSaveSystem.SaveCurrentProgress();
        }

        private void ApplyCollectedVisualState(bool collected)
        {
            if (_trigger != null) _trigger.enabled = !collected;
            if (crystalRenderer != null) crystalRenderer.enabled = !collected;
            if (glowHaloRenderer != null) glowHaloRenderer.enabled = !collected;
            if (pointLight != null) pointLight.enabled = !collected;

            if (ambientParticles != null)
            {
                if (collected) ambientParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else if (Application.isPlaying && !ambientParticles.isPlaying) ambientParticles.Play();
            }
            if (orbitingFireflies != null)
            {
                if (collected) orbitingFireflies.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else if (Application.isPlaying && !orbitingFireflies.isPlaying) orbitingFireflies.Play();
            }

            // Hide attached cast shadow cleanly once collected
            Transform shadowChild = transform.Find("_CastShadow");
            if (shadowChild != null) shadowChild.gameObject.SetActive(!collected);
            if (visualBobRoot != null)
            {
                Transform nestedShadow = visualBobRoot.Find("_CastShadow");
                if (nestedShadow != null) nestedShadow.gameObject.SetActive(!collected);
            }
        }

        private void ConfigureAmbientParticlesSafe()
        {
            if (ambientParticles == null) return;
            var main = ambientParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.35f, 0.98f, 0.72f, 0.90f),
                new Color(0.76f, 1.0f, 0.88f, 0.80f));

            var em = ambientParticles.emission;
            em.rateOverTime = 7.0f;

            var shape = ambientParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.38f;

            // Strictly TwoConstants on all 9 VelocityOverLifetime axes
            var vel = ambientParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private void ConfigureOrbitingFirefliesSafe()
        {
            if (orbitingFireflies == null) return;
            var main = orbitingFireflies.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.45f, 1.0f, 0.80f, 0.95f),
                new Color(0.84f, 1.0f, 0.64f, 0.90f));

            var em = orbitingFireflies.emission;
            em.rateOverTime = 4.5f;

            var shape = orbitingFireflies.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.65f;

            var vel = orbitingFireflies.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void SpawnCollectBurstVfx(Vector3 worldPos)
        {
            GameObject go = new GameObject("VFX_LivingSapCollectBurst");
            go.transform.position = worldPos;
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
            main.duration = 0.85f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.32f, 1.0f, 0.72f, 1f),
                new Color(0.84f, 1.0f, 0.92f, 0.95f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            ps.Play();
            Destroy(go, 1.15f);
        }
    }
}
