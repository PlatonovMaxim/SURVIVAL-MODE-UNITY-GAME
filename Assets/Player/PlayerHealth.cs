using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    [Header("Настройки здоровья")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Интерфейс")]
    public TextMeshProUGUI healthText;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateUI();
    }

    public void TakeDamage(float damageAmount)
    {
        currentHealth -= damageAmount;
        if (currentHealth < 0) currentHealth = 0;

        UpdateUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // НОВОЕ: Функция для лечения
    // Возвращает true, если вылечили, и false, если здоровье и так полное
    public bool Heal(float healAmount)
    {
        // Если здоровье уже максимальное, говорим "Не-а, не лечим"
        if (currentHealth >= maxHealth)
        {
            return false;
        }

        // Прибавляем ХП
        currentHealth += healAmount;

        // Если перелечили больше 100, срезаем до 100
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }

        UpdateUI();
        Debug.Log("Подобрал аптечку! ХП: " + currentHealth);
        return true; // Успешно вылечили
    }

    void UpdateUI()
    {
        if (healthText != null)
        {
            healthText.text = "HP: " + Mathf.RoundToInt(currentHealth).ToString();
        }
    }

    void Die()
    {
        Debug.Log("Игрок умер!");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    // НОВОЕ: Функция для баффа максимального ХП
    // Флаг: куплен ли Живчик?
    public bool hasHealthBuff = false;

    // Теперь функция возвращает bool (успешно или нет)
    public bool AddMaxHealth(float bonusHealth)
    {
        if (hasHealthBuff) return false; // Если уже есть - отказываем

        hasHealthBuff = true; // Запоминаем, что выпили
        maxHealth += bonusHealth;
        currentHealth += bonusHealth;
        UpdateUI();
        Debug.Log("Живчик выкурен! Макс ХП: " + maxHealth);

        return true; // Успех!
    }
}