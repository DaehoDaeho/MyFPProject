using TMPro;
using UnityEngine;

public class FPSInteractor : MonoBehaviour
{
    [SerializeField] private Transform viewCamera;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private float interactDistance = 3.0f;
    [SerializeField] private LayerMask interactLayers;

    // Update is called once per frame
    void Update()
    {
        if(Cursor.lockState != CursorLockMode.Locked)
        {
            prompt.text = string.Empty;
            return;
        }

        IInteractable target = FindTarget();
        if(target == null)
        {
            prompt.text = string.Empty;
            return;
        }

        if(Input.GetKeyDown(KeyCode.E) == true)
        {
            target.Interact();
        }

        prompt.text = target.GetPrompt();
    }

    IInteractable FindTarget()
    {
        bool isHit = Physics.Raycast(viewCamera.position, viewCamera.forward, out RaycastHit hit, interactDistance, interactLayers, QueryTriggerInteraction.Ignore);

        if(isHit == true)
        {
            return hit.collider.GetComponentInParent<IInteractable>();
        }

        return null;
    }
}
