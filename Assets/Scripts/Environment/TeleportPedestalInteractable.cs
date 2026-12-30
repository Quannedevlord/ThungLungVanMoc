using System.Collections;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Tuong tac be dich chuyen trung tam Map 1C (Map1C_TempleGate) -> Map 1D (Map1D_BossArena).
    /// - Khong tu dong dich chuyen khi buoc len be; chi kich hoat khi nhan E.
    /// - Hien thi prompt [E] dong bo phong cach OnGUI cua SwordAltarInteractable.
    /// - Tang sang nhe rune/den/hat khi Aren dung tren be va chớp tim nhe truoc khi chuyen scene.
    /// </summary>
    [DisallowMultipleComponent]
    public class TeleportPedestalInteractable : MonoBehaviour, IPlayerInteractable
    {
        private static readonly int OccupiedBoostId = Shader.PropertyToID("_OccupiedBoost");

        [Header("Scene Transition")]
        public string targetSceneName = "Map1D_BossArena";
        public string targetSpawnMarker = "Spawn_FromMap1C";
        [SerializeField] private float teleportDelaySeconds = 0.28f;
        [SerializeField] private float spawnCooldownSeconds = 1.0f;
        [SerializeField] private string promptText = "[E] Kích hoạt Trận Đồ";

        [Header("Visual Feedback References")]
        public SpriteRenderer daisRenderer;
        public SpriteRenderer magicCircleRenderer;
        public SpriteRenderer shockwaveRenderer;
        public SpriteRenderer pillarBeamRenderer;
        public Animator portalVfxAnimator;
        public Light2D pedestalPointLight;
        public CorruptedAmbientParticlesFX ambientParticles;
        public AudioSource activationAudioSource;

        [Header("Light Tuning")]
        [SerializeField] private float idleLightIntensity = 0.68f;
        [SerializeField] private float occupiedLightIntensity = 0.88f;
        [SerializeField] private float burstLightIntensity = 1.35f;

        private bool _playerInRange;
        private bool _isTeleporting;
        private float _occupiedBlend;
        private float _interactReadyTime;
        private CircleCollider2D _triggerCollider;
        private MaterialPropertyBlock _mpb;
        private GUIStyle _promptStyle;
        private Texture2D _flashTex;
        private float _flashAlpha;

        private void Awake()
        {
            _triggerCollider = GetComponent<CircleCollider2D>();
            _interactReadyTime = Time.unscaledTime + spawnCooldownSeconds;
            _mpb = new MaterialPropertyBlock();
            _flashTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _flashTex.SetPixel(0, 0, new Color(0.68f, 0.24f, 0.92f, 1f));
            _flashTex.Apply();
        }

        private void OnEnable()
        {
            _interactReadyTime = Time.unscaledTime + spawnCooldownSeconds;
        }

        private void Start()
        {
            RefreshPlayerOverlap();
        }

        private void OnDestroy()
        {
            if (_flashTex != null)
            {
                Destroy(_flashTex);
                _flashTex = null;
            }
        }

        private void Update()
        {
            bool bossDone = PlayerProgressState.HasInstance && PlayerProgressState.Instance.BossMap1DDefeated;
            float target = (!bossDone && (_playerInRange || _isTeleporting)) ? 1f : 0f;
            _occupiedBlend = Mathf.MoveTowards(_occupiedBlend, target, Time.deltaTime * 3.8f);

            ApplyBoost(daisRenderer);
            ApplyBoost(magicCircleRenderer);
            ApplyBoost(shockwaveRenderer);
            ApplyBoost(pillarBeamRenderer);

            if (pedestalPointLight != null && !_isTeleporting)
            {
                if (bossDone)
                {
                    pedestalPointLight.color = Color.Lerp(pedestalPointLight.color, new Color(0.36f, 0.62f, 0.66f, 1f), Time.deltaTime * 2.5f);
                    pedestalPointLight.intensity = Mathf.Lerp(pedestalPointLight.intensity, 0.26f, Time.deltaTime * 2.5f);
                }
                else
                {
                    float targetIntensity = Mathf.Lerp(idleLightIntensity, occupiedLightIntensity, _occupiedBlend);
                    pedestalPointLight.intensity = Mathf.Lerp(pedestalPointLight.intensity, targetIntensity, Time.deltaTime * 4.5f);
                }
            }
        }

        private void ApplyBoost(SpriteRenderer sr)
        {
            if (sr == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            sr.GetPropertyBlock(_mpb);
            _mpb.SetFloat(OccupiedBoostId, _occupiedBlend);
            sr.SetPropertyBlock(_mpb);
        }

        public void ConfigureReferences(
            string sceneName,
            string spawnMarker,
            SpriteRenderer daisSr,
            SpriteRenderer magicCircleSr,
            SpriteRenderer shockwaveSr,
            SpriteRenderer pillarBeamSr,
            Animator vfxAnim,
            Light2D pointLight,
            CorruptedAmbientParticlesFX fxController)
        {
            targetSceneName = sceneName;
            targetSpawnMarker = spawnMarker;
            daisRenderer = daisSr;
            magicCircleRenderer = magicCircleSr;
            shockwaveRenderer = shockwaveSr;
            pillarBeamRenderer = pillarBeamSr;
            portalVfxAnimator = vfxAnim;
            pedestalPointLight = pointLight;
            ambientParticles = fxController;
        }

        public bool CanInteract(ArenPlayerController player) =>
            !_isTeleporting && !EscMenuHud.IsMenuOpen && !Map1CTempleGateController.IsPlayingCutscene &&
            !Map1CTempleGateController.IsAnyModalOpen && Time.unscaledTime >= _interactReadyTime && !string.IsNullOrEmpty(targetSceneName);

        public string GetInteractPrompt()
        {
            Map1CTempleGateController ctrl = Map1CTempleGateController.ActiveInstance;
            if (ctrl != null && !ctrl.AreAllSealsBroken)
            {
                return $"[Phong Ấn] Còn {ctrl.RemainingSealCount}/4 Ấn Tinh Thể";
            }
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.BossMap1DDefeated)
            {
                return "[E] Quan sát Trận Đồ";
            }
            if (ctrl != null && ctrl.AreAllSealsBroken)
            {
                return "[E] Khiêu chiến Hộ Vệ Cổ Điện";
            }
            return promptText;
        }

        public void RefreshPlayerOverlap()
        {
            if (_triggerCollider == null) _triggerCollider = GetComponent<CircleCollider2D>();
            if (_triggerCollider == null) return;
            Physics2D.SyncTransforms();

            float radius = _triggerCollider.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
            Vector2 center = (Vector2)transform.position + _triggerCollider.offset;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].GetComponentInParent<ArenPlayerController>() != null)
                {
                    found = true;
                    break;
                }
            }
            if (found != _playerInRange)
            {
                _playerInRange = found;
                if (ambientParticles != null) ambientParticles.SetPedestalOccupied(found);
                if (portalVfxAnimator != null && portalVfxAnimator.isActiveAndEnabled)
                {
                    string state = found ? "activating_vortex" : "dormant_pulse";
                    if (portalVfxAnimator.HasState(0, Animator.StringToHash(state)))
                        portalVfxAnimator.Play(state, 0, 0f);
                }
            }
        }

        public void Interact(ArenPlayerController player)
        {
            if (_isTeleporting || EscMenuHud.IsMenuOpen || Map1CTempleGateController.IsPlayingCutscene ||
                Map1CTempleGateController.IsAnyModalOpen || Time.unscaledTime < _interactReadyTime || string.IsNullOrEmpty(targetSceneName)) return;

            Map1CTempleGateController ctrl = Map1CTempleGateController.ActiveInstance;
            if (ctrl != null && !ctrl.AreAllSealsBroken)
            {
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast($"Phong ấn còn {ctrl.RemainingSealCount}/4 Ấn Tinh Thể — hãy phá đủ 4 ấn quanh hai hồ xanh và rừng phía Bắc!", 3.2f);
                return;
            }

            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.BossMap1DDefeated)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);
                EscMenuHud.ShowToast("Trận Đồ đã lắng dịu — Hộ Vệ Cổ Điện đã yên nghỉ. Hãy tiến lên Cổng Đền phía Bắc.", 4.2f);
                return;
            }

            // Pre-Boss Low-HP Confirmation Prompt (HP < 85%)
            PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
            if (ctrl != null && stats != null && stats.MaxHP > 0 && ((float)stats.CurrentHp / stats.MaxHP) < 0.85f)
            {
                ctrl.ShowLowHpPreBossConfirm(stats.CurrentHp, stats.MaxHP,
                    onEnterNow: () =>
                    {
                        _interactReadyTime = Time.unscaledTime + 1.0f;
                        StartCoroutine(ActivateAndLoadRoutine());
                    },
                    onPrepareMore: () =>
                    {
                        _interactReadyTime = Time.unscaledTime + 1.0f;
                    });
                return;
            }

            StartCoroutine(ActivateAndLoadRoutine());
        }

        private IEnumerator ActivateAndLoadRoutine()
        {
            _isTeleporting = true;
            _playerInRange = false;

            if (ambientParticles != null)
            {
                ambientParticles.SetPedestalOccupied(true);
            }

            if (portalVfxAnimator != null && portalVfxAnimator.isActiveAndEnabled)
            {
                if (portalVfxAnimator.HasState(0, Animator.StringToHash("teleport_burst")))
                {
                    portalVfxAnimator.Play("teleport_burst", 0, 0f);
                }
            }

            if (activationAudioSource != null && activationAudioSource.clip != null)
            {
                activationAudioSource.PlayOneShot(activationAudioSource.clip);
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.08f, teleportDelaySeconds);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                _flashAlpha = Mathf.SmoothStep(0f, 0.55f, t);
                if (pedestalPointLight != null)
                {
                    pedestalPointLight.intensity = Mathf.Lerp(occupiedLightIntensity, burstLightIntensity, t);
                }
                yield return null;
            }

            Map1CReturnSpawnAnchor.MarkEnteringMap1D();
            PlayerProgressState.Instance.PendingSpawnMarker = targetSpawnMarker;
            SceneManager.LoadScene(targetSceneName);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isTeleporting) return;
            if (other.GetComponentInParent<ArenPlayerController>() == null) return;

            _playerInRange = true;
            if (ambientParticles != null) ambientParticles.SetPedestalOccupied(true);

            if (portalVfxAnimator != null && portalVfxAnimator.isActiveAndEnabled)
            {
                if (portalVfxAnimator.HasState(0, Animator.StringToHash("activating_vortex")))
                {
                    portalVfxAnimator.Play("activating_vortex", 0, 0f);
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_isTeleporting) return;
            if (other.GetComponentInParent<ArenPlayerController>() == null) return;

            _playerInRange = false;
            if (ambientParticles != null) ambientParticles.SetPedestalOccupied(false);

            if (portalVfxAnimator != null && portalVfxAnimator.isActiveAndEnabled)
            {
                if (portalVfxAnimator.HasState(0, Animator.StringToHash("dormant_pulse")))
                {
                    portalVfxAnimator.Play("dormant_pulse", 0, 0f);
                }
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;

            if (_flashAlpha > 0.005f && _flashTex != null)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, _flashAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _flashTex);
                GUI.color = prev;
            }

            if (!_playerInRange || _isTeleporting || EscMenuHud.IsMenuOpen ||
                Map1CTempleGateController.IsPlayingCutscene || Map1CTempleGateController.IsAnyModalOpen) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = ThungLungVanMoc.Systems.GameFontProvider.UiBoldFont,
                    fontSize = 17,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.96f, 0.78f, 1f);
            }

            float w = 340f;
            float h = 34f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, h), GetInteractPrompt(), _promptStyle);
        }
    }
}
