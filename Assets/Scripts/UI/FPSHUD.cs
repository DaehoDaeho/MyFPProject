using UnityEngine;
using TMPro;
using UnityEditor.PackageManager;

public class FPSHUD : MonoBehaviour
{
    [SerializeField] private FPSWeapon weapon;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text statusText;

    private void OnEnable()
    {
        if(weapon != null)
        {
            weapon.WeaponStateChanged += Refresh;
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
}
