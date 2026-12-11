using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    [Header("Характеристики Атаки")]
    public float damage = 20f;
    public float attackRange = 2f;
    public float attackRate = 1.5f;

    [Header("Звуки Зомби (Атака, Шаги, Эмбиент)")]
    public AudioSource audioSource;

    [Space(5)]
    [Tooltip("Звуки замаха/крика при атаке (5 attack звуков)")]
    public AudioClip[] attackSounds;
    [Range(0f, 1f)] public float attackVolume = 0.8f;

    [Space(5)]
    [Tooltip("Звуки эмбиента/простоя (5 ambient звуков)")]
    public AudioClip[] ambientSounds;
    [Range(0f, 1f)] public float ambientVolume = 0.5f;
    [Tooltip("Минимальное время между хрипами")]
    public float minAmbientTime = 3f;
    [Tooltip("Максимальное время между хрипами")]
    public float maxAmbientTime = 8f;
    private float nextAmbientTime;

    [Space(5)]
    [Tooltip("Звуки шагов")]
    public AudioClip[] footstepSounds;
    [Range(0f, 1f)] public float footstepVolume = 0.5f;
    public float stepInterval = 0.4f;

    private float nextAttackTime = 0f;
    private float nextStepTime = 0f;

    [Header("Ссылки (Назначает спавнер)")]
    public Barricade targetBarricade;

    private Transform player;
    private PlayerHealth playerHealth;
    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }

        // Задаем случайное время для первого рычания зомби
        nextAmbientTime = Time.time + Random.Range(minAmbientTime, maxAmbientTime);
    }

    void Update()
    {
        if (player == null) return;

        // Проверяем шаги и эмбиент каждый кадр
        HandleFootsteps();
        HandleAmbientSounds();

        // ЭТАП 1: Ломаем баррикаду
        if (targetBarricade != null && !targetBarricade.IsBroken())
        {
            float distToBarricade = Vector3.Distance(transform.position, targetBarricade.transform.position);

            if (distToBarricade <= 4.0f)
            {
                agent.isStopped = true;
                LookAtTarget(targetBarricade.transform.position);

                if (Time.time >= nextAttackTime)
                {
                    targetBarricade.ZombieDamage();
                    PlayRandomAttackSound();
                    nextAttackTime = Time.time + attackRate;
                }
            }
            else
            {
                agent.isStopped = false;
                agent.SetDestination(targetBarricade.transform.position);
            }
            return;
        }

        // ЭТАП 2: Идем к игроку
        float distToPlayer = Vector3.Distance(transform.position, player.position);

        if (distToPlayer <= attackRange)
        {
            agent.isStopped = true;
            LookAtTarget(player.position);

            if (Time.time >= nextAttackTime)
            {
                AttackPlayer();
                nextAttackTime = Time.time + attackRate;
            }
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
    }

    // ЛОГИКА ЭМБИЕНТА (Idle звуки)
    void HandleAmbientSounds()
    {
        if (audioSource != null && ambientSounds.Length > 0)
        {
            if (Time.time >= nextAmbientTime)
            {
                AudioClip randomAmbient = ambientSounds[Random.Range(0, ambientSounds.Length)];
                audioSource.PlayOneShot(randomAmbient, ambientVolume);

                // Задаем время для следующего рычания
                nextAmbientTime = Time.time + Random.Range(minAmbientTime, maxAmbientTime);
            }
        }
    }

    // ЛОГИКА ШАГОВ
    void HandleFootsteps()
    {
        if (agent != null && footstepSounds.Length > 0 && audioSource != null)
        {
            if (agent.velocity.magnitude > 0.1f)
            {
                if (Time.time >= nextStepTime)
                {
                    AudioClip randomStep = footstepSounds[Random.Range(0, footstepSounds.Length)];
                    audioSource.PlayOneShot(randomStep, footstepVolume);
                    nextStepTime = Time.time + stepInterval;
                }
            }
        }
    }

    void LookAtTarget(Vector3 targetPos)
    {
        Vector3 direction = (targetPos - transform.position).normalized;
        if (direction != Vector3.zero)
        {
            Quaternion lookRot = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 5f);
        }
    }

    void PlayRandomAttackSound()
    {
        if (audioSource != null && attackSounds.Length > 0)
        {
            AudioClip randomAttack = attackSounds[Random.Range(0, attackSounds.Length)];
            audioSource.PlayOneShot(randomAttack, attackVolume);
        }
    }

    void AttackPlayer()
    {
        PlayRandomAttackSound();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
        }
    }

    public void OnDie()
    {
        RoundManager rm = FindObjectOfType<RoundManager>();
        if (rm != null) rm.ZombieDied();
    }
}