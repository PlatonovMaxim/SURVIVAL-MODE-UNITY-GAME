using UnityEngine;
using UnityEngine.AI;

public class Barricade : MonoBehaviour, IInteractable
{
    [Header("Доски (перетащи сюда модели досок)")]
    public GameObject[] boards;

    [Header("Звуки (В стиле BO2)")]
    public AudioSource audioSource;

    [Tooltip("Звуки прибивания досок игроком (молоток/дерево)")]
    public AudioClip[] repairSounds;
    [Range(0f, 1f)] public float repairVolume = 0.8f; // Громкость починки

    [Tooltip("Звуки ломания досок зомби (треск дерева)")]
    public AudioClip[] breakSounds;
    [Range(0f, 1f)] public float breakVolume = 1f;    // Громкость ломания

    private int currentBoards;
    private NavMeshObstacle obstacle;

    void Start()
    {
        obstacle = GetComponent<NavMeshObstacle>();

        // Если забыл перетащить AudioSource, скрипт попытается найти его сам
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        currentBoards = boards.Length;
        UpdateBoards();
    }

    // --- ЛОГИКА ИГРОКА (ПОЧИНКА) ---
    public string GetInteractText()
    {
        if (currentBoards >= boards.Length) return "Баррикада цела";
        return "Удерживайте [E] чтобы прибить доску";
    }

    public float GetInteractTime() { return 1.0f; }

    public void Interact(GameObject player)
    {
        if (currentBoards < boards.Length)
        {
            currentBoards++;
            UpdateBoards();

            // --- ЗВУК ПОЧИНКИ ---
            PlayRandomSound(repairSounds, repairVolume);

            // --- ЭКОНОМИКА: ДАЕМ 10 ОЧКОВ ЗА ДОСКУ ---
            PlayerPoints points = player.GetComponentInParent<PlayerPoints>();
            if (points != null)
            {
                points.AddPoints(10);
            }
        }
    }

    // --- ЛОГИКА ЗОМБИ (ПОЛОМКА) ---
    public void ZombieDamage()
    {
        if (currentBoards > 0)
        {
            currentBoards--;
            UpdateBoards();

            // --- ЗВУК ПОЛОМКИ ---
            PlayRandomSound(breakSounds, breakVolume);
        }
    }

    public bool IsBroken()
    {
        return currentBoards == 0;
    }

    void UpdateBoards()
    {
        for (int i = 0; i < boards.Length; i++)
        {
            boards[i].SetActive(i < currentBoards);
        }

        if (obstacle != null)
        {
            obstacle.enabled = currentBoards > 0;
        }
    }

    // Универсальная функция: выбирает случайный звук и играет его
    private void PlayRandomSound(AudioClip[] clips, float volume)
    {
        if (audioSource != null && clips.Length > 0)
        {
            AudioClip randomClip = clips[Random.Range(0, clips.Length)];

            // Защита от желтой ошибки в консоли (если ячейка пустая)
            if (randomClip != null)
            {
                audioSource.PlayOneShot(randomClip, volume);
            }
        }
    }
}