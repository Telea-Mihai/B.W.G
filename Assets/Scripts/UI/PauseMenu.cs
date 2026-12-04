using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject panelRoot;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button menuButton;

    [Header("Input")]
    [SerializeField] private InputActionReference pauseAction;

    [Header("Scenes")]
    [SerializeField] private string menuSceneName = "Menu";

    private bool _open;
    private float _savedTimeScale = 1f;
    private FpsController _fps;
    private GunManager _guns;
    private bool _disabledFps;
    private bool _disabledGuns;
    private CursorLockMode _savedCursorLock;
    private bool _savedCursorVisible;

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

        if (resumeButton != null)
            resumeButton.onClick.AddListener(Resume);

        if (menuButton != null)
            menuButton.onClick.AddListener(GoToMenu);
    }

    private void OnEnable()
    {
        EnablePauseAction();
    }

    private void OnDisable()
    {
        DisablePauseAction();
    }

    private void OnDestroy()
    {
        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(Resume);

        if (menuButton != null)
            menuButton.onClick.RemoveListener(GoToMenu);

        if (Instance == this)
            Instance = null;

        if (_open)
            RestoreGameplay();
    }

    private void Update()
    {
        if (SceneLoader.Instance != null && SceneLoader.Instance.IsLoading)
            return;

        if (LevelResultsUI.Instance != null && LevelResultsUI.Instance.IsOpen)
            return;

        if (!WasPausePressed())
            return;

        if (_open)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        if (_open)
            return;

        if (LevelResultsUI.Instance != null && LevelResultsUI.Instance.IsOpen)
            return;

        if (SceneLoader.Instance != null && SceneLoader.Instance.IsLoading)
            return;

        _open = true;
        FreezeGameplay();

        if (panelRoot != null)
            panelRoot.SetActive(true);

        _savedCursorLock = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        if (!_open)
            return;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        RestoreGameplay();
        _open = false;

        Cursor.lockState = _savedCursorLock;
        Cursor.visible = _savedCursorVisible;
    }

    public void GoToMenu()
    {
        if (!_open)
            return;

        if (panelRoot != null)
            panelRoot.SetActive(false);

        RestoreGameplay();
        _open = false;

        if (string.IsNullOrWhiteSpace(menuSceneName))
        {
            Debug.LogWarning("PauseMenu: menuSceneName is empty.");
            return;
        }

        SceneLoader.Load(menuSceneName.Trim());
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

    private bool WasPausePressed()
    {
        if (pauseAction != null && pauseAction.action != null)
            return pauseAction.action.WasPressedThisFrame();

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            return true;

        Gamepad pad = Gamepad.current;
        return pad != null && pad.startButton.wasPressedThisFrame;
    }

    private void EnablePauseAction()
    {
        if (pauseAction != null && pauseAction.action != null)
            pauseAction.action.Enable();
    }

    private void DisablePauseAction()
    {
        if (pauseAction != null && pauseAction.action != null)
            pauseAction.action.Disable();
    }
}
