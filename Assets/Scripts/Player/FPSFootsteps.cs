using UnityEngine;

public class FPSFootsteps : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private Transform groundProbe;
    [SerializeField] private LayerMask groundMask;

    [SerializeField] private float runSpeed = 4.0f;
    [SerializeField] private float walkInterval = 0.5f;
    [SerializeField] private float runInterval = 0.3f;

    [SerializeField] private CharacterController controller;

    private float stepTimer;

    float GetMoveSpeed()
    {
        if(controller.isGrounded == false)
        {
            return 0.0f;
        }

        Vector3 velocity = controller.velocity;
        velocity.y = 0.0f;
        return velocity.magnitude;
    }

    void PlayFootstep()
    {
        bool found = Physics.Raycast(groundProbe.position, Vector3.down, out RaycastHit hit, 0.5f, groundMask, QueryTriggerInteraction.Ignore);

        if(found == true)
        {
            FootstepSurface surface = hit.collider.GetComponent<FootstepSurface>();
            if(surface != null)
            {
                AudioClip[] clips = surface.GetClips();
                int index = Random.Range(0, clips.Length);
                source.PlayOneShot(clips[index]);
            }
        }
    }

    private void LateUpdate()
    {
        float speed = GetMoveSpeed();

        if(speed < 0.1f)
        {
            stepTimer = 0.0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if(stepTimer <= 0.0f)
        {
            PlayFootstep();

            if (speed >= runSpeed)
            {
                stepTimer = runInterval;
            }
            else
            {
                stepTimer = walkInterval;
            }
        }
    }
}
