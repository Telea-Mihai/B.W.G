using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    private const string ResourcesPrefabPath = "LoadingScreen";

    [Header("Content")]
    [SerializeField] private LoadingTips tips;

    [Header("UI")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Image screenshotImage;
    [SerializeField] private GameObject screenshotFrame;
    [SerializeField] private TMP_Text tipLabel;
    [SerializeField] private TMP_Text tipText;
    [SerializeField] private RectTransform spinner;

    [Header("Timing")]
    [SerializeField] private float fadeInDuration = 0.25f;
    [SerializeField] private float fadeOutDuration = 0.35f;
    [SerializeField] private float minimumDisplaySeconds = 1.75f;
    [SerializeField] private float spinnerDegreesPerSecond = 360f;

    private bool _loading;
    private Coroutine _loadRoutine;

    public bool IsLoading => _loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static void Load(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("SceneLoader.Load: scene name is empty.");
            return;
        }

        SceneLoader loader = EnsureInstance();
        if (loader == null)
            return;

        loader.BeginLoad(sceneName.Trim());
    }

    public static SceneLoader EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        SceneLoader existing = FindAnyObjectByType<SceneLoader>();
        if (existing != null)
        {
            Instance = existing;
            DontDestroyOnLoad(existing.gameObject);
            return existing;
        }

        GameObject prefab = Resources.Load<GameObject>(ResourcesPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("SceneLoader: no Resources/LoadingScreen.prefab");
            return null;
        }

        GameObject go = Instantiate(prefab);
        go.name = "LoadingScreen";
        DontDestroyOnLoad(go);
        Instance = go.GetComponent<SceneLoader>();
        if (Instance == null)
        {
            Debug.LogError("SceneLoader: LoadingScreen prefab has no SceneLoader component.");
            Destroy(go);
        }

        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        HideImmediate();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!_loading || spinner == null)
            return;

        spinner.Rotate(0f, 0f, -spinnerDegreesPerSecond * Time.unscaledDeltaTime);
    }

    private void BeginLoad(string sceneName)
    {
        if (_loading)
        {
            Debug.LogWarning($"SceneLoader: already loading; ignoring '{sceneName}'.");
            return;
        }

        if (_loadRoutine != null)
            StopCoroutine(_loadRoutine);

        _loadRoutine = StartCoroutine(LoadRoutine(sceneName));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        _loading = true;

        // Results / pause freeze time + audio; loading must run on unscaled time with sound.
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ApplyTipAndImage();
        ShowOverlay();

        yield return Fade(0f, 1f, fadeInDuration);

        float shownAt = Time.unscaledTime;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"SceneLoader: failed to start load for '{sceneName}'.");
            yield return Fade(1f, 0f, fadeOutDuration);
            HideImmediate();
            _loading = false;
            _loadRoutine = null;
            yield break;
        }

        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
            yield return null;

        float elapsed = Time.unscaledTime - shownAt;
        if (elapsed < minimumDisplaySeconds)
            yield return WaitUnscaled(minimumDisplaySeconds - elapsed);

        op.allowSceneActivation = true;

        while (!op.isDone)
            yield return null;

        yield return null; // let new scene Awake/Start settle under the black overlay

        yield return Fade(1f, 0f, fadeOutDuration);
        HideImmediate();

        _loading = false;
        _loadRoutine = null;
    }

    private void ApplyTipAndImage()
    {
        string tip = null;
        bool hasTip = tips != null && tips.TryGetRandomTip(out tip);
        if (tipText != null)
            tipText.text = hasTip ? tip : string.Empty;

        if (tipLabel != null)
            tipLabel.gameObject.SetActive(hasTip);

        if (tipText != null)
            tipText.gameObject.SetActive(hasTip);

        Sprite sprite = null;
        bool hasImage = tips != null && tips.TryGetRandomImage(out sprite);
        if (screenshotImage != null)
        {
            screenshotImage.sprite = hasImage ? sprite : null;
            screenshotImage.enabled = hasImage;
            if (hasImage)
                screenshotImage.preserveAspect = true;
        }

        if (screenshotFrame != null)
            screenshotFrame.SetActive(hasImage);
    }

    private void ShowOverlay()
    {
        if (panelRoot != null)
            panelRoot.SetActive(true);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }
    }

    private void HideImmediate()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (canvasGroup == null)
            yield break;

        if (duration <= 0f)
        {
            canvasGroup.alpha = to;
            yield break;
        }

        float t = 0f;
        canvasGroup.alpha = from;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private static IEnumerator WaitUnscaled(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
            yield return null;
    }
}
