using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    private int currentHealth;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0;

    public event Action HealthChanged;
    public event Action Damaged;
    public event Action Died;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        HealthChanged?.Invoke();
    }

    public void TakeDamage(int damage)
    {
        if(IsDead == true || damage <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        HealthChanged?.Invoke();
        Damaged?.Invoke();

        if(IsDead == true)
        {
            Died?.Invoke();
        }
    }
}
