using UnityEngine;

public class MedkitPickup : MonoBehaviour
{
    [Header("Настройки аптечки")]
    public float healAmount = 25f; // Сколько ХП восстанавливает
    public float rotationSpeed = 50f; // Скорость вращения (как у патронов)

    void Update()
    {
        // Крутим кубик для красоты
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        // Если коснулся игрок
        if (other.CompareTag("Player"))
        {
            // Ищем на нем скрипт здоровья
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();

            if (playerHealth != null)
            {
                // Пробуем вылечить игрока. Функция Heal вернет true, если ХП было меньше 100
                bool wasHealed = playerHealth.Heal(healAmount);

                // Если лечение прошло успешно (ХП прибавилось) — уничтожаем аптечку
                if (wasHealed)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}