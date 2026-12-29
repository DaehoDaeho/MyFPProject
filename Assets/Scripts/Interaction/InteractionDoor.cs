using UnityEngine;

public class InteractionDoor : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform hinge;
    [SerializeField] private float openAngle = 90.0f;
    [SerializeField] private float speed = 120.0f;

    private bool isOpen = false;
    private Quaternion closedRotation;
    private Quaternion openRotation;

    private void Awake()
    {
        closedRotation = hinge.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0.0f, openAngle, 0.0f);
    }

    public string GetPrompt()
    {
        if(isOpen == true)
        {
            return "E : Close Door";
        }

        return "E : Open Door";
    }

    public void Interact()
    {
        isOpen = !isOpen;
    }

    // Update is called once per frame
    void Update()
    {
        Quaternion target = closedRotation;
        if(isOpen == true)
        {
            target = openRotation;
        }

        hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, target, speed * Time.deltaTime);
    }
}
