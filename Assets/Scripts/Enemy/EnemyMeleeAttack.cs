using System.Runtime.InteropServices.WindowsRuntime;
using UnityEngine;

public class EnemyMeleeAttack : MonoBehaviour
{
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private LayerMask wallLayers;

    [SerializeField] private Animator animator;

    [SerializeField] private EnemyRangedAttack ranged;

    private bool isAttacking;
    private bool hitPending;
    private PlayerHealth target;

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
        if(ranged != null)
        {
            ranged.Face(player);
        }

        if(player.IsDead == true || Time.time < nextAttackTime || isAttacking == true || animator == null || animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack") == true)
        {
            return;
        }

        nextAttackTime = Time.time + attackInterval;

        target = player;
        isAttacking = true;
        hitPending = true;

        animator.SetBool("Attacking", true);
    }

    public void ApplyHit()
    {
        if(isAttacking == false || hitPending == false)
        {
            return;
        }

        hitPending = false;

        if(target == null || target.IsDead == true || CanReachPlayer(target) == false)
        {
            return;
        }

        if(ranged != null)
        {
            ranged.Fire(target, damage);
            return;
        }

        target.TakeDamage(damage);
    }

    public void FinishAttack()
    {
        isAttacking = false;
        hitPending = false;
        target = null;

        if(animator != null)
        {
            animator.SetBool("Attacking", false);
        }
    }
}
