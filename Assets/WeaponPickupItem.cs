using UnityEngine;

public class WeaponPickupItem : MonoBehaviour, IInteractable
{
    // ================== ДОБАВЛЕНО: ЗВУКИ ==================
    [Header("Звуки покупки/Подбора")]
    public AudioClip buySound; // Звук кассы или подбора
    [Range(0f, 1f)] public float buyVolume = 1f;
    // ======================================================

    public string weaponName = "Авто-Дробовик";
    public int cost = 1500; // ЦЕНА ПУШКИ
    public float holdTimeToPickup = 2.0f;

    public string GetInteractText()
    {
        return $"Удерживайте [E] чтобы купить {weaponName} [{cost} Очков]";
    }

    public float GetInteractTime()
    {
        return holdTimeToPickup;
    }

    public void Interact(GameObject player)
    {
        // Ищем кошелек
        PlayerPoints points = player.GetComponentInParent<PlayerPoints>();
        WeaponManager manager = player.GetComponentInParent<WeaponManager>();

        if (manager != null && points != null)
        {
            // Пытаемся списать бабки. Если вернет true - деньги списались
            if (points.SpendPoints(cost))
            {
                // ДОБАВЛЕНО: Играем звук покупки прямо в точке, где стояла пушка (3D Звук)
                if (buySound != null)
                {
                    AudioSource.PlayClipAtPoint(buySound, transform.position, buyVolume);
                }

                manager.UnlockWeapon2();
                Destroy(gameObject);
            }
            // Если вернет false, значит денег нет, ничего не произойдет
        }
    }
}