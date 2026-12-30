using System.Collections;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Physical Seal Cage physically barricading Map 1C's Central Boss Teleport Altar until all 4 Seal Crystals break:
    /// - 4 weathered obsidian-amethyst rune shackle pillars anchored around the altar rim + subtle dark-violet dome.
    /// - Solid blocking CircleCollider2D (radius = 1.72u) so Aren literally cannot walk onto the pad while sealed!
    /// - Progressive dismantling: as each outer Seal Crystal breaks (1/4 -> 4/4), its matching shackle pillar
    ///   cracks, sparks with jade-gold dust, and dissolves. On 4/4, the dome shatters and collider disables!
    /// - Reload-persistent: initializes with the exact remaining shackles (4 - brokenSeals).
    /// ZERO ??/??= on UnityEngine.Object; ALL 9 ParticleSystem velocity axes on TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1CAltarSealCage : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private Vector3 altarCenter = new Vector3(0.5f, -0.5f, 0f);
        [SerializeField] private float blockingRadius = 1.72f;
        [SerializeField] private float interactRadius = 2.45f;

        private CircleCollider2D _blockingCol;
        private SpriteRenderer[] _pillarSrs = new SpriteRenderer[4];
        private SpriteRenderer[] _chainSrs = new SpriteRenderer[4];
        private SpriteRenderer _domeSr;
        private Map1CAssetLibrary _lib;
        private bool _domeBroken;
        private bool _playerInRange;
        private float _animTime;
        private float _lastLockedToast = -10f;
        private GUIStyle _promptStyle;

        private static readonly Vector3[] PillarOffsets =
        {
            new Vector3(-1.55f, -0.35f, 0f), // 0: West
            new Vector3( 1.55f, -0.35f, 0f), // 1: East
            new Vector3( 1.18f,  0.92f, 0f), // 2: NE
            new Vector3(-1.18f,  0.92f, 0f)  // 3: NW
        };

        public bool IsSealed => _blockingCol != null && _blockingCol.enabled;

        public void InitializeRuntime(Map1CAssetLibrary lib)
        {
            _lib = lib;
            transform.position = altarCenter;

            _blockingCol = GetComponent<CircleCollider2D>();
            if (_blockingCol == null) _blockingCol = gameObject.AddComponent<CircleCollider2D>();
            _blockingCol.isTrigger = false;
            _blockingCol.radius = blockingRadius;

            BuildVisuals();
            SyncFromProgress(animateBreakIndex: -1);
        }

        private void BuildVisuals()
        {
            // Clean rebuild guard for idempotency
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            Sprite pillarSp = (_lib != null && _lib.altarSealShacklePillar != null) ? _lib.altarSealShacklePillar : null;
            Sprite domeSp = (_lib != null && _lib.altarSealDome != null) ? _lib.altarSealDome : null;
            Sprite linkSp = (_lib != null && _lib.softSparkDiamond != null) ? _lib.softSparkDiamond : EnemyVfxFactory.PixelDotSprite;

            for (int i = 0; i < 4; i++)
            {
                GameObject pGo = new GameObject($"SealCage_Pillar_{i}");
                pGo.transform.SetParent(transform, false);
                pGo.transform.localPosition = PillarOffsets[i];
                SpriteRenderer psr = pGo.AddComponent<SpriteRenderer>();
                psr.sprite = pillarSp;
                psr.sortingLayerName = "Y_Sorted";
                psr.sortingOrder = 0;
                psr.spriteSortPoint = SpriteSortPoint.Pivot;
                psr.flipX = (i == 1 || i == 2); // Iron shackle loop always faces INWARD toward the dome!
                _pillarSrs[i] = psr;

                // Subtle curved iron/amethyst chain segment linking pillar top -> dome center
                Vector3 from = PillarOffsets[i] + new Vector3(0f, 0.56f, 0f);
                Vector3 to = new Vector3(0f, 0.52f, 0f);
                Vector3 mid = (from + to) * 0.5f + new Vector3(0f, 0.14f, 0f);
                float dist = Vector2.Distance(from, to);
                float ang = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;

                GameObject cGo = new GameObject($"SealCage_Chain_{i}");
                cGo.transform.SetParent(transform, false);
                cGo.transform.localPosition = mid;
                cGo.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                cGo.transform.localScale = new Vector3(dist * 0.92f, 0.12f, 1f);
                SpriteRenderer csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = linkSp;
                csr.sortingLayerName = "AtmosphereFX";
                csr.sortingOrder = 6;
                csr.color = new Color(0.56f, 0.42f, 0.72f, 0.62f);
                _chainSrs[i] = csr;
            }

            GameObject dGo = new GameObject("SealCage_DomeBarrier");
            dGo.transform.SetParent(transform, false);
            dGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            dGo.transform.localScale = new Vector3(1.16f, 1.06f, 1f);
            _domeSr = dGo.AddComponent<SpriteRenderer>();
            _domeSr.sprite = domeSp;
            _domeSr.sortingLayerName = "AtmosphereFX";
            _domeSr.sortingOrder = 5;
            _domeSr.color = new Color(0.92f, 0.88f, 1f, 0.42f);
        }

        public void SyncFromProgress(int animateBreakIndex)
        {
            PlayerProgressState stats = PlayerProgressState.HasInstance ? PlayerProgressState.Instance : null;
            int brokenCount = 0;
            for (int i = 0; i < 4; i++)
            {
                bool broken = stats != null && stats.IsMap1CSealBroken(i);
                if (broken) brokenCount++;

                if (i == animateBreakIndex && broken)
                {
                    StartCoroutine(DissolveShackleRoutine(i));
                }
                else
                {
                    if (_pillarSrs[i] != null) _pillarSrs[i].gameObject.SetActive(!broken);
                    if (_chainSrs[i] != null) _chainSrs[i].gameObject.SetActive(!broken);
                }
            }

            bool allBroken = (stats != null && stats.Map1CAllSealsBroken) || brokenCount >= 4;
            if (allBroken)
            {
                if (!_domeBroken && animateBreakIndex >= 0)
                {
                    _domeBroken = true;
                    StartCoroutine(ShatterDomeRoutine());
                }
                else
                {
                    _domeBroken = true;
                    if (_domeSr != null) _domeSr.gameObject.SetActive(false);
                    if (_blockingCol != null) _blockingCol.enabled = false;
                }
            }
            else
            {
                _domeBroken = false;
                if (_domeSr != null) _domeSr.gameObject.SetActive(true);
                if (_blockingCol != null) _blockingCol.enabled = true;
            }
        }

        private IEnumerator DissolveShackleRoutine(int idx)
        {
            SpriteRenderer psr = _pillarSrs[idx];
            SpriteRenderer csr = _chainSrs[idx];
            if (psr != null) SpawnDissolveDust(psr.transform.position + new Vector3(0f, 0.48f, 0f), 14);
            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.08f, 0.14f);

            float t = 0f;
            const float dur = 0.55f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                if (psr != null)
                    psr.color = Color.Lerp(new Color(0.95f, 0.80f, 0.44f, 1f), new Color(0.95f, 0.80f, 0.44f, 0f), u);
                if (csr != null)
                    csr.color = new Color(0.95f, 0.80f, 0.44f, 0.65f * (1f - u));
                yield return null;
            }
            if (psr != null) psr.gameObject.SetActive(false);
            if (csr != null) csr.gameObject.SetActive(false);
        }

        private IEnumerator ShatterDomeRoutine()
        {
            if (_domeSr != null)
            {
                SpawnDissolveDust(_domeSr.transform.position, 24);
                float t = 0f;
                const float dur = 0.72f;
                Vector3 baseSc = _domeSr.transform.localScale;
                while (t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    _domeSr.transform.localScale = baseSc * Mathf.Lerp(1f, 1.24f, u);
                    _domeSr.color = new Color(0.95f, 0.82f, 0.52f, 0.52f * (1f - u));
                    yield return null;
                }
                _domeSr.gameObject.SetActive(false);
            }
            if (_blockingCol != null) _blockingCol.enabled = false;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            _animTime += Time.deltaTime;

            bool sealedNow = IsSealed;
            ArenPlayerController p = ArenPlayerController.Instance;
            _playerInRange = sealedNow && p != null && !p.IsDead &&
                             Vector2.Distance(p.transform.position, transform.position) <= interactRadius;

            if (sealedNow && _domeSr != null && _domeSr.gameObject.activeSelf)
            {
                float breathe = 0.82f + 0.18f * Mathf.Sin(_animTime * 2.0f);
                _domeSr.color = new Color(0.90f, 0.86f, 1f, 0.40f * breathe);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!IsSealed) return;
            if (collision.collider.GetComponentInParent<ArenPlayerController>() == null) return;
            ShowLockedToast();
        }

        public bool CanInteract(ArenPlayerController player) =>
            IsSealed && !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen &&
            !Map1CTempleGateController.IsPlayingCutscene && !Map1CTempleGateController.IsAnyModalOpen;

        public string GetInteractPrompt()
        {
            int rem = Map1CTempleGateController.ActiveInstance != null
                ? Map1CTempleGateController.ActiveInstance.RemainingSealCount
                : Mathf.Clamp(4 - (PlayerProgressState.HasInstance ? PlayerProgressState.Instance.Map1CBrokenSealCount : 0), 0, 4);
            return $"[Phong Ấn] Còn {rem}/4 Ấn Tinh Thể";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            ShowLockedToast();
        }

        private void ShowLockedToast()
        {
            if (Time.unscaledTime - _lastLockedToast < 2.2f) return;
            _lastLockedToast = Time.unscaledTime;
            int rem = Map1CTempleGateController.ActiveInstance != null
                ? Map1CTempleGateController.ActiveInstance.RemainingSealCount
                : Mathf.Clamp(4 - (PlayerProgressState.HasInstance ? PlayerProgressState.Instance.Map1CBrokenSealCount : 0), 0, 4);
            GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
            EscMenuHud.ShowToast(
                $"Phong ấn còn {rem}/4 Ấn Tinh Thể — hãy phá đủ 4 ấn quanh hai hồ xanh và rừng phía Bắc để giải khóa Trận Đồ!",
                3.4f);
        }

        private void SpawnDissolveDust(Vector3 pos, int count)
        {
            GameObject go = new GameObject("Map1C_AltarCageDissolve");
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 0.80f, 0.44f, 0.92f),
                new Color(0.45f, 0.84f, 0.84f, 0.80f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 4, 32)) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.35f;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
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
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.16f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 22;
                Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (s == null) s = Shader.Find("Sprites/Default");
                Material m = new Material(s);
                if (_lib != null && _lib.softSparkDiamond != null)
                    m.mainTexture = _lib.softSparkDiamond.texture;
                pr.sharedMaterial = m;
            }
            ps.Play();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !IsSealed || !_playerInRange || EscMenuHud.IsMenuOpen ||
                DialogueBoxHud.IsDialogueOpen || Map1CTempleGateController.IsPlayingCutscene ||
                Map1CTempleGateController.IsAnyModalOpen)
                return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.95f, 0.90f, 0.78f, 1f);
            }
            string txt = GetInteractPrompt();
            float w = Mathf.Clamp(txt.Length * 9.5f + 36f, 240f, 400f);
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 34f), txt, _promptStyle);
        }
    }
}
