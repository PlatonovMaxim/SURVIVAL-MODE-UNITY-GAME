using UnityEngine;
using System.Collections;

public class WeaponManager : MonoBehaviour
{
    // ================== ДОБАВЛЕНО: ЗВУКИ ==================
    [Header("Звуки")]
    public AudioSource audioSource;

    public AudioClip swapSound; // Звук шуршания при смене пушки
    [Range(0f, 1f)] public float swapVolume = 1f;
    // ======================================================

    [Header("Модели оружия (перетащи из Камеры)")]
    public GameObject weapon1; // Двустволка
    public GameObject weapon2; // Сайга

    [Header("Общий боезапас (Дробовики)")]
    public bool hasWeapon2 = false;
    public int sharedReserveAmmo = 24;      // Общие патроны в кармане
    public int maxSharedReserveAmmo = 60;   // Максимум патронов с собой

    [Header("Анимация переключения")]
    public float swapDelay = 0.3f; // Сколько секунд ствол опускается вниз перед сменой

    private int currentWeaponIndex = 0;
    private bool isSwitching = false; // Блокировка спама кнопок 1 и 2

    void Start()
    {
        // ДОБАВЛЕНО: Страховка для звука
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        EquipWeaponInstant(1);
    }

    void Update()
    {
        // Если прямо сейчас меняем оружие — другие кнопки не жмем
        if (isSwitching) return;

        // Свап на 1
        if (Input.GetKeyDown(KeyCode.Alpha1) && currentWeaponIndex != 1)
        {
            StartCoroutine(SwitchWeapon(1));
        }

        // Свап на 2 (только если подобрали)
        if (Input.GetKeyDown(KeyCode.Alpha2) && hasWeapon2 && currentWeaponIndex != 2)
        {
            StartCoroutine(SwitchWeapon(2));
        }
    }

    // Плавное переключение
    IEnumerator SwitchWeapon(int newIndex)
    {
        isSwitching = true;

        // ДОБАВЛЕНО: ИГРАЕМ ЗВУК СМЕНЫ ОРУЖИЯ (Шуршание)
        if (audioSource != null && swapSound != null)
        {
            audioSource.pitch = Random.Range(0.9f, 1.1f); // Легкий рандом звука
            audioSource.PlayOneShot(swapSound, swapVolume);
        }

        Gun currentGun = GetCurrentGun();

        // 1. Опускаем старый ствол вниз
        if (currentGun != null)
        {
            currentGun.isSwapping = true;
            yield return new WaitForSeconds(swapDelay); // Ждем пока опустится
        }

        // 2. Прячем старую пушку
        weapon1.SetActive(false);
        weapon2.SetActive(false);

        currentWeaponIndex = newIndex;

        // 3. Достаем новую
        if (newIndex == 1) weapon1.SetActive(true);
        else if (newIndex == 2) weapon2.SetActive(true);

        // 4. Говорим новой пушке "ты сейчас внизу, поднимайся!"
        Gun newGun = GetCurrentGun();
        if (newGun != null)
        {
            newGun.ForceHidePosition(); // Ставим ствол вниз
            newGun.isSwapping = false;  // Разрешаем плавно подняться на место
        }

        isSwitching = false;
    }

    // Моментальное переключение (для старта игры)
    public void EquipWeaponInstant(int index)
    {
        weapon1.SetActive(false);
        weapon2.SetActive(false);
        currentWeaponIndex = index;

        if (index == 1) weapon1.SetActive(true);
        else if (index == 2) weapon2.SetActive(true);
    }

    private Gun GetCurrentGun()
    {
        if (currentWeaponIndex == 1) return weapon1.GetComponent<Gun>();
        if (currentWeaponIndex == 2) return weapon2.GetComponent<Gun>();
        return null;
    }

    public void UnlockWeapon2()
    {
        if (!hasWeapon2)
        {
            hasWeapon2 = true;
            StartCoroutine(SwitchWeapon(2)); // Сразу плавно достаем
            Debug.Log("Разблокирован Авто-Дробовик!");
        }
    }

    // Добавление общих патронов
    public void AddSharedAmmo(int amount)
    {
        sharedReserveAmmo += amount;
        if (sharedReserveAmmo > maxSharedReserveAmmo)
            sharedReserveAmmo = maxSharedReserveAmmo;
    }
}