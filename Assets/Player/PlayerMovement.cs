using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    private CharacterController controller;

    [Header("Скорость и Инерция")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 7f;
    public float crouchSpeed = 0.7f;
    public float acceleration = 6f;

    private Vector3 currentMoveVelocity;

    [Header("Прыжок и Гравитация")]
    public float jumpHeight = 1f;
    public float gravity = -22f;

    private Vector3 velocity;
    private bool isGrounded;

    [Header("Приседание (Новое, Плавное)")]
    public float crouchScaleY = 0.5f;
    public float crouchTransitionSpeed = 5f;

    private float originalHeight;
    private Vector3 originalCenter;
    private float originalCamY;
    private float currentCamY;

    [Header("ВЫНОСЛИВОСТЬ")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRun = 20f;
    public float staminaRegen = 15f;
    public float jumpStaminaCost = 25f;
    public float crouchStaminaCost = 10f;

    [Header("Покачивание камеры")]
    public Transform playerCamera;
    public float bobSpeed = 12f;
    public float bobAmount = 0.05f;

    private float bobTimer;

    [Header("ЗВУКИ ШАГОВ")]
    public AudioSource footstepAudioSource;
    public AudioClip[] footstepSounds; // Сюда закинуть звуки шагов

    [Space(5)]
    [Tooltip("Как часто звучат шаги (в секундах)")]
    public float walkStepInterval = 0.5f;
    public float sprintStepInterval = 0.3f; // Бежит = шаги чаще
    public float crouchStepInterval = 0.7f; // Сидит = шаги реже

    [Space(5)]
    [Tooltip("Громкость шагов (от 0 до 1)")]
    [Range(0f, 1f)] public float walkVolume = 0.5f;
    [Range(0f, 1f)] public float sprintVolume = 0.9f; // Бег громче
    [Range(0f, 1f)] public float crouchVolume = 0.15f; // Сидя почти не слышно

    private float stepTimer;

    [HideInInspector] public bool hasSpeedBuff = false;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        currentStamina = maxStamina;

        originalHeight = controller.height;
        originalCenter = controller.center;

        if (playerCamera != null)
        {
            originalCamY = playerCamera.localPosition.y;
            currentCamY = originalCamY;
        }
    }

    void Update()
    {
        // 1. РАДАР ЗЕМЛИ
        isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // 2. СЧИТЫВАЕМ КНОПКИ
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");
        bool isMoving = (x != 0 || z != 0);

        // 3. ЛОГИКА ПРИСЕДАНИЯ
        bool isCrouchKeyHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);

        if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C))
        {
            if (currentStamina >= crouchStaminaCost) currentStamina -= crouchStaminaCost;
            else isCrouchKeyHeld = false;
        }

        float targetHeight = isCrouchKeyHeld ? originalHeight * crouchScaleY : originalHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
        controller.center = originalCenter - new Vector3(0, (originalHeight - controller.height) / 2f, 0);

        if (playerCamera != null)
        {
            float targetCamY = isCrouchKeyHeld ? originalCamY * crouchScaleY : originalCamY;
            currentCamY = Mathf.Lerp(currentCamY, targetCamY, Time.deltaTime * crouchTransitionSpeed);
        }

        // 4. СКОРОСТЬ И СТАМИНА
        float targetSpeed = walkSpeed;
        bool isSprinting = Input.GetKey(KeyCode.LeftShift) && isMoving && !isCrouchKeyHeld;

        if (isCrouchKeyHeld)
        {
            targetSpeed = crouchSpeed;
        }
        else if (isSprinting && currentStamina > 0)
        {
            targetSpeed = sprintSpeed;
            currentStamina -= staminaDrainRun * Time.deltaTime;
        }

        if (!isSprinting && currentStamina < maxStamina)
        {
            currentStamina += staminaRegen * Time.deltaTime;
        }
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);

        // 5. ИНЕРЦИЯ И ДВИЖЕНИЕ
        Vector3 targetMove = (transform.right * x + transform.forward * z).normalized * targetSpeed;
        currentMoveVelocity = Vector3.Lerp(currentMoveVelocity, targetMove, Time.deltaTime * acceleration);
        controller.Move(currentMoveVelocity * Time.deltaTime);

        // 6. ПРЫЖОК
        if (Input.GetButtonDown("Jump") && isGrounded && !isCrouchKeyHeld && currentStamina >= jumpStaminaCost)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            currentStamina -= jumpStaminaCost;
        }

        // 7. ГРАВИТАЦИЯ
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        // 8. ПОКАЧИВАНИЕ КАМЕРЫ
        if (playerCamera != null)
        {
            if (isGrounded && isMoving)
            {
                float currentBobSpeed = bobSpeed;
                if (isSprinting && currentStamina > 0) currentBobSpeed = bobSpeed * 1.5f;
                else if (isCrouchKeyHeld) currentBobSpeed = bobSpeed * 0.6f;

                bobTimer += Time.deltaTime * currentBobSpeed;

                float newY = currentCamY + Mathf.Sin(bobTimer) * bobAmount;
                playerCamera.localPosition = new Vector3(playerCamera.localPosition.x, newY, playerCamera.localPosition.z);
            }
            else
            {
                bobTimer = 0f;
                float resetY = Mathf.Lerp(playerCamera.localPosition.y, currentCamY, Time.deltaTime * 5f);
                playerCamera.localPosition = new Vector3(playerCamera.localPosition.x, resetY, playerCamera.localPosition.z);
            }
        }

        // 9. ЛОГИКА ШАГОВ (НОВОЕ)
        HandleFootsteps(isMoving, isSprinting, isCrouchKeyHeld);
    }

    void HandleFootsteps(bool isMoving, bool isSprinting, bool isCrouchKeyHeld)
    {
        // Если игрок не на земле, не двигается или нет звуков - выходим
        if (!isGrounded || !isMoving || footstepSounds.Length == 0 || footstepAudioSource == null)
        {
            // Сбрасываем таймер, чтобы при начале движения шаг был сразу или почти сразу
            stepTimer = walkStepInterval;
            return;
        }

        // Выбираем интервал и громкость в зависимости от состояния
        float currentInterval = walkStepInterval;
        float currentVolume = walkVolume;

        if (isCrouchKeyHeld)
        {
            currentInterval = crouchStepInterval;
            currentVolume = crouchVolume; // Самая тихая
        }
        else if (isSprinting && currentStamina > 0)
        {
            currentInterval = sprintStepInterval;
            currentVolume = sprintVolume; // Самая громкая
        }

        // Таймер шагов
        stepTimer += Time.deltaTime;

        if (stepTimer >= currentInterval)
        {
            // Выбираем случайный звук из массива шагов
            AudioClip randomStep = footstepSounds[Random.Range(0, footstepSounds.Length)];

            // Воспроизводим звук с нужной громкостью
            footstepAudioSource.PlayOneShot(randomStep, currentVolume);

            // Обнуляем таймер
            stepTimer = 0f;
        }
    }

    void OnGUI()
    {
        GUI.color = Color.green;
        GUI.skin.label.fontSize = 24;
        GUI.Label(new Rect(20, 20, 300, 50), "Выносливость: " + Mathf.Round(currentStamina));
    }

    public bool AddSpeed(float bonusSpeed)
    {
        if (hasSpeedBuff) return false;

        hasSpeedBuff = true;
        walkSpeed += bonusSpeed;
        sprintSpeed += bonusSpeed;
        Debug.Log("Гонщик выпит! Скорость бега: " + sprintSpeed);

        return true;
    }
}