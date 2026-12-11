using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    [Header("Настройки")]
    public int ammoAmount = 12;
    public float rotationSpeed = 50f;

    void Update()
    {
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Теперь ищем Менеджер оружия на игроке, а не саму пушку
            WeaponManager wm = other.GetComponent<WeaponManager>();

            if (wm != null)
            {
                // Если патронов уже максимум - не подбираем
                if (wm.sharedReserveAmmo >= wm.maxSharedReserveAmmo)
                {
                    return;
                }

                // Даем общие патроны в менеджер
                wm.AddSharedAmmo(ammoAmount);

                Destroy(gameObject);
            }
        }
    }
}