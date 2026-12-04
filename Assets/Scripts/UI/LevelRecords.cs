using UnityEngine;

public static class LevelRecords
{
    private const string ScoreKeyPrefix = "bwg.level.bestScore.";
    private const string TimeKeyPrefix = "bwg.level.bestTime.";

    public static bool TryGetBestScore(string sceneName, out int score)
    {
        score = 0;
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        string key = ScoreKeyPrefix + sceneName.Trim();
        if (!PlayerPrefs.HasKey(key))
            return false;

        score = PlayerPrefs.GetInt(key, 0);
        return true;
    }

    public static bool TryGetBestTime(string sceneName, out float seconds)
    {
        seconds = 0f;
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        string key = TimeKeyPrefix + sceneName.Trim();
        if (!PlayerPrefs.HasKey(key))
            return false;

        seconds = PlayerPrefs.GetFloat(key, 0f);
        return true;
    }

    // Keep high score / low time. True if either best improved.
    public static bool Submit(string sceneName, int finalScore, float elapsedSeconds)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        string name = sceneName.Trim();
        bool changed = false;

        string scoreKey = ScoreKeyPrefix + name;
        int bestScore = PlayerPrefs.GetInt(scoreKey, 0);
        if (!PlayerPrefs.HasKey(scoreKey) || finalScore > bestScore)
        {
            PlayerPrefs.SetInt(scoreKey, finalScore);
            changed = true;
        }

        if (elapsedSeconds >= 0f)
        {
            string timeKey = TimeKeyPrefix + name;
            float bestTime = PlayerPrefs.GetFloat(timeKey, float.MaxValue);
            if (!PlayerPrefs.HasKey(timeKey) || elapsedSeconds < bestTime)
            {
                PlayerPrefs.SetFloat(timeKey, elapsedSeconds);
                changed = true;
            }
        }

        if (changed)
            PlayerPrefs.Save();

        return changed;
    }

    public static string FormatTime(float seconds)
    {
        if (seconds < 0f)
            seconds = 0f;

        int total = Mathf.FloorToInt(seconds);
        int m = total / 60;
        int s = total % 60;
        return $"{m}:{s:00}";
    }
}
