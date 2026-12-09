using Unity.Cinemachine;
using UnityEngine;

public class DamageZone : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 30;

    void OnTriggerEnter(Collider other)
    {
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if(player != null)
        {
            player.TakeDamage(damage);
            Debug.Log("Player is Damaged!!");
        }
    }
}
