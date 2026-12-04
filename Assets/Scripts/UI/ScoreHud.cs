using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

[Serializable]
public class ScoreFeedRow
{
    public TMP_Text label;
    public CanvasGroup group;
    public Animator animator;
}

public class ScoreHud : MonoBehaviour
{
    private const string PopInState = "TextPopIn";
    private const string PopOutState = "TextPopOut";

    [Header("Score")]
    [SerializeField] private TMP_Text scoreText;

    [SerializeField] private int scoreNumber = 6;

    [Header("Multiplier")]
    [SerializeField] private TMP_Text multiplierText;
    [SerializeField] private Image multiplierBar;

    [Header("Hit mark")]
    [SerializeField] private GameObject hitMark;
    [SerializeField] private float hitMarkSeconds = 0.1f;

    [Header("Feed")]
    [SerializeField] private ScoreFeedRow[] feedRows;
    [SerializeField] private float feedSeconds = 3.5f;
    [SerializeField] private float feedFadeSeconds = 0.45f;
    [SerializeField] private float feedStaggerSeconds = 0.07f;
    [SerializeField] private float popOutSeconds = 0.25f;

    [Header("Sounds")] [SerializeField] private AudioClip rowClick;
    [SerializeField] private AudioSource rowClickSource;
    

    private readonly List<FeedLine> _feed = new List<FeedLine>();
    private RowVisual[] _rowVisuals;
    private ScoreManager _score;
    private int _seenKills;
    private float _hitHideAt = -1f;
    private bool _hooked;

    private struct FeedLine
    {
        public string text;
        public float showAt;
        public float outAt;
    }

    private struct RowVisual
    {
        public string text;
        public bool visible;
        public bool poppingOut;
        public float hideAt;
    }

    private void OnEnable()
    {
        EnsureRowVisuals();
        if (hitMark != null)
            hitMark.SetActive(false);
        HideRows();
        TryHook();
    }

    private void OnDisable()
    {
        Unhook();
    }

    private void Update()
    {
        if (!_hooked)
            TryHook();

        TickHitMark();
        TickFeed();

        if (_score == null)
            return;

        ScoreStatus status = _score.Status;
        if (multiplierText != null)
            multiplierText.text = status.nextKillMultiplier.ToString("0.00") + "x";

        if (multiplierBar != null)
        {
            float window = Mathf.Max(0.01f, status.streakWindow);
            multiplierBar.fillAmount = status.streak > 0 ? Mathf.Clamp01(status.streakTimeRemaining / window) : 0f;
        }
    }

    private void TryHook()
    {
        if (_hooked)
            return;

        if (_score == null)
            _score = ScoreManager.Instance;
        if (_score == null)
            return;

        _score.onScoreChanged.AddListener(OnScoreChanged);
        _score.onEnemyHit.AddListener(OnEnemyHit);
        _seenKills = _score.Status.totalKills;
        _hooked = true;
        ApplyScore(_score.Status);
    }

    private void Unhook()
    {
        if (!_hooked || _score == null)
        {
            _hooked = false;
            return;
        }

        _score.onScoreChanged.RemoveListener(OnScoreChanged);
        _score.onEnemyHit.RemoveListener(OnEnemyHit);
        _hooked = false;
    }

    private void OnEnemyHit()
    {
        if (hitMark == null)
            return;

        hitMark.SetActive(true);
        _hitHideAt = Time.time + Mathf.Max(0.02f, hitMarkSeconds);
    }

    private void OnScoreChanged(ScoreStatus status)
    {
        ApplyScore(status);

        if (status.totalKills < _seenKills)
        {
            _seenKills = status.totalKills;
            _feed.Clear();
            ClearRowVisuals();
            TickFeed();
            return;
        }

        if (status.totalKills > _seenKills && status.hasLastKill)
            PushKill(status);

        _seenKills = status.totalKills;
    }

    private void ApplyScore(ScoreStatus status)
    {
        if (scoreText != null)
            scoreText.text = "Score: " + status.totalScore.ToString("D6");
    }

    private void PushKill(ScoreStatus status)
    {
        int basePts = status.lastBasePoints;
        int streakPts = 0;
        int speedPts = 0;
        int airPts = 0;
        int running = basePts;

        if (status.lastStreakMultiplier > 1.001f)
        {
            int next = Mathf.RoundToInt(running * status.lastStreakMultiplier);
            streakPts = Mathf.Max(0, next - running);
            running += streakPts;
        }

        if (status.lastSpeedMultiplier > 1.001f)
        {
            int next = Mathf.RoundToInt(running * status.lastSpeedMultiplier);
            speedPts = Mathf.Max(0, next - running);
            running += speedPts;
        }

        if (status.lastAirborneMultiplier > 1.001f)
        {
            int next = Mathf.RoundToInt(running * status.lastAirborneMultiplier);
            airPts = Mathf.Max(0, next - running);
            running += airPts;
        }

        int drift = status.lastKillPoints - (basePts + streakPts + speedPts + airPts);
        if (drift != 0)
        {
            if (airPts > 0) airPts += drift;
            else if (speedPts > 0) speedPts += drift;
            else if (streakPts > 0) streakPts += drift;
            else basePts += drift;
        }

        var lines = new List<string>(4);
        if (basePts > 0)
            lines.Add(Line(basePts, status.lastEnemy.ToString()));
        if (streakPts > 0)
            lines.Add(Line(streakPts, "Streak"));
        if (speedPts > 0)
            lines.Add(Line(speedPts, "Speed"));
        if (airPts > 0)
            lines.Add(Line(airPts, "Airborne"));

        float now = Time.time;
        float hold = Mathf.Max(0.2f, feedSeconds);
        float stagger = Mathf.Max(0f, feedStaggerSeconds);
        float diesAt = now + hold;

        // Newest kill on top; stagger so lines cascade
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            int staggerIndex = lines.Count - 1 - i;
            _feed.Insert(0, new FeedLine
            {
                text = lines[i],
                showAt = now + staggerIndex * stagger,
                outAt = diesAt + staggerIndex * stagger
            });
        }

        int cap = feedRows != null ? feedRows.Length : 0;
        while (_feed.Count > cap && cap >= 0)
            _feed.RemoveAt(_feed.Count - 1);
    }

    private static string Line(int points, string reason)
    {
        return "+" + points.ToString("N0") + "  " + reason;
    }

    private void TickHitMark()
    {
        if (hitMark == null || !hitMark.activeSelf)
            return;
        if (Time.time >= _hitHideAt)
            hitMark.SetActive(false);
    }

    private void TickFeed()
    {
        if (feedRows == null)
            return;

        EnsureRowVisuals();

        float now = Time.time;
        float fade = Mathf.Max(0.01f, feedFadeSeconds);
        float outDur = Mathf.Max(0.05f, popOutSeconds);

        for (int i = _feed.Count - 1; i >= 0; i--)
        {
            ScoreFeedRow row = i < feedRows.Length ? feedRows[i] : null;
            bool animated = row != null && row.animator != null;
            float goneAt = animated
                ? _feed[i].outAt + outDur
                : _feed[i].outAt + (row != null && row.group != null ? fade : 0f);
            if (now >= goneAt)
                _feed.RemoveAt(i);
        }

        for (int i = 0; i < feedRows.Length; i++)
        {
            ScoreFeedRow row = feedRows[i];
            if (row == null)
                continue;

            RowVisual visual = _rowVisuals[i];
            GameObject root = RowRoot(row);

            bool hasLine = i < _feed.Count;
            bool waitingToShow = hasLine && now < _feed[i].showAt;
            bool popping = hasLine && now >= _feed[i].outAt;
            bool wantShow = hasLine && !waitingToShow;
            string wantText = hasLine ? _feed[i].text : null;

            if (wantShow && popping)
            {
                BeginOrHoldPopOut(ref visual, row, root, wantText, now, outDur);
                if (row.group != null && row.animator == null)
                {
                    float alpha = 1f - Mathf.Clamp01((now - _feed[i].outAt) / fade);
                    row.group.alpha = alpha;
                }

                _rowVisuals[i] = visual;
                continue;
            }

            if (wantShow)
            {
                bool becameVisible = !visual.visible || visual.poppingOut;
                bool textChanged = visual.text != wantText;

                ActivateRoot(root);

                if (row.label != null && (becameVisible || textChanged))
                    row.label.text = wantText;

                if (becameVisible)
                {
                    PlayState(row, PopInState);
                    rowClickSource.pitch = Random.Range(0.8f, 1.2f);
                    rowClickSource.PlayOneShot(rowClick);
                }

                if (row.group != null && row.animator == null)
                    row.group.alpha = 1f;

                visual.visible = true;
                visual.poppingOut = false;
                visual.text = wantText;
                visual.hideAt = -1f;
                _rowVisuals[i] = visual;
                continue;
            }

            // Empty / not yet shown
            if (visual.poppingOut)
            {
                if (now >= visual.hideAt)
                    ForceHide(ref visual, row, root);
                _rowVisuals[i] = visual;
                continue;
            }

            if (visual.visible && row.animator != null && !waitingToShow)
            {
                BeginOrHoldPopOut(ref visual, row, root, visual.text, now, outDur);
                _rowVisuals[i] = visual;
                continue;
            }

            ForceHide(ref visual, row, root);
            _rowVisuals[i] = visual;
        }
    }

    private void BeginOrHoldPopOut(ref RowVisual visual, ScoreFeedRow row, GameObject root, string text, float now, float outDur)
    {
        if (!visual.poppingOut)
        {
            ActivateRoot(root);
            if (row.label != null && text != null)
                row.label.text = text;
            PlayState(row, PopOutState);

            visual.poppingOut = true;
            visual.visible = true;
            visual.text = text;
            visual.hideAt = now + outDur;
            return;
        }

        if (row.label != null && text != null && visual.text != text)
        {
            row.label.text = text;
            visual.text = text;
        }
    }

    private static void ForceHide(ref RowVisual visual, ScoreFeedRow row, GameObject root)
    {
        if (root != null && root.activeSelf)
            root.SetActive(false);
        if (row != null && row.group != null)
            row.group.alpha = 0f;
        visual.visible = false;
        visual.poppingOut = false;
        visual.text = null;
        visual.hideAt = -1f;
    }

    private static void ActivateRoot(GameObject root)
    {
        if (root != null && !root.activeSelf)
            root.SetActive(true);
    }

    private void EnsureRowVisuals()
    {
        int n = feedRows != null ? feedRows.Length : 0;
        if (_rowVisuals != null && _rowVisuals.Length == n)
            return;
        _rowVisuals = new RowVisual[n];
    }

    private void ClearRowVisuals()
    {
        EnsureRowVisuals();
        for (int i = 0; i < _rowVisuals.Length; i++)
            _rowVisuals[i] = default;
    }

    private void HideRows()
    {
        if (feedRows == null)
            return;

        EnsureRowVisuals();
        for (int i = 0; i < feedRows.Length; i++)
        {
            ForceHide(ref _rowVisuals[i], feedRows[i], RowRoot(feedRows[i]));
            _rowVisuals[i] = default;
        }
    }

    private static void PlayState(ScoreFeedRow row, string stateName)
    {
        if (row == null || row.animator == null)
            return;

        Animator anim = row.animator;
        if (!anim.enabled)
            anim.enabled = true;
        if (!anim.gameObject.activeInHierarchy)
            return;

        anim.Play(stateName, 0, 0f);
        anim.Update(0f);
    }

    private static GameObject RowRoot(ScoreFeedRow row)
    {
        if (row == null)
            return null;
        if (row.animator != null)
            return row.animator.gameObject;
        if (row.group != null)
            return row.group.gameObject;
        if (row.label != null)
            return row.label.gameObject;
        return null;
    }
}
