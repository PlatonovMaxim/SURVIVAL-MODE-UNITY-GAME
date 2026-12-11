using UnityEngine;
using System.Collections;

public class KnifeController : MonoBehaviour
{
    [Header("Настройки Нооожа")]
    [Tooltip("Сюда кидай твой KnifePivot")]
    public GameObject knifePivot;
    public float knifeDamage = 50f;
    public float knifeRange = 2.0f;

    [Tooltip("Радиус удаара (чтобы легко попадать)")]
    public float hitRadius = 0.4f;

    [Header("Тайминги Анимации")]
    [Tooltip("Время замаха (нооож оттягивается назад)")]
    public float windupTime = 0.15f;
    [Tooltip("Время самого удара (выпад вперед)")]
    public float stabTime = 0.1f;
    [Tooltip("Сколько секунд нооож висит в вытянутом состоянии")]
    public float holdTime = 0.1f;
    [Tooltip("Время возврата нооожа на место")]
    public float returnTime = 0.25f;

    [Tooltip("Сколько секунд пушка сидит внизу ПОСЛЕ того, как нооож убрался")]
    public float keepGunHiddenDuration = 0.2f;

    [Header("Позиции Анимации Нооожа")]
    [Tooltip("Куда нооож оттягивается при замахе (Смещение)")]
    public Vector3 windupPosOffset = new Vector3(0.1f, -0.1f, -0.3f);
    [Tooltip("Как нооож поворачивается при замахе (Градусы)")]
    public Vector3 windupRotOffset = new Vector3(0f, -40f, 0f);

    [Space(10)]
    [Tooltip("Куда нооож летит при ударе (Смещение)")]
    public Vector3 stabPosOffset = new Vector3(-0.1f, 0.05f, 0.8f);
    [Tooltip("Как ноооож поворачивается при ударе (Градусы)")]
    public Vector3 stabRotOffset = new Vector3(15f, 40f, -20f);

    [Header("Эффект Камеры")]
    [Tooltip("Насколько дергается FOV камеры при ударе")]
    public float fovKick = 4f;

    [Header("Звуки Нооожа")]
    [Tooltip("Источник звука на игроке (куда кидать)")]
    public AudioSource audioSource;
    [Tooltip("Звук пустого замаха (вжух)")]
    public AudioClip swingSound;
    [Tooltip("Звук попадания ножом по мясу (хрясь)")]
    public AudioClip knifeHitFleshSound;

    // ================== ДОБАВЛЕНО: КРОВЬ ==================
    [Header("Эффекты Крови")]
    public GameObject bloodKnifePrefab;
    // ======================================================

    [HideInInspector] public bool isKnifing = false;

    private Camera fpsCam;

    void Start()
    {
        fpsCam = Camera.main;

        // Выключаем нооож при старте игры
        if (knifePivot != null) knifePivot.SetActive(false);
    }

    void Update()
    {
        // Если жмем V и сейчас не бьем нооожом
        if (Input.GetKeyDown(KeyCode.V) && !isKnifing)
        {
            // Ищем активную пууушку в руках
            Gun activeGun = GetComponentInChildren<Gun>();

            // Если пушка есть и она не перезаряжается — бьем
            if (activeGun != null && !activeGun.IsReloading())
            {
                StartCoroutine(PerformKnifeAttack(activeGun));
            }
        }
    }

    IEnumerator PerformKnifeAttack(Gun activeGun)
    {
        isKnifing = true;

        // 1. Говорим пушке "Опускайся!"
        activeGun.SetKnifingState(true);

        // 2. Включаем нооож и запоминаем его стартовые координаты
        knifePivot.SetActive(true);
        Vector3 origPos = knifePivot.transform.localPosition;
        Quaternion origRot = knifePivot.transform.localRotation;

        // Считаем целевые точки анимации из настроек инспектора
        Vector3 windupPos = origPos + windupPosOffset;
        Quaternion windupRot = origRot * Quaternion.Euler(windupRotOffset);
        Vector3 stabPos = origPos + stabPosOffset;
        Quaternion stabRot = origRot * Quaternion.Euler(stabRotOffset);

        // -- ЗВУК: Замах ножа (вжух) --
        if (audioSource != null && swingSound != null)
        {
            audioSource.PlayOneShot(swingSound);
        }

        // ФАЗА 1: Замах (оттягиваем ноож назад)
        float timer = 0f;
        while (timer < windupTime)
        {
            timer += Time.deltaTime;
            float t = timer / windupTime;
            knifePivot.transform.localPosition = Vector3.Lerp(origPos, windupPos, t);
            knifePivot.transform.localRotation = Quaternion.Slerp(origRot, windupRot, t);
            yield return null;
        }

        // Дергаем камеру
        if (fpsCam != null) fpsCam.fieldOfView += fovKick;

        // РЕГИСТРАЦИЯ УРОНА (толстый луч SphereCast, чтобы легко попадать)
        RaycastHit hit;
        if (Physics.SphereCast(fpsCam.transform.position, hitRadius, fpsCam.transform.forward, out hit, knifeRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Target target = hit.transform.GetComponent<Target>();

            // ================== ИЗМЕНЕНО ЗДЕСЬ (УРОН И КРОВЬ ОТ НОЖА) ==================
            if (target != null)
            {
                target.TakeDamage(knifeDamage);

                // -- ЗВУК: Попадание ножом по мясу (хрясь) --
                if (audioSource != null && knifeHitFleshSound != null)
                {
                    audioSource.PlayOneShot(knifeHitFleshSound);
                }

                // Спавн крови (вытянутой текстуры разреза)
                if (bloodKnifePrefab != null)
                {
                    Vector3 bloodPos = hit.point + (hit.normal * 0.01f);
                    Quaternion bloodRot = Quaternion.LookRotation(hit.normal);
                    GameObject blood = Instantiate(bloodKnifePrefab, bloodPos, bloodRot);

                    blood.transform.Rotate(0, 0, Random.Range(0f, 360f)); // Немного рандомим угол пореза
                    blood.transform.SetParent(hit.transform); // Привязываем к зомби
                    Destroy(blood, 15f);
                }
            }
            // ===========================================================================
        }

        // ФАЗА 2: Резкий удар вперед
        timer = 0f;
        while (timer < stabTime)
        {
            timer += Time.deltaTime;
            float t = timer / stabTime;
            knifePivot.transform.localPosition = Vector3.Lerp(windupPos, stabPos, t);
            knifePivot.transform.localRotation = Quaternion.Slerp(windupRot, stabRot, t);
            yield return null;
        }

        // Держим нооож вытянутым
        yield return new WaitForSeconds(holdTime);

        // ФАЗА 3: Возврат нооожа на место
        timer = 0f;
        while (timer < returnTime)
        {
            timer += Time.deltaTime;
            float t = timer / returnTime;
            knifePivot.transform.localPosition = Vector3.Lerp(stabPos, origPos, t);
            knifePivot.transform.localRotation = Quaternion.Slerp(stabRot, origRot, t);
            yield return null;
        }

        // Возвращаем всё как было и выключаем нооож
        knifePivot.transform.localPosition = origPos;
        knifePivot.transform.localRotation = origRot;
        knifePivot.SetActive(false);

        // Ждем дополнительное время перед тем, как вернуть пушку
        yield return new WaitForSeconds(keepGunHiddenDuration);

        // Говорим пушке "Можешь подниматься!"
        activeGun.SetKnifingState(false);
        isKnifing = false;
    }
}