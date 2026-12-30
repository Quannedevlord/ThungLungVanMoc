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
    /// Reusable Chapter 2 Forest Seal Gate ("Cổng Phong Ấn Rễ Cổ / Sương Rỗng").
    /// - Physically blocks passage with solidBlockingCollider until required LivingSapCrystals are collected.
    /// - Automatically dissolves with emerald/violet shatter VFX + SFX when enough crystals are gathered,
    ///   and also supports [E] interaction via 100% UGUI Chapter2InteractPromptHud (zero OnGUI).
    /// - Persists opened state across 4-slot JSON v3 Save/Load.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ForestSealGate : MonoBehaviour, IPlayerInteractable
    {
        private static readonly List<ForestSealGate> ActiveGates = new List<ForestSealGate>();

        [Header("Seal Requirements")]
        [SerializeField] private string sealGateId = Chapter2Constants.SealGate2ATo2B;
        [SerializeField] private string crystalIdPrefix = Chapter2Constants.CrystalPrefix2A;
        [SerializeField] private int requiredCrystalCount = Chapter2Constants.RequiredCrystals2A;
        [SerializeField] private string requiredStoryFlag = "";
        [SerializeField] private string storyFlagLockedPrompt = "[Phong Ấn Rễ Cổ] Hãy giải cứu Người Gác Rừng trước khi tiến tiếp";
        [SerializeField] private string storyFlagLockedToast = "Phong ấn này chỉ tan biến sau khi bạn giải cứu Người Gác Rừng khỏi Kén Sương Rỗng!";
        [SerializeField] private bool autoOpenWhenSatisfied = true;
        [SerializeField] private float interactRadius = 2.65f;

        [Header("Colliders & Visual References")]
        [SerializeField] private BoxCollider2D solidBlockingCollider;
        [SerializeField] private CircleCollider2D interactTriggerCollider;
        [SerializeField] private SpriteRenderer archFrameRenderer;
        [SerializeField] private SpriteRenderer rootBarrierRenderer;
        [SerializeField] private SpriteRenderer sealRuneRenderer;
        [SerializeField] private SpriteRenderer innerRuneRenderer;
        [SerializeField] private SpriteRenderer voidMistRenderer;
        [SerializeField] private Light2D sealLight;
        [SerializeField] private ParticleSystem ambientSealParticles;

        private bool _isOpened;
        private bool _isDissolving;
        private float _dissolveElapsed;
        private float _animTime;
        private bool _playerInRange;
        private float _lastLockedToastTime = -10f;

        private const float DissolveDuration = 1.15f;

        public string SealGateId => sealGateId;
        public bool IsOpened => _isOpened;
        public int RequiredCrystalCount => requiredCrystalCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveGates.Clear();
        }

        public static void NotifyCrystalProgressChanged()
        {
            for (int i = ActiveGates.Count - 1; i >= 0; i--)
            {
                ForestSealGate gate = ActiveGates[i];
                if (gate == null)
                {
                    ActiveGates.RemoveAt(i);
                    continue;
                }
                gate.EvaluateCrystalUnlock(immediate: false);
            }
        }

        public void Configure(string gateId, string prefix, int requiredCount, bool autoOpen = true)
        {
            if (!string.IsNullOrEmpty(gateId)) sealGateId = gateId;
            if (!string.IsNullOrEmpty(prefix)) crystalIdPrefix = prefix;
            requiredCrystalCount = Mathf.Max(1, requiredCount);
            requiredStoryFlag = "";
            autoOpenWhenSatisfied = autoOpen;
        }

        public void ConfigureStoryFlagUnlock(string gateId, string storyFlag, string lockedPrompt, string lockedToast, bool autoOpen = true)
        {
            if (!string.IsNullOrEmpty(gateId)) sealGateId = gateId;
            requiredStoryFlag = storyFlag ?? "";
            if (!string.IsNullOrEmpty(lockedPrompt)) storyFlagLockedPrompt = lockedPrompt;
            if (!string.IsNullOrEmpty(lockedToast)) storyFlagLockedToast = lockedToast;
            autoOpenWhenSatisfied = autoOpen;
        }

        private bool IsRequirementSatisfied()
        {
            if (!string.IsNullOrEmpty(requiredStoryFlag))
            {
                return PlayerProgressState.HasInstance && PlayerProgressState.Instance.HasStoryFlag(requiredStoryFlag);
            }
            return GetCollectedCount() >= requiredCrystalCount;
        }

        public void ConfigureReferences(
            BoxCollider2D solidCol,
            CircleCollider2D triggerCol,
            SpriteRenderer archSr,
            SpriteRenderer rootsSr,
            SpriteRenderer runeSr,
            SpriteRenderer mistSr,
            Light2D light2D,
            ParticleSystem ambientPs,
            SpriteRenderer innerRuneSr = null)
        {
            solidBlockingCollider = solidCol;
            interactTriggerCollider = triggerCol;
            archFrameRenderer = archSr;
            rootBarrierRenderer = rootsSr;
            sealRuneRenderer = runeSr;
            innerRuneRenderer = innerRuneSr;
            voidMistRenderer = mistSr;
            sealLight = light2D;
            ambientSealParticles = ambientPs;
        }

        private void Awake()
        {
            if (interactTriggerCollider == null)
            {
                interactTriggerCollider = GetComponent<CircleCollider2D>();
                if (interactTriggerCollider == null) interactTriggerCollider = gameObject.AddComponent<CircleCollider2D>();
            }
            interactTriggerCollider.isTrigger = true;
            interactTriggerCollider.radius = interactRadius;

            if (solidBlockingCollider == null)
            {
                solidBlockingCollider = GetComponent<BoxCollider2D>();
            }
            ConfigureAmbientParticlesSafe();
        }

        private void OnEnable()
        {
            if (!ActiveGates.Contains(this)) ActiveGates.Add(this);
        }

        private void OnDisable()
        {
            ActiveGates.Remove(this);
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void OnDestroy()
        {
            ActiveGates.Remove(this);
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;

            bool persistedOpen = PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsSealGateOpened(sealGateId);
            if (persistedOpen)
            {
                ApplyOpenedStateImmediate();
                return;
            }

            if (autoOpenWhenSatisfied && IsRequirementSatisfied())
            {
                BeginUnsealSequence(silentSave: false);
            }
            else
            {
                ApplyLockedStateImmediate();
            }
        }

        private int GetCollectedCount()
        {
            if (!PlayerProgressState.HasInstance) return 0;
            return PlayerProgressState.Instance.CountCollectedCrystals(crystalIdPrefix);
        }

        public void EvaluateCrystalUnlock(bool immediate)
        {
            if (_isOpened || _isDissolving) return;
            if (!autoOpenWhenSatisfied) return;
            if (!IsRequirementSatisfied()) return;

            if (immediate)
            {
                PlayerProgressState.Instance.MarkSealGateOpened(sealGateId);
                ApplyOpenedStateImmediate();
            }
            else
            {
                BeginUnsealSequence(silentSave: false);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float dt = Time.deltaTime;
            _animTime += dt;

            if (_isDissolving)
            {
                _dissolveElapsed += dt;
                float t = Mathf.Clamp01(_dissolveElapsed / DissolveDuration);
                float inv = 1f - t;

                if (rootBarrierRenderer != null)
                {
                    Color c = rootBarrierRenderer.color;
                    c.a = inv;
                    rootBarrierRenderer.color = c;
                    rootBarrierRenderer.transform.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.18f, 0.86f, 1f), t);
                }
                if (voidMistRenderer != null)
                {
                    Color c = voidMistRenderer.color;
                    c.a = 0.72f * inv;
                    voidMistRenderer.color = c;
                }
                if (sealRuneRenderer != null)
                {
                    sealRuneRenderer.transform.Rotate(0f, 0f, 165f * dt);
                    float expand = Mathf.Lerp(1f, 1.75f, t);
                    sealRuneRenderer.transform.localScale = new Vector3(expand, expand, 1f);
                    sealRuneRenderer.color = Color.Lerp(
                        new Color(0.36f, 1.0f, 0.72f, 0.92f),
                        new Color(0.84f, 1.0f, 0.95f, 0f),
                        t);
                }
                if (innerRuneRenderer != null)
                {
                    innerRuneRenderer.transform.Rotate(0f, 0f, -220f * dt);
                    float expand = Mathf.Lerp(0.75f, 1.45f, t);
                    innerRuneRenderer.transform.localScale = new Vector3(expand, expand, 1f);
                    innerRuneRenderer.color = new Color(0.84f, 1.0f, 0.95f, inv * 0.9f);
                }
                if (sealLight != null)
                {
                    sealLight.color = Color.Lerp(new Color(0.70f, 0.32f, 0.96f, 1f), new Color(0.35f, 0.96f, 0.72f, 1f), t);
                    sealLight.intensity = Mathf.Lerp(1.65f, 0.45f, t);
                }

                if (t >= 1f)
                {
                    _isDissolving = false;
                    ApplyOpenedStateImmediate();
                }
                return;
            }

            if (_isOpened)
            {
                if (sealLight != null)
                {
                    sealLight.intensity = 0.42f + 0.12f * Mathf.Sin(_animTime * 2.2f);
                }
                return;
            }

            // Locked pulsing Void/Root seal animation (counter-rotating dual runes + living root breath!)
            float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * 2.7f);
            if (sealRuneRenderer != null)
            {
                sealRuneRenderer.transform.Rotate(0f, 0f, -24f * dt);
                Color c = sealRuneRenderer.color;
                c.a = 0.62f + 0.30f * pulse;
                sealRuneRenderer.color = c;
            }
            if (innerRuneRenderer != null)
            {
                innerRuneRenderer.transform.Rotate(0f, 0f, 44f * dt);
                Color c = innerRuneRenderer.color;
                c.a = 0.45f + 0.35f * (1f - pulse);
                innerRuneRenderer.color = c;
            }
            if (rootBarrierRenderer != null)
            {
                float rPulse = 1.0f + 0.018f * pulse;
                rootBarrierRenderer.transform.localScale = new Vector3(rPulse, rPulse, 1f);
            }
            if (voidMistRenderer != null)
            {
                Color c = voidMistRenderer.color;
                c.a = 0.46f + 0.24f * pulse;
                voidMistRenderer.color = c;
            }
            if (sealLight != null)
            {
                sealLight.intensity = 0.65f + 0.28f * pulse;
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
                    bool ready = IsRequirementSatisfied();
                    Color accent = ready
                        ? new Color(0.34f, 0.98f, 0.70f, 1f)
                        : new Color(0.84f, 0.42f, 0.96f, 1f);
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
            if (_isOpened || _isDissolving) return;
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
            if (_isOpened || _isDissolving || player == null || player.IsDead) return false;
            if (EscMenuHud.IsMenuOpen || DialogueBoxHud.IsDialogueOpen || SaveSlotMenuHud.IsMenuOpen
                || SwordPullCutsceneController.IsPlaying || IntroCutsceneController.IsPlaying || BossCutsceneHud.IsPlaying)
                return false;
            return true;
        }

        public string GetInteractPrompt()
        {
            if (IsRequirementSatisfied())
                return "[E] Phá Phong Ấn Rễ Cổ";
            if (!string.IsNullOrEmpty(requiredStoryFlag))
                return storyFlagLockedPrompt;
            int have = GetCollectedCount();
            return $"[Phong Ấn Rễ Cổ] Cần Tinh Thể Nhựa Sống ({have}/{requiredCrystalCount})";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;

            if (!IsRequirementSatisfied())
            {
                if (Time.unscaledTime - _lastLockedToastTime >= 2.0f)
                {
                    _lastLockedToastTime = Time.unscaledTime;
                    string msg = !string.IsNullOrEmpty(requiredStoryFlag)
                        ? storyFlagLockedToast
                        : $"Cổng bị rễ Sương Rỗng phong ấn! Cần thêm {requiredCrystalCount - GetCollectedCount()} Tinh Thể Nhựa Sống ở các lối rẽ.";
                    EscMenuHud.ShowToast(msg, 3.0f);
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                }
                return;
            }

            BeginUnsealSequence(silentSave: false);
        }

        public void BeginUnsealSequence(bool silentSave)
        {
            if (_isOpened || _isDissolving) return;

            _isOpened = true;
            _isDissolving = true;
            _dissolveElapsed = 0f;
            _playerInRange = false;
            Chapter2InteractPromptHud.HidePrompt(this);

            if (solidBlockingCollider != null) solidBlockingCollider.enabled = false;
            if (interactTriggerCollider != null) interactTriggerCollider.enabled = false;

            PlayerProgressState.Instance.MarkSealGateOpened(sealGateId);
            Chapter2QuestDriver.NotifySealGateOpened(sealGateId);

            GameAudioManager.Instance?.PlayAltarSwordPull();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Teleport);
            SpawnUnsealShatterVfx(transform.position + new Vector3(0f, 0.7f, 0f));

            if (CombatFeelManager.HasInstance)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.08f, 0.18f);
            }

            if (!silentSave)
            {
                GameSaveSystem.SaveCurrentProgress();
            }
        }

        private void ApplyLockedStateImmediate()
        {
            _isOpened = false;
            _isDissolving = false;
            if (solidBlockingCollider != null) solidBlockingCollider.enabled = true;
            if (interactTriggerCollider != null) interactTriggerCollider.enabled = true;
            if (rootBarrierRenderer != null)
            {
                rootBarrierRenderer.enabled = true;
                rootBarrierRenderer.color = new Color(0.56f, 0.42f, 0.68f, 1f);
            }
            if (sealRuneRenderer != null)
            {
                sealRuneRenderer.enabled = true;
                sealRuneRenderer.color = new Color(0.76f, 0.36f, 0.96f, 0.86f);
            }
            if (innerRuneRenderer != null)
            {
                innerRuneRenderer.enabled = true;
                innerRuneRenderer.color = new Color(0.45f, 0.96f, 0.80f, 0.72f);
            }
            if (voidMistRenderer != null)
            {
                voidMistRenderer.enabled = true;
                voidMistRenderer.color = new Color(0.42f, 0.24f, 0.56f, 0.65f);
            }
            if (sealLight != null)
            {
                sealLight.enabled = true;
                sealLight.color = new Color(0.72f, 0.32f, 0.96f, 1f);
                sealLight.intensity = 0.78f;
            }
            if (ambientSealParticles != null && Application.isPlaying && !ambientSealParticles.isPlaying)
            {
                ambientSealParticles.Play();
            }
        }

        private void ApplyOpenedStateImmediate()
        {
            _isOpened = true;
            _isDissolving = false;
            if (solidBlockingCollider != null) solidBlockingCollider.enabled = false;
            if (interactTriggerCollider != null) interactTriggerCollider.enabled = false;
            if (rootBarrierRenderer != null) rootBarrierRenderer.enabled = false;
            if (sealRuneRenderer != null) sealRuneRenderer.enabled = false;
            if (innerRuneRenderer != null) innerRuneRenderer.enabled = false;
            if (voidMistRenderer != null) voidMistRenderer.enabled = false;
            if (sealLight != null)
            {
                sealLight.enabled = true;
                sealLight.color = new Color(0.36f, 0.96f, 0.72f, 1f);
                sealLight.intensity = 0.46f;
            }
            if (ambientSealParticles != null)
            {
                ambientSealParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            Chapter2InteractPromptHud.HidePrompt(this);
        }

        private void ConfigureAmbientParticlesSafe()
        {
            if (ambientSealParticles == null) return;
            var main = ambientSealParticles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 0.34f, 0.96f, 0.82f),
                new Color(0.34f, 0.86f, 0.58f, 0.72f));

            var em = ambientSealParticles.emission;
            em.rateOverTime = 8f;

            var shape = ambientSealParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, 1.2f, 0.1f);

            // Strictly TwoConstants on all 9 VelocityOverLifetime axes
            var vel = ambientSealParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.16f, 0.16f);
            vel.y = new ParticleSystem.MinMaxCurve(0.24f, 0.58f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        private static void SpawnUnsealShatterVfx(Vector3 worldPos)
        {
            GameObject go = new GameObject("VFX_ForestSealUnsealBurst");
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
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.19f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.34f, 1.0f, 0.72f, 0.96f),
                new Color(0.80f, 0.44f, 1.0f, 0.92f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 36), new ParticleSystem.Burst(0.24f, 20) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.0f, 1.1f, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
            vel.y = new ParticleSystem.MinMaxCurve(0.45f, 1.25f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);

            ps.Play();
            Destroy(go, 1.8f);
        }
    }
}
