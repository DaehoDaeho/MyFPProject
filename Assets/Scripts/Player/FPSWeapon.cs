using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

public class FPSWeapon : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private float guideLength = 3.0f;

    [SerializeField] private Transform aimOrigin;
    [SerializeField] private float shotRange = 12.0f;
    [SerializeField] private LayerMask hitLayers;
    [SerializeField] private Transform hitMarker;

    [SerializeField, Min(1)] private int damage = 25;

    [SerializeField] private FPSShotEffects shotEffects;

    private void Awake()
    {
        hitMarker.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 direction = firePoint.forward * guideLength;

        Debug.DrawRay(firePoint.position, direction, Color.cyan);

        if(Input.GetMouseButtonDown(0) == true)
        {
            // 발사.
            Fire();
        }
    }

    void Fire()
    {
        if(shotEffects != null)
        {
            shotEffects.PlayFireEffects();
        }

        Vector3 origin = aimOrigin.position;
        Vector3 direction = aimOrigin.forward;

        RaycastHit hit;
        bool isHit = Physics.Raycast(origin, direction, out hit, shotRange, hitLayers, QueryTriggerInteraction.Ignore);

        if (isHit == true)
        {
            hitMarker.position = hit.point;
            hitMarker.gameObject.SetActive(true);

            Debug.DrawRay(origin, direction * hit.distance, Color.green, 1.0f);
            Debug.Log("Hit: " + hit.collider.name);

            EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if(enemy != null)
            {
                enemy.TakeDamage(damage);
            }

            if(shotEffects != null)
            {
                shotEffects.PlayHitEffects(hit);
            }
        }
        else
        {
            hitMarker.gameObject.SetActive(false);
            Debug.DrawRay(origin, direction * shotRange, Color.red, 1.0f);
            Debug.Log("Miss");
        }
    }
}
