using UnityEngine;
using System.Collections;

public class Gun : MonoBehaviour
{
    // ================== ДОБАВЛЕНО: ЗВУКИ ==================
    [Header("Звуки Оружия")]
    public AudioSource audioSource;

    public AudioClip shootSound;
    [Range(0f, 1f)] public float shootVolume = 1f; // Ползунок громкости выстрела

    public AudioClip reloadSound;
    [Range(0f, 1f)] public float reloadVolume = 1f; // Ползунок громкости перезарядки

    public AudioClip emptyClickSound;
    [Range(0f, 1f)] public float emptyClickVolume = 1f; // Ползунок громкости осечки
    // ======================================================

    [Header("Характеристики Оружия")]
    public float damagePerPellet = 10f;
    public int pelletsCount = 20;
    public float spreadAngle = 0.05f;
    public float range = 50f;
    public float fireRate = 0.8f;
    public bool isAutomatic = false;

    [Header("Динамический разброс и зажим")]
    [Tooltip("Максимальный множитель разброса и отдачи (во сколько раз они увеличатся при полном зажиме)")]
    public float maxSpreadMultiplier = 2.5f;
    [Tooltip("Как сильно увеличивается зажим за ОДИН выстрел")]
    public float spreadBuildUp = 0.35f;
    [Tooltip("Как быстро разброс возвращается в норму, когда прекращаешь огонь")]
    public float spreadRecoverySpeed = 4.5f;

    // Внутренний счетчик накопления зажима (от 0 до 1)
    private float currentContinuousFireTime = 0f;

    [Header("Анимация (Скрытие пушки)")]
    public Vector3 hideGunPos = new Vector3(0f, -0.5f, 0f);
    public Vector3 hideGunRot = new Vector3(50f, 0f, 0f);
    public float hideAnimateSpeed = 8f;

    [Header("Процедурная Отдача (Тарков-стайл)")]
    public Vector3 recoilRotation = new Vector3(-14f, 4f, 5f);
    public Vector3 recoilKickBack = new Vector3(0.01f, 0.02f, -0.28f);
    public float snappiness = 18f;
    public float returnSpeed = 6f;

    [Header("Кастомная Перезарядка (Визуал)")]
    public Vector3 reloadVisualOffsetPos = new Vector3(0.05f, -0.25f, -0.05f);
    public Vector3 reloadVisualOffsetRot = new Vector3(25f, -15f, 10f);
    public float reloadAnimateSpeed = 5f;

    // ================== ДОБАВЛЕНО: КРОВЬ ==================
    [Header("Эффекты Крови")]
    public GameObject bloodShotgunPrefab;
    // ======================================================

    private Vector3 currentRecoilPos;
    private Vector3 targetRecoilPos;
    private Vector3 currentRecoilRot;
    private Vector3 targetRecoilRot;

    private Vector3 currentReloadPos;
    private Vector3 currentReloadRot;

    private Vector3 currentHidePos;
    private Vector3 currentHideRot;

    [Header("Боезапас (В магазине)")]
    public int maxAmmo = 2;
    private int currentAmmo;
    public float reloadTime = 2f;

    private bool isReloading = false;

    [HideInInspector] public bool isKnifing = false;
    [HideInInspector] public bool isSwapping = false; // Для анимки смены пушек

    [Header("Эффекты и Ссылки")]
    public Camera fpsCam;
    public Transform firePoint;
    public GameObject bulletHolePrefab;
    public GameObject muzzleFlashPrefab;
    public GameObject smokePrefab;
    public Material tracerMaterial;
    public float holeLifetime = 10f;
    public PlayerMovement player;

    private float nextTimeToFire = 0f;
    private Vector3 originalGunPos;
    private Quaternion originalGunRot;
    private WeaponManager weaponManager; // Ссылка на наш карман с патронами

    void Start()
    {
        currentAmmo = maxAmmo;
        originalGunPos = transform.localPosition;
        originalGunRot = transform.localRotation;

        // Находим Менеджер Оружия на игроке
        weaponManager = player.GetComponent<WeaponManager>();

        // ДОБАВЛЕНО: Страховка для звука. Если забыл назначить в инспекторе, ищем сами.
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    void OnDisable()
    {
        // Если мы переключили пушку во время перезарядки - отменяем перезарядку
        isReloading = false;
        // Сбрасываем зажим при убирании оружия
        currentContinuousFireTime = 0f;
    }

    void Update()
    {
        // Плавно снижаем накопленный зажим (остывание) каждую секунду
        currentContinuousFireTime = Mathf.Clamp01(currentContinuousFireTime - Time.deltaTime * spreadRecoverySpeed);

        // 1. Пружины отдачи
        targetRecoilRot = Vector3.Lerp(targetRecoilRot, Vector3.zero, returnSpeed * Time.deltaTime);
        currentRecoilRot = Vector3.Slerp(currentRecoilRot, targetRecoilRot, snappiness * Time.deltaTime);

        targetRecoilPos = Vector3.Lerp(targetRecoilPos, Vector3.zero, returnSpeed * Time.deltaTime);
        currentRecoilPos = Vector3.Lerp(currentRecoilPos, targetRecoilPos, snappiness * Time.deltaTime);

        // 2. Анимация перезарядки
        Vector3 targetReloadPos = isReloading ? reloadVisualOffsetPos : Vector3.zero;
        Vector3 targetReloadRot = isReloading ? reloadVisualOffsetRot : Vector3.zero;

        currentReloadPos = Vector3.Lerp(currentReloadPos, targetReloadPos, Time.deltaTime * reloadAnimateSpeed);
        currentReloadRot = Vector3.Lerp(currentReloadRot, targetReloadRot, Time.deltaTime * reloadAnimateSpeed);

        // 3. Анимация прятанья пушки (для ножа ИЛИ переключения)
        bool shouldHide = isKnifing || isSwapping;
        Vector3 targetHidePos = shouldHide ? hideGunPos : Vector3.zero;
        Vector3 targetHideRot = shouldHide ? hideGunRot : Vector3.zero;

        currentHidePos = Vector3.Lerp(currentHidePos, targetHidePos, Time.deltaTime * hideAnimateSpeed);
        currentHideRot = Vector3.Lerp(currentHideRot, targetHideRot, Time.deltaTime * hideAnimateSpeed);

        // Суммируем ВСЕ смещения
        transform.localRotation = Quaternion.Euler(currentRecoilRot + currentReloadRot + currentHideRot) * originalGunRot;
        transform.localPosition = originalGunPos + currentRecoilPos + currentReloadPos + currentHidePos;

        if (fpsCam != null) fpsCam.fieldOfView = Mathf.Lerp(fpsCam.fieldOfView, 60f, Time.deltaTime * 10f);

        // Если перезаряжаемся, бьем ножом или меняем пушку — стрелять нельзя
        if (isReloading || isKnifing || isSwapping) return;

        // БЕРЕМ ЗАПАС ПАТРОНОВ ИЗ МЕНЕДЖЕРА
        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < maxAmmo && weaponManager.sharedReserveAmmo > 0)
        {
            StartCoroutine(Reload());
            return;
        }

        CharacterController controller = player.GetComponent<CharacterController>();
        bool isGrounded = controller != null && controller.isGrounded;
        bool isMoving = Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0;
        bool isSprinting = Input.GetKey(KeyCode.LeftShift) && isMoving;
        bool isCrouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        bool tryingToShoot = isAutomatic ? Input.GetButton("Fire1") : Input.GetButtonDown("Fire1");

        if (tryingToShoot && Time.time >= nextTimeToFire)
        {
            if (isSprinting || !isGrounded) return;

            if (currentAmmo > 0)
            {
                nextTimeToFire = Time.time + fireRate;
                float calculatedSpread = spreadAngle;

                if (isCrouching && !isMoving) calculatedSpread = spreadAngle * 1.1f;
                else if (isMoving && !isCrouching) calculatedSpread = spreadAngle * 1.3f;
                else if (isMoving && isCrouching) calculatedSpread = spreadAngle;

                // Считаем текущий множитель зажима (плавный переход от 1 до maxSpreadMultiplier)
                float currentMultiplier = Mathf.Lerp(1f, maxSpreadMultiplier, currentContinuousFireTime);
                calculatedSpread *= currentMultiplier;

                // Передаем множитель в Shoot, чтобы усилить отдачу ствола
                Shoot(calculatedSpread, currentMultiplier);

                // Накапливаем "жар" зажима после совершенного выстрела
                currentContinuousFireTime = Mathf.Clamp01(currentContinuousFireTime + spreadBuildUp);
            }
            else
            {
                // ДОБАВЛЕНО: ЗВУК ОСЕЧКИ
                // Ставим таймер, чтобы звук осечки не спамился при зажатой кнопке
                nextTimeToFire = Time.time + 0.3f;
                if (audioSource != null && emptyClickSound != null)
                {
                    audioSource.pitch = 1f;
                    audioSource.PlayOneShot(emptyClickSound, emptyClickVolume);
                }
            }
        }
    }

    // Эта функция вызывается менеджером, чтобы ствол вылезал сниزم при смене пушки
    public void ForceHidePosition()
    {
        currentHidePos = hideGunPos;
        currentHideRot = hideGunRot;
    }

    public void SetKnifingState(bool state)
    {
        isKnifing = state;
    }

    public bool IsReloading()
    {
        return isReloading;
    }

    void Shoot(float currentSpread, float recoilMultiplier)
    {
        currentAmmo--;

        // ДОБАВЛЕНО: ЗВУК ВЫСТРЕЛА
        if (audioSource != null && shootSound != null)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(shootSound, shootVolume);
        }

        if (muzzleFlashPrefab != null && firePoint != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, firePoint);
            flash.transform.localPosition = Vector3.zero;
            flash.transform.localRotation = Quaternion.identity;
            Destroy(flash, 0.1f);
        }

        if (smokePrefab != null && firePoint != null)
        {
            GameObject smoke = Instantiate(smokePrefab, firePoint);
            smoke.transform.localPosition = Vector3.zero;
            smoke.transform.localRotation = Quaternion.identity;
            Destroy(smoke, 1.5f);
        }

        // Применяем отдачу, умноженную на текущий зажим
        targetRecoilRot += new Vector3(recoilRotation.x, Random.Range(-recoilRotation.y, recoilRotation.y), Random.Range(-recoilRotation.z, recoilRotation.z)) * recoilMultiplier;
        targetRecoilPos += new Vector3(Random.Range(-recoilKickBack.x, recoilKickBack.x), Random.Range(-recoilKickBack.y, recoilKickBack.y), recoilKickBack.z) * recoilMultiplier;

        if (fpsCam != null) fpsCam.fieldOfView += 5f;

        for (int i = 0; i < pelletsCount; i++)
        {
            // ПРАВИЛЬНЫЙ РАСЧЕТ РАЗБРОСА ЧЕРЕЗ СЛУЧАЙНЫЙ КРУГ НА ПЛОСКОСТИ
            // Создаем смещение внутри круга радиусом currentSpread
            Vector2 randomCircle = Random.insideUnitCircle * currentSpread;

            // Превращаем его в локальное смещение относительно направления камеры
            Vector3 randomDirection = fpsCam.transform.forward +
                                      fpsCam.transform.right * randomCircle.x +
                                      fpsCam.transform.up * randomCircle.y;

            // Важно нормализовать вектор, чтобы длина луча всегда была равна 1!
            randomDirection.Normalize();

            RaycastHit hit;
            Vector3 tracerEndPoint;

            if (Physics.Raycast(fpsCam.transform.position, randomDirection, out hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                tracerEndPoint = hit.point;
                Target target = hit.transform.GetComponent<Target>();

                if (target != null)
                {
                    target.TakeDamage(damagePerPellet);

                    if (bloodShotgunPrefab != null)
                    {
                        Vector3 bloodPos = hit.point + (hit.normal * 0.01f);
                        Quaternion bloodRot = Quaternion.LookRotation(hit.normal);
                        GameObject blood = Instantiate(bloodShotgunPrefab, bloodPos, bloodRot);
                        blood.transform.Rotate(0, 0, Random.Range(0f, 360f));
                        blood.transform.SetParent(hit.transform);
                        Destroy(blood, 15f);
                    }
                }

                if (!hit.collider.CompareTag("Enemy"))
                {
                    SpawnBulletHole(hit);
                }
            }
            else
            {
                tracerEndPoint = fpsCam.transform.position + randomDirection * range;
            }

            if (firePoint != null) StartCoroutine(SpawnTracer(firePoint.position, tracerEndPoint));
        }
    }

    IEnumerator SpawnTracer(Vector3 start, Vector3 end)
    {
        GameObject tracer = new GameObject("Tracer");
        LineRenderer line = tracer.AddComponent<LineRenderer>();
        if (tracerMaterial != null) line.material = tracerMaterial;
        line.startWidth = 0.008f;
        line.endWidth = 0.002f;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.startColor = new Color(1f, 0.8f, 0.1f, 0.3f);
        line.endColor = new Color(1f, 0.6f, 0.1f, 0f);
        yield return new WaitForSeconds(0.04f);
        Destroy(tracer);
    }

    void SpawnBulletHole(RaycastHit hit)
    {
        if (bulletHolePrefab == null) return;
        Vector3 holePosition = hit.point + (hit.normal * 0.001f);
        Quaternion holeRotation = Quaternion.LookRotation(-hit.normal);
        GameObject hole = Instantiate(bulletHolePrefab, holePosition, holeRotation);
        hole.transform.Rotate(0, 0, Random.Range(0f, 360f));
        Destroy(hole, holeLifetime);
    }

    IEnumerator Reload()
    {
        isReloading = true;
        currentContinuousFireTime = 0f; // Принудительно сбрасываем зажим при перезарядке

        // ДОБАВЛЕНО: ЗВУК ПЕРЕЗАРЯДКИ
        if (audioSource != null && reloadSound != null)
        {
            audioSource.pitch = 1f; // Сбрасываем Pitch, чтобы звук не исказился после выстрелов
            audioSource.PlayOneShot(reloadSound, reloadVolume);
        }

        yield return new WaitForSeconds(reloadTime);

        int bulletsNeeded = maxAmmo - currentAmmo;

        // БЕРЕМ ПАТРОНЫ ИЗ ОБЩЕГО ЗАПАСА (Менеджера)
        if (weaponManager.sharedReserveAmmo >= bulletsNeeded)
        {
            currentAmmo += bulletsNeeded;
            weaponManager.sharedReserveAmmo -= bulletsNeeded;
        }
        else
        {
            currentAmmo += weaponManager.sharedReserveAmmo;
            weaponManager.sharedReserveAmmo = 0;
        }

        isReloading = false;
    }

    void OnGUI()
    {
        if (weaponManager == null) return;

        GUI.color = Color.white;
        GUI.skin.label.fontSize = 20;
        GUI.Label(new Rect(Screen.width / 2 - 5, Screen.height / 2 - 10, 20, 20), "+");
        GUI.color = Color.yellow;
        GUI.skin.label.fontSize = 30;

        // ПОКАЗЫВАЕМ ОБЩИЕ ПАТРОНЫ
        string ammoText = isReloading ? "RELOADING..." : currentAmmo + " / " + weaponManager.sharedReserveAmmo;
        GUI.Label(new Rect(Screen.width - 250, Screen.height - 60, 250, 50), ammoText);
    }
}