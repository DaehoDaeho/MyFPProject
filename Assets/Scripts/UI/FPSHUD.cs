using UnityEngine;
using TMPro;
using UnityEditor.PackageManager;

public class FPSHUD : MonoBehaviour
{
    [SerializeField] private FPSWeapon weapon;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text statusText;

    // 네 방향 Image와 함께 움직일 부모 오브젝트
    [SerializeField] private GameObject crosshairRoot;
    [SerializeField] private UnityEngine.UI.Image leftArm;
    [SerializeField] private UnityEngine.UI.Image rightArm;
    [SerializeField] private UnityEngine.UI.Image topArm;
    [SerializeField] private UnityEngine.UI.Image bottomArm;

    // 마지막 표시 수량과 중심에서 각 막대 중심까지 거리
    private int previousAmmo;
    private float armOffset = 14f;


    private void OnEnable()
    {
        if (weapon != null)
        {
            weapon.WeaponStateChanged += Refresh;

            // 다시 켰을 때 과거의 발사를 재현하지 않습니다.
            previousAmmo = weapon.CurrentAmmo;
            armOffset = 14f;
        }
    }

    void OnDisable()
    {
        if (weapon != null)
        {
            weapon.WeaponStateChanged -= Refresh;
        }
    }

    void Refresh()
    {
        // 실제 탄약 차감에서만 조준점을 벌립니다.
        if (weapon.CurrentAmmo < previousAmmo)
        {
            armOffset = 30f;
        }
        previousAmmo = weapon.CurrentAmmo;

        // 장전 중에는 조준점만 숨깁니다. HUD는 유지합니다.
        if (weapon.IsReloading)
        {
            armOffset = 14f;
        }
        crosshairRoot.SetActive(!weapon.IsReloading);
        // 0발이면 붉게 표시합니다.
        Color color = Color.white;
        if (weapon.CurrentAmmo == 0)
        {
            color = Color.red;
        }

        leftArm.color = color;
        rightArm.color = color;
        topArm.color = color;
        bottomArm.color = color;
        ApplyGap();

        ammoText.text = $"{weapon.CurrentAmmo} / {weapon.ReserveAmmo}";

        if(weapon.IsReloading == true)
        {
            statusText.text = "RELOADING";
        }
        else if(weapon.CurrentAmmo == 0)
        {
            statusText.text = "EMPTY";
        }
        else
        {
            statusText.text = string.Empty;
        }
    }

    private void Update()
    {
        // 원래 위치라면 좌표를 다시 쓰지 않습니다.
        if (armOffset == 14f)
        {
            return;
        }
        // 초당 60 UI 단위로 이동하며 14를 넘지 않습니다.
        armOffset = Mathf.MoveTowards(armOffset, 14f,
            60f * Time.deltaTime);

        ApplyGap();
    }

    private void ApplyGap()
    {
        leftArm.rectTransform.anchoredPosition =
            new Vector2(-armOffset, 0f);
        rightArm.rectTransform.anchoredPosition =
            new Vector2(armOffset, 0f);
        topArm.rectTransform.anchoredPosition =
            new Vector2(0f, armOffset);
        bottomArm.rectTransform.anchoredPosition = 
            new Vector2(0f, -armOffset);
    }

    public void SetWeapon(FPSWeapon newWeapon)
    {
        if(newWeapon == null || newWeapon == weapon)
        {
            return;
        }

        if(weapon != null)
        {
            weapon.WeaponStateChanged -= Refresh;
        }

        weapon = newWeapon;

        if(isActiveAndEnabled == true)
        {
            weapon.WeaponStateChanged += Refresh;
            Refresh();
        }
    }
}
