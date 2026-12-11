using UnityEngine;

public class PerkHealth : MonoBehaviour, IInteractable
{
    [Header("Настройки Перка")]
    public string perkName = "Джаггер-ног";
    public int cost = 2500; // Цена в очках
    public float healthBonus = 50f;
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

        PlayerHealth health = player.GetComponentInParent<PlayerHealth>();
        PlayerPoints points = player.GetComponentInParent<PlayerPoints>();

        if (health != null && points != null)
        {
            // Списываем деньги
            if (points.SpendPoints(cost))
            {
                bool success = health.AddMaxHealth(healthBonus);
                if (success) isBought = true;
            }
        }
    }
}