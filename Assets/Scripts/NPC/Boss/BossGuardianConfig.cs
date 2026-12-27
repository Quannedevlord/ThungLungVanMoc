using UnityEngine;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// Tunable configuration and plug-and-play visual/audio override slots for Map 1D's
    /// 2-phase Soulslike boss ("Hộ Vệ Cổ Điện").
    ///
    /// Leave Sprite/AudioClip fields unassigned to use the built-in procedural 64 PPU pixel-art
    /// multi-part silhouettes, crisp telegraph VFX, and Chapter1AudioLibrary SFX fallbacks.
    /// Drop real hand-drawn PNG sprites or custom AudioClips into Assets/Resources/BossGuardianConfig.asset
    /// at any time without changing code.
    /// </summary>
    [CreateAssetMenu(fileName = "BossGuardianConfig", menuName = "ThungLungVanMoc/Boss Guardian Config")]
    public sealed class BossGuardianConfig : ScriptableObject
    {
        private static BossGuardianConfig _runtimeFallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _runtimeFallback = null;
        }

        public static BossGuardianConfig LoadOrDefault()
        {
            BossGuardianConfig loaded = Resources.Load<BossGuardianConfig>("BossGuardianConfig");
            if (loaded != null) return loaded;

            if (_runtimeFallback == null)
            {
                _runtimeFallback = CreateInstance<BossGuardianConfig>();
                _runtimeFallback.name = "BossGuardianConfig_RuntimeDefault";
            }
            return _runtimeFallback;
        }

        [Header("Identity & Progression")]
        public string bossId = "boss_guardian_map1d";
        public string phase1Title = "Hộ Vệ Cổ Điện";
        public string phase2Title = "Hộ Vệ Cổ Điện — Sương Rỗng Thức Tỉnh";
        [Min(100)] public int maxHp = 2000;
        [Range(0.15f, 0.85f)] public float phase2HpThreshold = 0.50f;
        [Range(0.08f, 0.45f)] public float enrageHpThreshold = 0.25f;
        [Min(0)] public int expReward = 650;
        [Range(0, 8)] public int hpOrbDropCount = 4;

        [Header("Movement, Scale & Aggro")]
        [Min(0.5f)] public float phase1MoveSpeed = 2.65f;
        [Range(1.05f, 1.85f)] public float phase2SpeedMultiplier = 1.32f;
        [Min(3f)] public float aggroRadius = 15.0f;
        [Range(0.6f, 2.0f)] public float visualScaleMultiplier = 1.42f;
        [Min(0.1f)] public float introDuration = 1.15f;

        [Header("Dormant Awakening & Cutscenes (Intro / Outro)")]
        [Tooltip("Expected 160x160 @ 64 PPU, pivot Bottom-Center (0.5, 0.0875).")]
        public Sprite dormantStatueSprite;
        [Tooltip("Expected 512x512 @ 100 PPU, pivot Bottom-Center (0.5, 0.0).")]
        public Sprite bossPortraitSprite;
        [Min(1.5f)] public float wakeRadius = 3.5f;
        public string bossTitleText = "HỘ VỆ CỔ ĐIỆN";
        public string bossSubtitleText = "Lời Thề Bị Lãng Quên";
        [TextArea(2, 3)]
        public string[] introDialogueLines = new[]
        {
            "Kẻ mang kiếm cổ... ngươi dám đánh thức lời thề ngàn năm ư?",
            "Bước qua xác ta nếu ngươi muốn chạm vào cánh cổng phía sau."
        };
        [TextArea(2, 3)]
        public string[] outroDialogueLines = new[]
        {
            "Ánh kiếm ấy... cuối cùng cũng cắt đứt xiềng xích Sương Rỗng.",
            "Hãy đi tiếp, người thừa kế... phong ấn này giờ thuộc về ngươi."
        };

        [Header("Phase 1 — Front Tower Shield")]
        [Range(0f, 0.90f)] public float frontShieldDamageReduction = 0.70f;
        [Range(40f, 180f)] public float frontShieldArcDegrees = 124f;
        [Min(0f)] public float frontShieldClangKnockback = 4.8f;

        [Header("Phase 1 — Close-Range Halberd Sweep")]
        [Min(1)] public int halberdSweepDamage = 24;
        [Min(1f)] public float halberdSweepRange = 2.85f;
        [Range(60f, 240f)] public float halberdSweepArcDegrees = 142f;
        [Min(0.15f)] public float halberdSweepWindup = 0.58f;
        [Min(0.2f)] public float halberdSweepRecovery = 0.72f;
        [Min(0.5f)] public float halberdSweepCooldown = 3.1f;

        [Header("Phase 1 — Rotating Rune Circle Slam")]
        [Min(1)] public int runeSlamDamage = 28;
        [Min(1.5f)] public float runeSlamRadius = 3.25f;
        [Min(0.3f)] public float runeSlamWindup = 1.05f;
        [Min(0.25f)] public float runeSlamRecovery = 0.88f;
        [Min(1f)] public float runeSlamCooldown = 5.6f;

        [Header("Phase 1 — Telegraph Laser Thrust")]
        [Min(1)] public int laserThrustDamage = 30;
        [Min(2f)] public float laserThrustLength = 7.8f;
        [Min(0.5f)] public float laserThrustWidth = 1.18f;
        [Min(0.35f)] public float laserThrustWindup = 0.92f;
        [Min(4f)] public float laserThrustSpeed = 16.5f;
        [Min(0.35f)] public float laserThrustRecovery = 1.08f;
        [Min(1f)] public float laserThrustCooldown = 6.2f;

        [Header("Phase 1 — 3-Spear Fan Volley")]
        [Min(1)] public int spearVolleyDamage = 18;
        [Range(1, 7)] public int spearVolleyCount = 3;
        [Range(10f, 90f)] public float spearVolleySpreadDegrees = 34f;
        [Min(3f)] public float spearVolleySpeed = 8.6f;
        [Min(4f)] public float spearVolleyRange = 14.5f;
        [Min(0.25f)] public float spearVolleyWindup = 0.74f;
        [Min(0.25f)] public float spearVolleyRecovery = 0.72f;
        [Min(1f)] public float spearVolleyCooldown = 5.8f;

        [Header("Phase Transition (50% HP)")]
        [Min(1.5f)] public float transitionDuration = 2.85f;
        [Min(2f)] public float transitionPushbackRadius = 8.2f;
        [Min(2f)] public float transitionPushbackForce = 12.8f;

        [Header("Phase 2 — 2-Hit Crescent Scythe Combo")]
        [Min(1)] public int scytheComboDamage1 = 25;
        [Min(1)] public int scytheComboDamage2 = 33;
        [Min(1.5f)] public float scytheRange = 3.55f;
        [Range(90f, 240f)] public float scytheArcDegrees = 168f;
        [Min(0.15f)] public float scytheWindup1 = 0.46f;
        [Min(0.12f)] public float scytheWindup2 = 0.34f;
        [Min(0.2f)] public float scytheRecovery = 0.66f;
        [Min(0.5f)] public float scytheCooldown = 2.9f;

        [Header("Phase 2 — Giant Void Tendril Fan Sweep")]
        [Min(1)] public int tendrilFanDamage = 29;
        [Min(2.5f)] public float tendrilFanRange = 7.0f;
        [Range(70f, 210f)] public float tendrilFanArcDegrees = 136f;
        [Min(0.3f)] public float tendrilFanWindup = 0.80f;
        [Min(0.25f)] public float tendrilFanRecovery = 0.76f;
        [Min(1f)] public float tendrilFanCooldown = 5.8f;
        [Min(1f)] public float corruptedDecalDuration = 5.5f;
        [Min(1)] public int corruptedDecalTickDamage = 8;

        [Header("Phase 2 — Target-Locked Rune Burst")]
        [Min(1)] public int targetRuneDamage = 30;
        [Min(0.3f)] public float targetRuneTrackDuration = 0.90f;
        [Min(0.15f)] public float targetRuneLockDuration = 0.38f;
        [Min(1f)] public float targetRuneRadius = 2.10f;
        [Min(1f)] public float targetRuneCooldown = 5.2f;

        [Header("Phase 2 Enrage (<25% HP)")]
        [Range(0.45f, 1f)] public float enrageRecoveryMultiplier = 0.74f;
        [Range(0f, 1f)] public float enrageChainChance = 0.65f;

        [Header("Unified 24-Frame Sprite Sheets (PPU=64, Point, 256x208, Torso-Center Pivot)")]
        [Tooltip("When enabled, renders the Boss via one cohesive UnifiedBossSprite using the 24 full-body frames and hides legacy paper-doll parts.")]
        public bool useUnifiedSpriteSheets = true;
        [Tooltip("Frame index order for Back-Walk loop (e.g. {0,1,2,3} or {0,2,3} to skip wide squat TR frame 1).")]
        public int[] walkBackFrameOrder = new[] { 0, 1, 2, 3 };
        [Min(1f)] public float walkFps = 7.0f;
        [Min(1f)] public float walkBackFps = 6.5f;

        public Sprite[] p1WalkFrames = new Sprite[4];
        public Sprite[] p1WalkBackFrames = new Sprite[4];
        public Sprite p1AttackWindup;
        public Sprite p1AttackCleave;
        public Sprite p1AttackThrust;
        public Sprite p1AttackSlam;

        public Sprite[] p2WalkFrames = new Sprite[4];
        public Sprite[] p2WalkBackFrames = new Sprite[4];
        public Sprite p2AttackWindup;
        public Sprite p2AttackCleave;
        public Sprite p2AttackThrust;
        public Sprite p2AttackKneelSlam;

        [Header("Legacy Multi-Part Character Sprite Overrides (Unused when useUnifiedSpriteSheets is true)")]
        [Tooltip("Expected 128x160 @ 64 PPU, pivot Bottom-Center (0.5, 0.08).")]
        public Sprite bodyPhase1Sprite;
        [Tooltip("Expected 128x160 @ 64 PPU, pivot Bottom-Center (0.5, 0.08).")]
        public Sprite bodyPhase2Sprite;
        [Tooltip("Expected 128x152 @ 64 PPU, pivot Bottom-Center (0.5, 0.08).")]
        public Sprite cloakSprite;
        [Tooltip("Expected 64x96 @ 64 PPU, pivot Center (0.5, 0.5).")]
        public Sprite towerShieldSprite;
        [Tooltip("Expected 48x144 @ 64 PPU, pivot Grip (0.5, 0.22), blade pointing +Y.")]
        public Sprite halberdSprite;
        [Tooltip("Expected 80x152 @ 64 PPU, pivot Grip (0.38, 0.22), blade pointing +Y/+X.")]
        public Sprite scytheSprite;
        [Tooltip("Expected 64x128 @ 64 PPU, pivot Base (0.5, 0.08), pointing +Y.")]
        public Sprite tendrilOverlaySprite;

        [Header("Telegraph & Attack VFX Sprite Overrides (Optional — PPU=64, Point)")]
        public Sprite vfxRuneRingSprite;
        public Sprite vfxLaserArrowSprite;
        public Sprite vfxCrescentArcSprite;
        public Sprite vfxVoidTendrilSprite;
        public Sprite vfxCorruptedDecalSprite;
        public Sprite vfxLightPillarSprite;
        [Tooltip("Smooth 256x256 Bilinear expanding pulse ring (zero stair-stepping at 6-8u).")]
        public Sprite vfxPulseRingSprite;
        [Tooltip("Smooth 64x64 Bilinear soft stone-dust puff for footsteps & awakening.")]
        public Sprite vfxDustPuffSprite;
        [Tooltip("Smooth 128x64 Bilinear elliptical ground shadow beneath Boss & Dormant Statue.")]
        public Sprite vfxSoftShadowSprite;

        [Header("Boss AudioClip Overrides (Optional — Null Falls Back to Chapter1AudioLibrary)")]
        public AudioClip sfxStep;
        public AudioClip sfxHeavySlash;
        public AudioClip sfxShieldBlock;
        public AudioClip sfxPhaseTransform;
        public AudioClip sfxRuneSlam;
        public AudioClip sfxDeath;
        public AudioClip bgmPhase2;
    }
}
