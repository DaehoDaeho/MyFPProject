using UnityEngine;

public class FPSWeaponAim : MonoBehaviour
{
    [SerializeField] private Transform aimPoint;
    [SerializeField] private Camera viewCamera;
    [SerializeField, Range(1.0f, 179.0f)] private float aimFOV = 45.0f;

    [SerializeField] private float moveSpeed = 2.0f;
    [SerializeField] private float fovSpeed = 90.0f;

    private Vector3 hipPosition;
    private float hipFov;
    private bool initialized;

    private void Awake()
    {
        hipPosition = transform.localPosition;
        hipFov = viewCamera.fieldOfView;
        initialized = true;
    }

    // Update is called once per frame
    void Update()
    {
        bool isAiming = Input.GetMouseButton(1) == true && Cursor.lockState == CursorLockMode.Locked;

        Vector3 targetPosition = hipPosition;
        float targetFov = hipFov;

        if(isAiming == true)
        {
            targetPosition = aimPoint.localPosition;
            targetFov = aimFOV;
        }

        transform.localPosition = Vector3.MoveTowards(transform.localPosition, targetPosition, moveSpeed * Time.deltaTime);

        viewCamera.fieldOfView = Mathf.MoveTowards(viewCamera.fieldOfView, targetFov, fovSpeed * Time.deltaTime);
    }

    void OnDisable()
    {
        transform.localPosition = hipPosition;
        viewCamera.fieldOfView = hipFov;
    }
}
