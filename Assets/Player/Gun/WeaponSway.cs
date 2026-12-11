using UnityEngine;

[DefaultExecutionOrder(-100)]
public class WeaponSway : MonoBehaviour
{
    [Header("Настройки мыши (Sway)")]
    public float swayIntensity = 0.02f;
    public float smooth = 10f;

    [Header("Поза бега (Тарков-стайл)")]
    public Vector3 runOffsetPos = new Vector3(-0.08f, -0.12f, 0f);
    public Vector3 runOffsetRot = new Vector3(5f, -10f, 15f);

    [Header("Амплитуда тряски (Bob Amount)")]
    public float idleBobAmount = 0.002f;
    public float crouchBobAmount = 0.001f;
    public float walkBobAmount = 0.015f;
    public float runBobAmount = 0.04f;

    [Header("Тряска при ударе ножом")]
    [Tooltip("Насколько сильно трясутся руки во время удара")]
    public float knifeBobAmount = 0.09f;
    [Tooltip("Скорость тряски при ударе (чем больше, тем жестче)")]
    public float knifeBobSpeed = 25f;

    [Header("Скорость тряски (Bob Speed)")]
    public float idleBobSpeed = 1.5f;
    public float crouchBobSpeed = 1f;
    public float walkBobSpeed = 8f;
    public float runBobSpeed = 14f;

    [Header("Детектор стен (Ствол вниз)")]
    public float wallCheckDistance = 0.6f;
    public LayerMask obstacleLayer;

    private float bobTimer;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private PlayerMovement player;
    private CharacterController controller;
    private Transform camTransform;
    private Gun gunScript;

    void Start()
    {
        originalPos = transform.localPosition;
        originalRot = transform.localRotation;
        player = GetComponentInParent<PlayerMovement>();
        controller = GetComponentInParent<CharacterController>();
        camTransform = Camera.main.transform;

        // Получаем скрипт активного оружия
        gunScript = GetComponentInChildren<Gun>();
    }

    void Update()
    {
        if (player == null || controller == null) return;

        // Обновляем ссылку на Gun, если переключил оружие
        if (gunScript == null || !gunScript.gameObject.activeSelf)
        {
            gunScript = GetComponentInChildren<Gun>();
        }

        float mouseX = Input.GetAxis("Mouse X") * swayIntensity;
        float mouseY = Input.GetAxis("Mouse Y") * swayIntensity;
        Quaternion rotation = Quaternion.Euler(-mouseY * 2f, mouseX * 2f, 0f);

        bool isHitWall = Physics.Raycast(camTransform.position, camTransform.forward, wallCheckDistance, obstacleLayer);

        bool isMoving = Input.GetAxis("Horizontal") != 0 || Input.GetAxis("Vertical") != 0;
        bool isSprinting = Input.GetKey(KeyCode.LeftShift) && isMoving;
        bool isCrouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        bool isGrounded = controller.isGrounded;

        float currentBobAmount = idleBobAmount;
        float currentBobSpeed = idleBobSpeed;
        Vector3 statePosOffset = Vector3.zero;
        Quaternion stateRotOffset = Quaternion.identity;

        // Проверяем состояние ножа через активную пушку
        bool isKnifing = gunScript != null && gunScript.isKnifing;

        if (isKnifing)
        {
            currentBobAmount = knifeBobAmount;
            currentBobSpeed = knifeBobSpeed;
        }
        else if (isHitWall)
        {
            currentBobAmount = 0;
            statePosOffset = new Vector3(0, -0.3f, 0.1f);
            stateRotOffset = Quaternion.Euler(30f, 0, 0);
        }
        else if (!isGrounded)
        {
            currentBobAmount = 0;
            statePosOffset = new Vector3(0, -0.05f, -0.05f);
        }
        else if (isSprinting)
        {
            currentBobAmount = runBobAmount;
            currentBobSpeed = runBobSpeed;
            statePosOffset = runOffsetPos;
            stateRotOffset = Quaternion.Euler(runOffsetRot);
        }
        else if (isCrouching)
        {
            currentBobAmount = crouchBobAmount;
            currentBobSpeed = crouchBobSpeed;
        }
        else if (isMoving)
        {
            currentBobAmount = walkBobAmount;
            currentBobSpeed = walkBobSpeed;
        }

        bobTimer += Time.deltaTime * currentBobSpeed;
        Vector3 bobOffset = new Vector3(Mathf.Cos(bobTimer) * currentBobAmount, Mathf.Sin(bobTimer * 2f) * currentBobAmount, 0);

        Vector3 targetPos = originalPos + statePosOffset + bobOffset;
        Quaternion targetRot = originalRot * stateRotOffset * rotation;

        // ИСПРАВЛЕНО: убрал isKnifing из мгновенного режима,
        // чтобы тряска при ударе ножом была плавной, а не дерганой
        if (Input.GetButton("Fire1") && !isSprinting && !isHitWall && !isKnifing)
        {
            transform.localPosition = targetPos;
            transform.localRotation = targetRot;
        }
        else
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * smooth);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * smooth);
        }
    }
}