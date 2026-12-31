using System.Collections;
using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Controls Map 2D ("Thánh Địa Cổ Thụ — Đấu Trường Boss") dynamic mood &amp; restoration transformation:
    /// - Corrupted Battle State: twilight violet-indigo Global Light, swirling Void Mist, corrupted Root Seal floor &amp; altar.
    /// - Battle Lock: seals South exit barrier while Boss is engaged, unlocks cleanly on defeat or dormant.
    /// - Restored Sunlight State (triggered during Victory Cutscene or immediately on reload after defeat):
    ///   banishes Void Mist, shifts Global Light to warm golden-emerald morning sun, swaps Floor Seal &amp; Heart Altar
    ///   to lush restored emerald sprites, reveals 7 sunlit golden shafts &amp; falling green-gold petals,
    ///   opens the Chapter 3 Mirror-Lake Portal ("Hồ Gương"), and crossfades BGM to peaceful sunlit music.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AncientTreeArenaAtmosphere : MonoBehaviour
    {
        public static AncientTreeArenaAtmosphere ActiveInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveInstance = null;
        }

        [Header("Core Lighting & Mist")]
        [SerializeField] private Light2D globalLight;
        [SerializeField] private SpriteRenderer voidMistOverlay;
        [SerializeField] private GameObject voidSporesFxRoot;

        [Header("Corrupted -> Restored Swappable Landmarks")]
        [SerializeField] private SpriteRenderer arenaFloorSealRenderer;
        [SerializeField] private Sprite corruptedFloorSealSprite;
        [SerializeField] private Sprite restoredFloorSealSprite;

        [SerializeField] private SpriteRenderer heartAltarRenderer;
        [SerializeField] private Sprite corruptedHeartAltarSprite;
        [SerializeField] private Sprite restoredHeartAltarSprite;
        [SerializeField] private Light2D heartAltarLight;
        [SerializeField] private HeartRootSealAltarFx heartAltarFx;

        [Header("Restored Sunlight & Petals")]
        [SerializeField] private GameObject sunbeamsRoot;
        [SerializeField] private SpriteRenderer[] sunbeamRenderers;
        [SerializeField] private ParticleSystem restoredPetalsParticles;

        [Header("Arena Gates & Portals")]
        [SerializeField] private GameObject southCombatBarrier;
        [SerializeField] private GameObject northChapter3PortalRoot;
        [SerializeField] private GameObject postBossCampfireRoot;

        private Coroutine _transitionRoutine;
        private bool _isRestored;

        public Vector3 HeartAltarPosition => heartAltarRenderer != null ? heartAltarRenderer.transform.position : new Vector3(0f, 9.6f, 0f);
        public Vector3 Chapter3PortalPosition => northChapter3PortalRoot != null ? northChapter3PortalRoot.transform.position : new Vector3(0f, 9.2f, 0f);
        public bool IsRestored => _isRestored;

        public void Configure(
            Light2D gLight,
            SpriteRenderer mistOv,
            GameObject voidFx,
            SpriteRenderer floorSealSr,
            Sprite floorCorrupt,
            Sprite floorRestored,
            SpriteRenderer altarSr,
            Sprite altarCorrupt,
            Sprite altarRestored,
            Light2D altarLight,
            GameObject sunRoot,
            SpriteRenderer[] sunSrs,
            ParticleSystem petalsPs,
            GameObject southBarrier,
            GameObject ch3PortalRoot,
            GameObject postCampfire)
        {
            globalLight = gLight;
            voidMistOverlay = mistOv;
            voidSporesFxRoot = voidFx;
            arenaFloorSealRenderer = floorSealSr;
            corruptedFloorSealSprite = floorCorrupt;
            restoredFloorSealSprite = floorRestored;
            heartAltarRenderer = altarSr;
            corruptedHeartAltarSprite = altarCorrupt;
            restoredHeartAltarSprite = altarRestored;
            heartAltarLight = altarLight;
            sunbeamsRoot = sunRoot;
            sunbeamRenderers = sunSrs;
            restoredPetalsParticles = petalsPs;
            southCombatBarrier = southBarrier;
            northChapter3PortalRoot = ch3PortalRoot;
            postBossCampfireRoot = postCampfire;
        }

        private void Awake()
        {
            ActiveInstance = this;
        }

        private void OnDestroy()
        {
            if (ActiveInstance == this) ActiveInstance = null;
        }

        private void Start()
        {
            bool defeated = ThungLungVanMoc.Player.PlayerProgressState.HasInstance
                && ThungLungVanMoc.Player.PlayerProgressState.Instance.IsBossDefeated(Chapter2Constants.Map2DBossId);
            if (defeated)
            {
                ApplyRestoredImmediate();
            }
            else
            {
                ApplyCorruptedInitialState();
            }
        }

        public void ApplyCorruptedInitialState()
        {
            _isRestored = false;
            if (globalLight != null)
            {
                globalLight.color = new Color(0.62f, 0.72f, 0.84f, 1f);
                globalLight.intensity = 0.80f;
            }
            if (voidMistOverlay != null)
            {
                voidMistOverlay.gameObject.SetActive(true);
                voidMistOverlay.color = Color.white;
            }
            if (voidSporesFxRoot != null) voidSporesFxRoot.SetActive(true);
            if (arenaFloorSealRenderer != null && corruptedFloorSealSprite != null) arenaFloorSealRenderer.sprite = corruptedFloorSealSprite;
            if (heartAltarRenderer != null && corruptedHeartAltarSprite != null) heartAltarRenderer.sprite = corruptedHeartAltarSprite;
            if (heartAltarLight != null)
            {
                heartAltarLight.color = new Color(0.76f, 0.30f, 1.0f, 1f);
                heartAltarLight.intensity = 1.25f;
            }
            if (heartAltarFx == null && heartAltarRenderer != null) heartAltarFx = heartAltarRenderer.GetComponentInParent<HeartRootSealAltarFx>();
            if (heartAltarFx != null) heartAltarFx.SetRestored(false, immediate: true);
            if (sunbeamsRoot != null) sunbeamsRoot.SetActive(false);
            if (restoredPetalsParticles != null) restoredPetalsParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (southCombatBarrier != null) southCombatBarrier.SetActive(false);
            if (northChapter3PortalRoot != null) northChapter3PortalRoot.SetActive(false);
            if (postBossCampfireRoot != null) postBossCampfireRoot.SetActive(false);
        }

        public void SetBattleLock(bool locked)
        {
            if (southCombatBarrier != null) southCombatBarrier.SetActive(locked && !_isRestored);
        }

        public void SetPhaseLighting(int phase)
        {
            if (_isRestored || globalLight == null) return;
            if (phase == 1)
            {
                globalLight.color = new Color(0.60f, 0.70f, 0.84f, 1f);
                globalLight.intensity = 0.78f;
            }
            else if (phase == 2)
            {
                globalLight.color = new Color(0.66f, 0.56f, 0.86f, 1f);
                globalLight.intensity = 0.74f;
            }
            else
            {
                globalLight.color = new Color(0.74f, 0.50f, 0.88f, 1f);
                globalLight.intensity = 0.76f;
            }
        }

        public void SwapRootSealVisualsToRestored()
        {
            if (arenaFloorSealRenderer != null && restoredFloorSealSprite != null) arenaFloorSealRenderer.sprite = restoredFloorSealSprite;
            if (heartAltarRenderer != null && restoredHeartAltarSprite != null) heartAltarRenderer.sprite = restoredHeartAltarSprite;
            if (heartAltarLight != null)
            {
                heartAltarLight.color = new Color(0.42f, 1.0f, 0.74f, 1f);
                heartAltarLight.intensity = 1.65f;
            }
            if (heartAltarFx == null && heartAltarRenderer != null) heartAltarFx = heartAltarRenderer.GetComponentInParent<HeartRootSealAltarFx>();
            if (heartAltarFx != null) heartAltarFx.SetRestored(true, immediate: false);
        }

        public void RevealChapter3PortalAndCampfire()
        {
            if (southCombatBarrier != null) southCombatBarrier.SetActive(false);
            if (northChapter3PortalRoot != null) northChapter3PortalRoot.SetActive(true);
            if (postBossCampfireRoot != null) postBossCampfireRoot.SetActive(true);
        }

        public void TransitionToRestoredSunlight(float durationSeconds = 2.6f)
        {
            if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
            _transitionRoutine = StartCoroutine(TransitionSunlightRoutine(durationSeconds));
        }

        private IEnumerator TransitionSunlightRoutine(float duration)
        {
            _isRestored = true;
            SwapRootSealVisualsToRestored();

            if (sunbeamsRoot != null) sunbeamsRoot.SetActive(true);
            if (sunbeamRenderers != null)
            {
                for (int i = 0; i < sunbeamRenderers.Length; i++)
                    if (sunbeamRenderers[i] != null) sunbeamRenderers[i].color = new Color(1f, 0.96f, 0.78f, 0f);
            }

            if (restoredPetalsParticles != null) restoredPetalsParticles.Play();

            // Smoothly crossfade BGM to serene sunlit morning village/forest theme!
            if (GameAudioManager.Instance != null && GameAudioManager.Instance.Library != null && GameAudioManager.Instance.Library.bgmMap1ADay != null)
            {
                GameAudioManager.Instance.CrossfadeBgmTo(GameAudioManager.Instance.Library.bgmMap1ADay, 2.2f);
            }

            Color startLightCol = globalLight != null ? globalLight.color : new Color(0.65f, 0.62f, 0.85f, 1f);
            float startIntensity = globalLight != null ? globalLight.intensity : 0.78f;
            Color targetLightCol = new Color(1.0f, 0.97f, 0.86f, 1f);
            float targetIntensity = 1.12f;

            Chapter2Pseudo25DDepth[] depthCtrls = FindObjectsByType<Chapter2Pseudo25DDepth>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float raw = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
                float ease = raw * raw * (3f - 2f * raw);

                if (globalLight != null)
                {
                    globalLight.color = Color.Lerp(startLightCol, targetLightCol, ease);
                    globalLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, ease);
                }
                if (voidMistOverlay != null)
                {
                    voidMistOverlay.color = new Color(1f, 1f, 1f, 1f - ease);
                }
                for (int d = 0; d < depthCtrls.Length; d++)
                {
                    if (depthCtrls[d] != null) depthCtrls[d].SetCornerBoughsAlphaMultiplier(1f - ease);
                }
                if (sunbeamRenderers != null)
                {
                    for (int i = 0; i < sunbeamRenderers.Length; i++)
                        if (sunbeamRenderers[i] != null)
                            sunbeamRenderers[i].color = new Color(1f, 0.96f, 0.78f, ease * 0.42f);
                }
                yield return null;
            }

            if (voidMistOverlay != null) voidMistOverlay.gameObject.SetActive(false);
            if (voidSporesFxRoot != null) voidSporesFxRoot.SetActive(false);
            Chapter2WorldPurificationController.ApplyCleanSunlitScreenState();
            _transitionRoutine = null;
        }

        public void ApplyRestoredImmediate()
        {
            _isRestored = true;
            SwapRootSealVisualsToRestored();
            RevealChapter3PortalAndCampfire();

            if (globalLight != null)
            {
                globalLight.color = new Color(1.0f, 0.97f, 0.86f, 1f);
                globalLight.intensity = 1.12f;
            }
            if (voidMistOverlay != null) voidMistOverlay.gameObject.SetActive(false);
            if (voidSporesFxRoot != null) voidSporesFxRoot.SetActive(false);
            if (sunbeamsRoot != null) sunbeamsRoot.SetActive(true);
            if (sunbeamRenderers != null)
            {
                for (int i = 0; i < sunbeamRenderers.Length; i++)
                    if (sunbeamRenderers[i] != null)
                        sunbeamRenderers[i].color = new Color(1f, 0.96f, 0.78f, 0.42f);
            }
            if (restoredPetalsParticles != null) restoredPetalsParticles.Play();
            Chapter2WorldPurificationController.ApplyCleanSunlitScreenState();

            if (Application.isPlaying && GameAudioManager.Instance != null && GameAudioManager.Instance.Library != null && GameAudioManager.Instance.Library.bgmMap1ADay != null)
            {
                GameAudioManager.Instance.CrossfadeBgmTo(GameAudioManager.Instance.Library.bgmMap1ADay, 1.2f);
            }
        }
    }
}
