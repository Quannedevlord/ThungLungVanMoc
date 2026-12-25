using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Seamless looping full-screen video background for the Main Menu Canvas.
    /// Keeps the static fallback artwork visible until the first decoded video frame is ready
    /// (zero black flash), matches the video's native aspect ratio via AspectRatioFitter
    /// (EnvelopeParent), and disables VideoPlayer audio so GameAudioManager owns BGM mixing.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RawImage))]
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class MainMenuVideoBackground : MonoBehaviour
    {
        [SerializeField] private VideoClip videoClip;
        [SerializeField] private RawImage targetRawImage;
        [SerializeField] private AspectRatioFitter aspectFitter;
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField, Range(0f, 1f)] private float fadeInSeconds = 0.22f;

        private RenderTexture _renderTexture;
        private bool _prepared;
        private bool _revealed;
        private float _fadeAlpha;

        public bool IsPlaying => videoPlayer != null && videoPlayer.isPlaying;
        public bool IsPrepared => _prepared;
        public long CurrentFrame => videoPlayer != null ? videoPlayer.frame : -1;
        public uint VideoWidth => videoPlayer != null ? videoPlayer.width : 0;
        public uint VideoHeight => videoPlayer != null ? videoPlayer.height : 0;
        public string ClipName => videoClip != null ? videoClip.name : (videoPlayer != null && videoPlayer.clip != null ? videoPlayer.clip.name : "None");

        public void Configure(VideoClip clip, RawImage rawImage, AspectRatioFitter fitter, VideoPlayer player)
        {
            videoClip = clip;
            targetRawImage = rawImage;
            aspectFitter = fitter;
            videoPlayer = player;
        }

        private void Awake()
        {
            if (targetRawImage == null) targetRawImage = GetComponent<RawImage>();
            if (aspectFitter == null) aspectFitter = GetComponent<AspectRatioFitter>();
            if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();

            if (targetRawImage != null)
            {
                targetRawImage.raycastTarget = false;
                targetRawImage.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            if (videoPlayer == null) return;

            VideoClip clip = videoClip != null ? videoClip : videoPlayer.clip;
            if (clip == null) return;

            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = clip;
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = true;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.skipOnDrop = true;
            videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.aspectRatio = VideoAspectRatio.Stretch;

            videoPlayer.prepareCompleted += HandlePrepareCompleted;
            videoPlayer.errorReceived += HandleVideoError;
            videoPlayer.Prepare();
        }

        private void Update()
        {
            if (!Application.isPlaying || !_prepared || targetRawImage == null || videoPlayer == null) return;

            if (!_revealed)
            {
                if (videoPlayer.isPlaying && videoPlayer.frame >= 0)
                {
                    _revealed = true;
                    _fadeAlpha = fadeInSeconds <= 0.01f ? 1f : 0f;
                    targetRawImage.color = new Color(1f, 1f, 1f, _fadeAlpha);
                }
                return;
            }

            if (_fadeAlpha < 1f)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInSeconds));
                targetRawImage.color = new Color(1f, 1f, 1f, _fadeAlpha);
            }
        }

        private void HandlePrepareCompleted(VideoPlayer source)
        {
            if (source == null) return;

            int w = source.width > 0 ? Mathf.Clamp((int)source.width, 256, 3840) : 1920;
            int h = source.height > 0 ? Mathf.Clamp((int)source.height, 256, 2160) : 1080;

            ReleaseRenderTexture();
            _renderTexture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                name = "RT_MainMenuVideoBG",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false
            };
            _renderTexture.Create();

            source.targetTexture = _renderTexture;
            if (targetRawImage != null)
            {
                targetRawImage.texture = _renderTexture;
            }
            if (aspectFitter != null && h > 0)
            {
                aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                aspectFitter.aspectRatio = (float)w / h;
            }

            _prepared = true;
            source.Play();
        }

        private void HandleVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning($"[MainMenuVideoBackground] VideoPlayer fallback to static art: {message}");
            if (targetRawImage != null)
            {
                targetRawImage.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= HandlePrepareCompleted;
                videoPlayer.errorReceived -= HandleVideoError;
                if (videoPlayer.isPlaying) videoPlayer.Stop();
                videoPlayer.targetTexture = null;
            }
            if (targetRawImage != null)
            {
                targetRawImage.texture = null;
            }
            ReleaseRenderTexture();
        }

        private void ReleaseRenderTexture()
        {
            if (_renderTexture == null) return;
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }
    }
}
