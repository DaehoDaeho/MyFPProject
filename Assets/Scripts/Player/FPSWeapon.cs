using UnityEngine;
using System.Collections;
using System;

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

    [SerializeField, Min(1)] private int magazineSize = 30;
    [SerializeField, Min(0)] private int reserveAmmo = 90;
    [SerializeField, Min(0.1f)] private float reloadTime = 1.5f;

    [SerializeField, Min(1)] private int decreaseCount = 1;

    [SerializeField] private int currentAmmo;
    [SerializeField] private bool isReloading;

    [SerializeField] private FPSWeaponRecoil recoil;

    public int CurrentAmmo => currentAmmo;
    public int ReserveAmmo => reserveAmmo;
    public bool IsReloading => isReloading;

    public event Action WeaponStateChanged;

    private void Awake()
    {
        hitMarker.gameObject.SetActive(false);

        currentAmmo = magazineSize;
        isReloading = false;
    }

    private void Start()
    {
        WeaponStateChanged?.Invoke();
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 direction = firePoint.forward * guideLength;

        Debug.DrawRay(firePoint.position, direction, Color.cyan);

        if(Input.GetKeyDown(KeyCode.R) == true)
        {
            // 재장전 시도.
            TryReload();
            return;
        }

        if(Input.GetMouseButtonDown(0) == true)
        {
            // 발사.
            Fire();
        }
    }

    void Fire()
    {
        if(isReloading == true)
        {
            return;
        }

        if(currentAmmo <= 0)
        {
            if(shotEffects != null)
            {
                shotEffects.PlayEmptyEffects();
            }

            return;
        }

        currentAmmo -= decreaseCount;

        WeaponStateChanged?.Invoke();

        if(shotEffects != null)
        {
            shotEffects.PlayFireEffects();
        }

        Vector3 origin = aimOrigin.position;
        Vector3 direction = aimOrigin.forward;

        if(recoil != null && recoil.isActiveAndEnabled == true)
        {
            direction = recoil.GetShotDirection(aimOrigin);
        }

        RaycastHit hit;
        bool isHit = Physics.Raycast(origin, direction, out hit, shotRange, hitLayers, QueryTriggerInteraction.Collide);

        if (isHit == true)
        {
            hitMarker.position = hit.point;
            hitMarker.gameObject.SetActive(true);

            Debug.DrawRay(origin, direction * hit.distance, Color.green, 1.0f);
            Debug.Log("Hit: " + hit.collider.name);

            EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if(enemy != null)
            {
                EnemyHitbox hitbox = hit.collider.GetComponent<EnemyHitbox>();
                int actualDamage = damage;
                if(hitbox != null)
                {
                    actualDamage = hitbox.CalculateDamage(damage);
                }

                enemy.TakeDamage(actualDamage);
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

        if(recoil != null && recoil.isActiveAndEnabled == true)
        {
            recoil.PlayRecoil();
        }
    }

    void TryReload()
    {
        if(isReloading == true || currentAmmo >= magazineSize || reserveAmmo <= 0)
        {
            return;
        }

        isReloading = true;

        WeaponStateChanged?.Invoke();

        if(shotEffects != null)
        {
            shotEffects.PlayReloadEffects();
        }

        StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        yield return new WaitForSeconds(reloadTime);

        int neededAmmo = magazineSize - currentAmmo;
        int loadedAmmo = Mathf.Min(neededAmmo, reserveAmmo);
        currentAmmo += loadedAmmo;
        reserveAmmo -= loadedAmmo;

        isReloading = false;

        WeaponStateChanged?.Invoke();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isReloading = false;
        WeaponStateChanged?.Invoke();
    }
}
