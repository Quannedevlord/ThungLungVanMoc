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
    /// Map 2B ("Rừng Sâu Thì Thầm") Void Anchor Root ("Rễ Neo Sương Rỗng"):
    /// - 3 corrupted anchor spires spread across the West Spore Marsh, East Priest Ruins, and NW Twisted Hollow
    ///   channel a pulsing dark-violet Void Tether toward the central Forest Keeper's Void Cocoon.
    /// - Aren severs each anchor via [E] with the Ancient Sword's resonance, cleaving the spire into a sprouting emerald stump,
    ///   triggering VFX/SFX, saving to JSON v3 StoryFlags, and weakening the central prison!
    /// - 100% UGUI (Chapter2InteractPromptHud), zero OnGUI, zero runtime AddComponent&lt;Light2D&gt;(), all 9 particle axes TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VoidAnchorRoot : MonoBehaviour, IPlayerInteractable
    {
        [Header("Identity & Linking")]
        [SerializeField] private string anchorFlagId = Chapter2Constants.Anchor2BWest;
        [SerializeField] private string displayName = "Rễ Neo Sương Rỗng";
        [SerializeField] private Vector3 cocoonTargetWorldPos = new Vector3(0.5f, 8.2f, 0f);
        [SerializeField] private float interactRadius = 2.05f;

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer rootRenderer;
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite severedSprite;
        [SerializeField] private Light2D anchorLight;
        [SerializeField] private ParticleSystem ambientParticles;
        [SerializeField] private LineRenderer tetherLine;

        private bool _isSevered;
        private bool _playerInRange;
        private float _animTime;
        private CircleCollider2D _trigger;

        public string AnchorFlagId => anchorFlagId;
        public bool IsSevered => _isSevered;

        public void Configure(string flagId, string label, Vector3 cocoonPos, float radius = 2.05f)
        {
            if (!string.IsNullOrEmpty(flagId)) anchorFlagId = flagId;
            if (!string.IsNullOrEmpty(label)) displayName = label;
            cocoonTargetWorldPos = cocoonPos;
            interactRadius = Mathf.Max(1.3f, radius);
        }

        public void ConfigureVisuals(
            SpriteRenderer sr,
            Sprite intact,
            Sprite severed,
            Light2D light2D,
            ParticleSystem ps,
            LineRenderer line)
        {
            rootRenderer = sr;
            intactSprite = intact;
            severedSprite = severed;
            anchorLight = light2D;
            ambientParticles = ps;
            tetherLine = line;
        }

        private void Awake()
        {
            _trigger = GetComponent<CircleCollider2D>();
            if (_trigger == null) _trigger = gameObject.AddComponent<CircleCollider2D>();
            _trigger.isTrigger = true;
            _trigger.radius = interactRadius;
            ConfigureAmbientParticlesSafe();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            _animTime = Random.Range(0f, 6.28f);

            bool alreadySevered = PlayerProgressState.HasInstance
                && (PlayerProgressState.Instance.HasStoryFlag(anchorFlagId)
                    || PlayerProgressState.Instance.HasStoryFlag(Chapter2Constants.StoryFlagRangerRescued2B));

            if (alreadySevered)
            {
                ApplySeveredVisualImmediate();
            }
            else
            {
                ApplyIntactVisualImmediate();
            }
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

        private void Update()
        {
            if (!Application.isPlaying) return;
            _animTime += Time.deltaTime;

            if (_isSevered)
            {
                if (anchorLight != null)
                {
                    anchorLight.intensity = 0.34f + 0.08f * Mathf.Sin(_animTime * 2.1f);
                }
                return;
            }

            // Pulsing dark-violet Void Heart glow & undulating energy tether pointing toward central Cocoon
            float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * 3.1f);
            if (anchorLight != null)
            {
                anchorLight.intensity = 0.72f + 0.32f * pulse;
            }
            if (rootRenderer != null)
            {
                float s = 1.0f + 0.025f * pulse;
                rootRenderer.transform.localScale = new Vector3(s, s, 1f);
            }
            UpdateTetherBeam(pulse);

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
                    Chapter2InteractPromptHud.ShowPrompt(this, GetInteractPrompt(), new Color(0.84f, 0.44f, 1.0f, 1f));
                }
                else
                {
                    Chapter2InteractPromptHud.HidePrompt(this);
                }
            }
        }

        private void UpdateTetherBeam(float pulse)
        {
            if (tetherLine == null || !tetherLine.enabled) return;
            Vector3 start = transform.position + new Vector3(0f, 1.08f, 0f);
            Vector3 end = cocoonTargetWorldPos;
            Vector3 dir = end - start;
            float dist = dir.magnitude;
            if (dist < 0.2f) return;

            // Show a readable pulsing directional void filament (capped 5.5u pointing straight toward the central cocoon)
            Vector3 visualEnd = start + dir.normalized * Mathf.Min(dist, 5.5f);
            const int segs = 10;
            if (tetherLine.positionCount != segs) tetherLine.positionCount = segs;

            Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float wave = Mathf.Sin(t * 9f - _animTime * 4.5f) * 0.14f * Mathf.Sin(t * Mathf.PI);
                tetherLine.SetPosition(i, Vector3.Lerp(start, visualEnd, t) + perp * wave);
            }

            Color cStart = new Color(0.76f, 0.36f, 1.0f, 0.55f + 0.25f * pulse);
            Color cEnd = new Color(0.54f, 0.20f, 0.88f, 0.0f);
            tetherLine.startColor = cStart;
            tetherLine.endColor = cEnd;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isSevered) return;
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
            if (_isSevered || player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying)
                return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            return $"[E] Chém đứt {displayName}";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            SeverRoot();
        }

        public void SeverRoot()
        {
            if (_isSevered) return;
            _isSevered = true;
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);

            ApplySeveredVisualImmediate();
            SpawnSeverBurstVfx(transform.position + new Vector3(0f, 0.85f, 0f));

            GameAudioManager.Instance?.PlayCombatHit(true);
            GameAudioManager.Instance?.PlaySlash(2);

            if (CombatFeelManager.HasInstance)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.08f, 0.14f);
            }

            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.AddExp(35);
            }

            Chapter2QuestDriver.NotifyAnchorRootSevered(anchorFlagId);
            ForestKeeperRescueEncounter.NotifyAnyAnchorChanged();
            GameSaveSystem.SaveCurrentProgress();
        }

        private void ApplyIntactVisualImmediate()
        {
            _isSevered = false;
            if (rootRenderer != null && intactSprite != null) rootRenderer.sprite = intactSprite;
            if (anchorLight != null)
            {
                anchorLight.enabled = true;
                anchorLight.color = new Color(0.74f, 0.34f, 0.98f, 1f);
                anchorLight.intensity = 0.85f;
            }
            if (tetherLine != null) tetherLine.enabled = true;
            if (ambientParticles != null && Application.isPlaying && !ambientParticles.isPlaying)
                ambientParticles.Play();
        }

        private void ApplySeveredVisualImmediate()
        {
            _isSevered = true;
            if (rootRenderer != null)
            {
                if (severedSprite != null) rootRenderer.sprite = severedSprite;
                rootRenderer.transform.localScale = Vector3.one;
            }
            if (anchorLight != null)
            {
                anchorLight.enabled = true;
                anchorLight.color = new Color(0.36f, 0.96f, 0.72f, 1f);
                anchorLight.intensity = 0.36f;
            }
            if (tetherLine != null) tetherLine.enabled = false;
            if (ambientParticles != null)
                ambientParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_trigger != null) _trigger.enabled = false;
        }

        private void ConfigureAmbientParticlesSafe()
        {
            if (ambientParticles == null) return;
            var main = ambientParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.78f, 0.38f, 1.0f, 0.88f),
                new Color(0.46f, 0.20f, 0.74f, 0.72f));

            var em = ambientParticles.emission;
            em.rateOverTime = 7f;

            var shape = ambientParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;

            var vel = ambientParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.14f, 0.14f);
            vel.y = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void SpawnSeverBurstVfx(Vector3 worldPos)
        {
            GameObject go = new GameObject("VFX_VoidAnchorSeverBurst");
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
            main.duration = 0.9f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.88f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.17f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.82f, 0.42f, 1.0f, 0.96f),
                new Color(0.36f, 0.98f, 0.74f, 0.96f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.45f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(0.42f, 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            ps.Play();
            Destroy(go, 1.4f);
        }
    }
}
