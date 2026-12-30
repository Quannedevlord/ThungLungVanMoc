using ThungLungVanMoc.Systems;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Frame-by-frame pixel sprite animator &amp; bespoke skill VFX dispatcher for Chapter 2 Whispering Forest monsters
    /// (BrambleStalker "Quái Rễ Gai" and SporeWispWraith "U Linh Bào Tử").
    /// Drives crisp 64 PPU multi-frame Idle / Walk / Windup / SkillCast / Hurt animations cleanly synced with RpgEnemyController.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(RpgEnemyController))]
    public sealed class Chapter2EnemyVisualAnimator : MonoBehaviour
    {
        [Header("Frame-by-Frame 64 PPU Sprite Sets")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite[] windupFrames;
        [SerializeField] private Sprite castFrame;
        [SerializeField] private Sprite hurtFrame;

        [Header("Skill VFX Sprites (32 PPU)")]
        [SerializeField] private Sprite thornSpikeVfxSprite;
        [SerializeField] private Sprite sporeOrbVfxSprite;
        [SerializeField] private Sprite sporeRingVfxSprite;

        [Header("Ambient Monster Aura Light")]
        [SerializeField] private Light2D auraLight;
        [SerializeField] private float baseLightIntensity = 0.42f;
        [SerializeField] private float idleFps = 5.5f;
        [SerializeField] private float walkFps = 8.5f;

        private SpriteRenderer _sr;
        private RpgEnemyController _enemy;
        private float _frameTimer;
        private int _frameIndex;
        private int _lastStateCode = -1;

        public void Configure(
            Sprite[] idle,
            Sprite[] walk,
            Sprite[] windup,
            Sprite cast,
            Sprite hurt,
            Sprite thornVfx,
            Sprite orbVfx,
            Sprite ringVfx,
            Light2D light2D,
            float lightIntensity)
        {
            idleFrames = idle;
            walkFrames = walk;
            windupFrames = windup;
            castFrame = cast;
            hurtFrame = hurt;
            thornSpikeVfxSprite = thornVfx;
            sporeOrbVfxSprite = orbVfx;
            sporeRingVfxSprite = ringVfx;
            auraLight = light2D;
            baseLightIntensity = lightIntensity;
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _enemy = GetComponent<RpgEnemyController>();
        }

        private void OnEnable()
        {
            if (_enemy != null)
            {
                _enemy.OnCustomArchetypeSkillCast -= HandleCustomSkillCast;
                _enemy.OnCustomArchetypeSkillCast += HandleCustomSkillCast;
            }
        }

        private void OnDisable()
        {
            if (_enemy != null)
            {
                _enemy.OnCustomArchetypeSkillCast -= HandleCustomSkillCast;
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _sr == null || _enemy == null) return;

            int code = _enemy.VisualStateCode;
            if (code != _lastStateCode)
            {
                _lastStateCode = code;
                _frameTimer = 0f;
                _frameIndex = 0;
            }

            float dt = Time.deltaTime;
            Sprite chosen = null;

            switch (code)
            {
                case 0: // Idle
                    chosen = PickCycling(idleFrames, idleFps, dt);
                    break;
                case 1: // Walk / Chase
                    chosen = PickCycling(walkFrames, walkFps, dt);
                    break;
                case 2: // Windup / Telegraph
                    if (windupFrames != null && windupFrames.Length > 0)
                    {
                        int idx = _enemy.StateProgress01 >= 0.52f && windupFrames.Length > 1 ? 1 : 0;
                        chosen = windupFrames[idx];
                    }
                    break;
                case 3: // Skill Cast Release
                    chosen = castFrame != null ? castFrame : (windupFrames != null && windupFrames.Length > 0 ? windupFrames[windupFrames.Length - 1] : null);
                    break;
                case 4: // Hurt / Stagger
                case 5: // Death
                    chosen = hurtFrame != null ? hurtFrame : (idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null);
                    break;
            }

            if (chosen != null && _sr.sprite != chosen)
            {
                _sr.sprite = chosen;
            }

            // Dynamic monster aura light surges bright during Windup & Skill Cast so players read attacks instantly!
            if (auraLight != null)
            {
                float targetI = code == 2 ? baseLightIntensity * (1.4f + _enemy.StateProgress01 * 0.9f)
                    : (code == 3 ? baseLightIntensity * 2.1f
                    : (code == 5 ? 0f : baseLightIntensity * (0.88f + 0.16f * Mathf.Sin(Time.time * 3.4f))));
                auraLight.intensity = Mathf.Lerp(auraLight.intensity, targetI, Mathf.Clamp01(dt * 12f));
            }
        }

        private Sprite PickCycling(Sprite[] frames, float fps, float dt)
        {
            if (frames == null || frames.Length == 0) return null;
            _frameTimer += dt;
            float interval = 1f / Mathf.Max(1f, fps);
            if (_frameTimer >= interval)
            {
                _frameTimer -= interval;
                _frameIndex = (_frameIndex + 1) % frames.Length;
            }
            return frames[_frameIndex % frames.Length];
        }

        private void HandleCustomSkillCast(EnemyArchetype type, Vector3 origin, Vector2 dir, float range, float width, int dmg)
        {
            if (type == EnemyArchetype.BrambleStalker)
            {
                Chapter2EnemySkillVfx.SpawnBrambleThornEruption(this, origin, dir, range, dmg, thornSpikeVfxSprite);
            }
            else if (type == EnemyArchetype.SporeWispWraith)
            {
                Chapter2EnemySkillVfx.SpawnSporeWraithNovaOrb(origin, dir, range, dmg, sporeOrbVfxSprite, sporeRingVfxSprite);
            }
        }
    }
}
