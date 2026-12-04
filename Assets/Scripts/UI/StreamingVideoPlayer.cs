using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// WebGL-safe video playback via StreamingAssets URL.
/// Browsers cannot play Unity VideoClip/.mov assets reliably; use H.264 MP4 instead.
/// </summary>
[RequireComponent(typeof(VideoPlayer))]
public class StreamingVideoPlayer : MonoBehaviour
{
    [Tooltip("Relative path under StreamingAssets, e.g. Videos/Tut1.mp4")]
    [SerializeField] private string streamingRelativePath;

    [SerializeField] private bool playWhenPrepared = true;

    private VideoPlayer _player;
    private bool _usingUrl;

    private void Awake()
    {
        _player = GetComponent<VideoPlayer>();
        if (_player == null || string.IsNullOrWhiteSpace(streamingRelativePath))
            return;

#if UNITY_WEBGL && !UNITY_EDITOR
        UseStreamingUrl();
#endif
    }

    private void OnEnable()
    {
        if (_player == null)
            _player = GetComponent<VideoPlayer>();

        if (_usingUrl && _player != null)
        {
            _player.prepareCompleted -= OnPrepared;
            _player.prepareCompleted += OnPrepared;
            if (!_player.isPrepared)
                _player.Prepare();
            else if (playWhenPrepared && !_player.isPlaying)
                _player.Play();
        }
    }

    private void OnDisable()
    {
        if (_player != null)
            _player.prepareCompleted -= OnPrepared;
    }

    private void UseStreamingUrl()
    {
        string path = streamingRelativePath.Replace('\\', '/').TrimStart('/');
        string url = Application.streamingAssetsPath + "/" + path;

        _player.source = VideoSource.Url;
        _player.url = url;
        _player.playOnAwake = false;
        _player.waitForFirstFrame = true;
        _player.skipOnDrop = true;
        _usingUrl = true;

        _player.prepareCompleted -= OnPrepared;
        _player.prepareCompleted += OnPrepared;
        _player.Prepare();
    }

    private void OnPrepared(VideoPlayer source)
    {
        if (playWhenPrepared && source != null && !source.isPlaying)
            source.Play();
    }
}
