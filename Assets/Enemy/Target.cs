using UnityEngine;
using System.Collections; // Обязательно для использования корутин (IEnumerator)

public class Target : MonoBehaviour
{
    [Header("Здоровье")]
    public float health = 50f;

    [Header("Очки (Экономика)")]
    public int pointsPerHit = 10;
    public int pointsPerKill = 60;

    [Header("Звуки Зомби (Мясо и Смерть)")]
    public AudioSource audioSource;

    [Tooltip("Звуки попадания по мясу (закинь сюда несколько штук)")]
    public AudioClip[] fleshImpactSounds;
    [Range(0f, 1f)] public float fleshVolume = 1f;

    [Space(5)]
    [Tooltip("Звуки смерти зомби (5 death звуков)")]
    public AudioClip[] deathSounds;
    [Range(0f, 1f)] public float deathVolume = 0.8f;

    private bool isDead = false;
    private float lastHitTime = 0f;
    private float lastFleshSoundTime = 0f; // Таймер защиты от спама звуков дробовика

    public void TakeDamage(float amount)
    {
        // 1. ИГРАЕМ ЗВУКИ ПОПАДАНИЯ ДО ПРОВЕРКИ НА СМЕРТЬ!
        // Теперь стрельба по мертвым зомбакам тоже будет давать звук мяса.
        PlayDamageSounds();

        // Если зомби уже мертв, урон и очки больше не считаем
        if (isDead) return;

        health -= amount;

        PlayerPoints points = FindAnyObjectByType<PlayerPoints>();
        if (points != null)
        {
            if (Time.time - lastHitTime > 0.1f)
            {
                points.AddPoints(pointsPerHit);
                lastHitTime = Time.time;
            }
        }

        if (health <= 0f)
        {
            isDead = true;
            if (points != null) points.AddPoints(pointsPerKill);
            Die();
        }
    }

    private void PlayDamageSounds()
    {
        if (audioSource == null) return;

        // ЗАЩИТА ОТ СПАМА ДРОБОВИКА
        if (Time.time - lastFleshSoundTime < 0.05f) return;

        if (fleshImpactSounds.Length > 0)
        {
            AudioClip randomMeat = fleshImpactSounds[Random.Range(0, fleshImpactSounds.Length)];
            audioSource.PlayOneShot(randomMeat, fleshVolume);
            lastFleshSoundTime = Time.time;
        }
    }

    void Die()
    {
        // 1. ИГРАЕМ ЗВУК СМЕРТИ ЧЕРЕЗ PlayClipAtPoint
        // Эта функция создает невидимый временный объект со звуком в точке смерти, 
        // который сам удалится, когда звук закончится. Он НИКОГДА не оборвется резко!
        if (deathSounds.Length > 0)
        {
            AudioClip randomDeath = deathSounds[Random.Range(0, deathSounds.Length)];
            AudioSource.PlayClipAtPoint(randomDeath, transform.position, deathVolume);
        }

        // 2. Уведомляем менеджер раундов
        EnemyAI ai = GetComponent<EnemyAI>();
        if (ai != null) ai.OnDie();

        // 3. Отключаем физический коллайдер
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // 4. Отключаем логику передвижения и ИИ
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        if (ai != null) ai.enabled = false;

        // 5. Мгновенно скрываем визуал
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
        {
            r.enabled = false;
        }

        // 6. Запускаем плавное затухание (Fade) для остаточных звуков (например, прерываем эмбиент рычания)
        StartCoroutine(FadeOutAudioAndDestroy(1.5f));
    }

    // КОРУТИНА ДЛЯ ПЛАВНОГО ЗАТУХАНИЯ ЗВУКА И УДАЛЕНИЯ
    private IEnumerator FadeOutAudioAndDestroy(float fadeDuration)
    {
        if (audioSource != null)
        {
            float startVolume = audioSource.volume;

            // Плавно уменьшаем громкость зомбака до нуля каждый кадр
            while (audioSource.volume > 0)
            {
                audioSource.volume -= startVolume * (Time.deltaTime / fadeDuration);
                yield return null;
            }

            audioSource.Stop();
        }
        else
        {
            // Если AudioSource нет, просто ждем
            yield return new WaitForSeconds(fadeDuration);
        }

        // Окончательно стираем пустой объект из памяти
        Destroy(gameObject);
    }
}