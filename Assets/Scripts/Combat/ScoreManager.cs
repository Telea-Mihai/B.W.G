using System;
using UnityEngine;
using UnityEngine.Events;

// Live score snapshot — ScoreManager owns this and mutates in place.
// kill points = round(base * streak * speed * air)
[Serializable]
public class ScoreStatus
{
    public int totalScore;
    public int totalKills;
    public int bestStreak;

    public int streak;
    public float streakTimeRemaining;
    public float streakWindow;
    public float streakMultiplier;
    public float nextStreakMultiplier;

    public float speed;
    public bool airborne;
    public float speedMultiplier;
    public float airborneMultiplier;

    public float nextKillMultiplier; // what the next kill would score with

    public bool hasLastKill;
    public EnemyKind lastEnemy;
    public int lastBasePoints;
    public int lastKillPoints;
    public int lastStreak;
    public float lastStreakMultiplier;
    public float lastSpeed;
    public float lastSpeedMultiplier;
    public bool lastAirborne;
    public float lastAirborneMultiplier;
    public float lastCombinedMultiplier;
}

[Serializable]
public class ScoreStatusEvent : UnityEvent<ScoreStatus> { }

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Base points")]
    [SerializeField] private int policePoints = 100;
    [SerializeField] private int militaryPoints = 150;
    [SerializeField] private int dronePoints = 200;
    [SerializeField] private int helicopterPoints = 350;

    [Header("Streak")]
    [SerializeField] private float streakWindow = 4f;
    [SerializeField] private float streakStep = 0.25f;
    [SerializeField] private float maxStreakMultiplier = 3f;

    [Header("Speed")]
    [Tooltip("0 = use walk maxSpeed as the 1x floor")]
    [SerializeField] private float speedBonusStart;
    [SerializeField] private float speedForFullBonus = 48f;
    [SerializeField] private float maxSpeedMultiplier = 2f;

    [Header("Air")]
    [SerializeField] private float airborneBonus = 1.75f;

    [Header("Runtime")]
    [SerializeField] private ScoreStatus status = new ScoreStatus();

    public ScoreStatus Status => status;
    public ScoreStatusEvent onScoreChanged;
    public UnityEvent onEnemyHit;

    private FpsController _fps;
    private Health _health;
    private int _streak;
    private float _streakExpiresAt;
    private float _speed;
    private bool _airborne;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
        if (onScoreChanged == null)
            onScoreChanged = new ScoreStatusEvent();
        if (onEnemyHit == null)
            onEnemyHit = new UnityEvent();

        _fps = GetComponent<FpsController>() ?? GetComponentInParent<FpsController>();
        _health = GetComponent<Health>() ?? GetComponentInParent<Health>();
    }

    private void OnEnable()
    {
        if (_health != null)
            _health.onDeath.AddListener(BreakStreak);
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.onDeath.RemoveListener(BreakStreak);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        SampleMotion();
        bool broke = TickStreak();
        WriteLive();
        if (broke)
            Notify();
    }

    public ScoreStatus RegisterKill(EnemyKind kind)
    {
        if (_streak > 0 && Time.time >= _streakExpiresAt)
            _streak = 0;

        _streak++;
        _streakExpiresAt = Time.time + Mathf.Max(0.01f, streakWindow);
        if (_streak > status.bestStreak)
            status.bestStreak = _streak;

        SampleMotion();

        int basePoints = BasePointsFor(kind);
        float streakMul = StreakMultiplierFor(_streak);
        float speedMul = SpeedMultiplierFor(_speed);
        float airMul = _airborne ? AirBonus() : 1f;
        float combined = streakMul * speedMul * airMul;
        int points = Mathf.Max(0, Mathf.RoundToInt(basePoints * combined));

        status.totalScore += points;
        status.totalKills++;

        status.hasLastKill = true;
        status.lastEnemy = kind;
        status.lastBasePoints = basePoints;
        status.lastKillPoints = points;
        status.lastStreak = _streak;
        status.lastStreakMultiplier = streakMul;
        status.lastSpeed = _speed;
        status.lastSpeedMultiplier = speedMul;
        status.lastAirborne = _airborne;
        status.lastAirborneMultiplier = airMul;
        status.lastCombinedMultiplier = combined;

        WriteLive();
        Notify();
        return status;
    }

    public int BasePointsFor(EnemyKind kind)
    {
        switch (kind)
        {
            case EnemyKind.Military:
                return Mathf.Max(0, militaryPoints);
            case EnemyKind.Drone:
                return Mathf.Max(0, dronePoints);
            case EnemyKind.Helicopter:
                return Mathf.Max(0, helicopterPoints);
            default:
                return Mathf.Max(0, policePoints);
        }
    }

    public void BreakStreak()
    {
        if (_streak <= 0)
            return;

        _streak = 0;
        _streakExpiresAt = 0f;
        WriteLive();
        Notify();
    }

    public void ResetScore()
    {
        _streak = 0;
        _streakExpiresAt = 0f;
        status.totalScore = 0;
        status.totalKills = 0;
        status.bestStreak = 0;
        status.hasLastKill = false;
        status.lastEnemy = EnemyKind.Police;
        status.lastBasePoints = 0;
        status.lastKillPoints = 0;
        status.lastStreak = 0;
        status.lastStreakMultiplier = 1f;
        status.lastSpeed = 0f;
        status.lastSpeedMultiplier = 1f;
        status.lastAirborne = false;
        status.lastAirborneMultiplier = 1f;
        status.lastCombinedMultiplier = 1f;
        WriteLive();
        Notify();
    }

    private bool TickStreak()
    {
        if (_streak <= 0 || Time.time < _streakExpiresAt)
            return false;

        _streak = 0;
        _streakExpiresAt = 0f;
        return true;
    }

    private void SampleMotion()
    {
        if (_fps == null || _fps.rb == null)
        {
            _speed = 0f;
            _airborne = false;
            return;
        }

        _speed = _fps.rb.linearVelocity.magnitude;
        _airborne = !_fps.grounded;
    }

    private void WriteLive()
    {
        float window = Mathf.Max(0.01f, streakWindow);
        float remaining = _streak > 0 ? Mathf.Max(0f, _streakExpiresAt - Time.time) : 0f;
        int nextStreak = _streak > 0 ? _streak + 1 : 1;

        float speedMul = SpeedMultiplierFor(_speed);
        float airMul = _airborne ? AirBonus() : 1f;
        float nextStreakMul = StreakMultiplierFor(nextStreak);

        status.streak = _streak;
        status.streakTimeRemaining = remaining;
        status.streakWindow = window;
        status.streakMultiplier = StreakMultiplierFor(_streak);
        status.nextStreakMultiplier = nextStreakMul;

        status.speed = _speed;
        status.airborne = _airborne;
        status.speedMultiplier = speedMul;
        status.airborneMultiplier = airMul;
        status.nextKillMultiplier = nextStreakMul * speedMul * airMul;
    }

    private float StreakMultiplierFor(int streakCount)
    {
        if (streakCount <= 1)
            return 1f;

        float raw = 1f + (streakCount - 1) * Mathf.Max(0f, streakStep);
        return Mathf.Min(Mathf.Max(1f, maxStreakMultiplier), raw);
    }

    private float SpeedMultiplierFor(float speed)
    {
        float start = SpeedBonusStart();
        float full = Mathf.Max(start + 0.01f, speedForFullBonus);
        float cap = Mathf.Max(1f, maxSpeedMultiplier);
        float t = Mathf.InverseLerp(start, full, speed);
        return Mathf.Lerp(1f, cap, t);
    }

    private float SpeedBonusStart()
    {
        if (speedBonusStart > 0f)
            return speedBonusStart;
        if (_fps != null && _fps.maxSpeed > 0f)
            return _fps.maxSpeed;
        return 20f;
    }

    private float AirBonus()
    {
        return Mathf.Max(1f, airborneBonus);
    }

    public void NotifyHit()
    {
        onEnemyHit?.Invoke();
    }

    private void Notify()
    {
        onScoreChanged?.Invoke(status);
    }
}
