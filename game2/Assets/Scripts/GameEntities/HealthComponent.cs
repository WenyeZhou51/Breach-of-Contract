using System;
using UnityEngine;

public class HealthComponent
{
    public int MaxHealth { get; private set; }
    public int CurrentHealth { get; private set; }

    public event Action<int, int> Damaged;
    public event Action Died;

    public void Initialise(int maxHealth)
    {
        MaxHealth = maxHealth;
        CurrentHealth = maxHealth;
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

    private void Die()
    {
        Died?.Invoke();
    }
}
