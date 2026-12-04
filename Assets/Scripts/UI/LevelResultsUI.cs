using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelResultsUI : MonoBehaviour
{
    public static LevelResultsUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject panelRoot;

    [Header("Breakdown")]
    [SerializeField] private TMP_Text combatScoreText;
    [SerializeField] private TMP_Text killsText;
    [SerializeField] private TMP_Text clearBonusText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text timeAwardText;
    [SerializeField] private TMP_Text finalScoreText;

    [Header("Continue")]
    [SerializeField] private Button continueButton;

    private string _nextSceneName;
    private bool _open;
    private float _savedTimeScale = 1f;
    private FpsController _fps;
    private GunManager _guns;
    private bool _disabledFps;
    private bool _disabledGuns;

    public bool IsOpen => _open;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (continueButton != null)
            continueButton.onClick.AddListener(Continue);
    }

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(Continue);

        if (Instance == this)
            Instance = null;

        if (_open)
            RestoreGameplay();
    }

    public void Show(LevelResult result, string nextSceneName)
    {
        if (_open)
            return;

        if (PauseMenu.Instance != null && PauseMenu.Instance.IsOpen)
            PauseMenu.Instance.Resume();

        _open = true;
        _nextSceneName = nextSceneName;

        LevelRecords.Submit(SceneManager.GetActiveScene().name, result.finalScore, result.elapsedSeconds);

        FreezeGameplay();
        ApplyTexts(result);

        if (panelRoot != null)
            panelRoot.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Continue()
    {
        if (!_open)
            return;

        RestoreGameplay();
        _open = false;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (string.IsNullOrEmpty(_nextSceneName))
        {
            Debug.LogWarning("LevelResultsUI: nextSceneName is empty.");
            return;
        }

        SceneLoader.Load(_nextSceneName);
    }

    private void ApplyTexts(LevelResult result)
    {
        if (combatScoreText != null)
            combatScoreText.text = result.combatScore.ToString("N0");

        if (killsText != null)
            killsText.text = $"{result.kills} / {result.enemyTotal}";

        if (clearBonusText != null)
        {
            clearBonusText.text = result.fullClear
                ? $"+{result.clearBonusAwarded:N0}"
                : "0";
        }

        if (timeText != null)
            timeText.text = FormatTime(result.elapsedSeconds);

        if (timeAwardText != null)
        {
            if (result.timeAward > 0)
            {
                string tier = string.IsNullOrEmpty(result.timeTierLabel)
                    ? string.Empty
                    : $" ({result.timeTierLabel})";
                timeAwardText.text = $"+{result.timeAward:N0}{tier}";
            }
            else
            {
                timeAwardText.text = "0";
            }
        }

        if (finalScoreText != null)
            finalScoreText.text = result.finalScore.ToString("N0");
    }

    private static string FormatTime(float seconds)
    {
        if (seconds < 0f)
            seconds = 0f;

        int total = Mathf.FloorToInt(seconds);
        int m = total / 60;
        int s = total % 60;
        return $"{m}:{s:00}";
    }

    private void FreezeGameplay()
    {
        _savedTimeScale = Time.timeScale;
        if (_savedTimeScale <= 0f)
            _savedTimeScale = 1f;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        ResolvePlayerControls();

        if (_fps != null && _fps.enabled)
        {
            _fps.enabled = false;
            _disabledFps = true;
        }

        if (_guns != null)
        {
            _guns.Paused = true;
            if (_guns.enabled)
            {
                _guns.enabled = false;
                _disabledGuns = true;
            }
        }
    }

    private void RestoreGameplay()
    {
        Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
        AudioListener.pause = false;

        if (_disabledFps && _fps != null)
            _fps.enabled = true;
        _disabledFps = false;

        if (_guns != null)
            _guns.Paused = false;

        if (_disabledGuns && _guns != null)
            _guns.enabled = true;
        _disabledGuns = false;
    }

    private void ResolvePlayerControls()
    {
        if (_fps != null)
            return;

        _fps = FindAnyObjectByType<FpsController>();
        if (_fps != null)
            _guns = _fps.GetComponent<GunManager>() ?? _fps.GetComponentInParent<GunManager>();
    }
}
