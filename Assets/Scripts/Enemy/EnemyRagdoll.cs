using UnityEngine;
using UnityEngine.AI;

public class EnemyRagdoll : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody[] bones;
    [SerializeField] private Collider[] ragdollColliders;
    [SerializeField] private Collider[] livingColliders;

    private void Awake()
    {
        bones = GetComponentsInChildren<Rigidbody>();
        ragdollColliders = GetComponentsInChildren<Collider>();

        foreach (Rigidbody bone in bones)
        {
            bone.isKinematic = true;
        }

        foreach(Collider col in ragdollColliders)
        {
            NavMeshAgent agent = col.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                continue;
            }

            EnemyHitbox hitbox = col.GetComponent<EnemyHitbox>();
            if(hitbox != null)
            {
                continue;
            }

            col.enabled = false;
        }
    }

    public void EnagleRagdoll()
    {
        animator.enabled = false;

        foreach (Rigidbody bone in bones)
        {
            bone.isKinematic = false;
        }

        foreach (Collider col in ragdollColliders)
        {
            NavMeshAgent agent = col.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                continue;
            }

            EnemyHitbox hitbox = col.GetComponent<EnemyHitbox>();
            if (hitbox != null)
            {
                continue;
            }

            col.enabled = true;
        }

        foreach (Collider col in livingColliders)
        {
            col.enabled = false;
        }
    }
}
