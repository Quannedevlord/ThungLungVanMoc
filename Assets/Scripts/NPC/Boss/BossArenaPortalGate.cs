using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// Void energy seal placed on Map 1D's return portal (Portal_To_Map1C / South_Teleport_Dais).
    /// - Locks the return portal while Boss_Guardian is alive with a pulsing crimson-violet seal visual.
    /// - Dissolves dramatically and activates Teleport_Dais_Purified once the boss is defeated.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossArenaPortalGate : MonoBehaviour
    {
        [SerializeField] private ScenePortalTrigger portalTrigger;
        [SerializeField] private GameObject purifiedDaisOverlay;
        [SerializeField] private string lockedMessage = "Kết giới Hộ Vệ đang phong tỏa Trận Đồ! Hãy đánh bại Hộ Vệ Cổ Điện.";

        private SpriteRenderer _outerSealSr;
        private SpriteRenderer _innerSealSr;
        private SpriteRenderer _pillarRingSr;
        private Light2D _sealLight;
        private bool _isLocked;
        private bool _dissolving;
        private float _dissolveElapsed;
        private float _animTime;

        private const float DissolveDuration = 0.95f;

        public bool IsLocked => _isLocked;

        public void Configure(ScenePortalTrigger trigger, GameObject purifiedOverlay)
        {
            portalTrigger = trigger;
            purifiedDaisOverlay = purifiedOverlay;
        }

        private void Awake()
        {
            if (portalTrigger == null && !TryGetComponent<ScenePortalTrigger>(out portalTrigger))
            {
                portalTrigger = FindFirstObjectByType<ScenePortalTrigger>();
            }
            if (purifiedDaisOverlay == null)
            {
                GameObject found = GameObject.Find("Teleport_Dais_Purified");
                if (found != null) purifiedDaisOverlay = found;
            }
            EnsureVisuals();
        }

        private void Start()
        {
            // Non-destructive Chapter 2 exit-gate hook attached dynamically on Map 1D's North Shrine
            Chapter2PortalGate.EnsureInMap1D();

            BossGuardianConfig cfg = BossGuardianConfig.LoadOrDefault();
            bool alreadyDefeated = PlayerProgressState.HasInstance && PlayerProgressState.Instance.IsBossDefeated(cfg.bossId);
            if (alreadyDefeated)
            {
                SetLocked(false, immediate: true);
                return;
            }

            // Keep return portal unlocked while Boss is still Dormant (without premature purified glow);
            // BossGuardianController seals it cleanly once Boss wakes into combat!
            BossGuardianController boss = BossGuardianController.ActiveInstance;
            if (boss == null) boss = FindFirstObjectByType<BossGuardianController>();
            if (boss != null && boss.CurrentState == BossGuardianController.BossState.Dormant)
            {
                SetDormantOpen();
            }
            else
            {
                SetLocked(true, immediate: true);
            }
        }

        /// <summary>
        /// Keeps the return portal walkable while Boss is still a dormant kneeling statue,
        /// without prematurely activating the post-victory purified dais glow.
        /// </summary>
        public void SetDormantOpen()
        {
            _isLocked = false;
            _dissolving = false;
            _dissolveElapsed = 0f;
            EnsureVisuals();

            if (portalTrigger != null)
            {
                portalTrigger.SetLocked(false, lockedMessage);
            }
            SetSealActive(false);
            if (purifiedDaisOverlay != null) purifiedDaisOverlay.SetActive(false);
        }

        public void SetLocked(bool locked, bool immediate = false)
        {
            _isLocked = locked;
            EnsureVisuals();

            if (portalTrigger != null)
            {
                portalTrigger.SetLocked(locked, lockedMessage);
            }

            if (locked)
            {
                _dissolving = false;
                _dissolveElapsed = 0f;
                SetSealActive(true);
                if (purifiedDaisOverlay != null) purifiedDaisOverlay.SetActive(false);
            }
            else
            {
                if (purifiedDaisOverlay != null) purifiedDaisOverlay.SetActive(true);
                Chapter2PortalGate.EnsureInMap1D();
                if (immediate)
                {
                    _dissolving = false;
                    SetSealActive(false);
                }
                else
                {
                    _dissolving = true;
                    _dissolveElapsed = 0f;
                    BossTelegraphVfx.SpawnBossShockwaveVfx(
                        transform.position + new Vector3(0f, 0.1f, 0f),
                        radius: 2.6f,
                        primaryColor: new Color(0.75f, 0.96f, 1.0f, 0.94f), // #BFF5FF purified glow
                        accentColor: new Color(0.95f, 0.92f, 1.0f, 0.88f),
                        shakeIntensity: 0.12f,
                        cfg: BossGuardianConfig.LoadOrDefault());
                }
            }
        }

        private void Update()
        {
            if (!_isLocked && !_dissolving) return;

            float dt = Time.deltaTime;
            _animTime += dt;

            if (_dissolving)
            {
                _dissolveElapsed += dt;
                float t = Mathf.Clamp01(_dissolveElapsed / DissolveDuration);
                float inv = 1f - t;
                float expand = Mathf.Lerp(1f, 1.65f, t);

                if (_outerSealSr != null)
                {
                    _outerSealSr.transform.localScale = new Vector3(2.25f * expand, 2.25f * expand, 1f);
                    _outerSealSr.transform.Rotate(0f, 0f, 140f * dt);
                    _outerSealSr.color = new Color(0.75f, 0.96f, 1.0f, 0.85f * inv);
                }
                if (_innerSealSr != null)
                {
                    _innerSealSr.transform.localScale = new Vector3(1.52f * expand, 1.52f * expand, 1f);
                    _innerSealSr.transform.Rotate(0f, 0f, -190f * dt);
                    _innerSealSr.color = new Color(1f, 0.92f, 1f, 0.72f * inv);
                }
                if (_pillarRingSr != null)
                {
                    _pillarRingSr.transform.localScale = new Vector3(1.10f * expand, 1.10f * expand, 1f);
                    _pillarRingSr.color = new Color(0.65f, 0.95f, 1f, 0.35f * inv);
                }
                if (_sealLight != null)
                {
                    _sealLight.intensity = 0.85f * inv;
                }

                if (t >= 1f)
                {
                    _dissolving = false;
                    SetSealActive(false);
                }
                return;
            }

            float pulse = 0.84f + 0.16f * Mathf.Sin(_animTime * 2.6f);
            if (_outerSealSr != null)
            {
                _outerSealSr.transform.Rotate(0f, 0f, 22f * dt);
                float os = 2.25f * (0.97f + 0.03f * pulse);
                _outerSealSr.transform.localScale = new Vector3(os, os, 1f);
                _outerSealSr.color = new Color(0.56f, 0.11f, 0.23f, 0.72f * pulse); // #8F1D3A wine-crimson
            }
            if (_innerSealSr != null)
            {
                _innerSealSr.transform.Rotate(0f, 0f, -34f * dt);
                _innerSealSr.color = new Color(0.42f, 0.25f, 0.63f, 0.60f * pulse); // #6B3FA0 deep royal plum
            }
            if (_pillarRingSr != null)
            {
                _pillarRingSr.transform.Rotate(0f, 0f, 48f * dt);
                float cs = 0.96f * (0.95f + 0.05f * pulse);
                _pillarRingSr.transform.localScale = new Vector3(cs, cs, 1f);
                _pillarRingSr.color = new Color(0.66f, 0.20f, 0.36f, 0.36f * pulse); // #A8325C
            }
            if (_sealLight != null)
            {
                _sealLight.intensity = 0.52f + 0.14f * Mathf.Sin(_animTime * 2.6f);
            }
        }

        private void EnsureVisuals()
        {
            if (_outerSealSr != null) return;

            BossGuardianConfig cfg = BossGuardianConfig.LoadOrDefault();
            Sprite runeRing = BossTelegraphVfx.GetRuneRingSprite(cfg);

            // Contained strictly inside the South Teleport Dais footprint (pure 1:1 circular Z-rotation, zero tall vertical beam)
            _outerSealSr = CreateChildSprite("VoidSeal_OuterRing", runeRing, "GroundDetail", 12, new Vector3(0f, 0.04f, 0f), new Vector3(2.25f, 2.25f, 1f));
            _innerSealSr = CreateChildSprite("VoidSeal_InnerRing", runeRing, "GroundDetail", 13, new Vector3(0f, 0.04f, 0f), new Vector3(1.52f, 1.52f, 1f));
            _pillarRingSr = CreateChildSprite("VoidSeal_CoreGlyph", runeRing, "GroundDetail", 14, new Vector3(0f, 0.04f, 0f), new Vector3(0.96f, 0.96f, 1f));

            GameObject lightGo = new GameObject("VoidSeal_Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            _sealLight = lightGo.AddComponent<Light2D>();
            _sealLight.lightType = Light2D.LightType.Point;
            _sealLight.color = new Color(0.66f, 0.20f, 0.36f, 1f); // #A8325C wine-crimson
            _sealLight.intensity = 0.55f;
            _sealLight.pointLightInnerRadius = 0.35f;
            _sealLight.pointLightOuterRadius = 2.45f;
            _sealLight.falloffIntensity = 0.68f;
        }

        private SpriteRenderer CreateChildSprite(string childName, Sprite sp, string sortingLayer, int order, Vector3 localPos, Vector3 localScale)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null) go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            if (!go.TryGetComponent<SpriteRenderer>(out var sr))
            {
                sr = go.AddComponent<SpriteRenderer>();
            }
            sr.sprite = sp;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            if (EnemyVfxFactory.UnlitSpriteMaterial != null) sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            return sr;
        }

        private void SetSealActive(bool active)
        {
            if (_outerSealSr != null) _outerSealSr.gameObject.SetActive(active);
            if (_innerSealSr != null) _innerSealSr.gameObject.SetActive(active);
            if (_pillarRingSr != null) _pillarRingSr.gameObject.SetActive(active);
            if (_sealLight != null) _sealLight.enabled = active;
        }
    }
}
