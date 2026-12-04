using System;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerLife : MonoBehaviour
{
    public static bool IsAwaitingRespawn { get; private set; }
    public static event Action RespawnCompleted;

    private Health _health;
    private Rigidbody _rb;
    private FpsController _fps;
    private PlayerPowerups _powerups;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _powerups = GetComponent<PlayerPowerups>();
        _fps = GetComponent<FpsController>() ?? GetComponentInParent<FpsController>();
        _rb = GetComponent<Rigidbody>() ?? GetComponentInParent<Rigidbody>();
        _health.onDeath.AddListener(OnDeath);
    }

    private void OnDestroy()
    {
        IsAwaitingRespawn = false;
    }

    public static void ClearAwaitingRespawn()
    {
        IsAwaitingRespawn = false;
        RespawnCompleted?.Invoke();
    }

    private void OnDeath()
    {
        IsAwaitingRespawn = true;
        _powerups?.ClearAll();
        _health.ResetHealth();
        if (_rb != null && _fps != null)
            Checkpoint.Respawn(_rb, _fps);

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowStory("Ouch. Bounce back.", 2f);
    }
}
