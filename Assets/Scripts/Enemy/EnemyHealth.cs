using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField] private float deathDelay = 5.0f;

    private int currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if(currentHealth <= 0 || amount <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log(name + ": " + currentHealth + "/" + maxHealth);

        if(currentHealth == 0)
        {
            EnemyChase chase = GetComponent<EnemyChase>();
            if(chase != null)
            {
                chase.Die();

                EnemyRagdoll ragdoll = GetComponent<EnemyRagdoll>();
                if(ragdoll != null)
                {
                    ragdoll.EnagleRagdoll();
                }
                else
                {
                    foreach (Collider col in GetComponentsInChildren<Collider>())
                    {
                        col.enabled = false;
                    }
                }

                Destroy(gameObject, deathDelay);
            }
        }
    }
}
