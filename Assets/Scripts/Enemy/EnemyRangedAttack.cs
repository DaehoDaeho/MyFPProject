using UnityEngine;

public class EnemyRangedAttack : MonoBehaviour
{
    [SerializeField] private Transform muzzle;
    [SerializeField] private LayerMask shotLayers;
    [SerializeField] private ParticleSystem flash;
    [SerializeField] private AudioSource shotSound;

    public void Face(PlayerHealth player)
    {
        Vector3 flat = player.transform.position - transform.position;
        flat.y = 0.0f;

        if(flat.sqrMagnitude > 0.0f)
        {
            transform.forward = flat;
        }
    }

    public void Fire(PlayerHealth player, int damage)
    {
        if(flash != null)
        {
            flash.Play();
        }
        
        if(shotSound != null && shotSound.clip != null)
        {
            shotSound.Play();
        }

        Vector3 aim = player.transform.position + Vector3.up;
        Vector3 delta = aim - muzzle.position;

        bool found = Physics.Raycast(muzzle.position, delta.normalized, out RaycastHit hit, delta.magnitude, shotLayers, QueryTriggerInteraction.Ignore);

        if(found == true)
        {
            PlayerHealth victim = hit.collider.GetComponentInParent<PlayerHealth>();
            if(victim == player)
            {
                victim.TakeDamage(damage);
            }
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
