using System.Collections;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Central Map 1C ("Temple Gate") gameplay, story cutscene, 3-stage Gate/Altar state machine &amp; diegetic VFX orchestrator:
    /// - Stage A (&lt; 4/4): Both Central Altar &amp; Northern Gate are locked.
    /// - Stage B (4/4, !BossMap1DDefeated): Central Altar UNLOCKS to fight Boss; Northern Gate STAYS SEALED with Guardian Crest!
    /// - Stage C (BossMap1DDefeated): Northern Gate unlocks flush emerald-violet Whispering Forest doorway!
    /// - ZERO persistent straight LineRenderer lasers! Uses diegetic Altar + Gate lintel pips,
    ///   one-shot curved Bezier soul ribbons on shatter, and sparse drifting path spirit motes.
    /// ZERO ??/??= on UnityEngine.Object; New Input System ONLY; UGUI + GameFontProvider ONLY.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1CTempleGateController : MonoBehaviour
    {
        private static Map1CTempleGateController _activeInstance;
        private static bool _isPlayingCutscene;

        public static Map1CTempleGateController ActiveInstance => _activeInstance;
        public static bool IsPlayingCutscene => _isPlayingCutscene;
        public static bool IsCampfireLockedInMap1C
        {
            get
            {
                if (_isPlayingCutscene) return true;
                if (_activeInstance == null) return false;
                return _activeInstance.HasActiveClusterCombatAggro();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeInstance = null;
            _isPlayingCutscene = false;
        }

        [Header("Scene References")]
        [SerializeField] private Map1CAssetLibrary assetLibrary;
        [SerializeField] private Map1CSealCluster[] sealClusters;
        [SerializeField] private Map1CGuardianStatueInteractable guardianStatue;
        [SerializeField] private Map1CAltarSealCage altarSealCage;
        [SerializeField] private GameObject northGateSealedObject;
        [SerializeField] private GameObject northGateCrestOverlay;
        [SerializeField] private GameObject northGateDoorwayOpenOverlay;
        [SerializeField] private GameObject northGateSealFxObject;
        [SerializeField] private GameObject northGateFogRibbonObject;
        [SerializeField] private Light2D northGateLight;
        [SerializeField] private Vector3 centralAltarCenter = new Vector3(0.5f, -0.5f, 0f);
        [SerializeField] private Vector3 northGateCenter = new Vector3(0.5f, 7.0f, 0f);

        [Header("Story-Only EXP Budget")]
        [SerializeField] private int diaryQuestExp = 200;
        [SerializeField] private int gateUnlockQuestExp = 220;

        private Map1CTempleGateHud _hud;
        private CameraFollow2D _camFollow;
        private readonly List<SpriteRenderer> _altarPipSrs = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _gatePipSrs = new List<SpriteRenderer>();
        private readonly List<ParticleSystem> _pathGuideMotes = new List<ParticleSystem>();

        private AudioClip _sfxParchment;
        private AudioClip _sfxSealChime;
        private AudioClip _sfxAltarAwaken;
        private bool _altarCutscenePlayed;

        public static bool IsAnyModalOpen
        {
            get
            {
                if (_activeInstance == null || _activeInstance._hud == null) return false;
                return _activeInstance._hud.IsDiaryOpen || _activeInstance._hud.IsLowHpModalOpen;
            }
        }

        public static bool RecentlyClosedModal
        {
            get
            {
                if (_activeInstance == null || _activeInstance._hud == null) return false;
                return _activeInstance._hud.RecentlyClosedLowHpModal;
            }
        }

        public void ShowLowHpPreBossConfirm(int curHp, int maxHp, System.Action onEnterNow, System.Action onPrepareMore)
        {
            if (_hud == null)
            {
                onEnterNow?.Invoke();
                return;
            }
            if (_hud.IsLowHpModalOpen) return;
            Time.timeScale = 1f;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null) p.ExternalMovementAndRollLocked = true;
            _hud.ShowLowHpConfirm(
                curHp, maxHp,
                onEnterNow: () =>
                {
                    Time.timeScale = 1f;
                    if (p != null) p.ExternalMovementAndRollLocked = false;
                    onEnterNow?.Invoke();
                },
                onPrepareMore: () =>
                {
                    Time.timeScale = 1f;
                    if (p != null) p.ExternalMovementAndRollLocked = false;
                    onPrepareMore?.Invoke();
                });
        }

        public int BrokenSealCount
        {
            get
            {
                if (PlayerProgressState.HasInstance) return PlayerProgressState.Instance.Map1CBrokenSealCount;
                return 0;
            }
        }
        public int RemainingSealCount => Mathf.Clamp(4 - BrokenSealCount, 0, 4);
        public bool AreAllSealsBroken =>
            (PlayerProgressState.HasInstance && PlayerProgressState.Instance.Map1CAllSealsBroken) || BrokenSealCount >= 4;
        public bool IsBossDefeated =>
            PlayerProgressState.HasInstance && PlayerProgressState.Instance.BossMap1DDefeated;

        private void Awake()
        {
            _activeInstance = this;
            _isPlayingCutscene = false;
            if (assetLibrary == null) assetLibrary = Map1CAssetLibrary.LoadOptional();

            _hud = GetComponent<Map1CTempleGateHud>();
            if (_hud == null) _hud = gameObject.AddComponent<Map1CTempleGateHud>();
            if (assetLibrary != null && assetLibrary.parchmentWaxSeal != null)
                _hud.SetWaxSealSprite(assetLibrary.parchmentWaxSeal);

            if (Camera.main != null) _camFollow = Camera.main.GetComponent<CameraFollow2D>();
            BuildRuntimeAudio();
            ResolveRefsIfMissing();
            BuildDiegeticPipsAndPathMotes();
        }

        private void OnDestroy()
        {
            if (_hud != null && _hud.IsLowHpModalOpen)
            {
                Time.timeScale = 1f;
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p != null) p.ExternalMovementAndRollLocked = false;
            }
            if (_activeInstance == this)
            {
                _activeInstance = null;
                _isPlayingCutscene = false;
            }
            if (_sfxParchment != null) Destroy(_sfxParchment);
            if (_sfxSealChime != null) Destroy(_sfxSealChime);
            if (_sfxAltarAwaken != null) Destroy(_sfxAltarAwaken);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;

            PlayerProgressState stats = PlayerProgressState.Instance;
            bool allBroken = stats.Map1CAllSealsBroken || stats.Map1CBrokenSealCount >= 4;
            bool bossDone = stats.BossMap1DDefeated;
            _altarCutscenePlayed = allBroken;

            if (sealClusters != null)
            {
                for (int i = 0; i < sealClusters.Length; i++)
                {
                    if (sealClusters[i] == null) continue;
                    bool broken = stats.IsMap1CSealBroken(sealClusters[i].ClusterIndex);
                    sealClusters[i].InitializeRuntime(this, assetLibrary, broken);
                }
            }

            if (altarSealCage != null)
            {
                altarSealCage.InitializeRuntime(assetLibrary);
            }

            // One-time NorthGateOpenCutscene when returning from defeating Map 1D Boss!
            bool playNorthGateCutscene = bossDone && !stats.Map1CNorthGateCutscenePlayed;
            if (playNorthGateCutscene)
            {
                // Hold Guardian Crest visible at Frame 0 before camera glides upward!
                ApplyThreeStageGateAndStatueVisuals(allSealsBroken: true, bossDefeated: false);
                RefreshDiegeticPipsAndMotes();
                RefreshSealBadgeHud();
                StartCoroutine(NorthGateOpenCutsceneRoutine());
            }
            else
            {
                ApplyThreeStageGateAndStatueVisuals(allBroken, bossDone);
                RefreshDiegeticPipsAndMotes();
                RefreshSealBadgeHud();
            }
        }

        private void ResolveRefsIfMissing()
        {
            if (sealClusters == null || sealClusters.Length == 0)
            {
                sealClusters = FindObjectsByType<Map1CSealCluster>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                System.Array.Sort(sealClusters, (a, b) => a.ClusterIndex.CompareTo(b.ClusterIndex));
            }
            if (guardianStatue == null)
                guardianStatue = FindFirstObjectByType<Map1CGuardianStatueInteractable>(FindObjectsInactive.Include);
            if (altarSealCage == null)
                altarSealCage = FindFirstObjectByType<Map1CAltarSealCage>(FindObjectsInactive.Include);
            if (northGateSealedObject == null) northGateSealedObject = GameObject.Find("Gate_Chapter2_Sealed");
            if (northGateCrestOverlay == null) northGateCrestOverlay = GameObject.Find("Gate_GuardianCrest_Overlay");
            if (northGateDoorwayOpenOverlay == null) northGateDoorwayOpenOverlay = GameObject.Find("Gate_Ch2_DoorwayOpen_Overlay");
            if (northGateSealFxObject == null) northGateSealFxObject = GameObject.Find("NorthGate_FissureSeal_FX");
            if (northGateFogRibbonObject == null) northGateFogRibbonObject = GameObject.Find("NorthGate_SpillingFog_FX");
            if (northGateLight == null)
            {
                GameObject lg = GameObject.Find("NorthGate_SealLight2D");
                if (lg != null) northGateLight = lg.GetComponent<Light2D>();
            }
        }

        public void ConfigureReferences(
            Map1CAssetLibrary lib,
            Map1CSealCluster[] clusters,
            Map1CGuardianStatueInteractable statue,
            Map1CAltarSealCage cage,
            GameObject gateSealed,
            GameObject gateCrestOverlay,
            GameObject gateOpenDoorwayOverlay,
            GameObject gateSealFx,
            GameObject gateFogRibbon,
            Light2D gateLight)
        {
            assetLibrary = lib;
            sealClusters = clusters;
            guardianStatue = statue;
            altarSealCage = cage;
            northGateSealedObject = gateSealed;
            northGateCrestOverlay = gateCrestOverlay;
            northGateDoorwayOpenOverlay = gateOpenDoorwayOverlay;
            northGateSealFxObject = gateSealFx;
            northGateFogRibbonObject = gateFogRibbon;
            northGateLight = gateLight;
        }

        public bool HasActiveClusterCombatAggro()
        {
            if (sealClusters == null) return false;
            for (int i = 0; i < sealClusters.Length; i++)
            {
                if (sealClusters[i] != null && sealClusters[i].HasAggroedGuard)
                    return true;
            }
            return false;
        }

        // =========================================================================
        // Diegetic 4-Pip Seal Indicators (Altar Rim + North Gate Lintel) & Sparse Path Motes
        // ZERO persistent straight LineRenderer lasers!
        // =========================================================================

        private void BuildDiegeticPipsAndPathMotes()
        {
            _altarPipSrs.Clear();
            _gatePipSrs.Clear();
            _pathGuideMotes.Clear();

            Shader spShader = Shader.Find("Sprites/Default");
            Material spMat = spShader != null ? new Material(spShader) : null;
            Sprite pipSp = (assetLibrary != null && assetLibrary.softSparkDiamond != null)
                ? assetLibrary.softSparkDiamond
                : EnemyVfxFactory.PixelDotSprite;

            Vector3[] altarOffsets =
            {
                new Vector3(-1.42f,  0.10f, 0f), // West
                new Vector3( 1.42f,  0.10f, 0f), // East
                new Vector3( 0.88f,  1.28f, 0f), // NE
                new Vector3(-0.88f,  1.28f, 0f)  // NW
            };
            Vector3[] gateLintelOffsets =
            {
                new Vector3(-0.78f, 2.83f, 0f),
                new Vector3(-0.26f, 2.83f, 0f),
                new Vector3( 0.26f, 2.83f, 0f),
                new Vector3( 0.78f, 2.83f, 0f)
            };

            GameObject root = new GameObject("Map1C_DiegeticPips_And_PathMotes");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < 4; i++)
            {
                // Central Altar rim rune pip
                GameObject aGo = new GameObject($"AltarSealPip_{i}");
                aGo.transform.SetParent(root.transform, false);
                aGo.transform.position = centralAltarCenter + altarOffsets[i];
                aGo.transform.localScale = new Vector3(0.46f, 0.46f, 1f);
                SpriteRenderer aSr = aGo.AddComponent<SpriteRenderer>();
                aSr.sprite = pipSp;
                aSr.sharedMaterial = spMat;
                aSr.sortingLayerName = "Props_Low";
                aSr.sortingOrder = 8;
                aSr.color = new Color(0.32f, 0.22f, 0.46f, 0.44f);
                _altarPipSrs.Add(aSr);

                // Northern Gate lintel rune pip (embedded flush on stone lintel inside gate SortingGroup!)
                GameObject gGo = new GameObject($"GateLintelPip_{i}");
                if (northGateSealedObject != null)
                {
                    gGo.transform.SetParent(northGateSealedObject.transform, false);
                    gGo.transform.localPosition = gateLintelOffsets[i];
                }
                else
                {
                    gGo.transform.SetParent(root.transform, false);
                    gGo.transform.position = northGateCenter + gateLintelOffsets[i];
                }
                gGo.transform.localScale = new Vector3(0.34f, 0.34f, 1f);
                SpriteRenderer gSr = gGo.AddComponent<SpriteRenderer>();
                gSr.sprite = pipSp;
                gSr.sharedMaterial = spMat;
                gSr.sortingLayerName = "Y_Sorted";
                gSr.sortingOrder = 4;
                gSr.color = new Color(0.28f, 0.20f, 0.40f, 0.48f);
                _gatePipSrs.Add(gSr);

                // Sparse gentle spirit motes exiting courtyard grass toward unbroken seal
                Vector3 dst = GetClusterPosition(i);
                Vector3 dir = (dst - centralAltarCenter).normalized;
                Vector3 motePos = centralAltarCenter + dir * 4.8f;
                ParticleSystem ps = BuildPathGuideMotes(root.transform, $"PathGuideMotes_{i}", motePos, dir);
                _pathGuideMotes.Add(ps);
            }
        }

        private ParticleSystem BuildPathGuideMotes(Transform parent, string name, Vector3 pos, Vector3 driftDir)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.45f, 0.80f, 0.82f, 0.56f),
                new Color(0.64f, 0.48f, 0.88f, 0.48f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 10;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 2.4f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.85f;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(driftDir.x * 0.45f - 0.12f, driftDir.x * 0.78f + 0.12f);
            vel.y = new ParticleSystem.MinMaxCurve(driftDir.y * 0.45f - 0.08f, driftDir.y * 0.78f + 0.18f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 8;
                Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (s == null) s = Shader.Find("Sprites/Default");
                Material m = new Material(s);
                if (assetLibrary != null && assetLibrary.softSparkDiamond != null)
                    m.mainTexture = assetLibrary.softSparkDiamond.texture;
                pr.sharedMaterial = m;
            }
            return ps;
        }

        private Vector3 GetClusterPosition(int idx)
        {
            if (sealClusters != null)
            {
                for (int i = 0; i < sealClusters.Length; i++)
                {
                    if (sealClusters[i] != null && sealClusters[i].ClusterIndex == idx)
                        return sealClusters[i].transform.position;
                }
            }
            return idx switch
            {
                0 => new Vector3(-13.4f, -5.6f, 0f),
                1 => new Vector3( 14.0f, -5.6f, 0f),
                2 => new Vector3( 16.5f,  4.1f, 0f),
                _ => new Vector3(-12.6f,  3.3f, 0f)
            };
        }

        private void RefreshDiegeticPipsAndMotes()
        {
            PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
            for (int i = 0; i < 4; i++)
            {
                bool broken = stats != null && stats.IsMap1CSealBroken(i);
                Color litCol = new Color(0.95f, 0.80f, 0.44f, 0.96f);
                Color dimCol = new Color(0.32f, 0.22f, 0.48f, 0.44f);

                if (i < _altarPipSrs.Count && _altarPipSrs[i] != null)
                {
                    _altarPipSrs[i].color = broken ? litCol : dimCol;
                    float sc = broken ? 0.60f : 0.42f;
                    _altarPipSrs[i].transform.localScale = new Vector3(sc, sc, 1f);
                }
                if (i < _gatePipSrs.Count && _gatePipSrs[i] != null)
                {
                    _gatePipSrs[i].color = broken ? litCol : dimCol;
                    float gsc = broken ? 0.44f : 0.30f;
                    _gatePipSrs[i].transform.localScale = new Vector3(gsc, gsc, 1f);
                }
                if (i < _pathGuideMotes.Count && _pathGuideMotes[i] != null)
                {
                    if (broken)
                        _pathGuideMotes[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    else if (!_pathGuideMotes[i].isPlaying)
                        _pathGuideMotes[i].Play();
                }
            }
        }

        private void RefreshSealBadgeHud()
        {
            if (_hud == null) return;
            bool show = PlayerProgressState.HasInstance &&
                        (PlayerProgressState.Instance.Map1CMiraDiaryFound || AreAllSealsBroken || IsBossDefeated);
            _hud.UpdateSealBadge(show, BrokenSealCount, AreAllSealsBroken, IsBossDefeated);
        }

        private void ApplyThreeStageGateAndStatueVisuals(bool allSealsBroken, bool bossDefeated)
        {
            // Keep solid stone pillars/lintel frame visible in ALL 3 stages!
            if (northGateSealedObject != null) northGateSealedObject.SetActive(true);

            // Stage A (< 4/4): dim violet crack FX on closed stone door
            // Stage B (4/4, !bossDefeated): weathered horned-knight Guardian crest flush on closed door!
            // Stage C (bossDefeated): recessed emerald-violet Whispering Forest doorway flush inside stone arch!
            if (northGateSealFxObject != null) northGateSealFxObject.SetActive(!allSealsBroken && !bossDefeated);
            if (northGateFogRibbonObject != null) northGateFogRibbonObject.SetActive(!allSealsBroken && !bossDefeated);
            if (northGateCrestOverlay != null) northGateCrestOverlay.SetActive(allSealsBroken && !bossDefeated);
            if (northGateDoorwayOpenOverlay != null) northGateDoorwayOpenOverlay.SetActive(bossDefeated);

            if (northGateLight != null)
            {
                if (bossDefeated)
                {
                    northGateLight.color = new Color(0.32f, 0.78f, 0.76f, 1f);
                    northGateLight.intensity = 0.56f;
                }
                else if (allSealsBroken)
                {
                    northGateLight.color = new Color(0.45f, 0.52f, 0.78f, 1f);
                    northGateLight.intensity = 0.34f;
                }
                else
                {
                    northGateLight.color = new Color(0.46f, 0.30f, 0.66f, 1f);
                    northGateLight.intensity = 0.40f;
                }
            }
            if (guardianStatue != null) guardianStatue.SetAwakenedVisual(allSealsBroken || bossDefeated);
        }

        // =========================================================================
        // Mira's Torn Satchel & First Diary Page Cutscene (Context-Aware Beat 4!)
        // =========================================================================

        public void InteractMiraSatchelOrDiary(ArenPlayerController player)
        {
            if (_isPlayingCutscene) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            if (stats.Map1CMiraDiaryFound)
                StartCoroutine(ReReadDiaryModalRoutine(player));
            else
                StartCoroutine(MiraDiaryCutsceneRoutine(player));
        }

        private IEnumerator ReReadDiaryModalRoutine(ArenPlayerController player)
        {
            if (player != null) player.ExternalMovementAndRollLocked = true;
            PlaySfx(_sfxParchment, 0.85f, 0.96f, 1.04f);
            _hud.SetDiaryVisible(true);
            yield return WaitForModalAdvance();
            _hud.SetDiaryVisible(false);
            if (player != null) player.ExternalMovementAndRollLocked = false;
        }

        private IEnumerator MiraDiaryCutsceneRoutine(ArenPlayerController player)
        {
            _isPlayingCutscene = true;
            if (EscMenuHud.IsMenuOpen) EscMenuHud.CloseMenu(playCloseSfx: false);
            DialogueBoxHud.CloseIfOpen();
            bool waitRelease = IsSkipOrAdvanceHeld();

            if (player != null)
            {
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = true;
                player.ResetMovementVelocity();
                player.GrantInvulnerability(20f);
            }

            // Beat 1: Glide softly to satchel (moved to south entrance walkway!)
            PlaySfx(_sfxParchment, 0.90f, 0.94f, 1.02f);
            if (_camFollow != null) _camFollow.BeginCinematicOverride(new Vector3(-0.45f, -11.45f, 0f), 0.88f, 2.6f);
            float t1 = 0f;
            bool skipped = false;
            while (t1 < 1.0f)
            {
                t1 += Time.unscaledDeltaTime;
                _hud.SetCinema(true, Mathf.Clamp01(t1 / 0.5f), string.Empty, t1 >= 0.3f);
                if (waitRelease && !IsSkipOrAdvanceHeld()) waitRelease = false;
                if (!waitRelease && t1 >= 0.3f && WasSkipPressedThisFrame()) { skipped = true; break; }
                yield return null;
            }

            // Beat 2: Aged-parchment journal modal
            if (!skipped)
            {
                _hud.SetCinema(true, 1f, string.Empty, false);
                _hud.SetDiaryVisible(true);
                yield return WaitForModalAdvance();
                _hud.SetDiaryVisible(false);
            }

            // Beat 3: Aren's motivated line
            if (!skipped)
            {
                const string line = "<color=#F2CA6B>Aren:</color> \"Mira đã vào Rừng Thì Thầm ngay sau Cổng Đền... Mình phải phá phong ấn, vượt qua Hộ Vệ để tìm cô ấy!\"";
                float t3 = 0f;
                while (t3 < 2.2f)
                {
                    t3 += Time.unscaledDeltaTime;
                    _hud.SetCinema(true, 1f, line, true);
                    if (WasSkipPressedThisFrame()) { skipped = true; break; }
                    yield return null;
                }
            }

            // Beat 4: Context-aware camera pan (ZERO straight diagonal laser tethers!)
            if (!skipped)
            {
                bool allBrokenNow = AreAllSealsBroken;
                bool bossDoneNow = IsBossDefeated;
                Vector3 panTarget;
                float panZoom;
                string beat4Text;

                if (bossDoneNow)
                {
                    panTarget = northGateCenter + new Vector3(0f, -1.0f, 0f);
                    panZoom = 0.96f;
                    beat4Text = "Cổng dẫn vào Rừng Thì Thầm đã mở!";
                }
                else if (allBrokenNow)
                {
                    panTarget = centralAltarCenter + new Vector3(1.1f, -0.2f, 0f);
                    panZoom = 0.94f;
                    beat4Text = "Bốn Ấn đã tan vỡ — Hộ Vệ Cổ Điện đang chờ phía sau Trận Đồ trung tâm!";
                }
                else
                {
                    panTarget = northGateCenter + new Vector3(0f, -1.1f, 0f);
                    panZoom = 1.02f;
                    beat4Text = $"Còn {RemainingSealCount}/4 Ấn Tinh Thể quanh hai hồ xanh và rừng phía Bắc đang phong tỏa Trận Đồ...";
                }

                if (_camFollow != null) _camFollow.UpdateCinematicOverride(panTarget, panZoom, 2.4f);
                float t4 = 0f;
                while (t4 < 2.6f)
                {
                    t4 += Time.unscaledDeltaTime;
                    _hud.SetCinema(true, 1f, beat4Text, true);
                    if (WasSkipPressedThisFrame()) { skipped = true; break; }
                    yield return null;
                }
            }

            _hud.SetDiaryVisible(false);
            _hud.SetCinema(false, 0f, string.Empty, false);
            if (_camFollow != null) _camFollow.EndCinematicOverride(4.0f);

            PlayerProgressState stats = PlayerProgressState.Instance;
            bool firstTime = !stats.Map1CMiraDiaryFound;
            stats.MarkMap1CMiraDiaryFound();

            if (firstTime)
            {
                stats.AddExp(diaryQuestExp);
                QuestSystem qs = QuestSystem.Instance;
                if (!qs.HasQuest(QuestSystem.QuestCh1TempleSeals))
                    qs.AcceptQuest(QuestSystem.QuestCh1TempleSeals);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleSeals, 0);
                int brokenNow = stats.Map1CBrokenSealCount;
                for (int i = 0; i < brokenNow; i++)
                    qs.AdvanceObjective(QuestSystem.QuestCh1TempleSeals, 1, 1);

                Chapter1QuestDriver.NotifyStoryClueInspected(Chapter1QuestDriver.ClueMiraBackpack);
                Chapter1QuestDriver.NotifyStoryClueInspected(Chapter1QuestDriver.ClueMiraJournal);
                EscMenuHud.ShowToast($"Khám phá Nhật ký Mira (+{diaryQuestExp} EXP) — Phá vỡ 4 Ấn Tinh Thể ({brokenNow}/4)!", 3.2f);
            }

            RefreshSealBadgeHud();
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
            }
            _isPlayingCutscene = false;
        }

        // =========================================================================
        // Seal Crystal Shatter -> One-Shot Curved Bezier Ribbon -> Central Altar Unlock Cutscene
        // =========================================================================

        public void OnSealCrystalShattered(Map1CSealCluster cluster, int crystalExpReward)
        {
            if (cluster == null) return;
            PlayerProgressState stats = PlayerProgressState.Instance;
            bool newlyBroken = stats.MarkMap1CSealBroken(cluster.ClusterIndex);
            if (!newlyBroken) return;

            int brokenCount = stats.Map1CBrokenSealCount;
            float pitch = 0.90f + brokenCount * 0.14f;
            PlaySfx(_sfxSealChime, 0.96f, pitch, pitch + 0.03f);

            if (crystalExpReward > 0) stats.AddExp(crystalExpReward);

            QuestSystem qs = QuestSystem.Instance;
            if (!qs.HasQuest(QuestSystem.QuestCh1TempleSeals))
                qs.AcceptQuest(QuestSystem.QuestCh1TempleSeals);
            qs.AdvanceObjective(QuestSystem.QuestCh1TempleSeals, 1, 1);

            // Launch ONE graceful curved Bezier ribbon + trailing wisps from crystal -> Central Altar!
            StartCoroutine(FlyOneShotCurvedRibbonRoutine(
                cluster.transform.position + new Vector3(0f, 0.92f, 0f),
                centralAltarCenter + new Vector3(0f, 0.40f, 0f),
                cluster.CrystalAccentColor));

            if (altarSealCage != null)
            {
                altarSealCage.SyncFromProgress(animateBreakIndex: cluster.ClusterIndex);
            }

            RefreshDiegeticPipsAndMotes();
            RefreshSealBadgeHud();

            if (brokenCount >= 4 && !_altarCutscenePlayed)
            {
                _altarCutscenePlayed = true;
                stats.MarkMap1CAllSealsBroken();
                StartCoroutine(AltarUnlockCutsceneRoutine());
            }
            else
            {
                EscMenuHud.ShowToast($"Đã phá vỡ {cluster.DisplayName} ({brokenCount}/4)  +{crystalExpReward} EXP!", 2.8f);
            }
        }

        private IEnumerator FlyOneShotCurvedRibbonRoutine(Vector3 startPos, Vector3 targetPos, Color accent)
        {
            GameObject go = new GameObject("Map1C_OneShotSoulRibbon");
            Sprite sparkSp = (assetLibrary != null && assetLibrary.softSparkDiamond != null)
                ? assetLibrary.softSparkDiamond
                : EnemyVfxFactory.PixelDotSprite;

            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 14;
            lr.startWidth = 0.18f;
            lr.endWidth = 0.02f;
            lr.numCapVertices = 4;
            Shader s = Shader.Find("Sprites/Default");
            Material mat = s != null ? new Material(s) : null;
            lr.sharedMaterial = mat;
            lr.sortingLayerName = "AtmosphereFX";
            lr.sortingOrder = 20;

            Color headColor = Color.Lerp(new Color(0.45f, 0.88f, 0.86f, 0.95f), accent, 0.35f);
            Color tailColor = new Color(0.95f, 0.80f, 0.44f, 0f);
            lr.startColor = headColor;
            lr.endColor = tailColor;

            Vector3 mid = (startPos + targetPos) * 0.5f + new Vector3(0f, 2.4f, 0f);
            // Trailing wisp orb along the Bezier head
            GameObject headOrb = new GameObject("SoulRibbonHead");
            headOrb.transform.SetParent(go.transform, false);
            SpriteRenderer orbSr = headOrb.AddComponent<SpriteRenderer>();
            orbSr.sprite = sparkSp;
            orbSr.sortingLayerName = "AtmosphereFX";
            orbSr.sortingOrder = 21;
            orbSr.color = headColor;
            headOrb.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            float elapsed = 0f;
            const float dur = 1.08f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float eased = 1f - (1f - u) * (1f - u);
                for (int i = 0; i < 14; i++)
                {
                    float st = Mathf.Clamp01(eased - i * 0.036f);
                    Vector3 pt = Vector3.Lerp(Vector3.Lerp(startPos, mid, st), Vector3.Lerp(mid, targetPos, st), st);
                    lr.SetPosition(i, pt);
                }
                Vector3 headPt = Vector3.Lerp(Vector3.Lerp(startPos, mid, eased), Vector3.Lerp(mid, targetPos, eased), eased);
                headOrb.transform.position = headPt;
                float fadeOut = u > 0.72f ? Mathf.Clamp01((1f - u) / 0.28f) : 1f;
                lr.startColor = new Color(headColor.r, headColor.g, headColor.b, headColor.a * fadeOut);
                orbSr.color = new Color(headColor.r, headColor.g, headColor.b, 0.96f * fadeOut);
                yield return null;
            }
            if (mat != null) Destroy(mat);
            Destroy(go);
        }

        private IEnumerator AltarUnlockCutsceneRoutine()
        {
            _isPlayingCutscene = true;
            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = true;
                player.ResetMovementVelocity();
                player.GrantInvulnerability(5.5f);
            }

            yield return new WaitForSecondsRealtime(0.45f);
            // Beat 1: Pan to awakened Central Altar + Guardian Statue!
            if (_camFollow != null)
                _camFollow.BeginCinematicOverride(centralAltarCenter + new Vector3(1.1f, -0.1f, 0f), 0.92f, 2.5f);

            float elapsed = 0f;
            bool awakened = false;
            bool glancedGate = false;
            const float totalDur = 3.6f;
            while (elapsed < totalDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float bar = elapsed < 0.35f ? elapsed / 0.35f : (elapsed > totalDur - 0.35f ? (totalDur - elapsed) / 0.35f : 1f);
                _hud.SetCinema(true, bar,
                    elapsed >= 1.9f
                        ? "Trận Đồ trung tâm đã thức tỉnh — Cổng Đền vẫn do Hộ Vệ trấn giữ!"
                        : string.Empty,
                    false);

                if (!awakened && elapsed >= 0.95f)
                {
                    awakened = true;
                    PlaySfx(_sfxAltarAwaken, 0.95f, 0.92f, 1.0f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.14f, 0.28f);
                    ApplyThreeStageGateAndStatueVisuals(true, IsBossDefeated);
                }
                if (!glancedGate && elapsed >= 1.9f)
                {
                    glancedGate = true;
                    if (_camFollow != null)
                        _camFollow.UpdateCinematicOverride(northGateCenter + new Vector3(0f, -1.2f, 0f), 1.02f, 2.6f);
                }
                yield return null;
            }

            _hud.SetCinema(false, 0f, string.Empty, false);
            if (_camFollow != null) _camFollow.EndCinematicOverride(3.6f);

            PlayerProgressState.Instance.AddExp(gateUnlockQuestExp);
            QuestSystem qs = QuestSystem.Instance;
            if (qs.HasQuest(QuestSystem.QuestCh1TempleSeals))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleSeals, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleSeals, 1);
            }

            // Show clean reminder top banner ONLY AFTER returning player control (zero duplicate banner over subtitle!)
            _hud.ShowGateUnlockBanner(
                "Bốn Ấn Tinh Thể đã tan vỡ — Trận Đồ khiêu chiến Hộ Vệ đã mở! Hãy chuẩn bị tại Lửa Trại trước khi bước vào trận.",
                5.4f);
            RefreshSealBadgeHud();

            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
            }
            _isPlayingCutscene = false;
        }

        // =========================================================================
        // One-Time Cinematic Cutscene Returning From Map 1D Boss Victory
        // =========================================================================

        private IEnumerator NorthGateOpenCutsceneRoutine()
        {
            _isPlayingCutscene = true;
            if (EscMenuHud.IsMenuOpen) EscMenuHud.CloseMenu(playCloseSfx: false);
            DialogueBoxHud.CloseIfOpen();
            _hud.UpdateSealBadge(false, 4, true, true);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null)
            {
                player.ExternalAttackLocked = true;
                player.ExternalMovementAndRollLocked = true;
                player.ResetMovementVelocity();
                player.GrantInvulnerability(12f);
            }

            bool waitRelease = IsSkipOrAdvanceHeld();
            bool skipped = false;
            bool crestDissolved = false;

            // Beat 1: Frame 0 Hold (~0.55s) with Guardian crest still visible on Northern Gate
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                _hud.SetCinema(true, Mathf.Clamp01(t / 0.35f), string.Empty, t >= 0.30f);
                if (waitRelease && !IsSkipOrAdvanceHeld()) waitRelease = false;
                if (!waitRelease && t >= 0.30f && WasSkipPressedThisFrame()) { skipped = true; break; }
                yield return null;
            }

            // Beat 2: Smooth camera glide upward across calmed Central Altar right to Northern Gate (~1.4s)
            if (!skipped && _camFollow != null)
            {
                _camFollow.BeginCinematicOverride(northGateCenter + new Vector3(0f, -1.2f, 0f), 0.96f, 2.3f);
            }
            t = 0f;
            while (!skipped && t < 1.40f)
            {
                t += Time.unscaledDeltaTime;
                _hud.SetCinema(true, 1f, string.Empty, true);
                if (WasSkipPressedThisFrame()) { skipped = true; break; }
                yield return null;
            }

            // Beat 3: Guardian crest cracks & dissolves -> emerald-violet Whispering Forest doorway revealed (~2.0s)
            const string line = "Hộ Vệ Cổ Điện đã ngã xuống — phong ấn cuối cùng đã tan. Cánh cổng dẫn vào Rừng Thì Thầm đã mở!";
            t = 0f;
            while (!skipped && t < 2.15f)
            {
                t += Time.unscaledDeltaTime;
                _hud.SetCinema(true, 1f, line, true);

                if (!crestDissolved && t >= 0.35f)
                {
                    crestDissolved = true;
                    PlaySfx(_sfxAltarAwaken, 0.96f, 0.88f, 0.98f);
                    PlaySfx(_sfxSealChime, 0.86f, 1.15f, 1.25f);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.16f, 0.30f);
                    SpawnNorthGateRevealDust(northGateCenter + new Vector3(0f, 1.32f, 0f));
                    ApplyThreeStageGateAndStatueVisuals(allSealsBroken: true, bossDefeated: true);
                }

                if (WasSkipPressedThisFrame()) { skipped = true; break; }
                yield return null;
            }

            // Guarantee final unlocked state even if skipped!
            ApplyThreeStageGateAndStatueVisuals(allSealsBroken: true, bossDefeated: true);
            if (_camFollow != null) _camFollow.EndCinematicOverride(skipped ? 10.0f : 3.2f);

            // Beat 4: Ease camera cleanly back to Aren (~1.0s)
            if (!skipped)
            {
                t = 0f;
                while (t < 1.0f)
                {
                    t += Time.unscaledDeltaTime;
                    _hud.SetCinema(true, Mathf.Clamp01(1f - t / 0.65f), string.Empty, false);
                    yield return null;
                }
            }

            _hud.SetCinema(false, 0f, string.Empty, false);

            PlayerProgressState stats = PlayerProgressState.Instance;
            stats.MarkMap1CNorthGateCutscenePlayed();
            stats.MarkChapter1Cleared();

            // Align Quest Tracker cleanly to "Bước qua Cổng Rừng Thì Thầm (Chương 2)"
            QuestSystem qs = QuestSystem.Instance;
            if (qs.IsQuestActive(QuestSystem.QuestCh1TempleBoss))
            {
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 0);
                qs.SetObjectiveCompleted(QuestSystem.QuestCh1TempleBoss, 3);
            }

            RefreshSealBadgeHud();
            if (player != null)
            {
                player.ExternalAttackLocked = false;
                player.ExternalMovementAndRollLocked = false;
            }
            _isPlayingCutscene = false;
        }

        private void SpawnNorthGateRevealDust(Vector3 worldPos)
        {
            GameObject go = new GameObject("Map1C_NorthGateRevealDust");
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.90f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 0.80f, 0.44f, 0.95f),
                new Color(0.32f, 0.78f, 0.76f, 0.85f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(1.5f, 1.8f, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(0.20f, 0.70f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.92f, 0.16f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 22;
                Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (s == null) s = Shader.Find("Sprites/Default");
                Material m = new Material(s);
                if (assetLibrary != null && assetLibrary.softSparkDiamond != null)
                    m.mainTexture = assetLibrary.softSparkDiamond.texture;
                pr.sharedMaterial = m;
            }
            ps.Play();
        }

        // =========================================================================
        // New Input System Helpers & Procedural Audio
        // =========================================================================

        private IEnumerator WaitForModalAdvance()
        {
            yield return new WaitForSecondsRealtime(0.28f);
            while (true)
            {
                if (WasAdvancePressedThisFrame()) yield break;
                yield return null;
            }
        }

        private static bool IsSkipOrAdvanceHeld()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.eKey.isPressed)) return true;
            if (Mouse.current != null && Mouse.current.leftButton.isPressed) return true;
            return false;
        }

        private static bool WasSkipPressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) return true;
            return false;
        }

        private static bool WasAdvancePressedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) return true;
            return false;
        }

        private void BuildRuntimeAudio()
        {
            _sfxParchment = BuildNoiseTone("Map1C_Parchment", 0.14f, 680f, 340f, 0.30f);
            _sfxSealChime = BuildChime("Map1C_SealBreak", 0.56f, 440f, 880f, 0.72f);
            _sfxAltarAwaken = BuildNoiseTone("Map1C_AltarAwaken", 0.85f, 150f, 68f, 0.70f);
        }

        private void PlaySfx(AudioClip clip, float vol, float pMin, float pMax)
        {
            if (clip == null) return;
            GameAudioManager.Instance?.PlayClipOneShot(clip, vol, pMin, pMax);
        }

        private static AudioClip BuildChime(string name, float dur, float hzA, float hzB, float amp)
        {
            const int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = (1f - Mathf.Exp(-t / 0.008f)) * Mathf.Exp(-t / (dur * 0.34f));
                buf[i] = Mathf.Clamp((Mathf.Sin(6.283185f * hzA * t) * 0.6f + Mathf.Sin(6.283185f * hzB * t) * 0.4f) * env * amp, -0.95f, 0.95f);
            }
            AudioClip c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(buf, 0);
            return c;
        }

        private static AudioClip BuildNoiseTone(string name, float dur, float f0, float f1, float amp)
        {
            const int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] buf = new float[n];
            float phase = 0f;
            uint seed = 4242u;
            for (int i = 0; i < n; i++)
            {
                float f = i / (float)n;
                float env = Mathf.Min(1f, f * 22f) * Mathf.Pow(1f - f, 2.0f);
                phase += 6.283185f * Mathf.Lerp(f0, f1, f) / sr;
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed & 0xFFFF) / 32768f) - 1f;
                buf[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.62f + noise * 0.32f) * env * amp, -0.95f, 0.95f);
            }
            AudioClip c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(buf, 0);
            return c;
        }
    }
}
