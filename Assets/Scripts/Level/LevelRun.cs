using System;
using UnityEngine;

[Serializable]
public class LevelTimeTier
{
    public string label = "Fast";
    public float seconds = 60f;

    public int bonus = 5000;
}

[Serializable]
public class LevelResult
{
    public int combatScore;
    public int kills;
    public int enemyTotal;
    public bool fullClear;
    public int clearBonusAwarded;
    public float elapsedSeconds;
    public int timeAward;
    public string timeTierLabel;
    public int finalScore;
}

// Level clock + clear/time bonuses. Combat score stays on ScoreManager.
public class LevelRun : MonoBehaviour
{
    public static LevelRun Instance { get; private set; }

    [Header("Clear bonus")]
    [SerializeField] private int clearBonus = 5000;

    [Header("Time awards (no limit — under threshold only)")]
    [SerializeField] private LevelTimeTier[] timeTiers =
    {
        new LevelTimeTier { label = "Fast", seconds = 60f, bonus = 5000 },
        new LevelTimeTier { label = "Quick", seconds = 90f, bonus = 2500 },
        new LevelTimeTier { label = "Steady", seconds = 120f, bonus = 1000 },
    };

    [Header("Runtime")]
    [SerializeField] private int enemyTotal;
    [SerializeField] private float elapsedSeconds;
    [SerializeField] private bool finished;

    public int EnemyTotal => enemyTotal;

    // timeSinceLevelLoad already pauses when timeScale is 0
    public float ElapsedSeconds => finished ? elapsedSeconds : Time.timeSinceLevelLoad;

    public bool IsFinished => finished;
    public int ClearBonus => clearBonus;

    public int Kills
    {
        get
        {
            if (ScoreManager.Instance == null)
                return 0;
            return ScoreManager.Instance.Status.totalKills;
        }
    }

    public bool IsFullClear => enemyTotal > 0 && Kills >= enemyTotal;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        CountEnemies();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void CountEnemies()
    {
        var brains = FindObjectsByType<EnemyBrain>();
        enemyTotal = brains != null ? brains.Length : 0;
    }

    public LevelResult Finish()
    {
        if (!finished)
        {
            elapsedSeconds = Time.timeSinceLevelLoad;
            finished = true;
        }

        return ComputeResult();
    }

    public LevelResult ComputeResult()
    {
        float elapsed = finished ? elapsedSeconds : Time.timeSinceLevelLoad;
        int combat = ScoreManager.Instance != null ? ScoreManager.Instance.Status.totalScore : 0;
        int kills = Kills;
        bool clear = enemyTotal > 0 && kills >= enemyTotal;
        int clearAward = clear ? clearBonus : 0;

        ResolveTimeAward(elapsed, out int timeAward, out string tierLabel);

        return new LevelResult
        {
            combatScore = combat,
            kills = kills,
            enemyTotal = enemyTotal,
            fullClear = clear,
            clearBonusAwarded = clearAward,
            elapsedSeconds = elapsed,
            timeAward = timeAward,
            timeTierLabel = tierLabel,
            finalScore = combat + clearAward + timeAward,
        };
    }

    private void ResolveTimeAward(float elapsed, out int award, out string label)
    {
        award = 0;
        label = string.Empty;

        if (timeTiers == null || timeTiers.Length == 0)
            return;

        float bestSeconds = float.MaxValue;
        for (int i = 0; i < timeTiers.Length; i++)
        {
            LevelTimeTier tier = timeTiers[i];
            if (tier == null)
                continue;
            if (elapsed > tier.seconds)
                continue;

            // Best = highest bonus; tie-break toward the stricter (lower) time.
            bool betterBonus = tier.bonus > award;
            bool sameBonusStricter = tier.bonus == award && tier.seconds < bestSeconds;
            if (!betterBonus && !sameBonusStricter)
                continue;

            award = tier.bonus;
            bestSeconds = tier.seconds;
            label = string.IsNullOrEmpty(tier.label) ? string.Empty : tier.label;
        }
    }
}
