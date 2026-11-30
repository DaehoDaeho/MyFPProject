using UnityEngine;

public class FPSWeapon : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private float guideLength = 3.0f;

    // Update is called once per frame
    void Update()
    {
        Vector3 direction = firePoint.forward * guideLength;

        Debug.DrawRay(firePoint.position, direction, Color.cyan);
    }
}
