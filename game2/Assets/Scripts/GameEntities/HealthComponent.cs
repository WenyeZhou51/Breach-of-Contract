using System;
using UnityEngine;

public class HealthComponent
{
    public int MaxHealth { get; private set; }
    public int CurrentHealth { get; private set; }

    public event Action<int, int> Damaged;
    public event Action<int, int> Healed;
    public event Action MaxHealthChanged;
    public event Action Died;

    public void Initialise(int maxHealth)
    {
        Initialise(maxHealth, maxHealth);
    }

    public void Initialise(int maxHealth, int currentHealth)
    {
        MaxHealth = Mathf.Max(1, maxHealth);
        CurrentHealth = Mathf.Clamp(currentHealth, 1, MaxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || CurrentHealth <= 0)
        {
            return;
        }

        int previous = CurrentHealth;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        Damaged?.Invoke(previous, CurrentHealth);

        if (CurrentHealth <= 0)
        {
            Die();
        }
    }

    public int Heal(int amount)
    {
        if (amount <= 0 || CurrentHealth <= 0)
        {
            return 0;
        }

        int previous = CurrentHealth;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        int gained = CurrentHealth - previous;
        if (gained > 0)
        {
            Healed?.Invoke(previous, CurrentHealth);
        }

        return gained;
    }

    public void AdjustMaxHealth(int delta)
    {
        if (delta == 0)
        {
            return;
        }

        MaxHealth = Mathf.Max(1, MaxHealth + delta);
        if (CurrentHealth > 0)
        {
            if (delta > 0)
            {
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + delta);
            }
            else
            {
                CurrentHealth = Mathf.Clamp(CurrentHealth, 1, MaxHealth);
            }
        }

        MaxHealthChanged?.Invoke();
    }

    private void Die()
    {
        Died?.Invoke();
    }
}
