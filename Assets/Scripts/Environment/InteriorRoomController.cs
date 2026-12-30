using System;
using System.Collections;
using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Reusable off-map Stardew-style black-void cutaway interior controller (Chapters 1..5):
    /// - Manages smooth ~0.25s unscaled fade-to-black-to-clear transitions when entering/exiting buildings.
    /// - Switches CameraFollow2D bounds &amp; camera background (#0B090D indoors vs outdoor color),
    ///   sets GameTimeOfDayManager.IsIndoors (pause harsh night blue &amp; outdoor pollen),
    ///   and swaps GameAudioManager indoor BGM softening + Wood/Stone footsteps.
    /// - Automatically resets outdoors on scene load or player death.
    /// - In ElderHall, populates discovered Lore Scrolls &amp; Relics dynamically on display tables!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InteriorRoomController : MonoBehaviour
    {
        public static InteriorRoomController ActiveRoom { get; private set; }
        public static bool IsAnyTransitioning { get; private set; }

        private static Vector2 _outdoorCamMin = new Vector2(-34f, -26f);
        private static Vector2 _outdoorCamMax = new Vector2(34f, 26f);
        private static Color _outdoorCamBg = new Color(0.28f, 0.44f, 0.22f, 1f);
        private static bool _outdoorSnapshotSaved;

        private static Canvas _fadeCanvas;
        private static Image _fadeImage;
        private static CoroutineRunner _runner;

        private sealed class CoroutineRunner : MonoBehaviour { }

        [Header("Room Configuration")]
        [SerializeField] private string roomId;
        [SerializeField] private string displayName;
        [SerializeField] private FootstepSurface footstepSurface = FootstepSurface.Wood;
        [SerializeField] private Vector3 indoorSpawnPos;
        [SerializeField] private Vector2 indoorCamMin;
        [SerializeField] private Vector2 indoorCamMax;
        [SerializeField] private bool isElderLibraryGallery;
        [SerializeField] private Vector3[] displayAnchorPositions;

        [Header("Optional Hearth Animation")]
        [SerializeField] private SpriteRenderer hearthFireSr;
        [SerializeField] private Sprite hearthFrame0;
        [SerializeField] private Sprite hearthFrame1;

        private readonly List<GameObject> _dynamicDisplays = new List<GameObject>(8);
        private float _hearthTimer;
        private float _autoExitGraceUntil = -10f;

        public string RoomId => roomId;
        public string DisplayName => displayName;
        public FootstepSurface Surface => footstepSurface;
        public bool IsWithinExitGrace => Time.unscaledTime < _autoExitGraceUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveRoom = null;
            IsAnyTransitioning = false;
            _outdoorSnapshotSaved = false;
            _fadeCanvas = null;
            _fadeImage = null;
            _runner = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookSceneEvents()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ForceExitToOutdoorsStateOnly();
        }

        public static void ForceExitToOutdoorsStateOnly()
        {
            ActiveRoom = null;
            IsAnyTransitioning = false;
            _outdoorSnapshotSaved = false;
            if (GameTimeOfDayManager.Instance != null)
                GameTimeOfDayManager.Instance.SetIndoors(false);
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.SetIndoorAudioContext(false);
            if (ArenPlayerController.Instance != null)
                ArenPlayerController.Instance.ExternalMovementAndRollLocked = false;
        }

        public void Configure(
            string id,
            string title,
            FootstepSurface surface,
            Vector3 spawnPos,
            Vector2 camMin,
            Vector2 camMax,
            bool elderGallery = false,
            Vector3[] gallerySlots = null,
            SpriteRenderer fireSr = null,
            Sprite fireF0 = null,
            Sprite fireF1 = null)
        {
            roomId = id;
            displayName = title;
            footstepSurface = surface;
            indoorSpawnPos = spawnPos;
            indoorCamMin = camMin;
            indoorCamMax = camMax;
            isElderLibraryGallery = elderGallery;
            displayAnchorPositions = gallerySlots;
            hearthFireSr = fireSr;
            hearthFrame0 = fireF0;
            hearthFrame1 = fireF1;
        }

        private void OnEnable()
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStatsChanged += RefreshGalleryIfActive;
                PlayerProgressState.Instance.OnInventoryChanged += RefreshGalleryIfActive;
            }
        }

        private void OnDisable()
        {
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState.Instance.OnStatsChanged -= RefreshGalleryIfActive;
                PlayerProgressState.Instance.OnInventoryChanged -= RefreshGalleryIfActive;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (hearthFireSr != null && hearthFrame0 != null && hearthFrame1 != null)
            {
                _hearthTimer += Time.deltaTime;
                int idx = Mathf.FloorToInt(_hearthTimer * 5.5f) & 1;
                hearthFireSr.sprite = idx == 0 ? hearthFrame0 : hearthFrame1;
            }

            if (ActiveRoom == this && ArenPlayerController.Instance != null && ArenPlayerController.Instance.IsDead)
            {
                ForceExitToOutdoorsStateOnly();
            }
        }

        public void EnterRoom(ArenPlayerController player)
        {
            if (IsAnyTransitioning || player == null || player.IsDead) return;
            EnsureFadeRunner();
            _runner.StartCoroutine(TransitionRoutine(entering: true, targetPos: indoorSpawnPos, targetRoom: this, player: player));
        }

        public void ExitRoom(Vector3 outdoorPos, ArenPlayerController player)
        {
            if (IsAnyTransitioning || player == null || player.IsDead) return;
            EnsureFadeRunner();
            _runner.StartCoroutine(TransitionRoutine(entering: false, targetPos: outdoorPos, targetRoom: null, player: player));
        }

        private static IEnumerator TransitionRoutine(bool entering, Vector3 targetPos, InteriorRoomController targetRoom, ArenPlayerController player)
        {
            IsAnyTransitioning = true;
            player.ExternalMovementAndRollLocked = true;
            player.StopImmediateMovement();
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Click);

            Camera cam = Camera.main;
            CameraFollow2D camFollow = cam != null ? cam.GetComponent<CameraFollow2D>() : FindFirstObjectByType<CameraFollow2D>();
            if (entering && !_outdoorSnapshotSaved)
            {
                if (cam != null) _outdoorCamBg = cam.backgroundColor;
                if (camFollow != null)
                {
                    _outdoorCamMin = camFollow.WorldBoundsMin;
                    _outdoorCamMax = camFollow.WorldBoundsMax;
                }
                _outdoorSnapshotSaved = true;
            }

            // Fade to dark (~0.125s)
            yield return FadeOverlay(0f, 1f, 0.125f);

            if (player != null)
            {
                player.transform.position = targetPos;
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
            }

            if (entering && targetRoom != null)
            {
                ActiveRoom = targetRoom;
                targetRoom._autoExitGraceUntil = Time.unscaledTime + 0.45f;
                if (cam != null) cam.backgroundColor = new Color(0.043f, 0.035f, 0.051f, 1f); // #0B090D black cutaway void
                if (camFollow != null)
                {
                    camFollow.ConfigureBounds(targetRoom.indoorCamMin, targetRoom.indoorCamMax);
                    camFollow.SnapToTargetImmediate();
                }
                if (GameTimeOfDayManager.Instance != null) GameTimeOfDayManager.Instance.SetIndoors(true);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.SetIndoorAudioContext(true, targetRoom.footstepSurface, targetRoom.roomId);
                if (targetRoom.isElderLibraryGallery) targetRoom.RebuildDynamicGallery();
            }
            else
            {
                ActiveRoom = null;
                if (cam != null) cam.backgroundColor = _outdoorCamBg;
                if (camFollow != null)
                {
                    camFollow.ConfigureBounds(_outdoorCamMin, _outdoorCamMax);
                    camFollow.SnapToTargetImmediate();
                }
                if (GameTimeOfDayManager.Instance != null) GameTimeOfDayManager.Instance.SetIndoors(false);
                if (GameAudioManager.Instance != null) GameAudioManager.Instance.SetIndoorAudioContext(false);
            }

            // Fade back clear (~0.125s -> ~0.25s total)
            yield return FadeOverlay(1f, 0f, 0.125f);

            if (player != null && !player.IsDead)
            {
                player.ExternalMovementAndRollLocked = false;
                player.GrantInvulnerability(0.35f);
            }
            IsAnyTransitioning = false;
        }

        public void TriggerRoomSunriseFlourish(float duration = 1.8f)
        {
            InteriorWindowLightBeam[] beams = GetComponentsInChildren<InteriorWindowLightBeam>(true);
            for (int i = 0; i < beams.Length; i++)
            {
                if (beams[i] != null) beams[i].TriggerSunriseFlourish(duration);
            }
        }

        private void RefreshGalleryIfActive()
        {
            if (isElderLibraryGallery && ActiveRoom == this) RebuildDynamicGallery();
        }

        public void RebuildDynamicGallery()
        {
            for (int i = 0; i < _dynamicDisplays.Count; i++)
            {
                if (_dynamicDisplays[i] != null) Destroy(_dynamicDisplays[i]);
            }
            _dynamicDisplays.Clear();

            if (!isElderLibraryGallery || displayAnchorPositions == null || displayAnchorPositions.Length == 0) return;
            if (!PlayerProgressState.HasInstance) return;

            PlayerProgressState s = PlayerProgressState.Instance;
            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            if (db == null) return;

            List<string> toShow = new List<string>(6);
            string[] lores = { "lore_valley_chronicle", "lore_sword_oath", "lore_mira_note_2", "lore_temple_seal" };
            for (int i = 0; i < lores.Length; i++)
            {
                if (s.IsLoreDiscovered(lores[i]) || s.GetItemCount(lores[i]) > 0)
                    toShow.Add(lores[i]);
            }
            if (s.GetItemCount("acc_shadow_fang_ring") > 0 || s.IsMiniBossDefeated("miniboss_1b_shadow_fang"))
                toShow.Add("acc_shadow_fang_ring");
            if (s.GetItemCount("acc_guardian_pendant") > 0)
                toShow.Add("acc_guardian_pendant");
            else if (s.GetItemCount("mat_guardian_core") > 0 || s.BossMap1DDefeated)
                toShow.Add("mat_guardian_core");

            int count = Mathf.Min(toShow.Count, displayAnchorPositions.Length);
            for (int i = 0; i < count; i++)
            {
                ItemDefinitionSO def = db.GetItem(toShow[i]);
                if (def == null || def.icon == null) continue;

                GameObject disp = new GameObject($"GalleryDisplay_{def.itemId}");
                disp.transform.SetParent(transform, false);
                disp.transform.position = displayAnchorPositions[i];
                disp.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

                SpriteRenderer sr = disp.AddComponent<SpriteRenderer>();
                sr.sprite = def.icon;
                sr.sortingLayerName = "Props_High";
                sr.sortingOrder = 6;

                CircleCollider2D col = disp.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.85f;

                GalleryArtifactInteractable g = disp.AddComponent<GalleryArtifactInteractable>();
                g.Configure(def);
                _dynamicDisplays.Add(disp);
            }
        }

        private static IEnumerator FadeOverlay(float fromA, float toA, float dur)
        {
            if (_fadeCanvas == null || _fadeImage == null) yield break;
            _fadeCanvas.enabled = true;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, dur));
                _fadeImage.color = new Color(0.043f, 0.035f, 0.051f, Mathf.Lerp(fromA, toA, u));
                yield return null;
            }
            _fadeImage.color = new Color(0.043f, 0.035f, 0.051f, toA);
            if (toA <= 0.01f) _fadeCanvas.enabled = false;
        }

        private static void EnsureFadeRunner()
        {
            if (_runner == null)
            {
                GameObject rGo = new GameObject("[InteriorTransitionHost]");
                DontDestroyOnLoad(rGo);
                _runner = rGo.AddComponent<CoroutineRunner>();
            }

            if (_fadeCanvas == null)
            {
                GameObject cGo = new GameObject("InteriorFadeCanvas");
                cGo.transform.SetParent(_runner.transform, false);
                _fadeCanvas = cGo.AddComponent<Canvas>();
                _fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _fadeCanvas.sortingOrder = 140;
                _fadeCanvas.enabled = false;

                GameObject imgGo = new GameObject("BlackFade", typeof(RectTransform));
                imgGo.transform.SetParent(cGo.transform, false);
                RectTransform rt = (RectTransform)imgGo.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                _fadeImage = imgGo.AddComponent<Image>();
                _fadeImage.color = new Color(0.043f, 0.035f, 0.051f, 0f);
                _fadeImage.raycastTarget = false;
            }
        }
    }

    internal sealed class GalleryArtifactInteractable : MonoBehaviour, IPlayerInteractable
    {
        private ItemDefinitionSO _def;

        public void Configure(ItemDefinitionSO def) => _def = def;

        public bool CanInteract(ArenPlayerController player) =>
            _def != null && !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !InteriorRoomController.IsAnyTransitioning;

        public string GetInteractPrompt() => _def != null && !string.IsNullOrEmpty(_def.loreBodyText)
            ? $"[E] Đọc: {_def.displayName}"
            : $"[E] Ngắm di vật: {_def.displayName}";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player) || _def == null) return;
            SpawnGalleryResonanceTwinkle(transform.position + new Vector3(0f, 0.14f, 0f));

            if (!string.IsNullOrEmpty(_def.loreBodyText))
            {
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.PageTurn, 0.88f, 0.96f, 1.04f);
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = _def.displayName,
                    speakerTitle = "Cổ Văn Trưng Bày · Thư Viện Mộc Khê",
                    portraitSprite = _def.icon,
                    lines = _def.loreBodyText.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
                });
            }
            else
            {
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.TeaChime, 0.82f, 1.02f, 1.08f);
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = _def.displayName,
                    speakerTitle = "Chiến Tích Lưu Giữ · Thư Viện Mộc Khê",
                    portraitSprite = _def.icon,
                    lines = new[] { _def.description }
                });
            }
        }

        private static void SpawnGalleryResonanceTwinkle(Vector3 worldPos)
        {
            GameObject go = new GameObject("VFX_GalleryResonance");
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.75f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.92f, 0.48f, 1f),
                new Color(0.96f, 0.99f, 0.86f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 24;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14, 18) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.24f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(0.30f, 0.85f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                psr.sortingLayerName = "AtmosphereFX";
                psr.sortingOrder = 14;
            }
            ps.Play();
            UnityEngine.Object.Destroy(go, 1.3f);
        }
    }
}

