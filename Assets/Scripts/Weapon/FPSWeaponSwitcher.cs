using UnityEngine;

public class FPSWeaponSwitcher : MonoBehaviour
{
    [SerializeField] private FPSWeapon[] weapons;
    [SerializeField] private KeyCode[] selectKeys;
    [SerializeField] private FPSHUD hud;
    [SerializeField] private GameObject hitMarker;

    private int currentIndex = -1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        for(int i=0; i<weapons.Length; i++)
        {
            weapons[i].gameObject.SetActive(false);
        }

        // 0번 인덱스의 무기 선택.
        SelectWeapon(0);
    }

    // Update is called once per frame
    void Update()
    {
        for(int i=0; i<selectKeys.Length; i++)
        {
            if (Input.GetKeyDown(selectKeys[i]) == true)
            {
                // i번째 무기 선택.
                SelectWeapon(i);
                return;
            }
        }

        float scroll = Input.mouseScrollDelta.y;
        if(scroll > 0.0f)
        {
            SelectWeapon((currentIndex + 1) % weapons.Length);
        }
        else if(scroll < 0.0f)
        {
            SelectWeapon((currentIndex + weapons.Length - 1) % weapons.Length);
        }
    }

    void SelectWeapon(int index)
    {
        if(index < 0 || index >= weapons.Length || index == currentIndex)
        {
            return;
        }

        if(currentIndex >= 0)
        {
            weapons[currentIndex].gameObject.SetActive(false);
        }

        currentIndex = index;
        weapons[currentIndex].gameObject.SetActive(true);

        hitMarker.SetActive(false);
        hud.SetWeapon(weapons[currentIndex]);
    }
}
