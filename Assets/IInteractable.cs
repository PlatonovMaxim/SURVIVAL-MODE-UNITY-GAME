using UnityEngine;

// Заметь, тут написано interface, а не class! И нет MonoBehaviour
public interface IInteractable
{
    string GetInteractText();  // Какой текст писать на экране (например: "Взять дробовик")
    float GetInteractTime();   // Сколько секунд нужно удерживать кнопку
    void Interact(GameObject player); // Что произойдет, когда полоска заполнится
}