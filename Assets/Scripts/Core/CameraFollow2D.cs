using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Camera 2D theo doi nhan vat Aren muot ma, khoa pixel-perfect tren luoi 64 PPU
    /// (khong nhay sub-pixel hay nhoe tile khi di chuyen ban do).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Follow & Bounds")]
        [SerializeField] private float followSpeed = 18.0f;
        [SerializeField] private Vector2 minBounds = new Vector2(-19.5f, -15.5f);
        [SerializeField] private Vector2 maxBounds = new Vector2(19.5f, 15.5f);

        public Vector2 WorldBoundsMin => minBounds;
        public Vector2 WorldBoundsMax => maxBounds;

        [Header("Pixel-Perfect Anti-Blur (64 PPU)")]
        [SerializeField] private int assetsPPU = 64;
        [SerializeField] private int targetReferenceHeight = 540;
        [SerializeField] private bool enablePixelPerfect = true;

        private Camera _cam;
        private Transform _target;
        private bool _matrixOverridden;

        // Pure 2D cinematic pan + zoom override (returns smoothly to exact 64 PPU pixel-perfect lock when ended)
        private bool _cinematicActive;
        private Vector3 _cinematicFocusPos;
        private float _cinematicTargetZoom = 1f;
        private float _cinematicCurrentZoom = 1f;
        private float _cinematicSpeed = 4.2f;

        // Gentle non-locking look-ahead offset (e.g., framing Dormant Boss Statue on arena entry with zero jump)
        private Vector2 _targetLookAheadOffset;
        private Vector2 _currentLookAheadOffset;
        private float _lookAheadSpeed = 3.5f;

        public void SetLookAheadOffset(Vector2 offset, float smoothSpeed = 3.5f)
        {
            _targetLookAheadOffset = offset;
            _lookAheadSpeed = Mathf.Max(0.5f, smoothSpeed);
        }

        public void BeginCinematicOverride(Vector3 focusWorldPos, float zoomMultiplier = 0.80f, float panSpeed = 4.2f)
        {
            _cinematicActive = true;
            _cinematicFocusPos = focusWorldPos;
            _cinematicTargetZoom = Mathf.Clamp(zoomMultiplier, 0.58f, 1.25f);
            _cinematicSpeed = Mathf.Max(0.5f, panSpeed);
            _targetLookAheadOffset = Vector2.zero;
        }

        public void SnapCinematicOverride(Vector3 focusWorldPos, float zoomMultiplier = 0.85f)
        {
            if (this == null) return;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) return;
            _cinematicActive = true;
            _cinematicFocusPos = focusWorldPos;
            _cinematicTargetZoom = Mathf.Clamp(zoomMultiplier, 0.58f, 1.25f);
            _cinematicCurrentZoom = _cinematicTargetZoom;
            UpdatePixelPerfectOrthoSize();
            transform.position = ComputeClampedTargetPos(focusWorldPos);
        }

        public void UpdateCinematicOverride(Vector3 focusWorldPos, float zoomMultiplier, float panSpeed = 4.2f)
        {
            if (!_cinematicActive) _cinematicActive = true;
            _cinematicFocusPos = focusWorldPos;
            _cinematicTargetZoom = Mathf.Clamp(zoomMultiplier, 0.58f, 1.25f);
            _cinematicSpeed = Mathf.Max(0.5f, panSpeed);
        }

        public void EndCinematicOverride(float returnSpeed = 5.0f)
        {
            _cinematicActive = false;
            _cinematicTargetZoom = 1f;
            _cinematicSpeed = Mathf.Max(1.0f, returnSpeed);
        }

        public void SnapEndCinematicOverride()
        {
            if (this == null) return;
            _cinematicActive = false;
            _cinematicTargetZoom = 1f;
            _cinematicCurrentZoom = 1f;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) return;
            UpdatePixelPerfectOrthoSize();
            SnapToTargetImmediate();
        }

        public void ConfigureBounds(Vector2 minWorld, Vector2 maxWorld)
        {
            minBounds = minWorld;
            maxBounds = maxWorld;
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += HandleEndCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= HandleEndCameraRendering;

            if (_cam != null && _matrixOverridden)
            {
                _cam.ResetWorldToCameraMatrix();
                _matrixOverridden = false;
            }
            PixelPerfectRendering.pixelSnapSpacing = 0f;
        }

        private void Start()
        {
            UpdatePixelPerfectOrthoSize();
            ResolveTarget();
            SnapToTargetImmediate();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_cinematicActive || Mathf.Abs(_cinematicCurrentZoom - _cinematicTargetZoom) > 0.001f)
            {
                _cinematicCurrentZoom = Mathf.Lerp(_cinematicCurrentZoom, _cinematicTargetZoom, 1f - Mathf.Exp(-_cinematicSpeed * dt));
                if (!_cinematicActive && Mathf.Abs(_cinematicCurrentZoom - 1f) <= 0.002f)
                {
                    _cinematicCurrentZoom = 1f;
                }
            }

            UpdatePixelPerfectOrthoSize();

            if (_cinematicActive)
            {
                _currentLookAheadOffset = Vector2.Lerp(_currentLookAheadOffset, Vector2.zero, 1f - Mathf.Exp(-6f * dt));
                Vector3 desiredCin = ComputeClampedTargetPos(_cinematicFocusPos);
                transform.position = Vector3.Lerp(transform.position, desiredCin, 1f - Mathf.Exp(-_cinematicSpeed * dt));
                return;
            }

            if (_target == null) ResolveTarget();
            if (_target == null) return;

            _currentLookAheadOffset = Vector2.Lerp(_currentLookAheadOffset, _targetLookAheadOffset, 1f - Mathf.Exp(-_lookAheadSpeed * dt));
            Vector3 desired = ComputeClampedTargetPos(_target.position + (Vector3)_currentLookAheadOffset);
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (!enablePixelPerfect || !Application.isPlaying || cam != _cam || _cam == null)
                return;

            UpdatePixelPerfectOrthoSize();

            // During smooth 2D cinematic zoom/pan overrides, skip grid snapping so camera movement is silky-smooth with zero jitter;
            // exact 64 PPU pixel-perfect lock resumes immediately when normal gameplay follow returns (_cinematicCurrentZoom == 1f).
            if (_cinematicActive || Mathf.Abs(_cinematicCurrentZoom - 1f) > 0.002f)
            {
                PixelPerfectRendering.pixelSnapSpacing = 0f;
                return;
            }

            int ppu = Mathf.Max(1, assetsPPU);
            float unitsPerPixel = 1f / ppu;
            float halfTexelX = ((_cam.pixelWidth & 1) != 0) ? 0.5f * unitsPerPixel : 0f;
            float halfTexelY = ((_cam.pixelHeight & 1) != 0) ? 0.5f * unitsPerPixel : 0f;

            Vector3 cameraPos = ComputeClampedTargetPos(_cam.transform.position) + CombatFeelManager.CurrentShakeOffset;
            Vector3 snappedPos = new Vector3(
                Mathf.Round(cameraPos.x / unitsPerPixel) * unitsPerPixel + halfTexelX,
                Mathf.Round(cameraPos.y / unitsPerPixel) * unitsPerPixel + halfTexelY,
                cameraPos.z);

            Vector3 offset = snappedPos - cameraPos;
            offset.z = -offset.z;

            Matrix4x4 invPos = Matrix4x4.TRS(cameraPos + offset, Quaternion.identity, Vector3.one).inverse;
            Matrix4x4 invRot = Matrix4x4.Rotate(_cam.transform.rotation).inverse;
            Matrix4x4 scaleMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));

            _cam.worldToCameraMatrix = scaleMatrix * invRot * invPos;
            _matrixOverridden = true;
            PixelPerfectRendering.pixelSnapSpacing = unitsPerPixel;
        }

        private void HandleEndCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (cam != _cam || _cam == null) return;

            if (_matrixOverridden)
            {
                _cam.ResetWorldToCameraMatrix();
                _matrixOverridden = false;
            }
            PixelPerfectRendering.pixelSnapSpacing = 0f;
        }

        private void UpdatePixelPerfectOrthoSize()
        {
            if (!enablePixelPerfect || !Application.isPlaying || _cam == null || !_cam.orthographic)
                return;

            int screenH = _cam.pixelHeight;
            if (screenH <= 0) return;

            int ppu = Mathf.Max(1, assetsPPU);
            int zoom = Mathf.Max(1, screenH / Mathf.Max(240, targetReferenceHeight));
            float baseOrtho = screenH / (2f * zoom * ppu);
            _cam.orthographicSize = baseOrtho * _cinematicCurrentZoom;
        }

        private void ResolveTarget()
        {
            if (ArenPlayerController.Instance != null)
            {
                _target = ArenPlayerController.Instance.transform;
                return;
            }

            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) _target = tagged.transform;
        }

        public void SnapToTargetImmediate()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_target == null) ResolveTarget();
            if (_target == null) return;
            transform.position = ComputeClampedTargetPos(_target.position);
        }

        private Vector3 ComputeClampedTargetPos(Vector3 targetPos)
        {
            float halfH = _cam != null && _cam.orthographic ? _cam.orthographicSize : 5.625f;
            float aspect = _cam != null ? _cam.aspect : (16f / 9f);
            float halfW = halfH * aspect;
            float pad = enablePixelPerfect ? (1f / Mathf.Max(1, assetsPPU)) : 0f;

            float minX = minBounds.x + halfW + pad;
            float maxX = maxBounds.x - halfW - pad;
            float minY = minBounds.y + halfH + pad;
            float maxY = maxBounds.y - halfH - pad;

            float cx = minX <= maxX ? Mathf.Clamp(targetPos.x, minX, maxX) : (minBounds.x + maxBounds.x) * 0.5f;
            float cy = minY <= maxY ? Mathf.Clamp(targetPos.y, minY, maxY) : (minBounds.y + maxBounds.y) * 0.5f;

            return new Vector3(cx, cy, transform.position.z);
        }
    }
}
