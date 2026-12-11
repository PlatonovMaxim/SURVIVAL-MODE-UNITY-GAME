using UnityEngine;

public class PerkSpeedster : MonoBehaviour, IInteractable
{
    [Header("Настройки Перка")]
    public string perkName = "Стамин-ап";
    public int cost = 2000; // Цена
    public float speedBonus = 3f;
    public float holdTimeToPickup = 1.5f;

    private bool isBought = false;

    public string GetInteractText()
    {
        if (isBought) return perkName + " (Уже выпито)";

        return $"Удерживайте [E] чтобы купить {perkName} [{cost} Очков]";
    }

    public float GetInteractTime()
    {
        return holdTimeToPickup;
    }

    public void Interact(GameObject player)
    {
        if (isBought) return;

        PlayerMovement movement = player.GetComponentInParent<PlayerMovement>();
        PlayerPoints points = player.GetComponentInParent<PlayerPoints>();

        if (movement != null && points != null)
        {
            // Списываем деньги
            if (points.SpendPoints(cost))
            {
                bool success = movement.AddSpeed(speedBonus);
                if (success)
                {
                    isBought = true;
                    Debug.Log(perkName + " выпит!");
                }
            }
        }
    }
}