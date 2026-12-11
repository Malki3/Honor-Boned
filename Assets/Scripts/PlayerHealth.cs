using System;
using UnityEngine;

// Health. Round/UI code only needs to subscribe to the events || 체력. 라운드/UI 담당은 이벤트만 구독하면 됨:
//   health.OnHealthChanged += (current, max) => { ... };
//   health.OnDied += () => { ... };
// Another merge test
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;

    private int currentHealth;

    public int CurrentHealth
    {
        get { return currentHealth; }
    }

    public bool IsDead
    {
        get { return currentHealth <= 0; }
    }

    public event Action<int, int> OnHealthChanged;   // (current, max || 현재, 최대)
    public event Action OnDied;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
        {
            return;
        }

        currentHealth -= damage;

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        Debug.Log(gameObject.name + " Health: " + currentHealth);

        if (OnHealthChanged != null)
        {
            OnHealthChanged(currentHealth, maxHealth);
        }

        if (currentHealth == 0 && OnDied != null)
        {
            OnDied();
        }
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;

        if (OnHealthChanged != null)
        {
            OnHealthChanged(currentHealth, maxHealth);
        }
    }
}
