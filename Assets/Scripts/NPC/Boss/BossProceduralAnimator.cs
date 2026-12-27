using System;
using UnityEngine;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// Tier B Seamless Procedural Rig & Deformable Cloth Animator for Map 1D Boss ("Hộ Vệ Cổ Điện").
    /// Keeps intact high-craft pixel-art sprites (boss_body_p1/p2 & boss_cloak) with ZERO cut seams:
    /// - Body Mesh (7 rows x 5 cols): split-leg alternating walk stride (exploiting the clean transparent
    ///   center gap between boots/shins), heavy chest breathing, helm bob, crouch windup, explosive lunge/swing
    ///   lean, braced Laser Thrust stance, heavy Rune Slam knee-drop, hit/shield recoil, and Phase 2 levitation.
    /// - Cloak Mesh (6 rows x 3 cols): trimmed top UV (vTop = 0.845) tucked cleanly beneath armor pauldrons
    ///   with continuous idle breeze ripple, velocity trailing lag, attack flare/billow, and Phase 2 updraft whip.
    ///
    /// Strictly Unity 6.3 LTS safe:
    /// - Lazy-init MaterialPropertyBlock (_mpb ??= new MaterialPropertyBlock()), zero ??/??= on UnityEngine.Object.
    /// - Zero per-frame heap allocations after Awake/Init.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossProceduralAnimator : MonoBehaviour
    {
        public enum PoseState
        {
            Idle = 0,
            Walk = 1,
            Windup = 2,
            SlamWindup = 3,
            AttackSwing = 4,
            LaserThrust = 5,
            SlamImpact = 6,
            PhaseTransitionHover = 7,
            PhaseTransitionSlam = 8,
            DeathShudder = 9
        }

        private const int BodyRows = 7;
        private const int BodyCols = 5;
        private const int CloakRows = 6;
        private const int CloakCols = 3;

        // Trim top 15.5% of boss_cloak.png so its high symmetric cowl tucks cleanly under the knight's pauldrons
        private const float CloakUvTop = 0.845f;
        private const float CloakUvBottom = 0.03f;

        private static readonly float[] BodyRowFracs = { 0.00f, 0.14f, 0.28f, 0.44f, 0.62f, 0.78f, 1.00f };
        private static readonly float[] BodyColFracs = { 0.00f, 0.25f, 0.50f, 0.75f, 1.00f };
        private static readonly float[] CloakPinWeights = { 1.00f, 0.80f, 0.55f, 0.30f, 0.12f, 0.00f }; // row 0 = bottom hem, row 5 = pinned shoulders

        private MeshFilter _bodyMf;
        private MeshRenderer _bodyMr;
        private Mesh _bodyMesh;
        private Vector3[] _bodyBaseVerts;
        private Vector3[] _bodyWorkVerts;
        private Color[] _bodyColors;
        private Vector2[] _bodyUvs;
        private Sprite _currentBodySprite;
        private float _bodyMinY;
        private float _bodyMaxY;
        private float _bodyWaistY;

        private MeshFilter _cloakMf;
        private MeshRenderer _cloakMr;
        private Mesh _cloakMesh;
        private Vector3[] _cloakBaseVerts;
        private Vector3[] _cloakWorkVerts;
        private Color[] _cloakColors;
        private Vector2[] _cloakUvs;
        private Sprite _currentCloakSprite;

        private MaterialPropertyBlock _bodyMpb;
        private MaterialPropertyBlock _cloakMpb;
        private Color _currentTint = Color.white;

        // Live animation state (smoothly blended every frame)
        private PoseState _pose = PoseState.Idle;
        private bool _isPhase2;
        private float _animTime;
        private float _stridePhase;
        private int _lastStrideHalfCycle = -1;
        private Vector2 _smoothedLocalVel;
        private float _smoothedMoveFactor;

        // Smoothed pose parameters
        private float _curSquashY = 1f;
        private float _curStretchX = 1f;
        private float _curTorsoLean;    // radians (+ = forward/facing right in local space)
        private float _curLiftY;        // local vertical lift (hover / slam windup)
        private float _curCloakFlare;   // outward hem billow (0..1.4)
        private float _curCloakUpdraft; // upward hem lift (0..1.2)
        private float _curRecoilLean;
        private float _recoilVelocity;

        // Exposed shoulder/torso deltas so WeaponPivot, ShieldPivot & TendrilRoot move organically with the body!
        public Vector2 TorsoOffset { get; private set; }
        public float StrideSwing { get; private set; }
        public float BreathWave { get; private set; }
        public float CurrentLeanDegrees => (_curTorsoLean + _curRecoilLean) * Mathf.Rad2Deg;

        public event Action<float> OnFootPlanted; // passes local foot X (-0.28 left, +0.28 right)

        public void Initialize(Transform visualRoot, Sprite bodySprite, Sprite cloakSprite, Material sharedSpriteMaterial)
        {
            if (visualRoot == null) return;

            BuildBodyMeshObject(visualRoot, bodySprite, sharedSpriteMaterial);
            BuildCloakMeshObject(visualRoot, cloakSprite, sharedSpriteMaterial);
            SetTintAndAlpha(Color.white);
        }

        public void SetBodySprite(Sprite bodySprite)
        {
            if (bodySprite == null || bodySprite == _currentBodySprite) return;
            _currentBodySprite = bodySprite;
            RebuildBodyBaseGeometry(bodySprite);
            ApplyBodyTexture();
        }

        public void SetCloakSprite(Sprite cloakSprite)
        {
            if (cloakSprite == null || cloakSprite == _currentCloakSprite) return;
            _currentCloakSprite = cloakSprite;
            RebuildCloakBaseGeometry(cloakSprite);
            ApplyCloakTexture();
        }

        public void SetPose(PoseState pose, bool isPhase2)
        {
            _pose = pose;
            _isPhase2 = isPhase2;
        }

        public void TriggerHitRecoil(float directionSignLocal, float strength = 1.0f)
        {
            _recoilVelocity = directionSignLocal * 4.8f * Mathf.Clamp(strength, 0.3f, 2.0f);
            _curCloakFlare = Mathf.Max(_curCloakFlare, 0.45f * strength);
        }

        public void TriggerShieldBrace(float strength = 1.0f)
        {
            _recoilVelocity = -2.2f * Mathf.Clamp(strength, 0.3f, 1.5f);
            _curSquashY = Mathf.Min(_curSquashY, 0.94f);
            _curCloakFlare = Mathf.Max(_curCloakFlare, 0.50f * strength);
        }

        public void SetTintAndAlpha(Color tint)
        {
            _currentTint = tint;

            // Drive tint & alpha strictly via vertex colors (multiplied 1x by both Sprites/Default and URP Sprite-Lit-Default)
            // while keeping _Color/_RendererColor white so alpha/hit-flash never double-multiplies!
            if (_bodyMesh != null && _bodyColors != null)
            {
                for (int i = 0; i < _bodyColors.Length; i++) _bodyColors[i] = tint;
                _bodyMesh.colors = _bodyColors;
            }
            if (_cloakMesh != null && _cloakColors != null)
            {
                for (int i = 0; i < _cloakColors.Length; i++) _cloakColors[i] = tint;
                _cloakMesh.colors = _cloakColors;
            }
        }

        /// <summary>
        /// Steps the deformable knight body & flowing cloak cloth meshes.
        /// localMoveVelocity is velocity expressed in VisualRoot local space (+X = facing forward).
        /// </summary>
        public void StepAnimation(float dt, Vector2 localMoveVelocity, bool isMoving, bool isPhase2)
        {
            if (dt <= 0f) return;
            _isPhase2 = isPhase2;
            _animTime += dt;

            // Smooth movement velocity for organic cloth lag & stride blending
            float velLerp = 1f - Mathf.Exp(-10.5f * dt);
            _smoothedLocalVel = Vector2.Lerp(_smoothedLocalVel, localMoveVelocity, velLerp);
            float speedMag = localMoveVelocity.magnitude;
            float targetMove = (isMoving && speedMag > 0.15f) ? Mathf.Clamp01(speedMag / 2.2f) : 0f;
            _smoothedMoveFactor = Mathf.Lerp(_smoothedMoveFactor, targetMove, 1f - Mathf.Exp(-11f * dt));

            // Advance weighty walking stride cycle & trigger foot-plant events
            if (_smoothedMoveFactor > 0.08f && _pose == PoseState.Walk)
            {
                float strideFreq = (_isPhase2 ? 7.6f : 5.8f) * Mathf.Clamp(speedMag / 2.65f, 0.72f, 1.55f);
                _stridePhase += dt * strideFreq;

                // Fire foot-plant callback when sin(stridePhase) crosses peak/trough (each step impact!)
                int halfCycle = Mathf.FloorToInt((_stridePhase + Mathf.PI * 0.5f) / Mathf.PI);
                if (halfCycle != _lastStrideHalfCycle)
                {
                    _lastStrideHalfCycle = halfCycle;
                    float localFootX = (halfCycle & 1) == 0 ? -0.26f : 0.26f;
                    OnFootPlanted?.Invoke(localFootX);
                }
            }
            else
            {
                // Settle legs cleanly back to neutral stance when stopping
                float nearestPi = Mathf.Round(_stridePhase / Mathf.PI) * Mathf.PI;
                _stridePhase = Mathf.Lerp(_stridePhase, nearestPi, 1f - Mathf.Exp(-10f * dt));
            }

            // Damped spring recoil (shield block / hit feedback)
            float springForce = -110f * _curRecoilLean - 16f * _recoilVelocity;
            _recoilVelocity += springForce * dt;
            _curRecoilLean = Mathf.Clamp(_curRecoilLean + _recoilVelocity * dt, -0.24f, 0.24f);

            // Resolve target pose targets
            float targetSquashY = 1.0f;
            float targetStretchX = 1.0f;
            float targetLeanDeg = 0.0f;
            float targetLiftY = _isPhase2 ? 0.05f : 0.0f;
            float targetFlare = _isPhase2 ? 0.22f : 0.05f;
            float targetUpdraft = _isPhase2 ? 0.24f : 0.0f;
            float blendSpeed = 12f;

            switch (_pose)
            {
                case PoseState.Idle:
                    targetSquashY = 1.0f;
                    targetStretchX = 1.0f;
                    targetLeanDeg = 0.0f;
                    blendSpeed = 9f;
                    break;
                case PoseState.Walk:
                    targetSquashY = 0.985f;
                    targetStretchX = 1.015f;
                    targetLeanDeg = Mathf.Clamp(_smoothedLocalVel.x * 2.4f, -6f, 8.5f) + 3.2f * _smoothedMoveFactor;
                    targetFlare = 0.20f * _smoothedMoveFactor + (_isPhase2 ? 0.18f : 0f);
                    blendSpeed = 11f;
                    break;
                case PoseState.Windup:
                    targetSquashY = 0.91f;
                    targetStretchX = 1.055f;
                    targetLeanDeg = -10.5f;
                    targetFlare = 0.58f;
                    targetUpdraft = 0.14f;
                    blendSpeed = 14f;
                    break;
                case PoseState.SlamWindup:
                    targetSquashY = 1.06f;
                    targetStretchX = 0.96f;
                    targetLeanDeg = -7.5f;
                    targetLiftY = 0.14f;
                    targetFlare = 0.72f;
                    targetUpdraft = 0.34f;
                    blendSpeed = 12f;
                    break;
                case PoseState.AttackSwing:
                    targetSquashY = 1.045f;
                    targetStretchX = 0.97f;
                    targetLeanDeg = 13.5f;
                    targetFlare = 0.85f;
                    targetUpdraft = 0.16f;
                    blendSpeed = 22f;
                    break;
                case PoseState.LaserThrust:
                    targetSquashY = 0.90f;
                    targetStretchX = 1.06f;
                    targetLeanDeg = 15.5f;
                    targetFlare = 0.92f;
                    targetUpdraft = 0.22f;
                    blendSpeed = 18f;
                    break;
                case PoseState.SlamImpact:
                    targetSquashY = 0.85f;
                    targetStretchX = 1.095f;
                    targetLeanDeg = 8.5f;
                    targetLiftY = -0.05f;
                    targetFlare = 1.15f;
                    targetUpdraft = 0.28f;
                    blendSpeed = 24f;
                    break;
                case PoseState.PhaseTransitionHover:
                    targetSquashY = 1.075f;
                    targetStretchX = 0.965f;
                    targetLeanDeg = -9.5f;
                    targetLiftY = 0.36f + Mathf.Sin(_animTime * 9.5f) * 0.04f;
                    targetFlare = 1.25f;
                    targetUpdraft = 1.05f;
                    blendSpeed = 9f;
                    break;
                case PoseState.PhaseTransitionSlam:
                    targetSquashY = 0.85f;
                    targetStretchX = 1.10f;
                    targetLeanDeg = 6.0f;
                    targetLiftY = -0.04f;
                    targetFlare = 1.30f;
                    targetUpdraft = 0.45f;
                    blendSpeed = 22f;
                    break;
                case PoseState.DeathShudder:
                    targetSquashY = 0.93f;
                    targetStretchX = 1.03f;
                    targetLeanDeg = Mathf.Sin(_animTime * 34f) * 6.0f;
                    targetLiftY = -0.06f;
                    targetFlare = 0.45f;
                    targetUpdraft = 0.35f;
                    blendSpeed = 14f;
                    break;
            }

            float k = 1f - Mathf.Exp(-blendSpeed * dt);
            _curSquashY = Mathf.Lerp(_curSquashY, targetSquashY, k);
            _curStretchX = Mathf.Lerp(_curStretchX, targetStretchX, k);
            _curTorsoLean = Mathf.Lerp(_curTorsoLean, targetLeanDeg * Mathf.Deg2Rad, k);
            _curLiftY = Mathf.Lerp(_curLiftY, targetLiftY, k);
            _curCloakFlare = Mathf.Lerp(_curCloakFlare, targetFlare, 1f - Mathf.Exp(-8.5f * dt));
            _curCloakUpdraft = Mathf.Lerp(_curCloakUpdraft, targetUpdraft, 1f - Mathf.Exp(-7.5f * dt));

            float breathFreq = _isPhase2 ? 3.8f : 2.35f;
            float breath = Mathf.Sin(_animTime * breathFreq);
            float helmBreath = Mathf.Sin(_animTime * breathFreq - 0.40f);
            BreathWave = breath;
            StrideSwing = Mathf.Sin(_stridePhase) * _smoothedMoveFactor;

            float hipBounce = Mathf.Abs(Mathf.Sin(_stridePhase)) * 0.055f * _smoothedMoveFactor;
            float totalLeanRad = _curTorsoLean + _curRecoilLean;
            float tanLean = Mathf.Tan(totalLeanRad);

            // Expose torso/shoulder offset so WeaponPivot, ShieldPivot & TendrilRoot follow cleanly
            float shoulderHeightDelta = (_bodyMaxY * 0.56f - _bodyWaistY);
            TorsoOffset = new Vector2(
                shoulderHeightDelta * tanLean * 0.85f,
                _curLiftY + hipBounce + breath * (_isPhase2 ? 0.036f : 0.024f) + (_curSquashY - 1f) * 0.72f);

            UpdateBodyMeshVertices(breath, helmBreath, hipBounce, tanLean);
            UpdateCloakMeshVertices(breath, hipBounce, tanLean);
        }

        // =========================================================================
        // Body Mesh Deformation (7 rows x 5 cols — split-leg walk + torso bend)
        // =========================================================================

        private void UpdateBodyMeshVertices(float breath, float helmBreath, float hipBounce, float tanLean)
        {
            if (_bodyMesh == null || _bodyBaseVerts == null) return;

            float leftLift = Mathf.Max(0f, Mathf.Sin(_stridePhase)) * _smoothedMoveFactor;
            float rightLift = Mathf.Max(0f, -Mathf.Sin(_stridePhase)) * _smoothedMoveFactor;
            float leftStepX = Mathf.Cos(_stridePhase) * 0.072f * _smoothedMoveFactor;
            float rightStepX = -leftStepX;
            float hipRock = Mathf.Cos(_stridePhase) * 0.030f * _smoothedMoveFactor;
            float chestExpand = breath * (_isPhase2 ? 0.032f : 0.022f);

            int idx = 0;
            for (int r = 0; r < BodyRows; r++)
            {
                float rf = BodyRowFracs[r];
                bool isLegRow = r <= 2;
                float legWeight = r == 0 ? 1.0f : (r == 1 ? 0.92f : (r == 2 ? 0.48f : 0.0f));
                float upperWeight = Mathf.Clamp01((rf - 0.34f) / 0.44f);
                bool isChestRow = (r == 4 || r == 5);
                bool isHelmRow = (r == 6);

                for (int c = 0; c < BodyCols; c++)
                {
                    Vector3 b = _bodyBaseVerts[idx];

                    // Base squash & stretch anchored at feet (_bodyMinY)
                    float relY = b.y - _bodyMinY;
                    float x = b.x * _curStretchX;
                    float y = _bodyMinY + relY * _curSquashY + _curLiftY;

                    // Chest breathing expansion & helm bob
                    if (isChestRow)
                    {
                        float cw = r == 5 ? 1.0f : 0.72f;
                        x *= 1f + chestExpand * cw;
                        y += breath * (_isPhase2 ? 0.034f : 0.022f) * cw;
                    }
                    else if (isHelmRow)
                    {
                        y += helmBreath * (_isPhase2 ? 0.036f : 0.024f);
                    }

                    // Alternating two-leg walking stride (left cols 0..1 vs right cols 3..4; col 2 stays centered)
                    if (isLegRow && _smoothedMoveFactor > 0.01f)
                    {
                        if (c <= 1)
                        {
                            x += leftStepX * legWeight;
                            y += leftLift * 0.095f * legWeight;
                        }
                        else if (c >= 3)
                        {
                            x += rightStepX * legWeight;
                            y += rightLift * 0.095f * legWeight;
                        }
                        else
                        {
                            y += hipBounce * 0.45f;
                        }
                    }

                    // Upper body hip bounce, subtle hip roll & forward/backward torso lean above waist
                    if (upperWeight > 0.001f)
                    {
                        y += hipBounce * upperWeight;
                        float aboveWaist = Mathf.Max(0f, y - _bodyWaistY);
                        x += aboveWaist * tanLean;
                        // Subtle left/right shoulder counter-rock while walking
                        y += (c - 2) * 0.014f * hipRock * upperWeight;
                    }

                    _bodyWorkVerts[idx] = new Vector3(x, y, 0f);
                    idx++;
                }
            }

            _bodyMesh.vertices = _bodyWorkVerts;
            _bodyMesh.RecalculateBounds();
        }

        // =========================================================================
        // Cloak Cloth Mesh Deformation (6 rows x 3 cols — pinned under pauldrons)
        // =========================================================================

        private void UpdateCloakMeshVertices(float breath, float hipBounce, float tanLean)
        {
            if (_cloakMesh == null || _cloakBaseVerts == null) return;

            float breezeFreq = _isPhase2 ? 4.4f : 2.85f;
            float velLagX = Mathf.Clamp(-_smoothedLocalVel.x * 0.14f, -0.52f, 0.52f);
            float velLagY = Mathf.Clamp(-_smoothedLocalVel.y * 0.05f, -0.14f, 0.18f);
            float shoulderLeanX = Mathf.Max(0f, 1.44f - _bodyWaistY) * tanLean;
            float shoulderLiftY = _curLiftY + hipBounce + breath * 0.020f + (_curSquashY - 1f) * 0.85f;

            int idx = 0;
            for (int r = 0; r < CloakRows; r++)
            {
                // r = 0 is tattered bottom hem (free = 1.0), r = CloakRows-1 is top shoulder trim (pinned = 0.0)
                float free = CloakPinWeights[r];
                float rowFrac = 1f - (float)r / (CloakRows - 1); // 0 at shoulders -> 1 at hem

                // Traveling sine wave breeze rippling smoothly down the cape
                float wave1 = Mathf.Sin(_animTime * breezeFreq - rowFrac * 2.65f);
                float wave2 = Mathf.Sin(_animTime * (breezeFreq * 1.73f) - rowFrac * 4.10f + 1.1f);
                float breezeX = (wave1 * 0.075f + wave2 * 0.028f) * free * (_isPhase2 ? 1.45f : 1.0f);
                float breezeY = Mathf.Cos(_animTime * breezeFreq - rowFrac * 2.3f) * 0.024f * free;

                // Subtle trailing lag behind movement + vertical lift on fast dashes / Phase 2 updraft
                float lagX = velLagX * free * free;
                float lagY = (velLagY + Mathf.Abs(velLagX) * 0.24f) * free;
                float updraftY = _curCloakUpdraft * (0.28f + 0.09f * wave2) * free * free;

                // Top shoulder row tracks torso lean & vertical bounce tightly so cape stays attached to pauldrons
                float attachFactor = 1f - free * 0.45f;

                for (int c = 0; c < CloakCols; c++)
                {
                    Vector3 b = _cloakBaseVerts[idx];
                    float sideSign = c == 0 ? -1f : (c == 2 ? 1f : 0f);

                    // Outward flare/billow on attack windups, swings, slams & Phase 2 burst
                    float flareX = sideSign * _curCloakFlare * 0.26f * free;
                    float edgeFlutter = sideSign != 0f
                        ? Mathf.Sin(_animTime * (breezeFreq * 1.4f) + sideSign * 1.3f - rowFrac * 3.1f) * 0.036f * free
                        : 0f;

                    float x = b.x + shoulderLeanX * attachFactor + breezeX + lagX + flareX + edgeFlutter;
                    float y = b.y + shoulderLiftY * attachFactor + breezeY + lagY + updraftY;

                    _cloakWorkVerts[idx] = new Vector3(x, y, 0f);
                    idx++;
                }
            }

            _cloakMesh.vertices = _cloakWorkVerts;
            _cloakMesh.RecalculateBounds();
        }

        // =========================================================================
        // Mesh Construction Helpers
        // =========================================================================

        private void BuildBodyMeshObject(Transform visualRoot, Sprite bodySprite, Material sharedMat)
        {
            Transform existing = visualRoot.Find("BodyMesh");
            GameObject go = existing != null ? existing.gameObject : new GameObject("BodyMesh");
            if (existing == null) go.transform.SetParent(visualRoot, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            if (!go.TryGetComponent<MeshFilter>(out _bodyMf)) _bodyMf = go.AddComponent<MeshFilter>();
            if (!go.TryGetComponent<MeshRenderer>(out _bodyMr)) _bodyMr = go.AddComponent<MeshRenderer>();

            _bodyMr.sortingLayerName = "Y_Sorted";
            _bodyMr.sortingOrder = 2;
            _bodyMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _bodyMr.receiveShadows = false;
            if (sharedMat != null) _bodyMr.sharedMaterial = sharedMat;

            _bodyMesh = new Mesh { name = "BossBodyDeformMesh" };
            _bodyMesh.MarkDynamic();
            _bodyMf.sharedMesh = _bodyMesh;

            _currentBodySprite = bodySprite;
            RebuildBodyBaseGeometry(bodySprite);
            ApplyBodyTexture();
        }

        private void RebuildBodyBaseGeometry(Sprite sprite)
        {
            if (_bodyMesh == null || sprite == null) return;

            Bounds bounds = sprite.bounds;
            float minX = bounds.min.x;
            float maxX = bounds.max.x;
            _bodyMinY = bounds.min.y;
            _bodyMaxY = bounds.max.y;
            _bodyWaistY = Mathf.Lerp(_bodyMinY, _bodyMaxY, 0.42f);

            Rect tr = sprite.textureRect;
            Texture2D tex = sprite.texture;
            float invW = tex != null && tex.width > 0 ? 1f / tex.width : 1f;
            float invH = tex != null && tex.height > 0 ? 1f / tex.height : 1f;
            float uMin = tr.xMin * invW;
            float uMax = tr.xMax * invW;
            float vMin = tr.yMin * invH;
            float vMax = tr.yMax * invH;

            int vCount = BodyRows * BodyCols;
            _bodyBaseVerts = new Vector3[vCount];
            _bodyWorkVerts = new Vector3[vCount];
            _bodyUvs = new Vector2[vCount];
            _bodyColors = new Color[vCount];

            int idx = 0;
            for (int r = 0; r < BodyRows; r++)
            {
                float vf = BodyRowFracs[r];
                float y = Mathf.Lerp(_bodyMinY, _bodyMaxY, vf);
                float v = Mathf.Lerp(vMin, vMax, vf);
                for (int c = 0; c < BodyCols; c++)
                {
                    float uf = BodyColFracs[c];
                    float x = Mathf.Lerp(minX, maxX, uf);
                    float u = Mathf.Lerp(uMin, uMax, uf);
                    _bodyBaseVerts[idx] = new Vector3(x, y, 0f);
                    _bodyWorkVerts[idx] = _bodyBaseVerts[idx];
                    _bodyUvs[idx] = new Vector2(u, v);
                    _bodyColors[idx] = _currentTint;
                    idx++;
                }
            }

            int[] tris = BuildGridTriangles(BodyRows, BodyCols);
            _bodyMesh.Clear();
            _bodyMesh.vertices = _bodyWorkVerts;
            _bodyMesh.uv = _bodyUvs;
            _bodyMesh.colors = _bodyColors;
            _bodyMesh.triangles = tris;
            _bodyMesh.RecalculateBounds();
        }

        private void BuildCloakMeshObject(Transform visualRoot, Sprite cloakSprite, Material sharedMat)
        {
            Transform existing = visualRoot.Find("CloakMesh");
            GameObject go = existing != null ? existing.gameObject : new GameObject("CloakMesh");
            if (existing == null) go.transform.SetParent(visualRoot, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            if (!go.TryGetComponent<MeshFilter>(out _cloakMf)) _cloakMf = go.AddComponent<MeshFilter>();
            if (!go.TryGetComponent<MeshRenderer>(out _cloakMr)) _cloakMr = go.AddComponent<MeshRenderer>();

            _cloakMr.sortingLayerName = "Y_Sorted";
            _cloakMr.sortingOrder = 0;
            _cloakMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _cloakMr.receiveShadows = false;
            if (sharedMat != null) _cloakMr.sharedMaterial = sharedMat;

            _cloakMesh = new Mesh { name = "BossCloakClothMesh" };
            _cloakMesh.MarkDynamic();
            _cloakMf.sharedMesh = _cloakMesh;

            _currentCloakSprite = cloakSprite;
            RebuildCloakBaseGeometry(cloakSprite);
            ApplyCloakTexture();
        }

        private void RebuildCloakBaseGeometry(Sprite sprite)
        {
            if (_cloakMesh == null || sprite == null) return;

            // Fit cloak directly under the knight's broad pauldrons (y = 1.48u) cascading down past boots (y = -0.06u)
            // Slight xCenter = -0.02f balances left/right drape symmetrically behind the 3/4 armor shoulders
            const float xCenter = -0.02f;
            const float halfWidth = 0.90f;
            const float yBottom = -0.06f;
            const float yTop = 1.48f;

            Rect tr = sprite.textureRect;
            Texture2D tex = sprite.texture;
            float invW = tex != null && tex.width > 0 ? 1f / tex.width : 1f;
            float invH = tex != null && tex.height > 0 ? 1f / tex.height : 1f;
            float uMin = tr.xMin * invW;
            float uMax = tr.xMax * invW;
            float vMin = Mathf.Lerp(tr.yMin, tr.yMax, CloakUvBottom) * invH;
            float vMax = Mathf.Lerp(tr.yMin, tr.yMax, CloakUvTop) * invH;

            int vCount = CloakRows * CloakCols;
            _cloakBaseVerts = new Vector3[vCount];
            _cloakWorkVerts = new Vector3[vCount];
            _cloakUvs = new Vector2[vCount];
            _cloakColors = new Color[vCount];

            int idx = 0;
            for (int r = 0; r < CloakRows; r++)
            {
                float vf = (float)r / (CloakRows - 1); // 0 = hem, 1 = shoulders
                float y = Mathf.Lerp(yBottom, yTop, vf);
                float v = Mathf.Lerp(vMin, vMax, vf);
                // Slightly taper top shoulders inward so the cape sits naturally under the pauldrons
                float rowHalfW = halfWidth * Mathf.Lerp(1.04f, 0.86f, vf);
                for (int c = 0; c < CloakCols; c++)
                {
                    float uf = (float)c / (CloakCols - 1);
                    float x = xCenter + Mathf.Lerp(-rowHalfW, rowHalfW, uf);
                    float u = Mathf.Lerp(uMin, uMax, uf);
                    _cloakBaseVerts[idx] = new Vector3(x, y, 0f);
                    _cloakWorkVerts[idx] = _cloakBaseVerts[idx];
                    _cloakUvs[idx] = new Vector2(u, v);
                    _cloakColors[idx] = _currentTint;
                    idx++;
                }
            }

            int[] tris = BuildGridTriangles(CloakRows, CloakCols);
            _cloakMesh.Clear();
            _cloakMesh.vertices = _cloakWorkVerts;
            _cloakMesh.uv = _cloakUvs;
            _cloakMesh.colors = _cloakColors;
            _cloakMesh.triangles = tris;
            _cloakMesh.RecalculateBounds();
        }

        private void ApplyBodyTexture()
        {
            if (_bodyMr == null || _currentBodySprite == null || _currentBodySprite.texture == null) return;
            _bodyMpb ??= new MaterialPropertyBlock();
            _bodyMr.GetPropertyBlock(_bodyMpb);
            _bodyMpb.SetTexture("_MainTex", _currentBodySprite.texture);
            _bodyMpb.SetColor("_Color", Color.white);
            _bodyMpb.SetColor("_RendererColor", Color.white);
            _bodyMr.SetPropertyBlock(_bodyMpb);
        }

        private void ApplyCloakTexture()
        {
            if (_cloakMr == null || _currentCloakSprite == null || _currentCloakSprite.texture == null) return;
            _cloakMpb ??= new MaterialPropertyBlock();
            _cloakMr.GetPropertyBlock(_cloakMpb);
            _cloakMpb.SetTexture("_MainTex", _currentCloakSprite.texture);
            _cloakMpb.SetColor("_Color", Color.white);
            _cloakMpb.SetColor("_RendererColor", Color.white);
            _cloakMr.SetPropertyBlock(_cloakMpb);
        }

        private static int[] BuildGridTriangles(int rows, int cols)
        {
            int[] tris = new int[(rows - 1) * (cols - 1) * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int bl = r * cols + c;
                    int br = bl + 1;
                    int tl = (r + 1) * cols + c;
                    int tr = tl + 1;

                    tris[t++] = bl;
                    tris[t++] = tl;
                    tris[t++] = tr;
                    tris[t++] = bl;
                    tris[t++] = tr;
                    tris[t++] = br;
                }
            }
            return tris;
        }

        private void OnDestroy()
        {
            if (_bodyMesh != null) Destroy(_bodyMesh);
            if (_cloakMesh != null) Destroy(_cloakMesh);
        }
    }
}
