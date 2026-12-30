using System;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Reusable mid-range floating enemy AI &amp; frame-accurate animator for Mắt Tinh Thể (Enemy_CrystalEye).
    /// Plug-and-play alongside RpgEnemyController so Map 1C AND Map 2 (Rừng Thì Thầm) get native HP bar,
    /// damage numbers, EXP/HP orb drops, knockback, quest hooks &amp; respawn with zero extra wiring!
    /// - Anchored on the central crystal core across all 6/6/4/6 frames (Attack Frame 4 never teleports!).
    /// - Sinusoidal hover + soft dark oval ground shadow beneath + faint twilight Light2D (<= 0.25).
    /// - Telegraphed Attack: frames 0..2 charge glint + chime -> frame 3 fires shard bolt + vortex muzzle -> frames 4..5 recover.
    /// ZERO ??/??= on UnityEngine.Object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CrystalEyeEnemyBehavior : MonoBehaviour
    {
        private enum EyeState
        {
            Hover,
            ChargeAttack,
            ShootAndRecover,
            Hurt,
            DeathShatter
        }

        [Header("Sliced Crystal Eye Animation Frames (Core-Anchored, 64 PPU, Point)")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] hurtFrames;
        [SerializeField] private Sprite[] deathFrames;

        [Header("Projectile & FX Sprites")]
        [SerializeField] private Sprite projectileBoltSprite;
        [SerializeField] private Sprite muzzleVortexSprite;
        [SerializeField] private Sprite impactStarSprite;

        [Header("Ranged Combat & Hover Tuning")]
        [SerializeField] private float hoverBaseOffsetY = 0.72f;
        [SerializeField] private float hoverAmplitude = 0.14f;
        [SerializeField] private float hoverFrequency = 2.4f;
        [SerializeField] private float preferredMinRange = 4.2f;
        [SerializeField] private float preferredMaxRange = 6.5f;
        [SerializeField] private float aggroRange = 8.4f;
        [SerializeField] private float moveSpeed = 1.95f;
        [SerializeField] private float attackCooldown = 2.15f;
        [SerializeField] private int projectileDamage = 14;
        [SerializeField] private float projectileSpeed = 7.4f;
        [SerializeField] private float projectileMaxRange = 9.5f;

        private SpriteRenderer _sr;
        private SpriteRenderer _shadowSr;
        private Light2D _eyeLight;
        private AudioClip _chargeChime;
        private AudioClip _impactChime;
        private AudioClip _shatterClip;

        private EyeState _state = EyeState.Hover;
        private float _stateTimer;
        private float _cooldownTimer = 0.85f;
        private float _animClock;
        private float _strafeSign = 1f;
        private float _strafeFlipTimer = 2.4f;
        private bool _shotFired;
        private bool _facingRight = true;
        private Vector3 _homePos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Action _onDeathComplete;
        private Vector2 _lockedAimDir = Vector2.right;
        private Texture2D _shadowTex;
        private Sprite _shadowSprite;

        public void ConfigureSprites(
            Sprite[] idle, Sprite[] attack, Sprite[] hurt, Sprite[] death,
            Sprite bolt, Sprite vortex, Sprite impact)
        {
            idleFrames = idle;
            attackFrames = attack;
            hurtFrames = hurt;
            deathFrames = death;
            projectileBoltSprite = bolt;
            muzzleVortexSprite = vortex;
            impactStarSprite = impact;
        }

        public void ConfigureCombat(float speed, int dmg, float cooldown)
        {
            moveSpeed = Mathf.Max(0.8f, speed);
            projectileDamage = Mathf.Max(4, dmg);
            attackCooldown = Mathf.Max(1.0f, cooldown);
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _baseLocalScale = transform.localScale;
            _homePos = transform.position;
            _strafeSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _animClock = UnityEngine.Random.Range(0f, 3.14f);

            BuildGroundShadowAndLight();
            BuildRuntimeAudio();
            if (_sr != null && idleFrames != null && idleFrames.Length > 0 && idleFrames[0] != null)
                _sr.sprite = idleFrames[0];
        }

        private void OnDestroy()
        {
            if (_shadowSprite != null) Destroy(_shadowSprite);
            if (_shadowTex != null) Destroy(_shadowTex);
            if (_chargeChime != null) Destroy(_chargeChime);
            if (_impactChime != null) Destroy(_impactChime);
            if (_shatterClip != null) Destroy(_shatterClip);
        }

        private void BuildGroundShadowAndLight()
        {
            Transform existingShadow = transform.Find("CrystalEye_SoftShadow");
            GameObject shGo = existingShadow != null ? existingShadow.gameObject : new GameObject("CrystalEye_SoftShadow");
            if (existingShadow == null) shGo.transform.SetParent(transform, false);
            shGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            shGo.transform.localScale = new Vector3(0.92f, 0.44f, 1f);
            _shadowSr = shGo.GetComponent<SpriteRenderer>();
            if (_shadowSr == null) _shadowSr = shGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = CreateSoftOvalShadowSprite();
            _shadowSr.sortingLayerName = "GroundDetail";
            _shadowSr.sortingOrder = 4;
            _shadowSr.color = new Color(0.08f, 0.05f, 0.14f, 0.46f);

            Transform existingLight = transform.Find("CrystalEye_EyeLight2D");
            GameObject lGo = existingLight != null ? existingLight.gameObject : new GameObject("CrystalEye_EyeLight2D");
            if (existingLight == null) lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(0f, hoverBaseOffsetY, 0f);
            _eyeLight = lGo.GetComponent<Light2D>();
            if (_eyeLight == null) _eyeLight = lGo.AddComponent<Light2D>();
            _eyeLight.lightType = Light2D.LightType.Point;
            _eyeLight.color = new Color(0.45f, 0.78f, 0.94f, 1f);
            _eyeLight.intensity = 0.20f;
            _eyeLight.pointLightInnerRadius = 0.15f;
            _eyeLight.pointLightOuterRadius = 2.05f;
            _eyeLight.falloffIntensity = 0.75f;
        }

        public Vector2 TickCrystalEye(ArenPlayerController player, float dt, bool isSpawning, bool inHitStun, Vector2 knockbackVel)
        {
            _animClock += dt;
            if (_state == EyeState.DeathShatter)
            {
                TickDeathShatter(dt);
                return Vector2.zero;
            }

            // Gentle hover pulse on sprite offset (kept cleanly inside Y_Sorted via separate visual hover?)
            // Using child-free slight vertical bob on light & shadow contrast keeps sorting rock solid!
            float hoverY = hoverBaseOffsetY + Mathf.Sin(_animClock * hoverFrequency) * hoverAmplitude;
            if (_eyeLight != null)
                _eyeLight.transform.localPosition = new Vector3(0f, hoverY, 0f);
            if (_shadowSr != null)
            {
                float sF = 1.0f - 0.10f * Mathf.Sin(_animClock * hoverFrequency);
                _shadowSr.transform.localScale = new Vector3(0.92f * sF, 0.44f * sF, 1f);
                _shadowSr.enabled = !isSpawning;
            }

            if (isSpawning)
            {
                SetFrame(idleFrames, 0);
                return Vector2.zero;
            }

            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            _strafeFlipTimer -= dt;
            if (_strafeFlipTimer <= 0f)
            {
                _strafeFlipTimer = UnityEngine.Random.Range(1.8f, 3.4f);
                _strafeSign = -_strafeSign;
            }

            if (_state == EyeState.Hurt)
            {
                _stateTimer += dt;
                int f = Mathf.Clamp(Mathf.FloorToInt(_stateTimer / 0.08f), 0, (hurtFrames != null && hurtFrames.Length > 0) ? hurtFrames.Length - 1 : 0);
                SetFrame(hurtFrames, f);
                if (_stateTimer >= 0.30f)
                {
                    _state = EyeState.Hover;
                    _stateTimer = 0f;
                }
                return Vector2.zero;
            }

            if (_state == EyeState.ChargeAttack)
            {
                _stateTimer += dt;
                // Frames 0..2 over 0.68s charge anticipation!
                float prog = Mathf.Clamp01(_stateTimer / 0.68f);
                int f = Mathf.Clamp(Mathf.FloorToInt(prog * 3f), 0, 2);
                SetFrame(attackFrames, f);
                if (_eyeLight != null) _eyeLight.intensity = Mathf.Lerp(0.20f, 0.25f, prog);
                if (player != null && !player.IsDead && prog < 0.72f)
                {
                    Vector2 aim = (Vector2)(player.transform.position - transform.position) + new Vector2(0f, 0.35f);
                    if (aim.sqrMagnitude > 0.01f)
                    {
                        _lockedAimDir = aim.normalized;
                        SetFacing(aim.x >= 0f);
                    }
                }
                if (_stateTimer >= 0.68f)
                {
                    _state = EyeState.ShootAndRecover;
                    _stateTimer = 0f;
                    _shotFired = false;
                }
                return Vector2.zero;
            }

            if (_state == EyeState.ShootAndRecover)
            {
                _stateTimer += dt;
                if (!_shotFired)
                {
                    _shotFired = true;
                    FireShardBolt();
                }
                // Frame 3 (shooting!), then 4, then 5 recover over ~0.52s
                int f = _stateTimer < 0.20f ? 3 : (_stateTimer < 0.36f ? 4 : 5);
                SetFrame(attackFrames, f);
                if (_eyeLight != null) _eyeLight.intensity = Mathf.Lerp(0.25f, 0.18f, Mathf.Clamp01(_stateTimer / 0.52f));

                if (_stateTimer >= 0.52f)
                {
                    _state = EyeState.Hover;
                    _stateTimer = 0f;
                    _cooldownTimer = attackCooldown;
                }
                return Vector2.zero;
            }

            // Default: Hover / Kite / Mid-Range Strafe
            if (idleFrames != null && idleFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(_animClock * 6.5f) % idleFrames.Length;
                SetFrame(idleFrames, idx);
            }
            if (_eyeLight != null) _eyeLight.intensity = 0.18f + 0.04f * Mathf.Sin(_animClock * 3.0f);

            if (inHitStun && knockbackVel.sqrMagnitude > 0.05f) return Vector2.zero;
            if (player == null || player.IsDead) return Vector2.zero;

            Vector2 toPlayer = (Vector2)(player.transform.position - transform.position);
            float dist = toPlayer.magnitude;
            if (dist > aggroRange)
            {
                Vector2 toHome = (Vector2)(_homePos - transform.position);
                if (toHome.magnitude > 0.4f) return toHome.normalized * (moveSpeed * 0.55f);
                return Vector2.zero;
            }

            if (Mathf.Abs(toPlayer.x) > 0.12f) SetFacing(toPlayer.x >= 0f);

            // Start telegraphed ranged attack in comfortable mid-range
            if (_cooldownTimer <= 0f && dist <= preferredMaxRange + 1.0f && dist >= 1.6f)
            {
                BeginAttack(player);
                return Vector2.zero;
            }

            Vector2 dir = dist > 0.01f ? toPlayer / dist : Vector2.right;
            Vector2 perp = new Vector2(-dir.y, dir.x) * _strafeSign;
            if (dist < preferredMinRange - 0.6f)
            {
                // Drift back & strafe away smoothly so player must weave/roll in
                return (-dir * 0.78f + perp * 0.52f).normalized * moveSpeed;
            }
            if (dist > preferredMaxRange)
            {
                return (dir * 0.85f + perp * 0.25f).normalized * moveSpeed;
            }
            return perp * (moveSpeed * 0.52f);
        }

        private void BeginAttack(ArenPlayerController player)
        {
            _state = EyeState.ChargeAttack;
            _stateTimer = 0f;
            Vector2 aim = (Vector2)(player.transform.position - transform.position) + new Vector2(0f, 0.35f);
            _lockedAimDir = aim.sqrMagnitude > 0.01f ? aim.normalized : (_facingRight ? Vector2.right : Vector2.left);
            SetFacing(_lockedAimDir.x >= 0f);
            if (_chargeChime != null && GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayClipOneShot(_chargeChime, 0.68f, 0.96f, 1.05f);
        }

        private void FireShardBolt()
        {
            Vector3 muzzleOffset = new Vector3(_facingRight ? 0.56f : -0.56f, 0.06f, 0f);
            Vector3 muzzlePos = transform.position + muzzleOffset;

            if (muzzleVortexSprite != null)
            {
                GameObject vGo = new GameObject("CrystalEye_MuzzleVortex");
                vGo.transform.position = muzzlePos;
                CrystalEyeTransientFx fx = vGo.AddComponent<CrystalEyeTransientFx>();
                fx.Initialize(muzzleVortexSprite, 0.24f, 0.45f, 1.05f, 220f, new Color(0.92f, 0.88f, 1f, 0.86f));
            }

            if (projectileBoltSprite != null)
            {
                GameObject boltGo = new GameObject("CrystalEye_ShardBolt");
                boltGo.transform.position = muzzlePos;
                CrystalEyeProjectile proj = boltGo.AddComponent<CrystalEyeProjectile>();
                proj.Launch(_lockedAimDir, projectileSpeed, projectileDamage, projectileMaxRange,
                    projectileBoltSprite, impactStarSprite, _impactChime);
            }
        }

        public void NotifyDamaged(bool heavyOrCrit)
        {
            if (_state == EyeState.DeathShatter) return;
            // Heavy hits interrupt charge cleanly; regular hits flash hurt frames if not firing
            if (heavyOrCrit || _state == EyeState.Hover)
            {
                _state = EyeState.Hurt;
                _stateTimer = 0f;
                SetFrame(hurtFrames, 0);
            }
        }

        public void PlayDeathShatter(Action onComplete)
        {
            if (_state == EyeState.DeathShatter) return;
            _state = EyeState.DeathShatter;
            _stateTimer = 0f;
            _onDeathComplete = onComplete;
            if (_shadowSr != null) _shadowSr.enabled = false;
            if (_eyeLight != null) _eyeLight.intensity = 0.24f;
            if (_shatterClip != null && GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayClipOneShot(_shatterClip, 0.85f, 0.90f, 1.06f);
            SetFrame(deathFrames, 0);
        }

        private void TickDeathShatter(float dt)
        {
            _stateTimer += dt;
            int count = (deathFrames != null && deathFrames.Length > 0) ? deathFrames.Length : 1;
            const float total = 0.56f;
            float prog = Mathf.Clamp01(_stateTimer / total);
            int idx = Mathf.Clamp(Mathf.FloorToInt(prog * count), 0, count - 1);
            SetFrame(deathFrames, idx);
            if (_eyeLight != null) _eyeLight.intensity = 0.24f * (1f - prog);

            if (_stateTimer >= total)
            {
                Action cb = _onDeathComplete;
                _onDeathComplete = null;
                cb?.Invoke();
            }
        }

        private void Update()
        {
            if (_state == EyeState.DeathShatter)
            {
                TickDeathShatter(Time.deltaTime);
            }
        }

        public void ResetOnRespawn()
        {
            _state = EyeState.Hover;
            _stateTimer = 0f;
            _cooldownTimer = 0.85f;
            _onDeathComplete = null;
            transform.localScale = _baseLocalScale;
            if (_shadowSr != null) _shadowSr.enabled = true;
            SetFrame(idleFrames, 0);
        }

        private void SetFacing(bool right)
        {
            _facingRight = right;
            if (_sr != null) _sr.flipX = !right;
        }

        private void SetFrame(Sprite[] arr, int index)
        {
            if (_sr == null || arr == null || arr.Length == 0) return;
            int safe = Mathf.Clamp(index, 0, arr.Length - 1);
            if (arr[safe] != null) _sr.sprite = arr[safe];
        }

        private Sprite CreateSoftOvalShadowSprite()
        {
            if (_shadowSprite != null) return _shadowSprite;
            const int w = 32;
            const int h = 16;
            _shadowTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _shadowTex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - (w - 1) * 0.5f) / (w * 0.48f);
                    float ny = (y - (h - 1) * 0.5f) / (h * 0.48f);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = d > 1f ? 0f : (d > 0.65f ? 0.45f : 0.90f);
                    _shadowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _shadowTex.Apply(false, true);
            _shadowSprite = Sprite.Create(_shadowTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return _shadowSprite;
        }

        private void BuildRuntimeAudio()
        {
            _chargeChime = BuildTone("CrystalEye_Charge", 0.24f, 620f, 1180f, 0.42f);
            _impactChime = BuildTone("CrystalEye_Impact", 0.14f, 880f, 420f, 0.48f);
            _shatterClip = BuildShatter("CrystalEye_Shatter", 0.38f, 0.62f);
        }

        private static AudioClip BuildTone(string name, float dur, float f0, float f1, float amp)
        {
            const int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] buf = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Min(1f, t * 14f) * (1f - t * t);
                ph += 6.283185f * Mathf.Lerp(f0, f1, t) / sr;
                buf[i] = Mathf.Clamp((Mathf.Sin(ph) * 0.72f + Mathf.Sin(ph * 1.5f) * 0.28f) * env * amp, -0.95f, 0.95f);
            }
            AudioClip c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(buf, 0);
            return c;
        }

        private static AudioClip BuildShatter(string name, float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            float[] buf = new float[n];
            uint seed = 7919u;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t / 0.12f);
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed & 0xFFFF) / 32768f) - 1f;
                float chime = Mathf.Sin(6.283185f * 1320f * t) * 0.35f + Mathf.Sin(6.283185f * 980f * t) * 0.30f;
                buf[i] = Mathf.Clamp((noise * 0.45f + chime * 0.55f) * env * amp, -0.95f, 0.95f);
            }
            AudioClip c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(buf, 0);
            return c;
        }
    }
}
