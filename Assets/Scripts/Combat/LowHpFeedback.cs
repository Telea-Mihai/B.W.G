using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Health))]
public class LowHpFeedback : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Health health;
    [Tooltip("Local Volume only — don't share the scene profile")]
    [SerializeField] private Volume damageVolume;
    [SerializeField] private AudioSource heartbeatSource;
    [SerializeField] private AudioClip heartbeatClip;

    [Header("Trigger")]
    [SerializeField, Range(0.05f, 1f)] private float effectStartNormalizedHp = 0.5f;

    [Header("Vignette")]
    [SerializeField] private Color vignetteColor = new Color(0.55f, 0.04f, 0.06f, 1f);
    [SerializeField, Range(0f, 1f)] private float maxVignetteIntensity = 0.48f;
    [SerializeField, Range(0.01f, 1f)] private float vignetteSmoothness = 0.4f;

    [Header("Discolor")]
    [SerializeField, Range(-100f, 0f)] private float maxDesaturation = -55f;
    [SerializeField, Range(0f, 1f)] private float maxColorFilter = 0.25f;
    [SerializeField] private Color criticalColorFilter = new Color(1f, 0.55f, 0.55f, 1f);

    [Header("Heartbeat")]
    [SerializeField, Range(0f, 1f)] private float maxHeartbeatVolume = 0.65f;
    [SerializeField] private float heartbeatIntervalAtStart = 1.05f;
    [SerializeField] private float heartbeatIntervalCritical = 0.38f;
    [SerializeField] private float heartbeatVolumeLerp = 5f;

    [Header("Hit Pulse")]
    [SerializeField] private bool pulseOnHit = true;
    [SerializeField, Range(0f, 1f)] private float hitPulseStrength = 0.28f;
    [SerializeField] private float hitPulseDecay = 5f;

    [Header("Smoothing")]
    [SerializeField] private float dangerLerpSpeed = 7f;

    private Vignette _vignette;
    private ColorAdjustments _colorAdjustments;
    private float _danger;
    private float _hitPulse;
    private float _beatTimer;
    private float _heartbeatVolume;
    private bool _overridesReady;

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();

        CacheVolumeOverrides();

        if (heartbeatSource == null)
            heartbeatSource = GetComponent<AudioSource>();

        if (heartbeatSource != null)
        {
            heartbeatSource.playOnAwake = false;
            heartbeatSource.loop = false;
            heartbeatSource.spatialBlend = 0f;
            heartbeatSource.volume = 0f;
        }

        if (pulseOnHit && health != null)
            health.onDamaged.AddListener(OnDamaged);
    }

    private void OnDestroy()
    {
        if (health != null)
            health.onDamaged.RemoveListener(OnDamaged);

        if (damageVolume != null)
            damageVolume.weight = 0f;
        ApplyVisuals(0f);
        StopHeartbeat();
    }

    private void OnDisable()
    {
        if (damageVolume != null)
            damageVolume.weight = 0f;
        ApplyVisuals(0f);
        StopHeartbeat();
        _danger = 0f;
        _hitPulse = 0f;
        _heartbeatVolume = 0f;
    }

    private void Update()
    {
        float targetDanger = EvaluateDanger();
        _danger = Mathf.MoveTowards(_danger, targetDanger, dangerLerpSpeed * Time.deltaTime);

        if (_hitPulse > 0f)
            _hitPulse = Mathf.MoveTowards(_hitPulse, 0f, hitPulseDecay * Time.deltaTime);

        float visualStrength = Mathf.Clamp01(_danger + _hitPulse);
        if (damageVolume != null)
            damageVolume.weight = visualStrength > 0.0001f ? 1f : 0f;

        ApplyVisuals(visualStrength);
        UpdateHeartbeat(_danger);
    }

    private void OnDamaged()
    {
        if (!pulseOnHit)
            return;
        _hitPulse = Mathf.Clamp01(_hitPulse + hitPulseStrength);
    }

    private float EvaluateDanger()
    {
        if (health == null || health.MaxHealth <= 0f || health.IsDead)
            return 0f;

        float hp01 = Mathf.Clamp01(health.Current / health.MaxHealth);
        float start = Mathf.Max(0.01f, effectStartNormalizedHp);
        return 1f - Mathf.Clamp01(Mathf.InverseLerp(0f, start, hp01));
    }

    private void CacheVolumeOverrides()
    {
        _overridesReady = false;
        _vignette = null;
        _colorAdjustments = null;

        if (damageVolume == null)
            return;

        damageVolume.weight = 0f;
        
        VolumeProfile profile = damageVolume.profile;
        if (profile == null)
            return;

        profile.TryGet(out _vignette);
        profile.TryGet(out _colorAdjustments);
        _overridesReady = _vignette != null || _colorAdjustments != null;

        if (_vignette != null)
        {
            _vignette.active = true;
            _vignette.color.Override(vignetteColor);
            _vignette.smoothness.Override(vignetteSmoothness);
            _vignette.intensity.Override(0f);
        }

        if (_colorAdjustments != null)
        {
            _colorAdjustments.active = true;
            _colorAdjustments.saturation.Override(0f);
            _colorAdjustments.colorFilter.Override(Color.white);
        }
    }

    private void ApplyVisuals(float strength)
    {
        if (!_overridesReady)
            return;

        if (_vignette != null)
        {
            _vignette.color.Override(vignetteColor);
            _vignette.smoothness.Override(vignetteSmoothness);
            _vignette.intensity.Override(maxVignetteIntensity * strength);
        }

        if (_colorAdjustments != null)
        {
            float desatStrength = _danger;
            _colorAdjustments.saturation.Override(maxDesaturation * desatStrength);

            if (maxColorFilter > 0f)
            {
                Color filter = Color.Lerp(Color.white, criticalColorFilter, maxColorFilter * desatStrength);
                _colorAdjustments.colorFilter.Override(filter);
            }
            else
            {
                _colorAdjustments.colorFilter.Override(Color.white);
            }
        }
    }

    private void UpdateHeartbeat(float danger)
    {
        if (heartbeatSource == null || heartbeatClip == null)
            return;

        float targetVolume = maxHeartbeatVolume * danger;
        _heartbeatVolume = Mathf.MoveTowards(
            _heartbeatVolume,
            targetVolume,
            heartbeatVolumeLerp * Time.deltaTime);
        heartbeatSource.volume = _heartbeatVolume;

        if (danger <= 0.001f || _heartbeatVolume <= 0.001f)
        {
            _beatTimer = 0f;
            return;
        }

        _beatTimer -= Time.deltaTime;
        if (_beatTimer > 0f)
            return;

        heartbeatSource.PlayOneShot(heartbeatClip);
        float interval = Mathf.Lerp(heartbeatIntervalAtStart, heartbeatIntervalCritical, danger);
        _beatTimer = Mathf.Max(0.08f, interval);
    }

    private void StopHeartbeat()
    {
        _beatTimer = 0f;
        _heartbeatVolume = 0f;
        if (heartbeatSource != null)
        {
            heartbeatSource.Stop();
            heartbeatSource.volume = 0f;
        }
    }

}
