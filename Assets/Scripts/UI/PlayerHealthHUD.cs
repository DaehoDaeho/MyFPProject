using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealthHUD : MonoBehaviour
{
    [SerializeField] private PlayerHealth health;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Image healthFill;
    [SerializeField] private Image damageFlash;

    private void OnEnable()
    {
        health.HealthChanged += Refresh;
        health.Damaged += Flash;
        Color color = damageFlash.color;
        color.a = 0.0f;
        damageFlash.color = color;
    }

    private void OnDisable()
    {
        health.HealthChanged -= Refresh;
        health.Damaged -= Flash;
    }

    void Refresh()
    {
        healthText.text = $"{health.CurrentHealth} / {health.MaxHealth}";
        healthFill.fillAmount = (float)health.CurrentHealth / Mathf.Max(1, health.MaxHealth);
    }

    void Flash()
    {
        Color color = damageFlash.color;
        color.a = 0.45f;
        damageFlash.color = color;
    }

    private void Update()
    {
        Color color = damageFlash.color;
        if(color.a <= 0.0f)
        {
            return;
        }

        color.a = Mathf.MoveTowards(color.a, 0.0f, 1.5f * Time.deltaTime);
        damageFlash.color = color;
    }
}
