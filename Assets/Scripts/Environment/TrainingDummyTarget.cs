using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Hittable Training Yard dummy target (auto-attached at runtime to TrainingDummy_* objects in Map1A_MocKhe).
    /// Lets players practice basic combos and all 5 Active Skills right next to the village campfire
    /// with crisp wood wobble, flash, sparks, floating damage numbers, and a compact rolling 3.0s DPS pill!
    /// Never dies and never grants lifesteal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingDummyTarget : MonoBehaviour
    {
        private struct HitSample
        {
            public float time;
            public int damage;
        }

        private const float DpsWindowSeconds = 3.0f;
        private const float DpsIdleFadeDelay = 2.5f;

        private SpriteRenderer _sr;
        private Vector3 _baseScale = Vector3.one;
        private Quaternion _baseRot = Quaternion.identity;
        private Color _baseColor = Color.white;
        private float _wobbleTimer;
        private float _wobbleSign = 1f;
        private float _flashTimer;
        private Vector2 _scaleSpring = Vector2.one;

        private readonly List<HitSample> _hitSamples = new List<HitSample>(24);
        private float _lastHitTime = -10f;
        private CanvasGroup _dpsGroup;
        private Text _dpsText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToSceneDummies();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AttachToSceneDummies();
        }

        public static void AttachToSceneDummies()
        {
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null) continue;
                string n = t.name;
                if (!n.StartsWith("TrainingDummy", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (t.GetComponent<TrainingDummyTarget>() != null) continue;

                // Ensure dummy has a Collider2D so melee & skill overlaps detect it reliably
                if (t.GetComponentInChildren<Collider2D>() == null)
                {
                    BoxCollider2D col = t.gameObject.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(0.70f, 0.85f);
                    col.offset = new Vector2(0f, 0.42f);
                }

                t.gameObject.AddComponent<TrainingDummyTarget>();
            }
        }

        private void Awake()
        {
            _sr = GetComponentInChildren<SpriteRenderer>();
            _baseScale = transform.localScale;
            _baseRot = transform.localRotation;
            if (_sr != null) _baseColor = _sr.color;
        }

        public void TakeDummyDamage(int damage, Vector2 hitDir, bool isHeavyOrCrit)
        {
            int applied = Mathf.Max(1, damage);
            _wobbleSign = hitDir.x >= 0f ? -1f : 1f;
            _wobbleTimer = isHeavyOrCrit ? 0.34f : 0.24f;
            _flashTimer = isHeavyOrCrit ? 0.11f : 0.08f;
            _scaleSpring = isHeavyOrCrit ? new Vector2(1.14f, 0.88f) : new Vector2(1.08f, 0.93f);

            if (_sr != null) _sr.color = new Color(1.0f, 0.86f, 0.62f, 1f);

            Vector2 dir = hitDir.sqrMagnitude > 0.01f ? hitDir.normalized : Vector2.right;
            CombatFeelManager cfm = CombatFeelManager.Instance;
            cfm.TriggerHitstop(isHeavy: isHeavyOrCrit);
            cfm.TriggerCameraShake(dir, isHeavyOrCrit ? 0.09f : 0.055f, 0.09f);
            cfm.SpawnHitSparks(transform.position + new Vector3(0f, 0.45f, 0f), dir, isCrit: isHeavyOrCrit);
            cfm.SpawnDustBurst(transform.position + new Vector3(0f, 0.08f, 0f), -dir, count: isHeavyOrCrit ? 4 : 2, sizeMult: 0.65f);
            cfm.RegisterCombatHit(transform, transform.position + new Vector3(0f, 0.55f, 0f), applied, isBoss: false, isCrit: isHeavyOrCrit);
            GameAudioManager.Instance?.PlayCombatHit(isHeavyOrCrit);

            float now = Time.time;
            _lastHitTime = now;
            _hitSamples.Add(new HitSample { time = now, damage = applied });
            EnsureDpsPillUi();
            RefreshDpsText(now);
        }

        private void EnsureDpsPillUi()
        {
            if (_dpsGroup != null) return;
            GameObject cGo = new GameObject("Dummy_DPS_WorldCanvas");
            cGo.transform.SetParent(transform, false);
            cGo.transform.localPosition = new Vector3(0f, 1.34f, 0f);
            cGo.transform.localScale = new Vector3(0.01f, 0.01f, 1f);

            Canvas c = cGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingLayerName = "AtmosphereFX";
            c.sortingOrder = 26;
            RectTransform crt = (RectTransform)cGo.transform;
            crt.sizeDelta = new Vector2(140f, 36f);

            _dpsGroup = cGo.AddComponent<CanvasGroup>();
            _dpsGroup.alpha = 0f;
            _dpsGroup.interactable = false;
            _dpsGroup.blocksRaycasts = false;

            GameObject bgGo = new GameObject("Pill", typeof(RectTransform));
            bgGo.transform.SetParent(cGo.transform, false);
            RectTransform brt = (RectTransform)bgGo.transform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            Image bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.11f, 0.08f, 0.90f);
            bg.raycastTarget = false;
            Outline ol = bgGo.AddComponent<Outline>();
            ol.effectColor = new Color(0.84f, 0.66f, 0.34f, 0.85f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject txtGo = new GameObject("Txt", typeof(RectTransform));
            txtGo.transform.SetParent(bgGo.transform, false);
            RectTransform trt = (RectTransform)txtGo.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(4f, 2f);
            trt.offsetMax = new Vector2(-4f, -2f);
            _dpsText = txtGo.AddComponent<Text>();
            _dpsText.font = GameFontProvider.UiBoldFont;
            _dpsText.fontSize = 18;
            _dpsText.fontStyle = FontStyle.Bold;
            _dpsText.alignment = TextAnchor.MiddleCenter;
            _dpsText.color = new Color(0.96f, 0.84f, 0.44f, 1f);
            _dpsText.raycastTarget = false;
        }

        private void RefreshDpsText(float now)
        {
            if (_dpsText == null) return;
            for (int i = _hitSamples.Count - 1; i >= 0; i--)
            {
                if (now - _hitSamples[i].time > DpsWindowSeconds)
                    _hitSamples.RemoveAt(i);
            }
            if (_hitSamples.Count == 0) return;

            int sum = 0;
            float earliest = now;
            for (int i = 0; i < _hitSamples.Count; i++)
            {
                sum += _hitSamples[i].damage;
                if (_hitSamples[i].time < earliest) earliest = _hitSamples[i].time;
            }
            float span = _hitSamples.Count <= 1 ? 1.0f : Mathf.Max(0.65f, now - earliest);
            int dps = Mathf.Max(1, Mathf.RoundToInt(sum / span));
            _dpsText.text = $"DPS: {dps}";
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _sr != null)
                    _sr.color = _baseColor;
            }

            if (_wobbleTimer > 0f)
            {
                _wobbleTimer = Mathf.Max(0f, _wobbleTimer - dt);
                float env = _wobbleTimer / 0.34f;
                float angle = Mathf.Sin(_wobbleTimer * 44f) * 14f * env * _wobbleSign;
                transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, angle);
            }
            else if (transform.localRotation != _baseRot)
            {
                transform.localRotation = _baseRot;
            }

            if ((_scaleSpring - Vector2.one).sqrMagnitude > 0.0001f)
            {
                float k = 1f - Mathf.Exp(-22f * dt);
                _scaleSpring = Vector2.Lerp(_scaleSpring, Vector2.one, k);
                if ((_scaleSpring - Vector2.one).sqrMagnitude <= 0.0002f) _scaleSpring = Vector2.one;
                transform.localScale = new Vector3(_baseScale.x * _scaleSpring.x, _baseScale.y * _scaleSpring.y, _baseScale.z);
            }

            if (_dpsGroup != null)
            {
                float since = Time.time - _lastHitTime;
                if (since <= DpsIdleFadeDelay)
                {
                    RefreshDpsText(Time.time);
                    _dpsGroup.alpha = Mathf.MoveTowards(_dpsGroup.alpha, 1f, dt * 10f);
                }
                else
                {
                    _dpsGroup.alpha = Mathf.MoveTowards(_dpsGroup.alpha, 0f, dt * 1.6f);
                }
            }
        }

        private void OnDisable()
        {
            if (_sr != null) _sr.color = _baseColor;
            transform.localRotation = _baseRot;
            transform.localScale = _baseScale;
        }
    }
}
