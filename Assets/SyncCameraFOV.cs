using UnityEngine;

public class SyncCameraFOV : MonoBehaviour
{
    public Camera mainCamera;   // —юда кинуть Main Camera
    private Camera weaponCam;   // Ёто WeaponCamera

    void Start()
    {
        weaponCam = GetComponent<Camera>();
    }

    void Update()
    {
        if (mainCamera != null && weaponCam != null)
        {
            // ќружейна€ камера всегда копирует FOV главной камеры
            weaponCam.fieldOfView = mainCamera.fieldOfView;
        }
    }
}