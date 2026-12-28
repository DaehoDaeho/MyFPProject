using UnityEngine;

public class FPSWeaponRecoil : MonoBehaviour
{
    [SerializeField] private Transform viewCamera;
    [SerializeField] private Transform recoilPivot;
    [SerializeField, Min(0.0f)] private float cameraKick = 2.0f;
    [SerializeField, Min(0.0f)] private float weaponKick = 0.08f;

    [SerializeField, Min(0.01f)] private float angleSpeed = 20.0f;
    [SerializeField, Min(0.01f)] private float offsetSpeed = 0.8f;

    [SerializeField, Min(0.0f)] private float hipSpread = 0.06f;
    [SerializeField, Min(0.0f)] private float aimSpread = 0.015f;

    private Quaternion baseRotation;
    private Vector3 basePosition;
    private float recoilAngle;
    private float recoilOffset;
    private bool initialized;

    void OnEnable()
    {
        baseRotation = viewCamera.localRotation;
        basePosition = recoilPivot.localPosition;
        recoilAngle = 0.0f;
        recoilOffset = 0.0f;
        initialized = true;
    }

    private bool IsAiming()
    {
        return Input.GetMouseButton(1) == true && Cursor.lockState == CursorLockMode.Locked;
    }

    public Vector3 GetShotDirection(Transform origin)
    {
        float spread = hipSpread;
        if(IsAiming() == true)
        {
            spread = aimSpread;
        }

        Vector2 offset = Random.insideUnitCircle * spread;

        Vector3 direction = origin.forward + (origin.right * offset.x) + (origin.up * offset.y);

        return direction.normalized;
    }

    public void PlayRecoil()
    {
        recoilAngle = cameraKick;
        recoilOffset = weaponKick;
    }

    void ApplyPose()
    {
        viewCamera.localRotation = baseRotation * Quaternion.Euler(-recoilAngle, 0.0f, 0.0f);
        recoilPivot.localPosition = basePosition + Vector3.back * recoilOffset;
    }

    private void LateUpdate()
    {
        ApplyPose();

        recoilAngle = Mathf.MoveTowards(recoilAngle, 0.0f, angleSpeed * Time.deltaTime);
        recoilOffset = Mathf.MoveTowards(recoilOffset, 0.0f, offsetSpeed * Time.deltaTime);
    }

    private void OnDisable()
    {
        viewCamera.localRotation = baseRotation;
        recoilPivot.localPosition = basePosition;
        initialized = false;
    }
}
