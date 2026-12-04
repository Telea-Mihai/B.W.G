using UnityEngine;

public static class GameSettings
{
    private const string MasterVolumeKey = "bwg.settings.masterVolume";
    private const string QualityKey = "bwg.settings.quality";
    private const string QualitySchemaKey = "bwg.settings.qualitySchema";
    private const int QualitySchemaVersion = 2; // 1 = Mobile/PC, 2 = Low/Medium/High/Ultra

    public const float DefaultMasterVolume = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnBoot()
    {
        MigrateQualityPrefsIfNeeded();
        ApplyAll();
    }

    private static void MigrateQualityPrefsIfNeeded()
    {
        int schema = PlayerPrefs.GetInt(QualitySchemaKey, 1);
        if (schema >= QualitySchemaVersion)
            return;

        // Old project only had Mobile(0) / PC(1). Map PC → High(2).
        if (PlayerPrefs.HasKey(QualityKey))
        {
            int old = PlayerPrefs.GetInt(QualityKey, 1);
            int mapped = old <= 0 ? 0 : 2;
            PlayerPrefs.SetInt(QualityKey, mapped);
        }

        PlayerPrefs.SetInt(QualitySchemaKey, QualitySchemaVersion);
        PlayerPrefs.Save();
    }

    public static float GetMasterVolume()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume));
    }

    public static void SetMasterVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        PlayerPrefs.Save();
        AudioListener.volume = volume;
    }

    public static int GetQualityLevel()
    {
        int max = Mathf.Max(0, QualitySettings.names.Length - 1);
        int stored = PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel());
        return Mathf.Clamp(stored, 0, max);
    }

    public static void SetQualityLevel(int index)
    {
        int max = Mathf.Max(0, QualitySettings.names.Length - 1);
        index = Mathf.Clamp(index, 0, max);
        PlayerPrefs.SetInt(QualityKey, index);
        PlayerPrefs.Save();
        QualitySettings.SetQualityLevel(index, true);
    }

    public static string[] GetQualityNames()
    {
        return QualitySettings.names;
    }

    public static void ApplyAll()
    {
        AudioListener.volume = GetMasterVolume();
        QualitySettings.SetQualityLevel(GetQualityLevel(), true);
    }
}
