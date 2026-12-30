using System.Collections.Generic;
using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum BreakablePropKind
    {
        WoodenCrate = 0,
        ClayPot = 1,
        MinorCrystal = 2
    }

    /// <summary>
    /// Reusable destructible prop (wooden crate, clay pot, minor void crystal).
    /// Broken by Aren's 3-hit melee combo AND active skills without triggering lifesteal or hitstop inflation.
    /// Drops Gold (60%), regional material (12%), or small HP orb (15% when Aren HP < 75%) via WorldLootPickup/PickupOrb.
    /// Resets automatically on scene reload or Campfire rest (ResetAllInActiveScene).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BreakableProp : MonoBehaviour
    {
        private static readonly List<BreakableProp> _sceneProps = new List<BreakableProp>();
        private static AudioSource _sfxSource;
        private static AudioClip _woodBreakClip;
        private static AudioClip _potBreakClip;
        private static AudioClip _crystalBreakClip;
        private static Material _sharedParticleMat;

        [Header("Prop Configuration")]
        [SerializeField] private BreakablePropKind kind = BreakablePropKind.WoodenCrate;
        [SerializeField] private int maxHits = 1;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D solidCollider;

        private int _hitsRemaining;
        private bool _broken;
        private Vector3 _baseLocalPos;
        private float _shakeTimer;
        private Vector2 _shakeDir;
        private MaterialPropertyBlock _mpb;
        private float _flashTimer;

        public bool IsBroken => _broken;
        public BreakablePropKind Kind => kind;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sceneProps.Clear();
            _sfxSource = null;
            _woodBreakClip = null;
            _potBreakClip = null;
            _crystalBreakClip = null;
            _sharedParticleMat = null;
        }

        public static void ResetAllInActiveScene()
        {
            for (int i = _sceneProps.Count - 1; i >= 0; i--)
            {
                BreakableProp p = _sceneProps[i];
                if (p == null)
                {
                    _sceneProps.RemoveAt(i);
                    continue;
                }
                p.ResetProp();
            }
        }

        public void Configure(BreakablePropKind propKind, Sprite propSprite, int hitsToBreak = 1)
        {
            kind = propKind;
            maxHits = Mathf.Max(1, hitsToBreak);
            if (spriteRenderer == null)
            {
                if (!TryGetComponent<SpriteRenderer>(out spriteRenderer))
                    spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            if (propSprite != null) spriteRenderer.sprite = propSprite;
            spriteRenderer.sortingLayerName = "Y_Sorted";
            spriteRenderer.sortingOrder = 0;

            if (solidCollider == null)
            {
                BoxCollider2D bc;
                if (!TryGetComponent<BoxCollider2D>(out bc))
                    bc = gameObject.AddComponent<BoxCollider2D>();
                bc.isTrigger = false;
                bc.size = propKind == BreakablePropKind.WoodenCrate
                    ? new Vector2(0.46f, 0.30f)
                    : new Vector2(0.38f, 0.28f);
                bc.offset = new Vector2(0f, 0.16f);
                solidCollider = bc;
            }
            _hitsRemaining = maxHits;
        }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (solidCollider == null) solidCollider = GetComponent<Collider2D>();
            _baseLocalPos = transform.localPosition;
            _hitsRemaining = Mathf.Max(1, maxHits);
        }

        private void OnEnable()
        {
            if (!_sceneProps.Contains(this)) _sceneProps.Add(this);
        }

        private void OnDisable()
        {
            _sceneProps.Remove(this);
        }

        private void Update()
        {
            if (_broken) return;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float amp = (_shakeTimer / 0.06f) * 0.055f;
                float wave = Mathf.Sin(Time.time * 90f);
                transform.localPosition = _baseLocalPos + (Vector3)(_shakeDir * (amp * wave));
                if (_shakeTimer <= 0f)
                    transform.localPosition = _baseLocalPos;
            }

            if (_flashTimer > 0f && spriteRenderer != null)
            {
                _flashTimer -= Time.deltaTime;
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                spriteRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", _flashTimer > 0f ? new Color(1.5f, 1.5f, 1.4f, 1f) : Color.white);
                spriteRenderer.SetPropertyBlock(_mpb);
            }
        }

        public void TakePropHit(Vector2 hitDir)
        {
            if (_broken) return;

            _hitsRemaining--;
            _shakeDir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.right;
            _shakeTimer = 0.055f;
            _flashTimer = 0.05f;

            if (_hitsRemaining <= 0)
            {
                BreakOpen(hitDir);
            }
            else
            {
                PlayBreakSound(kind, 0.45f, 1.35f);
            }
        }

        public void ResetProp()
        {
            _broken = false;
            _hitsRemaining = Mathf.Max(1, maxHits);
            _shakeTimer = 0f;
            _flashTimer = 0f;
            transform.localPosition = _baseLocalPos;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                spriteRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", Color.white);
                spriteRenderer.SetPropertyBlock(_mpb);
            }
            if (solidCollider != null) solidCollider.enabled = true;
        }

        private void BreakOpen(Vector2 hitDir)
        {
            _broken = true;
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            if (solidCollider != null) solidCollider.enabled = false;

            PlayBreakSound(kind, 0.58f, Random.Range(0.92f, 1.12f));
            SpawnDebrisBurst(transform.position + new Vector3(0f, 0.25f, 0f), hitDir);
            SpawnRandomDrop();
        }

        private void SpawnRandomDrop()
        {
            Vector3 dropPos = transform.position + new Vector3(0f, 0.20f, 0f);

            // 60% chance: 1-3 Gold
            if (Random.value < 0.60f)
            {
                WorldLootPickup.SpawnGoldCoin(dropPos, Random.Range(1, 4), applyGoldBonus: true, autoCollectOnExit: false);
            }

            // 12% chance: regional crafting material
            if (Random.value < 0.12f)
            {
                string matId = kind == BreakablePropKind.WoodenCrate ? "mat_slime_gel" : "mat_crystal_shard";
                WorldLootPickup.SpawnItem(dropPos, matId, 1, autoCollectOnExit: false);
            }

            // 15% chance: small HP orb ONLY if Aren HP < 75%
            if (PlayerProgressState.HasInstance)
            {
                PlayerProgressState ps = PlayerProgressState.Instance;
                float hpRatio = ps.MaxHP > 0 ? (float)ps.CurrentHp / ps.MaxHP : 1f;
                if (hpRatio < 0.75f && Random.value < 0.15f)
                {
                    PickupOrb.Spawn(PickupOrbType.Hp, dropPos, 0);
                }
            }
        }

        private void SpawnDebrisBurst(Vector3 pos, Vector2 dir)
        {
            GameObject fxGo = new GameObject("BreakableDebrisFX");
            fxGo.transform.position = pos;
            ParticleSystem ps = fxGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.46f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 16;

            Color cA;
            Color cB;
            if (kind == BreakablePropKind.WoodenCrate)
            {
                cA = new Color(0.68f, 0.45f, 0.24f, 1f);
                cB = new Color(0.42f, 0.26f, 0.14f, 1f);
            }
            else if (kind == BreakablePropKind.ClayPot)
            {
                cA = new Color(0.76f, 0.44f, 0.32f, 1f);
                cB = new Color(0.48f, 0.26f, 0.20f, 1f);
            }
            else
            {
                cA = new Color(0.78f, 0.48f, 0.98f, 1f);
                cB = new Color(0.94f, 0.84f, 1.0f, 1f);
            }
            main.startColor = new ParticleSystem.MinMaxGradient(cA, cB);

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 9, 13) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f;

            // Unity 6 rule: ALL 9 velocity axes on TwoConstants!
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            float pushX = dir.sqrMagnitude > 0.001f ? dir.normalized.x * 0.6f : 0f;
            vel.x = new ParticleSystem.MinMaxCurve(pushX - 0.5f, pushX + 0.5f);
            vel.y = new ParticleSystem.MinMaxCurve(0.2f, 1.1f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer psr = fxGo.GetComponent<ParticleSystemRenderer>();
            psr.sortingLayerName = "Props_High";
            psr.sortingOrder = 4;
            if (_sharedParticleMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    _sharedParticleMat = new Material(sh);
                    _sharedParticleMat.name = "Mat_BreakableDebris_Runtime";
                }
            }
            if (_sharedParticleMat != null) psr.sharedMaterial = _sharedParticleMat;

            ps.Play();
            Destroy(fxGo, 0.9f);
        }

        private static void PlayBreakSound(BreakablePropKind k, float vol, float pitch)
        {
            if (GameAudioManager.Instance != null && (k == BreakablePropKind.WoodenCrate || k == BreakablePropKind.ClayPot))
            {
                float p = k == BreakablePropKind.ClayPot ? pitch * 1.24f : pitch;
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.PropBreakWood, Mathf.Clamp01(vol * 1.15f), p * 0.96f, p * 1.04f);
                return;
            }
            if (_sfxSource == null)
            {
                GameObject go = new GameObject("[BreakablePropAudio]");
                DontDestroyOnLoad(go);
                _sfxSource = go.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }

            AudioClip clip;
            if (k == BreakablePropKind.WoodenCrate)
            {
                if (_woodBreakClip == null) _woodBreakClip = MakeCrunchClip("wood_break", 0.14f, 170f, 0.7f);
                clip = _woodBreakClip;
            }
            else if (k == BreakablePropKind.ClayPot)
            {
                if (_potBreakClip == null) _potBreakClip = MakeCrunchClip("pot_break", 0.15f, 520f, 0.85f);
                clip = _potBreakClip;
            }
            else
            {
                if (_crystalBreakClip == null) _crystalBreakClip = MakeChimeClip("crystal_break", 0.22f, 1080f, 1620f);
                clip = _crystalBreakClip;
            }

            if (clip != null)
            {
                _sfxSource.pitch = pitch;
                _sfxSource.PlayOneShot(clip, vol);
            }
        }

        private static AudioClip MakeCrunchClip(string name, float dur, float toneHz, float noiseMix)
        {
            int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 22f);
                float tone = Mathf.Sin(2f * Mathf.PI * toneHz * (1f - t * 2f) * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * 0.65f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeChimeClip(string name, float dur, float f1, float f2)
        {
            int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 14f);
                float s = 0.5f * Mathf.Sin(2f * Mathf.PI * f1 * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f2 * t);
                data[i] = Mathf.Clamp(s * env * 0.45f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
