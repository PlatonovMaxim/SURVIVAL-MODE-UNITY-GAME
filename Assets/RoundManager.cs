using UnityEngine;
using TMPro;
using System.Collections;

public class RoundManager : MonoBehaviour
{
    [Header("Настройки Раундов")]
    public int currentRound = 0;
    public float timeBetweenRounds = 10f;

    [Header("Спавн")]
    public GameObject zombiePrefab;
    public Transform[] spawnPoints;
    public Barricade[] barricades;

    [Header("UI")]
    public TextMeshProUGUI roundText;

    private int zombiesToSpawn;
    private int zombiesAlive;
    private bool isRoundActive = false;

    void Start()
    {
        StartCoroutine(StartNextRound());
    }

    void Update()
    {
        // КНОПКА ОТЛАДКИ: Нажми F1 в игре, чтобы принудительно убить всех оставшихся зомби и закончить раунд
        if (Input.GetKeyDown(KeyCode.F1))
        {
            Debug.LogWarning("ЧИТ: Принудительный пропуск раунда!");
            zombiesToSpawn = 0;
            zombiesAlive = 0;
            CheckRoundEnd();
        }
    }

    IEnumerator StartNextRound()
    {
        isRoundActive = false;
        roundText.text = "Следующий раунд через " + timeBetweenRounds + " сек";

        yield return new WaitForSeconds(timeBetweenRounds);

        currentRound++;
        zombiesToSpawn = currentRound * 3;
        zombiesAlive = zombiesToSpawn;

        roundText.text = "Раунд " + currentRound;
        isRoundActive = true;

        Debug.Log("--- НАЧАЛО РАУНДА " + currentRound + " | Зомби: " + zombiesAlive + " ---");

        StartCoroutine(SpawnZombiesRoutine());
    }

    IEnumerator SpawnZombiesRoutine()
    {
        while (zombiesToSpawn > 0)
        {
            SpawnZombie();
            zombiesToSpawn--;
            yield return new WaitForSeconds(2f);
        }
    }

    void SpawnZombie()
    {
        if (spawnPoints.Length == 0) return;

        // Выбираем случайную точку
        int rand = Random.Range(0, spawnPoints.Length);
        GameObject z = Instantiate(zombiePrefab, spawnPoints[rand].position, Quaternion.identity);

        // БЕЗОПАСНАЯ ПРОВЕРКА БАРРИКАД: 
        // Привязываем баррикаду только если она существует в списке под этим номером
        if (rand < barricades.Length && barricades[rand] != null)
        {
            z.GetComponent<EnemyAI>().targetBarricade = barricades[rand];
        }
        else
        {
            Debug.LogWarning("Внимание! Зомби на точке " + rand + " не получил баррикаду. Он пойдет сразу к игроку!");
        }
    }

    public void ZombieDied()
    {
        zombiesAlive--;
        Debug.Log("Зомби убит! Осталось живых: " + zombiesAlive + " (Еще не заспавнилось: " + zombiesToSpawn + ")");

        CheckRoundEnd();
    }

    void CheckRoundEnd()
    {
        if (zombiesAlive <= 0 && zombiesToSpawn <= 0 && isRoundActive)
        {
            isRoundActive = false;
            Debug.Log("Все зомби мертвы! Запуск таймера следующего раунда...");
            StartCoroutine(StartNextRound());
        }
    }
}