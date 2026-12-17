using UnityEngine;
using UnityEngine.AI;

public class EnemyChase : MonoBehaviour
{
    enum EnemyState
    {
        Idle, Chase, Attack, Dead
    }

    [SerializeField] private PlayerHealth player;
    [SerializeField] private float pathInterval = 0.25f;
    [SerializeField] NavMeshAgent agent;

    [SerializeField] private EnemyMeleeAttack meleeAttack;

    [SerializeField] private float wakeRange = 15.0f;
    [SerializeField] private EnemyState currentState = EnemyState.Idle;

    [SerializeField] private Animator animator;

    [SerializeField] private EnemySight sight;

    private float nextPathTime;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerHealth>();
    }

    // Update is called once per frame
    void Update()
    {
        // 이동 영역에 연결할 수 없으면 빠져나간다.
        if(agent.isOnNavMesh == false)
        {
            return;
        }

        if(player != null && player.IsDead == true)
        {
            // Idle 상태로 전환.
            enabled = false;
            return;
        }

        switch(currentState)
        {
            case EnemyState.Idle:
                {
                    // 갱신 처리.
                    UpdateIdle();
                }
                break;

            case EnemyState.Chase:
                {
                    // 갱선 처리.
                    UpdateChase();
                }
                break;

            case EnemyState.Attack:
                {
                    // 갱신 처리.
                    UpdateAttack();
                }
                break;

            case EnemyState.Dead:
                break;
        }

        animator.SetBool("Moving", currentState == EnemyState.Chase && agent.velocity.sqrMagnitude > 0.01f);
    }

    void UpdateIdle()
    {
        // 시야각 계산, 벽 체크.
        if(sight.CanDetectPlayer(player.transform.position, wakeRange) == true)
        {
            // 추적 상태로 전환.
            ChangeState(EnemyState.Chase);
        }
    }

    void UpdateChase()
    {
        if (meleeAttack.CanReachPlayer(player) == true)
        {
            // 공격 상태로 전환.
            ChangeState(EnemyState.Attack);
            return;
        }

        Vector3 goal = player.transform.position;
        // 경로 갱신.
        UpdatePath(goal);
    }

    void UpdateAttack()
    {
        if (meleeAttack.CanReachPlayer(player) == false)
        {
            // 추적 상태로 전환.
            ChangeState(EnemyState.Chase);
            return;
        }

        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0.0f;
        Quaternion rotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = rotation;

        meleeAttack.TryAttack(player);
    }

    void UpdatePath(Vector3 goal)
    {
        if (agent.pathPending || Time.time < nextPathTime)
        {
            return;
        }

        nextPathTime = Time.time + pathInterval;

        agent.SetDestination(goal);
    }

    void ChangeState(EnemyState nextState)
    {
        if(currentState == nextState)
        {
            return;
        }

        currentState = nextState;

        if(nextState != EnemyState.Attack && meleeAttack != null)
        {
            meleeAttack.FinishAttack();
        }

        if(animator != null)
        {
            if(nextState != EnemyState.Chase)
            {
                animator.SetBool("Moving", false);
            }

            animator.SetBool("Dead", nextState == EnemyState.Dead);
        }

        if(agent == null || agent.isOnNavMesh == false)
        {
            return;
        }

        if(nextState == EnemyState.Chase)
        {
            agent.isStopped = false;
            nextPathTime = Time.time;
        }
        else
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
    }

    public void Die()
    {
        ChangeState(EnemyState.Dead);

        if(agent != null)
        {
            agent.enabled = false;
        }

        enabled = false;
    }
}
