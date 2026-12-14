
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text healthText;

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged += UpdateHealth;
        }
    }

    private void Start()
    {
        if (playerHealth == null)
        {
            Debug.LogError("HealthUI: Player Health is not assigned!");
            return;
        }

        healthBar.minValue = 0f;
        healthBar.maxValue = playerHealth.MaxHealth;

        UpdateHealth(
            playerHealth.CurrentHealth,
            playerHealth.MaxHealth
        );
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= UpdateHealth;
        }
    }

    private void UpdateHealth(float current, float maximum)
    {
        healthBar.value = current;
        healthText.text = $"{current:0} / {maximum:0}";
    }
}
