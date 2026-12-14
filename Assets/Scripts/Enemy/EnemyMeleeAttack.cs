using System.Runtime.InteropServices.WindowsRuntime;
using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private LayerMask wallLayers;

    private float nextAttackTime;

    public bool CanReachPlayer(PlayerHealth player)
    {
        Vector3 offset = player.transform.position - transform.position;
        float distance = offset.magnitude;
        if(distance > attackRange)
        {
            return false;
        }

        Vector3 origin = transform.position + Vector3.up; // (0, 1, 0);
        bool result = Physics.Raycast(origin, offset.normalized, distance, wallLayers, QueryTriggerInteraction.Ignore);

        return !result;
    }

    public void TryAttack(PlayerHealth player)
    {
        if(player.IsDead == true || Time.time < nextAttackTime)
        {
            return;
        }

        nextAttackTime = Time.time + attackInterval;

        player.TakeDamage(damage);
    }
}
