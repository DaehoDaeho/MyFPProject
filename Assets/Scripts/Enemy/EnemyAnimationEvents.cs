using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour
{
    [SerializeField] private EnemyMeleeAttack meleeAttack;

    public void OnAttackHit()
    {
        meleeAttack.ApplyHit();
    }

    public void OnAttackEnd()
    {
        meleeAttack.FinishAttack();
    }
}
