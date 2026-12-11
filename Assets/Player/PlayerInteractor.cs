using UnityEngine;
using UnityEngine.UI; // Для работы с картинкой полоски
using TMPro; // Для текста

public class PlayerInteractor : MonoBehaviour
{
    [Header("Настройки взаимодействия")]
    public float interactRange = 3f; // Как далеко тянутся руки
    public KeyCode interactKey = KeyCode.E; // Кнопка взаимодействия

    [Header("Интерфейс (UI)")]
    public GameObject interactUI; // Вся панель взаимодействия (чтобы скрывать её, когда не смотрим на предмет)
    public TextMeshProUGUI interactText; // Текст "Удерживайте Е..."
    public Image progressBar; // Заполняющаяся полоска

    private Camera fpsCam;
    private IInteractable currentInteractable; // На что мы сейчас смотрим
    private float currentHoldTime = 0f; // Сколько секунд уже держим кнопку

    void Start()
    {
        fpsCam = GetComponentInChildren<Camera>(); // Ищем камеру в игроке
        interactUI.SetActive(false); // Прячем UI при старте
    }

    void Update()
    {
        CheckForInteractable();

        // Если мы смотрим на предмет
        if (currentInteractable != null)
        {
            // Если ИГРОК ДЕРЖИТ КНОПКУ
            if (Input.GetKey(interactKey))
            {
                currentHoldTime += Time.deltaTime; // Таймер тикает

                // Заполняем полоску от 0 до 1 (mathf.clamp01 не дает ей выйти за пределы)
                progressBar.fillAmount = Mathf.Clamp01(currentHoldTime / currentInteractable.GetInteractTime());

                // Если додержали до конца
                if (currentHoldTime >= currentInteractable.GetInteractTime())
                {
                    // Вызываем действие у предмета и передаем ему самого игрока
                    currentInteractable.Interact(gameObject);

                    // Сбрасываем всё
                    ResetInteraction();
                }
            }
            else // Если ОТПУСТИЛ КНОПКУ раньше времени
            {
                currentHoldTime = 0f;
                progressBar.fillAmount = 0f;
            }
        }
    }

    void CheckForInteractable()
    {
        RaycastHit hit;
        // Пускаем луч из центра экрана
        if (Physics.Raycast(fpsCam.transform.position, fpsCam.transform.forward, out hit, interactRange))
        {
            // Проверяем, есть ли на объекте скрипт с интерфейсом IInteractable
            IInteractable interactable = hit.collider.GetComponent<IInteractable>();

            if (interactable != null)
            {
                // Если только что навели взгляд на новый предмет
                if (currentInteractable != interactable)
                {
                    currentInteractable = interactable;
                    interactText.text = currentInteractable.GetInteractText(); // Пишем текст предмета
                    interactUI.SetActive(true); // Показываем UI
                    currentHoldTime = 0f; // Обнуляем таймер
                    progressBar.fillAmount = 0f;
                }
                return; // Выходим из функции, всё ок
            }
        }

        // Если луч никуда не попал или попал в стену — сбрасываем взаимодействие
        if (currentInteractable != null)
        {
            ResetInteraction();
        }
    }

    void ResetInteraction()
    {
        currentInteractable = null;
        interactUI.SetActive(false); // Прячем UI
        currentHoldTime = 0f;
        progressBar.fillAmount = 0f;
    }
}