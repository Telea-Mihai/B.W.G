using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Main buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button levelSelectButton;
    [SerializeField] private Button tutorialButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Back buttons")]
    [SerializeField] private Button levelSelectBackButton;
    [SerializeField] private Button settingsBackButton;

    [Header("Scene names")]
    [SerializeField] private string playSceneName = "Level_Neighborhood";
    [SerializeField] private string tutorialSceneName = "Tutorial";

    [Header("Camera")]
    [SerializeField] private MenuCameraDirector cameraDirector;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (cameraDirector == null)
            cameraDirector = FindAnyObjectByType<MenuCameraDirector>();

        Wire(playButton, OnPlay);
        Wire(levelSelectButton, OnOpenLevelSelect);
        Wire(tutorialButton, OnTutorial);
        Wire(settingsButton, OnOpenSettings);
        Wire(quitButton, OnQuit);
        Wire(levelSelectBackButton, OnBackToMain);
        Wire(settingsBackButton, OnBackToMain);

        ShowMain();
    }

    private void OnDestroy()
    {
        Unwire(playButton, OnPlay);
        Unwire(levelSelectButton, OnOpenLevelSelect);
        Unwire(tutorialButton, OnTutorial);
        Unwire(settingsButton, OnOpenSettings);
        Unwire(quitButton, OnQuit);
        Unwire(levelSelectBackButton, OnBackToMain);
        Unwire(settingsBackButton, OnBackToMain);
    }

    public void OnPlay()
    {
        LoadScene(playSceneName);
    }

    public void OnTutorial()
    {
        LoadScene(tutorialSceneName);
    }

    public void OnOpenLevelSelect()
    {
        if (cameraDirector != null)
            cameraDirector.GoTo(MenuCameraDirector.View.LevelSelect);
        SetPanel(levelSelectPanel);
        RefreshLevelSlots();
    }

    public void OnOpenSettings()
    {
        if (cameraDirector != null)
            cameraDirector.GoTo(MenuCameraDirector.View.Settings);
        SetPanel(settingsPanel);
    }

    public void OnBackToMain()
    {
        if (cameraDirector != null)
            cameraDirector.GoTo(MenuCameraDirector.View.Home);
        ShowMain();
    }

    public void OnQuit()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowMain()
    {
        SetPanel(mainPanel);
    }

    private void SetPanel(GameObject active)
    {
        if (mainPanel != null)
            mainPanel.SetActive(active == mainPanel);
        if (levelSelectPanel != null)
            levelSelectPanel.SetActive(active == levelSelectPanel);
        if (settingsPanel != null)
            settingsPanel.SetActive(active == settingsPanel);
    }

    private void RefreshLevelSlots()
    {
        if (levelSelectPanel == null)
            return;

        var slots = levelSelectPanel.GetComponentsInChildren<LevelSelectSlot>(true);
        for (int i = 0; i < slots.Length; i++)
            slots[i].Refresh();
    }

    private static void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("MainMenuController: scene name is empty.");
            return;
        }

        SceneLoader.Load(sceneName.Trim());
    }

    private static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private static void Unwire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.RemoveListener(action);
    }
}
