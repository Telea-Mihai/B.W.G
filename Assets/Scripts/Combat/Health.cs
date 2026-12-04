using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool destroyOnDeath = true;

    private float bonusMax;

    public float MaxHealth => maxHealth + bonusMax;
    public float Current { get; private set; }
    public bool IsDead => Current <= 0f;

    public UnityEvent onDamaged;
    public UnityEvent onDeath;

    private void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        Current = Mathf.Max(0f, Current - amount);
        onDamaged?.Invoke();

        if (Current <= 0f)
            Die();
    }

    public void SetBonusMax(float bonus)
    {
        bonusMax = Mathf.Max(0f, bonus);
        if (!IsDead)
            Current = Mathf.Min(Current, MaxHealth);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;
        Current = Mathf.Min(MaxHealth, Current + amount);
    }

    public void ResetHealth()
    {
        bonusMax = 0f;
        Current = maxHealth;
    }

    private void Die()
    {
        onDeath?.Invoke();
        if (destroyOnDeath)
            Destroy(gameObject);
    }
}
