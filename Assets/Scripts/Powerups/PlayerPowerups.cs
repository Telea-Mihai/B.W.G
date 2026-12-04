using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerPowerups : MonoBehaviour
{
    public static event Action OnCleared;

    private struct Buff
    {
        public float Magnitude;
        public float TimeLeft;
        public bool Timed;
    }

    private static readonly PowerupKind[] Kinds = (PowerupKind[])Enum.GetValues(typeof(PowerupKind));

    private readonly Dictionary<PowerupKind, Buff> _buffs = new Dictionary<PowerupKind, Buff>();
    private Health _health;
    private GunManager _guns;

    public float MovementSpeedMultiplier => Multiplier(PowerupKind.MovementSpeed);
    public float BulletForceMultiplier => Multiplier(PowerupKind.BulletForce);
    public float DamageMultiplier => Multiplier(PowerupKind.Damage);
    public float FireRateMultiplier => Multiplier(PowerupKind.FireRate);
    public float AmmoMultiplier => Multiplier(PowerupKind.AmmoCount);

    private void Awake()
    {
        _health = GetComponent<Health>();
        _guns = GetComponent<GunManager>() ?? GetComponentInChildren<GunManager>();
    }

    public bool IsActive(PowerupKind kind)
    {
        return _buffs.ContainsKey(kind);
    }
    
    public float TimeLeft(PowerupKind kind)
    {
        if (!_buffs.TryGetValue(kind, out var buff))
            return 0f;
        return buff.Timed ? buff.TimeLeft : -1f;
    }

    public void Apply(PowerupKind kind, float magnitude, float duration)
    {
        if (kind == PowerupKind.Health)
            magnitude = Mathf.Max(0f, magnitude);
        else
            magnitude = Mathf.Max(1f, magnitude);

        _buffs[kind] = new Buff
        {
            Magnitude = magnitude,
            Timed = duration > 0f,
            TimeLeft = duration
        };

        if (kind == PowerupKind.Health)
            ApplyHealth(magnitude);
        else if (kind == PowerupKind.AmmoCount)
            _guns?.OnAmmoCapacityChanged(true);

        if (kind == PowerupKind.FireRate)
        {
            _guns.overrideCocking = true;
        }
    }

    public void ClearAll()
    {
        bool hadHealth = _buffs.ContainsKey(PowerupKind.Health);
        bool hadAmmo = _buffs.ContainsKey(PowerupKind.AmmoCount);
        bool hadFireRate = _buffs.ContainsKey(PowerupKind.FireRate);
        _buffs.Clear();

        if (hadHealth && _health != null)
            _health.SetBonusMax(0f);
        if (hadAmmo)
            _guns?.OnAmmoCapacityChanged(false);
        if(hadFireRate)
            _guns.overrideCocking = false;

        OnCleared?.Invoke();
    }

    private void Update()
    {
        if (_buffs.Count == 0)
            return;

        float dt = Time.deltaTime;
        for (int i = 0; i < Kinds.Length; i++)
        {
            PowerupKind kind = Kinds[i];
            if (!_buffs.TryGetValue(kind, out var buff) || !buff.Timed)
                continue;

            buff.TimeLeft -= dt;
            if (buff.TimeLeft <= 0f)
                Expire(kind);
            else
                _buffs[kind] = buff;
        }
    }

    private void Expire(PowerupKind kind)
    {
        _buffs.Remove(kind);
        if (kind == PowerupKind.Health && _health != null)
            _health.SetBonusMax(0f);
        else if (kind == PowerupKind.AmmoCount)
            _guns?.OnAmmoCapacityChanged(false);
    }

    private void ApplyHealth(float amount)
    {
        if (_health == null || _health.IsDead || amount <= 0f)
            return;

        _health.SetBonusMax(amount);
        _health.Heal(amount);
    }

    private float Multiplier(PowerupKind kind)
    {
        if (_buffs.TryGetValue(kind, out var buff) && buff.Magnitude > 0f)
            return buff.Magnitude;
        return 1f;
    }
}
