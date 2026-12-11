using UnityEngine;
using TMPro; // Библиотека для текста
using System.Collections;

public class PlayerPoints : MonoBehaviour
{
    [Header("Экономика")]
    public int currentPoints = 500;

    [Header("Интерфейс (UI)")]
    public TextMeshProUGUI scoreText; // Главный текст (твой баланс)
    public TextMeshProUGUI popupText; // Всплывающий текст (+10, -1500)

    private Coroutine popupCoroutine;
    private Vector3 popupStartPos; // Запоминаем стартовую позицию для анимации

    void Start()
    {
        // Обновляем текст на старте
        UpdateScoreUI();

        if (popupText != null)
        {
            // Запоминаем, где стоит всплывающий текст изначально
            popupStartPos = popupText.rectTransform.anchoredPosition;
            // Делаем его полностью прозрачным
            popupText.color = new Color(popupText.color.r, popupText.color.g, popupText.color.b, 0f);
        }
    }

    public void AddPoints(int amount)
    {
        currentPoints += amount;
        UpdateScoreUI();

        // Показываем ЖЕЛТУЮ надпись с плюсом
        ShowPopup("+" + amount, Color.yellow);
    }

    public bool SpendPoints(int amount)
    {
        if (currentPoints >= amount)
        {
            currentPoints -= amount;
            UpdateScoreUI();

            // Показываем КРАСНУЮ надпись с минусом
            ShowPopup("-" + amount, Color.red);
            return true;
        }
        else
        {
            // Если денег нет, просто мигнем текущим счетом красным (по желанию)
            return false;
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            // Просто выводим число
            scoreText.text = currentPoints.ToString();
        }
    }

    // Вспомогательный метод для запуска анимации
    private void ShowPopup(string text, Color color)
    {
        if (popupText == null) return;

        // Если анимация уже идет, останавливаем старую
        if (popupCoroutine != null) StopCoroutine(popupCoroutine);

        popupCoroutine = StartCoroutine(PopupAnimation(text, color));
    }

    // Сама анимация (подъем вверх и растворение)
    IEnumerator PopupAnimation(string text, Color textColor)
    {
        popupText.text = text;
        popupText.color = new Color(textColor.r, textColor.g, textColor.b, 1f); // Делаем видимым
        popupText.rectTransform.anchoredPosition = popupStartPos; // Возвращаем на место

        // Точка, куда улетит текст (на 60 пикселей выше старта)
        Vector3 targetPos = popupStartPos + new Vector3(0, 60f, 0);

        float duration = 1.0f; // Время полета текста
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float percent = elapsed / duration;

            // Плавно двигаем вверх
            popupText.rectTransform.anchoredPosition = Vector3.Lerp(popupStartPos, targetPos, percent);

            // Плавно делаем прозрачным (от 1 до 0)
            float alpha = Mathf.Lerp(1f, 0f, percent);
            popupText.color = new Color(textColor.r, textColor.g, textColor.b, alpha);

            yield return null; // Ждем следующий кадр
        }

        // В конце точно делаем невидимым
        popupText.color = new Color(textColor.r, textColor.g, textColor.b, 0f);
        popupText.rectTransform.anchoredPosition = popupStartPos;
    }
}