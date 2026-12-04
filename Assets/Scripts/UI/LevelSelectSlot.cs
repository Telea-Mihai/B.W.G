using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelSelectSlot : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private string displayName;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Button playButton;

    public string SceneName => sceneName;

    private void Awake()
    {
        if (playButton != null)
            playButton.onClick.AddListener(Play);
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(Play);
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Configure(string scene, string title)
    {
        sceneName = scene;
        displayName = title;
        Refresh();
    }

    public void Refresh()
    {
        if (titleText != null)
        {
            titleText.text = string.IsNullOrEmpty(displayName)
                ? sceneName
                : displayName;
        }

        if (scoreText != null)
        {
            scoreText.text = LevelRecords.TryGetBestScore(sceneName, out int score)
                ? $"Score: {score:N0}"
                : "Score: —";
        }

        if (timeText != null)
        {
            timeText.text = LevelRecords.TryGetBestTime(sceneName, out float seconds)
                ? $"Best time: {LevelRecords.FormatTime(seconds)}"
                : "Best time: —";
        }
    }

    public void Play()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("LevelSelectSlot: sceneName is empty.");
            return;
        }

        SceneLoader.Load(sceneName.Trim());
    }
}
